using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Globalization;
using QLThuVien.BUS.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.Views.DungChung
{
    public class EditRecordWindow : Window
    {
        private readonly Dictionary<string, FrameworkElement> _inputs = new Dictionary<string, FrameworkElement>();
        private readonly Dictionary<string, TextBlock> _fieldErrors = new Dictionary<string, TextBlock>();
        private readonly List<ColumnInfo> _columns;
        private readonly bool _editing;
        private readonly TextBlock _error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.Firebrick, Margin = new Thickness(0, 0, 0, 12) };
        public Dictionary<string, string> Values { get; private set; }
        internal Action<Dictionary<string, string>> SaveAction { get; set; }

        internal static bool UsesCatalogValidation(string table)
        {
            return table == "TheLoai" || table == "TacGia" || table == "TuKhoa" || table == "NhaXuatBan";
        }

        public EditRecordWindow(string title, IEnumerable<ColumnInfo> columns, DataRowView row = null, string table = "", Dictionary<string, List<LookupItem>> lookups = null)
        {
            _columns = columns.Where(DisplayMetadata.Editable).OrderBy(c => c.Name == "TieuDe" || c.Name == "HoTen" ? 0 : 1).ToList();
            _editing = row != null;
            Title = title;
            // Only the three compact master-data dialogs are resized here.
            // Other catalogs continue to use the existing 640px generic dialog.
            bool catalog = UsesCatalogValidation(table);
            bool compactGenre = table == "TheLoai";
            bool compactAuthor = table == "TacGia";
            bool compactKeyword = table == "TuKhoa";
            bool compact = compactGenre || compactAuthor || compactKeyword;
            double targetWidth = compactGenre ? 540 : compactAuthor ? 560 : compactKeyword ? 490 : 640;
            double targetHeight = compactGenre ? 500 : compactAuthor ? 510 : compactKeyword ? 365 : 720;
            Width = targetWidth;
            Height = targetHeight;
            MinWidth = compact ? 380 : 520;
            MinHeight = compact ? 260 : 480;
            PopupSizing.Apply(this, compact ? PopupSizeGroup.Small : PopupSizeGroup.Standard, targetWidth);
            Height = Math.Min(targetHeight, MaxHeight);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            Background = (Brush)Application.Current.FindResource("BrushBg");

            var root = new DockPanel { Background = Background };

            // Tieu de popup
            var header = new Border
            {
                Background = (Brush)Application.Current.FindResource("BrushPopupHeader"),
                Padding = new Thickness(24, 18, 24, 18)
            };
            var headerPanel = new StackPanel { Orientation = Orientation.Horizontal };
            var icon = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(11), Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Margin = new Thickness(0, 0, 12, 0) };
            icon.Child = new TextBlock
            {
                Text = row == null ? "" : "",
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 16,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var headerText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            headerText.Children.Add(new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            headerText.Children.Add(new TextBlock
            {
                Text = row == null ? "Điền thông tin bên dưới. Dấu * là thông tin bắt buộc." : "Cập nhật thông tin cần thay đổi rồi chọn Lưu.",
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0xCF, 0xE0, 0xFB)),
                Margin = new Thickness(0, 3, 0, 0)
            });
            headerPanel.Children.Add(icon);
            headerPanel.Children.Add(headerText);
            header.Child = headerPanel;
            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            // Chan popup: nut Luu / Huy
            var footerBorder = new Border
            {
                Background = (Brush)Application.Current.FindResource("BrushPopupFooter"),
                BorderBrush = (Brush)Application.Current.FindResource("BrushPopupSectionBorder"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(24, 14, 24, 14)
            };
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnCancel = new Button { Content = "Hủy", IsCancel = true, MinWidth = 100, Height = 40, Margin = new Thickness(0, 0, 10, 0), Style = (Style)Application.Current.FindResource("SecondaryButton") };
            var btnSave = new Button { Content = "Lưu", MinWidth = 110, Height = 40, IsDefault = true, Style = (Style)Application.Current.FindResource("PrimaryButton") };
            btnCancel.Click += (s, e) => { DialogResult = false; };
            btnSave.Click += Save_Click;
            footer.Children.Add(btnCancel);
            footer.Children.Add(btnSave);
            footerBorder.Child = footer;
            DockPanel.SetDock(footerBorder, Dock.Bottom);
            root.Children.Add(footerBorder);

            // Noi dung form
            var card = new Border
            {
                Style = (Style)Application.Current.FindResource("CardBorder"),
                Margin = new Thickness(compact ? 14 : 20),
                Padding = new Thickness(compact ? 16 : 22, compact ? 12 : 18,
                    compact ? 16 : 22, compact ? 4 : 8)
            };
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var form = new StackPanel();
            form.Children.Add(_error);
            var extra = new StackPanel();
            scroll.Content = form;
            card.Child = scroll;
            root.Children.Add(card);

            foreach (var c in _columns)
            {
                var panel = new StackPanel { Margin = new Thickness(0, 0, 0, compact ? 10 : 14) };
                var label = new TextBlock
                {
                    Text = DisplayMetadata.Label(c.Name) + ((!c.IsNullable && !c.HasDefault) ? " *" : ""),
                    Style = (Style)Application.Current.FindResource("FieldLabel")
                };
                var value = row != null && row.Row.Table.Columns.Contains(c.Name) ? row[c.Name] : null;
                if (value == DBNull.Value) value = null;
                FrameworkElement input;
                List<LookupItem> options = DisplayMetadata.Choices(table, c.Name, c.DataType);
                if (lookups != null && lookups.ContainsKey(c.Name))
                    options = lookups[c.Name].Select(x => new LookupItem { Id = x.Id, Text = c.Name == "VaiTroId" ? DisplayMetadata.Role(x.Text) : x.Text }).ToList();
                if (options != null)
                {
                    var choices = new List<LookupItem>(options);
                    if (c.IsNullable) choices.Insert(0, new LookupItem { Id = -1, Text = "Chưa chọn" });
                    var combo = new ComboBox { ItemsSource = choices, DisplayMemberPath = "Text", SelectedValuePath = "Id" };
                    if (value != null) combo.SelectedValue = Convert.ToInt32(value);
                    else if (c.IsNullable) combo.SelectedValue = -1;
                    else if (c.HasDefault) combo.SelectedValue = 1;
                    input = combo;
                }
                else if (c.DataType == "date")
                    input = new DatePicker { SelectedDate = value == null ? (DateTime?)null : Convert.ToDateTime(value), Language = System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN") };
                else
                {
                    var tb = new TextBox { Text = value == null ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) };
                    if (!catalog && c.DataType == "nvarchar" && c.MaxLength > 0) tb.MaxLength = c.MaxLength / 2;
                    if (!catalog && c.DataType == "varchar" && c.MaxLength > 0) tb.MaxLength = c.MaxLength;
                    if (c.Name == "MoTa" || c.Name == "TieuSu" || c.Name == "GhiChu" || c.Name == "DoiTuongPhuHop")
                    { tb.Height = compactAuthor ? 125 : compactGenre ? 100 : 86; tb.AcceptsReturn = true; tb.TextWrapping = TextWrapping.Wrap; tb.VerticalContentAlignment = VerticalAlignment.Top; tb.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; }
                    input = tb;
                }
                if (row != null && c.IsPrimaryKey) input.IsEnabled = false;
                System.Windows.Automation.AutomationProperties.SetName(input, DisplayMetadata.Label(c.Name));
                _inputs[c.Name] = input;
                panel.Children.Add(label);
                panel.Children.Add(input);
                if (catalog)
                {
                    var fieldError = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed };
                    _fieldErrors[c.Name] = fieldError;
                    panel.Children.Add(fieldError);
                    if (input is TextBox box) box.TextChanged += (sender, args) => fieldError.Visibility = Visibility.Collapsed;
                }
                if (c.Name == "AnhBia") panel.Children.Add(new TextBlock { Text = "Ví dụ: Images/Books/book01.png", Style = (Style)Application.Current.FindResource("HintText") });
                bool additional = table == "DauSach" && new[]{"LanXuatBan","SoTrang","MucDo","DinhHuongNoiDung","DoiTuongPhuHop","AnhBia"}.Contains(c.Name);
                (additional ? extra : form).Children.Add(panel);
            }

            if (extra.Children.Count > 0) form.Children.Add(new Expander { Header = "Thông tin bổ sung", Content = extra, Margin = new Thickness(0, 8, 0, 12) });

            Content = root;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            _error.Text = "";
            foreach (var label in _fieldErrors.Values) label.Visibility = Visibility.Collapsed;
            var values = new Dictionary<string, string>();
            foreach (var column in _columns)
            {
                var input = _inputs[column.Name];
                string value;
                var combo = input as ComboBox;
                var date = input as DatePicker;
                if (combo != null) value = combo.SelectedValue == null || Convert.ToInt32(combo.SelectedValue) == -1 ? "" : Convert.ToString(combo.SelectedValue, CultureInfo.InvariantCulture);
                else if (date != null) value = date.SelectedDate.HasValue ? date.SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
                else value = ((TextBox)input).Text.Trim();
                string error = null;
                if (string.IsNullOrWhiteSpace(value) && !column.IsNullable && (_editing || !column.HasDefault)) error = "Vui lòng nhập " + DisplayMetadata.Label(column.Name).ToLowerInvariant() + ".";
                if (!string.IsNullOrWhiteSpace(value))
                {
                    long number;
                    decimal money;
                    if (new[]{"int","smallint","tinyint","bigint"}.Contains(column.DataType) && !long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) error = DisplayMetadata.Label(column.Name) + " phải là số nguyên.";
                    if (new[]{"decimal","numeric","money","smallmoney"}.Contains(column.DataType) && !decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out money)) error = DisplayMetadata.Label(column.Name) + ": nhập số, dùng dấu chấm cho phần thập phân.";
                    if (column.Name == "NamXuatBan" && (int.TryParse(value, out var year) && (year < 1000 || year > 2100))) error = "Năm xuất bản phải từ 1000 đến 2100.";
                    if (column.Name == "SoTrang" && int.TryParse(value, out var pages) && pages <= 0) error = "Số trang phải lớn hơn 0.";
                    if (column.Name == "GiaNhap" && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out money) && money < 0) error = "Giá nhập không được âm.";
                }
                if (error != null) { ShowError(column.Name, error); return; }
                values[column.Name] = value;
            }
            try { SaveAction?.Invoke(values); }
            catch (CrudBUS.CatalogFieldException ex) { ShowError(ex.Field, ex.Message); return; }
            catch (InvalidOperationException ex) { ShowError(null, ex.Message); return; }
            catch (UnauthorizedAccessException ex) { ShowError(null, ex.Message); return; }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                ShowError(null, "Không thể lưu danh mục. Vui lòng kiểm tra kết nối và thử lại.");
                return;
            }
            Values = values;
            DialogResult = true;
        }

        private void ShowError(string field, string message)
        {
            if (field != null && _fieldErrors.TryGetValue(field, out var label))
            {
                label.Text = message;
                label.Visibility = Visibility.Visible;
                _inputs[field].Focus();
                Dispatcher.BeginInvoke(new Action(() => label.BringIntoView()));
                return;
            }
            _error.Text = message;
            if (field != null && _inputs.TryGetValue(field, out var input))
            {
                input.BringIntoView();
                input.Focus();
            }
            else _error.BringIntoView();
        }
    }
}
