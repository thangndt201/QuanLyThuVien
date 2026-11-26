using System;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.QuanLySach
{
    // The BUS chooses the policy inside this serializable unit of work.
    public class HoSoSachDAL
    {
        public static bool IsSupported(string table)
        {
            return table == "DauSach" || table == "BanSach" || table == "PhieuNhapSach" ||
                table == "TheLoai" || table == "TacGia" || table == "NhaXuatBan" ||
                table == "ViTriSach" || table == "TuKhoa";
        }
        public OperationResult Execute(Func<SachRecordSession, OperationResult> action)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var result = action(new SachRecordSession(cn, tx));
                        if (result.Success) tx.Commit(); else tx.Rollback();
                        return result;
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }
        public DataTable Detail(string table, int id)
        {
            if (!IsSupported(table)) throw new ArgumentException("Unsupported table.");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT * FROM dbo.[" + table + "] WHERE Id=@Id", cn))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                var result = new DataTable(); adapter.Fill(result); return result;
            }
        }
        public int RelatedCount(string table, int id)
        {
            string sql;
            switch (table)
            {
                case "TheLoai": sql = "SELECT COUNT(*) FROM dbo.DauSach_TheLoai WHERE TheLoaiId=@Id"; break;
                case "TacGia": sql = "SELECT COUNT(*) FROM dbo.DauSach_TacGia WHERE TacGiaId=@Id"; break;
                case "TuKhoa": sql = "SELECT COUNT(*) FROM dbo.DauSach_TuKhoa WHERE TuKhoaId=@Id"; break;
                case "NhaXuatBan": sql = "SELECT COUNT(*) FROM dbo.DauSach WHERE NhaXuatBanId=@Id"; break;
                case "ViTriSach": sql = "SELECT COUNT(*) FROM dbo.BanSach WHERE ViTriSachId=@Id"; break;
                default: throw new ArgumentException("Unsupported catalog.");
            }
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            { cmd.Parameters.AddWithValue("@Id", id); cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()); }
        }
    }

    public sealed class SachRecordSession
    {
        private readonly SqlConnection _cn;
        private readonly SqlTransaction _tx;
        internal SachRecordSession(SqlConnection cn, SqlTransaction tx) { _cn = cn; _tx = tx; }
        private SqlCommand Command(string sql, int id)
        { var cmd = new SqlCommand(sql, _cn, _tx); cmd.Parameters.AddWithValue("@Id", id); return cmd; }
        private int Count(string sql, int id)
        { using (var cmd = Command(sql, id)) return Convert.ToInt32(cmd.ExecuteScalar()); }
        public SachRecordState Read(string table, int id)
        {
            if (!HoSoSachDAL.IsSupported(table)) throw new ArgumentException("Unsupported table.");
            var result = new SachRecordState();
            using (var cmd = Command("SELECT " + (table == "PhieuNhapSach" ? "1" : "CONVERT(int,TrangThai)") +
                " FROM dbo.[" + table + "] WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id", id))
            {
                var value = cmd.ExecuteScalar();
                result.Exists = value != null;
                if (!result.Exists) return result;
                result.Status = Convert.ToInt32(value);
            }
            // Inspect every incoming FK, including references added outside this module.
            // Only owned title links / receipt lines may be removed with their parent.
            const string references = @"
SELECT QUOTENAME(OBJECT_SCHEMA_NAME(f.parent_object_id))+'.'+QUOTENAME(OBJECT_NAME(f.parent_object_id)) AS Child,
       QUOTENAME(COL_NAME(f.parent_object_id,f.parent_column_id)) AS Col,
       OBJECT_NAME(f.parent_object_id) AS ChildName
FROM sys.foreign_key_columns f
WHERE f.referenced_object_id=OBJECT_ID(@Table) AND COL_NAME(f.referenced_object_id,f.referenced_column_id)='Id'";
            var refs = new DataTable();
            using (var cmd = new SqlCommand(references, _cn, _tx))
            using (var adapter = new SqlDataAdapter(cmd))
            { cmd.Parameters.AddWithValue("@Table", "dbo." + table); adapter.Fill(refs); }
            foreach (DataRow row in refs.Rows)
            {
                string child = Convert.ToString(row["ChildName"]);
                if (table == "DauSach" && (child == "DauSach_TheLoai" || child == "DauSach_TacGia" || child == "DauSach_TuKhoa")) continue;
                if (table == "PhieuNhapSach" && child == "ChiTietPhieuNhap") continue;
                result.References += Count("SELECT COUNT(*) FROM " + row["Child"] + " WITH (HOLDLOCK) WHERE " + row["Col"] + "=@Id", id);
            }
            if (table == "PhieuNhapSach")
                result.References += Count("SELECT COUNT(*) FROM dbo.BanSach b WITH (HOLDLOCK) JOIN dbo.ChiTietPhieuNhap c WITH (HOLDLOCK) ON c.Id=b.ChiTietPhieuNhapId WHERE c.PhieuNhapSachId=@Id", id);
            if (table == "BanSach")
            {
                result.OpenLoan = Count("SELECT COUNT(*) FROM dbo.ChiTietPhieuMuon m WITH (HOLDLOCK) WHERE m.BanSachId=@Id AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WITH (HOLDLOCK) WHERE t.ChiTietPhieuMuonId=m.Id)", id) > 0;
                result.ParentActive = Count("SELECT COUNT(*) FROM dbo.BanSach b JOIN dbo.DauSach d WITH (HOLDLOCK) ON d.Id=b.DauSachId WHERE b.Id=@Id AND d.TrangThai=1", id) > 0;
            }
            return result;
        }
        // Kiểm tra trong cùng transaction xóa; phiếu hết hạn hoặc thiếu timestamp chỉ được xem.
        public bool CoTheThayDoiPhieuNhap(int id)
        {
            using (var cmd = Command(@"SELECT CASE WHEN ThoiDiemTao IS NOT NULL
AND HanChinhSuaDen IS NOT NULL AND SYSUTCDATETIME()<HanChinhSuaDen
THEN 1 ELSE 0 END FROM dbo.PhieuNhapSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", id))
            {
                var value = cmd.ExecuteScalar();
                return value != null && Convert.ToInt32(value) == 1;
            }
        }
        public void Delete(string table, int id)
        {
            if (!HoSoSachDAL.IsSupported(table)) throw new ArgumentException("Unsupported table.");
            if (table == "DauSach")
                foreach (var child in new[] { "DauSach_TheLoai", "DauSach_TacGia", "DauSach_TuKhoa" })
                    using (var cmd = Command("DELETE dbo.[" + child + "] WHERE DauSachId=@Id", id)) cmd.ExecuteNonQuery();
            if (table == "PhieuNhapSach")
                using (var cmd = Command("DELETE dbo.ChiTietPhieuNhap WHERE PhieuNhapSachId=@Id", id)) cmd.ExecuteNonQuery();
            using (var cmd = Command("DELETE dbo.[" + table + "] WHERE Id=@Id", id)) cmd.ExecuteNonQuery();
        }
        public void SetStatus(string table, int id, int status)
        {
            if (!HoSoSachDAL.IsSupported(table) || table == "PhieuNhapSach") throw new ArgumentException("Unsupported status.");
            using (var cmd = Command("UPDATE dbo.[" + table + "] SET TrangThai=@Status WHERE Id=@Id", id))
            { cmd.Parameters.AddWithValue("@Status", status); cmd.ExecuteNonQuery(); }
        }
        public bool CanAssignPosition(int id, int? position)
        {
            if (!position.HasValue) return true;
            using (var cmd = Command("SELECT COUNT(*) FROM dbo.ViTriSach v WITH (HOLDLOCK) WHERE v.Id=@Position AND ((v.TrangThai=1 AND v.DaChuanHoa=1) OR EXISTS(SELECT 1 FROM dbo.BanSach b WHERE b.Id=@Id AND b.ViTriSachId=v.Id))", id))
            { cmd.Parameters.AddWithValue("@Position",position.Value); return Convert.ToInt32(cmd.ExecuteScalar())>0; }
        }
        public void UpdateCopy(int id, string barcode, int? position, string condition, string note)
        {
            var state=Read("BanSach",id);
            if(!state.Exists||state.Status!=(int)BanSachTrangThai.CoSan||state.OpenLoan)
                throw new InvalidOperationException("Chỉ bản sách Có sẵn, không còn lượt mượn chưa trả mới được sửa thông tin.");
            if(!position.HasValue||!CanAssignPosition(id,position))throw new InvalidOperationException("Vị trí không hợp lệ.");
            if(condition!=null&&condition.Trim().Length>100)throw new InvalidOperationException("Tình trạng không được vượt quá 100 ký tự.");
            if(note!=null&&note.Trim().Length>500)throw new InvalidOperationException("Ghi chú không được vượt quá 500 ký tự.");
            // Barcode is system-managed. Editing a copy must never change MaVach.
            using (var cmd = Command("UPDATE dbo.BanSach SET ViTriSachId=@Position,TinhTrang=@Condition,GhiChu=@Note WHERE Id=@Id", id))
            {
                cmd.Parameters.AddWithValue("@Position", (object)position ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Condition", string.IsNullOrWhiteSpace(condition) ? (object)DBNull.Value : condition.Trim());
                cmd.Parameters.AddWithValue("@Note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                cmd.ExecuteNonQuery();
            }
        }
        // Chỉnh sửa quản lý nội bộ: chỉ GhiChu, không đụng trạng thái/vị trí/tình trạng vật lý.
        // Được gọi trong transaction Serializable của HoSoSachDAL.Execute.
        public void UpdateBorrowedCopyNote(int id, string note)
        {
            var state = Read("BanSach", id);
            if (!state.Exists || state.Status != (int)BanSachTrangThai.DangMuon || !state.OpenLoan)
                throw new InvalidOperationException("Bản sách không còn ở trạng thái Đang mượn. Vui lòng tải lại.");
            if (note != null && note.Trim().Length > 500)
                throw new InvalidOperationException("Ghi chú không được vượt quá 500 ký tự.");
            using (var cmd = Command("UPDATE dbo.BanSach SET GhiChu=@Note WHERE Id=@Id AND TrangThai=@Borrowed", id))
            {
                cmd.Parameters.AddWithValue("@Note", string.IsNullOrWhiteSpace(note) ? (object)DBNull.Value : note.Trim());
                cmd.Parameters.AddWithValue("@Borrowed", (byte)BanSachTrangThai.DangMuon);
                if (cmd.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Trạng thái bản sách đã thay đổi. Vui lòng tải lại.");
            }
        }
        public void CheckCopySnapshot(int id, string expected)
        { DauVetBanGhi.Check(_cn,_tx,"BanSach",id,expected); }
    }
}
