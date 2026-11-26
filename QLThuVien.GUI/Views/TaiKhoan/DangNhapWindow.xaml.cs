using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.Views.TaiKhoan
{
    public enum LoginWindowMode
    {
        None = 0,
        Authenticated = 1,
        PublicLookup = 2
    }

    public partial class DangNhapWindow : Window
    {
        private readonly XacThucBUS _auth = new XacThucBUS();
        private bool _loggingIn;
        public NguoiDungSession Session { get; private set; }
        public LoginWindowMode ResultMode { get; private set; }

        public DangNhapWindow()
        {
            InitializeComponent();
            ResultMode = LoginWindowMode.None;
            Closing += (s, e) => { if (_loggingIn) e.Cancel = true; };
            Loaded += (s, e) =>
            {
                // Giữ toàn bộ login card trong vùng làm việc ở màn hình 1366x768 và các màn hình thấp hơn.
                MaxHeight = SystemParameters.WorkArea.Height - 12;
                MaxWidth = SystemParameters.WorkArea.Width - 12;
                if (Height > MaxHeight) Height = MaxHeight;
                if (Width > MaxWidth) Width = MaxWidth;
                TxtTenDangNhap.Focus();
                CapNhatPlaceholder();
            };
        }

        private void TxtTenDangNhap_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            CapNhatPlaceholder();
        }

        private void CapNhatPlaceholder()
        {
            if (TxtPlaceholderUser == null || TxtTenDangNhap == null) return;
            TxtPlaceholderUser.Visibility = string.IsNullOrEmpty(TxtTenDangNhap.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private async void BtnDangNhap_Click(object sender, RoutedEventArgs e)
        {
            if (_loggingIn) return;
            TxtLoi.Text = string.Empty;
            string username = TxtTenDangNhap.Text;
            string password = TxtMatKhau.Password;
            var button = (Button)sender;
            _loggingIn = true;
            button.IsEnabled = TxtTenDangNhap.IsEnabled = TxtMatKhau.IsEnabled = false;
            try
            {
                var (result, session) = await Task.Run(() =>
                {
                    NguoiDungSession authenticated;
                    var outcome = _auth.DangNhap(username, password, out authenticated);
                    return (outcome, authenticated);
                });
                if (!result.Success)
                {
                    TxtLoi.Text = result.Message;
                    return;
                }

                Session = session;
                ResultMode = LoginWindowMode.Authenticated;
            }
            finally
            {
                _loggingIn = false;
                button.IsEnabled = TxtTenDangNhap.IsEnabled = TxtMatKhau.IsEnabled = true;
            }

            DialogResult = true;
        }

        private void BtnTraCuuCongKhai_Click(object sender, RoutedEventArgs e)
        {
            if (_loggingIn) return;
            // Guest chỉ tồn tại trong bộ nhớ ứng dụng, không tạo NguoiDung/VaiTro/mapping trong DB.
            Session = XacThucBUS.BatDauPhienKhach();
            ResultMode = LoginWindowMode.PublicLookup;
            DialogResult = true;
        }

        private void BtnQuenMatKhau_Click(object sender, RoutedEventArgs e)
        {
            if (_loggingIn) return;
            var dialog = new QuenMatKhauWindow(TxtTenDangNhap.Text) { Owner = this };
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.TenDangNhapDaDatLai))
            {
                TxtTenDangNhap.Text = dialog.TenDangNhapDaDatLai;
                TxtMatKhau.Clear();
                TxtMatKhau.FocusInput();
            }
        }
    }
}
