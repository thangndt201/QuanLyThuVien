using System.Windows;
using System.Configuration;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.ViewModels.CoSoDuLieu;
using QLThuVien.GUI.Views.TaiKhoan;

namespace QLThuVien.GUI
{
    public partial class App : Application
    {
        public App()
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
            System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN")));
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var startup = new Window
            {
                Title = "Chuẩn bị thư viện", Width = 510, Height = 220,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = System.Windows.Media.Brushes.White
            };
            var panel = new System.Windows.Controls.StackPanel { Margin = new Thickness(28) };
            panel.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "Đang chuẩn bị cơ sở dữ liệu…", FontSize = 21, FontWeight = FontWeights.SemiBold,
                Foreground = System.Windows.Media.Brushes.MidnightBlue
            });
            panel.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "Lần đầu có thể mất khoảng một phút để tìm SQL Server và nạp dữ liệu ban đầu.",
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 20)
            });
            panel.Children.Add(new System.Windows.Controls.ProgressBar { IsIndeterminate = true, Height = 5 });
            startup.Content = panel;
            bool closed = false;
            startup.Closed += (s, args) => closed = true;
            startup.Show();
            var preparation = new DatabaseStartupViewModel();
            while (true)
            {
                var error = await preparation.PrepareAsync();
                if (closed) { Shutdown(); return; }
                if (error == null) break;
                if (MessageBox.Show(startup, error + "\n\nChọn OK để thử lại, Hủy để đóng ứng dụng.",
                    "Kết nối cơ sở dữ liệu", MessageBoxButton.OKCancel, MessageBoxImage.Warning) != MessageBoxResult.OK)
                { startup.Close(); Shutdown(); return; }
            }
            startup.Close();
            MoManHinhDangNhap();
        }

        public void MoManHinhDangNhap(Window cuaSoCu = null)
        {
            XacThucBUS.KetThucPhien();
            (cuaSoCu as MainWindow)?.ClearNavigationCache();
            bool boQuaDangNhap = false;
            bool.TryParse(ConfigurationManager.AppSettings["SkipLogin"], out boQuaDangNhap);

            if (boQuaDangNhap)
            {
                XacThucBUS authBUS = new XacThucBUS();
                NguoiDungSession session;
                OperationResult ketQua = authBUS.DangNhap("admin", "Admin@123", out session);

                if (!ketQua.Success || session == null)
                {
                    MessageBox.Show(
                        "Không thể tự đăng nhập tài khoản admin.\n\n" + ketQua.Message,
                        "Debug Login", MessageBoxButton.OK, MessageBoxImage.Warning);
                    Shutdown();
                    return;
                }

                MoMainWindow(session, cuaSoCu);
                return;
            }

            if (cuaSoCu != null) cuaSoCu.Hide();

            var login = new DangNhapWindow();
            bool? result = login.ShowDialog();

            if (result == true && login.Session != null &&
                (login.ResultMode == LoginWindowMode.Authenticated || login.ResultMode == LoginWindowMode.PublicLookup))
            {
                MoMainWindow(login.Session, cuaSoCu);
                return;
            }

            if (cuaSoCu != null) cuaSoCu.Close();
            Shutdown();
        }

        private void MoMainWindow(NguoiDungSession session, Window cuaSoCu)
        {
            if (cuaSoCu != null) cuaSoCu.Hide();

            var main = new MainWindow(session);
            MainWindow = main;
            main.Closed += (s, e) =>
            {
                if (ReferenceEquals(MainWindow, main)) Shutdown();
            };
            main.Show();

            if (cuaSoCu != null) cuaSoCu.Close();
        }

        public void DangXuat(Window current)
        {
            var answer = MessageBox.Show("Bạn có chắc muốn đăng xuất?", "Đăng xuất", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return;
            MoManHinhDangNhap(current);
        }

        public void DangNhapTuCheDoKhach(Window current)
        {
            // Không cần xác nhận đăng xuất vì Guest không có phiên tài khoản thật.
            MoManHinhDangNhap(current);
        }
    }
}
