using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using QLThuVien.GUI.Views.QuanLySach;

namespace QLThuVien.GUI.DungChung
{
    // Presentation helpers only. Actions are supplied by the existing views.
    internal static class DetailUi
    {
        public static Style Style(string key) { return (Style)Application.Current.FindResource(key); }
        public static TextBlock Value(string text)
        { return new TextBlock { Text = string.IsNullOrWhiteSpace(text) ? "—" : text, Style = Style("DetailValueStyle") }; }
        public static TextBox SelectableValue(string text)
        {
            return new TextBox
            {
                Text = string.IsNullOrWhiteSpace(text) ? "—" : text,
                Style = Style("SelectableTextValueStyle")
            };
        }
        public static StackPanel Field(string label, string value)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            p.Children.Add(new TextBlock { Text = label, Style = Style("DetailLabelStyle") });
            p.Children.Add(SelectableValue(value)); return p;
        }
        // Compact pairs keep related short values in the same information card.
        public static Grid Pair(string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var left = Field(leftLabel, leftValue);
            var right = Field(rightLabel, rightValue);
            left.Margin = new Thickness(0, 0, 10, 4);
            right.Margin = new Thickness(10, 0, 0, 4);
            Grid.SetColumn(right, 1);
            grid.Children.Add(left);
            grid.Children.Add(right);
            return grid;
        }
        // Như Pair nhưng giá trị bên phải được tô màu để nhìn nhanh (xanh / cam / đỏ).
        public static Grid PairColored(string leftLabel, string leftValue, string rightLabel, string rightValue, string rightColor)
        {
            var grid = Pair(leftLabel, leftValue, rightLabel, rightValue);
            var right = grid.Children[1] as StackPanel;
            var box = right == null ? null : right.Children[1] as TextBox;
            if (box != null)
            {
                box.Foreground = (Brush)new BrushConverter().ConvertFromString(rightColor);
                box.FontWeight = FontWeights.SemiBold;
            }
            return grid;
        }        public static StackPanel Section(string title)
        {
            var p = new StackPanel();
            p.Children.Add(new TextBlock { Text = title, Style = Style("DetailSectionTitleStyle") }); return p;
        }
        public static Border Card(UIElement content)
        { return new Border { Style = Style("DetailSectionCardStyle"), Child = content }; }
        public static Button Link(string label, Action action)
        {
            var b = new Button { Content = label, Style = Style("DetailLinkButtonStyle") };
            b.Click += (s,e) => action(); return b;
        }
        public static Border Badge(string text)
        {
            var border = new Border { Style = Style("DetailStatusBadgeStyle"), Child = new TextBlock { Text = "● " + text, FontSize = 12, FontWeight = FontWeights.SemiBold } };
            PaintBadge(border, (TextBlock)border.Child, text); return border;
        }
        public static void PaintBadge(Border border, TextBlock label, string text)
        {
            // Display colours never determine business eligibility.
            string bg = "#EFF6FF", fg = "#1D4ED8";
            switch (text)
            {
                case "Hoạt động": case "Đang hoạt động": case "Có sẵn": case "Có sách": case "Còn hạn": case "Đã thanh toán": case "Hoàn tất": case "Có thể gia hạn": case "Thành công":
                    bg = "#ECFDF3"; fg = "#15803D"; break;
                case "Sắp hết hạn": case "Sắp đến hạn": case "Chưa thanh toán": case "Đang chờ":
                    bg = "#FFF7ED"; fg = "#C2410C"; break;
                case "Quá hạn": case "Hết hạn": case "Bị khóa": case "Hư hỏng": case "Mất": case "Không thể gia hạn":
                    bg = "#FEF2F2"; fg = "#B91C1C"; break;
                case "Đã hủy": case "Hủy": case "Ngừng sử dụng": case "Đang xử lý": case "Khác": case "Miễn - dữ liệu cũ":
                    bg = "#F1F5F9"; fg = "#475569"; break;
            }
            border.Background = (Brush)new BrushConverter().ConvertFromString(bg);
            label.Foreground = (Brush)new BrushConverter().ConvertFromString(fg);
        }
        public static Grid Columns(FrameworkElement left, FrameworkElement right, double ratio = 1)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(ratio, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.Children.Add(left); grid.Children.Add(right);
            Action arrange = () => {
                bool narrow = grid.ActualWidth > 0 && grid.ActualWidth < 700;
                Grid.SetColumn(right, narrow ? 0 : 1); Grid.SetRow(right, narrow ? 1 : 0);
                Grid.SetColumnSpan(left, narrow ? 2 : 1); Grid.SetColumnSpan(right, narrow ? 2 : 1);
                left.Margin = new Thickness(0, 0, narrow ? 0 : 8, 16);
                right.Margin = new Thickness(narrow ? 0 : 8, 0, 0, 16);
            };
            grid.SizeChanged += (s,e) => arrange(); arrange(); return grid;
        }
        public static StackPanel Header(string title, string breadcrumb, string subtitle, Action back, params Button[] actions)
        {
            var p = new StackPanel { Margin = new Thickness(0,0,0,20) };
            p.Children.Add(SachUi.BackButton(back));
            var heading = new StackPanel(); heading.Children.Add(new TextBlock { Text = title, Style = Style("DetailPageTitleStyle") });
            heading.Children.Add(new TextBlock { Text = subtitle, Style = Style("DetailLabelStyle"), Margin = new Thickness(0,6,0,0) });
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            foreach (var b in actions) { b.Margin = new Thickness(0,0,8,8); buttons.Children.Add(b); }
            var row = Columns(heading, buttons, 2); p.Children.Add(row); return p;
        }
        public static StackPanel Chips(string label, string csv)
        {
            var p = new StackPanel { Margin = new Thickness(0,0,0,12) };
            p.Children.Add(new TextBlock { Text = label, Style = Style("DetailLabelStyle") });
            var wrap = new WrapPanel();
            foreach (var item in (csv ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                wrap.Children.Add(new Border { Background = (Brush)new BrushConverter().ConvertFromString("#EFF6FF"), CornerRadius = new CornerRadius(12), Padding = new Thickness(10,5,10,5), Margin = new Thickness(0,0,6,6), Child = new TextBlock { Text = item.Trim(), Foreground = SachUi.Blue, FontSize = 13 } });
            if (wrap.Children.Count == 0) wrap.Children.Add(Value("—"));
            p.Children.Add(wrap); return p;
        }
    }
}
