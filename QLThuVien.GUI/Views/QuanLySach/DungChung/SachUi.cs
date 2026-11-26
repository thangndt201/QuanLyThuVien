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
using QLThuVien.GUI.Controls;

namespace QLThuVien.GUI.Views.QuanLySach
{
    internal static partial class SachUi
    {
        public static readonly Brush Navy = new SolidColorBrush(Color.FromRgb(29, 41, 57));
        public static readonly Brush Blue = new SolidColorBrush(Color.FromRgb(37, 99, 235));
        public static readonly Brush Muted = new SolidColorBrush(Color.FromRgb(102, 112, 133));
        public static readonly Brush BorderBrush = new SolidColorBrush(Color.FromRgb(231, 236, 242));
        public static readonly Brush Bg = new SolidColorBrush(Color.FromRgb(245, 247, 250));
        public static Button Button(string text, bool primary = false)
        {
            var b = new Button { Content = text, Height = 40, MinWidth = 96, Margin = new Thickness(0, 0, 8, 0), FontWeight = FontWeights.SemiBold, FontSize = 13.5, Cursor = Cursors.Hand };
            var style = Application.Current == null ? null : Application.Current.TryFindResource(primary ? "PrimaryButton" : "SecondaryButton") as Style;
            if (style != null) b.Style = style;
            return b;
        }
        public static TextBox TextBox(string text = "")
        {
            var box = new TextBox { Text = text ?? "", Height = 42, VerticalContentAlignment = VerticalAlignment.Center };
            var style = Application.Current == null ? null : Application.Current.TryFindResource("ModernTextBox") as Style; if (style != null) box.Style = style;
            return box;
        }
        public static ComboBox Combo()
        {
            var box = new ComboBox { Height = 42, DisplayMemberPath = "Text", SelectedValuePath = "Id" };
            var style = Application.Current == null ? null : Application.Current.TryFindResource("FilterComboBoxStyle") as Style; if (style != null) box.Style = style;
            return box;
        }
        public static Border Card(UIElement child, Thickness? margin = null)
        {
            var card = new Border { Margin = margin ?? new Thickness(0, 0, 0, 14), Child = child };
            var style = Application.Current == null ? null : Application.Current.TryFindResource("AcademicCardStyle") as Style;
            if (style != null) card.Style = style; else { card.Background = Brushes.White; card.BorderBrush = BorderBrush; card.BorderBrush = BorderBrush; card.BorderThickness = new Thickness(1); card.CornerRadius = new CornerRadius(12); card.Padding = new Thickness(20); }
            return card;
        }
        public static TextBlock Label(string text, double size = 13) { return new TextBlock { Text = text, FontSize = size, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(71,84,103)), Margin = new Thickness(0, 0, 0, 6) }; }
        public static TextBlock MutedText(string text) { return new TextBlock { Text = text, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap }; }
        // Auto rows keep the heading and filters above the bounded, scrollable table.
        public static System.Windows.Controls.Grid ListLayout(UIElement heading, UIElement filters, DataGrid table, string emptyMessage, string summaryLabel = "bản ghi", PaginationControl pagination = null)
        {
            var root = new System.Windows.Controls.Grid { Background = Bg, Margin = new Thickness(24) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.Children.Add(heading);

            var filterCard = Card(filters);
            filterCard.BorderThickness = new Thickness(3, 1, 1, 1);
            filterCard.BorderBrush = new SolidColorBrush(Color.FromRgb(216, 229, 255));
            System.Windows.Controls.Grid.SetRow(filterCard, 1); root.Children.Add(filterCard);

            var tableShell = new System.Windows.Controls.Grid();
            tableShell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            tableShell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            if (pagination != null) tableShell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var toolbar = new Border();
            var toolbarStyle = Application.Current == null ? null : Application.Current.TryFindResource("ListToolbarStyle") as Style;
            if (toolbarStyle != null) toolbar.Style = toolbarStyle;
            else { toolbar.Background = new SolidColorBrush(Color.FromRgb(250,251,252)); toolbar.Padding = new Thickness(16, 12, 16, 12); }
            var toolbarContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var icon = new TextBlock { Text = "\uE8A5", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 15, Foreground = Blue, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,9,0) };
            toolbarContent.Children.Add(icon);
            var count = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            var summaryStyle = Application.Current == null ? null : Application.Current.TryFindResource("ModuleSummaryStyle") as Style;
            if (summaryStyle != null) count.Style = summaryStyle; else { count.FontWeight = FontWeights.SemiBold; count.Foreground = Navy; }
            if (pagination == null)
                count.SetBinding(TextBlock.TextProperty, new Binding("Items.Count") { Source = table, StringFormat = "{0} " + summaryLabel });
            else
                count.SetBinding(TextBlock.TextProperty, new Binding("TotalItems") { Source = pagination, StringFormat = "{0} " + summaryLabel });
            toolbarContent.Children.Add(count);
            toolbar.Child = toolbarContent;
            tableShell.Children.Add(toolbar);

            table.BorderThickness = new Thickness(0);
            var tableArea = new System.Windows.Controls.Grid();
            tableArea.Children.Add(table);
            var empty = MutedText(emptyMessage); empty.HorizontalAlignment = HorizontalAlignment.Center;
            empty.VerticalAlignment = VerticalAlignment.Center; empty.Margin = new Thickness(20);
            var emptyStyle = new Style(typeof(TextBlock)); emptyStyle.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed));
            var emptyTrigger = new DataTrigger { Binding = new Binding("HasItems") { Source = table }, Value = false };
            emptyTrigger.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible)); emptyStyle.Triggers.Add(emptyTrigger); empty.Style = emptyStyle;
            tableArea.Children.Add(empty);
            System.Windows.Controls.Grid.SetRow(tableArea, 1); tableShell.Children.Add(tableArea);
            if (pagination != null) { System.Windows.Controls.Grid.SetRow(pagination, 2); tableShell.Children.Add(pagination); }

            var tableCard = Card(tableShell, new Thickness(0));
            tableCard.Padding = new Thickness(0);
            System.Windows.Controls.Grid.SetRow(tableCard, 2); root.Children.Add(tableCard);
            return root;
        }
        public static Grid ListHeading(string title, string subtitle, FrameworkElement action = null)
        {
            var grid = new Grid(); grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.Children.Add(Header(title, subtitle));
            if (action != null) { action.VerticalAlignment = VerticalAlignment.Top; System.Windows.Controls.Grid.SetColumn(action, 1); grid.Children.Add(action); }
            return grid;
        }
        public static StackPanel FilterField(string label, FrameworkElement input, double width)
        {
            var panel = new StackPanel { Width = width, Margin = new Thickness(0, 0, 12, 10) };
            panel.Children.Add(Label(label)); panel.Children.Add(input); return panel;
        }
        public static StackPanel CompactFilterField(string label, FrameworkElement input, double width)
        {
            var panel = FilterField(label, input, width);
            panel.Margin = new Thickness(0, 0, 10, 4);
            return panel;
        }
        public static DatePicker DateField(string hint)
        {
            var picker = new DatePicker { Height = 44, Language = System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN"), SelectedDateFormat = DatePickerFormat.Short };
            var pickerStyle = Application.Current == null ? null : Application.Current.TryFindResource("AcademicDatePickerStyle") as Style; if (pickerStyle != null) picker.Style = pickerStyle;
            picker.Loaded += (s, e) =>
            {
                picker.ApplyTemplate(); var box = picker.Template.FindName("PART_TextBox", picker) as DatePickerTextBox;
                if (box == null) return; box.ApplyTemplate();
                box.IsReadOnly = true; box.IsReadOnlyCaretVisible = false; box.AllowDrop = false;
                DataObject.AddPastingHandler(box, (sender, args) => args.CancelCommand());
                box.PreviewDragOver += (sender, args) => { args.Effects = DragDropEffects.None; args.Handled = true; };
                box.PreviewDrop += (sender, args) => { args.Handled = true; };
                box.PreviewKeyDown += (sender, args) =>
                {
                    if (args.Key == Key.Delete || args.Key == Key.Back) { picker.SelectedDate = null; args.Handled = true; return; }
                    if (args.Key != Key.Tab && args.Key != Key.Left && args.Key != Key.Right && args.Key != Key.Up && args.Key != Key.Down && args.Key != Key.F4) args.Handled = true;
                };
                var watermark = box.Template.FindName("PART_Watermark", box) as ContentControl;
                if (watermark != null) watermark.Content = hint;
            };
            return picker;
        }
        public static ScrollViewer TimThanhCuon(DependencyObject root)
        {
            if (root == null) return null;
            var thanhCuon = root as ScrollViewer;
            if (thanhCuon != null) return thanhCuon;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var ketQua = TimThanhCuon(VisualTreeHelper.GetChild(root, i));
                if (ketQua != null) return ketQua;
            }
            return null;
        }

        public static bool IsDataRowDoubleClick(DataGrid grid, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            while (source != null && source != grid)
            {
                if (source is ButtonBase) return false;
                if (source is DataGridRow) return true;
                source = VisualTreeHelper.GetParent(source);
            }
            return false;
        }
        public static StackPanel Header(string title, string subtitle)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };
            var titleBlock = new TextBlock { Text = title, FontSize = 24, FontWeight = FontWeights.Bold, Foreground = Navy, FontFamily = new FontFamily("Georgia") };
            var titleStyle = Application.Current == null ? null : Application.Current.TryFindResource("PageTitleStyle") as Style; if (titleStyle != null) titleBlock.Style = titleStyle;
            p.Children.Add(titleBlock);
            var sub = new TextBlock { Text = subtitle, FontSize = 13.5, Foreground = Muted, Margin = new Thickness(0, 5, 0, 0), TextWrapping = TextWrapping.Wrap }; p.Children.Add(sub);
            p.Children.Add(new Border { Width = 52, Height = 2, CornerRadius = new CornerRadius(1), Background = new SolidColorBrush(Color.FromRgb(200,169,107)), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,10,0,0) });
            return p;
        }
        public static DataGrid Grid()
        {
            var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, IsReadOnly = true, HeadersVisibility = DataGridHeadersVisibility.Column, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, HorizontalGridLinesBrush = BorderBrush, RowHeight = 48, FontSize = 13, Background = Brushes.White, BorderBrush = BorderBrush, BorderThickness = new Thickness(1), SelectionMode = DataGridSelectionMode.Single, MinColumnWidth = 50, EnableRowVirtualization = true, EnableColumnVirtualization = true };
            VirtualizingPanel.SetIsVirtualizing(grid, true);
            VirtualizingPanel.SetVirtualizationMode(grid, VirtualizationMode.Recycling);
            ScrollViewer.SetCanContentScroll(grid, true);
            ScrollViewer.SetHorizontalScrollBarVisibility(grid, ScrollBarVisibility.Auto);
            ScrollViewer.SetVerticalScrollBarVisibility(grid, ScrollBarVisibility.Auto);
            return grid;
        }
        public static void Col(DataGrid grid, string header, string path, double width = double.NaN)
        {
            var binding = new Binding(path) { TargetNullValue = "—" };
            if (path == "NgayNhap") binding.StringFormat = "dd/MM/yyyy";
            Style baseTextStyle = null;
            bool isRecordId = !string.IsNullOrWhiteSpace(path) && (path.StartsWith("Ma", StringComparison.OrdinalIgnoreCase) || path.Equals("SoThe", StringComparison.OrdinalIgnoreCase));
            if (isRecordId && Application.Current != null) baseTextStyle = Application.Current.TryFindResource("RecordIdTextStyle") as Style;
            var textStyle = baseTextStyle == null ? new Style(typeof(TextBlock)) : new Style(typeof(TextBlock), baseTextStyle);
            textStyle.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
            textStyle.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding(path)));
            var c = new DataGridTextColumn { Header = header, Binding = binding, ElementStyle = textStyle }; if (!double.IsNaN(width)) c.Width = width; else c.Width = new DataGridLength(1, DataGridLengthUnitType.Star); grid.Columns.Add(c);
        }
        public static void LocationCol(DataGrid grid, string header, string path, double width = double.NaN)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            border.SetValue(Border.PaddingProperty, new Thickness(0));
            border.SetValue(Border.BorderThicknessProperty, new Thickness(0));
            border.SetValue(Border.BorderBrushProperty, Brushes.Transparent);
            border.SetValue(Border.BackgroundProperty, Brushes.Transparent);
            border.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            border.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
            border.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);

            var style = new Style(typeof(Border));
            style.Setters.Add(new Setter(Border.BackgroundProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(Border.BorderBrushProperty, Brushes.Transparent));
            style.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(0)));
            style.Setters.Add(new Setter(Border.PaddingProperty, new Thickness(0)));
            var missing = new DataTrigger { Binding = new Binding(path), Value = "Chưa xếp vị trí" };
            missing.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(255,250,235))));
            missing.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(253,176,34))));
            missing.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1)));
            missing.Setters.Add(new Setter(Border.PaddingProperty, new Thickness(8,3,8,3)));
            style.Triggers.Add(missing);
            border.SetValue(FrameworkElement.StyleProperty, style);

            var text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new Binding(path) { TargetNullValue = "Chưa xếp vị trí" });
            text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            text.SetValue(TextBlock.TextWrappingProperty, TextWrapping.NoWrap);
            text.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            text.SetValue(FrameworkElement.ToolTipProperty, new Binding(path));
            text.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
            text.SetValue(FrameworkElement.UseLayoutRoundingProperty, true);
            var textStyle = new Style(typeof(TextBlock));
            textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(52,64,84))));
            var missingText = new DataTrigger { Binding = new Binding(path), Value = "Chưa xếp vị trí" };
            missingText.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(181,71,8))));
            missingText.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            textStyle.Triggers.Add(missingText);
            text.SetValue(FrameworkElement.StyleProperty, textStyle);
            border.AppendChild(text);

            var template = new DataTemplate { VisualTree = border };
            var column = new DataGridTemplateColumn { Header = header, CellTemplate = template };
            column.Width = double.IsNaN(width) ? new DataGridLength(1, DataGridLengthUnitType.Star) : new DataGridLength(width);
            grid.Columns.Add(column);
        }

        public static void StatusCol(DataGrid grid, string header, string path, double width = 118)
        {
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
            border.SetValue(Border.PaddingProperty, new Thickness(9, 4, 9, 4));
            border.SetValue(Border.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            border.SetValue(Border.VerticalAlignmentProperty, VerticalAlignment.Center);

            var borderStyle = new Style(typeof(Border));
            borderStyle.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(242, 244, 247))));
            Action<string, string> bgTrigger = (value, color) =>
            {
                var tr = new DataTrigger { Binding = new Binding(path), Value = value };
                tr.Setters.Add(new Setter(Border.BackgroundProperty, (Brush)new BrushConverter().ConvertFromString(color)));
                borderStyle.Triggers.Add(tr);
            };
            foreach (var s in new[] { "Có sẵn", "Hoạt động", "Đang hoạt động", "Đang sử dụng", "Đã thanh toán", "Hoàn tất", "Có sách" }) bgTrigger(s, "#ECFDF3");
            foreach (var s in new[] { "Đang mượn" }) bgTrigger(s, "#EFF4FF");
            foreach (var s in new[] { "Đang chờ", "Sắp đến hạn" }) bgTrigger(s, "#FFFAEB");
            foreach (var s in new[] { "Hư hỏng", "Mất", "Bị khóa", "Quá hạn", "Chưa thanh toán", "Ngừng sử dụng" }) bgTrigger(s, "#FEF3F2");
            bgTrigger("Hủy", "#F2F4F7");
            border.SetValue(FrameworkElement.StyleProperty, borderStyle);

            var label = new FrameworkElementFactory(typeof(TextBlock));
            label.SetBinding(TextBlock.TextProperty, new Binding(path));
            label.SetValue(TextBlock.FontSizeProperty, 12d);
            label.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            var textStyle = new Style(typeof(TextBlock));
            textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(71, 84, 103))));
            Action<string, string> fgTrigger = (value, color) =>
            {
                var tr = new DataTrigger { Binding = new Binding(path), Value = value };
                tr.Setters.Add(new Setter(TextBlock.ForegroundProperty, (Brush)new BrushConverter().ConvertFromString(color)));
                textStyle.Triggers.Add(tr);
            };
            foreach (var s in new[] { "Có sẵn", "Hoạt động", "Đang hoạt động", "Đang sử dụng", "Đã thanh toán", "Hoàn tất", "Có sách" }) fgTrigger(s, "#027A48");
            fgTrigger("Đang mượn", "#175CD3");
            foreach (var s in new[] { "Đang chờ", "Sắp đến hạn" }) fgTrigger(s, "#B54708");
            foreach (var s in new[] { "Hư hỏng", "Mất", "Bị khóa", "Quá hạn", "Chưa thanh toán", "Ngừng sử dụng" }) fgTrigger(s, "#B42318");
            fgTrigger("Hủy", "#475467");
            label.SetValue(FrameworkElement.StyleProperty, textStyle);
            border.AppendChild(label);

            grid.Columns.Add(new DataGridTemplateColumn
            {
                Header = header,
                Width = width,
                CellTemplate = new DataTemplate { VisualTree = border }
            });
        }
        public static int Int(DataRow row, string name) { return row == null || row[name] == DBNull.Value ? 0 : Convert.ToInt32(row[name], CultureInfo.InvariantCulture); }
        public static int Int(DataRowView row, string name) { return Int(row == null ? null : row.Row, name); }
        public static string Str(DataRow row, string name) { return row == null || row[name] == DBNull.Value ? "" : Convert.ToString(row[name]); }
        public static string Str(DataRowView row, string name) { return Str(row == null ? null : row.Row, name); }
        public static string Status(object value) { var n = value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture); switch (n) { case 1: return "Có sẵn"; case 2: return "Đang mượn"; case 3: return "Hư hỏng"; case 4: return "Mất"; case 5: return "Hủy"; default: return "Không xác định"; } }
        public static TextBlock Chip(string text) { return new TextBlock { Text = text, Foreground = Blue, Background = new SolidColorBrush(Color.FromRgb(235, 243, 255)), Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 0, 7, 7), FontSize = 12 }; }
        public static string Money(object value) { return value == null || value == DBNull.Value ? "—" : string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} đ", Convert.ToDecimal(value, CultureInfo.InvariantCulture)); }
    }
}
