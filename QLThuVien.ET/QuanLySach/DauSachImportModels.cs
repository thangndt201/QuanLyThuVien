using System.Collections.Generic;

namespace QLThuVien.ET.QuanLySach
{
    /// <summary>Một dòng dữ liệu đọc từ file Excel nhập đầu sách (toàn bộ là chuỗi thô).</summary>
    public class DauSachImportRow
    {
        public int RowNumber { get; set; }
        public string ISBN { get; set; }
        public string TieuDe { get; set; }
        public string TacGia { get; set; }
        public string TheLoai { get; set; }
        public string NhaXuatBan { get; set; }
        public string NamXuatBan { get; set; }
        public string LanXuatBan { get; set; }
        public string NgonNgu { get; set; }
        public string SoTrang { get; set; }
        public string MucDo { get; set; }
        public string DinhHuong { get; set; }
        public string DoiTuongPhuHop { get; set; }
        public string TuKhoa { get; set; }
        public string MoTa { get; set; }
    }

    public class DauSachImportError
    {
        public int RowNumber { get; set; }
        public string TieuDe { get; set; }
        public string Message { get; set; }
        /// <summary>true = bỏ qua vì đã tồn tại; false = lỗi dữ liệu.</summary>
        public bool Skipped { get; set; }
    }

    /// <summary>Kết quả kiểm tra một dòng Excel trước khi lưu (dùng cho màn xem trước).</summary>
    public class DauSachImportCheck
    {
        public int Stt { get; set; }
        public int RowNumber { get; set; }
        public string TieuDe { get; set; }
        public string TacGia { get; set; }
        public string TheLoai { get; set; }
        public string NhaXuatBan { get; set; }
        public string NamXuatBan { get; set; }
        /// <summary>"Hợp lệ", "Bỏ qua" hoặc "Lỗi" (sau khi lưu có thêm "Đã lưu").</summary>
        public string TrangThai { get; set; }
        public string GhiChu { get; set; }
        public bool HopLe { get { return TrangThai == "Hợp lệ"; } }
        public DauSachImportRow Dong { get; set; }
    }

    public class DauSachImportResult
    {
        public int Total { get; set; }
        public int Added { get; set; }
        public string Message { get; set; }
        public List<int> AddedIds { get; } = new List<int>();
        public List<DauSachImportError> Issues { get; } = new List<DauSachImportError>();
        public int Skipped { get { int n = 0; foreach (var i in Issues) if (i.Skipped) n++; return n; } }
        public int Failed { get { int n = 0; foreach (var i in Issues) if (!i.Skipped) n++; return n; } }
    }
}
