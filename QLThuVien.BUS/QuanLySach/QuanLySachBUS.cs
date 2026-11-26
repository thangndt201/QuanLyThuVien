using System;
using System.Data;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.BUS.QuanLySach
{
    public class QuanLySachBUS
    {
        private readonly QuanLySachDAL _dal = new QuanLySachDAL();
        public DataTable LayDauSachDanhSach(string search, int? theLoaiId, int? tacGiaId, int? status, int? nhaXuatBanId = null, int? tuKhoaId = null) { return _dal.LayDauSachDanhSach(search, theLoaiId, tacGiaId, status, nhaXuatBanId, tuKhoaId); }
        public PagedDataTableResult LayDauSachDanhSachPage(string search,int? theLoaiId,int? tacGiaId,int? status,int? nhaXuatBanId,int? tuKhoaId,int pageNumber,int pageSize)
        { return _dal.LayDauSachDanhSachPage(search,theLoaiId,tacGiaId,status,nhaXuatBanId,tuKhoaId,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize)); }
        public DataTable LayDauSachChiTiet(int id) { return _dal.LayDauSachChiTiet(id); }
        public OperationResult DoiTrangThaiDauSach(int id) { var access=XacThucBUS.CheckBusinessPermission("SACH_QUANLY"); return access.Success?_dal.DoiTrangThaiDauSach(id):access; }
        public DataTable LayBanSachDanhSach(string search, int? dauSachId, int? status, int? viTriId, string tinhTrang, int? phieuNhapId) { return _dal.LayBanSachDanhSach(search, dauSachId, status, viTriId, tinhTrang, phieuNhapId); }
        public PagedDataTableResult LayBanSachDanhSachPage(string search, int? dauSachId, int? status, int? viTriId,
            string tinhTrang, int? phieuNhapId, int pageNumber, int pageSize, bool excludeCancelled = false)
        {
            return _dal.LayBanSachDanhSachPage(search, dauSachId, status, viTriId, tinhTrang, phieuNhapId,
                QuyTacPhanTrang.NormalizePageNumber(pageNumber), QuyTacPhanTrang.NormalizePageSize(pageSize), excludeCancelled);
        }
        public DataTable LayBanSachChiTiet(int id) { return _dal.LayBanSachChiTiet(id); }
        public OperationResult CapNhatBanSach(int id, string maVach, int? viTriId, string tinhTrang, string ghiChu)
        {
            return new HoSoSachBUS().UpdateCopy(id, maVach, viTriId, tinhTrang, ghiChu);
        }
        public OperationResult CapNhatBanSach(int id, string maVach, int? viTriId, string tinhTrang, string ghiChu, string expectedSnapshot)
        { return new HoSoSachBUS().UpdateCopy(id,maVach,viTriId,tinhTrang,ghiChu,expectedSnapshot); }
        public OperationResult XepViTriHangLoat(int phieuNhapId, IList<int> banSachIds, int viTriSachId)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            if (phieuNhapId <= 0) return OperationResult.Fail("Phiếu nhập không hợp lệ.");
            if (viTriSachId <= 0) return OperationResult.Fail("Vui lòng chọn vị trí xếp.");
            if (banSachIds == null || banSachIds.Count == 0) return OperationResult.Fail("Vui lòng chọn ít nhất một bản sách.");
            if (banSachIds.Any(id => id <= 0) || banSachIds.Distinct().Count() != banSachIds.Count)
                return OperationResult.Fail("Danh sách bản sách chứa mã không hợp lệ hoặc trùng nhau.");
            // Destination and all copies are rechecked under locks by DAL at commit time.
            return _dal.XepViTriHangLoat(phieuNhapId, banSachIds, viTriSachId);
        }

        public OperationResult XepViTriBanSach(int banSachId, int viTriSachId)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            if (banSachId <= 0) return OperationResult.Fail("Bản sách không hợp lệ.");
            if (viTriSachId <= 0) return OperationResult.Fail("Vui lòng chọn vị trí mới.");
            var copy = _dal.LayBanSachChiTiet(banSachId);
            if (copy == null || copy.Rows.Count == 0) return OperationResult.Fail("Không tìm thấy bản sách.");
            var position = _dal.LayViTriSach(viTriSachId);
            if (position == null) return OperationResult.Fail("Vị trí không tồn tại.");
            if (!position.TrangThai) return OperationResult.Fail("Vị trí đã ngừng sử dụng.");
            if (!position.DaChuanHoa) return OperationResult.Fail("Vị trí chưa được chuẩn hóa và chưa thể xếp bản sách.");
            return _dal.XepViTriBanSach(banSachId, viTriSachId);
        }

        public OperationResult HuyBanSach(int id, string lyDo, int? nguoiThucHienId)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            nguoiThucHienId = XacThucBUS.AuthenticatedUserId;
            if (string.IsNullOrWhiteSpace(lyDo)) return OperationResult.Fail("Vui lòng nhập lý do hủy bản sách.");
            lyDo=lyDo.Trim();
            if (lyDo.Length>500) return OperationResult.Fail("Lý do hủy không được vượt quá 500 ký tự.");
            return _dal.HuyBanSach(id,lyDo,nguoiThucHienId);
        }
        public OperationResult DuaVaoSuDungLai(int id, string ghiChu, int? nguoiThucHienId)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            nguoiThucHienId = XacThucBUS.AuthenticatedUserId;
            ghiChu=string.IsNullOrWhiteSpace(ghiChu)?null:ghiChu.Trim();
            if (ghiChu!=null && ghiChu.Length>500) return OperationResult.Fail("Ghi chú không được vượt quá 500 ký tự.");
            return _dal.DuaVaoSuDungLai(id,ghiChu,nguoiThucHienId);
        }
        public DataTable LayPhieuNhapDanhSach(string search, DateTime? from, DateTime? to) { return _dal.LayPhieuNhapDanhSach(search, from, to); }
        public PagedDataTableResult LayPhieuNhapDanhSachPage(string search,DateTime? from,DateTime? to,int pageNumber,int pageSize)
        { return _dal.LayPhieuNhapDanhSachPage(search,from,to,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize)); }
        public DataTable LayTienDoXepViTriPhieuNhap(int id) { return _dal.LayTienDoXepViTriPhieuNhap(id); }
        public DataTable LayPhieuNhapChiTiet(int id) { return _dal.LayPhieuNhapChiTiet(id); }
        public DataTable LayViTriSachDanhSach(string search,int? tang,int? trangThai)
        { return _dal.LayViTriSachDanhSach(search,tang,trangThai); }
        public ViTriSachEditModel LayViTriSach(int id) { return id<=0?null:_dal.LayViTriSach(id); }
        public List<LookupItem> LayTatCaViTriLookup() { return _dal.LayTatCaViTriLookup(); }
        public List<string> LayKhuVucDaChuanHoa() { return _dal.LayKhuVucDaChuanHoa(); }
        public static string ChuanHoaKhuVuc(string value) { return NormalizeKhuVuc(value); }
        public List<ViTriBanCoSanDto> LayViTriBanCoSanTheoDauSach(int dauSachId) { return dauSachId<=0?new List<ViTriBanCoSanDto>():_dal.LayViTriBanCoSanTheoDauSach(dauSachId); }

        public OperationResult LuuViTriSach(ViTriSachEditModel model)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            if(model==null)return OperationResult.Fail("Dữ liệu vị trí không hợp lệ.");
            model.KhuVuc=NormalizeKhuVuc(model.KhuVuc);
            if(string.IsNullOrWhiteSpace(model.KhuVuc))return OperationResult.Fail("Vui lòng nhập khu vực.");
            if(model.KhuVuc.Length>60)return OperationResult.Fail("Khu vực không được vượt quá 60 ký tự.");
            if(!model.Tang.HasValue||model.Tang.Value<1||model.Tang.Value>20)return OperationResult.Fail("Tầng phải trong khoảng 1 đến 20.");
            if(!model.DayKe.HasValue||model.DayKe.Value<1||model.DayKe.Value>99)return OperationResult.Fail("Dãy kệ phải trong khoảng 1 đến 99.");
            if(!model.SoKe.HasValue||model.SoKe.Value<1||model.SoKe.Value>99)return OperationResult.Fail("Số kệ phải trong khoảng 1 đến 99.");
            if(!model.SoNgan.HasValue||model.SoNgan.Value<1||model.SoNgan.Value>99)return OperationResult.Fail("Số ngăn phải trong khoảng 1 đến 99.");
            model.MoTa=string.IsNullOrWhiteSpace(model.MoTa)?null:model.MoTa.Trim();
            if(model.MoTa!=null&&model.MoTa.Length>300)return OperationResult.Fail("Mô tả không được vượt quá 300 ký tự.");
            model.MaViTri=TaoMaViTriPreview(model.KhuVuc,model.Tang,model.DayKe,model.SoKe,model.SoNgan);
            if(string.IsNullOrWhiteSpace(model.MaViTri)||model.MaViTri.Length>50)return OperationResult.Fail("Không thể sinh mã vị trí hợp lệ từ dữ liệu đã nhập.");
            model.DaChuanHoa=true;
            return _dal.LuuViTriSach(model);
        }

        public OperationResult DoiTrangThaiViTriSach(int id,bool active)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            if(id<=0)return OperationResult.Fail("Vị trí không hợp lệ.");
            return _dal.DoiTrangThaiViTriSach(id,active);
        }

        public static string TaoMaViTriPreview(string khuVuc,int? tang,int? dayKe,int? soKe,int? soNgan)
        {
            if(!tang.HasValue||!dayKe.HasValue||!soKe.HasValue||!soNgan.HasValue)return string.Empty;
            if(tang.Value<1||tang.Value>20||dayKe.Value<1||dayKe.Value>99||soKe.Value<1||soKe.Value>99||soNgan.Value<1||soNgan.Value>99)return string.Empty;
            string code=MaKhuVuc(khuVuc);if(string.IsNullOrWhiteSpace(code))return string.Empty;
            return "T"+tang.Value.ToString("00")+"-"+code+"-D"+dayKe.Value.ToString("00")+"-K"+soKe.Value.ToString("00")+"-N"+soNgan.Value.ToString("00");
        }

        private static string NormalizeKhuVuc(string value)
        {
            if(string.IsNullOrWhiteSpace(value))return string.Empty;
            return Regex.Replace(value.Trim(),@"\s+"," ");
        }
        private static string MaKhuVuc(string value)
        {
            value=NormalizeKhuVuc(value).Replace('Đ','D').Replace('đ','d');
            if(value.Length==0)return string.Empty;
            string d=value.Normalize(NormalizationForm.FormD);var b=new StringBuilder();
            foreach(char c in d)if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark&&char.IsLetterOrDigit(c))b.Append(char.ToUpperInvariant(c));
            return b.ToString();
        }

        public List<string> LayNhaCungCapDaSuDung() { return _dal.LayNhaCungCapDaSuDung(); }
        private static string ChuanHoaNhaCungCap(string name)
        { return string.IsNullOrWhiteSpace(name) ? null : Regex.Replace(name.Trim(), @"\s+", " "); }
        private static OperationResult KiemTraNhaCungCap(PhieuNhapDraft draft)
        {
            // Supplier is now a master-data FK. A typed but unselected name is invalid.
            return !draft.NhaCungCapId.HasValue || draft.NhaCungCapId.Value<=0
                ? OperationResult.Fail("Vui lòng chọn nhà cung cấp hợp lệ.") : null;
        }
        public bool CoTheChinhSuaPhieuNhap(int id) { return _dal.CoTheChinhSuaPhieuNhap(id); }
        public PhieuNhapDraft LayPhieuNhapDraft(int id) { return id<=0?null:_dal.LayPhieuNhapDraft(id); }
        public OperationResult CapNhatPhieuNhap(PhieuNhapDraft draft)
        {
            var access = XacThucBUS.CheckBusinessPermission("NHAPSACH_QUANLY");
            if (!access.Success) return access;
            if(draft==null||!draft.Id.HasValue)return OperationResult.Fail("Phiếu nhập không hợp lệ.");
            // Ngày nhập bất biến sau khi lập; kiểm tra ở BUS và kiểm tra lại dưới khóa ở DAL.
            if (!_dal.NgayNhapPhieuNhapKhongThayDoi(draft.Id.Value, draft.NgayNhap.Date))
                return OperationResult.Fail("Ngày nhập của phiếu đã tạo không được chỉnh sửa.");
            var supplierCheck = KiemTraNhaCungCap(draft); if(supplierCheck!=null)return supplierCheck;
            if(draft.ChiTiet==null||draft.ChiTiet.Count==0)return OperationResult.Fail("Vui lòng giữ ít nhất một đầu sách trong phiếu.");
            if(draft.ChiTiet.Where(x=>x!=null&&x.ChiTietId.HasValue).GroupBy(x=>x.ChiTietId.Value).Any(x=>x.Count()>1))
                return OperationResult.Fail("Danh sách có mã chi tiết phiếu nhập bị trùng. Vui lòng tải lại phiếu.");
            var seen=new HashSet<int>();
            foreach(var item in draft.ChiTiet)
            {
                if(item==null||item.DauSachId<=0)return OperationResult.Fail("Đầu sách trong phiếu không hợp lệ.");
                if(!seen.Add(item.DauSachId))return OperationResult.Fail("Một đầu sách chỉ được xuất hiện một lần trong phiếu.");
                if(item.SoLuong<=0)return OperationResult.Fail("Số lượng phải lớn hơn 0.");
                if(item.DonGia<0)return OperationResult.Fail("Đơn giá không được âm.");
            }
            return _dal.CapNhatPhieuNhap(draft);
        }

        public int ThemTheLoai(string name, string moTa)
        {
            return new CrudBUS().ThemDanhMuc("TheLoai", new Dictionary<string,string>
            {
                {"TenTheLoai", name}, {"MoTa", moTa}
            });
        }

        public List<LookupItem> LayViTriHoatDong() { return _dal.LayViTriHoatDong(); }
        public List<ViTriSachLookupItem> LayViTriChoXep() { return _dal.LayViTriChoXep(); }
        public List<LookupItem> LayDauSachHoatDong() { return _dal.LayDauSachHoatDong(); }
        public DataTable LayDanhSachVuaTao(int phieuNhapId) { return _dal.LayBanSachDanhSach("", null, null, null, "", phieuNhapId); }
        public DateTime LayNgayNhapHienTai() { return _dal.LayNgayNhapHienTai(); }
        public string LayMaPhieuNhapTiepTheo(int year)
        {
            if (year < 2000 || year > 9999) year = DateTime.Today.Year;
            return _dal.LayMaPhieuNhapTiepTheo(year);
        }

        public OperationResult TaoPhieuNhap(PhieuNhapDraft draft)
        {
            var access = XacThucBUS.CheckBusinessPermission("NHAPSACH_QUANLY");
            if (!access.Success) return access;
            if (draft == null) return OperationResult.Fail("Dữ liệu phiếu nhập không hợp lệ.");
            // Không tin dữ liệu ngày từ client. DAL chốt lại ngày/giờ trong transaction tạo phiếu.
            var supplierCheck = KiemTraNhaCungCap(draft); if(supplierCheck!=null)return supplierCheck;
            if (draft.ChiTiet == null || draft.ChiTiet.Count == 0) return OperationResult.Fail("Vui lòng thêm ít nhất một đầu sách vào phiếu.");
            var seen = new HashSet<int>();
            foreach (var item in draft.ChiTiet)
            {
                if (item == null || item.DauSachId <= 0) return OperationResult.Fail("Đầu sách trong phiếu không hợp lệ.");
                if (!seen.Add(item.DauSachId)) return OperationResult.Fail("Một đầu sách chỉ được xuất hiện một lần trong phiếu.");
                if (item.SoLuong <= 0) return OperationResult.Fail("Số lượng phải lớn hơn 0.");
                if (item.DonGia < 0) return OperationResult.Fail("Đơn giá không được âm.");
            }
            draft.NguoiTaoId = XacThucBUS.AuthenticatedUserId;
            try { draft.NgayNhap = _dal.LayNgayNhapHienTai(); return _dal.TaoPhieuNhap(draft); }
            catch (Exception ex) { return OperationResult.Fail("Không thể tạo phiếu nhập: " + ex.Message); }
        }
    }
}
