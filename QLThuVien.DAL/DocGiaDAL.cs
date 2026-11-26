using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;

namespace QLThuVien.DAL.QuanLyDocGia
{
    public class DocGiaDAL
    {
        private static object DbValue(object value)
        {
            return value ?? DBNull.Value;
        }

        private static DataTable Table(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                da.Fill(dt);
            }
            return dt;
        }

        public DataTable LayDanhSachDocGia(string tuKhoa, int trangThaiDocGia, string trangThaiTaiKhoan)
        {
            tuKhoa = (tuKhoa ?? string.Empty).Trim();
            trangThaiTaiKhoan = (trangThaiTaiKhoan ?? string.Empty).Trim().ToUpperInvariant();
            return Table(@"SELECT dg.Id,dg.NguoiDungId,dg.MaDocGia,dg.HoTen,dg.SoDienThoai,dg.Email,dg.TrangThai,
 ndTaiKhoan.TenDangNhap AS TenDangNhapTaiKhoan,ndTaiKhoan.TrangThai AS TrangThaiTaiKhoan,
 td.Id AS TheDocGiaId,td.SoThe,td.NgayHetHan,td.TrangThai AS TrangThaiThe,
 CASE WHEN dg.NguoiDungId IS NULL THEN N'Chưa có'
      WHEN ndTaiKhoan.TrangThai=0 THEN N'Đã khóa'
      ELSE N'Đã có' END AS TrangThaiTaiKhoanHienThi,
 CASE WHEN td.Id IS NULL THEN N'Chưa cấp'
      WHEN td.TrangThai=1 THEN N'Đang hoạt động'
      ELSE N'Bị khóa' END AS TrangThaiTheHienThi
FROM dbo.DocGia dg
LEFT JOIN dbo.NguoiDung ndTaiKhoan ON ndTaiKhoan.Id=dg.NguoiDungId
LEFT JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id
WHERE (@Q=N'' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~' OR ISNULL(dg.SoDienThoai,N'') LIKE @Like ESCAPE N'~' OR ISNULL(dg.Email,N'') LIKE @Like ESCAPE N'~' OR ISNULL(td.SoThe,N'') LIKE @Like ESCAPE N'~')
  AND (@TTDG=-1 OR dg.TrangThai=@TTDG)
  AND (@TTTK=N'' OR
       (@TTTK=N'CO' AND dg.NguoiDungId IS NOT NULL AND ndTaiKhoan.TrangThai=1) OR
       (@TTTK=N'KHOA' AND dg.NguoiDungId IS NOT NULL AND ndTaiKhoan.TrangThai=0) OR
       (@TTTK=N'CHUA' AND dg.NguoiDungId IS NULL))
ORDER BY dg.Id DESC",
                new SqlParameter("@Q", tuKhoa), new SqlParameter("@Like", PhanTrangDAL.ContainsPattern(tuKhoa)),
                new SqlParameter("@TTDG", trangThaiDocGia), new SqlParameter("@TTTK", trangThaiTaiKhoan));
        }

        public PagedDataTableResult LayDanhSachDocGiaPage(string tuKhoa, int trangThaiDocGia, string trangThaiTaiKhoan, int pageNumber, int pageSize)
        {
            tuKhoa=(tuKhoa??string.Empty).Trim();
            trangThaiTaiKhoan=(trangThaiTaiKhoan??string.Empty).Trim().ToUpperInvariant();
            const string fromAndFilters = @"
FROM dbo.DocGia dg
LEFT JOIN dbo.NguoiDung ndTaiKhoan ON ndTaiKhoan.Id=dg.NguoiDungId
OUTER APPLY(SELECT TOP 1 t.Id,t.SoThe,t.NgayHetHan,t.TrangThai FROM dbo.TheDocGia t WHERE t.DocGiaId=dg.Id ORDER BY t.Id DESC) td
WHERE (@Q=N'' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~' OR ISNULL(dg.SoDienThoai,N'') LIKE @Like ESCAPE N'~' OR ISNULL(dg.Email,N'') LIKE @Like ESCAPE N'~' OR ISNULL(td.SoThe,N'') LIKE @Like ESCAPE N'~')
AND (@TTDG=-1 OR dg.TrangThai=@TTDG)
AND (@TTTK=N'' OR
     (@TTTK=N'LIEN_KET' AND dg.NguoiDungId IS NOT NULL) OR
     (@TTTK=N'CO' AND dg.NguoiDungId IS NOT NULL AND ndTaiKhoan.TrangThai=1) OR
     (@TTTK=N'KHOA' AND dg.NguoiDungId IS NOT NULL AND ndTaiKhoan.TrangThai=0) OR
     (@TTTK=N'CHUA' AND dg.NguoiDungId IS NULL))";
            const string countSql = "SELECT COUNT(*)" + fromAndFilters;
            const string dataSql = @"SELECT dg.Id,dg.NguoiDungId,dg.MaDocGia,dg.HoTen,dg.SoDienThoai,dg.Email,dg.TrangThai,
 ndTaiKhoan.TenDangNhap AS TenDangNhapTaiKhoan,ndTaiKhoan.TrangThai AS TrangThaiTaiKhoan,
 td.Id AS TheDocGiaId,td.SoThe,td.NgayHetHan,td.TrangThai AS TrangThaiThe,
 CASE WHEN dg.NguoiDungId IS NULL THEN N'Chưa có' WHEN ndTaiKhoan.TrangThai=0 THEN N'Đã khóa' ELSE N'Đã có' END AS TrangThaiTaiKhoanHienThi,
 CASE WHEN td.Id IS NULL THEN N'Chưa cấp' WHEN td.TrangThai=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiTheHienThi" + fromAndFilters + @"
ORDER BY dg.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,new SqlParameter("@Q",tuKhoa),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(tuKhoa)),new SqlParameter("@TTDG",trangThaiDocGia),new SqlParameter("@TTTK",trangThaiTaiKhoan));
        }

