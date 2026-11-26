using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.DungChung
{
    public class CrudDAL
    {
        public static bool IsBusinessTable(string table)
        {
            return new[]{"DauSach","BanSach","ViTriSach","PhieuNhapSach","ChiTietPhieuNhap","PhieuMuon","ChiTietPhieuMuon","PhieuTra","ChiTietPhieuTra","KhoanPhat","ThanhToanPhat","LichSuTrangThaiBanSach","DauSach_TheLoai","DauSach_TacGia","DauSach_TuKhoa","NhaCungCap"}.Contains(table,StringComparer.OrdinalIgnoreCase);
        }
        private static void RequireDedicatedFlow(string table)
        { if(IsBusinessTable(table))throw new InvalidOperationException("Dữ liệu này phải được cập nhật qua chức năng nghiệp vụ tương ứng để bảo toàn lịch sử."); }
        public sealed class CatalogNameConflictException : InvalidOperationException
        {
            internal CatalogNameConflictException(string message) : base(message) { }
        }

        public static string NormalizeCatalogName(string value)
        {
            return System.Text.RegularExpressions.Regex.Replace((value ?? "").Trim(), @"\s+", " ");
        }

        // Compare normalized names under a transaction. OrdinalIgnoreCase preserves Vietnamese accents.
        internal static int? FindCatalogName(SqlConnection cn, SqlTransaction tx, string table, string name, int excludeId, out bool active)
        {
            active = true;
            int? inactiveId = null;
            using (var cmd = new SqlCommand("SELECT Id," + Q("Ten" + table) + ",TrangThai FROM dbo." + Q(table) +
                " WITH(UPDLOCK,HOLDLOCK) WHERE Id<>@Id ORDER BY Id", cn, tx))
            {
                cmd.Parameters.AddWithValue("@Id", excludeId);
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                    {
                        if (!string.Equals(NormalizeCatalogName(rd.GetString(1)), name, StringComparison.OrdinalIgnoreCase)) continue;
                        if (rd.GetBoolean(2)) return rd.GetInt32(0);
                        if (!inactiveId.HasValue) inactiveId = rd.GetInt32(0);
                    }
            }
            active = !inactiveId.HasValue;
            return inactiveId;
        }

        private static void ValidateCatalog(SqlConnection cn, SqlTransaction tx, string table, Dictionary<string,string> values, int id)
        {
            if (table != "TheLoai" && table != "NhaXuatBan" && table != "TuKhoa" && table != "TacGia") return;
            string column = "Ten" + table;
            if (!values.ContainsKey(column)) return;
            string name = NormalizeCatalogName(values[column]);
            if (name.Length == 0) throw new InvalidOperationException("Vui lòng nhập tên danh mục.");
            values[column] = name;
            if (table == "TacGia") return;
            bool active;
            if (FindCatalogName(cn, tx, table, name, id, out active).HasValue)
                throw new CatalogNameConflictException(active ? "Tên danh mục đã tồn tại." :
                    "Tên danh mục đã tồn tại và đang ngừng sử dụng. Vui lòng kiểm tra hoặc kích hoạt lại mục cũ.");
        }

        private static string Q(string name) => "[" + name.Replace("]", "]]" ) + "]";

        private static readonly Dictionary<string, string[]> References = new Dictionary<string, string[]>
        {
            {"NhaXuatBanId", new[]{"NhaXuatBan", "TenNhaXuatBan", "TenNhaXuatBan"}},
            {"DauSachId", new[]{"DauSach", "TieuDe", "TenDauSach"}},
            {"ViTriSachId", new[]{"ViTriSach", "MaViTri", "TenViTri"}},
            {"TheLoaiId", new[]{"TheLoai", "TenTheLoai", "TenTheLoai"}},
            {"TacGiaId", new[]{"TacGia", "TenTacGia", "TenTacGia"}},
            {"TuKhoaId", new[]{"TuKhoa", "TenTuKhoa", "TenTuKhoa"}},
            {"NguoiDungId", new[]{"NguoiDung", "TenDangNhap", "TenNguoiDung"}},
            {"VaiTroId", new[]{"VaiTro", "TenVaiTro", "TenVaiTro"}},
            {"QuyenId", new[]{"Quyen", "TenQuyen", "TenQuyen"}}
        };

        public Dictionary<string, List<LookupItem>> LayLuaChon(string tableName)
        {
            var result = new Dictionary<string, List<LookupItem>>();
            foreach (var col in LayCot(tableName).Where(c => References.ContainsKey(c.Name)))
            {
                var reference = References[col.Name];
                var list = new List<LookupItem>();
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                using (var cmd = new SqlCommand("SELECT Id," + Q(reference[1]) + " FROM dbo." + Q(reference[0]) + " ORDER BY " + Q(reference[1]), cn))
                {
                    cn.Open();
                    using (var reader = cmd.ExecuteReader())
                        while (reader.Read()) list.Add(new LookupItem { Id = reader.GetInt32(0), Text = Convert.ToString(reader[1]) });
                }
                result[col.Name] = list;
            }
            return result;
        }

        public List<ColumnInfo> LayCot(string tableName)
        {
            const string sql = @"
SELECT c.name AS ColumnName, t.name AS DataType, c.is_nullable, c.is_identity,
       CASE WHEN dc.object_id IS NULL THEN 0 ELSE 1 END AS HasDefault,
       c.max_length,
       CASE WHEN pk.column_id IS NULL THEN 0 ELSE 1 END AS IsPrimaryKey
FROM sys.columns c
JOIN sys.tables tb ON tb.object_id = c.object_id
JOIN sys.types t ON t.user_type_id = c.user_type_id
LEFT JOIN sys.default_constraints dc ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
LEFT JOIN (
    SELECT ic.object_id, ic.column_id
    FROM sys.indexes i
    JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    WHERE i.is_primary_key = 1
) pk ON pk.object_id = c.object_id AND pk.column_id = c.column_id
WHERE tb.name = @TableName AND SCHEMA_NAME(tb.schema_id) = 'dbo'
ORDER BY c.column_id;";

            var list = new List<ColumnInfo>();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@TableName", tableName);
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        list.Add(new ColumnInfo
                        {
                            Name = Convert.ToString(rd["ColumnName"]),
                            DataType = Convert.ToString(rd["DataType"]),
                            IsNullable = Convert.ToBoolean(rd["is_nullable"]),
                            IsIdentity = Convert.ToBoolean(rd["is_identity"]),
                            HasDefault = Convert.ToBoolean(rd["HasDefault"]),
                            MaxLength = Convert.ToInt32(rd["max_length"]),
                            IsPrimaryKey = Convert.ToBoolean(rd["IsPrimaryKey"])
                        });
                    }
                }
            }
            return list;
        }

        public DataTable LayDuLieu(string tableName, string search = null)
        {
            var cols = LayCot(tableName);
            if (cols.Count == 0) throw new Exception("Không tìm thấy bảng dbo." + tableName);

            var joins = new List<string>();
            var display = new List<string>();
            foreach (var col in cols.Where(c => References.ContainsKey(c.Name)))
            {
                var reference = References[col.Name];
                var alias = "r" + joins.Count;
                joins.Add(" LEFT JOIN dbo." + Q(reference[0]) + " " + alias + " ON " + alias + ".Id=t." + Q(col.Name));
                display.Add(alias + "." + Q(reference[1]) + " AS " + Q(reference[2]));
            }
            string where = "";
            if (!string.IsNullOrWhiteSpace(search))
            {
                var terms = cols.Select(c => "CONVERT(NVARCHAR(MAX), t." + Q(c.Name) + ") LIKE @Search")
                    .Concat(display.Select(c => c.Substring(0, c.IndexOf(" AS ", StringComparison.Ordinal)) + " LIKE @Search"));
                where = " WHERE " + string.Join(" OR ", terms);
            }

            string sql = "SELECT TOP (500) t.*" + (display.Count == 0 ? "" : "," + string.Join(",", display)) + " FROM dbo." + Q(tableName) + " t" + string.Join("", joins) + where +
                         (cols.Any(c => c.IsPrimaryKey) ? " ORDER BY " + string.Join(",", cols.Where(c => c.IsPrimaryKey).Select(c => "t." + Q(c.Name))) + " DESC" : "");
            var dt = new DataTable();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (!string.IsNullOrWhiteSpace(search)) cmd.Parameters.AddWithValue("@Search", "%" + search.Trim() + "%");
                da.Fill(dt);
            }
            return dt;
        }

        public void Them(string tableName, Dictionary<string, string> values)
        {
            Insert(tableName, values, false);
        }

        public int ThemDanhMuc(string tableName, Dictionary<string, string> values)
        {
            if (tableName != "TheLoai" && tableName != "TacGia" && tableName != "TuKhoa" && tableName != "NhaXuatBan")
                throw new ArgumentException("Danh mục không hợp lệ.", nameof(tableName));
            return Insert(tableName, values, true);
        }

        private int Insert(string tableName, Dictionary<string, string> values, bool returnId)
        {
            RequireDedicatedFlow(tableName);
            var cols = LayCot(tableName).Where(c => !c.IsIdentity).ToList();
            var used = cols.Where(c => values.ContainsKey(c.Name) && !NenBoQuaGiaTriRong(c, values[c.Name])).ToList();
            if (used.Count == 0) throw new Exception("Chưa có dữ liệu để thêm.");

            string sql = "INSERT INTO dbo." + Q(tableName) + " (" + string.Join(",", used.Select(c => Q(c.Name))) + ")" +
                         (returnId ? " OUTPUT INSERTED.Id" : "") + " VALUES (" +
                         string.Join(",", used.Select((c, i) => "@p" + i)) + ")";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                for (int i = 0; i < used.Count; i++) cmd.Parameters.AddWithValue("@p" + i, ChuyenGiaTri(used[i], values[used[i].Name]));
                cn.Open();
                using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    cmd.Transaction=tx;
                    ValidateCatalog(cn,tx,tableName,values,0);
                    for(int i=0;i<used.Count;i++)cmd.Parameters["@p"+i].Value=ChuyenGiaTri(used[i],values[used[i].Name]);
                    int result = returnId ? Convert.ToInt32(cmd.ExecuteScalar()) : cmd.ExecuteNonQuery();
                    tx.Commit();
                    return result;
                }
            }
        }

        public void Sua(string tableName, DataRowView row, Dictionary<string, string> values)
        {
            RequireDedicatedFlow(tableName);
            var cols = LayCot(tableName);
            var pks = cols.Where(c => c.IsPrimaryKey).ToList();
            if (pks.Count == 0) throw new Exception("Bảng không có khóa chính nên không thể sửa an toàn.");

            var editable = cols.Where(c => !c.IsIdentity && !c.IsPrimaryKey && values.ContainsKey(c.Name)).ToList();
            if (editable.Count == 0) throw new Exception("Không có cột nào để cập nhật.");

            string sql = "UPDATE dbo." + Q(tableName) + " SET " + string.Join(",", editable.Select((c, i) => Q(c.Name) + "=@v" + i)) +
                         " WHERE " + string.Join(" AND ", pks.Select((c, i) => Q(c.Name) + "=@k" + i));
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                for (int i = 0; i < editable.Count; i++) cmd.Parameters.AddWithValue("@v" + i, ChuyenGiaTri(editable[i], values[editable[i].Name]));
                for (int i = 0; i < pks.Count; i++) cmd.Parameters.AddWithValue("@k" + i, row[pks[i].Name]);
                cn.Open();
                using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    cmd.Transaction=tx;
                    ValidateCatalog(cn,tx,tableName,values,row.DataView.Table.Columns.Contains("Id")?Convert.ToInt32(row["Id"]):0);
                    for(int i=0;i<editable.Count;i++)cmd.Parameters["@v"+i].Value=ChuyenGiaTri(editable[i],values[editable[i].Name]);
                    // Optimistic comparison detects an older form overwriting another employee's edit.
                    bool isCatalog=tableName=="TheLoai"||tableName=="TacGia"||tableName=="NhaXuatBan"||tableName=="TuKhoa";
                    var originals=cols.Where(c=>isCatalog&&!c.IsPrimaryKey&&row.DataView.Table.Columns.Contains(c.Name)&&
                        c.DataType!="image"&&c.DataType!="text"&&c.DataType!="ntext"&&c.DataType!="xml").ToList();
                    for(int i=0;i<originals.Count;i++)
                    {
                        string col=Q(originals[i].Name),parameter="@old"+i;
                        cmd.CommandText+=" AND (("+col+"="+parameter+") OR ("+col+" IS NULL AND "+parameter+" IS NULL))";
                        cmd.Parameters.AddWithValue(parameter,row[originals[i].Name]);
                    }
                    if(cmd.ExecuteNonQuery()!=1)throw new InvalidOperationException("Dữ liệu đã được nhân viên khác thay đổi hoặc xóa. Vui lòng tải lại trước khi sửa.");
                    tx.Commit();
                }
            }
        }

        public void Xoa(string tableName, DataRowView row)
        {
            RequireDedicatedFlow(tableName);
            var pks = LayCot(tableName).Where(c => c.IsPrimaryKey).ToList();
            if (pks.Count == 0) throw new Exception("Bảng không có khóa chính nên không thể xóa an toàn.");

            string sql = "DELETE FROM dbo." + Q(tableName) + " WHERE " + string.Join(" AND ", pks.Select((c, i) => Q(c.Name) + "=@k" + i));
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                for (int i = 0; i < pks.Count; i++) cmd.Parameters.AddWithValue("@k" + i, row[pks[i].Name]);
                cn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private static bool NenBoQuaGiaTriRong(ColumnInfo c, string s)
        {
            return string.IsNullOrWhiteSpace(s) && (c.HasDefault || c.IsNullable);
        }

        private static object ChuyenGiaTri(ColumnInfo c, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return DBNull.Value;
            text = text.Trim();
            switch (c.DataType.ToLowerInvariant())
            {
                case "int": return int.Parse(text, CultureInfo.InvariantCulture);
                case "bigint": return long.Parse(text, CultureInfo.InvariantCulture);
                case "smallint": return short.Parse(text, CultureInfo.InvariantCulture);
                case "tinyint": return byte.Parse(text, CultureInfo.InvariantCulture);
                case "bit":
                    if (text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase) || text.Equals("có", StringComparison.OrdinalIgnoreCase)) return true;
                    if (text == "0" || text.Equals("false", StringComparison.OrdinalIgnoreCase) || text.Equals("không", StringComparison.OrdinalIgnoreCase)) return false;
                    return bool.Parse(text);
                case "decimal": case "numeric": case "money": case "smallmoney": return decimal.Parse(text, CultureInfo.InvariantCulture);
                case "float": return double.Parse(text, CultureInfo.InvariantCulture);
                case "real": return float.Parse(text, CultureInfo.InvariantCulture);
                case "date": return DateTime.Parse(text).Date;
                case "datetime": case "datetime2": case "smalldatetime": return DateTime.Parse(text);
                case "uniqueidentifier": return Guid.Parse(text);
                default: return text;
            }
        }
    }
}
