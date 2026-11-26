using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using QLThuVien.ET.DungChung;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLyDocGia;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.QuanLyDocGia
{
    public partial class TheThuVienView : UserControl
    {
        private readonly TheDocGiaViewModel _vm = new TheDocGiaViewModel();
        private readonly Action<UserControl> _navigate;
        private readonly int _userId;
        private readonly int? _openCardId;
        private readonly UserControl _backView;
        private int _currentCardId;
        private DataTable _detailTable;
        private readonly DispatcherTimer _searchTimer;
        private bool _filtersReady;
        private readonly PaginationControl _pager = new PaginationControl();
        private int _currentPage = 1;
        private int _pageSize = 20;

        public TheThuVienView() : this(null, 0, null, null) { }
        public TheThuVienView(Action<UserControl> navigate, int userId, int? openCardId = null, UserControl backView = null)
        {
            InitializeComponent(); _navigate = navigate; _userId = userId; _openCardId = openCardId; _backView = backView;
            ConfigureHistoryDatePicker(DpTuNgay);
            ConfigureHistoryDatePicker(DpDenNgay);
            PagerHost.Content = _pager;
            _pager.PageRequested = delegate(int page) { _currentPage = page; LoadCards(false); };
            _pager.PageSizeChanged = delegate(int size) { _pageSize = size; _currentPage = 1; LoadCards(false); };
            _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _searchTimer.Tick += delegate { _searchTimer.Stop(); if (_filtersReady) LoadCards(true); };
            Loaded += TheThuVienView_Loaded;
        }

        private int? ActorId { get { return _userId > 0 ? (int?)_userId : null; } }
        private void TheThuVienView_Loaded(object sender, RoutedEventArgs e) { _filtersReady = true; LoadCards(); LoadHistory(); if (_openCardId.HasValue) ShowDetail(_openCardId.Value); }

        private string StateFilter
        {
            get { switch (CboTrangThai.SelectedIndex) { case 1:return "HOATDONG"; case 2:return "NGUNG"; default:return string.Empty; } }
        }
        private string ExpiryFilter { get { switch (CboThoiHan.SelectedIndex) { case 1:return "7"; case 2:return "30"; case 3:return "HETHAN"; default:return string.Empty; } } }

        private void LoadCards() { LoadCards(false); }
        private void LoadCards(bool resetPage)
        {
            if (resetPage) _currentPage = 1;
            try
            {
                var result = _vm.TimPage(TxtSearch.Text, StateFilter, ExpiryFilter, _currentPage, _pageSize);
                GridData.ItemsSource = result.Items.DefaultView;
                EmptyCards.Visibility = result.TotalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                TxtSummary.Text = result.TotalItems + " thẻ thư viện";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể tải thẻ", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        private void LoadHistory()
        {
            if (!IsHistoryDateRangeValid()) return;
            try { var dt = _vm.LichSu(TxtHistorySearch.Text, CboHanhDong.SelectedIndex, DpTuNgay.SelectedDate, DpDenNgay.SelectedDate); GridHistory.ItemsSource = dt.DefaultView; EmptyHistory.Visibility = dt.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed; TxtHistoryStatus.Text = "Hiển thị " + dt.Rows.Count + " thay đổi."; }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể tải lịch sử thẻ", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private static void ConfigureHistoryDatePicker(DatePicker picker)
        {
            if (picker == null) return;
            DocGiaDialogUi.MakeDatePickerTextReadOnly(picker);
            picker.PreviewKeyDown += HistoryDatePicker_PreviewKeyDown;
        }

        private static void HistoryDatePicker_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Delete && e.Key != Key.Back) return;
            var picker = sender as DatePicker;
            if (picker == null) return;
            picker.SelectedDate = null;
            e.Handled = true;
        }

        private bool IsHistoryDateRangeValid()
        {
            if (DpTuNgay.SelectedDate.HasValue && DpDenNgay.SelectedDate.HasValue &&
                DpTuNgay.SelectedDate.Value.Date > DpDenNgay.SelectedDate.Value.Date)
            {
                TxtHistoryDateError.Visibility = Visibility.Visible;
                return false;
            }
            TxtHistoryDateError.Visibility = Visibility.Collapsed;
            return true;
        }

        private void HistoryDate_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (TxtHistoryDateError.Visibility == Visibility.Visible) IsHistoryDateRangeValid();
        }
        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_filtersReady) return;
            _searchTimer.Stop();
            _searchTimer.Start();
        }

        private void TxtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            _searchTimer.Stop();
            LoadCards(true);
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_filtersReady) return;
            _searchTimer.Stop();
            LoadCards(true);
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            _searchTimer.Stop();
            _filtersReady = false;
            TxtSearch.Clear();
            CboTrangThai.SelectedIndex = 0;
            CboThoiHan.SelectedIndex = 0;
            _filtersReady = true;
            LoadCards(true);
        }
        private void BtnHistoryFilter_Click(object sender, RoutedEventArgs e)
        {
            if (!IsHistoryDateRangeValid()) return;
            LoadHistory();
        }

        private void BtnCap_Click(object sender, RoutedEventArgs e)
        {
            var expiry = DateTime.Today.AddYears(1);
            var d = new CapTheDialog(_vm.DocGiaChuaCoThe(), DateTime.Today, expiry, null) { Owner = Window.GetWindow(this) };
            if (d.ShowDialog() != true || !d.DocGiaId.HasValue || !d.NgayCap.HasValue || !d.NgayHetHan.HasValue) return;
            var r = _vm.CapMacDinh(d.DocGiaId.Value, d.GhiChu, ActorId);
            MessageBox.Show(r.Message, "Cấp thẻ", MessageBoxButton.OK, r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning); if (r.Success) { LoadCards(); LoadHistory(); }
        }

        private DataRowView RowFrom(object sender) { var fe = sender as FrameworkElement; return fe == null ? null : fe.DataContext as DataRowView; }
        private static void AddMenu(ContextMenu menu, string text, Action action) { var item = new MenuItem { Header = text }; item.Click += delegate { action(); }; menu.Items.Add(item); }

        private void RowActions_Click(object sender, RoutedEventArgs e)
        {
            var row = RowFrom(sender); if (row == null) return; int id = Convert.ToInt32(row["Id"]); int readerId = Convert.ToInt32(row["DocGiaId"]); bool active = Convert.ToInt32(row["TrangThai"]) == 1;
            var menu = new ContextMenu { Placement = PlacementMode.Bottom };
            AddMenu(menu, "Xem chi tiết", delegate { ShowDetail(id); });
            AddMenu(menu, "Gia hạn thẻ", delegate { RenewCard(id); });
            AddMenu(menu, "Sửa ghi chú", delegate { EditNote(id); });
            AddMenu(menu, active ? "Khóa thẻ" : "Mở khóa", delegate { ToggleCard(id); });
            menu.Items.Add(new Separator()); AddMenu(menu, "Xem hồ sơ độc giả", delegate { OpenReader(readerId); });
            menu.PlacementTarget = sender as UIElement; menu.IsOpen = true; e.Handled = true;
        }

        private void GridData_MouseDoubleClick(object sender, MouseButtonEventArgs e) { var row = GridData.SelectedItem as DataRowView; if (row != null) ShowDetail(Convert.ToInt32(row["Id"])); }

        private void ShowDetail(int cardId)
        {
            try
            {
                _detailTable = _vm.ChiTiet(cardId);
                if (_detailTable.Rows.Count == 0) { MessageBox.Show("Không tìm thấy thẻ."); return; }
                _currentCardId = cardId; var r = _detailTable.Rows[0];
                string status = Convert.ToString(r["TrangThaiHienThi"]);
                var dialog = new DetailDialog(this, "Chi tiết thẻ thư viện", Convert.ToString(r["SoThe"]), status);
                dialog.Reader(Convert.ToString(r["HoTen"]), Convert.ToString(r["MaDocGia"]), delegate { OpenReader(Convert.ToInt32(r["DocGiaId"])); });
                var info = dialog.Section("THÔNG TIN THẺ");
                info.Children.Add(DetailUi.Field("Ngày cấp", DateText(r["NgayCap"])));
                info.Children.Add(DetailUi.Field("Ngày hết hạn", DateText(r["NgayHetHan"])));
                info.Children.Add(DetailUi.Field("Trạng thái", status));
                info.Children.Add(DetailUi.Field("Người cấp", TextOrDash(r["NguoiCap"])));
                info.Children.Add(DetailUi.Field("Ghi chú", TextOrDash(r["GhiChu"])));
                bool active = Convert.ToInt32(r["TrangThai"]) == 1;
                if (!active)
                {
                    info.Children.Add(DetailUi.Field("Lý do khóa thẻ", TextOrDash(r["LyDoNgung"])));
                    info.Children.Add(DetailUi.Field("Ngày khóa", DateTimeText(r["NgayNgung"])));
                    info.Children.Add(DetailUi.Field("Người thực hiện", TextOrDash(r["NguoiThucHienNgung"])));
                }
                dialog.Action("Gia hạn thẻ", delegate { RenewCard(cardId); });
                dialog.Action(active ? "Khóa thẻ" : "Mở khóa", delegate { ToggleCard(cardId); }, true, null, active);
                dialog.ShowDialog();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể tải chi tiết thẻ", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void CardDetailColumns_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            bool narrow=CardDetailColumns.ActualWidth<700;
            Grid.SetColumn(CardReader,narrow?0:1); Grid.SetRow(CardReader,narrow?1:0);
            Grid.SetColumnSpan(CardInfo,narrow?2:1); Grid.SetColumnSpan(CardReader,narrow?2:1);
            CardInfo.Margin=new Thickness(0,0,narrow?0:8,16); CardReader.Margin=new Thickness(narrow?0:8,0,0,16);
            Grid.SetColumn(CardActions,narrow?0:1); Grid.SetRow(CardActions,narrow?1:0);
            Grid.SetColumnSpan(CardHeading,narrow?2:1); Grid.SetColumnSpan(CardActions,narrow?2:1);
            CardActions.HorizontalAlignment=narrow?HorizontalAlignment.Left:HorizontalAlignment.Right;
            CardActions.Margin=new Thickness(0,narrow?12:0,0,0);
        }

        private static string TextOrDash(object v) { return v == null || v == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(v)) ? "—" : Convert.ToString(v); }
        private static string DateText(object v) { return v == null || v == DBNull.Value ? "—" : Convert.ToDateTime(v).ToString("dd/MM/yyyy"); }
        private static string DateTimeText(object v) { return v == null || v == DBNull.Value ? "—" : Convert.ToDateTime(v).ToString("dd/MM/yyyy HH:mm"); }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (_backView != null && _navigate != null) { _navigate(_backView); return; }
            DetailPanel.Visibility = Visibility.Collapsed; ListPanel.Visibility = Visibility.Visible; LoadCards(); LoadHistory();
        }

        private void BtnGiaHan_Click(object sender, RoutedEventArgs e) { RenewCard(_currentCardId); }
        private void RenewCard(int id)
        {
            var dt = _vm.ChiTiet(id); if (dt.Rows.Count == 0) return; var r = dt.Rows[0]; DateTime old = Convert.ToDateTime(r["NgayHetHan"]); DateTime suggested = (old.Date > DateTime.Today ? old.Date : DateTime.Today).AddYears(1);
            var d = new GiaHanTheDialog(Convert.ToString(r["HoTen"]), Convert.ToString(r["SoThe"]), old, suggested) { Owner = Window.GetWindow(this) };
            if (d.ShowDialog() != true || !d.HanMoi.HasValue) return;
            var op = _vm.GiaHanMacDinh(id, ActorId); MessageBox.Show(op.Message, "Gia hạn thẻ", MessageBoxButton.OK, op.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (op.Success) { LoadCards(); LoadHistory(); if (DetailPanel.Visibility == Visibility.Visible) ShowDetail(id); }
        }

        private void EditNote(int id)
        {
            var dt = _vm.ChiTiet(id);
            if (dt.Rows.Count == 0) return;
            var r = dt.Rows[0];
            var dialog = new SuaGhiChuTheDialog(Convert.ToString(r["SoThe"]), Convert.ToString(r["HoTen"]), r["GhiChu"] == DBNull.Value ? null : Convert.ToString(r["GhiChu"])) { Owner = Window.GetWindow(this) };
            if (dialog.ShowDialog() != true) return;
            var op = _vm.CapNhatGhiChu(id, dialog.GhiChu);
            MessageBox.Show(op.Message, "Ghi chú thẻ", MessageBoxButton.OK, op.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (op.Success) LoadCards();
        }

        private void BtnStatusAction_Click(object sender, RoutedEventArgs e) { ToggleCard(_currentCardId); }
        private void ToggleCard(int id)
        {
            var dt = _vm.ChiTiet(id); if (dt.Rows.Count == 0) return; var r = dt.Rows[0]; bool active = Convert.ToInt32(r["TrangThai"]) == 1;
            QLThuVien.ET.DungChung.OperationResult op;
            if (active)
            {
                var d = new LyDoTheDialog("Khóa thẻ", Convert.ToString(r["SoThe"]), Convert.ToString(r["HoTen"]) + " - " + Convert.ToString(r["MaDocGia"]), true) { Owner = Window.GetWindow(this) };
                if (d.ShowDialog() != true) return;
                op = _vm.NgungHoatDong(id, d.LyDo, ActorId);
            }
            else
            {
                var answer = MessageBox.Show("Mở khóa thẻ " + Convert.ToString(r["SoThe"]) + "?\nNgày hết hạn hiện tại vẫn được giữ nguyên.", "Mở khóa thẻ", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (answer != MessageBoxResult.Yes) return;
                op = _vm.KichHoatLai(id, ActorId);
            }
            MessageBox.Show(op.Message, "Thẻ thư viện", MessageBoxButton.OK, op.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (op.Success) { LoadCards(); LoadHistory(); if (DetailPanel.Visibility == Visibility.Visible) ShowDetail(id); }
        }

        private void BtnReaderProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_detailTable == null || _detailTable.Rows.Count == 0) return; OpenReader(Convert.ToInt32(_detailTable.Rows[0]["DocGiaId"]));
        }
        private void OpenReader(int readerId)
        {
            if (_navigate != null) _navigate(new DocGiaView(_navigate, _userId, readerId, this));
        }
    }
}
