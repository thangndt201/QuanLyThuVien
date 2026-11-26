using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanTriHeThong;

namespace QLThuVien.GUI.Views.QuanTriHeThong
{
    public enum AccountListMode
    {
        Reader,
        Staff
    }

    public partial class DanhSachTaiKhoanView : UserControl
    {
        private sealed class RoleFilterOption
        {
            public string Code { get; set; }
            public string DisplayName { get; set; }
        }

        private readonly NguoiDungSession _session;
        private readonly AccountListMode _mode;
        private readonly QuanTriHeThongViewModel _vm = new QuanTriHeThongViewModel();
        private readonly PaginationControl _pager = new PaginationControl();
        private readonly DispatcherTimer _searchTimer;
        private bool _loading;
        private int _currentPage = 1;
        private int _pageSize = 20;

        public DanhSachTaiKhoanView(NguoiDungSession session, AccountListMode mode)
        {
            _session = session;
            _mode = mode;
            InitializeComponent();
            PagerHost.Content = _pager;
            _pager.PageRequested = page => { _currentPage = page; LoadData(false); };
            _pager.PageSizeChanged = size => { _pageSize = size; _currentPage = 1; LoadData(false); };
            _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _searchTimer.Tick += (s, e) => { _searchTimer.Stop(); if (!_loading) LoadData(true); };
            Loaded += (s, e) =>
            {
                ConfigureMode();
                BuildRoleFilter();
                LoadData(false);
            };
        }

        private void ConfigureMode()
        {
            bool staff = _mode == AccountListMode.Staff;
            BtnAddStaff.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;
            CboRole.Visibility = staff ? Visibility.Visible : Visibility.Collapsed;
            RoleColumn.Width = staff ? new GridLength(190) : new GridLength(0);
            RoleGapColumn.Width = staff ? new GridLength(12) : new GridLength(0);
            EmptyTitle.Text = staff ? "Không tìm thấy tài khoản nhân viên" : "Không tìm thấy tài khoản độc giả";
        }

        private string AccountGroup => _mode == AccountListMode.Staff ? "NHANVIEN" : "DOCGIA";

        private void LoadData(bool resetPage)
        {
            if (resetPage) _currentPage = 1;
            try
            {
                var selectedRole = CboRole.SelectedItem as RoleFilterOption;
                string role = _mode == AccountListMode.Staff && selectedRole != null ? selectedRole.Code : string.Empty;
                int status = CboStatus.SelectedIndex == 1 ? 1 : CboStatus.SelectedIndex == 2 ? 0 : -1;
                var result = _vm.LayTaiKhoanPage(_session.Id, (TxtSearch.Text ?? string.Empty).Trim(), role, status, AccountGroup, _currentPage, _pageSize);
                GridUsers.ItemsSource = result.Items.DefaultView;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                TxtSummary.Text = result.TotalItems + (_mode == AccountListMode.Staff ? " tài khoản nhân viên" : " tài khoản độc giả");
                EmptyState.Visibility = result.TotalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BuildRoleFilter()
        {
            _loading = true;
            var selected = CboRole.SelectedItem as RoleFilterOption;
            string selectedCode = selected == null ? string.Empty : selected.Code;
            CboRole.Items.Clear();
            CboRole.DisplayMemberPath = "DisplayName";
            CboRole.Items.Add(new RoleFilterOption { Code = string.Empty, DisplayName = "Tất cả vai trò" });
            if (_mode == AccountListMode.Staff)
            {
                foreach (var role in _vm.LayVaiTroNhanVienLuaChon(_session.Id))
                    CboRole.Items.Add(new RoleFilterOption { Code = role.Text, DisplayName = DisplayMetadata.Role(role.Text) });
            }
            CboRole.SelectedItem = CboRole.Items.Cast<RoleFilterOption>().FirstOrDefault(x => string.Equals(x.Code, selectedCode, StringComparison.OrdinalIgnoreCase))
                                   ?? (RoleFilterOption)CboRole.Items[0];
            _loading = false;
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            if (!IsLoaded || _loading) return;
            if (sender is TextBox) { _searchTimer.Stop(); _searchTimer.Start(); }
            else { _searchTimer.Stop(); LoadData(true); }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            _searchTimer.Stop();
            _loading = true;
            TxtSearch.Clear();
            CboRole.SelectedIndex = 0;
            CboStatus.SelectedIndex = 0;
            _loading = false;
            LoadData(true);
        }

        private void BtnAddStaff_Click(object sender, RoutedEventArgs e)
        {
            if (_mode != AccountListMode.Staff) return;
            if (HopThoaiQuanTriHeThong.AddStaffAccount(this, _session, _vm))
            {
                BuildRoleFilter();
                LoadData(true);
            }
        }

        private DataRowView RowFrom(object sender) => (sender as FrameworkElement)?.DataContext as DataRowView;

        private void GridUsers_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var row = GridUsers.SelectedItem as DataRowView;
            if (row != null) HopThoaiQuanTriHeThong.ShowAccountDetail(this, row, _session, _mode, () => LoadData(false));
        }

        private void BtnMenu_Click(object sender, RoutedEventArgs e)
        {
            var row = RowFrom(sender);
            if (row == null) return;
            var menu = new ContextMenu();
            Add(menu, "Xem chi tiết", () => HopThoaiQuanTriHeThong.ShowAccountDetail(this, row, _session, _mode, () => LoadData(false)));
            Add(menu, "Sửa thông tin", () => { if (HopThoaiQuanTriHeThong.EditAccount(this, row, _session, _vm, _mode)) LoadData(false); });
            Add(menu, "Đặt lại mật khẩu", () => HopThoaiQuanTriHeThong.ResetPassword(this, Convert.ToInt32(row["Id"]), Convert.ToString(row["TenDangNhap"]), _session, _vm));
            menu.Items.Add(new Separator());
            bool active = Convert.ToBoolean(row["TrangThai"]);
            var toggle = new MenuItem { Header = active ? "Khóa tài khoản" : "Mở khóa tài khoản" };
            toggle.Click += (s2, e2) => HopThoaiQuanTriHeThong.ChangeAccountStatus(this, row, _session, _vm, () => LoadData(false));
            menu.Items.Add(toggle);
            menu.IsOpen = true;
        }

        private static void Add(ContextMenu menu, string text, Action action)
        {
            var item = new MenuItem { Header = text };
            item.Click += (s, e) => action();
            menu.Items.Add(item);
        }
    }
}
