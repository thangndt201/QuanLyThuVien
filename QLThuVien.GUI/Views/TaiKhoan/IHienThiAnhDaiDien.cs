using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace QLThuVien.GUI.Views.TaiKhoan
{
    /// <summary>View muốn hiển thị ảnh đại diện của tài khoản đang đăng nhập; MainWindow gọi khi ảnh thay đổi.</summary>
    internal interface IHienThiAnhDaiDien
    {
        void ApplyAvatar(Brush avatar);
    }
}
