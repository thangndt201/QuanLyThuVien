using System;
using System.Data;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media.Animation;
using System.Windows.Media;
using QLThuVien.ET.DungChung;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.ViewModels.QuanLyDocGia;

namespace QLThuVien.GUI.Views.QuanLyDocGia
{
    public partial class DocGiaView : UserControl
    {
        private readonly DocGiaViewModel _vm = new DocGiaViewModel();
        private readonly TheDocGiaViewModel _cardVm = new TheDocGiaViewModel();
        private readonly Action<UserControl> _navigate;
        private readonly int _userId;
        private readonly int? _openDocGiaId;
        private readonly UserControl _backView;
        private int _currentDocGiaId;
        private DataTable _detailTable;
        private readonly DispatcherTimer _searchTimer;
        private bool _filtersReady;
        private int _listLoadVersion;
        private readonly PaginationControl _pager = new PaginationControl();
        private int _currentPage = 1;
        private int _pageSize = 20;
        private DocGiaEditDialog _inlineEditor;
        private bool _readerClosing;
        private bool _ignoreReaderTabChange;
        private int _rememberedTab;


        public DocGiaView(Action<UserControl> navigate, int userId, int? openDocGiaId = null, UserControl backView = null)
        {
            InitializeComponent();
            _navigate = navigate;
            _userId = userId;
            _openDocGiaId = openDocGiaId;
            _backView = backView;
            PagerHost.Content = _pager;
            _pager.PageRequested = delegate(int page) { _currentPage = page; LoadList(false); };
            _pager.PageSizeChanged = delegate(int size) { _pageSize = size; _currentPage = 1; LoadList(false); };
            _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _searchTimer.Tick += delegate { _searchTimer.Stop(); if (_filtersReady) LoadList(true); };
            Loaded += DocGiaView_Loaded;
            Unloaded += delegate
            {
                _filtersReady = false;
                _searchTimer.Stop();
                ++_listLoadVersion;
            };
            SizeChanged += (s,e) => {
                ReaderSlideShell.Width = Math.Min(Math.Max(650, ActualWidth * .75), Math.Max(300, ActualWidth));
            };
            PreviewKeyDown += (s,e) => {
                if (e.Key == Key.Escape && ReaderSlideLayer.Visibility == Visibility.Visible) {
                    e.Handled = true; CloseReaderPanel();
                }
            };
        }

        private void DocGiaView_Loaded(object sender, RoutedEventArgs e)
        {
            _filtersReady = true;
            LoadList();
            if (_openDocGiaId.HasValue) ShowDetail(_openDocGiaId.Value);
        }

        private int ReaderStatusFilter
        {
            get { return Convert.ToInt32((CboTrangThai.SelectedItem as ComboBoxItem)?.Tag ?? ReaderActiveFilter.Tag); }
        }

        private string AccountStatusFilter
        {
            get { return (CboTrangThaiTaiKhoan.SelectedItem as ComboBoxItem)?.Tag as string ?? string.Empty; }
        }

