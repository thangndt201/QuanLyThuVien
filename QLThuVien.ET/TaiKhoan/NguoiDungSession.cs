using System.Collections.Generic;
using System.Linq;

namespace QLThuVien.ET.TaiKhoan
{
    public class NguoiDungSession
    {
        public int Id { get; set; }
        public string TenDangNhap { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public string SoDienThoai { get; set; }
        public bool IsGuest { get; set; }
        public List<string> VaiTro { get; set; } = new List<string>();
        public List<string> Quyen { get; set; } = new List<string>();

        public static NguoiDungSession TaoKhach()
        {
            return new NguoiDungSession
            {
                Id = 0,
                TenDangNhap = "GUEST",
                HoTen = "Khách",
                IsGuest = true,
                VaiTro = new List<string>(),
                Quyen = new List<string>()
            };
        }

        public bool CoVaiTro(string vaiTro)
        {
            if (IsGuest) return false;
            return VaiTro != null && VaiTro.Any(x => string.Equals(x, vaiTro, System.StringComparison.OrdinalIgnoreCase));
        }

        public bool CoQuyen(string maQuyen)
        {
            if (IsGuest) return false;
            return Quyen != null && Quyen.Any(x => string.Equals(x, maQuyen, System.StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Tài khoản chỉ mang vai trò DOCGIA sẽ sử dụng Cổng độc giả riêng.
        /// Tài khoản có thêm vai trò nhân viên/quản trị vẫn giữ giao diện và quyền của nhân viên.
        /// </summary>
        public bool IsReaderPortal
        {
            get
            {
                if (IsGuest || !CoVaiTro("DOCGIA") || VaiTro == null || VaiTro.Count == 0) return false;
                return VaiTro.All(x => string.Equals(x, "DOCGIA", System.StringComparison.OrdinalIgnoreCase));
            }
        }

        public string VaiTroChinh
        {
            get
            {
                if (IsGuest) return "GUEST";
                if (CoVaiTro("ADMIN")) return "ADMIN";
                if (CoVaiTro("QUANLYKHO")) return "QUANLYKHO";
                if (CoVaiTro("NHANVIEN_MUONTRA")) return "NHANVIEN_MUONTRA";
                if (CoVaiTro("DOCGIA")) return "DOCGIA";
                return VaiTro != null && VaiTro.Count > 0 ? VaiTro[0] : "NGUOIDUNG";
            }
        }
    }
}
