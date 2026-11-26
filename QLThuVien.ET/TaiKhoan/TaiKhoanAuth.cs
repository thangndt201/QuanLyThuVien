using System.Collections.Generic;

namespace QLThuVien.ET.TaiKhoan
{
    public class TaiKhoanAuth
    {
        public int Id { get; set; }
        public string TenDangNhap { get; set; }
        public string MatKhauHash { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string SoDienThoai { get; set; }
        public bool TrangThai { get; set; }
        public List<string> VaiTro { get; set; } = new List<string>();
        public List<string> Quyen { get; set; } = new List<string>();
    }
}
