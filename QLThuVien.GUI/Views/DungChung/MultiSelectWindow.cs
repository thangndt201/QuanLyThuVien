using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using QLThuVien.ET.DungChung;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.Views.DungChung
{
    public class MultiSelectWindow : Window
    {
        private List<LookupItem> _items = new List<LookupItem>();
        private readonly Dictionary<int, CheckBox> _checks = new Dictionary<int, CheckBox>();
        private readonly TextBox _search = new TextBox();
        private readonly StackPanel _list = new StackPanel();
        public List<int> SelectedIds { get; private set; }

        internal IEnumerable<int> CheckedIds
        {
            get { return _checks.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key).ToList(); }
        }

        public MultiSelectWindow(
            string title,
            IEnumerable<LookupItem> options,
            IEnumerable<int> selected,
            string subtitle = null,
            string searchPlaceholder = null,
            string createButtonText = null,
            Action<MultiSelectWindow> createAction = null)
        {
            Title = title;
            Width = 520;
            Height = 600;
            MinWidth = 440;
            MinHeight = 440;
            PopupSizing.Apply(this, PopupSizeGroup.Standard, 620);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            Background = (Brush)Application.Current.FindResource("BrushPopupBody");

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new Border
            {
                Background = (Brush)Application.Current.FindResource("BrushPopupHeader"),
                Padding = new Thickness(24, 18, 24, 18)
            };
            header.Child = new StackPanel
            {
                Children =
                {
                    new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Brushes.White },
                    new TextBlock
                    {
                        Text = string.IsNullOrWhiteSpace(subtitle) ? "Chọn một hoặc nhiều mục rồi bấm Xác nhận." : subtitle,
                        FontSize = 12,
                        Foreground = new SolidColorBrush(Color.FromRgb(207,224,251)),
                        Margin = new Thickness(0,5,0,0),
                        TextWrapping = TextWrapping.Wrap
                    }
                }
            };
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var body = new Grid { Margin = new Thickness(20) };
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var searchRow = new Grid();
            searchRow.ColumnDefinitions.Add(new ColumnDefinition());
            if (!string.IsNullOrWhiteSpace(createButtonText))
                searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _search.Height = 40;
            _search.Padding = new Thickness(12, 6, 12, 6);
            _search.VerticalContentAlignment = VerticalAlignment.Center;
            _search.Style = (Style)Application.Current.FindResource("ModernTextBox");
            _search.ToolTip = string.IsNullOrWhiteSpace(searchPlaceholder) ? "Tìm kiếm" : searchPlaceholder;
            _search.TextChanged += (s, e) => Filter();
            searchRow.Children.Add(_search);

            if (!string.IsNullOrWhiteSpace(createButtonText))
            {
                var create = new Button
                {
                    Content = createButtonText,
                    Height = 40,
                    MinWidth = 140,
                    Margin = new Thickness(10, 0, 0, 0),
                    Style = (Style)Application.Current.FindResource("SecondaryButton")
                };
                create.Click += (s, e) => { if (createAction != null) createAction(this); };
                Grid.SetColumn(create, 1);
                searchRow.Children.Add(create);
            }
            body.Children.Add(searchRow);

            var scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 12, 0, 0),
                Content = _list
            };
            Grid.SetRow(scroll, 1);
            body.Children.Add(scroll);
            Grid.SetRow(body, 1);
            root.Children.Add(body);

            var footer = new Border
            {
                Background = Brushes.White,
                BorderBrush = (Brush)Application.Current.FindResource("BrushBorder"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(20, 14, 20, 14)
            };
            var footerPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = new Button { Content = "Hủy", IsCancel = true, MinWidth = 95, Height = 38, Style = (Style)Application.Current.FindResource("SecondaryButton") };
            var ok = new Button { Content = "Xác nhận", IsDefault = true, MinWidth = 110, Height = 38, Margin = new Thickness(10, 0, 0, 0), Style = (Style)Application.Current.FindResource("PrimaryButton") };
            cancel.Click += (s, e) => DialogResult = false;
            ok.Click += (s, e) => { SelectedIds = _checks.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToList(); DialogResult = true; };
            footerPanel.Children.Add(cancel);
            footerPanel.Children.Add(ok);
            footer.Child = footerPanel;
            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = root;
            SetOptions(options, selected);
            Loaded += (s, e) => { _search.Focus(); Keyboard.Focus(_search); };
        }

        public void SetOptions(IEnumerable<LookupItem> options, IEnumerable<int> selected)
        {
            _items = (options ?? Enumerable.Empty<LookupItem>())
                .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Text))
                .OrderBy(x => x.Text)
                .ToList();
            var selectedSet = new HashSet<int>(selected ?? Enumerable.Empty<int>());
            _checks.Clear();
            _list.Children.Clear();
            foreach (var item in _items)
            {
                var check = new CheckBox
                {
                    Content = item.Text,
                    Tag = item,
                    IsChecked = selectedSet.Contains(item.Id),
                    FontSize = 14,
                    Padding = new Thickness(4, 9, 4, 9),
                    Foreground = (Brush)Application.Current.FindResource("BrushText")
                };
                _checks[item.Id] = check;
                _list.Children.Add(check);
            }
            if (!string.IsNullOrEmpty(_search.Text)) _search.Clear(); else Filter();
        }

        public void SelectId(int id)
        {
            CheckBox check;
            if (_checks.TryGetValue(id, out check)) check.IsChecked = true;
        }

        private void Filter()
        {
            var search = (_search.Text ?? "").Trim();
            foreach (var pair in _checks)
            {
                var item = pair.Value.Tag as LookupItem;
                pair.Value.Visibility = string.IsNullOrWhiteSpace(search) ||
                    (item != null && item.Text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }
}
