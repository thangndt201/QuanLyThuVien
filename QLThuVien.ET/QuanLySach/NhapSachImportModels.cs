using System.Collections.Generic;

namespace QLThuVien.ET.QuanLySach
{
    /// <summary>Một dòng đọc từ file Excel nhập sách nhanh (chuỗi thô).</summary>
    public class NhapSachImportRow
    {
        public int RowNumber { get; set; }
        public string ISBN { get; set; }
        public string TieuDe { get; set; }
        public string NhaCungCap { get; set; }
        public string SoLuong { get; set; }
        public string DonGia { get; set; }
    }

    /// <summary>Kết quả kiểm tra một dòng trước khi lưu (màn xem trước).</summary>
    public class NhapSachImportCheck
    {
        public int Stt { get; set; }
        public int RowNumber { get; set; }
        public string ISBN { get; set; }
        public string TieuDe { get; set; }
        public string NhaCungCap { get; set; }
        public string SoLuong { get; set; }
        public string DonGia { get; set; }
        /// <summary>"Hợp lệ", "Bỏ qua" hoặc "Lỗi" (sau khi lưu có thêm "Đã lưu").</summary>
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }
        public int DauSachId { get; set; }
        public int NhaCungCapId { get; set; }
        public int SoLuongSo { get; set; }
        public decimal DonGiaSo { get; set; }
        public decimal ThanhTien { get { return SoLuongSo * DonGiaSo; } }
        public bool HopLe { get { return TrangThai == "Hợp lệ"; } }
        public NhapSachImportRow Dong { get; set; }
    }

    public class NhapSachImportResult
    {
        public int Total { get; set; }
        public int SavedRows { get; set; }
        public string Message { get; set; }
        public List<int> PhieuIds { get; } = new List<int>();
        public List<string> PhieuCodes { get; } = new List<string>();
        public Dictionary<int, string> PhieuTheoDong { get; } = new Dictionary<int, string>();
        public List<DauSachImportError> Issues { get; } = new List<DauSachImportError>();
    }
}
