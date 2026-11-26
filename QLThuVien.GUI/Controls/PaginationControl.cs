using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.ComponentModel;
using QLThuVien.ET.DungChung;

namespace QLThuVien.GUI.Controls
{
    /// <summary>Footer phân trang dùng chung cho các danh sách lớn ở Phase 6.</summary>
    public class PaginationControl : UserControl, INotifyPropertyChanged
    {
        private readonly TextBlock _range;
        private readonly TextBlock _page;
        private readonly ComboBox _pageSize;
        private readonly Button _first;
        private readonly Button _previous;
        private readonly Button _next;
        private readonly Button _last;
        private bool _updating;

        public Action<int> PageRequested { get; set; }
        public Action<int> PageSizeChanged { get; set; }
        private int _currentPage; private int _totalPages; private int _totalItems; private int _size=20;
        public event PropertyChangedEventHandler PropertyChanged;
        public int CurrentPage { get { return _currentPage; } private set { _currentPage=value; Raise("CurrentPage"); } }
        public int TotalPages { get { return _totalPages; } private set { _totalPages=value; Raise("TotalPages"); } }
        public int TotalItems { get { return _totalItems; } private set { _totalItems=value; Raise("TotalItems"); } }
        public int PageSize { get { return _size; } private set { _size=value; Raise("PageSize"); } }

        // Giữ lại để các màn hình đã gọi không phải sửa; ô chọn "20 dòng" hiện đã được ẩn ở mọi trang.
        public static PaginationControl WithoutPageSize()
        {
            return new PaginationControl();
        }

        public PaginationControl()
        {
            var root = new Grid { Margin = new Thickness(10, 5, 10, 5) };
            root.ColumnDefinitions.Add(new ColumnDefinition());
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _range = new TextBlock { FontSize = 12, Foreground = Brush("#667085"), VerticalAlignment = VerticalAlignment.Center };
            root.Children.Add(_range);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(right, 1);
            root.Children.Add(right);

            _pageSize = new ComboBox { Width = 98, Height = 30, Margin = new Thickness(0, 0, 7, 0), ItemsSource = new[] { 20, 50, 100 } };
            _pageSize.ItemStringFormat = "{0} dòng";
            _pageSize.SelectedItem = 20;
            var comboStyle = Application.Current == null ? null : Application.Current.TryFindResource("FilterComboBoxStyle") as Style;
            if (comboStyle != null) _pageSize.Style = comboStyle;
            _pageSize.SelectionChanged += (s, e) =>
            {
                if (_updating || _pageSize.SelectedItem == null) return;
                int size = Convert.ToInt32(_pageSize.SelectedItem);
                if (size == PageSize) return;
                PageSize = size;
                var handler = PageSizeChanged;
                if (handler != null) handler(size);
            };
            _pageSize.Visibility = Visibility.Collapsed;   // bỏ ô chọn số dòng theo yêu cầu
            right.Children.Add(_pageSize);

            _first = Nav("«", "Trang đầu", () => Request(1));
            _previous = Nav("‹", "Trang trước", () => Request(CurrentPage - 1));
            _page = new TextBlock { MinWidth = 78, Margin = new Thickness(4,0,4,0), TextAlignment = TextAlignment.Center, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Brush("#344054"), VerticalAlignment = VerticalAlignment.Center };
            _next = Nav("›", "Trang sau", () => Request(CurrentPage + 1));
            _last = Nav("»", "Trang cuối", () => Request(TotalPages));
            right.Children.Add(_first); right.Children.Add(_previous); right.Children.Add(_page); right.Children.Add(_next); right.Children.Add(_last);

            var border = new Border { Background = Brushes.White, BorderBrush = Brush("#EAECF0"), BorderThickness = new Thickness(1, 1, 1, 0), Child = root };
            Content = border;
            Update(0, 0, 20, 0);
        }

        public void Update(PagedDataTableResult result)
        {
            if (result == null) { Update(0, 0, PageSize, 0); return; }
            Update(result.PageNumber, result.TotalPages, result.PageSize, result.TotalItems);
        }

        public void Update(int currentPage, int totalPages, int pageSize, int totalItems)
        {
            _updating = true;
            try
            {
                CurrentPage = currentPage;
                TotalPages = totalPages;
                TotalItems = totalItems;
                PageSize = pageSize == 50 || pageSize == 100 ? pageSize : 20;
                _pageSize.SelectedItem = PageSize;

                if (totalItems <= 0 || totalPages <= 0 || currentPage <= 0)
                {
                    _range.Text = "0 kết quả";
                    _page.Text = "Trang 0 / 0";
                    _first.IsEnabled = _previous.IsEnabled = _next.IsEnabled = _last.IsEnabled = false;
                    return;
                }

                int from = (currentPage - 1) * PageSize + 1;
                int to = Math.Min(totalItems, currentPage * PageSize);
                _range.Text = from + "–" + to + " / " + totalItems;
                _page.Text = "Trang " + currentPage + " / " + totalPages;
                _first.IsEnabled = _previous.IsEnabled = currentPage > 1;
                _next.IsEnabled = _last.IsEnabled = currentPage < totalPages;
            }
            finally { _updating = false; }
        }

        private void Request(int page)
        {
            if (TotalPages <= 0) return;
            page = Math.Max(1, Math.Min(page, TotalPages));
            if (page == CurrentPage) return;
            var handler = PageRequested;
            if (handler != null) handler(page);
        }

        private static Button Nav(string text, string tooltip, Action action)
        {
            var button = new Button
            {
                Content = text,
                Width = 30,
                Height = 30,
                Margin = new Thickness(1, 0, 1, 0),
                Background = Brushes.White,
                BorderBrush = Brush("#D0D5DD"),
                BorderThickness = new Thickness(1),
                Foreground = Brush("#344054"),
                FontSize = 15,
                Padding = new Thickness(0),
                ToolTip = tooltip,
                Cursor = Cursors.Hand
            };
            button.Click += (s, e) => action();
            return button;
        }

        private void Raise(string name) { var h=PropertyChanged; if(h!=null) h(this,new PropertyChangedEventArgs(name)); }
        private static Brush Brush(string value) { return (Brush)new BrushConverter().ConvertFromString(value); }
    }
}

