using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.MuonTra;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.BUS.MuonTra
{
    public class MuonTraBUS
    {
        private readonly MuonTraDAL _dal = new MuonTraDAL();

        // A missing/invalid policy must be reported, never replaced silently by a
        // hard-coded lending duration or fine. The existing settings table is authoritative.
        public QuyDinhMuonTra LayQuyDinh()
        {
            return _dal.LayQuyDinh();
        }

        public int SoSachMuonToiDa { get { return LayQuyDinh().MaxBooks; } }
        public int SoNgayMuon { get { return LayQuyDinh().BorrowDays; } }
        public int SoNgayGiaHan { get { return LayQuyDinh().RenewalDays; } }
        public int SoLanGiaHanToiDa { get { return LayQuyDinh().MaxRenewals; } }
        public decimal MucPhatQuaHanMoiNgay { get { return LayQuyDinh().DailyFine; } }
        public decimal MucPhatHuHongNhe { get { return LayQuyDinh().LightDamageFine; } }
        public int SoNgayCanhBaoSapDenHan { get { return LayQuyDinh().DueSoonDays; } }

        public List<ThongTinMuonCuaDocGia> LayDocGiaMuonLookup()
        {
            var list = _dal.LayDocGiaMuonLookup(); int max = SoSachMuonToiDa;
            foreach (var x in list)
            {
                x.GioiHanMuon = max;
                string ly = null;
                if (x.TrangThaiDocGia != 1) ly = "Độc giả đã ngừng hoạt động.";
                else if (x.TrangThaiThe != 1) ly = "Thẻ thư viện đã bị khóa.";
                else if (x.NgayHetHan.Date < DateTime.Today) ly = "Thẻ thư viện đã hết hạn.";
                else if (x.DangMuon >= max) ly = "Đã đạt số sách mượn tối đa";
                else if (x.PhatChuaXuLy > 0) ly = "Có khoản phạt chưa thanh toán";
                x.DuDieuKien = ly == null; x.LyDoKhongDuDieuKien = ly;
            }
            return list;
        }


        public List<TongQuanLichSuMuonTra> LayLichSuMuonTra() { return _dal.LayLichSuMuonTra(); }
        public List<DongLichSuMuonTra> LayChiTietLichSuMuonTra(int phieuMuonId)
        {
            return phieuMuonId <= 0 ? new List<DongLichSuMuonTra>() : _dal.LayChiTietLichSuMuonTra(phieuMuonId);
        }

        public List<BanSachTraCuu> LayBanSachLookup() { return _dal.LayBanSachLookup(); }
        public BanSachTraCuu TimBanSachTheoMa(string ma) { return _dal.TimBanSachTheoMa(ma); }
        public DataTable LaySachDangMuon() { return _dal.LaySachDangMuon(SoNgayCanhBaoSapDenHan); }
        public PagedDataTableResult LaySachDangMuonPage(string search,string dueFilter,int pageNumber,int pageSize) { return _dal.LaySachDangMuonPage(search,dueFilter,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize),SoNgayCanhBaoSapDenHan); }

        /// <summary>Kiểm tra bản sách trước khi thêm vào phiếu nháp. DAL kiểm tra lại khi ghi phiếu.</summary>
        public OperationResult KiemTraThemBanSach(ThongTinMuonCuaDocGia reader, BanSachTraCuu book, IEnumerable<DongPhieuMuonMoi> daThem)
        {
            if (book == null) return OperationResult.Fail("Không tìm thấy bản sách với mã hoặc barcode đã nhập.");
            string reason = book.LyDoKhongMuon;
            if (!string.IsNullOrEmpty(reason)) return OperationResult.Fail(reason);
            if (reader == null) return OperationResult.Fail("Vui lòng chọn độc giả/thẻ trước.");
            if (!reader.DuDieuKien) return OperationResult.Fail(reader.LyDoKhongDuDieuKien ?? "Độc giả chưa đủ điều kiện mượn.");
            var current = daThem == null ? new List<DongPhieuMuonMoi>() : daThem.ToList();
            if (current.Any(x => x.BanSachId == book.BanSachId)) return OperationResult.Fail("Bản sách này đã có trong phiếu mượn.");
            if (reader.DangMuon + current.Count + 1 > reader.GioiHanMuon) return OperationResult.Fail("Vượt số sách mượn tối đa " + reader.GioiHanMuon + " cuốn.");
            return OperationResult.Ok("Bản sách hợp lệ.");
        }

        public OperationResult MuonNhieuSach(ThongTinMuonCuaDocGia reader, IList<DongPhieuMuonMoi> items, string ghiChu, int? nguoiThucHienId = null)
        {
            var access = XacThucBUS.CheckBusinessPermission("MUON_QUANLY");
            if (!access.Success) return access;
            nguoiThucHienId = XacThucBUS.AuthenticatedUserId;
            if (reader == null) return OperationResult.Fail("Vui lòng chọn độc giả/thẻ.");
            if (!reader.DuDieuKien) return OperationResult.Fail(reader.LyDoKhongDuDieuKien ?? "Độc giả chưa đủ điều kiện mượn.");
            if (items == null || items.Count == 0) return OperationResult.Fail("Vui lòng thêm ít nhất một bản sách.");
            if (items.Any(x=>x==null||x.BanSachId<=0)) return OperationResult.Fail("Danh sách mượn có bản sách không hợp lệ.");
            if (items.Select(x => x.BanSachId).Distinct().Count() != items.Count) return OperationResult.Fail("Danh sách mượn có bản sách bị trùng.");
            return _dal.MuonNhieuSach(reader.TheDocGiaId, items.Select(x => x.BanSachId).ToList(), ghiChu, LayQuyDinh(), nguoiThucHienId);
        }

        public OperationResult KiemTraChinhSuaPhieuMuon(int phieuMuonId)
        {
            return phieuMuonId <= 0 ? OperationResult.Fail("Phiếu mượn không hợp lệ.") : _dal.KiemTraChinhSuaPhieuMuon(phieuMuonId,LayQuyDinh().EditLoanHours);
        }
        public PhieuMuonChinhSua LayPhieuMuonChinhSua(int phieuMuonId) { return phieuMuonId<=0?null:_dal.LayPhieuMuonChinhSua(phieuMuonId); }
        public OperationResult CapNhatPhieuMuon(PhieuMuonChinhSua model,int? nguoiThucHienId=null)
        {
            var access = XacThucBUS.CheckBusinessPermission("MUON_QUANLY");
            if (!access.Success) return access;
            nguoiThucHienId = XacThucBUS.AuthenticatedUserId;
            if(model==null||model.PhieuMuonId<=0)return OperationResult.Fail("Phiếu mượn không hợp lệ.");
            if(model.TrangThai!=1)return OperationResult.Fail("Chỉ phiếu mượn đang hoạt động mới được chỉnh sửa.");
            var permitted = KiemTraChinhSuaPhieuMuon(model.PhieuMuonId);
            if(!permitted.Success) return permitted;
            if(model.GhiChu!=null&&model.GhiChu.Trim().Length>500)return OperationResult.Fail("Ghi chú không được vượt quá 500 ký tự.");
            if(model.Items==null||model.Items.Any(x=>x==null)||!model.Items.Any(x=>!x.DaTra))return OperationResult.Fail("Phiếu đang hoạt động phải có chi tiết hợp lệ và còn ít nhất một bản sách chưa trả.");
            return _dal.CapNhatPhieuMuon(model,LayQuyDinh(),nguoiThucHienId);
        }

        public List<DongTraSach> LaySachChuaTra() { return _dal.LaySachChuaTra(MucPhatQuaHanMoiNgay); }
        private static string TenTinhTrangTra(TinhTrangKhiTraSach tinhTrang)
        {
            switch (tinhTrang)
            {
                case TinhTrangKhiTraSach.BinhThuong: return "Bình thường";
                case TinhTrangKhiTraSach.HuHongNhe: return "Hư hỏng nhẹ";
                case TinhTrangKhiTraSach.HuHongNang: return "Hư hỏng nặng";
                case TinhTrangKhiTraSach.Mat: return "Mất";
                default: return string.Empty;
            }
        }

        public OperationResult TraNhieuSach(YeuCauTraSach request, int? nguoiThucHienId = null)
        {
            var access = XacThucBUS.CheckBusinessPermission("TRA_QUANLY");
            if (!access.Success) return access;
            nguoiThucHienId = XacThucBUS.AuthenticatedUserId;
            if (request == null || request.Items == null || request.Items.Any(x=>x==null) || !request.Items.Any(x => x.Chon)) return OperationResult.Fail("Vui lòng chọn danh sách bản sách hợp lệ cần trả.");
            foreach (var x in request.Items.Where(x => x.Chon))
            {
                byte condition=(byte)x.TinhTrangKhiTra;
                if (condition < (byte)TinhTrangKhiTraSach.BinhThuong || condition > (byte)TinhTrangKhiTraSach.Mat)
                    return OperationResult.Fail("Vui lòng kiểm tra tình trạng của " + x.MaBanSach + " trước khi xác nhận trả.");
                if (x.TinhTrangKhiTra != TinhTrangKhiTraSach.BinhThuong && string.IsNullOrWhiteSpace(x.GhiChu))
                    return OperationResult.Fail("Vui lòng nhập ghi chú tình trạng của " + x.MaBanSach + ".");
                if (!string.IsNullOrWhiteSpace(x.GhiChu) && x.GhiChu.Trim().Length > 500)
                    return OperationResult.Fail("Ghi chú tình trạng của " + x.MaBanSach + " không được vượt quá 500 ký tự.");
                if ((x.TinhTrangKhiTra == TinhTrangKhiTraSach.HuHongNang || x.TinhTrangKhiTra == TinhTrangKhiTraSach.Mat) &&
                    (!x.GiaTriBanSach.HasValue || x.GiaTriBanSach.Value <= 0))
                    return OperationResult.Fail("Chưa có giá trị bản sách. Vui lòng cập nhật giá trước khi xử lý bồi thường.");

                x.TinhTrangTra=TenTinhTrangTra(x.TinhTrangKhiTra);
                x.TrangThaiTra=x.TinhTrangKhiTra==TinhTrangKhiTraSach.BinhThuong ? 1
                    : x.TinhTrangKhiTra==TinhTrangKhiTraSach.Mat ? 3 : 2;
            }
            return _dal.TraNhieuSach(request, LayQuyDinh(), nguoiThucHienId);
        }

        public List<ThongTinGiaHan> LayDanhSachGiaHan()
        {
            var policy=LayQuyDinh();var items=_dal.LayDanhSachGiaHan();
            foreach(var item in items) DanhGiaGiaHan(item,policy,DateTime.Today);
            return items;
        }

        /// <summary>Tính điều kiện gia hạn để hiển thị. Khi xác nhận, DAL đối chiếu lại hạn trả và số lần gia hạn.</summary>
        public static void DanhGiaGiaHan(ThongTinGiaHan item,QuyDinhMuonTra policy,DateTime today)
        {
            item.SoLanGiaHanToiDa=policy.MaxRenewals;
            if(item.TrangThaiDocGia!=1) {item.ReasonCode=LyDoKhongGiaHan.ReaderInactive;item.DieuKien="Độc giả đã ngừng hoạt động.";}
            else if(item.TrangThaiThe!=1) {item.ReasonCode=LyDoKhongGiaHan.InvalidLibraryCard;item.DieuKien="Thẻ thư viện đã bị khóa.";}
            else if(item.HanThe.Date<today.Date) {item.ReasonCode=LyDoKhongGiaHan.InvalidLibraryCard;item.DieuKien="Thẻ thư viện đã hết hạn.";}
            else if(item.HanTra.Date<today.Date) {item.ReasonCode=LyDoKhongGiaHan.Overdue;item.DieuKien="Sách đã quá hạn";}
            else if(item.SoLanGiaHan>=policy.MaxRenewals) {item.ReasonCode=LyDoKhongGiaHan.MaximumRenewalsReached;item.DieuKien="Đã đạt số lần gia hạn tối đa";}
            else {item.ReasonCode=LyDoKhongGiaHan.Eligible;item.DieuKien="Có thể gia hạn";}
            item.CoTheGiaHan=item.ReasonCode==LyDoKhongGiaHan.Eligible;
            item.HanMoiDuKien=item.CoTheGiaHan?(DateTime?)item.HanTra.AddDays(policy.RenewalDays):null;
        }
        public OperationResult GiaHan(int chiTietId)
        {
            var access = XacThucBUS.CheckBusinessPermission("GIAHAN_QUANLY");
            if (!access.Success) return access;
            var policy=LayQuyDinh();
            var item=_dal.LayDanhSachGiaHan().FirstOrDefault(x=>x.ChiTietPhieuMuonId==chiTietId);
            if(item==null)return OperationResult.Fail("Sách không còn ở trạng thái đang mượn.");
            DanhGiaGiaHan(item,policy,DateTime.Today);
            if(!item.CoTheGiaHan)return OperationResult.Fail(item.DieuKien,item.ReasonCode.ToString());
            // Persistence rechecks current rows inside the transaction before updating.
            return _dal.GiaHan(chiTietId,policy,item.HanTra,item.SoLanGiaHan);
        }
        public OperationResult GiaHan(int chiTietId, DateTime expectedDue, int expectedRenewals)
        {
            var access = XacThucBUS.CheckBusinessPermission("GIAHAN_QUANLY");
            if (!access.Success) return access;
            return _dal.GiaHan(chiTietId, LayQuyDinh(), expectedDue, expectedRenewals);
        }
        public DataTable LayKhoanPhat() { return _dal.LayKhoanPhat(); }
        public PagedDataTableResult LayKhoanPhatPage(string search,int status,int? loaiPhat,int pageNumber,int pageSize) { return _dal.LayKhoanPhatPage(search,status,loaiPhat,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize)); }
        // Thanh toán mới chỉ hỗ trợ tiền mặt (mã 1 theo dữ liệu hiện tại).
        // Giữ overload cũ để các caller hiện hữu không vô tình tạo thanh toán khác.
        public OperationResult ThanhToanPhat(int id, string ghiChu, int? nguoiThuId)
        {
            return ThanhToanPhat(id, (byte)1, ghiChu, nguoiThuId);
        }

        public OperationResult ThanhToanPhat(int id, byte phuongThuc, string ghiChu, int? nguoiThuId)
        {
            var access = XacThucBUS.CheckBusinessPermission("PHAT_QUANLY");
            if (!access.Success) return access;
            nguoiThuId = XacThucBUS.AuthenticatedUserId;
            if (phuongThuc != 1) return OperationResult.Fail("Hệ thống chỉ hỗ trợ thanh toán tiền mặt.");
            if (!string.IsNullOrWhiteSpace(ghiChu) && ghiChu.Trim().Length > 500) return OperationResult.Fail("Ghi chú thanh toán không được vượt quá 500 ký tự.");
            return _dal.ThanhToanPhat(id, phuongThuc, ghiChu, nguoiThuId);
        }
    }
}
