using System.Windows;
using System.Windows.Media;
using QLThuVien.BUS.TaiKhoan;

namespace QLThuVien.GUI.Views.TaiKhoan
{
    public partial class QuenMatKhauWindow : Window
    {
        private readonly XacThucBUS _auth = new XacThucBUS();
        private string _verificationToken;
        private int? _userIdDaXacMinh;
        public string TenDangNhapDaDatLai { get; private set; }

        public QuenMatKhauWindow(string tenDangNhap = null)
        {
            InitializeComponent();
            TxtTenDangNhap.Text = tenDangNhap ?? string.Empty;
            Loaded += (s, e) =>
            {
                MaxHeight = SystemParameters.WorkArea.Height - 20;
                if (Height > MaxHeight) Height = MaxHeight;
                if (string.IsNullOrWhiteSpace(TxtTenDangNhap.Text)) TxtTenDangNhap.Focus();
                else TxtEmail.Focus();
            };
        }

        private void BtnXacMinh_Click(object sender, RoutedEventArgs e)
        {
            TxtThongBao.Text = string.Empty;
            int userId;
            string token;
            var kq = _auth.XacMinhQuenMatKhau(TxtTenDangNhap.Text, TxtEmail.Text, out userId, out token);
            if (!kq.Success)
            {
                PanelDatLai.Visibility = Visibility.Collapsed;
                BtnDatLai.Visibility = Visibility.Collapsed;
                _userIdDaXacMinh = null;
                _verificationToken = null;
                MessageBox.Show(kq.Message, "Không thể xác minh", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _userIdDaXacMinh = userId;
            _verificationToken = token;
            PanelDatLai.Visibility = Visibility.Visible;
            BtnDatLai.Visibility = Visibility.Visible;
            BtnXacMinh.IsEnabled = false;
            TxtTenDangNhap.IsReadOnly = true;
            TxtEmail.IsReadOnly = true;
            TxtThongBao.Foreground = Brushes.SeaGreen;
            TxtThongBao.Text = "Xác minh thành công. Hãy đặt mật khẩu mới.";
            TxtMatKhauMoi.FocusInput();
        }

        private void BtnDatLai_Click(object sender, RoutedEventArgs e)
        {
            if (!_userIdDaXacMinh.HasValue || string.IsNullOrWhiteSpace(_verificationToken))
            {
                TxtThongBao.Foreground = Brushes.Firebrick;
                TxtThongBao.Text = "Vui lòng xác minh tài khoản trước.";
                return;
            }

            var kq = _auth.DatLaiMatKhauQuen(_userIdDaXacMinh.Value, _verificationToken, TxtMatKhauMoi.Password, TxtXacNhan.Password);
            TxtThongBao.Foreground = kq.Success ? Brushes.SeaGreen : Brushes.Firebrick;
            TxtThongBao.Text = kq.Message;
            if (!kq.Success) return;

            TenDangNhapDaDatLai = TxtTenDangNhap.Text.Trim();
            MessageBox.Show("Đặt lại mật khẩu thành công.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
        }

        private void BtnDong_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
