using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;
using QLThuVien.BUS.DungChung;
using QLThuVien.DAL.QuanLyDocGia;
using QLThuVien.ET.DungChung;

namespace QLThuVien.BUS.QuanLyDocGia
{
    public class DocGiaBUS
    {
        private readonly DocGiaDAL _dal = new DocGiaDAL();

        public DataTable LayDanhSach(string tuKhoa, int trangThaiDocGia, string trangThaiTaiKhoan)
        { return _dal.LayDanhSachDocGia(tuKhoa, trangThaiDocGia, trangThaiTaiKhoan); }
        public PagedDataTableResult LayDanhSachPage(string tuKhoa,int trangThaiDocGia,string trangThaiTaiKhoan,int pageNumber,int pageSize)
        { return _dal.LayDanhSachDocGiaPage(tuKhoa,trangThaiDocGia,trangThaiTaiKhoan,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize)); }

        public DataTable LayChiTiet(int docGiaId) { return _dal.LayDocGiaChiTiet(docGiaId); }
        public DataTable LayDangMuon(int docGiaId) { return _dal.LaySachDangMuonTheoDocGia(docGiaId); }
        public DataTable LayLichSuMuonTra(int docGiaId) { return _dal.LayLichSuMuonTraTheoDocGia(docGiaId); }
        public DataTable LayKhoanPhat(int docGiaId) { return _dal.LayKhoanPhatTheoDocGia(docGiaId); }
        public List<LookupItem> LayDocGiaChuaCoThe() { return _dal.LayDocGiaChuaCoThe(); }

        public OperationResult Them(string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email, string diaChi, int? nguoiThucHienId)
        {
            hoTen = ChuanHoaHoTen(hoTen);
            sdt = (sdt ?? string.Empty).Trim();
            email = ChuanHoaEmail(email);
            var v = ValidateDocGia(hoTen, ngaySinh, gioiTinh, sdt, email); if (!v.Success) return v;
            if (_dal.EmailDocGiaTonTai(email)) return OperationResult.Fail("Đã tồn tại độc giả sử dụng email này.", "DOCGIA_EMAIL_EXISTS");
            if (_dal.SoDienThoaiDocGiaTonTai(sdt)) return OperationResult.Fail("Đã tồn tại độc giả sử dụng số điện thoại này.", "DOCGIA_PHONE_EXISTS");
            return _dal.ThemDocGia(hoTen, ngaySinh, gioiTinh, sdt, email, diaChi, nguoiThucHienId);
        }

        public OperationResult Sua(int id, string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email, string diaChi)
        {
            if (id <= 0) return OperationResult.Fail("Độc giả không hợp lệ.");
            hoTen = ChuanHoaHoTen(hoTen);
            sdt = (sdt ?? string.Empty).Trim();
            email = ChuanHoaEmail(email);
            var v = ValidateDocGia(hoTen, ngaySinh, gioiTinh, sdt, email); if (!v.Success) return v;
            if (_dal.EmailDocGiaTonTai(email, id)) return OperationResult.Fail("Email đã được sử dụng cho độc giả khác.", "DOCGIA_EMAIL_EXISTS");
            if (_dal.SoDienThoaiDocGiaTonTai(sdt, id)) return OperationResult.Fail("Số điện thoại đã được sử dụng cho độc giả khác.", "DOCGIA_PHONE_EXISTS");
            return _dal.CapNhatDocGia(id, hoTen, ngaySinh, gioiTinh, sdt, email, diaChi);
        }

        private static OperationResult ValidateDocGia(string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email)
        {
            if (string.IsNullOrWhiteSpace(hoTen)) return OperationResult.Fail("Họ tên là bắt buộc.", "HOTEN_REQUIRED");
            if (hoTen.Length > 150) return OperationResult.Fail("Họ tên tối đa 150 ký tự.", "HOTEN_LENGTH");
            if (!HoTenHopLe(hoTen)) return OperationResult.Fail("Họ tên chỉ nên gồm chữ cái và các dấu tên hợp lệ.", "HOTEN_INVALID");
            if (!ngaySinh.HasValue) return OperationResult.Fail("Ngày sinh là bắt buộc.", "NGAYSINH_REQUIRED");
            string ageError = KiemTraNgaySinh(ngaySinh);
            if (!string.IsNullOrEmpty(ageError)) return OperationResult.Fail(ageError, "NGAYSINH_INVALID");
            if (!gioiTinh.HasValue) return OperationResult.Fail("Vui lòng chọn giới tính.", "GIOITINH_REQUIRED");
            if (gioiTinh.Value < 1 || gioiTinh.Value > 2) return OperationResult.Fail("Giới tính không hợp lệ.", "GIOITINH_INVALID");
            if (string.IsNullOrWhiteSpace(sdt)) return OperationResult.Fail("Số điện thoại là bắt buộc.", "SDT_REQUIRED");
            if (!Regex.IsMatch(sdt, @"^[0-9]+$")) return OperationResult.Fail("Số điện thoại chỉ được chứa chữ số.", "SDT_INVALID_CHARS");
            if (sdt.Length < 10 || sdt.Length > 11) return OperationResult.Fail("Số điện thoại phải gồm từ 10 đến 11 chữ số.", "SDT_LENGTH");
            if (string.IsNullOrWhiteSpace(email)) return OperationResult.Fail("Email là bắt buộc.", "EMAIL_REQUIRED");
            if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$")) return OperationResult.Fail("Email không đúng định dạng.", "EMAIL_INVALID");
            return OperationResult.Ok("Hợp lệ");
        }

