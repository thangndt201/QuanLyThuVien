using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;
using QLThuVien.ET.MuonTra;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.MuonTra;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.MuonTra
{
    public partial class LichSuMuonTraView : UserControl
    {
        private readonly LichSuMuonTraViewModel _vm = new LichSuMuonTraViewModel();
        private List<TongQuanLichSuMuonTra> _all = new List<TongQuanLichSuMuonTra>();
        private List<TongQuanLichSuMuonTra> _filtered = new List<TongQuanLichSuMuonTra>();
        private int _page = 1;
        private const int PageSize = 20;
        private bool _loading;
        private bool _drawing;
        private int _loadVersion;
        private bool _needsRefresh = true;
        private DatePickerTextBox _configuredDateFrom;
        private DatePickerTextBox _configuredDateTo;
        private int? _selectedHistoryId;

        public LichSuMuonTraView()
        {
            InitializeComponent();
            Loaded += (s,e) =>
            {
                ConfigureCalendarOnly(DateFrom, ref _configuredDateFrom);
                ConfigureCalendarOnly(DateTo, ref _configuredDateTo);
                if (_needsRefresh) RefreshData();
            };
            Unloaded += (s,e) => ++_loadVersion;
        }


        private static void ConfigureCalendarOnly(DatePicker datePicker, ref DatePickerTextBox configured)
        {
            datePicker.ApplyTemplate();
            var dateText = FindDescendant<DatePickerTextBox>(datePicker);
            if (dateText == null || ReferenceEquals(dateText, configured)) return;
            configured = dateText;
            dateText.IsReadOnly = true;
            dateText.Focusable = false;
            dateText.PreviewTextInput += (s, e) => e.Handled = true;
            dateText.PreviewMouseLeftButtonDown += (s, e) =>
            {
                datePicker.IsDropDownOpen = true;
                e.Handled = true;
            };
            DataObject.AddPastingHandler(dateText, (s, e) => e.CancelCommand());
            UpdateDateWatermark(datePicker);
        }

        private static void UpdateDateWatermark(DatePicker datePicker)
        {
            var dateText = FindDescendant<DatePickerTextBox>(datePicker);
            if (dateText == null) return;
            dateText.ApplyTemplate();
            var watermark = dateText.Template.FindName("PART_Watermark", dateText) as ContentControl;
            if (watermark != null) watermark.Content = "Chọn ngày";
        }

        private static T FindDescendant<T>(DependencyObject root) where T : DependencyObject
        {
            if (root == null) return null;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                var found = child as T ?? FindDescendant<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        public async void RefreshData()
        {
            _needsRefresh = true;
            if (!IsLoaded) return;
            int loadVersion = ++_loadVersion;
            try
            {
                var rows = await Task.Run(() => _vm.LayDanhSach());
                if (loadVersion != _loadVersion) return;
                _all = rows;
                ApplyFilter(false);
                _needsRefresh = false;
            }
            catch (Exception ex)
            {
                if (loadVersion != _loadVersion) return;
                MessageBox.Show("Không thể tải lịch sử mượn - trả. " + ex.Message, "Lịch sử", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void Filter_Changed(object sender, EventArgs e) { if (IsLoaded && !_loading) ApplyFilter(true); }
        private void FilterDate_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded || _loading) return;
            ApplyFilter(true);
            // DatePicker can reapply its default English watermark after clearing a date.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                UpdateDateWatermark(DateFrom);
                UpdateDateWatermark(DateTo);
            }), DispatcherPriority.Background);
        }
        private void ApplyFilter(bool resetPage)
        {
            if (resetPage) _page = 1;
            DateError.Visibility = DateFrom.SelectedDate.HasValue && DateTo.SelectedDate.HasValue && DateFrom.SelectedDate > DateTo.SelectedDate
                ? Visibility.Visible : Visibility.Collapsed;
            if (DateError.Visibility == Visibility.Visible)
            {
                // Invalid intervals cannot be applied to the dataset.
                _filtered.Clear();
                DrawPage();
                return;
            }
            string search=(TxtSearch.Text??"").Trim();
            string status=(CboStatus.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Tất cả";
            IEnumerable<TongQuanLichSuMuonTra> rows=_all;
            if (search.Length>0) rows=rows.Where(x=>
                (x.MaPhieuMuon??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0 ||
                (x.HoTen??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0 ||
                (x.MaDocGia??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0 ||
                (x.SoThe??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0);
            if(status!="Tất cả") rows=rows.Where(x=>x.TrangThai==status);
            if(DateFrom.SelectedDate.HasValue) rows=rows.Where(x=>x.NgayMuon.Date>=DateFrom.SelectedDate.Value.Date);
            if(DateTo.SelectedDate.HasValue) rows=rows.Where(x=>x.NgayMuon.Date<=DateTo.SelectedDate.Value.Date);
            _filtered=rows.ToList(); DrawPage();
        }
        private void DrawPage()
        {
            int pages=Math.Max(1,(_filtered.Count+PageSize-1)/PageSize);
            _page=Math.Max(1,Math.Min(_page,pages));
            var rows=_filtered.Skip((_page-1)*PageSize).Take(PageSize).ToList();
            _drawing = true;
            GridHistory.ItemsSource=rows;
            var selected = _selectedHistoryId.HasValue ? rows.FirstOrDefault(x => x.PhieuMuonId == _selectedHistoryId.Value) : null;
            GridHistory.SelectedItem = selected;
            _drawing = false;
            EmptyHistory.Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
            TxtCount.Text=_filtered.Count+" giao dịch";
            TxtPage.Text="Trang "+_page+" / "+pages;
        }
        private void Clear_Click(object sender,RoutedEventArgs e)
        {
            _loading=true;
            TxtSearch.Clear();CboStatus.SelectedIndex=0;DateFrom.SelectedDate=null;DateTo.SelectedDate=null;
            _loading=false;ApplyFilter(true);
        }
        private void Prev_Click(object sender,RoutedEventArgs e) { if(_page>1){_page--;DrawPage();} }
        private void Next_Click(object sender,RoutedEventArgs e) { if(_page*PageSize<_filtered.Count){_page++;DrawPage();} }
        private void Refresh_Click(object sender,RoutedEventArgs e) { RefreshData(); }
        private void GridHistory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_drawing) return;
            var row = GridHistory.SelectedItem as TongQuanLichSuMuonTra;
            _selectedHistoryId = row == null ? (int?)null : row.PhieuMuonId;
        }
        private void GridHistory_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            while (source != null && !(source is DataGridRow) && source != GridHistory)
                source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
            var row = source as DataGridRow;
            if (row == null) return;
            ShowHistoryDetail(row.Item as TongQuanLichSuMuonTra);
            e.Handled = true;
        }
        private void HistoryMore_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var row = button == null ? null : button.DataContext as TongQuanLichSuMuonTra;
            if (row == null) return;
            GridHistory.SelectedItem = row;
            var menu = new ContextMenu();
            var detail = new MenuItem { Header = "Xem chi tiết" };
            detail.Click += (s,a) => ShowHistoryDetail(row);
            menu.Items.Add(detail);
            menu.PlacementTarget = button;
            menu.IsOpen = true;
            e.Handled = true;
        }

        // Read-only transaction history; does not expose editing/return/renewal actions.
        private void ShowHistoryDetail(TongQuanLichSuMuonTra row)
        {
            if (row == null) return;
            List<DongLichSuMuonTra> lines;
            try { lines = _vm.LayChiTiet(row.PhieuMuonId); }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể tải chi tiết lịch sử. " + ex.Message,
                    "Lịch sử giao dịch", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var dialog = new DetailDialog(this, "Chi tiết lịch sử giao dịch", row.MaPhieuMuon, row.TrangThai);
            dialog.MaxHeight = Math.Min(dialog.MaxHeight, SystemParameters.WorkArea.Height * 0.80);
            var reader = dialog.Reader(row.HoTen, row.MaDocGia, null);
            reader.Children.Add(DetailUi.Field("Số thẻ", row.SoThe));
            var transaction = dialog.Section("THỜI GIAN GIAO DỊCH");
            transaction.Children.Add(DetailUi.Pair("Ngày mượn", row.NgayMuon.ToString("dd/MM/yyyy"),
                "Hạn trả", row.HanTra.ToString("dd/MM/yyyy")));
            transaction.Children.Add(DetailUi.Field("Ngày trả cuối", row.NgayTra.HasValue
                ? row.NgayTra.Value.ToString("dd/MM/yyyy HH:mm") : "Chưa hoàn tất"));
            transaction.Children.Add(DetailUi.Field("Số sách / Đã trả", row.SoSach + " / " + row.SoSachDaTra));
            var books = dialog.Section("DANH SÁCH SÁCH");
            if (lines.Count == 0) books.Children.Add(DetailUi.Value("Không có bản sách trong giao dịch."));
            foreach (var line in lines)
            {
                var card = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                card.Children.Add(new TextBlock {
                    Text = line.TieuDe, FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8)
                });
                card.Children.Add(DetailUi.Field("Mã bản / Barcode", (line.MaBanSach ?? "—") + " / " +
                    (string.IsNullOrWhiteSpace(line.MaVach) ? "—" : line.MaVach)));
                // Hạn trả và ngày trả tách riêng, ngày trả đổi màu: xanh = đúng hạn, đỏ = trễ hạn, cam = chưa trả.
                string ngayTraText, ngayTraColor;
                if (line.NgayTra.HasValue)
                {
                    int tre = (line.NgayTra.Value.Date - line.HanTra.Date).Days;
                    if (tre > 0) { ngayTraText = line.NgayTra.Value.ToString("dd/MM/yyyy") + "  •  Trễ " + tre + " ngày"; ngayTraColor = "#B91C1C"; }
                    else { ngayTraText = line.NgayTra.Value.ToString("dd/MM/yyyy") + "  •  Đúng hạn"; ngayTraColor = "#15803D"; }
                }
                else
                {
                    int tre = (DateTime.Today - line.HanTra.Date).Days;
                    if (tre > 0) { ngayTraText = "Chưa trả  •  Quá hạn " + tre + " ngày"; ngayTraColor = "#B91C1C"; }
                    else { ngayTraText = "Chưa trả"; ngayTraColor = "#C2410C"; }
                }
                card.Children.Add(DetailUi.PairColored("Hạn trả", line.HanTra.ToString("dd/MM/yyyy"), "Ngày trả", ngayTraText, ngayTraColor));
                card.Children.Add(DetailUi.Field("Số lần gia hạn", line.SoLanGiaHan.ToString()));
                if (!string.IsNullOrWhiteSpace(line.TinhTrangTra))
                    card.Children.Add(DetailUi.Field("Tình trạng khi trả", line.TinhTrangTra));
                if (line.SoNgayQuaHan > 0)
                    card.Children.Add(DetailUi.Field("Quá hạn", line.SoNgayQuaHan + " ngày"));
                if (line.TongPhat > 0)
                    card.Children.Add(DetailUi.Field("Khoản phạt liên quan", line.TongPhat.ToString("N0") + " đ"));
                if (!string.IsNullOrWhiteSpace(line.GhiChu))
                    card.Children.Add(DetailUi.Field("Ghi chú", line.GhiChu));
                books.Children.Add(DetailUi.Card(card));
            }
            // DetailDialog provides only the neutral "Đóng" footer for history.
            dialog.ShowDialog();
        }
    }
}

