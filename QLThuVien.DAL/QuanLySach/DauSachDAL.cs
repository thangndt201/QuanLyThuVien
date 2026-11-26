using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.QuanLySach
{
    /// <summary>
    /// Truy vấn riêng cho workflow Đầu sách. Mọi thay đổi bản ghi và ba bảng
    /// liên kết được thực hiện trong cùng một transaction.
    /// </summary>
    public class DauSachDAL
    {
        private static object DbValue(object value)
        {
            return value == null ? (object)DBNull.Value : value;
        }

        public List<LookupItem> LayLookup(string table, string textColumn)
        {
            var result = new List<LookupItem>();
            var sql = "SELECT Id," + textColumn + " FROM dbo." + table + " WHERE TrangThai=1 ORDER BY " + textColumn;
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) result.Add(new LookupItem { Id = Convert.ToInt32(rd[0]), Text = Convert.ToString(rd[1]) });
            }
            return result;
        }

        // Chỉ từ khóa đang sử dụng được chọn để tạo liên kết đầu sách mới.
        // Liên kết lịch sử vẫn được truy vấn riêng trong Lay(id).
        public List<LookupItem> LayTuKhoa()
        {
            var result = new List<LookupItem>();
            const string sql = "SELECT Id,TenTuKhoa FROM dbo.TuKhoa WHERE TrangThai=1 ORDER BY TenTuKhoa";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) result.Add(new LookupItem { Id = Convert.ToInt32(rd[0]), Text = Convert.ToString(rd[1]) });
            }
            return result;
        }

        public DauSachEditModel Lay(int id)
        {
            var snapshot=DauVetBanGhi.Read("DauSach",id);
            const string sql = @"SELECT Id,ISBN,TieuDe,NhaXuatBanId,NamXuatBan,LanXuatBan,NgonNgu,SoTrang,MucDo,DinhHuongNoiDung,DoiTuongPhuHop,MoTa,AnhBia,TrangThai
                FROM dbo.DauSach WHERE Id=@Id;
                SELECT TheLoaiId FROM dbo.DauSach_TheLoai WHERE DauSachId=@Id;
                SELECT TacGiaId FROM dbo.DauSach_TacGia WHERE DauSachId=@Id;
                SELECT TuKhoaId FROM dbo.DauSach_TuKhoa WHERE DauSachId=@Id;";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    var model = new DauSachEditModel
                    {
                        Id = Convert.ToInt32(rd["Id"]),
                        ISBN = Convert.ToString(rd["ISBN"] == DBNull.Value ? null : rd["ISBN"]),
                        TieuDe = Convert.ToString(rd["TieuDe"]),
                        NhaXuatBanId = rd["NhaXuatBanId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["NhaXuatBanId"]),
                        NamXuatBan = rd["NamXuatBan"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["NamXuatBan"]),
                        LanXuatBan = Convert.ToString(rd["LanXuatBan"] == DBNull.Value ? null : rd["LanXuatBan"]),
                        NgonNgu = Convert.ToString(rd["NgonNgu"] == DBNull.Value ? null : rd["NgonNgu"]),
                        SoTrang = rd["SoTrang"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["SoTrang"]),
                        MucDo = rd["MucDo"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["MucDo"]),
                        DinhHuongNoiDung = rd["DinhHuongNoiDung"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["DinhHuongNoiDung"]),
                        DoiTuongPhuHop = Convert.ToString(rd["DoiTuongPhuHop"] == DBNull.Value ? null : rd["DoiTuongPhuHop"]),
                        MoTa = Convert.ToString(rd["MoTa"] == DBNull.Value ? null : rd["MoTa"]),
                        AnhBia = Convert.ToString(rd["AnhBia"] == DBNull.Value ? null : rd["AnhBia"]),
                        TrangThai = rd["TrangThai"] == DBNull.Value || Convert.ToBoolean(rd["TrangThai"])
                    };
                    if (rd.NextResult()) while (rd.Read()) model.TheLoaiIds.Add(Convert.ToInt32(rd[0]));
                    if (rd.NextResult()) while (rd.Read()) model.TacGiaIds.Add(Convert.ToInt32(rd[0]));
                    if (rd.NextResult()) while (rd.Read()) model.TuKhoaIds.Add(Convert.ToInt32(rd[0]));
                    if(snapshot!=DauVetBanGhi.Read("DauSach",id))throw new InvalidOperationException("Đầu sách đang được cập nhật. Vui lòng tải lại.");
            model.OriginalSnapshot=snapshot;
            return model;
                }
            }
        }

        public bool TonTaiISBN(string normalizedIsbn, int? excludeId = null)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();return DuplicateIsbn(cn,null,normalizedIsbn,excludeId);}
        }
        private static bool DuplicateIsbn(SqlConnection cn,SqlTransaction tx,string isbn,int? exclude)
        {
            if(string.IsNullOrWhiteSpace(isbn))return false;
            Func<string,string> normalize=x=>System.Text.RegularExpressions.Regex.Replace(x??"",@"[\s-]","").ToUpperInvariant();
            using(var q=new SqlCommand("SELECT ISBN FROM dbo.DauSach WITH(READCOMMITTEDLOCK) WHERE ISBN IS NOT NULL AND (@Id IS NULL OR Id<>@Id)",cn,tx))
            {q.Parameters.Add("@Id",SqlDbType.Int).Value=(object)exclude??DBNull.Value;using(var rd=q.ExecuteReader())while(rd.Read())if(normalize(rd.GetString(0))==normalize(isbn))return true;}
            return false;
        }

        private static void ValidateReference(SqlConnection cn, SqlTransaction tx,
            string table, int? id, string label, int? oldId = null)
        {
            if (!id.HasValue) return;
            using (var cmd = new SqlCommand("SELECT TrangThai FROM dbo." + table + " WHERE Id=@Id", cn, tx))
            {
                cmd.Parameters.AddWithValue("@Id", id.Value);
                var state = cmd.ExecuteScalar();
                if (state == null || state == DBNull.Value || (!Convert.ToBoolean(state) && id != oldId))
                    throw new InvalidOperationException(label + " không hợp lệ hoặc đã ngừng sử dụng.");
            }
        }

        private static void ValidateMultiReference(SqlConnection cn, SqlTransaction tx,
            string table, IEnumerable<int> ids, string label, bool hasStatus,
            int? bookId, string relationTable, string relationColumn, bool required = false)
        {
            var selected = (ids ?? Enumerable.Empty<int>()).ToList();
            if (selected.Count != selected.Distinct().Count())
                throw new InvalidOperationException("Không được chọn trùng " + label + ".");
            var previous = new HashSet<int>();
            if (bookId.HasValue)
                using (var cmd = new SqlCommand("SELECT " + relationColumn + " FROM dbo." + relationTable + " WHERE DauSachId=@Id", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@Id", bookId.Value);
                    using (var rd = cmd.ExecuteReader())
                        while (rd.Read()) previous.Add(Convert.ToInt32(rd[0]));
                }
            // Recheck the original group under the save lock, including older books with no links.
            if (required && selected.Count == 0 && (!bookId.HasValue || previous.Count > 0))
                throw new InvalidOperationException("Vui lòng chọn ít nhất một " + label + ".");
            foreach (var id in selected)
            {
                using (var cmd = new SqlCommand("SELECT " + (hasStatus ? "TrangThai" : "Id") + " FROM dbo." + table + " WHERE Id=@Id", cn, tx))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    var value = cmd.ExecuteScalar();
                    if (value == null || value == DBNull.Value ||
                        (hasStatus && !Convert.ToBoolean(value) && !previous.Contains(id)))
                        throw new InvalidOperationException("Danh mục " + label + " có giá trị không hợp lệ hoặc đã ngừng sử dụng.");
                }
            }
        }

        public int Luu(DauSachEditModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var id = SaveBook(cn, tx, model);
                        tx.Commit();
                        return id;
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        private static int SaveBook(SqlConnection cn, SqlTransaction tx, DauSachEditModel model)
        {
            if(!string.IsNullOrWhiteSpace(model.ISBN))
            {
                using(var isbnLock=new SqlCommand(@"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource=@Key,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000; SELECT @r;",cn,tx))
                {
                    isbnLock.Parameters.AddWithValue("@Key","QLThuVien.ISBN."+System.Text.RegularExpressions.Regex.Replace(model.ISBN,@"[\s-]","").ToUpperInvariant());
                    if(Convert.ToInt32(isbnLock.ExecuteScalar())<0)throw new InvalidOperationException("ISBN đang được cập nhật. Vui lòng thử lại.");
                }
            }
            if(model.Id.HasValue)
            {
                using(var q=new SqlCommand("SELECT Id FROM dbo.DauSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx))
                {q.Parameters.AddWithValue("@Id",model.Id.Value);q.ExecuteScalar();}
                DauVetBanGhi.Check(cn,tx,"DauSach",model.Id.Value,model.OriginalSnapshot);
            }
            // Revalidate ISBN and linked catalogs inside the save transaction.
            if(DuplicateIsbn(cn,tx,model.ISBN,model.Id))throw new InvalidOperationException("ISBN này đã tồn tại trong hệ thống.");
            int? originalPublisher = null;
            if (model.Id.HasValue)
            {
                using (var checkOld = new SqlCommand("SELECT NhaXuatBanId FROM dbo.DauSach WHERE Id=@Id", cn, tx))
                {
                    checkOld.Parameters.AddWithValue("@Id", model.Id.Value);
                    var old = checkOld.ExecuteScalar();
                    if (old != null && old != DBNull.Value) originalPublisher = Convert.ToInt32(old);
                }
            }
            ValidateReference(cn, tx, "NhaXuatBan", model.NhaXuatBanId, "Nhà xuất bản", originalPublisher);
            ValidateMultiReference(cn, tx, "TheLoai", model.TheLoaiIds, "thể loại", true, model.Id, "DauSach_TheLoai", "TheLoaiId", required: true);
            ValidateMultiReference(cn, tx, "TacGia", model.TacGiaIds, "tác giả", true, model.Id, "DauSach_TacGia", "TacGiaId", required: true);
            ValidateMultiReference(cn, tx, "TuKhoa", model.TuKhoaIds, "từ khóa", true, model.Id, "DauSach_TuKhoa", "TuKhoaId");
            int id;
            if (model.Id.HasValue)
            {
                id = model.Id.Value;
                const string update = @"UPDATE dbo.DauSach SET ISBN=@ISBN,TieuDe=@TieuDe,NhaXuatBanId=@NhaXuatBanId,NamXuatBan=@NamXuatBan,LanXuatBan=@LanXuatBan,NgonNgu=@NgonNgu,SoTrang=@SoTrang,MucDo=@MucDo,DinhHuongNoiDung=@DinhHuongNoiDung,DoiTuongPhuHop=@DoiTuongPhuHop,MoTa=@MoTa,AnhBia=@AnhBia,TrangThai=@TrangThai WHERE Id=@Id";
                using (var cmd = new SqlCommand(update, cn, tx))
                {
                    GanThamSo(cmd, model);
                    cmd.Parameters.AddWithValue("@Id", id);
                    if (cmd.ExecuteNonQuery() == 0) throw new Exception("Không tìm thấy đầu sách cần cập nhật.");
                }
            }
            else
            {
                const string insert = @"INSERT INTO dbo.DauSach(ISBN,TieuDe,NhaXuatBanId,NamXuatBan,LanXuatBan,NgonNgu,SoTrang,MucDo,DinhHuongNoiDung,DoiTuongPhuHop,MoTa,AnhBia,TrangThai)
                    OUTPUT INSERTED.Id VALUES(@ISBN,@TieuDe,@NhaXuatBanId,@NamXuatBan,@LanXuatBan,@NgonNgu,@SoTrang,@MucDo,@DinhHuongNoiDung,@DoiTuongPhuHop,@MoTa,@AnhBia,@TrangThai)";
                using (var cmd = new SqlCommand(insert, cn, tx))
                {
                    GanThamSo(cmd, model);
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            CapNhatQuanHe(cn, tx, id, "DauSach_TheLoai", "TheLoaiId", model.TheLoaiIds);
            CapNhatQuanHe(cn, tx, id, "DauSach_TacGia", "TacGiaId", model.TacGiaIds);
            CapNhatQuanHe(cn, tx, id, "DauSach_TuKhoa", "TuKhoaId", model.TuKhoaIds);
            return id;
        }

        private static void GanThamSo(SqlCommand cmd, DauSachEditModel model)
        {
            cmd.Parameters.AddWithValue("@ISBN", DbValue(model.ISBN));
            cmd.Parameters.AddWithValue("@TieuDe", model.TieuDe == null ? "" : model.TieuDe.Trim());
            cmd.Parameters.AddWithValue("@NhaXuatBanId", DbValue(model.NhaXuatBanId));
            cmd.Parameters.AddWithValue("@NamXuatBan", DbValue(model.NamXuatBan));
            cmd.Parameters.AddWithValue("@LanXuatBan", DbValue(model.LanXuatBan));
            cmd.Parameters.AddWithValue("@NgonNgu", DbValue(model.NgonNgu));
            cmd.Parameters.AddWithValue("@SoTrang", DbValue(model.SoTrang));
            cmd.Parameters.AddWithValue("@MucDo", DbValue(model.MucDo));
            cmd.Parameters.AddWithValue("@DinhHuongNoiDung", DbValue(model.DinhHuongNoiDung));
            cmd.Parameters.AddWithValue("@DoiTuongPhuHop", DbValue(model.DoiTuongPhuHop));
            cmd.Parameters.AddWithValue("@MoTa", DbValue(model.MoTa));
            cmd.Parameters.AddWithValue("@AnhBia", DbValue(model.AnhBia));
            cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);
        }

        private static void CapNhatQuanHe(SqlConnection cn, SqlTransaction tx, int dauSachId, string table, string relationColumn, IEnumerable<int> ids)
        {
            var desired = new HashSet<int>((ids ?? Enumerable.Empty<int>()).Where(x => x > 0));
            var current = new HashSet<int>();
            using (var read = new SqlCommand("SELECT " + relationColumn + " FROM dbo." + table + " WITH (UPDLOCK,HOLDLOCK) WHERE DauSachId=@Id", cn, tx))
            {
                read.Parameters.AddWithValue("@Id", dauSachId);
                using (var rd = read.ExecuteReader()) while (rd.Read()) current.Add(rd.GetInt32(0));
            }
            foreach (int oldId in current.Except(desired))
                using (var remove = new SqlCommand("DELETE dbo." + table + " WHERE DauSachId=@Id AND " + relationColumn + "=@RelationId", cn, tx))
                {
                    remove.Parameters.AddWithValue("@Id", dauSachId);
                    remove.Parameters.AddWithValue("@RelationId", oldId);
                    remove.ExecuteNonQuery();
                }
            foreach (int newId in desired.Except(current))
                using (var add = new SqlCommand("INSERT dbo." + table + "(DauSachId," + relationColumn + ") VALUES(@Id,@RelationId)", cn, tx))
                {
                    add.Parameters.AddWithValue("@Id", dauSachId);
                    add.Parameters.AddWithValue("@RelationId", newId);
                    add.ExecuteNonQuery();
                }
        }


        // ---- Nhập từ Excel ----
        /// <summary>Danh sách đầu sách (Id, ISBN, TieuDe, TrangThai) để đối chiếu khi nhập sách từ Excel.</summary>
        public DataTable LayDauSachChoNhapExcel()
        {
            var table = new DataTable();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT Id,ISBN,TieuDe,TrangThai FROM dbo.DauSach", cn))
            using (var da = new SqlDataAdapter(cmd)) { da.Fill(table); }
            return table;
        }

        private static readonly Dictionary<string, string> ImportCatalogs = new Dictionary<string, string>
        {
            { "TheLoai", "TenTheLoai" }, { "TacGia", "TenTacGia" },
            { "NhaXuatBan", "TenNhaXuatBan" }, { "TuKhoa", "TenTuKhoa" }
        };

        public int LuuDongExcel(DauSachEditModel model, string publisher, IEnumerable<string> genres,
            IEnumerable<string> authors, IEnumerable<string> keywords)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        // Một dòng lỗi phải hoàn tác cả danh mục được tạo riêng cho dòng đó.
                        if (!string.IsNullOrEmpty(publisher))
                            model.NhaXuatBanId = ResolveImportCatalog(cn, tx, "NhaXuatBan", publisher, "Nhà xuất bản");
                        foreach (var name in genres.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
                            model.TheLoaiIds.Add(ResolveImportCatalog(cn, tx, "TheLoai", name, "Thể loại"));
                        foreach (var name in authors.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
                            model.TacGiaIds.Add(ResolveImportCatalog(cn, tx, "TacGia", name, "Tác giả"));
                        foreach (var name in keywords.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))
                            model.TuKhoaIds.Add(ResolveImportCatalog(cn, tx, "TuKhoa", name, "Từ khóa"));
                        var id = SaveBook(cn, tx, model);
                        tx.Commit();
                        return id;
                    }
                    catch { try { tx.Rollback(); } catch { } throw; }
                }
            }
        }

        public HashSet<string> LayTenDanhMucDaNgung(string table)
        {
            string column = ImportCatalogs[table];
            var inactive = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT " + column + ", TrangThai FROM dbo." + table, cn))
            {
                cn.Open();
                using (var reader = cmd.ExecuteReader())
                    while (reader.Read())
                    {
                        var names = reader.GetBoolean(1) ? active : inactive;
                        names.Add(CrudDAL.NormalizeCatalogName(reader.GetString(0)));
                    }
            }
            inactive.ExceptWith(active);
            return inactive;
        }

        private static int ResolveImportCatalog(SqlConnection cn, SqlTransaction tx, string table, string name, string label)
        {
            var column = ImportCatalogs[table];
            name = CrudDAL.NormalizeCatalogName(name);
            if (name.Length == 0) throw new InvalidOperationException("Tên danh mục trống.");
            var existing = CrudDAL.FindCatalogName(cn, tx, table, name, 0, out var active);
            if (!active)
                throw new InvalidOperationException(label + " \"" + name + "\" đã ngừng sử dụng. Hãy kích hoạt lại trong Danh mục.");
            if (existing.HasValue) return existing.Value;
            using (var insert = new SqlCommand("INSERT dbo." + table + "(" + column + ") OUTPUT INSERTED.Id VALUES(@Ten)", cn, tx))
            {
                insert.Parameters.AddWithValue("@Ten", name);
                return Convert.ToInt32(insert.ExecuteScalar());
            }
        }

        /// <summary>Kiểm tra đầu sách (không có ISBN) đã tồn tại theo tiêu đề + năm xuất bản.</summary>
        public bool TonTaiTieuDe(string title, int? year)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.DauSach WHERE UPPER(LTRIM(RTRIM(TieuDe)))=UPPER(@T) AND ((@Y IS NULL AND NamXuatBan IS NULL) OR NamXuatBan=@Y)", cn))
            {
                cmd.Parameters.AddWithValue("@T", (title ?? "").Trim());
                cmd.Parameters.Add("@Y", SqlDbType.Int).Value = year.HasValue ? (object)year.Value : DBNull.Value;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public bool TonTaiTuKhoa(string ten, int excludeId = 0)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.TuKhoa WHERE UPPER(LTRIM(RTRIM(TenTuKhoa)))=UPPER(@Ten) AND Id<>@Id", cn))
            {
                cmd.Parameters.AddWithValue("@Ten", (ten ?? "").Trim());
                cmd.Parameters.AddWithValue("@Id", excludeId);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public int ThemTuKhoa(string ten)
        {
            ten = (ten ?? "").Trim();
            if (ten.Length == 0) throw new Exception("Vui lòng nhập tên từ khóa.");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var find = new SqlCommand("SELECT TOP 1 Id,TrangThai FROM dbo.TuKhoa WITH(UPDLOCK,HOLDLOCK) WHERE UPPER(LTRIM(RTRIM(TenTuKhoa)))=UPPER(@Ten)", cn, tx))
                        {
                            find.Parameters.AddWithValue("@Ten", ten);
                            using (var rd = find.ExecuteReader())
                            {
                                if (rd.Read())
                                {
                                    int existingId = rd.GetInt32(0);
                                    bool isActive = rd.GetBoolean(1);
                                    if (!isActive) throw new InvalidOperationException("Từ khóa đã ngừng sử dụng. Vui lòng kích hoạt lại tại Danh mục > Từ khóa.");
                                    rd.Close();
                                    tx.Commit();
                                    return existingId;
                                }
                            }
                        }
                        using (var insert = new SqlCommand("INSERT dbo.TuKhoa(TenTuKhoa) OUTPUT INSERTED.Id VALUES(@Ten)", cn, tx))
                        {
                            insert.Parameters.AddWithValue("@Ten", ten);
                            int id = Convert.ToInt32(insert.ExecuteScalar());
                            tx.Commit();
                            return id;
                        }
                    }
                    catch { try { tx.Rollback(); } catch { } throw; }
                }
            }
        }

        public int ThemTacGia(string ten, string tieuSu)
        {
            ten = (ten ?? "").Trim();
            if (ten.Length == 0) throw new Exception("Vui lòng nhập tên tác giả.");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("INSERT dbo.TacGia(TenTacGia,TieuSu,TrangThai) OUTPUT INSERTED.Id VALUES(@Ten,@TieuSu,1)", cn))
            {
                cmd.Parameters.AddWithValue("@Ten", ten);
                cmd.Parameters.AddWithValue("@TieuSu", DbValue(string.IsNullOrWhiteSpace(tieuSu) ? null : tieuSu.Trim()));
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public int ThemNhaXuatBan(string ten, string diaChi, string dienThoai, string email)
        {
            var values=new Dictionary<string,string>{{"TenNhaXuatBan",ten},{"DiaChi",diaChi},{"SoDienThoai",dienThoai},{"Email",email}};
            new CrudDAL().Them("NhaXuatBan",values);
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())using(var q=new SqlCommand("SELECT Id FROM dbo.NhaXuatBan WHERE TenNhaXuatBan=@Ten",cn))
            {q.Parameters.AddWithValue("@Ten",values["TenNhaXuatBan"]);cn.Open();return Convert.ToInt32(q.ExecuteScalar());}
        }
    }
}