        // Single source of truth for Add/Edit and initial library card issuance.
        // AddYears deals with leap-year birthdays consistently with .NET anniversary semantics.
        public static string KiemTraNgaySinh(DateTime? ngaySinh)
        {
            if (!ngaySinh.HasValue) return "Vui lòng chọn ngày sinh.";
            DateTime birth = ngaySinh.Value.Date;
            DateTime today = DateTime.Today;
            if (birth > today) return "Ngày sinh không được lớn hơn ngày hiện tại.";
            if (birth.AddYears(16) > today) return "Độc giả phải từ đủ 16 tuổi.";
            if (birth.AddYears(101) <= today) return "Độ tuổi độc giả không được vượt quá 100 tuổi.";
            return string.Empty;
        }

        private static bool HoTenHopLe(string value)
        {
            bool hasLetter = false;
            foreach (char c in value)
            {
                if (char.IsLetter(c)) { hasLetter = true; continue; }
                if (char.IsWhiteSpace(c) || c == '-' || c == '\'' || c == '’' || c == '.') continue;
                return false;
            }
            return hasLetter;
        }

        private static string ChuanHoaHoTen(string value)
        {
            value = (value ?? string.Empty).Trim();
            return Regex.Replace(value, @"\s+", " ");
        }

        private static string ChuanHoaEmail(string value)
        {
            return (value ?? string.Empty).Trim().ToLowerInvariant();
        }

        public OperationResult Xoa(int docGiaId)
        {
            if (_dal.CoNghiepVuDocGia(docGiaId)) return OperationResult.Fail("Độc giả đã phát sinh thẻ hoặc nghiệp vụ. Không thể xóa cứng; hãy dùng Ngừng hoạt động.");
            return _dal.XoaDocGia(docGiaId);
        }

        public OperationResult NgungHoatDong(int docGiaId, string lyDo, int? nguoiThucHienId)
        {
            if (docGiaId <= 0) return OperationResult.Fail("Độc giả không hợp lệ.");
            if (string.IsNullOrWhiteSpace(lyDo)) return OperationResult.Fail("Vui lòng nhập lý do ngừng hoạt động.");
            lyDo = lyDo.Trim();
            if (lyDo.Length > 500) return OperationResult.Fail("Lý do ngừng hoạt động tối đa 500 ký tự.");
            return _dal.NgungHoatDongDocGia(docGiaId, lyDo, nguoiThucHienId);
        }

        public OperationResult KichHoatLai(int docGiaId, int? nguoiThucHienId)
        {
            if (docGiaId <= 0) return OperationResult.Fail("Độc giả không hợp lệ.");
            return _dal.KichHoatLaiDocGia(docGiaId, nguoiThucHienId);
        }

