using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class BanSachListView : UserControl, ISachRefresh
    {
        private const int ExcludeCancelledStatusFilter = -1;
        private const int AllStatusesFilter = 0;

        public void RefreshData()
        {
            // Refresh the current page without clearing its search/lookup selections.
            var selected = _grid.SelectedItem as DataRowView;
            _selectedAfterReload = selected == null ? (int?)null : SachUi.Int(selected, "BanSachId");
            var scroll = SachUi.TimThanhCuon(_grid);
            _verticalAfterReload = scroll == null ? (double?)null : scroll.VerticalOffset;
            _horizontalAfterReload = scroll == null ? (double?)null : scroll.HorizontalOffset;
            Reload(false);
        }

        private readonly Action<UserControl> _show;
        private readonly int? _initialPosition;
        private readonly int? _dauSachId;
        private readonly int? _phieuNhapId;
        private readonly UserControl _back;
        private readonly int? _nguoiThucHienId;
        private readonly bool _importPopup;
        private int _placementFilter; // 0: tất cả, 1: chưa xếp, 2: đã xếp
        private Button _allPlaced, _pendingPlaced, _donePlaced, _batchPlaceButton;
        private CheckBox _selectVisible;
        private TextBlock _selectedPlaceCount;
        private bool _updatingSelectVisible;
        private readonly QuanLySachViewModel _bus = new QuanLySachViewModel();
        private readonly QuanLySachViewModel _bookBus = new QuanLySachViewModel();
        private TextBox _search;
        private ComboBox _book, _status, _position;
        private bool _suspendLiveFilters;
        private DataGrid _grid;
        private int _loadGeneration;
        private readonly PaginationControl _pager = new PaginationControl();
        private int _currentPage = 1;
        private int _pageSize = 20;
        private int? _selectedAfterReload;
        private double? _verticalAfterReload, _horizontalAfterReload;

        public BanSachListView(Action<UserControl> show, int? dauSachId, int? phieuNhapId, UserControl back = null, int? position = null, int? nguoiThucHienId = null, bool importPopup = false, bool showUnplacedInitially = false)
        {
            _placementFilter = showUnplacedInitially ? 1 : 0;
            _importPopup = importPopup; _initialPosition = position; _show = show; _dauSachId = dauSachId; _phieuNhapId = phieuNhapId; _back = back; _nguoiThucHienId = nguoiThucHienId;
            Build(); Loaded += (s, e) => { if (_grid.ItemsSource == null) LoadLookups(); };
        }

        private void Build()
        {
            UIElement heading = _importPopup ? (UIElement)new Border { Height = 0 } : SachUi.ListHeading("Bản sách", "Theo dõi từng cuốn sách vật lý trong kho.");
            if (_back != null && !_importPopup)
                heading = SachUi.DetailHeader("Bản sách", "Bản sách > Danh sách liên quan", "Danh sách đã lọc theo nguồn vừa chọn.", () => SachUi.ReturnTo(_back, _show));

            Panel filters = _importPopup ? (Panel)new WrapPanel() : new Grid();

            void AddFilter(FrameworkElement field, double? weight = null, double minWidth = 0)
            {
                if (filters is Grid row)
                {
                    Grid.SetColumn(field, row.ColumnDefinitions.Count);
                    row.ColumnDefinitions.Add(new ColumnDefinition
                    {
                        Width = weight.HasValue ? new GridLength(weight.Value, GridUnitType.Star) : GridLength.Auto,
                        MinWidth = minWidth
                    });
                }
                filters.Children.Add(field);
            }

            if (_importPopup)
            {
                var placementChips = new WrapPanel { Margin = new Thickness(0,0,12,3),
                    VerticalAlignment = VerticalAlignment.Bottom };
                _allPlaced = SachUi.Button("Tất cả", false);
                _pendingPlaced = SachUi.Button("Chưa xếp", false);
                _donePlaced = SachUi.Button("Đã xếp", false);
                _allPlaced.Click += (s,e) => SetPlacementFilter(0);
                _pendingPlaced.Click += (s,e) => SetPlacementFilter(1);
                _donePlaced.Click += (s,e) => SetPlacementFilter(2);
                placementChips.Children.Add(_allPlaced);
                placementChips.Children.Add(_pendingPlaced);
                placementChips.Children.Add(_donePlaced);
                filters.Children.Add(placementChips);
                var batchControls = new WrapPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 5, 4) };
                _selectVisible = new CheckBox { Content = "Chọn tất cả bản đủ điều kiện trên trang", VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 12, Margin = new Thickness(0, 0, 12, 0) };
                _selectVisible.Checked += (sender, args) => SelectVisible(true);
                _selectVisible.Unchecked += (sender, args) => SelectVisible(false);
                batchControls.Children.Add(_selectVisible);
                _selectedPlaceCount = new TextBlock { Text = "Đã chọn 0 bản", VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = FontWeights.SemiBold, Foreground = SachUi.Navy, Margin = new Thickness(0, 0, 10, 0) };
                batchControls.Children.Add(_selectedPlaceCount);
                _batchPlaceButton = SachUi.Button("Xếp vị trí (0 bản)", true);
                _batchPlaceButton.Height = 34;
                _batchPlaceButton.Margin = new Thickness(0, 0, 0, 0);
                _batchPlaceButton.Click += (sender, args) => BatchPlace();
                batchControls.Children.Add(_batchPlaceButton);
                filters.Children.Add(batchControls);
            }
            _search = SachUi.TextBox();
            _search.KeyDown += (s, e) => { if (e.Key == Key.Enter) Reload(true); };
            AddFilter(SachUi.CompactFilterField(_importPopup ? "Mã bản / Barcode" : "Mã bản / barcode / vị trí",
                _search, _importPopup ? 245 : double.NaN), 285);
            _book = SachUi.Combo();
            AddFilter(SachUi.CompactFilterField("Đầu sách", _book, _importPopup ? 190 : double.NaN), 235);
            _status = SachUi.Combo();
            _status.ItemsSource = new[] {
                new LookupItem { Id = ExcludeCancelledStatusFilter, Text = "Không gồm bản đã hủy" },
                new LookupItem { Id = AllStatusesFilter, Text = "Tất cả trạng thái" },
                new LookupItem { Id = (int)BanSachTrangThai.CoSan, Text = "Có sẵn" },
                new LookupItem { Id = (int)BanSachTrangThai.DangMuon, Text = "Đang mượn" },
                new LookupItem { Id = (int)BanSachTrangThai.HuHong, Text = "Hư hỏng" },
                new LookupItem { Id = (int)BanSachTrangThai.Mat, Text = "Mất" },
                new LookupItem { Id = (int)BanSachTrangThai.Huy, Text = "Hủy" }
            };
            _status.SelectedValue = _importPopup ? AllStatusesFilter : ExcludeCancelledStatusFilter;
            if (!_importPopup) AddFilter(SachUi.CompactFilterField("Trạng thái", _status, double.NaN), 205, minWidth: 215);
            _position = SachUi.Combo();
            if (!_importPopup)
            {
                // The complete location remains in the tooltip while the drop-down
                // item is truncated within the existing filter width.
                _position.DisplayMemberPath = string.Empty;
                var locationText = new FrameworkElementFactory(typeof(TextBlock));
                locationText.SetBinding(TextBlock.TextProperty, new Binding("Text"));
                locationText.SetBinding(FrameworkElement.ToolTipProperty, new Binding("Text"));
                locationText.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
                locationText.SetValue(FrameworkElement.MaxWidthProperty, 190d);
                _position.ItemTemplate = new DataTemplate { VisualTree = locationText };
                AddFilter(SachUi.CompactFilterField("Vị trí", _position, double.NaN), 220);
            }
            Panel buttons = _importPopup
                ? (Panel)new WrapPanel { Margin = new Thickness(0, 22, 0, 4) }
                : new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 0, 5)
                };
            if (!_importPopup) {
                var find = SachUi.Button("Tìm kiếm"); find.Click += (s, e) => Reload(true); buttons.Children.Add(find);
                _book.SelectionChanged += (sender,args) => { if (IsLoaded && !_suspendLiveFilters && _book.ItemsSource != null) Reload(true); };
                _status.SelectionChanged += (sender,args) => { if (IsLoaded && !_suspendLiveFilters) Reload(true); };
                _position.SelectionChanged += (sender,args) => { if (IsLoaded && !_suspendLiveFilters && _position.ItemsSource != null) Reload(true); };
            }
            else {
                var searchDelay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(270) };
                searchDelay.Tick += (sender,args) => { searchDelay.Stop(); Reload(true); };
                _search.TextChanged += (sender,args) => { searchDelay.Stop(); searchDelay.Start(); };
                _book.SelectionChanged += (sender,args) => { if (_book.IsLoaded && !_suspendLiveFilters) Reload(true); };
                Unloaded += (sender,args) => searchDelay.Stop();
            }
            var clear = SachUi.Button("Xóa bộ lọc");
            clear.Click += (s, e) =>
            {
                _suspendLiveFilters = true;
                try
                {
                    _search.Clear();
                    _book.SelectedIndex = 0;
                    _status.SelectedValue = _importPopup ? AllStatusesFilter : ExcludeCancelledStatusFilter;
                    _position.SelectedIndex = 0;
                    if (_importPopup) _placementFilter = 0;
                }
                finally { _suspendLiveFilters = false; }
                Reload(true);
            };
            if (!_importPopup) clear.Margin = new Thickness(0);
            buttons.Children.Add(clear);
            AddFilter(buttons);

            _grid = SachUi.Grid();
            if (_importPopup)
            {
                var check = new FrameworkElementFactory(typeof(CheckBox));
                check.SetBinding(CheckBox.IsCheckedProperty, new Binding("ChonXep") {
                    Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
                check.SetBinding(UIElement.IsEnabledProperty, new Binding("CoTheXep"));
                check.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                check.AddHandler(CheckBox.CheckedEvent, new RoutedEventHandler((sender, args) => QueueBatchCount()));
                check.AddHandler(CheckBox.UncheckedEvent, new RoutedEventHandler((sender, args) => QueueBatchCount()));
                _grid.Columns.Add(new DataGridTemplateColumn { Header = "Chọn", Width = 62,
                    CellTemplate = new DataTemplate { VisualTree = check } });
            }
            SachUi.Col(_grid, "Mã bản", "MaBanSach", 100);
            SachUi.Col(_grid, "Đầu sách", "TieuDe");
            SachUi.Col(_grid, "Mã vạch", "MaVach", 118);
            SachUi.LocationCol(_grid, "Vị trí", "ViTri");
            SachUi.Col(_grid, "Ngày nhập", "NgayNhap", 92);
            SachUi.Col(_grid, "Giá nhập", "GiaNhapText", 105);
            SachUi.Col(_grid, "Ghi chú", "GhiChu", 180); // Tooltip and ellipsis are supplied by SachUi.Col.
            SachUi.StatusCol(_grid, "Trạng thái", "TrangThaiText", 118);
            if (_importPopup) NhapSachPopupLayout.PlacementColumn(_grid, "Xếp vị trí",
                "XepViTriText", "DaXep", 122);
            SachUi.MenuColumn(_grid, OpenActions);
            _grid.MouseDoubleClick += (s, e) =>
            {
                if (!SachUi.IsDataRowDoubleClick(_grid, e)) return;
                var row = _grid.SelectedItem as DataRowView;
                if (row != null) OpenRecord(SachUi.Int(row, "BanSachId"), BanSachPopupMode.Detail);
            };
            _pager.PageRequested = page => { _currentPage = page; Reload(false); };
            _pager.PageSizeChanged = size => { _pageSize = size; _currentPage = 1; Reload(false); };
            var listLayout = SachUi.ListLayout(heading, filters, _grid,
                "Không có bản sách phù hợp với bộ lọc hiện tại.", "bản sách", _pager);
            if (_importPopup) listLayout.Margin = new Thickness(6);
            Content = listLayout;
        }

        // Selection is intentionally scoped to the CURRENT visible page, never hidden filtered pages.
        private void SelectVisible(bool selected)
        {
            if (_updatingSelectVisible || !_importPopup || _grid == null) return;
            foreach (var row in _grid.Items.OfType<DataRowView>())
                if (row.Row.Table.Columns.Contains("CoTheXep") && Convert.ToBoolean(row["CoTheXep"]))
                    row["ChonXep"] = selected;
            QueueBatchCount();
        }
        private void QueueBatchCount()
        {
            if (_importPopup) Dispatcher.BeginInvoke(new Action(UpdateBatchCount), DispatcherPriority.Background);
        }
        private void UpdateBatchCount()
        {
            if (!_importPopup || _grid == null || _selectedPlaceCount == null) return;
            var eligible = _grid.Items.OfType<DataRowView>()
                .Where(row => row.Row.Table.Columns.Contains("CoTheXep") && Convert.ToBoolean(row["CoTheXep"])).ToList();
            int selected = eligible.Count(row => Convert.ToBoolean(row["ChonXep"]));
            _selectedPlaceCount.Text = "Đã chọn " + selected + " bản (trang hiện tại)";
            _batchPlaceButton.Content = "Xếp vị trí (" + selected + " bản)";
            _updatingSelectVisible = true;
            _selectVisible.IsChecked = eligible.Count > 0 && selected == eligible.Count;
            _updatingSelectVisible = false;
        }
        private void BatchPlace()
        {
            if (!_importPopup || !_phieuNhapId.HasValue) return;
            var selected = _grid.Items.OfType<DataRowView>()
                .Where(row => row.Row.Table.Columns.Contains("CoTheXep") &&
                    Convert.ToBoolean(row["CoTheXep"]) && Convert.ToBoolean(row["ChonXep"])).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất một bản chưa xếp và có trạng thái Có sẵn trên trang hiện tại.",
                    "Xếp vị trí", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var ids = selected.Select(row => SachUi.Int(row, "BanSachId")).ToList();
            var descriptions = selected.Select(row => SachUi.Str(row, "MaBanSach") + " · " +
                SachUi.Str(row, "TieuDe") + " · " + SachUi.Str(row, "MaVach")).ToList();
            var dialog = new XepViTriHangLoatWindow(this, _phieuNhapId.Value, ids, descriptions, _bus);
            if (dialog.ShowDialog() == true) RefreshData();
        }

        private void OpenActions(Button button, object value)
        {
            var row = value as DataRowView; if (row == null) return;
            _grid.SelectedItem = row;
            int id = SachUi.Int(row, "BanSachId");
            var status = (BanSachTrangThai)SachUi.Int(row, "TrangThai");
            var menu = SachUi.NewMenu();
            SachUi.AddMenu(menu, "Xem chi tiết", () => OpenRecord(id, BanSachPopupMode.Detail));
            if (_importPopup && status == BanSachTrangThai.CoSan &&
                row.Row.Table.Columns.Contains("DaXep") && !Convert.ToBoolean(row["DaXep"]))
                SachUi.AddMenu(menu, "Xếp vị trí", () => OpenRecord(id, BanSachPopupMode.Place));
            if (!_importPopup && (status == BanSachTrangThai.CoSan || status == BanSachTrangThai.DangMuon))
                SachUi.AddMenu(menu, status == BanSachTrangThai.DangMuon ? "Sửa ghi chú quản lý" : "Sửa thông tin", () => OpenRecord(id, BanSachPopupMode.Edit));
            if (!_importPopup && status == BanSachTrangThai.HuHong)
                SachUi.AddMenu(menu, "Đưa vào sử dụng lại", () => RecordDetailDialogs.RestoreBanSach(this, id, _nguoiThucHienId, RefreshData));
            if (!_importPopup && (status == BanSachTrangThai.CoSan || status == BanSachTrangThai.HuHong || status == BanSachTrangThai.Mat))
            {
                menu.Items.Add(new Separator());
                SachUi.AddMenu(menu, "Hủy bản sách", () => RecordDetailDialogs.CancelBanSach(this, id, _nguoiThucHienId, RefreshData), true);
            }
            SachUi.OpenMenu(button, menu);
        }

        private void OpenRecord(int recordId, BanSachPopupMode mode)
        {
            bool allowEdit = !_importPopup || (_grid.SelectedItem is DataRowView &&
                (_grid.SelectedItem as DataRowView).Row.Table.Columns.Contains("DaXep") &&
                !Convert.ToBoolean((_grid.SelectedItem as DataRowView)["DaXep"]));
            RecordDetailDialogs.ShowBanSach(this, recordId, _show, this, _nguoiThucHienId, mode, allowEdit, _importPopup, _phieuNhapId);
            if (_importPopup) RefreshData(); // Vị trí có thể vừa được cập nhật trong dialog đang có.
        }

        private async void LoadLookups()
        {
            try
            {
                if (_book.ItemsSource == null)
                {
                    _suspendLiveFilters = true;
                    List<LookupItem> books;
                    List<LookupItem> positions = null;
                    if (_importPopup && _phieuNhapId.HasValue)
                    {
                        // Only titles actually represented by copies from THIS receipt.
                        var receiptCopies = await _bus.LayBanSachDanhSachAsync("", null, null, null, "", _phieuNhapId);
                        books = receiptCopies.Rows.Cast<DataRow>()
                            .GroupBy(record => Convert.ToInt32(record["DauSachId"]))
                            .Select(group => new LookupItem { Id = group.Key,
                                Text = Convert.ToString(group.First()["TieuDe"]) })
                            .OrderBy(item => item.Text).ToList();
                    }
                    else
                    {
                        var booksTask = _bus.LayDauSachHoatDongAsync();
                        var positionsTask = _bus.LayTatCaViTriLookupAsync();
                        await Task.WhenAll(booksTask, positionsTask);
                        books = await booksTask; positions = await positionsTask;
                    }
                    if (_dauSachId.HasValue && !books.Any(x => x.Id == _dauSachId.Value))
                    {
                        var book = _bookBus.Lay(_dauSachId.Value);
                        if (book != null) books.Add(new LookupItem { Id = _dauSachId.Value, Text = book.TieuDe });
                    }
                    _book.ItemsSource = new[] { new LookupItem { Id = 0, Text = "Tất cả đầu sách" } }.Concat(books).ToList();
                    if (!_importPopup)
                        _position.ItemsSource = new[]
                        {
                            new LookupItem { Id = 0, Text = "Tất cả vị trí" },
                            new LookupItem { Id = -1, Text = "Chưa xếp vị trí" },
                            new LookupItem { Id = -2, Text = "Đã xếp vị trí" }
                        }.Concat(positions).ToList();
                    _book.SelectedValue = _dauSachId ?? 0;
                    if (!_importPopup) _position.SelectedValue = _initialPosition ?? 0;
                }
                _suspendLiveFilters = false;
                Reload();
            }
            catch (Exception ex) { Trace.TraceError(ex.ToString()); MessageBox.Show("Không thể tải danh mục. Vui lòng kiểm tra kết nối và thử lại.", "Bản sách", MessageBoxButton.OK, MessageBoxImage.Warning); }
            finally { _suspendLiveFilters = false; }
        }

        private void SetPlacementFilter(int filter)
        {
            _placementFilter = filter;
            Reload(true);
        }
        private void UpdatePlacementButtons(int total, int placed)
        {
            if (!_importPopup || _allPlaced == null) return;
            Button[] buttons = { _allPlaced, _pendingPlaced, _donePlaced };
            string[] labels = { "Tất cả (" + total + ")", "Chưa xếp (" + (total-placed) + ")",
                "Đã xếp (" + placed + ")" };
            for (int index=0; index<buttons.Length; index++)
            {
                buttons[index].Content = labels[index];
                buttons[index].Foreground = index == _placementFilter ? Brushes.White : SachUi.Blue;
                buttons[index].Background = index == _placementFilter ? SachUi.Blue : Brushes.White;
                buttons[index].MinWidth = 112;
            }
        }
        // Lọc toàn bộ dữ liệu THUỘC PHIẾU trước khi phân trang để tổng số và
        // trang luôn đúng; không làm mất các bộ lọc mã, đầu sách, vị trí, trạng thái.
        private static PagedDataTableResult ImportPage(DataTable data, int page, int size)
        {
            int count = data.Rows.Count;
            int pages = count == 0 ? 0 : (count + size - 1) / size;
            int actual = pages == 0 ? 0 : Math.Max(1, Math.Min(page, pages));
            var table = data.Clone();
            if (actual != 0)
                foreach (var row in data.Rows.Cast<DataRow>().Skip((actual - 1)*size).Take(size))
                    table.ImportRow(row);
            return new PagedDataTableResult { Items = table, TotalItems = count,
                PageNumber = actual, PageSize = size, TotalPages = pages };
        }

        private void Reload() { Reload(false); }

        internal void ResetStatusFilter()
        {
            if ((_status.SelectedItem as LookupItem)?.Id == ExcludeCancelledStatusFilter) return;
            _status.SelectedValue = ExcludeCancelledStatusFilter;
            if (!IsLoaded && _grid.ItemsSource != null) Reload(true);
        }

        private async void Reload(bool resetPage)
        {
            if (resetPage) _currentPage = 1;
            int generation = ++_loadGeneration;
            try
            {
                int statusFilter = (_status.SelectedItem as LookupItem)?.Id ?? AllStatusesFilter;
                int? status = statusFilter > AllStatusesFilter ? statusFilter : (int?)null;
                int? position = _position.SelectedIndex <= 0 ? null : (_position.SelectedItem as LookupItem)?.Id;
                int? book = _book.SelectedIndex <= 0 ? null : (_book.SelectedItem as LookupItem)?.Id;
                string condition = ""; // API giữ chữ ký cũ để không phá các caller; không lọc Tình trạng.
                PagedDataTableResult result;
                if (_importPopup && _phieuNhapId.HasValue)
                {
                    // Hai query theo phiếu, không N+1 theo đầu sách/bản sách.
                    var copiesTask = _bus.LayBanSachDanhSachAsync(_search.Text, book, status,
                        position, condition, _phieuNhapId);
                    var progressTask = Task.Run(() => _bus.LayTienDoXepViTriPhieuNhap(_phieuNhapId.Value));
                    await Task.WhenAll(copiesTask,progressTask);
                    if (generation != _loadGeneration) return;
                    var copies = await copiesTask;
                    var progress = await progressTask;
                    var valid = new HashSet<int>(progress.Rows.Cast<DataRow>()
                        .Where(progressRow => Convert.ToBoolean(progressRow["DaXep"]))
                        .Select(progressRow => Convert.ToInt32(progressRow["BanSachId"])));
                    copies.Columns.Add("DaXep", typeof(bool));
                    copies.Columns.Add("XepViTriText", typeof(string));
                    copies.Columns.Add("CoTheXep", typeof(bool));
                    copies.Columns.Add("ChonXep", typeof(bool));
                    foreach (DataRow copy in copies.Rows)
                    {
                        bool placed = valid.Contains(Convert.ToInt32(copy["BanSachId"]));
                        bool unassigned = copy["ViTriSachId"] == DBNull.Value;
                        bool available = Convert.ToInt32(copy["TrangThai"]) == (int)BanSachTrangThai.CoSan;
                        copy["DaXep"] = placed;
                        copy["XepViTriText"] = placed ? "Đã xếp" : "Chưa xếp";
                        copy["CoTheXep"] = !placed && unassigned && available;
                        copy["ChonXep"] = false;
                    }
                    UpdatePlacementButtons(progress.Rows.Count, valid.Count);
                    var filtered = copies.Clone();
                    foreach (DataRow copy in copies.Rows)
                        if (_placementFilter == 0 || Convert.ToBoolean(copy["DaXep"]) == (_placementFilter == 2))
                            filtered.ImportRow(copy);
                    result = ImportPage(filtered,_currentPage,_pageSize);
                }
                else result = await _bus.LayBanSachDanhSachPageAsync(_search.Text, book,
                    status, position, condition, _phieuNhapId, _currentPage, _pageSize,
                    excludeCancelled: statusFilter == ExcludeCancelledStatusFilter);
                if (generation != _loadGeneration) return;
                var t = result.Items;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                t.Columns.Add("TrangThaiText", typeof(string)); t.Columns.Add("GiaNhapText", typeof(string));
                foreach (DataRow r in t.Rows) { r["TrangThaiText"] = SachUi.Status(r["TrangThai"]); r["GiaNhapText"] = SachUi.Money(r["GiaNhap"]); }
                var bindSw = Stopwatch.StartNew(); SachUi.SetItems(_grid, t.DefaultView); bindSw.Stop();
                if (_importPopup) UpdateBatchCount();
                if (_selectedAfterReload.HasValue || _verticalAfterReload.HasValue)
                {
                    int? selectedId = _selectedAfterReload;
                    double? vertical = _verticalAfterReload, horizontal = _horizontalAfterReload;
                    _selectedAfterReload = null; _verticalAfterReload = null; _horizontalAfterReload = null;
                    _ = Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (selectedId.HasValue)
                        {
                            foreach (var item in _grid.Items.OfType<DataRowView>())
                                if (SachUi.Int(item, "BanSachId") == selectedId.Value)
                                { _grid.SelectedItem = item; break; }
                        }
                        var currentScroll = SachUi.TimThanhCuon(_grid);
                        if (currentScroll != null)
                        {
                            if (vertical.HasValue) currentScroll.ScrollToVerticalOffset(vertical.Value);
                            if (horizontal.HasValue) currentScroll.ScrollToHorizontalOffset(horizontal.Value);
                        }
                    }), DispatcherPriority.Loaded);
                }
                Trace.WriteLine("[Perf] BanSach bind " + t.Rows.Count + " rows: " + bindSw.ElapsedMilliseconds + " ms");
                ModuleCacheState.Consume("BanSach");
            }
            catch (Exception ex) { Trace.TraceError(ex.ToString()); MessageBox.Show("Không thể tải bản sách. Vui lòng thử lại.", "Bản sách", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
    }
}
