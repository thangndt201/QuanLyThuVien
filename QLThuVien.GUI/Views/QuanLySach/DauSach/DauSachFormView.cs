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
using QLThuVien.GUI.Services.QuanLySach;
using QLThuVien.GUI.ViewModels.QuanLySach;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class DauSachFormView : UserControl
    {
        private readonly QuanLySachViewModel _bus = new QuanLySachViewModel();
        private readonly DauSachEditModel _model;
        private readonly Action<UserControl> _show;
        private readonly UserControl _back;
        private readonly Action<int> _saved;
        private ComboBox _publisher, _level, _direction;
        private TextBox _title, _isbn, _year, _edition, _language, _pages, _target, _description;
        private WrapPanel _genres, _authors, _keywords;
        private List<LookupItem> _genreItems, _authorItems, _publisherItems, _keywordItems;
        private Image _coverPreview;
        private TextBlock _coverPlaceholder, _coverFileName;
        private string _selectedCoverSourcePath;
        private bool _removeCover;
        private readonly bool _embeddedInSlide;
        private readonly DauSachEditModel _originalModel;
        private TextBlock _inlineError;
        private readonly Dictionary<string, TextBlock> _fieldErrors = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Control> _fieldControls = new Dictionary<string, Control>();
        private bool _savingBook;
        private bool _savedBookSuccessfully;

        public DauSachFormView(DauSachEditModel model, Action<UserControl> show, UserControl back, Action<int> saved, bool embeddedInSlide = false)
        {
            _model = Clone(model) ?? new DauSachEditModel();
            _originalModel = Clone(model) ?? new DauSachEditModel();
            _embeddedInSlide = embeddedInSlide;
            _show = show;
            _back = back;
            _saved = saved;
            Build();
            LoadLookups();
        }

        public void SaveFromPanel() { Save_Click(this, new RoutedEventArgs()); }

        public bool HasUnsavedChanges
        {
            get
            {
                if (!_embeddedInSlide || _title == null) return false;
                if (!string.Equals(_title.Text, _originalModel.TieuDe ?? "", StringComparison.Ordinal) ||
                    !string.Equals(_isbn.Text, _originalModel.ISBN ?? "", StringComparison.Ordinal) ||
                    !string.Equals(_year.Text, _originalModel.NamXuatBan.HasValue ? _originalModel.NamXuatBan.Value.ToString() : "", StringComparison.Ordinal) ||
                    !string.Equals(_edition.Text, _originalModel.LanXuatBan ?? "", StringComparison.Ordinal) ||
                    !string.Equals(_language.Text, _originalModel.NgonNgu ?? "", StringComparison.Ordinal) ||
                    !string.Equals(_pages.Text, _originalModel.SoTrang.HasValue ? _originalModel.SoTrang.Value.ToString() : "", StringComparison.Ordinal) ||
                    !string.Equals(_target.Text, _originalModel.DoiTuongPhuHop ?? "", StringComparison.Ordinal) ||
                    !string.Equals(_description.Text, _originalModel.MoTa ?? "", StringComparison.Ordinal) ||
                    _removeCover || !string.IsNullOrWhiteSpace(_selectedCoverSourcePath)) return true;
                if (_publisher.ItemsSource != null && !Equals(_publisher.SelectedValue, _originalModel.NhaXuatBanId)) return true;
                if (_level.ItemsSource != null && !Equals(_level.SelectedValue, _originalModel.MucDo)) return true;
                if (_direction.ItemsSource != null && !Equals(_direction.SelectedValue, _originalModel.DinhHuongNoiDung)) return true;
                return !SameIds(_model.TheLoaiIds, _originalModel.TheLoaiIds) ||
                    !SameIds(_model.TacGiaIds, _originalModel.TacGiaIds) ||
                    !SameIds(_model.TuKhoaIds, _originalModel.TuKhoaIds);
            }
        }
        private static bool SameIds(IEnumerable<int> first, IEnumerable<int> second)
        { return (first ?? Enumerable.Empty<int>()).OrderBy(value => value).SequenceEqual((second ?? Enumerable.Empty<int>()).OrderBy(value => value)); }

        private void Build()
        {
            if (_embeddedInSlide)
            {
                var embeddedContent = new StackPanel();
                _inlineError = new TextBlock { Foreground = Brushes.Firebrick, FontSize = 12.5,
                    Margin = new Thickness(4, 0, 4, 12), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
                embeddedContent.Children.Add(_inlineError);
                embeddedContent.Children.Add(BuildBasic());
                embeddedContent.Children.Add(BuildClassification());
                embeddedContent.Children.Add(BuildContent());
                RegisterFieldError("TieuDe", _title);
                RegisterFieldError("ISBN", _isbn);
                RegisterFieldError("NamXuatBan", _year);
                RegisterFieldError("LanXuatBan", _edition);
                RegisterFieldError("NgonNgu", _language);
                RegisterFieldError("SoTrang", _pages);
                RegisterFieldError("DoiTuongPhuHop", _target);
                RegisterFieldError("MoTa", _description);
                RegisterFieldError("NhaXuatBanId", _publisher);
                RegisterFieldError("MucDo", _level);
                RegisterFieldError("DinhHuongNoiDung", _direction);
                foreach (var field in new[] { _title, _isbn, _year, _edition, _language, _pages, _target, _description })
                    field.TextChanged += (sender, args) => _inlineError.Visibility = Visibility.Collapsed;
                foreach (var combo in new[] { _publisher, _level, _direction })
                    combo.SelectionChanged += (sender, args) => _inlineError.Visibility = Visibility.Collapsed;
                Content = embeddedContent;
                return;
            }
            var root = new DockPanel { Background = SachUi.Bg, Margin = new Thickness(24) };
            var cancel = SachUi.Button("Hủy");
            cancel.Click += (s, e) => _show(_back);
            var save = SachUi.Button(_model.Id.HasValue ? "Lưu thay đổi" : "Lưu đầu sách", true);
            save.Click += Save_Click;
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            footer.Children.Add(cancel);
            footer.Children.Add(save);
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            var content = new StackPanel();
            content.Children.Add(SachUi.Header(_model.Id.HasValue ? "Sửa đầu sách" : "Thêm đầu sách", "Thông tin cơ bản, phân loại và nội dung được lưu cùng một lần."));
            content.Children.Add(BuildBasic());
            content.Children.Add(BuildClassification());
            content.Children.Add(BuildContent());
            // Use the same inline errors as the slide-over form in the fallback standalone view.
            RegisterFieldError("TieuDe", _title);
            RegisterFieldError("ISBN", _isbn);
            RegisterFieldError("NamXuatBan", _year);
            RegisterFieldError("LanXuatBan", _edition);
            RegisterFieldError("NgonNgu", _language);
            RegisterFieldError("SoTrang", _pages);
            RegisterFieldError("DoiTuongPhuHop", _target);
            RegisterFieldError("MoTa", _description);
            RegisterFieldError("NhaXuatBanId", _publisher);
            RegisterFieldError("MucDo", _level);
            RegisterFieldError("DinhHuongNoiDung", _direction);
            root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = content });
            Content = root;
        }

        private Border BuildBasic()
        {
            var section = new StackPanel();
            section.Children.Add(SachUi.Label("THÔNG TIN CƠ BẢN", 15));
            section.Children.Add(SachUi.MutedText("Thông tin xuất bản và ảnh bìa của đầu sách."));

            var outer = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            outer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            outer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(245) });

            var g = new Grid { Margin = new Thickness(0, 0, 18, 0) };
            for (int i = 0; i < 4; i++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Add(g, 0, 0, "Tiêu đề *", _model.TieuDe, out _title);
            Add(g, 0, 1, "ISBN", _model.ISBN, out _isbn);

            _publisher = SachUi.Combo();
            _publisher.HorizontalAlignment = HorizontalAlignment.Stretch;
            var pubPanel = new Grid();
            pubPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pubPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pubPanel.Children.Add(_publisher);
            var quick = SachUi.Button("+", false);
            quick.Width = quick.Height = 42;
            quick.MinWidth = 0;
            quick.Padding = new Thickness(0);
            quick.FontSize = 20;
            quick.Foreground = SachUi.Navy;
            quick.Margin = new Thickness(8, 0, 0, 0);
            quick.ToolTip = "Thêm nhà xuất bản mới";
            quick.Click += AddPublisher_Click;
            Grid.SetColumn(quick, 1);
            pubPanel.Children.Add(quick);
            AddControl(g, 1, 0, "Nhà xuất bản", pubPanel);
            Add(g, 1, 1, "Năm xuất bản", _model.NamXuatBan == null ? "" : _model.NamXuatBan.ToString(), out _year);
            Add(g, 2, 0, "Lần xuất bản", _model.LanXuatBan, out _edition);
            Add(g, 2, 1, "Ngôn ngữ", _model.NgonNgu, out _language);
            Add(g, 3, 0, "Số trang", _model.SoTrang == null ? "" : _model.SoTrang.ToString(), out _pages);
            Grid.SetColumn(g, 0);
            outer.Children.Add(g);

            var coverPanel = BuildCoverPanel();
            Grid.SetColumn(coverPanel, 1);
            outer.Children.Add(coverPanel);
            section.Children.Add(outer);
            return SachUi.Card(section);
        }

        private UIElement BuildCoverPanel()
        {
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            panel.Children.Add(SachUi.Label("ẢNH BÌA"));

            var previewBorder = new Border
            {
                Width = 170,
                Height = 220,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(Color.FromRgb(240, 245, 252)),
                BorderBrush = SachUi.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10)
            };
            var previewGrid = new Grid();
            _coverPlaceholder = new TextBlock
            {
                Text = "Chưa có ảnh bìa",
                Foreground = SachUi.Muted,
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _coverPreview = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(4) };
            previewGrid.Children.Add(_coverPlaceholder);
            previewGrid.Children.Add(_coverPreview);
            previewBorder.Child = previewGrid;
            panel.Children.Add(previewBorder);

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
            var choose = SachUi.Button("Chọn ảnh");
            choose.MinWidth = 86;
            choose.Click += ChooseCover_Click;
            var remove = SachUi.Button("Xóa ảnh");
            remove.MinWidth = 78;
            remove.Click += RemoveCover_Click;
            buttons.Children.Add(choose);
            buttons.Children.Add(remove);
            panel.Children.Add(buttons);
            if (_embeddedInSlide)
            {
                var coverError = new TextBlock { Foreground = Brushes.Firebrick, FontSize = 12,
                    Visibility = Visibility.Collapsed, TextWrapping = TextWrapping.Wrap };
                panel.Children.Add(coverError);
                _fieldErrors["AnhBia"] = coverError;
            }

            _coverFileName = new TextBlock
            {
                Foreground = SachUi.Muted,
                FontSize = 11.5,
                Margin = new Thickness(0, 7, 0, 0),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 220
            };
            panel.Children.Add(_coverFileName);
            panel.Children.Add(new TextBlock
            {
                Text = "JPG, JPEG, PNG • tối đa 5 MB",
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontSize = 10.5,
                Margin = new Thickness(0, 4, 0, 0)
            });
            RefreshCoverPreview();
            return panel;
        }

        private void ChooseCover_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Chọn ảnh bìa",
                Filter = "Image Files|*.jpg;*.jpeg;*.png|JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg|PNG (*.png)|*.png",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;

            string error;
            if (!AnhBiaSachService.TryValidateSource(dialog.FileName, out error))
            {
                TextBlock coverError;
                if (_fieldErrors.TryGetValue("AnhBia", out coverError))
                {
                    coverError.Text = error;
                    coverError.Visibility = Visibility.Visible;
                }
                else MessageBox.Show(error, "Ảnh bìa", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _selectedCoverSourcePath = dialog.FileName;
            _removeCover = false;
            HideFieldError("AnhBia");
            RefreshCoverPreview();
        }

        private void RemoveCover_Click(object sender, RoutedEventArgs e)
        {
            _selectedCoverSourcePath = null;
            _removeCover = true;
            HideFieldError("AnhBia");
            RefreshCoverPreview();
        }

        private void RefreshCoverPreview()
        {
            if (_coverPreview == null || _coverPlaceholder == null || _coverFileName == null) return;
            string source = _selectedCoverSourcePath;
            if (string.IsNullOrWhiteSpace(source) && !_removeCover) source = _model.AnhBia;
            var bitmap = AnhBiaSachService.LoadBitmap(source, 420);
            _coverPreview.Source = bitmap;
            _coverPreview.Visibility = bitmap == null ? Visibility.Collapsed : Visibility.Visible;
            _coverPlaceholder.Visibility = bitmap == null ? Visibility.Visible : Visibility.Collapsed;
            _coverFileName.Text = string.IsNullOrWhiteSpace(source) ? "Chưa chọn ảnh" : "Tên file: " + Path.GetFileName(source);
        }

        private void AddPublisher_Click(object sender, RoutedEventArgs e)
        {
            var window = new QuickAddWindow("Thêm nhà xuất bản",
                values => _bus.ThemNhaXuatBan(values["Tên nhà xuất bản"], values["Địa chỉ"], values["Số điện thoại"], values["Email"]),
                new[] { "TenNhaXuatBan", "DiaChi", "SoDienThoai", "Email" }, "Tên nhà xuất bản", "Địa chỉ", "Số điện thoại", "Email")
                { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() != true) return;
            _publisherItems = _bus.IncludeSelected(_bus.LayNhaXuatBan(), "NhaXuatBan", "TenNhaXuatBan",
                new[] { _originalModel.NhaXuatBanId ?? 0 });
            _publisher.ItemsSource = _publisherItems;
            _publisher.SelectedValue = window.SavedId;
        }

        private Border BuildClassification()
        {
            var p = new StackPanel();
            p.Children.Add(SachUi.Label("PHÂN LOẠI", 15));
            p.Children.Add(SachUi.MutedText("Gán nhiều thể loại, tác giả và từ khóa ngay trong form đầu sách."));
            _genres = new WrapPanel { Tag = this };
            _authors = new WrapPanel { Tag = this };
            _keywords = new WrapPanel { Tag = this };
            p.Children.Add(ChipRow("TheLoaiIds", "Thể loại", !_model.Id.HasValue || _originalModel.TheLoaiIds.Count > 0, _genres, "＋ Chọn thể loại", (s, e) => ChooseGenres()));
            p.Children.Add(ChipRow("TacGiaIds", "Tác giả", !_model.Id.HasValue || _originalModel.TacGiaIds.Count > 0, _authors, "＋ Chọn tác giả", (s, e) => ChooseAuthors()));
            p.Children.Add(ChipRow("TuKhoaIds", "Từ khóa", false, _keywords, "＋ Chọn từ khóa", (s, e) => ChooseKeywords()));
            return SachUi.Card(p);
        }

        private StackPanel ChipRow(string key, string title, bool required, WrapPanel panel, string buttonText, RoutedEventHandler handler)
        {
            var row = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            row.Children.Add(SachUi.Label(title + (required ? " *" : "")));
            row.Children.Add(panel);
            var b = SachUi.Button(buttonText);
            b.HorizontalAlignment = HorizontalAlignment.Left;
            b.Click += handler;
            row.Children.Add(b);
            RegisterFieldError(key, b);
            return row;
        }

        private Border BuildContent()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _level = SachUi.Combo();
            _direction = SachUi.Combo();
            AddControl(g, 0, 0, "Mức độ", _level);
            AddControl(g, 0, 1, "Định hướng nội dung", _direction);
            Add(g, 1, 0, "Đối tượng phù hợp", _model.DoiTuongPhuHop, out _target);
            Add(g, 1, 1, "Mô tả", _model.MoTa, out _description);
            _description.Height = 78;
            _description.AcceptsReturn = true;
            _description.TextWrapping = TextWrapping.Wrap;
            _description.VerticalContentAlignment = VerticalAlignment.Top;
            var contentSection = new StackPanel();
            contentSection.Children.Add(SachUi.Label("NỘI DUNG / ĐỐI TƯỢNG", 15));
            contentSection.Children.Add(g);
            return SachUi.Card(contentSection);
        }

        private void LoadLookups()
        {
            try
            {
                _genreItems = _bus.IncludeSelected(_bus.LayTheLoai(), "TheLoai", "TenTheLoai", _model.TheLoaiIds);
                _authorItems = _bus.IncludeSelected(_bus.LayTacGia(), "TacGia", "TenTacGia", _model.TacGiaIds);
                _publisherItems = _bus.IncludeSelected(_bus.LayNhaXuatBan(), "NhaXuatBan", "TenNhaXuatBan", _model.NhaXuatBanId.HasValue ? new[] { _model.NhaXuatBanId.Value } : new int[0]);
                _keywordItems = _bus.IncludeSelected(_bus.LayTuKhoa(), "TuKhoa", "TenTuKhoa", _model.TuKhoaIds);
                _publisher.ItemsSource = _publisherItems;
                _publisher.SelectedValue = _model.NhaXuatBanId;
                _level.ItemsSource = new[] { new LookupItem { Id = 1, Text = "Cơ bản" }, new LookupItem { Id = 2, Text = "Trung bình" }, new LookupItem { Id = 3, Text = "Nâng cao" } };
                _level.SelectedValue = _model.MucDo;
                _direction.ItemsSource = new[] { new LookupItem { Id = 1, Text = "Lý thuyết" }, new LookupItem { Id = 2, Text = "Thực hành" }, new LookupItem { Id = 3, Text = "Cân bằng" } };
                _direction.SelectedValue = _model.DinhHuongNoiDung;
                Render();
            }
            catch (Exception ex)
            {
                Trace.TraceError("Không thể tải danh mục đầu sách: " + ex);
                MessageBox.Show("Không thể tải dữ liệu danh mục. Vui lòng thử lại.", "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ChooseBasic(string title, string subtitle, List<LookupItem> items, List<int> selected, WrapPanel panel)
        {
            var w = new MultiSelectWindow(title, items ?? new List<LookupItem>(), selected, subtitle, "Tìm kiếm") { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true)
            {
                selected.Clear();
                selected.AddRange(w.SelectedIds);
                Render(panel, selected, items);
            }
        }

        private void ChooseAuthors()
        {
            MultiSelectWindow w = null;
            w = new MultiSelectWindow("Chọn tác giả", _authorItems ?? new List<LookupItem>(), _model.TacGiaIds,
                "Chọn một hoặc nhiều tác giả cho đầu sách.", "Tìm tác giả", "+ Thêm tác giả mới", x => QuickAddAuthor(x))
                { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true)
            {
                _model.TacGiaIds.Clear(); _model.TacGiaIds.AddRange(w.SelectedIds);
                Render(_authors, _model.TacGiaIds, _authorItems);
            }
        }

        private void QuickAddAuthor(MultiSelectWindow selector)
        {
            QuickAddClassification(selector, "TacGia", "tác giả", "Tiểu sử", "TieuSu",
                _model.TacGiaIds, _originalModel.TacGiaIds, _authors,
                (name, bio) => _bus.ThemTacGia(name, bio), _bus.LayTacGia, items => _authorItems = items);
        }

        private void ChooseGenres()
        {
            MultiSelectWindow w = null;
            w = new MultiSelectWindow("Chọn thể loại", _genreItems ?? new List<LookupItem>(), _model.TheLoaiIds,
                "Chọn một hoặc nhiều thể loại cho đầu sách.", "Tìm thể loại", "+ Thêm thể loại mới", x => QuickAddGenre(x))
                { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true)
            {
                _model.TheLoaiIds.Clear(); _model.TheLoaiIds.AddRange(w.SelectedIds);
                Render(_genres, _model.TheLoaiIds, _genreItems);
            }
        }

        private void QuickAddGenre(MultiSelectWindow selector)
        {
            QuickAddClassification(selector, "TheLoai", "thể loại", "Mô tả", "MoTa",
                _model.TheLoaiIds, _originalModel.TheLoaiIds, _genres,
                (name, description) => _bus.ThemTheLoai(name, description), _bus.LayTheLoai, items => _genreItems = items);
        }

        private void ChooseKeywords()
        {
            MultiSelectWindow w = null;
            w = new MultiSelectWindow("Chọn từ khóa", _keywordItems ?? new List<LookupItem>(), _model.TuKhoaIds,
                "Chọn một hoặc nhiều từ khóa cho đầu sách.", "Tìm từ khóa", "+ Thêm từ khóa mới", x => QuickAddKeyword(x))
                { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() == true)
            {
                _model.TuKhoaIds.Clear(); _model.TuKhoaIds.AddRange(w.SelectedIds);
                Render(_keywords, _model.TuKhoaIds, _keywordItems);
            }
        }

        private void QuickAddKeyword(MultiSelectWindow selector)
        {
            QuickAddClassification(selector, "TuKhoa", "từ khóa", null, null,
                _model.TuKhoaIds, _originalModel.TuKhoaIds, _keywords,
                (name, unused) => _bus.ThemTuKhoa(name), _bus.LayTuKhoa, items => _keywordItems = items);
        }

        private void QuickAddClassification(MultiSelectWindow selector, string table, string name,
            string optionalLabel, string optionalKey, List<int> parentIds, List<int> originalIds, WrapPanel chips,
            Func<string, string, int> save, Func<List<LookupItem>> load, Action<List<LookupItem>> setItems)
        {
            var nameLabel = "Tên " + name;
            string[] labels = optionalLabel == null ? new[] { nameLabel } : new[] { nameLabel, optionalLabel };
            string[] keys = optionalKey == null ? new[] { "Ten" + table } : new[] { "Ten" + table, optionalKey };
            var window = new QuickAddWindow("Thêm " + name,
                values => save(values[nameLabel], optionalLabel == null ? null : values[optionalLabel]), keys, labels)
                { Owner = selector ?? Window.GetWindow(this) };
            if (window.ShowDialog() != true) return;

            var items = _bus.IncludeSelected(load(), table, "Ten" + table, originalIds);
            setItems(items);
            if (selector != null)
            {
                var checkedIds = selector.CheckedIds.ToList();
                checkedIds.Add(window.SavedId);
                selector.SetOptions(items, checkedIds);
                return;
            }
            if (!parentIds.Contains(window.SavedId)) parentIds.Add(window.SavedId);
            Render(chips, parentIds, items);
        }

        private void AddAuthor_Click(object sender, RoutedEventArgs e) { QuickAddAuthor(null); }

        private void Render()
        {
            Render(_genres, _model.TheLoaiIds, _genreItems);
            Render(_authors, _model.TacGiaIds, _authorItems);
            Render(_keywords, _model.TuKhoaIds, _keywordItems);
        }

        private static void Render(WrapPanel panel, List<int> ids, List<LookupItem> items)
        {
            panel.Children.Clear();
            var form = panel.Tag as DauSachFormView;
            if (form != null)
            {
                if (panel == form._genres) form.HideFieldError("TheLoaiIds");
                if (panel == form._authors) form.HideFieldError("TacGiaIds");
                if (panel == form._keywords) form.HideFieldError("TuKhoaIds");
            }
            var map = (items ?? new List<LookupItem>()).ToDictionary(x => x.Id, x => x.Text);
            foreach (var id in ids.ToList()) if (map.ContainsKey(id))
            {
                var chip = new Border { Background = new SolidColorBrush(Color.FromRgb(235, 243, 255)), CornerRadius = new CornerRadius(14), Padding = new Thickness(9, 4, 5, 4), Margin = new Thickness(0, 0, 7, 7) };
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(new TextBlock { Text = map[id], Foreground = SachUi.Blue, VerticalAlignment = VerticalAlignment.Center });
                var remove = new Button { Content = "×", Tag = id, Width = 22, Height = 22, Padding = new Thickness(0), BorderThickness = new Thickness(0), Background = Brushes.Transparent, Foreground = SachUi.Blue };
                remove.Click += (s, e) => { ids.Remove(Convert.ToInt32(((Button)s).Tag)); Render(panel, ids, items); };
                row.Children.Add(remove);
                chip.Child = row;
                panel.Children.Add(chip);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (_savingBook || _savedBookSuccessfully) return;
            ClearFieldErrors();
            int parsed;
            _model.TieuDe = _title.Text.Trim();
            _model.ISBN = Null(_isbn.Text);
            _model.LanXuatBan = Null(_edition.Text);
            _model.NgonNgu = Null(_language.Text);
            _model.DoiTuongPhuHop = Null(_target.Text);
            _model.MoTa = Null(_description.Text);
            _model.NhaXuatBanId = _publisher.SelectedValue == null ? (int?)null : Convert.ToInt32(_publisher.SelectedValue);
            _model.NamXuatBan = int.TryParse(_year.Text, NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
                ? (int?)parsed : null;
            _model.SoTrang = int.TryParse(_pages.Text, NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
                ? (int?)parsed : null;
            _model.MucDo = _level.SelectedValue == null ? (int?)null : Convert.ToInt32(_level.SelectedValue);
            _model.DinhHuongNoiDung = _direction.SelectedValue == null ? (int?)null : Convert.ToInt32(_direction.SelectedValue);

            Dictionary<string, string> errors;
            try { errors = new Dictionary<string, string>(_bus.ValidateDauSach(_model)); }
            catch (Exception ex)
            {
                Trace.TraceError("Không thể kiểm tra dữ liệu đầu sách: " + ex);
                if (_inlineError != null)
                {
                    _inlineError.Text = "Không thể kiểm tra dữ liệu. Vui lòng kiểm tra kết nối và thử lại.";
                    _inlineError.Visibility = Visibility.Visible;
                }
                else MessageBox.Show("Không thể kiểm tra dữ liệu. Vui lòng thử lại.", "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!string.IsNullOrWhiteSpace(_year.Text) && !_model.NamXuatBan.HasValue)
                errors["NamXuatBan"] = "Năm xuất bản không hợp lệ.";
            if (!string.IsNullOrWhiteSpace(_pages.Text) && !_model.SoTrang.HasValue)
                errors["SoTrang"] = "Số trang phải là số nguyên lớn hơn 0.";
            if (!string.IsNullOrWhiteSpace(_selectedCoverSourcePath))
            {
                string coverError;
                if (!AnhBiaSachService.TryValidateSource(_selectedCoverSourcePath, out coverError))
                    errors["AnhBia"] = coverError;
            }
            if (errors.Count > 0)
            {
                ShowFieldErrors(errors);
                return;
            }

            _savingBook = true;
            string previousCover = _model.AnhBia;
            string createdFile = null;
            try
            {
                if (_removeCover) _model.AnhBia = null;
                else if (!string.IsNullOrWhiteSpace(_selectedCoverSourcePath))
                    _model.AnhBia = AnhBiaSachService.SaveSelectedCover(_selectedCoverSourcePath, _model.Id, out createdFile);

                var result = _bus.Luu(_model);
                if (!result.Success)
                {
                    AnhBiaSachService.DeleteCreatedFile(createdFile);
                    _model.AnhBia = previousCover;
                    // DB-level check still protects against concurrent ISBN/lookup changes.
                    var field = !string.IsNullOrEmpty(result.Code) && _fieldErrors.ContainsKey(result.Code)
                        ? result.Code : ResolveBusinessErrorField(result.Message);
                    if (field != null) ShowFieldErrors(new Dictionary<string, string> { { field, result.Message } });
                    else if (_inlineError != null)
                    {
                        _inlineError.Text = result.Message;
                        _inlineError.Visibility = Visibility.Visible;
                        Dispatcher.BeginInvoke(new Action(() => _inlineError.BringIntoView()), DispatcherPriority.Background);
                    }
                    else MessageBox.Show(result.Message, "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!string.Equals(previousCover, _model.AnhBia, StringComparison.OrdinalIgnoreCase))
                    AnhBiaSachService.DeleteManagedCover(previousCover);
                _savedBookSuccessfully = true;
                MessageBox.Show(result.Message, "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Information);
                if (_saved != null) _saved(Convert.ToInt32(result.Code));
            }
            catch (Exception ex)
            {
                AnhBiaSachService.DeleteCreatedFile(createdFile);
                _model.AnhBia = previousCover;
                Trace.TraceError("Không thể lưu ảnh bìa/đầu sách: " + ex);
                MessageBox.Show("Không thể lưu đầu sách hoặc ảnh bìa. Vui lòng thử lại.", "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally { _savingBook = false; }
        }

        private void RegisterFieldError(string key, FrameworkElement control)
        {
            var owner = control.Parent as StackPanel;
            if (owner == null && control.Parent is Grid) owner = ((Grid)control.Parent).Parent as StackPanel;
            if (owner == null) return;
            var message = new TextBlock { Foreground = Brushes.Firebrick, FontSize = 12,
                Margin = new Thickness(0, 4, 0, 4), Visibility = Visibility.Collapsed,
                TextWrapping = TextWrapping.Wrap };
            owner.Children.Add(message);
            _fieldErrors[key] = message;
            var visualControl = control as Control;
            if (visualControl != null) _fieldControls[key] = visualControl;
            var textbox = control as TextBox;
            if (textbox != null) textbox.TextChanged += (sender, args) => HideFieldError(key);
            var combo = control as ComboBox;
            if (combo != null) combo.SelectionChanged += (sender, args) => HideFieldError(key);
        }

        private void HideFieldError(string key)
        {
            TextBlock field;
            if (_fieldErrors.TryGetValue(key, out field)) field.Visibility = Visibility.Collapsed;
            Control target;
            if (_fieldControls.TryGetValue(key, out target)) target.ClearValue(Control.BorderBrushProperty);
        }

        private void ClearFieldErrors()
        {
            foreach (var error in _fieldErrors.Values) error.Visibility = Visibility.Collapsed;
            foreach (var field in _fieldControls.Values) field.ClearValue(Control.BorderBrushProperty);
            if (_inlineError != null) _inlineError.Visibility = Visibility.Collapsed;
        }

        private void ShowFieldErrors(IDictionary<string, string> errors)
        {
            FrameworkElement first = null;
            foreach (var error in errors)
            {
                TextBlock label;
                if (!_fieldErrors.TryGetValue(error.Key, out label))
                {
                    if (_inlineError != null) { _inlineError.Text = error.Value; _inlineError.Visibility = Visibility.Visible; }
                    else MessageBox.Show(error.Value, "Đầu sách", MessageBoxButton.OK, MessageBoxImage.Warning);
                    continue;
                }
                label.Text = error.Value;
                label.Visibility = Visibility.Visible;
                Control target;
                if (_fieldControls.TryGetValue(error.Key, out target)) target.BorderBrush = Brushes.Firebrick;
                if (first == null) first = label;
            }
            if (first != null) Dispatcher.BeginInvoke(new Action(() => first.BringIntoView()), DispatcherPriority.Background);
        }

        private static string ResolveBusinessErrorField(string message)
        {
            if (string.IsNullOrEmpty(message)) return null;
            if (message.Contains("ISBN")) return "ISBN";
            if (message.Contains("Nhà xuất bản")) return "NhaXuatBanId";
            if (message.Contains("thể loại")) return "TheLoaiIds";
            if (message.Contains("tác giả")) return "TacGiaIds";
            if (message.Contains("từ khóa")) return "TuKhoaIds";
            return null;
        }

        private static string Null(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }
        private static void Add(Grid g, int r, int c, string label, string value, out TextBox box) { box = SachUi.TextBox(value); AddControl(g, r, c, label, box); }
        private static void AddControl(Grid g, int r, int c, string label, UIElement element)
        {
            var p = new StackPanel { Margin = new Thickness(c == 0 ? 0 : 10, 0, 10, 12) };
            p.Children.Add(SachUi.Label(label));
            p.Children.Add(element);
            Grid.SetRow(p, r);
            Grid.SetColumn(p, c);
            g.Children.Add(p);
        }

        private static DauSachEditModel Clone(DauSachEditModel x)
        {
            if (x == null) return null;
            return new DauSachEditModel
            {
                OriginalSnapshot = x.OriginalSnapshot,
                Id = x.Id,
                ISBN = x.ISBN,
                TieuDe = x.TieuDe,
                NhaXuatBanId = x.NhaXuatBanId,
                NamXuatBan = x.NamXuatBan,
                LanXuatBan = x.LanXuatBan,
                NgonNgu = x.NgonNgu,
                SoTrang = x.SoTrang,
                MucDo = x.MucDo,
                DinhHuongNoiDung = x.DinhHuongNoiDung,
                DoiTuongPhuHop = x.DoiTuongPhuHop,
                MoTa = x.MoTa,
                AnhBia = x.AnhBia,
                TrangThai = x.TrangThai,
                TheLoaiIds = new List<int>(x.TheLoaiIds ?? new List<int>()),
                TacGiaIds = new List<int>(x.TacGiaIds ?? new List<int>()),
                TuKhoaIds = new List<int>(x.TuKhoaIds ?? new List<int>())
            };
        }
    }
}