        public DataTable LayDanhSachThe(string tuKhoa, string trangThai, string thoiHan)
        { return _dal.LayTheDocGia(tuKhoa, trangThai, thoiHan); }
        public PagedDataTableResult LayDanhSachThePage(string tuKhoa,string trangThai,string thoiHan,int pageNumber,int pageSize)
        { return _dal.LayTheDocGiaPage(tuKhoa,trangThai,thoiHan,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize)); }
        public DataTable LayChiTietThe(int theId) { return _dal.LayTheChiTiet(theId); }
        public DataTable LayLichSuThe(string tuKhoa, int hanhDong, DateTime? tuNgay, DateTime? denNgay)
        { return _dal.LayLichSuTheDocGia(tuKhoa, hanhDong, tuNgay, denNgay); }
        public DataTable LayLichSuTheTheoThe(int theId) { return _dal.LayLichSuTheTheoTheId(theId); }

        public OperationResult CapThe(int docGiaId, DateTime ngayCap, DateTime ngayHetHan, string ghiChu, int? nguoiThucHienId)
        {
            if (docGiaId <= 0) return OperationResult.Fail("Vui lòng chọn độc giả.");
            var dg = _dal.LayDocGiaChiTiet(docGiaId);
            if (dg.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy độc giả.");
            if (Convert.ToByte(dg.Rows[0]["TrangThai"]) != 1) return OperationResult.Fail("Chỉ có thể cấp thẻ cho độc giả đang hoạt động.");
            if (dg.Rows[0]["TheDocGiaId"] != DBNull.Value) return OperationResult.Fail("Độc giả này đã có thẻ thư viện.");
            var dob = dg.Rows[0]["NgaySinh"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dg.Rows[0]["NgaySinh"]);
            var ageError = KiemTraNgaySinh(dob);
            if (!string.IsNullOrEmpty(ageError)) return OperationResult.Fail(ageError);
            if (ngayHetHan.Date < ngayCap.Date) return OperationResult.Fail("Ngày hết hạn phải lớn hơn hoặc bằng ngày cấp.");
            if (ngayHetHan.Date <= DateTime.Today) return OperationResult.Fail("Ngày hết hạn phải sau hôm nay.");
            return _dal.CapThe(docGiaId, ngayCap.Date, ngayHetHan.Date, ghiChu, nguoiThucHienId);
        }

        public OperationResult GiaHanThe(int theId, DateTime hanMoi, string lyDo, int? nguoiThucHienId)
        {
            var dt = _dal.LayTheChiTiet(theId); if (dt.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy thẻ.");
            DateTime hanCu = Convert.ToDateTime(dt.Rows[0]["NgayHetHan"]);
            if (hanMoi.Date <= hanCu.Date) return OperationResult.Fail("Hạn mới phải lớn hơn hạn hiện tại.");
            return _dal.GiaHanThe(theId, hanMoi.Date, lyDo, nguoiThucHienId);
        }

        public OperationResult CapTheMacDinh(int docGiaId,string ghiChu,int? nguoiThucHienId)
        {
            DateTime ngayCap=DateTime.Today;
            return CapThe(docGiaId,ngayCap,ngayCap.AddYears(1),ghiChu,nguoiThucHienId);
        }

        public OperationResult GiaHanTheMacDinh(int theId, int? nguoiThucHienId)
        {
            var dt = _dal.LayTheChiTiet(theId); if (dt.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy thẻ.");
            DateTime cu = Convert.ToDateTime(dt.Rows[0]["NgayHetHan"]);
            DateTime moc = cu.Date > DateTime.Today ? cu.Date : DateTime.Today;
            return GiaHanThe(theId, moc.AddYears(1), "Gia hạn thẻ", nguoiThucHienId);
        }

        public OperationResult CapNhatGhiChuThe(int theId, string ghiChu)
        {
            if (theId <= 0) return OperationResult.Fail("Thẻ không hợp lệ.");
            ghiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
            if (ghiChu != null && ghiChu.Length > 500) return OperationResult.Fail("Ghi chú tối đa 500 ký tự.");
            var dt = _dal.LayTheChiTiet(theId);
            if (dt.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy thẻ.");
            return _dal.CapNhatGhiChuThe(theId, ghiChu);
        }

        public OperationResult NgungHoatDongThe(int theId, string lyDo, int? nguoiThucHienId)
        {
            if (theId <= 0) return OperationResult.Fail("Thẻ không hợp lệ.");
            if (string.IsNullOrWhiteSpace(lyDo)) return OperationResult.Fail("Vui lòng nhập lý do khóa thẻ.");
            lyDo = lyDo.Trim();
            if (lyDo.Length > 500) return OperationResult.Fail("Lý do khóa thẻ tối đa 500 ký tự.");
            var dt = _dal.LayTheChiTiet(theId); if (dt.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy thẻ.");
            if (Convert.ToByte(dt.Rows[0]["TrangThai"]) == 0) return OperationResult.Fail("Thẻ đã bị khóa.");
            return _dal.DoiTrangThaiThe(theId, 0, lyDo, nguoiThucHienId);
        }

        public OperationResult KichHoatLaiThe(int theId, int? nguoiThucHienId)
        {
            if (theId <= 0) return OperationResult.Fail("Thẻ không hợp lệ.");
            var dt = _dal.LayTheChiTiet(theId); if (dt.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy thẻ.");
            if (Convert.ToByte(dt.Rows[0]["TrangThai"]) == 1 && Convert.ToByte(dt.Rows[0]["TrangThaiDocGia"]) == 1) return OperationResult.Fail("Độc giả và thẻ đang hoạt động.");
            return _dal.DoiTrangThaiThe(theId, 1, null, nguoiThucHienId);
        }
    }
}