        private void LoadList() { LoadList(false); }
        private async void LoadList(bool resetPage)
        {
            int? selectedId = null;
            var selected = GridData.SelectedItem as DataRowView;
            if (!resetPage && selected != null && selected["Id"] != DBNull.Value)
                selectedId = Convert.ToInt32(selected["Id"]);
            var verticalScroll = FindReaderVisualChild<ScrollViewer>(GridData);
            double rememberedOffset = verticalScroll == null ? 0 : verticalScroll.VerticalOffset;
            if (resetPage) _currentPage = 1;
            int loadVersion = ++_listLoadVersion;
            string search = TxtSearch.Text;
            int readerStatus = ReaderStatusFilter;
            string accountStatus = AccountStatusFilter;
            int page = _currentPage;
            int size = _pageSize;
            try
            {
                var result = await Task.Run(() => _vm.TimPage(search, readerStatus, accountStatus, page, size));
                if (loadVersion != _listLoadVersion) return;
                GridData.ItemsSource = result.Items.DefaultView;
                if (selectedId.HasValue)
                    foreach (DataRowView item in result.Items.DefaultView)
                        if (Convert.ToInt32(item["Id"]) == selectedId.Value) { GridData.SelectedItem = item; break; }
                if (!resetPage && rememberedOffset > 0)
                    _ = Dispatcher.BeginInvoke(new Action(() => {
                        if (loadVersion != _listLoadVersion) return;
                        var scroll = FindReaderVisualChild<ScrollViewer>(GridData);
                        if (scroll != null) scroll.ScrollToVerticalOffset(rememberedOffset);
                    }), DispatcherPriority.Loaded);
                EmptyState.Visibility = result.TotalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                TxtSummary.Text = result.TotalItems + " độc giả";
            }
            catch (Exception ex)
            {
                if (loadVersion != _listLoadVersion) return;
                MessageBox.Show(ex.Message, "Không thể tải độc giả", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static T FindReaderVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                var found = child as T ?? FindReaderVisualChild<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_filtersReady) return;
            ++_listLoadVersion;
            _searchTimer.Stop();
            _searchTimer.Start();
        }

        private void TxtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            _searchTimer.Stop();
            LoadList(true);
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_filtersReady) return;
            _searchTimer.Stop();
            LoadList(true);
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            _searchTimer.Stop();
            _filtersReady = false;
            TxtSearch.Clear();
            CboTrangThai.SelectedItem = ReaderActiveFilter;
            CboTrangThaiTaiKhoan.SelectedIndex = -1;
            _filtersReady = true;
            LoadList(true);
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            var d = new DocGiaEditDialog(null) { Owner = Window.GetWindow(this) };
            d.SaveAction = delegate
            {
                return _vm.Them(d.HoTen, d.NgaySinh, d.GioiTinh, d.SoDienThoai, d.Email, d.DiaChi, _userId > 0 ? (int?)_userId : null);
            };
            if (d.ShowDialog() != true) return;
            var r = d.SaveResult;
            if (r != null && r.Success)
            {
                MessageBox.Show(r.Message, "Độc giả", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadList(true);
            }
        }

        private DataRowView RowFrom(object sender)
        {
            var fe = sender as FrameworkElement;
            return fe == null ? null : fe.DataContext as DataRowView;
        }

        private void RowActions_Click(object sender, RoutedEventArgs e)
        {
            var row = RowFrom(sender);
            if (row == null) return;
            int id = Convert.ToInt32(row["Id"]);
            bool hasCard = row["TheDocGiaId"] != DBNull.Value;
            bool active = Convert.ToInt32(row["TrangThai"]) == 1;

            var menu = new ContextMenu { Placement = PlacementMode.Bottom };
            AddMenu(menu, "Xem chi tiết", delegate { ShowDetail(id); });
            AddMenu(menu, "Chỉnh sửa", delegate { EditReader(id); });
            if (row["NguoiDungId"] == DBNull.Value)
                AddMenu(menu, "Cấp tài khoản", delegate { OpenCreateAccount(id); });
            if (hasCard)
            {
                AddMenu(menu, "Gia hạn thẻ", delegate { RenewCard(id); });
                AddMenu(menu, "Xem lịch sử thẻ", delegate { ShowDetail(id, 2); });
            }
            menu.Items.Add(new Separator());
            AddMenu(menu, active ? "Ngừng hoạt động" : "Kích hoạt lại", delegate { ToggleReader(id, !active); });

            // Chỉ giữ xóa cứng cho dữ liệu cũ chưa có thẻ; BUS vẫn kiểm tra mọi quan hệ trước khi xóa.
            if (!hasCard)
            {
                var del = new MenuItem { Header = "Xóa", Foreground = System.Windows.Media.Brushes.Firebrick };
                del.Click += delegate { DeleteReader(id); };
                menu.Items.Add(del);
            }

            menu.PlacementTarget = sender as UIElement;
            menu.IsOpen = true;
            e.Handled = true;
        }

        private static void AddMenu(ContextMenu menu, string text, Action action)
        {
            var item = new MenuItem { Header = text };
            item.Click += delegate { action(); };
            menu.Items.Add(item);
        }

        private void GridData_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = GridData.SelectedItem as DataRowView;
            if (row != null) ShowDetail(Convert.ToInt32(row["Id"]));
        }

