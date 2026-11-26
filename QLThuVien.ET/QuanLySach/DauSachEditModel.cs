using System.Collections.Generic;

namespace QLThuVien.ET.QuanLySach
{
    /// <summary>
    /// Dữ liệu trên form Đầu sách. Các danh sách Id được lưu cùng giao dịch
    /// với bản ghi Đầu sách để người dùng chỉ cần bấm một nút Lưu.
    /// </summary>
    public class DauSachEditModel
    {
        public string OriginalSnapshot { get; set; }
        public int? Id { get; set; }
        public string ISBN { get; set; }
        public string TieuDe { get; set; }
        public int? NhaXuatBanId { get; set; }
        public int? NamXuatBan { get; set; }
        public string LanXuatBan { get; set; }
        public string NgonNgu { get; set; }
        public int? SoTrang { get; set; }
        public int? MucDo { get; set; }
        public int? DinhHuongNoiDung { get; set; }
        public string DoiTuongPhuHop { get; set; }
        public string MoTa { get; set; }
        public string AnhBia { get; set; }
        public bool TrangThai { get; set; } = true;

        public List<int> TheLoaiIds { get; set; } = new List<int>();
        public List<int> TacGiaIds { get; set; } = new List<int>();
        public List<int> TuKhoaIds { get; set; } = new List<int>();
    }
}
