using System;
using System.Collections.Generic;
using QLThuVien.ET.DungChung;

namespace QLThuVien.ET.QuanLySach
{
    public enum BanSachTrangThai : byte
    {
        CoSan = 1,
        DangMuon = 2,
        HuHong = 3,
        Mat = 4,
        Huy = 5
    }


    public enum ViTriSachTrangThai : byte
    {
        NgungSuDung = 0,
        DangSuDung = 1
    }

    public class ViTriSachEditModel
    {
        public string OriginalSnapshot { get; set; }
        public int? Id { get; set; }
        public string MaViTri { get; set; }
        public string KhuVuc { get; set; }
        public int? Tang { get; set; }
        public int? DayKe { get; set; }
        public int? SoKe { get; set; }
        public int? SoNgan { get; set; }
        public string MoTa { get; set; }
        public bool ChoMuonVe { get; set; } = true;
        public bool TrangThai { get; set; } = true;
        public bool DaChuanHoa { get; set; }
        public int SoBanSach { get; set; }
        public string TenViTriLegacy { get; set; }
        public string TangLegacy { get; set; }
        public string KeLegacy { get; set; }
    }

    // Read-only projection for all placement selectors. Never stores a permission on BanSach.
    public class ViTriSachLookupItem : LookupItem
    {
        public string DongDau { get; set; }
        public string DongChiTiet { get; set; }
        public bool ChoMuonVe { get; set; }
        public bool CoTheXep { get; set; } = true;
        public string QuyenMuon { get { return ChoMuonVe ? "Cho mượn về" : "Chỉ đọc tại chỗ"; } }
    }

    public class ViTriBanCoSanDto
    {
        public int ViTriSachId { get; set; }
        public string MaViTri { get; set; }
        public string KhuVuc { get; set; }
        public int? Tang { get; set; }
        public int? DayKe { get; set; }
        public int? SoKe { get; set; }
        public int? SoNgan { get; set; }
        public int SoLuongBanCoSan { get; set; }
        public bool DaChuanHoa { get; set; }
        public string MoTaViTri { get; set; }
    }

