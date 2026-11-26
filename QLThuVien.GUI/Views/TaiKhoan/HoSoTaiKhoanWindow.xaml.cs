using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.Views.TaiKhoan
{
    public partial class HoSoTaiKhoanWindow : Window
    {
        private readonly NguoiDungSession _session;
        private readonly XacThucBUS _bus = new XacThucBUS();
        public bool ProfileChanged { get; private set; }
        public HoSoTaiKhoanWindow(NguoiDungSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session)); InitializeComponent();
            TxtUsername.Text=_session.TenDangNhap;TxtHoTen.Text=_session.HoTen;TxtEmail.Text=_session.Email;TxtSDT.Text=_session.SoDienThoai;TxtVaiTro.Text=string.Join(", ",_session.VaiTro??new System.Collections.Generic.List<string>());
        }
        private void BtnLuu_Click(object sender,RoutedEventArgs e){var r=_bus.CapNhatThongTin(_session,TxtHoTen.Text,TxtEmail.Text,TxtSDT.Text);MessageBox.Show(r.Message,r.Success?"Thành công":"Không thể cập nhật",MessageBoxButton.OK,r.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(r.Success)ProfileChanged=true;}
        private void BtnDoiMatKhau_Click(object sender,RoutedEventArgs e){var r=_bus.DoiMatKhau(_session,PwdCu.Password,PwdMoi.Password,PwdXacNhan.Password);MessageBox.Show(r.Message,r.Success?"Thành công":"Đổi mật khẩu",MessageBoxButton.OK,r.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(r.Success){PwdCu.Clear();PwdMoi.Clear();PwdXacNhan.Clear();}}
        private void BtnDong_Click(object sender,RoutedEventArgs e){Close();}
    }
}
