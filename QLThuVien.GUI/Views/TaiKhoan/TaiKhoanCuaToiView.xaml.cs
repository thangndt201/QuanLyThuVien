using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.TaiKhoan;

namespace QLThuVien.GUI.Views.TaiKhoan
{
    public partial class TaiKhoanCuaToiView : UserControl
    {
        private readonly NguoiDungSession _session;
        private readonly TaiKhoanCuaToiViewModel _vm = new TaiKhoanCuaToiViewModel();

        public TaiKhoanCuaToiView(NguoiDungSession session, Action<UserControl> navigate = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            InitializeComponent();
            Loaded += (s, e) => LoadAll();
        }

        private void LoadAll()
        {
            try
            {
                LoadAvatar();
                if (_session.IsReaderPortal)
                {
                    ReaderRoot.Visibility = Visibility.Visible;
                    StaffRoot.Visibility = Visibility.Collapsed;
                    var reader = _vm.LayThongTinDocGia(_session);
                    if (reader == null || reader.Rows.Count == 0)
                    {
                        ShowReaderUnavailable("Tài khoản chưa được liên kết với hồ sơ độc giả. Vui lòng liên hệ quản trị viên thư viện để được hỗ trợ.");
                        return;
                    }
                    var row = reader.Rows[0];
                    if (Convert.ToInt32(row["TrangThai"]) != 1)
                    {
                        ShowReaderUnavailable("Hồ sơ độc giả của bạn hiện đã ngừng hoạt động. Vui lòng liên hệ thư viện để được hỗ trợ.");
                        return;
                    }
                    ReaderDataRoot.Visibility = Visibility.Visible;
                    LoadReader(row);
                }
                else
                {
                    ReaderRoot.Visibility = Visibility.Collapsed;
                    StaffRoot.Visibility = Visibility.Visible;
                    LoadStaff();
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Trace.TraceError("[MyAccount][Authorization] " + ex);
                if (_session.IsReaderPortal) ShowReaderUnavailable("Không thể xác minh quyền truy cập Cổng độc giả. Vui lòng đăng nhập lại.");
                else MessageBox.Show("Bạn không có quyền xem thông tin này.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (SqlException ex)
            {
                Trace.TraceError("[MyAccount][SQL] " + ex);
                if (_session.IsReaderPortal)
                    ShowReaderUnavailable(IsConnectionFailure(ex)
                        ? "Không thể kết nối đến cơ sở dữ liệu lúc này. Vui lòng kiểm tra SQL Server và thử lại."
                        : "Không thể tải thông tin cá nhân lúc này. Vui lòng thử lại hoặc liên hệ quản trị viên.");
                else MessageBox.Show("Không thể tải thông tin cá nhân lúc này. Vui lòng thử lại.", "Không thể tải thông tin cá nhân", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                Trace.TraceError("[MyAccount][Unexpected] " + ex);
                if (_session.IsReaderPortal) ShowReaderUnavailable("Không thể tải thông tin cá nhân lúc này. Vui lòng thử lại hoặc liên hệ quản trị viên.");
                else MessageBox.Show("Không thể tải thông tin cá nhân lúc này. Vui lòng thử lại.", "Không thể tải thông tin cá nhân", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ShowReaderUnavailable(string message)
        {
            ReaderDataRoot.Visibility = Visibility.Collapsed;
            ReaderWarning.Visibility = Visibility.Visible;
            TxtReaderWarning.Text = message;
        }

        private void LoadStaff()
        {
            var dt = _vm.LayTaiKhoan(_session.Id);
            if (dt.Rows.Count == 0) return;
            var r = dt.Rows[0];
            string roles = DisplayRoles(Convert.ToString(r["VaiTro"]));
            bool active = Convert.ToBoolean(r["TrangThai"]);
            TxtStaffName.Text = Convert.ToString(r["HoTen"]);
            TxtStaffUser.Text = Convert.ToString(r["TenDangNhap"]);
            TxtStaffRoles.Text = roles;
            TxtStaffStatus.Text = active ? "● Hoạt động" : "● Bị khóa";
            TxtStaffStatus.Foreground = active ? new SolidColorBrush(Color.FromRgb(0x86, 0xEF, 0xAC)) : new SolidColorBrush(Color.FromRgb(0xFC, 0xA5, 0xA5));
            TxtInfoName.Text = Convert.ToString(r["HoTen"]);
            TxtInfoUser.Text = Convert.ToString(r["TenDangNhap"]);
            TxtInfoEmail.Text = Blank(r["Email"]);
            TxtInfoPhone.Text = Blank(r["SoDienThoai"]);
            TxtInfoRoles.Text = roles;
            TxtInfoStatus.Text = active ? "Hoạt động" : "Bị khóa";
            TxtInfoStatus.Foreground = active ? (Brush)FindResource("BrushGreen") : new SolidColorBrush(Color.FromRgb(180, 35, 24));
            TxtInfoCreated.Text = r["NgayTao"] == DBNull.Value ? "—" : Convert.ToDateTime(r["NgayTao"]).ToString("dd/MM/yyyy HH:mm");
            GridStaffPermissions.ItemsSource = _vm.LayQuyen(_session.Id).DefaultView;
        }

        private void LoadReader(DataRow r)
        {
            ReaderWarning.Visibility = Visibility.Collapsed;
            TxtMaDocGia.Text = Convert.ToString(r["MaDocGia"]);
            TxtSoThe.Text = r["SoThe"] == DBNull.Value ? "Chưa cấp thẻ" : Convert.ToString(r["SoThe"]);
            TxtHetHan.Text = r["NgayHetHan"] == DBNull.Value ? "—" : Convert.ToDateTime(r["NgayHetHan"]).ToString("dd/MM/yyyy");

            if (r["TrangThaiThe"] == DBNull.Value)
            {
                TxtTrangThaiThe.Text = "Chưa có thẻ";
                TxtTrangThaiThe.Foreground = (Brush)FindResource("BrushMuted");
            }
            else
            {
                bool active = Convert.ToInt32(r["TrangThaiThe"]) == 1;
                TxtTrangThaiThe.Text = active ? "Đang hoạt động" : "Bị khóa";
                TxtTrangThaiThe.Foreground = active ? (Brush)FindResource("BrushGreen") : new SolidColorBrush(Color.FromRgb(180, 35, 24));
                if (!active)
                {
                    string reason = r.Table.Columns.Contains("GhiChuThe") && r["GhiChuThe"] != DBNull.Value ? Convert.ToString(r["GhiChuThe"]) : string.Empty;
                    ReaderWarning.Visibility = Visibility.Visible;
                    TxtReaderWarning.Text = string.IsNullOrWhiteSpace(reason)
                        ? "Thẻ thư viện đang bị khóa. Vui lòng liên hệ quầy thư viện để được hỗ trợ."
                        : "Thẻ thư viện đang bị khóa. Lý do/Ghi chú: " + reason;
                }
            }

            LoadReaderTableSafely("Đang mượn", () => _vm.LayDangMuon(_session), GridDangMuon, EmptyDangMuon, "Bạn hiện không có sách đang mượn.");
            LoadReaderTableSafely("Lịch sử mượn trả", () => _vm.LayLichSu(_session), GridLichSu, EmptyLichSu, "Bạn chưa có lịch sử mượn trả đã hoàn tất.");
            LoadReaderTableSafely("Khoản phạt", () => _vm.LayKhoanPhat(_session), GridPhat, EmptyPhat, "Bạn hiện không có khoản phạt nào.");

            TxtReaderName.Text = Blank(r["HoTen"]);
            TxtReaderCode.Text = "Mã độc giả: " + Blank(r["MaDocGia"]);
            TxtReaderRole.Text = DisplayRoles(string.Join(",", _session.VaiTro ?? new System.Collections.Generic.List<string>()));
            TxtRdUser.Text = _session.TenDangNhap;
            TxtRdEmail.Text = string.IsNullOrWhiteSpace(_session.Email) ? "—" : _session.Email;
            TxtRdPhone.Text = string.IsNullOrWhiteSpace(_session.SoDienThoai) ? "—" : _session.SoDienThoai;
        }


        private void LoadReaderTableSafely(string section, Func<DataTable> loader, DataGrid grid, TextBlock empty, string emptyText)
        {
            try
            {
                var data = loader();
                grid.ItemsSource = data == null ? null : data.DefaultView;
                empty.Text = emptyText;
                SetEmpty(grid, empty, data == null || data.Rows.Count == 0);
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Trace.TraceError("[MyAccount][" + section + "] " + ex);
                grid.ItemsSource = null;
                grid.Visibility = Visibility.Collapsed;
                empty.Text = "Không thể tải " + section.ToLowerInvariant() + " lúc này.";
                empty.Visibility = Visibility.Visible;
            }
        }

        private static bool IsConnectionFailure(SqlException ex)
        {
            if (ex == null) return false;
            switch (ex.Number)
            {
                case -1:
                case 2:
                case 53:
                case 233:
                case 18456:
                case 10060:
                case 10061:
                case 11001:
                    return true;
                default:
                    return false;
            }
        }

        private static void SetEmpty(DataGrid grid, TextBlock empty, bool isEmpty)
        {
            grid.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
            empty.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadAvatar()
        {
            var owner = Window.GetWindow(this) as MainWindow;
            var image = owner?.AccountAvatar;
            StaffAvatarCircle.Fill = image ?? (Brush)FindResource("BrushAccentSoft");
            ReaderAvatarCircle.Fill = image ?? (Brush)FindResource("BrushAccentSoft");
            StaffAvatarFallback.Visibility = image == null ? Visibility.Visible : Visibility.Collapsed;
            ReaderAvatarFallback.Visibility = image == null ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnAvatar_Click(object sender, RoutedEventArgs e)
        {
            var owner = Window.GetWindow(this) as MainWindow;
            var w = new DoiAnhDaiDienWindow(_session) { Owner = owner };
            if (w.ShowDialog() == true)
            {
                owner?.SetAccountAvatar(w.SavedImage);
                LoadAvatar();
            }
        }

        public void SelectReaderTab(string key)
        {
            if (!_session.IsReaderPortal) return;
            switch ((key ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "dangmuon": ReaderTabs.SelectedItem = TabDangMuon; break;
                case "lichsu": ReaderTabs.SelectedItem = TabLichSu; break;
                case "khoanphat": ReaderTabs.SelectedItem = TabKhoanPhat; break;
                case "taikhoan": ReaderTabs.SelectedItem = TabTaiKhoan; break;
            }
        }

        private static string Blank(object x) { return x == null || x == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(x)) ? "—" : Convert.ToString(x); }
        private static string DisplayRoles(string csv) { return string.Join(", ", (csv ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => DisplayMetadata.Role(x.Trim()))); }
        private void BtnEditProfile_Click(object s, RoutedEventArgs e)
        {
            var w = new HoSoTaiKhoanWindow(_session) { Owner = Window.GetWindow(this) };
            w.ShowDialog();
            if (w.ProfileChanged) LoadAll();
        }
    }
}
