using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace QLThuVien.GUI.Views.DungChung
{
    // Reusable presentation-only autocomplete. Source rows come from the existing ViewModel/BUS/DAL paging query.
    internal sealed class SearchSuggestionItem
    {
        public string Type { get; set; }
        public string PrimaryText { get; set; }
        public string SecondaryText { get; set; }
        public string SearchValue { get; set; }
    }

    internal sealed class SearchSuggestionPopup
    {
        private readonly TextBox _input;
        private readonly Popup _popup;
        private readonly ListBox _list;
        private readonly Action<SearchSuggestionItem> _selected;

        public SearchSuggestionPopup(TextBox input, Action<SearchSuggestionItem> selected)
        {
            _input = input;
            _selected = selected;
            _list = new ListBox
            {
                BorderThickness = new Thickness(0),
                Background = Brushes.White,
                MaxHeight = 298,
                Padding = new Thickness(4)
            };
            ScrollViewer.SetVerticalScrollBarVisibility(_list, ScrollBarVisibility.Auto);
            _list.ItemTemplate = MakeTemplate();
            _list.PreviewMouseLeftButtonUp += ListMouseUp;
            var itemStyle = new Style(typeof(ListBoxItem));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 8, 10, 8)));
            itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            _list.ItemContainerStyle = itemStyle;
            var surface = new Border
            {
                Child = _list,
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(216, 225, 236)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 15, ShadowDepth = 3, Opacity = .14 }
            };
            surface.SetBinding(FrameworkElement.WidthProperty, new Binding("ActualWidth") { Source = input });
            _popup = new Popup
            {
                PlacementTarget = input,
                Placement = PlacementMode.Bottom,
                VerticalOffset = 4,
                AllowsTransparency = true,
                StaysOpen = false,
                Child = surface
            };
            _input.PreviewKeyDown += InputKeyDown;
            _input.Unloaded += (s, e) => Hide();
        }

        private static DataTemplate MakeTemplate()
        {
            var root = new FrameworkElementFactory(typeof(StackPanel));
            root.SetValue(StackPanel.OrientationProperty, Orientation.Vertical);
            var first = new FrameworkElementFactory(typeof(DockPanel));
            var type = new FrameworkElementFactory(typeof(TextBlock));
            type.SetBinding(TextBlock.TextProperty, new Binding("Type"));
            type.SetValue(TextBlock.FontSizeProperty, 11.0);
            type.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(37, 99, 235)));
            type.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 10, 0));
            type.SetValue(DockPanel.DockProperty, Dock.Right);
            first.AppendChild(type);
            var main = new FrameworkElementFactory(typeof(TextBlock));
            main.SetBinding(TextBlock.TextProperty, new Binding("PrimaryText"));
            main.SetValue(TextBlock.FontSizeProperty, 13.0);
            main.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            main.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            first.AppendChild(main);
            root.AppendChild(first);
            var sub = new FrameworkElementFactory(typeof(TextBlock));
            sub.SetBinding(TextBlock.TextProperty, new Binding("SecondaryText"));
            sub.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(102, 112, 133)));
            sub.SetValue(TextBlock.FontSizeProperty, 12.0);
            sub.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            sub.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 0));
            root.AppendChild(sub);
            return new DataTemplate { VisualTree = root };
        }

        public void Show(IEnumerable<SearchSuggestionItem> suggestions)
        {
            var items = (suggestions ?? Enumerable.Empty<SearchSuggestionItem>()).Take(8).ToList();
            if (items.Count == 0 || string.IsNullOrWhiteSpace(_input.Text) || !_input.IsKeyboardFocusWithin)
            {
                Hide();
                return;
            }
            _list.ItemsSource = items;
            _list.SelectedIndex = -1;
            _popup.IsOpen = true;
        }

        public void Hide() { _popup.IsOpen = false; }

        private void InputKeyDown(object sender, KeyEventArgs e)
        {
            if (!_popup.IsOpen) return;
            if (e.Key == Key.Escape) { Hide(); e.Handled = true; return; }
            if (e.Key == Key.Down)
            {
                _list.SelectedIndex = Math.Min(_list.Items.Count - 1, _list.SelectedIndex + 1);
                _list.ScrollIntoView(_list.SelectedItem);
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                _list.SelectedIndex = Math.Max(0, _list.SelectedIndex - 1);
                _list.ScrollIntoView(_list.SelectedItem);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                if (_list.SelectedIndex < 0 && _list.Items.Count > 0) _list.SelectedIndex = 0;
                Choose();
                e.Handled = true;
            }
        }

        private void ListMouseUp(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            while (source != null && !(source is ListBoxItem) && source != _list)
                source = VisualTreeHelper.GetParent(source);
            var selectedItem = source as ListBoxItem;
            if (selectedItem == null) return;
            _list.SelectedItem = selectedItem.DataContext;
            Choose();
            e.Handled = true;
        }

        private void Choose()
        {
            var item = _list.SelectedItem as SearchSuggestionItem;
            if (item == null) return;
            Hide();
            _selected(item);
            _input.Focus();
            _input.CaretIndex = _input.Text.Length;
        }
    }

    internal static class SearchSuggestionFactory
    {
        private static string Text(DataRow row, string column)
        {
            return row.Table.Columns.Contains(column) && row[column] != DBNull.Value ? Convert.ToString(row[column]).Trim() : string.Empty;
        }
        private static string Normalize(string text)
        {
            var value = (text ?? "").Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var result = new StringBuilder();
            foreach (char c in value)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    result.Append(char.ToUpperInvariant(c));
            return result.ToString();
        }
        private static bool Matches(string value, string search)
        {
            return !string.IsNullOrWhiteSpace(value) && Normalize(value).Contains(Normalize(search));
        }
        private static void Add(List<SearchSuggestionItem> items, HashSet<string> seen, string type, string value, string search,
            string label, string context, string selectedValue = null)
        {
            if (!Matches(value, search)) return;
            string key = type + "|" + (selectedValue ?? value).ToUpperInvariant();
            if (!seen.Add(key)) return;
            items.Add(new SearchSuggestionItem { Type = type, PrimaryText = label, SecondaryText = context,
                SearchValue = selectedValue ?? value });
        }
        public static List<SearchSuggestionItem> ForLoans(DataTable table, string search)
        {
            var items = new List<SearchSuggestionItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (table == null || string.IsNullOrWhiteSpace(search)) return items;
            foreach (DataRow r in table.Rows)
            {
                string loan = Text(r,"MaPhieuMuon"), name = Text(r,"HoTen");
                string dg = Text(r,"MaDocGia"), card = Text(r,"SoThe");
                string books = Text(r,"SoSachHienThi");
                Add(items,seen,"Phiếu",loan,search,loan,name+" • "+books);
                Add(items,seen,"Độc giả",name,search,name,dg+" • "+card,string.IsNullOrEmpty(dg)?name:dg);
                Add(items,seen,"Độc giả",dg,search,name,dg+" • "+card,dg);
                Add(items,seen,"Thẻ",card,search,card,name+" • "+dg);
                if (items.Count >= 8) break;
            }
            return items.Take(8).ToList();
        }
        public static List<SearchSuggestionItem> ForFines(DataTable table, string search)
        {
            var items = new List<SearchSuggestionItem>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (table == null || string.IsNullOrWhiteSpace(search)) return items;
            foreach (DataRow r in table.Rows)
            {
                string fine = Text(r,"MaKhoanPhat"), name = Text(r,"HoTen"), dg = Text(r,"MaDocGia"), card = Text(r,"SoThe");
                string loan = Text(r,"MaPhieuMuon"), copy = Text(r,"MaBanSach"), barcode = Text(r,"MaVach");
                string title = Text(r,"TieuDe"), type = Text(r,"LoaiPhatText");
                Add(items,seen,"Khoản phạt",fine,search,fine,name+" • "+type);
                Add(items,seen,"Độc giả",name,search,name,dg+" • "+card,string.IsNullOrEmpty(dg)?name:dg);
                Add(items,seen,"Độc giả",dg,search,name,dg+" • "+card,dg);
                Add(items,seen,"Thẻ",card,search,card,name+" • "+fine);
                Add(items,seen,"Phiếu",loan,search,loan,name+" • "+fine);
                Add(items,seen,"Bản sách",copy,search,copy,title+" • "+fine);
                Add(items,seen,"Barcode",barcode,search,barcode,title+" • "+copy);
                Add(items,seen,"Sách",title,search,title,copy+" • "+fine);
                Add(items,seen,"Loại phạt",type,search,type,fine+" • "+name);
                if (items.Count >= 8) break;
            }
            return items.Take(8).ToList();
        }
    }
}