        public DataTable LayDocGiaChiTiet(int docGiaId)
        {
            return Table(@"SELECT dg.Id,dg.NguoiDungId,dg.MaDocGia,dg.HoTen,dg.NgaySinh,dg.GioiTinh,dg.SoDienThoai,dg.Email,dg.DiaChi,dg.TrangThai,dg.NgayTao,
 ndTaiKhoan.TenDangNhap AS TenDangNhapTaiKhoan,ndTaiKhoan.TrangThai AS TrangThaiTaiKhoan,
 CASE WHEN dg.NguoiDungId IS NULL THEN N'Chưa có' WHEN ndTaiKhoan.TrangThai=0 THEN N'Đã khóa' ELSE N'Đã có' END AS TrangThaiTaiKhoanHienThi,
 td.Id AS TheDocGiaId,td.SoThe,td.NgayCap,td.NgayHetHan,td.TrangThai AS TrangThaiThe,td.NguoiCapId,td.GhiChu,
 nd.HoTen AS NguoiCap,
 CASE WHEN td.Id IS NULL THEN N'Chưa cấp' WHEN td.TrangThai=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiTheHienThi,
 lsDg.LyDo AS LyDoNgungDocGia,lsDg.NgayThayDoi AS NgayNgungDocGia,ndDg.HoTen AS NguoiThucHienNgungDocGia,
 lsThe.LyDo AS LyDoNgungThe,lsThe.ThoiGianThucHien AS NgayNgungThe,ndThe.HoTen AS NguoiThucHienNgungThe
FROM dbo.DocGia dg
LEFT JOIN dbo.NguoiDung ndTaiKhoan ON ndTaiKhoan.Id=dg.NguoiDungId
LEFT JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id
LEFT JOIN dbo.NguoiDung nd ON nd.Id=td.NguoiCapId
OUTER APPLY (SELECT TOP 1 l.LyDo,l.NgayThayDoi,l.NguoiThucHienId FROM dbo.LichSuTrangThaiDocGia l WHERE l.DocGiaId=dg.Id AND l.TrangThaiMoi=0 ORDER BY l.NgayThayDoi DESC,l.Id DESC) lsDg
LEFT JOIN dbo.NguoiDung ndDg ON ndDg.Id=lsDg.NguoiThucHienId
OUTER APPLY (SELECT TOP 1 l.LyDo,l.ThoiGianThucHien,l.NguoiThucHienId FROM dbo.LichSuTheDocGia l WHERE l.TheDocGiaId=td.Id AND l.TrangThaiMoi=0 ORDER BY l.ThoiGianThucHien DESC,l.Id DESC) lsThe
LEFT JOIN dbo.NguoiDung ndThe ON ndThe.Id=lsThe.NguoiThucHienId
WHERE dg.Id=@Id", new SqlParameter("@Id", docGiaId));
        }

        public bool EmailDocGiaTonTai(string email, int? boQuaDocGiaId = null)
        {
            email = (email ?? string.Empty).Trim();
            if (email.Length == 0) return false;
            string sql = @"SELECT COUNT(1) FROM dbo.DocGia
WHERE LOWER(LTRIM(RTRIM(ISNULL(Email,N''))))=LOWER(@Email)" + (boQuaDocGiaId.HasValue ? " AND Id<>@Id" : string.Empty);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                if (boQuaDocGiaId.HasValue) cmd.Parameters.Add("@Id", SqlDbType.Int).Value = boQuaDocGiaId.Value;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public bool SoDienThoaiDocGiaTonTai(string soDienThoai, int? boQuaDocGiaId = null)
        {
            soDienThoai = (soDienThoai ?? string.Empty).Trim();
            if (soDienThoai.Length == 0) return false;
            string sql = @"SELECT COUNT(1) FROM dbo.DocGia
WHERE LTRIM(RTRIM(ISNULL(SoDienThoai,N'')))=@SDT" + (boQuaDocGiaId.HasValue ? " AND Id<>@Id" : string.Empty);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@SDT", SqlDbType.NVarChar, 20).Value = soDienThoai;
                if (boQuaDocGiaId.HasValue) cmd.Parameters.Add("@Id", SqlDbType.Int).Value = boQuaDocGiaId.Value;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public OperationResult ThemDocGia(string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email, string diaChi, int? nguoiThucHienId)
        {
            try
            {
                sdt = (sdt ?? string.Empty).Trim();
                email = (email ?? string.Empty).Trim();
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        using (var checkEmail = new SqlCommand(@"SELECT COUNT(1) FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK)
WHERE LOWER(LTRIM(RTRIM(ISNULL(Email,N''))))=LOWER(@Email)", cn, tx))
                        {
                            checkEmail.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                            if (Convert.ToInt32(checkEmail.ExecuteScalar()) > 0) throw new InvalidOperationException("DOCGIA_EMAIL_EXISTS");
                        }
                        using (var checkPhone = new SqlCommand(@"SELECT COUNT(1) FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK)
WHERE LTRIM(RTRIM(ISNULL(SoDienThoai,N'')))=@SDT", cn, tx))
                        {
                            checkPhone.Parameters.Add("@SDT", SqlDbType.NVarChar, 20).Value = sdt;
                            if (Convert.ToInt32(checkPhone.ExecuteScalar()) > 0) throw new InvalidOperationException("DOCGIA_PHONE_EXISTS");
                        }

                        int docGiaId;
                        string maTam = "TMP" + Guid.NewGuid().ToString("N");
                        using (var cmd = new SqlCommand(@"INSERT INTO dbo.DocGia(NguoiDungId,MaDocGia,HoTen,NgaySinh,GioiTinh,SoDienThoai,Email,DiaChi,TrangThai)
OUTPUT INSERTED.Id VALUES(NULL,@Ma,@HoTen,@NgaySinh,@GioiTinh,@SDT,@Email,@DiaChi,1)", cn, tx))
                        {
                            cmd.Parameters.Add("@Ma", SqlDbType.NVarChar, 50).Value = maTam;
                            cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 150).Value = hoTen;
                            cmd.Parameters.Add("@NgaySinh", SqlDbType.Date).Value = DbValue(ngaySinh.HasValue ? (object)ngaySinh.Value.Date : null);
                            cmd.Parameters.Add("@GioiTinh", SqlDbType.TinyInt).Value = DbValue(gioiTinh);
                            cmd.Parameters.Add("@SDT", SqlDbType.NVarChar, 20).Value = sdt;
                            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                            cmd.Parameters.Add("@DiaChi", SqlDbType.NVarChar, 300).Value = string.IsNullOrWhiteSpace(diaChi) ? (object)DBNull.Value : diaChi.Trim();
                            docGiaId = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        string maDocGia = "DG" + docGiaId.ToString("D6");
                        using (var cmd = new SqlCommand("UPDATE dbo.DocGia SET MaDocGia=@Ma WHERE Id=@Id", cn, tx))
                        {
                            cmd.Parameters.Add("@Ma", SqlDbType.NVarChar, 50).Value = maDocGia;
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = docGiaId;
                            cmd.ExecuteNonQuery();
                        }

                        DateTime ngayCap = DateTime.Today;
                        DateTime ngayHetHan = ngayCap.AddYears(1);
                        int theId;
                        string soTheTam = "TMP" + Guid.NewGuid().ToString("N");
                        using (var card = new SqlCommand(@"INSERT INTO dbo.TheDocGia(DocGiaId,SoThe,NgayCap,NgayHetHan,TrangThai,NguoiCapId,GhiChu)
OUTPUT INSERTED.Id VALUES(@DocGiaId,@SoThe,@NgayCap,@NgayHetHan,1,@NguoiCapId,NULL)", cn, tx))
                        {
                            card.Parameters.Add("@DocGiaId", SqlDbType.Int).Value = docGiaId;
                            card.Parameters.Add("@SoThe", SqlDbType.NVarChar, 50).Value = soTheTam;
                            card.Parameters.Add("@NgayCap", SqlDbType.Date).Value = ngayCap;
                            card.Parameters.Add("@NgayHetHan", SqlDbType.Date).Value = ngayHetHan;
                            card.Parameters.Add("@NguoiCapId", SqlDbType.Int).Value = DbValue(nguoiThucHienId);
                            theId = Convert.ToInt32(card.ExecuteScalar());
                        }
                        string soThe = "THE" + theId.ToString("D4");
                        using (var renameCard = new SqlCommand("UPDATE dbo.TheDocGia SET SoThe=@SoThe WHERE Id=@Id", cn, tx))
                        {
                            renameCard.Parameters.Add("@SoThe", SqlDbType.NVarChar, 50).Value = soThe;
                            renameCard.Parameters.Add("@Id", SqlDbType.Int).Value = theId;
                            renameCard.ExecuteNonQuery();
                        }
                        using (var log = new SqlCommand(@"INSERT INTO dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanMoi,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@TheId,1,@NgayHetHan,1,N'Cấp thẻ tự động khi tạo độc giả',@NguoiThucHienId)", cn, tx))
                        {
                            log.Parameters.Add("@TheId", SqlDbType.Int).Value = theId;
                            log.Parameters.Add("@NgayHetHan", SqlDbType.Date).Value = ngayHetHan;
                            log.Parameters.Add("@NguoiThucHienId", SqlDbType.Int).Value = DbValue(nguoiThucHienId);
                            log.ExecuteNonQuery();
                        }

                        tx.Commit();
                        return OperationResult.Ok("Thêm độc giả thành công: " + maDocGia + " • Thẻ: " + soThe);
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                if (ex.Message == "DOCGIA_EMAIL_EXISTS") return OperationResult.Fail("Đã tồn tại độc giả sử dụng email này.", "DOCGIA_EMAIL_EXISTS");
                if (ex.Message == "DOCGIA_PHONE_EXISTS") return OperationResult.Fail("Đã tồn tại độc giả sử dụng số điện thoại này.", "DOCGIA_PHONE_EXISTS");
                return OperationResult.Fail("Không thể thêm độc giả lúc này. Vui lòng thử lại.");
            }
            catch (Exception) { return OperationResult.Fail("Không thể thêm độc giả hoặc cấp thẻ lúc này. Dữ liệu chưa được lưu. Vui lòng thử lại."); }
        }

        public OperationResult CapNhatDocGia(int id, string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email, string diaChi)
        {
            try
            {
                sdt = (sdt ?? string.Empty).Trim();
                email = (email ?? string.Empty).Trim();
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        using (var checkEmail = new SqlCommand(@"SELECT COUNT(1) FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK)
WHERE Id<>@Id AND LOWER(LTRIM(RTRIM(ISNULL(Email,N''))))=LOWER(@Email)", cn, tx))
                        {
                            checkEmail.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                            checkEmail.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                            if (Convert.ToInt32(checkEmail.ExecuteScalar()) > 0) throw new InvalidOperationException("DOCGIA_EMAIL_EXISTS");
                        }
                        using (var checkPhone = new SqlCommand(@"SELECT COUNT(1) FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK)
WHERE Id<>@Id AND LTRIM(RTRIM(ISNULL(SoDienThoai,N'')))=@SDT", cn, tx))
                        {
                            checkPhone.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                            checkPhone.Parameters.Add("@SDT", SqlDbType.NVarChar, 20).Value = sdt;
                            if (Convert.ToInt32(checkPhone.ExecuteScalar()) > 0) throw new InvalidOperationException("DOCGIA_PHONE_EXISTS");
                        }
                        using (var cmd = new SqlCommand(@"UPDATE dbo.DocGia SET HoTen=@HoTen,NgaySinh=@NgaySinh,GioiTinh=@GioiTinh,SoDienThoai=@SDT,Email=@Email,DiaChi=@DiaChi WHERE Id=@Id", cn, tx))
                        {
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                            cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 150).Value = hoTen;
                            cmd.Parameters.Add("@NgaySinh", SqlDbType.Date).Value = DbValue(ngaySinh.HasValue ? (object)ngaySinh.Value.Date : null);
                            cmd.Parameters.Add("@GioiTinh", SqlDbType.TinyInt).Value = DbValue(gioiTinh);
                            cmd.Parameters.Add("@SDT", SqlDbType.NVarChar, 20).Value = sdt;
                            cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                            cmd.Parameters.Add("@DiaChi", SqlDbType.NVarChar, 300).Value = string.IsNullOrWhiteSpace(diaChi) ? (object)DBNull.Value : diaChi.Trim();
                            if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("DOCGIA_NOT_FOUND");
                        }
                        tx.Commit();
                        return OperationResult.Ok("Cập nhật độc giả thành công.");
                    }
                }
            }
            catch (InvalidOperationException ex)
            {
                if (ex.Message == "DOCGIA_EMAIL_EXISTS") return OperationResult.Fail("Email đã được sử dụng cho độc giả khác.", "DOCGIA_EMAIL_EXISTS");
                if (ex.Message == "DOCGIA_PHONE_EXISTS") return OperationResult.Fail("Số điện thoại đã được sử dụng cho độc giả khác.", "DOCGIA_PHONE_EXISTS");
                if (ex.Message == "DOCGIA_NOT_FOUND") return OperationResult.Fail("Không tìm thấy độc giả.");
                return OperationResult.Fail("Không thể cập nhật độc giả lúc này. Vui lòng thử lại.");
            }
            catch (Exception) { return OperationResult.Fail("Không thể cập nhật độc giả lúc này. Vui lòng thử lại."); }
        }

        public bool CoSachDangMuon(int docGiaId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.PhieuMuon pm JOIN dbo.TheDocGia td ON td.Id=pm.TheDocGiaId
JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id
WHERE td.DocGiaId=@Id AND tr.Id IS NULL", cn))
            { cmd.Parameters.AddWithValue("@Id", docGiaId); cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()) > 0; }
        }

        public bool CoNghiepVuDocGia(int docGiaId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.TheDocGia WHERE DocGiaId=@Id)
 OR EXISTS(SELECT 1 FROM dbo.KhoanPhat WHERE DocGiaId=@Id)
 OR EXISTS(SELECT 1 FROM dbo.LichSuTrangThaiDocGia WHERE DocGiaId=@Id)
 OR EXISTS(SELECT 1 FROM dbo.DocGia WHERE Id=@Id AND NguoiDungId IS NOT NULL) THEN 1 ELSE 0 END", cn))
            { cmd.Parameters.AddWithValue("@Id", docGiaId); cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()) == 1; }
        }

        public OperationResult XoaDocGia(int docGiaId)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                using (var cmd = new SqlCommand("DELETE FROM dbo.DocGia WHERE Id=@Id", cn))
                { cmd.Parameters.AddWithValue("@Id", docGiaId); cn.Open(); return cmd.ExecuteNonQuery() > 0 ? OperationResult.Ok("Đã xóa độc giả.") : OperationResult.Fail("Không tìm thấy độc giả."); }
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult NgungHoatDongDocGia(int docGiaId, string lyDo, int? nguoiThucHienId)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        byte oldStatus;
                        using (var q = new SqlCommand("SELECT TrangThai FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                        {
                            q.Parameters.AddWithValue("@Id", docGiaId);
                            var value = q.ExecuteScalar();
                            if (value == null) throw new Exception("Không tìm thấy độc giả.");
                            oldStatus = Convert.ToByte(value);
                        }
                        if (oldStatus == 0) throw new Exception("Độc giả đã ngừng hoạt động.");

                        using (var cmd = new SqlCommand("UPDATE dbo.DocGia SET TrangThai=0 WHERE Id=@Id", cn, tx))
                        { cmd.Parameters.AddWithValue("@Id", docGiaId); cmd.ExecuteNonQuery(); }

                        using (var log = new SqlCommand(@"INSERT INTO dbo.LichSuTrangThaiDocGia(DocGiaId,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@Id,@Cu,0,@LyDo,@U)", cn, tx))
                        {
                            log.Parameters.AddWithValue("@Id", docGiaId); log.Parameters.AddWithValue("@Cu", oldStatus);
                            log.Parameters.AddWithValue("@LyDo", lyDo); log.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); log.ExecuteNonQuery();
                        }

                        string cardReason = "Độc giả ngừng hoạt động: " + lyDo;
                        if (cardReason.Length > 500) cardReason = cardReason.Substring(0, 500);
                        using (var logCards = new SqlCommand(@"INSERT INTO dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
SELECT Id,3,1,0,@LyDo,@U FROM dbo.TheDocGia WHERE DocGiaId=@Id AND TrangThai=1", cn, tx))
                        {
                            logCards.Parameters.AddWithValue("@Id", docGiaId); logCards.Parameters.AddWithValue("@LyDo", cardReason);
                            logCards.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); logCards.ExecuteNonQuery();
                        }
                        using (var cards = new SqlCommand("UPDATE dbo.TheDocGia SET TrangThai=0 WHERE DocGiaId=@Id AND TrangThai=1", cn, tx))
                        { cards.Parameters.AddWithValue("@Id", docGiaId); cards.ExecuteNonQuery(); }

                        tx.Commit();
                        return OperationResult.Ok("Đã ngừng hoạt động độc giả và các thẻ đang hoạt động liên quan.");
                    }
                }
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult KichHoatLaiDocGia(int docGiaId, int? nguoiThucHienId)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        byte oldStatus;
                        using (var q = new SqlCommand("SELECT TrangThai FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                        {
                            q.Parameters.AddWithValue("@Id", docGiaId);
                            var value = q.ExecuteScalar();
                            if (value == null) throw new Exception("Không tìm thấy độc giả.");
                            oldStatus = Convert.ToByte(value);
                        }
                        if (oldStatus == 1) throw new Exception("Độc giả đang hoạt động.");
                        using (var cmd = new SqlCommand("UPDATE dbo.DocGia SET TrangThai=1 WHERE Id=@Id", cn, tx))
                        { cmd.Parameters.AddWithValue("@Id", docGiaId); cmd.ExecuteNonQuery(); }
                        using (var log = new SqlCommand(@"INSERT INTO dbo.LichSuTrangThaiDocGia(DocGiaId,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@Id,@Cu,1,N'Kích hoạt lại độc giả',@U)", cn, tx))
                        { log.Parameters.AddWithValue("@Id", docGiaId); log.Parameters.AddWithValue("@Cu", oldStatus); log.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); log.ExecuteNonQuery(); }

                        using (var logCards = new SqlCommand(@"INSERT INTO dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
SELECT Id,4,0,1,N'Kích hoạt lại cùng độc giả',@U FROM dbo.TheDocGia WHERE DocGiaId=@Id AND TrangThai=0", cn, tx))
                        {
                            logCards.Parameters.AddWithValue("@Id", docGiaId);
                            logCards.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId));
                            logCards.ExecuteNonQuery();
                        }
                        using (var cards = new SqlCommand("UPDATE dbo.TheDocGia SET TrangThai=1 WHERE DocGiaId=@Id AND TrangThai=0", cn, tx))
                        { cards.Parameters.AddWithValue("@Id", docGiaId); cards.ExecuteNonQuery(); }

                        tx.Commit();
                        return OperationResult.Ok("Đã kích hoạt lại độc giả và thẻ thư viện liên quan.");
                    }
                }
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public List<LookupItem> LayDocGiaChuaCoThe()
        {
            var list = new List<LookupItem>();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT dg.Id,dg.MaDocGia+N' - '+dg.HoTen FROM dbo.DocGia dg LEFT JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id WHERE dg.TrangThai=1 AND td.Id IS NULL ORDER BY dg.HoTen", cn))
            {
                cn.Open(); using (var rd = cmd.ExecuteReader()) while (rd.Read()) list.Add(new LookupItem { Id = rd.GetInt32(0), Text = rd.GetString(1) });
            }
            return list;
        }

        public DataTable LayTheDocGia(string tuKhoa, string trangThai, string thoiHan)
        {
            tuKhoa = (tuKhoa ?? string.Empty).Trim(); trangThai = (trangThai ?? string.Empty).Trim().ToUpperInvariant(); thoiHan = (thoiHan ?? string.Empty).Trim().ToUpperInvariant();
            return Table(@"SELECT td.Id,td.DocGiaId,td.SoThe,dg.MaDocGia,dg.HoTen,td.NgayCap,td.NgayHetHan,td.TrangThai,td.GhiChu,
 CASE WHEN td.TrangThai=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiHienThi
FROM dbo.TheDocGia td JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
WHERE (@Q=N'' OR td.SoThe LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~')
AND (@TT=N'' OR (@TT=N'HOATDONG' AND td.TrangThai=1) OR (@TT=N'NGUNG' AND td.TrangThai=0))
AND (@TH=N'' OR (@TH=N'7' AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND td.NgayHetHan<=DATEADD(DAY,7,CAST(GETDATE() AS DATE)))
 OR (@TH=N'30' AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND td.NgayHetHan<=DATEADD(DAY,30,CAST(GETDATE() AS DATE)))
 OR (@TH=N'HETHAN' AND td.NgayHetHan<CAST(GETDATE() AS DATE)))
ORDER BY td.Id DESC", new SqlParameter("@Q", tuKhoa), new SqlParameter("@Like", PhanTrangDAL.ContainsPattern(tuKhoa)), new SqlParameter("@TT", trangThai), new SqlParameter("@TH", thoiHan));
        }


        public PagedDataTableResult LayTheDocGiaPage(string tuKhoa,string trangThai,string thoiHan,int pageNumber,int pageSize)
        {
            tuKhoa=(tuKhoa??string.Empty).Trim();trangThai=(trangThai??string.Empty).Trim().ToUpperInvariant();thoiHan=(thoiHan??string.Empty).Trim().ToUpperInvariant();
            const string countSql=@"SELECT COUNT(*) FROM dbo.TheDocGia td JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
WHERE (@Q=N'' OR td.SoThe LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~')
AND (@TT=N'' OR (@TT=N'HOATDONG' AND td.TrangThai=1) OR (@TT=N'NGUNG' AND td.TrangThai=0))
AND (@TH=N'' OR (@TH=N'7' AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND td.NgayHetHan<=DATEADD(DAY,7,CAST(GETDATE() AS DATE)))
 OR (@TH=N'30' AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND td.NgayHetHan<=DATEADD(DAY,30,CAST(GETDATE() AS DATE))) OR (@TH=N'HETHAN' AND td.NgayHetHan<CAST(GETDATE() AS DATE)))";
            const string dataSql=@"SELECT td.Id,td.DocGiaId,td.SoThe,dg.MaDocGia,dg.HoTen,td.NgayCap,td.NgayHetHan,td.TrangThai,td.GhiChu,
 CASE WHEN td.TrangThai=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiHienThi
FROM dbo.TheDocGia td JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
WHERE (@Q=N'' OR td.SoThe LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~')
AND (@TT=N'' OR (@TT=N'HOATDONG' AND td.TrangThai=1) OR (@TT=N'NGUNG' AND td.TrangThai=0))
AND (@TH=N'' OR (@TH=N'7' AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND td.NgayHetHan<=DATEADD(DAY,7,CAST(GETDATE() AS DATE)))
 OR (@TH=N'30' AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND td.NgayHetHan<=DATEADD(DAY,30,CAST(GETDATE() AS DATE))) OR (@TH=N'HETHAN' AND td.NgayHetHan<CAST(GETDATE() AS DATE)))
ORDER BY td.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,new SqlParameter("@Q",tuKhoa),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(tuKhoa)),new SqlParameter("@TT",trangThai),new SqlParameter("@TH",thoiHan));
        }

        public DataTable LayTheChiTiet(int theId)
        {
            return Table(@"SELECT td.Id,td.DocGiaId,td.SoThe,td.NgayCap,td.NgayHetHan,td.TrangThai,td.GhiChu,dg.MaDocGia,dg.HoTen,dg.TrangThai AS TrangThaiDocGia,nd.HoTen AS NguoiCap,
CASE WHEN td.TrangThai=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiHienThi,
ls.LyDo AS LyDoNgung,ls.ThoiGianThucHien AS NgayNgung,ndls.HoTen AS NguoiThucHienNgung
FROM dbo.TheDocGia td JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId LEFT JOIN dbo.NguoiDung nd ON nd.Id=td.NguoiCapId
OUTER APPLY (SELECT TOP 1 l.LyDo,l.ThoiGianThucHien,l.NguoiThucHienId FROM dbo.LichSuTheDocGia l WHERE l.TheDocGiaId=td.Id AND l.TrangThaiMoi=0 ORDER BY l.ThoiGianThucHien DESC,l.Id DESC) ls
LEFT JOIN dbo.NguoiDung ndls ON ndls.Id=ls.NguoiThucHienId WHERE td.Id=@Id", new SqlParameter("@Id", theId));
        }

        public OperationResult CapThe(int docGiaId, DateTime ngayCap, DateTime ngayHetHan, string ghiChu, int? nguoiThucHienId)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                { cn.Open(); using (var tx = cn.BeginTransaction())
                    {
                        int theId;
                        using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.TheDocGia WHERE DocGiaId=@D", cn, tx))
                        { check.Parameters.AddWithValue("@D", docGiaId); if (Convert.ToInt32(check.ExecuteScalar()) > 0) throw new Exception("Độc giả này đã có thẻ thư viện."); }
                        using (var checkReader = new SqlCommand("SELECT TrangThai FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK) WHERE Id=@D", cn, tx))
                        { checkReader.Parameters.AddWithValue("@D", docGiaId); var status = checkReader.ExecuteScalar(); if (status == null) throw new Exception("Không tìm thấy độc giả."); if (Convert.ToByte(status) != 1) throw new Exception("Chỉ có thể cấp thẻ cho độc giả đang hoạt động."); }
                        string soTheTam = "TMP" + Guid.NewGuid().ToString("N");
                        using (var cmd = new SqlCommand(@"INSERT INTO dbo.TheDocGia(DocGiaId,SoThe,NgayCap,NgayHetHan,TrangThai,NguoiCapId,GhiChu)
OUTPUT INSERTED.Id VALUES(@D,@S,@C,@H,1,@U,@G)", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@D", docGiaId); cmd.Parameters.AddWithValue("@S", soTheTam); cmd.Parameters.AddWithValue("@C", ngayCap.Date); cmd.Parameters.AddWithValue("@H", ngayHetHan.Date);
                            cmd.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); cmd.Parameters.AddWithValue("@G", string.IsNullOrWhiteSpace(ghiChu) ? (object)DBNull.Value : ghiChu.Trim());
                            theId = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        string soThe = "THE" + theId.ToString("D4");
                        using (var ren = new SqlCommand("UPDATE dbo.TheDocGia SET SoThe=@S WHERE Id=@Id", cn, tx))
                        { ren.Parameters.AddWithValue("@S", soThe); ren.Parameters.AddWithValue("@Id", theId); ren.ExecuteNonQuery(); }
                        using (var log = new SqlCommand(@"INSERT INTO dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanMoi,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@Id,1,@H,1,N'Cấp thẻ mới',@U)", cn, tx))
                        { log.Parameters.AddWithValue("@Id", theId); log.Parameters.AddWithValue("@H", ngayHetHan.Date); log.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); log.ExecuteNonQuery(); }
                        tx.Commit(); return OperationResult.Ok("Cấp thẻ thành công: " + soThe);
                    }
                }
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult CapNhatGhiChuThe(int theId, string ghiChu)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                using (var cmd = new SqlCommand("UPDATE dbo.TheDocGia SET GhiChu=@G WHERE Id=@Id", cn))
                {
                    cmd.Parameters.AddWithValue("@Id", theId);
                    cmd.Parameters.AddWithValue("@G", string.IsNullOrWhiteSpace(ghiChu) ? (object)DBNull.Value : ghiChu.Trim());
                    cn.Open();
                    return cmd.ExecuteNonQuery() > 0 ? OperationResult.Ok("Đã cập nhật ghi chú thẻ.") : OperationResult.Fail("Không tìm thấy thẻ.");
                }
            }
            catch (Exception) { return OperationResult.Fail("Không thể cập nhật ghi chú thẻ lúc này. Vui lòng thử lại."); }
        }

        public OperationResult GiaHanThe(int theId, DateTime hanMoi, string lyDo, int? nguoiThucHienId)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                { cn.Open(); using (var tx = cn.BeginTransaction())
                    {
                        DateTime hanCu; byte trangThaiCu;
                        using (var q = new SqlCommand("SELECT NgayHetHan,TrangThai FROM dbo.TheDocGia WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                        { q.Parameters.AddWithValue("@Id", theId); using (var rd = q.ExecuteReader()) { if (!rd.Read()) throw new Exception("Không tìm thấy thẻ."); hanCu = rd.GetDateTime(0); trangThaiCu = rd.GetByte(1); } }
                        using (var cmd = new SqlCommand("UPDATE dbo.TheDocGia SET NgayHetHan=@H WHERE Id=@Id", cn, tx))
                        { cmd.Parameters.AddWithValue("@H", hanMoi.Date); cmd.Parameters.AddWithValue("@Id", theId); cmd.ExecuteNonQuery(); }
                        using (var log = new SqlCommand(@"INSERT INTO dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanCu,NgayHetHanMoi,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@Id,2,@Cu,@Moi,@TC,@TC,@LyDo,@U)", cn, tx))
                        { log.Parameters.AddWithValue("@Id", theId); log.Parameters.AddWithValue("@Cu", hanCu.Date); log.Parameters.AddWithValue("@Moi", hanMoi.Date); log.Parameters.AddWithValue("@TC", trangThaiCu); log.Parameters.AddWithValue("@LyDo", string.IsNullOrWhiteSpace(lyDo) ? (object)DBNull.Value : lyDo.Trim()); log.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); log.ExecuteNonQuery(); }
                        tx.Commit(); return OperationResult.Ok("Gia hạn thẻ thành công. Trạng thái thẻ được giữ nguyên.");
                    }
                }
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public OperationResult DoiTrangThaiThe(int theId, byte trangThaiMoi, string lyDo, int? nguoiThucHienId)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        if (trangThaiMoi != 0 && trangThaiMoi != 1) throw new Exception("Trạng thái thẻ không hợp lệ.");
                        if (trangThaiMoi == 0 && string.IsNullOrWhiteSpace(lyDo)) throw new Exception("Vui lòng nhập lý do ngừng hoạt động.");

                        byte trangThaiTheCu;
                        byte trangThaiDocGiaCu;
                        int docGiaId;
                        using (var q = new SqlCommand(@"SELECT td.TrangThai,td.DocGiaId,dg.TrangThai
FROM dbo.TheDocGia td WITH(UPDLOCK,HOLDLOCK)
JOIN dbo.DocGia dg WITH(UPDLOCK,HOLDLOCK) ON dg.Id=td.DocGiaId
WHERE td.Id=@Id", cn, tx))
                        {
                            q.Parameters.AddWithValue("@Id", theId);
                            using (var rd = q.ExecuteReader())
                            {
                                if (!rd.Read()) throw new Exception("Không tìm thấy thẻ.");
                                trangThaiTheCu = rd.GetByte(0);
                                docGiaId = rd.GetInt32(1);
                                trangThaiDocGiaCu = rd.GetByte(2);
                            }
                        }

                        if (trangThaiTheCu == trangThaiMoi && trangThaiDocGiaCu == trangThaiMoi)
                            throw new Exception(trangThaiMoi == 1 ? "Độc giả và thẻ đang hoạt động." : "Độc giả và thẻ đã ngừng hoạt động.");

                        string reason = string.IsNullOrWhiteSpace(lyDo)
                            ? (trangThaiMoi == 1 ? "Kích hoạt lại độc giả và mở khóa thẻ" : "Ngừng hoạt động độc giả và khóa thẻ")
                            : lyDo.Trim();

                        if (trangThaiTheCu != trangThaiMoi)
                        {
                            using (var cmd = new SqlCommand("UPDATE dbo.TheDocGia SET TrangThai=@T WHERE Id=@Id", cn, tx))
                            { cmd.Parameters.AddWithValue("@T", trangThaiMoi); cmd.Parameters.AddWithValue("@Id", theId); cmd.ExecuteNonQuery(); }
                            byte hanhDong = (byte)(trangThaiMoi == 1 ? 4 : 3);
                            using (var log = new SqlCommand(@"INSERT INTO dbo.LichSuTheDocGia(TheDocGiaId,HanhDong,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@Id,@HD,@Cu,@Moi,@LyDo,@U)", cn, tx))
                            {
                                log.Parameters.AddWithValue("@Id", theId); log.Parameters.AddWithValue("@HD", hanhDong);
                                log.Parameters.AddWithValue("@Cu", trangThaiTheCu); log.Parameters.AddWithValue("@Moi", trangThaiMoi);
                                log.Parameters.AddWithValue("@LyDo", reason); log.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); log.ExecuteNonQuery();
                            }
                        }

                        if (trangThaiDocGiaCu != trangThaiMoi)
                        {
                            using (var reader = new SqlCommand("UPDATE dbo.DocGia SET TrangThai=@T WHERE Id=@Id", cn, tx))
                            { reader.Parameters.AddWithValue("@T", trangThaiMoi); reader.Parameters.AddWithValue("@Id", docGiaId); reader.ExecuteNonQuery(); }
                            using (var readerLog = new SqlCommand(@"INSERT INTO dbo.LichSuTrangThaiDocGia(DocGiaId,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId)
VALUES(@Id,@Cu,@Moi,@LyDo,@U)", cn, tx))
                            {
                                readerLog.Parameters.AddWithValue("@Id", docGiaId); readerLog.Parameters.AddWithValue("@Cu", trangThaiDocGiaCu);
                                readerLog.Parameters.AddWithValue("@Moi", trangThaiMoi); readerLog.Parameters.AddWithValue("@LyDo", reason);
                                readerLog.Parameters.AddWithValue("@U", DbValue(nguoiThucHienId)); readerLog.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        return OperationResult.Ok(trangThaiMoi == 1
                            ? "Đã kích hoạt lại độc giả và mở khóa thẻ thư viện."
                            : "Đã ngừng hoạt động độc giả và khóa thẻ thư viện.");
                    }
                }
            }
            catch (Exception ex) { return OperationResult.Fail(ex.Message); }
        }

        public DataTable LayLichSuTheDocGia(string tuKhoa, int hanhDong, DateTime? tuNgay, DateTime? denNgay)
        {
            tuKhoa = (tuKhoa ?? string.Empty).Trim();
            return Table(@"SELECT ls.Id,td.SoThe,dg.MaDocGia,dg.HoTen,ls.HanhDong,ls.NgayHetHanCu,ls.NgayHetHanMoi,ls.TrangThaiCu,ls.TrangThaiMoi,ls.LyDo,
ISNULL(nd.HoTen,N'—') AS NguoiThucHien,ls.ThoiGianThucHien,
CASE WHEN ls.TrangThaiCu IS NULL THEN N'—' WHEN ls.TrangThaiCu=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiCuText,
CASE WHEN ls.TrangThaiMoi IS NULL THEN N'—' WHEN ls.TrangThaiMoi=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiMoiText
FROM dbo.LichSuTheDocGia ls JOIN dbo.TheDocGia td ON td.Id=ls.TheDocGiaId JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId LEFT JOIN dbo.NguoiDung nd ON nd.Id=ls.NguoiThucHienId
WHERE (@Q=N'' OR td.SoThe LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~')
AND (@HD=0 OR ls.HanhDong=@HD) AND (@Tu IS NULL OR ls.ThoiGianThucHien>=@Tu) AND (@Den IS NULL OR ls.ThoiGianThucHien<DATEADD(DAY,1,@Den))
ORDER BY ls.ThoiGianThucHien DESC",
                new SqlParameter("@Q", tuKhoa), new SqlParameter("@Like", PhanTrangDAL.ContainsPattern(tuKhoa)), new SqlParameter("@HD", hanhDong),
                new SqlParameter("@Tu", DbValue(tuNgay)), new SqlParameter("@Den", DbValue(denNgay)));
        }

        public DataTable LayLichSuTheTheoTheId(int theId)
        {
            return Table(@"SELECT ls.Id,ls.ThoiGianThucHien,
CASE ls.HanhDong WHEN 1 THEN N'Cấp thẻ' WHEN 2 THEN N'Gia hạn' WHEN 3 THEN N'Khóa thẻ' WHEN 4 THEN N'Mở khóa' ELSE N'Khác' END AS HanhDongText,
ls.NgayHetHanCu,ls.NgayHetHanMoi,
CASE WHEN ls.TrangThaiCu IS NULL THEN N'—' WHEN ls.TrangThaiCu=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiCuText,
CASE WHEN ls.TrangThaiMoi IS NULL THEN N'—' WHEN ls.TrangThaiMoi=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END AS TrangThaiMoiText,
ls.LyDo,ISNULL(nd.HoTen,N'—') AS NguoiThucHien
FROM dbo.LichSuTheDocGia ls
LEFT JOIN dbo.NguoiDung nd ON nd.Id=ls.NguoiThucHienId
WHERE ls.TheDocGiaId=@Id
ORDER BY ls.ThoiGianThucHien DESC,ls.Id DESC", new SqlParameter("@Id", theId));
        }

        public DataTable LaySachDangMuonTheoDocGia(int docGiaId)
        {
            return Table(@"SELECT bs.MaBanSach,ds.TieuDe,pm.NgayMuon,ct.HanTra,
CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN N'Quá hạn' ELSE N'Đang mượn' END AS TrangThai
FROM dbo.TheDocGia td JOIN dbo.PhieuMuon pm ON pm.TheDocGiaId=td.Id JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id
JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id
WHERE td.DocGiaId=@Id AND tr.Id IS NULL ORDER BY ct.HanTra", new SqlParameter("@Id", docGiaId));
        }

        public DataTable LayLichSuMuonTraTheoDocGia(int docGiaId)
        {
            return Table(@"SELECT TOP 300 COALESCE(pt.NgayTra,pm.NgayMuon) AS Ngay,CASE WHEN ctr.Id IS NULL THEN N'Mượn' ELSE N'Trả' END AS Loai,ds.TieuDe,
pm.MaPhieuMuon AS NoiDung,CASE WHEN ctr.Id IS NULL THEN N'Đang mượn' ELSE N'Đã trả' END AS TrangThai
FROM dbo.TheDocGia td JOIN dbo.PhieuMuon pm ON pm.TheDocGiaId=td.Id JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id
JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId LEFT JOIN dbo.ChiTietPhieuTra ctr ON ctr.ChiTietPhieuMuonId=ct.Id LEFT JOIN dbo.PhieuTra pt ON pt.Id=ctr.PhieuTraId
WHERE td.DocGiaId=@Id ORDER BY COALESCE(pt.NgayTra,pm.NgayMuon) DESC", new SqlParameter("@Id", docGiaId));
        }

        public DataTable LayKhoanPhatTheoDocGia(int docGiaId)
        {
            return Table(@"SELECT kp.MaKhoanPhat,ISNULL(kp.LoaiPhat,0) LoaiPhat,kp.LyDo,kp.SoTien,kp.NgayTao,kp.TrangThai,kp.LaMienLegacy,
ISNULL(bs.MaBanSach,N'') MaBanSach,ISNULL(ds.TieuDe,N'') TieuDe
FROM dbo.KhoanPhat kp
LEFT JOIN dbo.ChiTietPhieuTra ctr ON ctr.Id=kp.ChiTietPhieuTraId
LEFT JOIN dbo.ChiTietPhieuMuon ctm ON ctm.Id=COALESCE(kp.ChiTietPhieuMuonId,ctr.ChiTietPhieuMuonId)
LEFT JOIN dbo.BanSach bs ON bs.Id=COALESCE(kp.BanSachId,ctm.BanSachId)
LEFT JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
WHERE kp.DocGiaId=@Id ORDER BY kp.NgayTao DESC", new SqlParameter("@Id", docGiaId));
        }
    }
}