    /// <summary>
    /// Chuẩn hóa phần hiển thị vị trí sách nhưng luôn giữ nguyên mã kỹ thuật trong database.
    /// Các mã dưới đây được lấy từ dữ liệu/seed hiện tại của project; mã lạ sẽ ưu tiên
    /// tên vị trí mô tả nếu có, nếu không sẽ giữ nguyên để tránh suy đoán sai nghiệp vụ.
    /// </summary>
    public static class ViTriSachDisplay
    {
        private static readonly Dictionary<string, string> KhuVucNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "CNTT", "Công nghệ thông tin" },
            { "DATA", "Khoa học dữ liệu" },
            { "CS", "Khoa học máy tính" },
            { "AI", "Trí tuệ nhân tạo" },
            { "WEB", "Phát triển Web" },
            { "THAMKHAO", "Tham khảo" },
            { "XULY", "Xử lý nghiệp vụ" },
            { "KHOAHOC", "Khoa học tự nhiên" },
            { "VANHOC", "Văn học" },
            { "TINHCAM", "Tình cảm" },
            { "TAMLY", "Tâm lý" },
            { "KINHTE", "Kinh tế / Kinh doanh" },
            { "LICHSU", "Lịch sử" },
            { "KHO", "Kho sách" },
            { "REF", "Tham khảo" }
        };

        public static string TenKhuVuc(string khuVuc, string tenViTri = null)
        {
            string code = (khuVuc ?? string.Empty).Trim();
            if (code.Length == 0) return "Chưa xác định";
            string display;
            if (KhuVucNames.TryGetValue(code, out display)) return display;

            string fromName = TenKhuVucTuTenViTri(tenViTri, code);
            return string.IsNullOrWhiteSpace(fromName) ? code : fromName;
        }

        public static string TenKhuVucDayDu(string khuVuc, string tenViTri = null)
        {
            string ten = TenKhuVuc(khuVuc, tenViTri);
            return ten.StartsWith("Khu ", StringComparison.OrdinalIgnoreCase) ? ten : "Khu " + ten;
        }

        // Một số truy vấn legacy đang ghép chuỗi vị trí trực tiếp trong SQL.
        // Chỉ chuyển đổi chuỗi dùng để hiển thị, không đụng vào mã/KhuVuc trên DB.
        public static string ChuanHoaChuoiViTri(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            string[] parts = value.Split(new[] { " · " }, StringSplitOptions.None);
            int index = parts.Length > 3 && parts[1].StartsWith("Tầng ", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
            if (parts.Length <= index + 1 || !parts[index - 1].StartsWith("Tầng ", StringComparison.OrdinalIgnoreCase)) return value;
            if (parts[index].StartsWith("Dãy ", StringComparison.OrdinalIgnoreCase)) return value;
            parts[index] = TenKhuVucDayDu(parts[index].StartsWith("Khu ", StringComparison.OrdinalIgnoreCase) ? parts[index].Substring(4) : parts[index]);
            return string.Join(" · ", parts);
        }

        public static string TimMaKhuVucTheoTen(string tuKhoa)
        {
            string q = (tuKhoa ?? string.Empty).Trim();
            if (q.Length == 0) return null;
            foreach (var kv in KhuVucNames)
                if (kv.Value.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0)
                    return kv.Key;
            return null;
        }

        public static string DinhDang(bool daChuanHoa, int? tang, string khuVuc, int? dayKe, int? soKe, int? soNgan, string tenViTri = null, string maViTri = null, string tangLegacy = null, string keLegacy = null)
        {
            if (daChuanHoa)
            {
                var parts = new List<string>();
                if (tang.HasValue) parts.Add("Tầng " + tang.Value);
                if (!string.IsNullOrWhiteSpace(khuVuc)) parts.Add(TenKhuVucDayDu(khuVuc, tenViTri));
                if (dayKe.HasValue) parts.Add("Dãy " + dayKe.Value.ToString("00"));
                if (soKe.HasValue) parts.Add("Kệ " + soKe.Value.ToString("00"));
                if (soNgan.HasValue) parts.Add("Ngăn " + soNgan.Value.ToString("00"));
                return parts.Count == 0 ? "Chưa có chỉ dẫn vị trí" : string.Join(" · ", parts);
            }

            string legacy = !string.IsNullOrWhiteSpace(tenViTri) ? tenViTri.Trim() : (!string.IsNullOrWhiteSpace(maViTri) ? maViTri.Trim() : "Chưa có chỉ dẫn vị trí");
            var oldParts = new List<string> { "Vị trí cũ: " + legacy };
            if (!string.IsNullOrWhiteSpace(tangLegacy)) oldParts.Add(tangLegacy.Trim());
            if (!string.IsNullOrWhiteSpace(keLegacy)) oldParts.Add(keLegacy.Trim());
            return string.Join(" · ", oldParts);
        }

        private static string TenKhuVucTuTenViTri(string tenViTri, string code)
        {
            string name = (tenViTri ?? string.Empty).Trim();
            if (name.Length == 0 || name.IndexOf('·') >= 0 || string.Equals(name, code, StringComparison.OrdinalIgnoreCase)) return null;
            if (name.StartsWith("Kệ ", StringComparison.OrdinalIgnoreCase)) name = name.Substring(3).Trim();
            if (name.StartsWith("Khu ", StringComparison.OrdinalIgnoreCase)) name = name.Substring(4).Trim();
            // Tên kệ mang số hiệu không phải tên khu vực; không dùng làm nhãn khu vực.
            if (name.Length == 0 || char.IsDigit(name[0]) || name.StartsWith("Tầng ", StringComparison.OrdinalIgnoreCase)) return null;
            return name.Length == 0 ? null : name;
        }
    }
    public enum TinhTrangKhiTraSach : byte
    {
        ChuaKiemTra = 0,
        BinhThuong = 1,
        HuHongNhe = 2,
        HuHongNang = 3,
        Mat = 4
    }

    public class NhapSachItem
    {
        public int? ChiTietId { get; set; }
        public int DauSachId { get; set; }
        public string TieuDe { get; set; }
        public string ISBN { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; }
        public int SoBanDaPhatSinhSuDung { get; set; }
        public bool CoTheSuaSoLuong { get { return SoBanDaPhatSinhSuDung == 0; } }
        public decimal ThanhTien { get { return SoLuong * DonGia; } }
    }

    public class PhieuNhapDraft
    {
        public string OriginalSnapshot { get; set; }
        public int? Id { get; set; }
        public int? NguoiTaoId { get; set; }
        public string MaPhieuNhap { get; set; }
        public DateTime NgayNhap { get; set; } = DateTime.Today;
        public string NhaCungCap { get; set; }
        public int? NhaCungCapId { get; set; }
        public string GhiChu { get; set; }
        public List<NhapSachItem> ChiTiet { get; set; } = new List<NhapSachItem>();
    }
}

namespace QLThuVien.ET.QuanLySach
{
    public class SachRecordState
    {
        public bool Exists { get; set; }
        public int Status { get; set; }
        public int References { get; set; }
        public bool OpenLoan { get; set; }
        public bool ParentActive { get; set; } = true;
    }
}
