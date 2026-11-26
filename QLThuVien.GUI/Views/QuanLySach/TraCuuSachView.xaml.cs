using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Services.QuanLySach;
using QLThuVien.GUI.ViewModels.QuanLySach;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public partial class TraCuuSachView : UserControl, ISachRefresh
    {
        private readonly NguoiDungSession _session;
        private readonly Action<UserControl> _navigate;
        private readonly TraCuuSachViewModel _vm = new TraCuuSachViewModel();
        private readonly DispatcherTimer _debounce;
        private DataTable _display;
        private readonly PaginationControl _pager = new PaginationControl();
        private int _currentPage = 1;
        private int _pageSize = 20;
        private bool _loadingFilters;
        private bool _initialized;
        private int _loadGeneration;

        public static readonly DependencyProperty CardWidthProperty = DependencyProperty.Register(
            nameof(CardWidth), typeof(double), typeof(TraCuuSachView), new PropertyMetadata(238d));

        public double CardWidth
        {
            get { return (double)GetValue(CardWidthProperty); }
            set { SetValue(CardWidthProperty, value); }
        }

        public Visibility ViewCopiesVisibility { get; private set; }
        public Visibility EditVisibility { get; private set; }
        public Visibility AdminActionsVisibility { get; private set; }

        public TraCuuSachView(NguoiDungSession session, Action<UserControl> navigate)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _navigate = navigate ?? throw new ArgumentNullException(nameof(navigate));

            if (_session.IsGuest || _session.IsReaderPortal)
            {
                // Guest và Cổng độc giả chỉ được tra cứu đọc; không để action quản trị xuất hiện hoặc bị gọi gián tiếp.
                ViewCopiesVisibility = Visibility.Collapsed;
                EditVisibility = Visibility.Collapsed;
                AdminActionsVisibility = Visibility.Collapsed;
            }
            else
            {
                bool hasPermissionData = _session.Quyen != null && _session.Quyen.Count > 0;
                bool canViewCopies = _session.CoQuyen("SACH_XEM") || _session.CoQuyen("SACH_QUANLY")
                    || (!hasPermissionData && (_session.CoVaiTro("ADMIN") || _session.CoVaiTro("QUANLYKHO")));
                bool canEdit = _session.CoQuyen("SACH_QUANLY")
                    || (!hasPermissionData && (_session.CoVaiTro("ADMIN") || _session.CoVaiTro("QUANLYKHO")));
                ViewCopiesVisibility = canViewCopies ? Visibility.Visible : Visibility.Collapsed;
                EditVisibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
                AdminActionsVisibility = (canViewCopies || canEdit) ? Visibility.Visible : Visibility.Collapsed;
            }

            InitializeComponent();
            DataContext = this;

            PagerHost.Content = _pager;
            _pager.PageRequested = page => { _currentPage = page; _ = LoadPageAsync(false); };
            _pager.PageSizeChanged = size => { _pageSize = size; _currentPage = 1; _ = LoadPageAsync(false); };

            _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
            _debounce.Tick += (s, e) => { _debounce.Stop(); _currentPage = 1; _ = LoadPageAsync(false); };
            Loaded += async (s, e) =>
            {
                if (_initialized) return;
                _initialized = true;
                await LoadCatalogAsync();
            };
        }

        public async void RefreshData() { await LoadPageAsync(false); }

        private async Task LoadCatalogAsync()
        {
            int generation = ++_loadGeneration;
            try
            {
                var genresTask = _vm.LayTheLoaiAsync();
                var authorsTask = _vm.LayTacGiaAsync();
                await Task.WhenAll(genresTask, authorsTask);
                if (generation != _loadGeneration) return;

                LoadFilters(await genresTask, await authorsTask);
                ModuleCacheState.Consume("TraCuuSach");
                _currentPage = 1;
                await LoadPageAsync(false);
            }
            catch (Exception ex)
            {
                _initialized = false;
                Trace.TraceError(ex.ToString());
                BooksItems.ItemsSource = null;
                TxtCount.Text = "Không thể tải danh mục sách";
                EmptyState.Visibility = Visibility.Visible;
                MessageBox.Show("Không thể tải danh mục sách. Vui lòng kiểm tra kết nối và thử lại.",
                    "Tra cứu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task LoadPageAsync(bool resetPage)
        {
            if (resetPage) _currentPage = 1;
            int generation = ++_loadGeneration;
            try
            {
                string q = (TxtSearch.Text ?? string.Empty).Trim();
                var genre = CboTheLoai.SelectedItem as LookupItem;
                var author = CboTacGia.SelectedItem as LookupItem;
                string status = Convert.ToString(CboTrangThai.SelectedItem) ?? "Tất cả trạng thái";
                int availability = status == "Có sẵn" ? 1 : status == "Hết sách" ? 2 : 0;

                var result = await _vm.LayCatalogPageAsync(q,
                    genre != null && genre.Id > 0 ? (int?)genre.Id : null,
                    author != null && author.Id > 0 ? (int?)author.Id : null,
                    availability, _currentPage, _pageSize);
                if (generation != _loadGeneration) return;

                var page = result == null ? null : result.Items;
                PrepareCatalogRows(page);
                _display = page;
                BooksItems.ItemsSource = page == null ? null : page.DefaultView;
                _pager.Update(result);
                _currentPage = result == null ? 1 : (result.PageNumber <= 0 ? 1 : result.PageNumber);
                TxtCount.Text = result == null || result.TotalItems <= 0 ? "0 kết quả" : result.TotalItems + " kết quả";
                EmptyState.Visibility = result == null || result.TotalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
                if (page != null) _ = LoadCoverThumbnailsAsync(page, generation);
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                BooksItems.ItemsSource = null;
                _pager.Update(0, 0, _pageSize, 0);
                TxtCount.Text = "Không thể tải danh mục sách";
                EmptyState.Visibility = Visibility.Visible;
            }
        }

        private static void PrepareCatalogRows(DataTable source)
        {
            if (source == null) return;
            if (!source.Columns.Contains("KhaDungText")) source.Columns.Add("KhaDungText", typeof(string));
            if (!source.Columns.Contains("AnhBiaBitmap")) source.Columns.Add("AnhBiaBitmap", typeof(object));
            foreach (DataRow row in source.Rows)
            {
                int ready = row["SanSang"] == DBNull.Value ? 0 : Convert.ToInt32(row["SanSang"]);
                row["KhaDungText"] = ready > 0 ? "Có sẵn: " + ready : "Hết sách";
                row["AnhBiaBitmap"] = DBNull.Value;
            }
        }

        private async Task LoadCoverThumbnailsAsync(DataTable source, int generation)
        {
            if (source == null || !source.Columns.Contains("AnhBia")) return;

            var covers = new List<Tuple<int, string>>();
            foreach (DataRow row in source.Rows)
            {
                string path = row["AnhBia"] == DBNull.Value ? null : Convert.ToString(row["AnhBia"]);
                if (!string.IsNullOrWhiteSpace(path))
                    covers.Add(Tuple.Create(Convert.ToInt32(row["DauSachId"]), path));
            }

            foreach (var cover in covers)
            {
                if (generation != _loadGeneration) return;
                var bitmap = await Task.Run(() => AnhBiaSachService.LoadBitmap(cover.Item2, 320));
                if (generation != _loadGeneration) return;
                if (bitmap == null) continue;

                // Bitmap đã Freeze() trong AnhBiaSachService nên có thể chuyển từ worker thread về UI an toàn.
                UpdateCoverBitmap(source, cover.Item1, bitmap);
                if (_display != null) UpdateCoverBitmap(_display, cover.Item1, bitmap);
            }
        }

        private static void UpdateCoverBitmap(DataTable table, int dauSachId, object bitmap)
        {
            if (table == null || !table.Columns.Contains("AnhBiaBitmap") || !table.Columns.Contains("DauSachId")) return;
            foreach (DataRow row in table.Rows)
            {
                if (Convert.ToInt32(row["DauSachId"]) != dauSachId) continue;
                row["AnhBiaBitmap"] = bitmap;
                break;
            }
        }

        private void LoadFilters(List<LookupItem> genreItems, List<LookupItem> authorItems)
        {
            _loadingFilters = true;
            try
            {
                int oldGenre = (CboTheLoai.SelectedItem as LookupItem)?.Id ?? 0;
                int oldAuthor = (CboTacGia.SelectedItem as LookupItem)?.Id ?? 0;
                string oldStatus = Convert.ToString(CboTrangThai.SelectedItem);

                var genres = new List<LookupItem> { new LookupItem { Id = 0, Text = "Tất cả thể loại" } };
                genres.AddRange(genreItems ?? new List<LookupItem>());
                CboTheLoai.ItemsSource = genres;
                CboTheLoai.SelectedValue = genres.Exists(x => x.Id == oldGenre) ? oldGenre : 0;

                var authors = new List<LookupItem> { new LookupItem { Id = 0, Text = "Tất cả tác giả" } };
                authors.AddRange(authorItems ?? new List<LookupItem>());
                CboTacGia.ItemsSource = authors;
                CboTacGia.SelectedValue = authors.Exists(x => x.Id == oldAuthor) ? oldAuthor : 0;

                CboTrangThai.ItemsSource = new[] { "Tất cả trạng thái", "Có sẵn", "Hết sách" };
                CboTrangThai.SelectedItem = string.IsNullOrWhiteSpace(oldStatus) ? "Tất cả trạng thái" : oldStatus;
                if (CboTrangThai.SelectedIndex < 0) CboTrangThai.SelectedIndex = 0;
            }
            finally { _loadingFilters = false; }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            _debounce.Stop();
            _debounce.Start();
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded && !_loadingFilters) { _currentPage = 1; _ = LoadPageAsync(false); }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            _loadingFilters = true;
            TxtSearch.Clear();
            CboTheLoai.SelectedIndex = 0;
            CboTacGia.SelectedIndex = 0;
            CboTrangThai.SelectedIndex = 0;
            _loadingFilters = false;
            _currentPage = 1;
            _ = LoadPageAsync(false);
        }

        // Phase 6: search/filter của catalog chạy ở database; method cũ không còn lọc collection hiện tại.
        private void ApplyFilters()
        {
            _currentPage = 1;
            _ = LoadPageAsync(false);
        }

        private void CatalogScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // ScrollViewer trước đây đo ItemsControl theo DesiredSize làm WrapPanel chỉ dùng một phần chiều rộng.
            // Tính width card theo viewport giúp 5/4/3/2 card tự wrap mà không hard-code Columns.
            double available = Math.Max(0, e.NewSize.Width - 18); // chừa scrollbar dọc
            const double gap = 14;
            const double minCard = 220;
            const double maxCard = 290;

            if (available <= 0) return;
            int columns = (int)Math.Floor(available / (minCard + gap));
            columns = Math.Max(1, Math.Min(5, columns));
            double width = available / columns - gap;
            CardWidth = Math.Max(minCard, Math.Min(maxCard, width));
        }

        private static DataRowView RowFrom(object source)
        {
            var button = source as Button;
            return button == null ? null : button.Tag as DataRowView;
        }

        private void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            var border = sender as Border;
            if (border == null) return;
            DependencyObject current = e.OriginalSource as DependencyObject;
            while (current != null && current != border)
            {
                if (current is Button) return;
                current = VisualTreeHelper.GetParent(current);
            }
            OpenDetail(border.DataContext as DataRowView);
        }

        private void BtnDetail_Click(object sender, RoutedEventArgs e) { OpenDetail(RowFrom(sender)); }

        private void OpenDetail(DataRowView row)
        {
            if (row == null) return;
            int id = Convert.ToInt32(row["DauSachId"]);
            if (_session.IsGuest || _session.IsReaderPortal)
            {
                OpenPublicDetail(id);
                return;
            }
            _navigate(new DauSachDetailView(id, _navigate, this));
        }

        private void OpenPublicDetail(int id)
        {
            try
            {
                var detail = _vm.LayChiTietCongKhai(id);
                if (detail == null || detail.Rows.Count == 0)
                {
                    MessageBox.Show("Không tìm thấy thông tin sách đang hoạt động.", "Tra cứu sách", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var r = detail.Rows[0];
                Func<string, string> value = column => r.Table.Columns.Contains(column) && r[column] != DBNull.Value
                    ? Convert.ToString(r[column])
                    : string.Empty;
                int ready = r["SoBanSanSang"] == DBNull.Value ? 0 : Convert.ToInt32(r["SoBanSanSang"]);
                string isbn = value("ISBN");
                string detailSubtitle;
                if (_session.IsReaderPortal)
                    detailSubtitle = "Tra cứu sách → Chi tiết sách" + (string.IsNullOrWhiteSpace(isbn) ? string.Empty : " • ISBN " + isbn);
                else
                    detailSubtitle = string.IsNullOrWhiteSpace(isbn) ? "Tra cứu công khai" : "ISBN " + isbn;

                var dialog = new DetailDialog(this, "CHI TIẾT SÁCH",
                    detailSubtitle,
                    ready > 0 ? "Có sẵn" : "Hết sách");

                var info = dialog.Section("THÔNG TIN SÁCH");
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(135) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var cover = new Border
                {
                    Width = 115,
                    Height = 158,
                    CornerRadius = new CornerRadius(9),
                    Background = new SolidColorBrush(Color.FromRgb(240, 245, 252)),
                    VerticalAlignment = VerticalAlignment.Top
                };
                var bitmap = AnhBiaSachService.LoadBitmap(value("AnhBia"), 320);
                cover.Child = bitmap == null
                    ? (UIElement)new TextBlock { Text = "ẢNH BÌA", Foreground = new SolidColorBrush(Color.FromRgb(120, 138, 160)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 11 }
                    : new Image { Source = bitmap, Stretch = Stretch.Uniform };
                grid.Children.Add(cover);

                var fields = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
                fields.Children.Add(DetailUi.Field("Tiêu đề", value("TieuDe")));
                fields.Children.Add(DetailUi.Field("Tác giả", value("TacGia")));
                fields.Children.Add(DetailUi.Field("Nhà xuất bản", value("NhaXuatBan")));
                string publish = value("NamXuatBan");
                if (!string.IsNullOrWhiteSpace(value("NgonNgu"))) publish += (string.IsNullOrWhiteSpace(publish) ? "" : " • ") + value("NgonNgu");
                if (!string.IsNullOrWhiteSpace(value("SoTrang"))) publish += (string.IsNullOrWhiteSpace(publish) ? "" : " • ") + value("SoTrang") + " trang";
                fields.Children.Add(DetailUi.Field("Thông tin xuất bản", publish));
                Grid.SetColumn(fields, 1);
                grid.Children.Add(fields);
                info.Children.Add(grid);

                var classify = dialog.Section("PHÂN LOẠI");
                classify.Children.Add(DetailUi.Chips("Thể loại", value("TheLoai")));
                classify.Children.Add(DetailUi.Chips("Từ khóa", value("TuKhoa")));

                var description = dialog.Section("MÔ TẢ");
                description.Children.Add(DetailUi.SelectableValue(value("MoTa")));

                var location = dialog.Section("VỊ TRÍ CÓ SẴN");
                var locations = _vm.LayViTriCongKhai(id);
                if (locations == null || locations.Rows.Count == 0)
                {
                    location.Children.Add(DetailUi.Value("Hiện không có bản sẵn sàng để chỉ dẫn vị trí."));
                }
                else
                {
                    foreach (DataRow locationRow in locations.Rows)
                    {
                        string text = Convert.ToString(locationRow["ViTri"]);
                        int count = locationRow["SoLuong"] == DBNull.Value ? 0 : Convert.ToInt32(locationRow["SoLuong"]);
                        location.Children.Add(DetailUi.Value(text + " — " + count + " bản có sẵn"));
                    }
                }

                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                MessageBox.Show("Không thể tải chi tiết sách. Vui lòng thử lại.", "Tra cứu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        private void BtnMore_Click(object sender, RoutedEventArgs e)
        {
            if (_session.IsGuest || _session.IsReaderPortal) return;
            var button = sender as Button;
            var row = RowFrom(sender);
            if (button == null || row == null) return;

            var menu = new ContextMenu();
            if (ViewCopiesVisibility == Visibility.Visible)
            {
                var copies = new MenuItem { Header = "Xem các bản sách" };
                copies.Click += (s, args) => OpenCopies(row);
                menu.Items.Add(copies);
            }
            if (EditVisibility == Visibility.Visible)
            {
                var edit = new MenuItem { Header = "Sửa đầu sách" };
                edit.Click += (s, args) => OpenEdit(row);
                menu.Items.Add(edit);
            }
            if (menu.Items.Count == 0) return;
            menu.PlacementTarget = button;
            menu.IsOpen = true;
        }

        private void OpenCopies(DataRowView row)
        {
            if (_session.IsGuest || _session.IsReaderPortal || row == null) return;
            int id = Convert.ToInt32(row["DauSachId"]);
            _navigate(new BanSachListView(_navigate, id, null, this, null, _session.Id));
        }

        private void OpenEdit(DataRowView row)
        {
            if (_session.IsGuest || _session.IsReaderPortal || row == null) return;
            int id = Convert.ToInt32(row["DauSachId"]);
            _navigate(new DauSachFormView(_vm.LayDauSach(id), _navigate, this,
                savedId => _navigate(new DauSachDetailView(savedId, _navigate, this))));
        }
        private void BtnCopies_Click(object sender, RoutedEventArgs e) { OpenCopies(RowFrom(sender)); }

        private void BtnEdit_Click(object sender, RoutedEventArgs e) { OpenEdit(RowFrom(sender)); }

    }
}
