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
using QLThuVien.GUI.Services.Excel;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class DauSachListView : UserControl, ISachRefresh
    {
        public void RefreshData()
        {
            ++_loadGeneration; // hủy hiệu lực request cũ trước khi reload lookup/data
            if (_genre != null) _genre.ItemsSource = null;
            if (_author != null) _author.ItemsSource = null;
            LoadLookups();
        }
        private readonly Action<UserControl> _show; private readonly QuanLySachViewModel _bus = new QuanLySachViewModel(); private readonly QuanLySachViewModel _bookBus = new QuanLySachViewModel();
        private int? _publisherFilter, _keywordFilter; private readonly int? _initialGenre, _initialAuthor; private readonly UserControl _back;
        private TextBox _search; private ComboBox _genre, _author, _status; private DataGrid _grid; private int _loadGeneration; private bool _suspendLiveFilters;
        private readonly PaginationControl _pager = new PaginationControl(); private int _currentPage = 1; private int _pageSize = 20;
        // Slide-over is an overlay of this SAME list instance: no navigation or ViewModel recreation.
        private Grid _slideLayer;
        private Border _slideBackdrop, _slidePanel;
        private TranslateTransform _slideTransform;
        private ScrollViewer _slideScroll;
        private TextBlock _slideTitle, _slideSubtitle;
        private Button _slideBackButton, _slideCloseButton;
        private ContentControl _slideBadge;
        private StackPanel _slideFooter;
        private DauSachFormView _slideEditForm;
        private int _slideBookId, _slideAnimationVersion;
        private enum DauSachSlideMode { Detail, Add, Edit }
        private DauSachSlideMode _slideMode = DauSachSlideMode.Detail;
        private bool _slideClosing;
        private int? _selectAfterReload;
        private double? _verticalAfterReload, _horizontalAfterReload;
        public DauSachListView(Action<UserControl> show, int? genre = null, int? author = null, int? publisher = null, int? keyword = null, UserControl back = null) { _show = show; _initialGenre = genre; _initialAuthor = author; _publisherFilter = publisher; _keywordFilter = keyword; _back = back; Build(); Loaded += (s, e) => { if (_grid.ItemsSource == null) LoadLookups(); }; }
        private void Build()
        {
            var add = SachUi.Button("+ Thêm đầu sách", true);
            add.Click += (s, e) => OpenAddSlide();
            UIElement heading;
            if (_back == null)
            {
                var importExcel = SachUi.Button("Nhập nhanh đầu sách"); importExcel.ToolTip = "Nhập nhanh danh sách đầu sách từ file Excel (.xlsx)";
                importExcel.Click += (s, e) => ImportFromExcel();
                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
                actions.Children.Add(importExcel); actions.Children.Add(add);
                heading = SachUi.ListHeading("Đầu sách", "Quản lý thông tin đầu sách trong thư viện.", actions);
            }
            else heading = SachUi.DetailHeader("Đầu sách", "Danh mục > Đầu sách liên quan", "Danh sách đã lọc theo danh mục đã chọn.", () => SachUi.ReturnTo(_back,_show), add);
            var filters = new WrapPanel();
            _search = SachUi.TextBox(); _search.ToolTip = "Tìm theo tên sách hoặc ISBN";
            _search.KeyDown += (s, e) => { if (e.Key == Key.Enter) Reload(true); };
            filters.Children.Add(SachUi.FilterField("Tên sách / ISBN", _search, 280));
            _genre = SachUi.Combo(); filters.Children.Add(SachUi.FilterField("Thể loại", _genre, 175));
            _author = SachUi.Combo(); filters.Children.Add(SachUi.FilterField("Tác giả", _author, 175));
            _status = SachUi.Combo();
            _status.ItemsSource = new[] { new LookupItem { Id = 0, Text = "Tất cả trạng thái" }, new LookupItem { Id = 1, Text = "Đang hoạt động" }, new LookupItem { Id = 2, Text = "Ngừng sử dụng" } };
            _status.SelectedIndex = 0; filters.Children.Add(SachUi.FilterField("Trạng thái", _status, 175));
            _genre.SelectionChanged += (sender,args) => { if (IsLoaded && !_suspendLiveFilters && _genre.ItemsSource != null) Reload(true); };
            _author.SelectionChanged += (sender,args) => { if (IsLoaded && !_suspendLiveFilters && _author.ItemsSource != null) Reload(true); };
            _status.SelectionChanged += (sender,args) => { if (IsLoaded && !_suspendLiveFilters) Reload(true); };
            var buttons = new WrapPanel { Margin = new Thickness(0, 22, 0, 0) };
            var search = SachUi.Button("Tìm kiếm"); search.Click += (s, e) => Reload(true); buttons.Children.Add(search);
            var clear = SachUi.Button("Xóa bộ lọc");
            clear.Click += (s, e) => { _suspendLiveFilters = true; try { _publisherFilter = null; _keywordFilter = null; _search.Clear(); _genre.SelectedIndex = 0; _author.SelectedIndex = 0; _status.SelectedIndex = 0; } finally { _suspendLiveFilters = false; } Reload(true); };
            buttons.Children.Add(clear); filters.Children.Add(buttons);
            _grid = SachUi.Grid();
            SachUi.Col(_grid, "Mã", "MaDauSach", 85); SachUi.Col(_grid, "Tên sách", "TieuDe", 235);
            SachUi.Col(_grid, "Tác giả", "TacGia", 175); SachUi.Col(_grid, "Thể loại", "TheLoai", 155);
            SachUi.Col(_grid, "Nhà xuất bản", "TenNhaXuatBan", 155); SachUi.Col(_grid, "Năm XB", "NamXuatBan", 80);
            SachUi.Col(_grid, "Mức độ", "MucDoText", 110); SachUi.StatusCol(_grid, "Trạng thái", "TrangThaiText", 140);
            SachUi.MenuColumn(_grid, (button, value) => {
                var row = value as DataRowView; if (row == null) return;
                int id = SachUi.Int(row,"DauSachId");
                SachUi.RecordMenu(button,_bus,"DauSach",id,SachUi.Str(row,"TieuDe"),Convert.ToBoolean(row["TrangThai"]),
                    () => OpenSlide(id),
                    () => OpenSlideEdit(id), () => RefreshListKeepingPosition());
            });
            _grid.MouseDoubleClick += Grid_DoubleClick;
            _pager.PageRequested = page => { _currentPage = page; Reload(false); };
            _pager.PageSizeChanged = size => { _pageSize = size; _currentPage = 1; Reload(false); };
            var host = new Grid { ClipToBounds = true };
            host.Children.Add(SachUi.ListLayout(heading, filters, _grid, "Không tìm thấy đầu sách phù hợp. Hãy thử xóa bộ lọc.", "đầu sách", _pager));
            BuildSlide(host);
            Content = host;
        }
        private bool _importing;
        private async void ImportFromExcel()
        {
            if (_importing) return;
            var dialog = new OpenFileDialog { Title = "Chọn file Excel (.xlsx) chứa danh sách đầu sách", Filter = "Excel (*.xlsx)|*.xlsx", CheckFileExists = true };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            _importing = true;
            var previousCursor = Mouse.OverrideCursor;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                string readError = null;
                var rows = await Task.Run(() =>
                {
                    try { return ExcelImportService.ReadDauSach(dialog.FileName); }
                    catch (InvalidOperationException ex) { readError = ex.Message; return null; }
                });
                if (readError != null) { MessageBox.Show(readError, "Nhập nhanh đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                if (rows.Count == 0) { MessageBox.Show("File không có dòng dữ liệu nào để nhập.", "Nhập nhanh đầu sách", MessageBoxButton.OK, MessageBoxImage.Information); return; }

                // Kiểm tra ràng buộc từng dòng (chưa ghi CSDL) rồi hiện thẳng lên giao diện để xác nhận.
                List<DauSachImportCheck> checks;
                try { checks = await _bus.KiemTraDauSachTuExcelAsync(rows); }
                catch (InvalidOperationException ex) { MessageBox.Show(ex.Message, "Nhập nhanh đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

                Mouse.OverrideCursor = previousCursor;
                var preview = new DauSachImportPreviewWindow(checks, valid => _bus.NhapDauSachTuExcelAsync(valid)) { Owner = Window.GetWindow(this) };
                preview.ShowDialog();
                if (!preview.Saved) return;

                // Đã lưu vào CSDL: xóa bộ lọc, tải lại danh mục và danh sách, chọn sẵn đầu sách vừa nhập.
                _suspendLiveFilters = true;
                try { _publisherFilter = null; _keywordFilter = null; _search.Clear(); _status.SelectedIndex = 0; _currentPage = 1; }
                finally { _suspendLiveFilters = false; }
                if (preview.AddedIds.Count > 0) _selectAfterReload = preview.AddedIds[0];
                RefreshData();
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                MessageBox.Show("Không thể nhập dữ liệu từ file Excel. Vui lòng kiểm tra kết nối cơ sở dữ liệu và thử lại.", "Nhập nhanh đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally { Mouse.OverrideCursor = previousCursor; _importing = false; }
        }

        private async void LoadLookups()
        {
            try
            {
                if (_genre.ItemsSource == null)
                {
                    _suspendLiveFilters = true;
                    var genresTask = _bus.LayTheLoaiAsync();
                    var authorsTask = _bus.LayTacGiaAsync();
                    await Task.WhenAll(genresTask, authorsTask);
                    var genres = await genresTask;
                    var authors = await authorsTask;
                    _genre.ItemsSource = new[] { new LookupItem { Id = 0, Text = "Tất cả thể loại" } }.Concat(genres).ToList();
                    _author.ItemsSource = new[] { new LookupItem { Id = 0, Text = "Tất cả tác giả" } }.Concat(authors).ToList();
                    _genre.SelectedValue = _initialGenre ?? 0; _author.SelectedValue = _initialAuthor ?? 0;
                }
                _suspendLiveFilters = false;
                Reload();
            }
            catch (Exception ex) { Trace.TraceError(ex.ToString()); MessageBox.Show("Không thể tải danh mục. Vui lòng kiểm tra kết nối và thử lại.", "Quản lý sách", MessageBoxButton.OK, MessageBoxImage.Warning); }
            finally { _suspendLiveFilters = false; }
        }
        private void Reload() { Reload(false); }
        private async void Reload(bool resetPage)
        {
            if (_grid == null) return;
            if (resetPage) _currentPage = 1;
            int generation = ++_loadGeneration;
            try
            {
                var g = _genre == null || _genre.SelectedIndex <= 0 ? (int?)null : Convert.ToInt32(_genre.SelectedValue);
                var a = _author == null || _author.SelectedIndex <= 0 ? (int?)null : Convert.ToInt32(_author.SelectedValue);
                var st = _status == null || _status.SelectedIndex <= 0 ? (int?)null : Convert.ToInt32(_status.SelectedValue) == 1 ? 1 : 0;
                var result = await _bus.LayDauSachDanhSachPageAsync(_search == null ? "" : _search.Text, g, a, st, _publisherFilter, _keywordFilter, _currentPage, _pageSize);
                if (generation != _loadGeneration) return;
                var table = result.Items;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                table.Columns.Add("TrangThaiText", typeof(string)); table.Columns.Add("MucDoText", typeof(string));
                foreach (DataRow r in table.Rows) { r["TrangThaiText"] = Convert.ToBoolean(r["TrangThai"]) ? "Đang hoạt động" : "Ngừng sử dụng"; r["MucDoText"] = r["MucDo"] == DBNull.Value ? "—" : (Convert.ToInt32(r["MucDo"]) == 1 ? "Cơ bản" : Convert.ToInt32(r["MucDo"]) == 2 ? "Trung bình" : "Nâng cao"); }
                var bindSw = Stopwatch.StartNew();
                SachUi.SetItems(_grid, table.DefaultView);
                if (_selectAfterReload.HasValue || _verticalAfterReload.HasValue)
                {
                    int? selectedId = _selectAfterReload;
                    double? vertical = _verticalAfterReload, horizontal = _horizontalAfterReload;
                    _selectAfterReload = null; _verticalAfterReload = null; _horizontalAfterReload = null;
                    _ = Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (selectedId.HasValue)
                        {
                            foreach (var item in _grid.Items.OfType<DataRowView>())
                                if (SachUi.Int(item, "DauSachId") == selectedId.Value) { _grid.SelectedItem = item; break; }
                        }
                        var scroll = SachUi.TimThanhCuon(_grid);
                        if (scroll != null)
                        {
                            if (vertical.HasValue) scroll.ScrollToVerticalOffset(vertical.Value);
                            if (horizontal.HasValue) scroll.ScrollToHorizontalOffset(horizontal.Value);
                        }
                    }), DispatcherPriority.Loaded);
                }
                bindSw.Stop();
                Trace.WriteLine("[Perf] DauSach bind " + table.Rows.Count + " rows: " + bindSw.ElapsedMilliseconds + " ms");
                ModuleCacheState.Consume("DauSach");
            }
            catch (Exception ex) { Trace.TraceError(ex.ToString()); MessageBox.Show("Không thể tải danh sách đầu sách. Vui lòng thử lại.", "Quản lý sách", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
        private void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!SachUi.IsDataRowDoubleClick(_grid, e)) return;
            var row = _grid.SelectedItem as DataRowView;
            if (row != null) { e.Handled = true; OpenSlide(SachUi.Int(row, "DauSachId")); }
        }

        private void RefreshListKeepingPosition(int? preferredSelection = null)
        {
            var selected = _grid.SelectedItem as DataRowView;
            _selectAfterReload = preferredSelection ?? (selected == null ? (int?)_slideBookId : SachUi.Int(selected, "DauSachId"));
            var scroll = SachUi.TimThanhCuon(_grid);
            if (scroll != null)
            {
                _verticalAfterReload = scroll.VerticalOffset;
                _horizontalAfterReload = scroll.HorizontalOffset;
            }
            Reload(false);
        }

        private void BuildSlide(Grid host)
        {
            _slideLayer = new Grid { Visibility = Visibility.Collapsed, Focusable = true, Background = Brushes.Transparent };
            _slideLayer.PreviewKeyDown += (sender, args) =>
            {
                if (args.Key == Key.Escape) { args.Handled = true; CloseSlide(); }
            };
            _slideBackdrop = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(105, 12, 24, 43)), Opacity = 0,
                Cursor = Cursors.Hand
            };
            _slideBackdrop.MouseLeftButtonDown += (sender, args) => { args.Handled = true; CloseSlide(); };
            _slideLayer.Children.Add(_slideBackdrop);

            var layout = new Grid { Background = Brushes.White };
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new Border
            {
                Background = SachUi.Navy, BorderBrush = SachUi.BorderBrush,
                BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(22, 16, 22, 16)
            };
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _slideBackButton = new Button
            {
                Content = new TextBlock { Text = "←", FontSize = 22, Width = 38, TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center },
                Style = Application.Current.TryFindResource("NavyHeaderIconButtonStyle") as Style,
                Width = 38, MinWidth = 38, Height = 38, Padding = new Thickness(0),
                ToolTip = "Quay về danh sách đầu sách", Cursor = Cursors.Hand
            };
            _slideBackButton.Click += (sender, args) => NavigateSlideBack();
            headerGrid.Children.Add(_slideBackButton);
            _slideTitle = new TextBlock
            {
                Text = "CHI TIẾT ĐẦU SÁCH", FontSize = 19, FontFamily = new FontFamily("Georgia"),
                FontWeight = FontWeights.Bold, Foreground = Brushes.White,
                TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center
            };
            _slideSubtitle = new TextBlock
            {
                FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(222, 232, 246)), Margin = new Thickness(0, 3, 0, 0),
                Visibility = Visibility.Collapsed, TextTrimming = TextTrimming.CharacterEllipsis
            };
            var titles = new StackPanel { Margin = new Thickness(12, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center };
            titles.Children.Add(_slideTitle);
            titles.Children.Add(_slideSubtitle);
            Grid.SetColumn(titles, 1); headerGrid.Children.Add(titles);
            _slideBadge = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(_slideBadge, 2); headerGrid.Children.Add(_slideBadge);
            _slideCloseButton = new Button
            {
                Content = "×", Width = 36, Height = 36, MinWidth = 36, FontSize = 21,
                Padding = new Thickness(0), Margin = new Thickness(12, 0, 0, 0),
                Style = Application.Current.TryFindResource("NavyHeaderIconButtonStyle") as Style,
                Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Foreground = Brushes.White, ToolTip = "Đóng panel", Cursor = Cursors.Hand
            };
            _slideCloseButton.Click += (sender, args) => CloseSlide();
            Grid.SetColumn(_slideCloseButton, 3); headerGrid.Children.Add(_slideCloseButton);
            header.Child = headerGrid; layout.Children.Add(header);

            _slideScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = SachUi.Bg, Padding = new Thickness(20, 18, 20, 12)
            };
            Grid.SetRow(_slideScroll, 1); layout.Children.Add(_slideScroll);

            var footer = new Border
            {
                Background = Brushes.White, BorderBrush = SachUi.BorderBrush,
                BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 12, 16, 12)
            };
            _slideFooter = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            footer.Child = _slideFooter;
            Grid.SetRow(footer, 2); layout.Children.Add(footer);

            _slidePanel = new Border
            {
                Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Right,
                BorderThickness = new Thickness(1, 0, 0, 0), BorderBrush = SachUi.BorderBrush,
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 20, ShadowDepth = -3, Opacity = .17 },
                Child = layout
            };
            _slideTransform = new TranslateTransform(); _slidePanel.RenderTransform = _slideTransform;
            Panel.SetZIndex(_slidePanel, 1); _slideLayer.Children.Add(_slidePanel);
            Panel.SetZIndex(_slideLayer, 10); host.Children.Add(_slideLayer);
            host.SizeChanged += (sender, args) =>
            {
                var width = args.NewSize.Width;
                if (width <= 0) return;
                _slidePanel.Width = Math.Min(Math.Max(width * .70, Math.Min(width, 620)), Math.Max(0, width - Math.Min(28, width * .035)));
                if (_slideLayer.Visibility != Visibility.Visible) _slideTransform.X = _slidePanel.Width;
            };
        }

        private void OpenAddSlide()
        {
            if (_slideLayer.Visibility == Visibility.Visible && !CanDiscardEdit()) return;
            _slideBookId = 0;
            ShowAddSlide();
            _slideClosing = false;
            _slideLayer.Visibility = Visibility.Visible;
            _slideLayer.IsHitTestVisible = true;
            _slideAnimationVersion++;
            AnimateSlide(0, 230);
            _slideBackdrop.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(1, TimeSpan.FromMilliseconds(210)));
            _slideLayer.Focus();
        }

        private void ShowAddSlide()
        {
            _slideMode = DauSachSlideMode.Add;
            _slideBackButton.ToolTip = "Quay về danh sách đầu sách";
            _slideTitle.Text = "Thêm đầu sách";
            _slideSubtitle.Text = "Thêm thông tin và phân loại đầu sách mới.";
            _slideSubtitle.Visibility = Visibility.Visible;
            _slideBadge.Content = null;
            _slideEditForm = new DauSachFormView(null, _show, this, savedId =>
            {
                // Save has completed: close without a discard prompt, keep list/filter/page alive.
                _slideEditForm = null;
                CloseSlide();
                RefreshListKeepingPosition(savedId);
            }, true);
            _slideScroll.Content = _slideEditForm;
            _slideScroll.ScrollToTop();
            _slideFooter.Children.Clear();
            var cancel = SachUi.Button("Hủy");
            cancel.Click += (sender, args) => CloseSlide();
            var save = SachUi.Button("Lưu đầu sách", true);
            save.Click += (sender, args) => { if (_slideEditForm != null) _slideEditForm.SaveFromPanel(); };
            _slideFooter.Children.Add(cancel);
            _slideFooter.Children.Add(save);
        }

        private void OpenSlide(int id, bool edit = false)
        {
            if (id <= 0) return;
            if (_slideLayer.Visibility == Visibility.Visible && _slideMode == DauSachSlideMode.Edit && !CanDiscardEdit()) return;
            var row = _grid.Items.OfType<DataRowView>().FirstOrDefault(item => SachUi.Int(item, "DauSachId") == id);
            if (row != null) _grid.SelectedItem = row;
            _slideBookId = id;
            if (edit) ShowEditSlide(); else ShowReadOnlySlide();
            _slideClosing = false;
            _slideLayer.Visibility = Visibility.Visible;
            _slideLayer.IsHitTestVisible = true;
            _slideAnimationVersion++;
            AnimateSlide(0, 230);
            _slideBackdrop.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(210)));
            _slideLayer.Focus();
        }

        private void OpenSlideEdit(int id) { OpenSlide(id, true); }

        private void AnimateSlide(double destination, int milliseconds, EventHandler completed = null)
        {
            // Explicit start value prevents snapping to the off-screen base position on close.
            double start = _slideTransform.X;
            _slideTransform.BeginAnimation(TranslateTransform.XProperty, null);
            var anim = new DoubleAnimation(start, destination, TimeSpan.FromMilliseconds(milliseconds))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            if (completed != null) anim.Completed += completed;
            _slideTransform.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private bool CanDiscardEdit()
        {
            return (_slideMode != DauSachSlideMode.Edit && _slideMode != DauSachSlideMode.Add) ||
                _slideEditForm == null || !_slideEditForm.HasUnsavedChanges ||
                SachUi.Confirm(this, "Bỏ thay đổi?",
                    _slideMode == DauSachSlideMode.Add
                        ? "Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn đóng?"
                        : "Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn quay lại?",
                    "Bỏ thay đổi", true);
        }

        // Navigation within this same slide-over: EDIT -> DETAIL -> LIST.
        private void NavigateSlideBack()
        {
            if (_slideClosing) return;
            if (_slideMode == DauSachSlideMode.Edit)
            {
                if (!CanDiscardEdit()) return;
                ShowReadOnlySlide();
            }
            else CloseSlide();
        }

        private void CloseSlide(Action afterClose = null)
        {
            if (_slideLayer.Visibility != Visibility.Visible || _slideClosing) return;
            if (!CanDiscardEdit()) return;
            _slideClosing = true;
            int generation = ++_slideAnimationVersion;
            AnimateSlide(_slidePanel.Width, 220, (sender, args) =>
            {
                if (generation != _slideAnimationVersion) return;
                _slideLayer.Visibility = Visibility.Collapsed;
                _slideClosing = false;
                _slideMode = DauSachSlideMode.Detail;
                _slideEditForm = null;
                _slideScroll.Content = null;
                if (afterClose != null) afterClose();
                else _grid.Focus();
            });
            _slideBackdrop.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)));
        }

        private void ShowReadOnlySlide()
        {
            _slideMode = DauSachSlideMode.Detail; _slideEditForm = null;
            _slideBackButton.ToolTip = "Quay về danh sách đầu sách";
            _slideSubtitle.Visibility = Visibility.Collapsed;
            _slideSubtitle.Text = string.Empty;
            var body = new StackPanel();
            try
            {
                var data = _bus.LayDauSachChiTiet(_slideBookId);
                if (data.Rows.Count == 0)
                {
                    body.Children.Add(SachUi.MutedText("Không tìm thấy đầu sách."));
                    _slideTitle.Text = "Chi tiết đầu sách";
                    _slideBadge.Content = null;
                    _slideFooter.Children.Clear();
                    _slideScroll.Content = body;
                    return;
                }
                var record = data.Rows[0];
                string title = SachUi.Str(record, "TieuDe");
                bool active = Convert.ToBoolean(record["TrangThai"]);
                _slideTitle.Text = title;
                _slideBadge.Content = DetailUi.Badge(active ? "Hoạt động" : "Ngừng sử dụng");
                DauSachDetailView.PopulateSections(body, record, _bus, _slideBookId,
                    () => CloseSlide(() => _show(new BanSachListView(_show, _slideBookId, null, this))));
                _slideScroll.Content = body;
                _slideScroll.ScrollToTop();
                _slideFooter.Children.Clear();
                var edit = SachUi.Button("Sửa thông tin");
                edit.Click += (sender, args) => ShowEditSlide();
                _slideFooter.Children.Add(edit);
                var status = SachUi.Button(active ? "Ngừng sử dụng" : "Kích hoạt lại", !active);
                status.IsEnabled = _bus.CanSetActive("DauSach", _slideBookId, !active).Success;
                status.Click += (sender, args) => SachUi.ChangeState(this, _bus, "DauSach", _slideBookId,
                    title, !active, () => { RefreshListKeepingPosition(); ShowReadOnlySlide(); });
                _slideFooter.Children.Add(status);
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                body.Children.Add(SachUi.MutedText("Không thể tải chi tiết đầu sách."));
                _slideScroll.Content = body;
            }
        }

        private void ShowEditSlide()
        {
            try
            {
                var model = _bookBus.Lay(_slideBookId);
                if (model == null) return;
                _slideMode = DauSachSlideMode.Edit;
                _slideBackButton.ToolTip = "Quay về chi tiết đầu sách";
                _slideTitle.Text = "Chỉnh sửa đầu sách";
                _slideSubtitle.Text = (model.TieuDe ?? string.Empty) + " • " + (_slideBookId > 0 ? "DS" + _slideBookId.ToString("D5") : string.Empty);
                _slideSubtitle.Visibility = Visibility.Visible;
                _slideBadge.Content = null;
                _slideEditForm = new DauSachFormView(model, _show, this, savedId =>
                {
                    RefreshListKeepingPosition();
                    _slideBookId = savedId;
                    ShowReadOnlySlide();
                }, true);
                _slideScroll.Content = _slideEditForm;
                _slideScroll.ScrollToTop();
                _slideFooter.Children.Clear();
                var cancel = SachUi.Button("Hủy");
                cancel.Click += (sender, args) => NavigateSlideBack();
                var save = SachUi.Button("Lưu thay đổi", true);
                save.Click += (sender, args) => { if (_slideEditForm != null) _slideEditForm.SaveFromPanel(); };
                _slideFooter.Children.Add(cancel);
                _slideFooter.Children.Add(save);
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                _slideMode = DauSachSlideMode.Detail;
                ShowReadOnlySlide();
                MessageBox.Show("Không thể mở form sửa đầu sách.", "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