        private void ShowDetail(int docGiaId, int selectedTabIndex = 0)
        {
            try
            {
                _detailTable = _vm.ChiTiet(docGiaId);
                if (_detailTable.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy độc giả.");
                    return;
                }

                _currentDocGiaId = docGiaId;
                var r = _detailTable.Rows[0];
                TxtDetailName.Text = Convert.ToString(r["HoTen"]);
                TxtDetailCode.Text = Convert.ToString(r["MaDocGia"]);
                bool active = Convert.ToInt32(r["TrangThai"]) == 1;
                TxtDetailStatus.Text = active ? "● Đang hoạt động" : "● Ngừng hoạt động";
                TxtDetailStatus.Foreground = active ? System.Windows.Media.Brushes.SeaGreen : System.Windows.Media.Brushes.DimGray;
                BtnToggleReader.Content = active ? "Ngừng hoạt động" : "Kích hoạt lại";
                BtnToggleReader.Style = (Style)FindResource(active ? "DangerOutlineButton" : "SuccessButton");

                DMa.Text = Convert.ToString(r["MaDocGia"]);
                DHoTen.Text = Convert.ToString(r["HoTen"]);
                DNgaySinh.Text = DateText(r["NgaySinh"]);
                DGioiTinh.Text = GenderText(r["GioiTinh"]);
                DSdt.Text = TextOrDash(r["SoDienThoai"]);
                DEmail.Text = TextOrDash(r["Email"]);
                DDiaChi.Text = TextOrDash(r["DiaChi"]);
                DNgayTao.Text = DateTimeText(r["NgayTao"]);
                DTrangThai.Text = active ? "Đang hoạt động" : "Ngừng hoạt động";
                bool hasAccount = r["NguoiDungId"] != DBNull.Value;
                DTaiKhoan.Text = Convert.ToString(r["TrangThaiTaiKhoanHienThi"]);
                DTenDangNhap.Text = hasAccount ? TextOrDash(r["TenDangNhapTaiKhoan"]) : "—";
                ReaderInactiveInfo.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
                DLyDoNgung.Text = TextOrDash(r["LyDoNgungDocGia"]);
                DNgayNgung.Text = DateTimeText(r["NgayNgungDocGia"]);
                DNguoiNgung.Text = TextOrDash(r["NguoiThucHienNgungDocGia"]);

                BindCard(r);
                LoadCardHistory();

                // Giữ lại các tab đọc dữ liệu hiện có để không làm mất chức năng của module Độc giả.
                var dangMuon = _vm.DangMuon(docGiaId);
                GridDangMuon.ItemsSource = dangMuon.DefaultView;
                EmptyDangMuon.Visibility = dangMuon.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                var ls = _vm.LichSu(docGiaId);
                GridLichSu.ItemsSource = ls.DefaultView;
                EmptyLichSu.Visibility = ls.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                var phat = _vm.KhoanPhat(docGiaId);
                GridPhat.ItemsSource = phat.DefaultView;
                EmptyPhat.Visibility = phat.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                if (selectedTabIndex >= 0 && selectedTabIndex < DetailTabs.Items.Count)
                    DetailTabs.SelectedIndex = selectedTabIndex;
                DetailPanel.Visibility = Visibility.Visible;
                if (ReaderSlideLayer.Visibility != Visibility.Visible)
                {
                    ReaderSlideLayer.Visibility = Visibility.Visible;
                    ReaderSlideShell.Width = Math.Min(Math.Max(650, ActualWidth * .75), Math.Max(300, ActualWidth));
                    AnimateReaderSlide(true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Không thể tải hồ sơ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BindCard(DataRow r)
        {
            bool has = r["TheDocGiaId"] != DBNull.Value;
            CardInfo.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
            NoCardState.Visibility = has ? Visibility.Collapsed : Visibility.Visible;
            if (!has) return;

            CSoThe.Text = Convert.ToString(r["SoThe"]);
            CNgayCap.Text = DateText(r["NgayCap"]);
            CNgayHetHan.Text = DateText(r["NgayHetHan"]);
            CTrangThai.Text = Convert.ToString(r["TrangThaiTheHienThi"]);
            CNguoiCap.Text = TextOrDash(r["NguoiCap"]);
            CGhiChu.Text = TextOrDash(r["GhiChu"]);
            bool cardActive = Convert.ToInt32(r["TrangThaiThe"]) == 1;
            BtnCardStatusAction.Content = cardActive ? "Ngừng hoạt động" : "Kích hoạt lại";
            BtnCardStatusAction.Style = (Style)FindResource(cardActive ? "DangerOutlineButton" : "SuccessButton");
            CardInactiveInfo.Visibility = cardActive ? Visibility.Collapsed : Visibility.Visible;
            CLyDoNgung.Text = TextOrDash(r["LyDoNgungThe"]);
            CNgayNgung.Text = DateTimeText(r["NgayNgungThe"]);
            CNguoiNgung.Text = TextOrDash(r["NguoiThucHienNgungThe"]);
        }

        private void LoadCardHistory()
        {
            int cardId = CurrentCardId;
            if (cardId <= 0)
            {
                GridCardHistory.ItemsSource = null;
                EmptyCardHistory.Visibility = Visibility.Visible;
                return;
            }
            var history = _cardVm.LichSuTheoThe(cardId);
            GridCardHistory.ItemsSource = history.DefaultView;
            EmptyCardHistory.Visibility = history.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private static string TextOrDash(object v) { return v == null || v == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(v)) ? "—" : Convert.ToString(v); }
        private static string DateText(object v) { return v == null || v == DBNull.Value ? "—" : Convert.ToDateTime(v).ToString("dd/MM/yyyy"); }
        private static string DateTimeText(object v) { return v == null || v == DBNull.Value ? "—" : Convert.ToDateTime(v).ToString("dd/MM/yyyy HH:mm"); }
        private static string GenderText(object v) { if (v == null || v == DBNull.Value) return "—"; int x = Convert.ToInt32(v); return x == 1 ? "Nam" : x == 2 ? "Nữ" : "Khác"; }

        private void AnimateReaderSlide(bool open)
        {
            var animation = new DoubleAnimation {
                From = open ? ReaderSlideShell.Width : 0,
                To = open ? 0 : ReaderSlideShell.Width,
                Duration = TimeSpan.FromMilliseconds(225),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            if (!open) animation.Completed += (s,e) => {
                ReaderSlideLayer.Visibility = Visibility.Collapsed;
                DetailPanel.Visibility = Visibility.Collapsed;
                ((TranslateTransform)ReaderSlideShell.RenderTransform).X = ReaderSlideShell.Width;
                _readerClosing = false;
                if (_backView != null && _navigate != null) _navigate(_backView);
            };
            ((TranslateTransform)ReaderSlideShell.RenderTransform).BeginAnimation(TranslateTransform.XProperty, animation);
        }
        private bool LeaveReaderEdit()
        {
            if (_inlineEditor == null) return true;
            if (_inlineEditor.IsDirty && MessageBox.Show(
                "Bạn có thay đổi chưa được lưu. Bạn có muốn bỏ các thay đổi này không?",
                "Chỉnh sửa độc giả",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)
                return false;
            EndReaderEdit();
            return true;
        }
        private void EndReaderEdit()
        {
            _inlineEditor = null;
            ReaderInlineEditorHost.Content = null;
            InlineEditorBackdrop.Visibility = Visibility.Collapsed;
            _ignoreReaderTabChange = true;
            DetailTabs.SelectedIndex = _rememberedTab;
            _ignoreReaderTabChange = false;
        }
        private void CloseOrBackReader()
        {
            if (_inlineEditor != null) { LeaveReaderEdit(); return; }
            if (_readerClosing) return;
            _readerClosing = true;
            AnimateReaderSlide(false);
        }
        private void ReaderBackdrop_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == ReaderSlideLayer) CloseReaderPanel();
        }
        private void BtnReaderClose_Click(object sender, RoutedEventArgs e) { CloseReaderPanel(); }
        private void CloseReaderPanel()
        {
            if (!LeaveReaderEdit()) return;
            if (_readerClosing) return;
            _readerClosing = true;
            AnimateReaderSlide(false);
        }
        private void DetailTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ReaderDetailActions != null)
                ReaderDetailActions.Visibility = DetailTabs.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_ignoreReaderTabChange || _inlineEditor == null || e.Source != DetailTabs) return;
            if (!LeaveReaderEdit())
            {
                _ignoreReaderTabChange = true;
                DetailTabs.SelectedIndex = _rememberedTab;
                _ignoreReaderTabChange = false;
            }
        }
        private void BtnBack_Click(object sender, RoutedEventArgs e) { CloseOrBackReader(); }
        private void BtnSuaDetail_Click(object sender, RoutedEventArgs e) { EditReader(_currentDocGiaId); }
        private void EditReader(int id)
        {
            if (_inlineEditor != null && !LeaveReaderEdit()) return;
            var dt = _vm.ChiTiet(id);
            if (dt.Rows.Count == 0) return;
            if (ReaderSlideLayer.Visibility != Visibility.Visible) ShowDetail(id);
            _rememberedTab = DetailTabs.SelectedIndex;
            var editor = new DocGiaEditDialog(dt.DefaultView[0]);
            editor.SaveAction = () => _vm.Sua(id, editor.HoTen, editor.NgaySinh, editor.GioiTinh,
                editor.SoDienThoai, editor.Email, editor.DiaChi);
            editor.InlineCancelled += () => LeaveReaderEdit();
            editor.InlineSaved += () => {
                EndReaderEdit();
                LoadList(false);
                ShowDetail(id, _rememberedTab);
            };
            _inlineEditor = editor;
            ReaderInlineEditorHost.Content = editor.DetachForInline(() => LeaveReaderEdit(), CloseReaderPanel);
            InlineEditorBackdrop.Visibility = Visibility.Visible;
        }

        private void BtnToggleReader_Click(object sender, RoutedEventArgs e)
        {
            if (_detailTable == null || _detailTable.Rows.Count == 0) return;
            bool active = Convert.ToInt32(_detailTable.Rows[0]["TrangThai"]) == 1;
            ToggleReader(_currentDocGiaId, !active);
        }

        private void ToggleReader(int id, bool activate)
        {
            OperationResult r;
            if (activate)
            {
                if (MessageBox.Show("Kích hoạt lại độc giả và mở khóa thẻ thư viện liên quan?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                r = _vm.KichHoatLai(id, _userId > 0 ? (int?)_userId : null);
            }
            else
            {
                var dt = _vm.ChiTiet(id);
                if (dt.Rows.Count == 0) return;
                var row = dt.Rows[0];
                var d = new LyDoTheDialog("Ngừng hoạt động độc giả", Convert.ToString(row["MaDocGia"]), Convert.ToString(row["HoTen"]), true) { Owner = Window.GetWindow(this) };
                if (d.ShowDialog() != true) return;
                r = _vm.NgungHoatDong(id, d.LyDo, _userId > 0 ? (int?)_userId : null);
            }
            MessageBox.Show(r.Message, "Độc giả", MessageBoxButton.OK, r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (r.Success)
            {
                LoadList();
                if (DetailPanel.Visibility == Visibility.Visible) ShowDetail(id, DetailTabs.SelectedIndex);
            }
        }

        private void DeleteReader(int id)
        {
            if (MessageBox.Show("Chỉ dữ liệu cũ chưa phát sinh thẻ/nghiệp vụ mới được xóa thật. Tiếp tục?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            var r = _vm.Xoa(id);
            MessageBox.Show(r.Message, "Xóa độc giả", MessageBoxButton.OK, r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (r.Success) LoadList();
        }

        private void OpenCreateAccount(int docGiaId)
        {
            var dt = _vm.ChiTiet(docGiaId);
            if (dt.Rows.Count == 0) return;
            var row = dt.Rows[0];
            if (row["NguoiDungId"] != DBNull.Value)
            {
                MessageBox.Show("Độc giả này đã có tài khoản đăng nhập.", "Tài khoản", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new CapTaiKhoanDocGiaDialog(Convert.ToString(row["MaDocGia"]), Convert.ToString(row["HoTen"]), Convert.ToString(row["Email"]))
            {
                Owner = Window.GetWindow(this)
            };
            dialog.SaveAction = delegate { return _vm.CapTaiKhoan(docGiaId, dialog.TenDangNhap, dialog.MatKhauTam, dialog.XacNhanMatKhau); };
            if (dialog.ShowDialog() != true) return;
            if (dialog.SaveResult != null && dialog.SaveResult.Success)
            {
                MessageBox.Show(dialog.SaveResult.Message, "Tài khoản", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadList();
                if (DetailPanel.Visibility == Visibility.Visible && _currentDocGiaId == docGiaId) ShowDetail(docGiaId, DetailTabs.SelectedIndex);
            }
        }

        private int CurrentCardId
        {
            get { return _detailTable == null || _detailTable.Rows.Count == 0 || _detailTable.Rows[0]["TheDocGiaId"] == DBNull.Value ? 0 : Convert.ToInt32(_detailTable.Rows[0]["TheDocGiaId"]); }
        }

        private void BtnLegacyIssueCard_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDocGiaId <= 0) return;
            if (MessageBox.Show("Đây là dữ liệu cũ chưa có thẻ. Tạo thẻ với ngày cấp hôm nay và hạn 1 năm?", "Hoàn thiện dữ liệu cũ", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            var r = _vm.CapTheMacDinh(_currentDocGiaId, "Cấp thẻ bổ sung cho dữ liệu cũ", _userId > 0 ? (int?)_userId : null);
            MessageBox.Show(r.Message, "Thẻ thư viện", MessageBoxButton.OK, r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (r.Success)
            {
                LoadList();
                ShowDetail(_currentDocGiaId, 1);
            }
        }

        private void RenewCard(int docGiaId)
        {
            var dt = _vm.ChiTiet(docGiaId);
            if (dt.Rows.Count == 0 || dt.Rows[0]["TheDocGiaId"] == DBNull.Value) return;
            int cardId = Convert.ToInt32(dt.Rows[0]["TheDocGiaId"]);
            var r = _cardVm.ChiTiet(cardId);
            if (r.Rows.Count == 0) return;
            var x = r.Rows[0];
            DateTime old = Convert.ToDateTime(x["NgayHetHan"]);
            DateTime suggestion = (old.Date > DateTime.Today ? old.Date : DateTime.Today).AddYears(1);
            var d = new GiaHanTheDialog(Convert.ToString(x["HoTen"]), Convert.ToString(x["SoThe"]), old, suggestion) { Owner = Window.GetWindow(this) };
            if (d.ShowDialog() != true || !d.HanMoi.HasValue) return;
            var op = _cardVm.GiaHanMacDinh(cardId, _userId > 0 ? (int?)_userId : null);
            MessageBox.Show(op.Message, "Gia hạn thẻ", MessageBoxButton.OK, op.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (op.Success)
            {
                LoadList();
                if (DetailPanel.Visibility == Visibility.Visible && _currentDocGiaId == docGiaId) ShowDetail(docGiaId, 1);
            }
        }

        private void BtnGiaHanThe_Click(object sender, RoutedEventArgs e) { RenewCard(_currentDocGiaId); }

        private void BtnEditCardNote_Click(object sender, RoutedEventArgs e)
        {
            int cardId = CurrentCardId;
            if (cardId <= 0) return;
            var dt = _cardVm.ChiTiet(cardId);
            if (dt.Rows.Count == 0) return;
            var row = dt.Rows[0];
            var dialog = new SuaGhiChuTheDialog(Convert.ToString(row["SoThe"]), Convert.ToString(row["HoTen"]), row["GhiChu"] == DBNull.Value ? null : Convert.ToString(row["GhiChu"])) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true) return;
            var op = _cardVm.CapNhatGhiChu(cardId, dialog.GhiChu);
            MessageBox.Show(op.Message, "Ghi chú thẻ", MessageBoxButton.OK, op.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (op.Success) ShowDetail(_currentDocGiaId, 1);
        }

        private void BtnCardStatusAction_Click(object sender, RoutedEventArgs e)
        {
            if (_detailTable == null || _detailTable.Rows.Count == 0) return;
            bool active = Convert.ToInt32(_detailTable.Rows[0]["TrangThai"]) == 1;
            ToggleReader(_currentDocGiaId, !active);
        }
    }
}
