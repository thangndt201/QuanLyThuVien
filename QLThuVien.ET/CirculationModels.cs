using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.ET.MuonTra
{
    public enum LoaiKhoanPhat : byte
    {
        QuaHan = 1,
        HuHongNhe = 2,
        HuHongNang = 3,
        MatSach = 4
    }

    public enum TrangThaiKhoanPhat : byte
    {
        ChuaThanhToan = 1,
        DaThanhToan = 2
    }

    public enum LyDoKhongGiaHan
    {
        Eligible = 0,
        MaximumRenewalsReached = 1,
        Overdue = 2,
        InvalidLibraryCard = 3,
        ReaderInactive = 4,
        Other = 5
    }

    public static class TinhTrangVatLyBanSach
    {
        public static bool KhongDuDieuKien(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            var text = new System.Text.StringBuilder();
            foreach (char c in value.Normalize(System.Text.NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    text.Append(char.ToLowerInvariant(c));
            return System.Text.RegularExpressions.Regex.IsMatch(text.ToString(), @"\b(hong|hu hong|mat|huy)\b");
        }
    }

    public class QuyDinhMuonTra
    {
        public int MaxBooks { get; set; }
        public int BorrowDays { get; set; }
        public int RenewalDays { get; set; }
        public int MaxRenewals { get; set; }
        public decimal DailyFine { get; set; }
        public decimal LightDamageFine { get; set; }
        public int EditLoanHours { get; set; }
        public int DueSoonDays { get; set; }
        public int HeavyDamagePercent { get; set; }
        public int LostBookPercent { get; set; }
    }

    public class ThongTinMuonCuaDocGia
    {
        public int TheDocGiaId { get; set; }
        public int DocGiaId { get; set; }
        public string SoThe { get; set; }
        public string MaDocGia { get; set; }
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public DateTime NgayHetHan { get; set; }
        public byte TrangThaiDocGia { get; set; }
        public byte TrangThaiThe { get; set; }
        public int DangMuon { get; set; }
        public int GioiHanMuon { get; set; }
        public decimal PhatChuaXuLy { get; set; }
        public bool DuDieuKien { get; set; }
        public string LyDoKhongDuDieuKien { get; set; }
        public string HienThi { get { return SoThe + " - " + HoTen + " (" + MaDocGia + ")"; } }
        public string ThongTinThe { get { return "Hạn " + NgayHetHan.ToString("dd/MM/yyyy") + " • Đang mượn " + DangMuon + "/" + GioiHanMuon; } }
    }

    public class BanSachTraCuu
    {
        public int BanSachId { get; set; }
        public int DauSachId { get; set; }
        public string MaBanSach { get; set; }
        public string MaVach { get; set; }
        public string TieuDe { get; set; }
        public string ViTri { get; set; }
        public string TinhTrang { get; set; }
        public decimal? GiaNhap { get; set; }
        public string ISBN { get; set; }
        public string GoiYChinhSua
        {
            get
            {
                return (TieuDe ?? "") + "  •  " + (MaBanSach ?? "")
                    + (string.IsNullOrWhiteSpace(MaVach) ? "" : "  •  Barcode: " + MaVach)
                    + (string.IsNullOrWhiteSpace(ISBN) ? "" : "  •  ISBN: " + ISBN)
                    + "  •  Có sẵn" + (string.IsNullOrWhiteSpace(ViTri) ? "" : "  •  " + ViTri);
            }
        }
        public BanSachTrangThai TrangThai { get; set; }
        public bool ChoMuonVe { get; set; }
        public bool CoViTri { get; set; }
        public bool ViTriDangSuDung { get; set; }
        public bool ViTriDaChuanHoa { get; set; }
        public bool DauSachDangSuDung { get; set; } = true;
        public bool CoLuotMuonChuaTra { get; set; }
        public string LyDoKhongMuon
        {
            get
            {
                string ma = string.IsNullOrWhiteSpace(MaBanSach) ? "này" : MaBanSach;
                switch (TrangThai)
                {
                    case BanSachTrangThai.Huy: return "Bản sách " + ma + " đã bị hủy, không thể cho mượn.";
                    case BanSachTrangThai.Mat: return "Bản sách " + ma + " đã được ghi nhận mất, không thể cho mượn.";
                    case BanSachTrangThai.HuHong: return "Bản sách " + ma + " đang ở trạng thái hư hỏng, không đủ điều kiện cho mượn.";
                    case BanSachTrangThai.DangMuon: return "Bản sách " + ma + " hiện đang được mượn, không thể cho mượn lần nữa.";
                    case BanSachTrangThai.CoSan: break;
                    default: return "Bản sách " + ma + " có trạng thái không hợp lệ để cho mượn.";
                }
                if (CoLuotMuonChuaTra) return "Bản sách " + ma + " còn giao dịch mượn chưa trả, không thể cho mượn lần nữa.";
                if (TinhTrangVatLyBanSach.KhongDuDieuKien(TinhTrang)) return "Tình trạng vật lý của bản sách " + ma + " không đủ điều kiện cho mượn.";
                if (!DauSachDangSuDung) return "Đầu sách của bản " + ma + " đã ngừng sử dụng, không thể cho mượn.";
                if (!CoViTri) return "Bản sách " + ma + " chưa được xếp vào vị trí hợp lệ, không thể cho mượn.";
                if (!ViTriDangSuDung || !ViTriDaChuanHoa) return "Bản sách " + ma + " đang thuộc vị trí không hợp lệ để cho mượn.";
                if (!ChoMuonVe) return "Bản sách " + ma + " thuộc vị trí chỉ đọc tại chỗ, không được phép mượn về.";
                return string.Empty;
            }
        }
        public string HienThi { get { return MaBanSach + " - " + TieuDe + (string.IsNullOrWhiteSpace(ViTri) ? "" : " • " + ViTri); } }
    }

    public class DongPhieuMuonMoi
    {
        public int BanSachId { get; set; }
        public int DauSachId { get; set; }
        public string MaBanSach { get; set; }
        public string MaVach { get; set; }
        public string TieuDe { get; set; }
        public string ViTri { get; set; }
        public DateTime HanTra { get; set; }
        public string TrangThaiKiemTra { get; set; }
    }


    public class DongChinhSuaPhieuMuon
    {
        public int? ChiTietPhieuMuonId { get; set; }
        public int BanSachId { get; set; }
        public int DauSachId { get; set; }
        public string MaBanSach { get; set; }
        public string MaVach { get; set; }
        public string TieuDe { get; set; }
        public string ViTri { get; set; }
        public DateTime HanTra { get; set; }
        public bool DaTra { get; set; }
        public bool LaDongGoc { get; set; }
        public string TrangThaiText { get { return DaTra ? "Đã trả - chỉ xem" : "Đang mượn"; } }
    }

    public class PhieuMuonChinhSua
    {
        public string OriginalSnapshot { get; set; }
        public int PhieuMuonId { get; set; }
        public string MaPhieuMuon { get; set; }
        public int TheDocGiaId { get; set; }
        public int DocGiaId { get; set; }
        public string HoTen { get; set; }
        public string SoThe { get; set; }
        public DateTime NgayMuon { get; set; }
        public byte TrangThai { get; set; }
        public string GhiChu { get; set; }
        public List<DongChinhSuaPhieuMuon> Items { get; set; } = new List<DongChinhSuaPhieuMuon>();
    }

    public class DongTraSach : INotifyPropertyChanged
    {
        public int PhieuMuonId { get; set; }
        public int ChiTietPhieuMuonId { get; set; }
        public int BanSachId { get; set; }
        public int DocGiaId { get; set; }
        public string MaPhieuMuon { get; set; }
        public string SoThe { get; set; }
        public string MaDocGia { get; set; }
        public string HoTen { get; set; }
        public string MaBanSach { get; set; }
        public string MaVach { get; set; }
        public string TieuDe { get; set; }
        public DateTime NgayMuon { get; set; }
        public DateTime HanTra { get; set; }
        public int SoLanGiaHan { get; set; }
        public int SoNgayTre { get; set; }
        public decimal PhatQuaHanDuKien { get; set; }
        public decimal? GiaTriBanSach { get; set; }
        public string ViTriTruocKhiMuon { get; set; }
        private bool _chon;
        public bool Chon { get { return _chon; } set { if (_chon == value) return; _chon = value; NotifyChanged(); } }
        private TinhTrangKhiTraSach _tinhTrangKhiTra;
        public TinhTrangKhiTraSach TinhTrangKhiTra
        {
            get { return _tinhTrangKhiTra; }
            set
            {
                if (_tinhTrangKhiTra == value) return;
                _tinhTrangKhiTra = value;
                NotifyChanged();
                NotifyChanged(nameof(TinhTrangKhiTraValue));
                NotifyChanged(nameof(DaKiemTra));
                NotifyChanged(nameof(TinhTrangKiemTraHienThi));
            }
        }
        public int TinhTrangKhiTraValue { get { return (int)TinhTrangKhiTra; } set { TinhTrangKhiTra=(TinhTrangKhiTraSach)value; } }
        // TrangThaiTra được giữ để tương thích schema lịch sử cũ (1 bình thường, 2 hư hỏng, 3 mất).
        private int _trangThaiTra;
        public int TrangThaiTra { get { return _trangThaiTra; } set { if (_trangThaiTra == value) return; _trangThaiTra = value; NotifyChanged(); } }
        private string _tinhTrangTra;
        public string TinhTrangTra { get { return _tinhTrangTra; } set { if (_tinhTrangTra == value) return; _tinhTrangTra = value; NotifyChanged(); } }
        private string _ghiChu;
        public string GhiChu { get { return _ghiChu; } set { if (_ghiChu == value) return; _ghiChu = value; NotifyChanged(); } }
        public bool DaKiemTra { get { return (byte)TinhTrangKhiTra >= 1 && (byte)TinhTrangKhiTra <= 4; } }
        public string TinhTrangKiemTraHienThi
        {
            get
            {
                switch (TinhTrangKhiTra)
                {
                    case TinhTrangKhiTraSach.BinhThuong: return "Bình thường";
                    case TinhTrangKhiTraSach.HuHongNhe: return "Hư hỏng nhẹ";
                    case TinhTrangKhiTraSach.HuHongNang: return "Hư hỏng nặng";
                    case TinhTrangKhiTraSach.Mat: return "Mất";
                    default: return "Chưa kiểm tra";
                }
            }
        }
        public string TrangThaiHan { get { return SoNgayTre > 0 ? "Quá hạn " + SoNgayTre + " ngày" : "Còn hạn"; } }
        public event PropertyChangedEventHandler PropertyChanged;
        private void NotifyChanged([CallerMemberName] string name = null)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public class YeuCauTraSach
    {
        public int PhieuMuonId { get; set; }
        public string GhiChu { get; set; }
        public List<DongTraSach> Items { get; set; }
    }

    // Read-only projection from existing lending/return transactions.
    public class TongQuanLichSuMuonTra
    {
        public int PhieuMuonId { get; set; }
        public string MaPhieuMuon { get; set; }
        public string MaDocGia { get; set; }
        public string HoTen { get; set; }
        public string SoThe { get; set; }
        public DateTime NgayMuon { get; set; }
        public DateTime HanTra { get; set; }
        public DateTime? NgayTra { get; set; }
        // Xanh = trả đúng hạn, đỏ = trả trễ, cam = chưa trả (dùng để tô màu cột Ngày trả).
        public string NgayTraTrangThai
        {
            get
            {
                if (NgayTra.HasValue) return NgayTra.Value.Date > HanTra.Date ? "Trễ hạn" : "Đúng hạn";
                return DateTime.Today > HanTra.Date ? "Quá hạn" : "Chưa trả";
            }
        }
        // Last observable activity from existing transaction timestamps, not an audit timestamp.
        public DateTime? LanGiaHanGanNhat { get; set; }
        public DateTime SuKienGanNhat
        {
            get
            {
                DateTime last = NgayMuon;
                if (LanGiaHanGanNhat.HasValue && LanGiaHanGanNhat.Value > last) last = LanGiaHanGanNhat.Value;
                if (NgayTra.HasValue && NgayTra.Value > last) last = NgayTra.Value;
                return last;
            }
        }
        public int SoSach { get; set; }
        public int SoSachDaTra { get; set; }
        public string TrangThai { get; set; }
    }

    public class DongLichSuMuonTra
    {
        public int ChiTietPhieuMuonId { get; set; }
        public string MaBanSach { get; set; }
        public string MaVach { get; set; }
        public string TieuDe { get; set; }
        public DateTime HanTra { get; set; }
        public DateTime? NgayTra { get; set; }
        public int SoLanGiaHan { get; set; }
        public string TinhTrangTra { get; set; }
        public string GhiChu { get; set; }
        public int SoNgayQuaHan { get; set; }
        public decimal TongPhat { get; set; }
    }

    public class ThongTinGiaHan
    {
        public byte TrangThaiDocGia { get; set; }
        public byte TrangThaiThe { get; set; }
        public DateTime HanThe { get; set; }
        public LyDoKhongGiaHan ReasonCode { get; set; }
        public int ChiTietPhieuMuonId { get; set; }
        public int DocGiaId { get; set; }
        public string MaPhieuMuon { get; set; }
        public string MaDocGia { get; set; }
        public string HoTen { get; set; }
        public string SoThe { get; set; }
        public string MaBanSach { get; set; }
        public string TieuDe { get; set; }
        public DateTime NgayMuon { get; set; }
        public DateTime HanTra { get; set; }
        public int SoLanGiaHan { get; set; }
        public int SoLanGiaHanToiDa { get; set; }
        public DateTime? HanMoiDuKien { get; set; }
        public bool CoTheGiaHan { get; set; }
        public string DieuKien { get; set; }
    }
}

