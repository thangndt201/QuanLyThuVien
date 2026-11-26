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
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class ChonDauSachWindow : Window
    {
        private readonly QuanLySachViewModel _bus = new QuanLySachViewModel();
        private readonly TextBox _search = SachUi.TextBox();
        private readonly DataGrid _grid = SachUi.Grid();
        private readonly TextBlock _summary = new TextBlock { FontWeight = FontWeights.SemiBold,
            FontSize = 13, Foreground = SachUi.Navy };
        private readonly TextBlock _estimatedTotal = new TextBlock { FontWeight = FontWeights.Bold,
            FontSize = 15, Foreground = SachUi.Navy };
        private readonly TextBlock _incomplete = new TextBlock { FontSize = 12,
            Foreground = Brushes.Firebrick, Visibility = Visibility.Collapsed };
        private readonly HashSet<int> _excluded;
        private readonly List<ImportBookSelectionRow> _rows = new List<ImportBookSelectionRow>();
        public List<NhapSachItem> SelectedItems { get; private set; } = new List<NhapSachItem>();

        public ChonDauSachWindow(IEnumerable<int> excludedIds = null)
        {
            _excluded = new HashSet<int>(excludedIds ?? Enumerable.Empty<int>());
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Style = DetailUi.Style("DetailDialogWindowStyle");
            NhapSachPopupLayout.Apply(this, NhapSachPopupKind.BookPicker);

            var shell = new Border { Style = DetailUi.Style("PopupShellStyle"), Padding = new Thickness(0) };
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new DockPanel { LastChildFill = true };
            var close = new Button { Content = "\uE8BB", FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Style = DetailUi.Style("DetailDialogCloseButtonStyle"), ToolTip = "Đóng" };
            close.Click += (s,e) => { DialogResult = false; };
            DockPanel.SetDock(close,Dock.Right); header.Children.Add(close);
            var heading = new StackPanel();
            heading.Children.Add(new TextBlock { Text = "Chọn đầu sách", Foreground = Brushes.White,
                FontSize = 22, FontWeight = FontWeights.Bold });
            heading.Children.Add(new TextBlock { Text = "Nhập số lượng và đơn giá trước khi thêm vào phiếu",
                Foreground = new SolidColorBrush(Color.FromRgb(220,233,250)), FontSize = 12.5,
                Margin = new Thickness(0,4,0,0) });
            header.Children.Add(heading);
            var headerSurface = new Border { Style = DetailUi.Style("DetailDialogHeaderPanelStyle"), Child = header };
            layout.Children.Add(headerSurface);

            var body = new Grid { Background = Brushes.White, Margin = new Thickness(18,14,18,12) };
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var top = new Grid { Margin = new Thickness(0,0,0,12) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _search.ToolTip = "Tìm theo tên sách, ISBN hoặc tác giả";
            _search.Margin = new Thickness(0,0,10,0);
            _search.TextChanged += (s,e) => ApplySearch(); top.Children.Add(_search);
            var create = SachUi.Button("+ Tạo đầu sách mới");
            create.Margin = new Thickness(0); create.Click += Create_Click;
            Grid.SetColumn(create,1); top.Children.Add(create);
            body.Children.Add(top);

            _grid.AutoGenerateColumns = false; _grid.IsReadOnly = false;
            _grid.SelectionMode = DataGridSelectionMode.Single;
            // Auto-height rows allow inline validation without clipping or an extra error column.
            _grid.RowHeight = double.NaN;
            _grid.MinRowHeight = 56;
            _grid.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            _grid.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _grid.Columns.Add(CheckboxColumn());
            AddReadOnly("Tên sách", "TieuDe", new DataGridLength(1,DataGridLengthUnitType.Star), 240);
            AddReadOnly("ISBN", "ISBN", 145, 145);
            AddReadOnly("Tác giả", "TacGia", 170, 170);
            _grid.Columns.Add(InputColumn("Số lượng", "SoLuongText", 164, false));
            _grid.Columns.Add(InputColumn("Đơn giá", "DonGiaText", 170, true));
            AddReadOnly("Thành tiền", "ThanhTienText", 145, 145);
            Grid.SetRow(_grid,1); body.Children.Add(_grid);
            Grid.SetRow(body,1); layout.Children.Add(body);

            var footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1,GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var totals = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            totals.Children.Add(_summary); totals.Children.Add(_estimatedTotal); totals.Children.Add(_incomplete);
            footer.Children.Add(totals);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var cancel = SachUi.Button("Hủy"); cancel.Click += (s,e) => { DialogResult = false; };
            var accept = SachUi.Button("Thêm vào phiếu", true); accept.Click += (s,e) => Accept();
            buttons.Children.Add(cancel); buttons.Children.Add(accept);
            Grid.SetColumn(buttons,1); footer.Children.Add(buttons);
            var footerSurface = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = footer };
            Grid.SetRow(footerSurface,2); layout.Children.Add(footerSurface);

            shell.Child = layout; Content = shell;
            PreviewKeyDown += (s,e) => { if (e.Key == Key.Escape) { e.Handled = true; DialogResult = false; } };
            Loaded += (s,e) => Reload();
        }

        private DataGridTemplateColumn CheckboxColumn()
        {
            var checkbox = new FrameworkElementFactory(typeof(CheckBox));
            checkbox.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            checkbox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            checkbox.SetBinding(CheckBox.IsCheckedProperty, new Binding("IsSelected") {
                Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            return new DataGridTemplateColumn { Header = "Chọn", Width = 64,
                CellTemplate = new DataTemplate { VisualTree = checkbox } };
        }

        // All editable elements and their own errors stay INSIDE the quantity/price cell.
        // No separate validation column, and no fixed DataGrid RowHeight.
        private DataGridTemplateColumn InputColumn(string title, string property, double width, bool price)
        {
            var panel = new FrameworkElementFactory(typeof(StackPanel));
            panel.SetValue(FrameworkElement.MarginProperty, new Thickness(4,6,4,6));
            panel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            var inputBorder = new FrameworkElementFactory(typeof(Border));
            inputBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
            var borderStyle = new Style(typeof(Border));
            borderStyle.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1)));
            borderStyle.Setters.Add(new Setter(Border.BorderBrushProperty, Brushes.Transparent));
            var redBorder = new DataTrigger { Binding = new Binding(price ? "HasPriceError" : "HasQuantityError"), Value = true };
            redBorder.Setters.Add(new Setter(Border.BorderBrushProperty, Brushes.Firebrick));
            borderStyle.Triggers.Add(redBorder);
            inputBorder.SetValue(FrameworkElement.StyleProperty, borderStyle);

            var box = new FrameworkElementFactory(typeof(TextBox));
            var existingStyle = Application.Current.TryFindResource("ModernTextBox") as Style;
            if (existingStyle != null) box.SetValue(FrameworkElement.StyleProperty, existingStyle);
            box.SetValue(FrameworkElement.HeightProperty, 34.0);
            box.SetValue(FrameworkElement.MinWidthProperty, 0.0); // avoid clipping inside a sized cell
            box.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            box.SetValue(TextBox.PaddingProperty, new Thickness(price ? 8 : 2,2,price ? 8 : 2,2));
            box.SetValue(TextBox.VerticalContentAlignmentProperty, VerticalAlignment.Center);
            box.SetValue(TextBox.TextAlignmentProperty, price ? TextAlignment.Right : TextAlignment.Center);
            box.SetBinding(TextBox.IsEnabledProperty, new Binding("CanEdit"));
            box.SetBinding(TextBox.TextProperty, new Binding(property) {
                Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            box.SetValue(FrameworkElement.ToolTipProperty, price ? "Đơn giá VNĐ, cho phép bằng 0" : "Nhập số nguyên dương");

            if (price)
            {
                var overlay = new FrameworkElementFactory(typeof(Grid));
                overlay.AppendChild(box);
                var hint = new FrameworkElementFactory(typeof(TextBlock));
                hint.SetValue(TextBlock.TextProperty, "Nhập đơn giá");
                hint.SetValue(TextBlock.FontSizeProperty, 11.0);
                hint.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(141,153,169)));
                hint.SetValue(FrameworkElement.MarginProperty, new Thickness(6,0,0,0));
                hint.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
                hint.SetValue(UIElement.IsHitTestVisibleProperty, false);
                var hintStyle = new Style(typeof(TextBlock));
                hintStyle.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed));
                var empty = new MultiDataTrigger();
                empty.Conditions.Add(new Condition(new Binding("DonGiaText"), ""));
                empty.Conditions.Add(new Condition(new Binding("CanEdit"), true));
                empty.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible));
                hintStyle.Triggers.Add(empty);
                hint.SetValue(FrameworkElement.StyleProperty, hintStyle);
                overlay.AppendChild(hint);
                inputBorder.AppendChild(overlay);
                box.AddHandler(UIElement.LostFocusEvent, new RoutedEventHandler(PriceLostFocus));
            }
            else
            {
                // Giữ cụm nút nằm trong phần chiều rộng còn lại sau khi trừ lề ô.
                var columns = new FrameworkElementFactory(typeof(StackPanel));
                columns.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
                columns.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                var minus = QuantityButton("−", false);
                var plus = QuantityButton("+", true);
                box.SetValue(FrameworkElement.WidthProperty, 65.0);
                box.SetValue(FrameworkElement.MarginProperty, new Thickness(3,0,3,0));
                box.AddHandler(UIElement.PreviewTextInputEvent, new TextCompositionEventHandler(QuantityPreviewTextInput));
                box.AddHandler(DataObject.PastingEvent, new DataObjectPastingEventHandler(QuantityPasting));
                columns.AppendChild(minus); columns.AppendChild(box); columns.AppendChild(plus);
                inputBorder.AppendChild(columns);
            }
            panel.AppendChild(inputBorder);
            var errorText = new FrameworkElementFactory(typeof(TextBlock));
            errorText.SetBinding(TextBlock.TextProperty, new Binding(price ? "PriceError" : "QuantityError"));
            errorText.SetBinding(UIElement.VisibilityProperty, new Binding(price ? "HasPriceError" : "HasQuantityError") {
                Converter = new BooleanToVisibilityConverter() });
            errorText.SetValue(TextBlock.ForegroundProperty, Brushes.Firebrick);
            errorText.SetValue(TextBlock.FontSizeProperty, 11.0);
            errorText.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
            errorText.SetValue(FrameworkElement.MarginProperty, new Thickness(0,4,0,0));
            panel.AppendChild(errorText);
            var column = new DataGridTemplateColumn { Header = title, Width = width, MinWidth = width,
                CellTemplate = new DataTemplate { VisualTree = panel }, IsReadOnly = true };
            if (!price)
            {
                var cellStyle = new Style(typeof(DataGridCell),
                    (Style)Application.Current.FindResource(typeof(DataGridCell)));
                cellStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(6, 0, 6, 0)));
                column.CellStyle = cellStyle;
            }
            return column;
        }

        private static FrameworkElementFactory QuantityButton(string text, bool increase)
        {
            var button = new FrameworkElementFactory(typeof(Button));
            button.SetValue(ContentControl.ContentProperty, text);
            button.SetValue(FrameworkElement.WidthProperty, 32.0);
            button.SetValue(FrameworkElement.HeightProperty, 34.0);
            button.SetValue(FrameworkElement.MinHeightProperty, 0.0);
            button.SetValue(Control.PaddingProperty, new Thickness(0));
            button.SetValue(Control.FontSizeProperty, 17.0);
            button.SetValue(Control.FontWeightProperty, FontWeights.SemiBold);
            button.SetValue(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(243,246,251)));
            button.SetValue(Control.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(220,229,241)));
            button.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
            button.SetBinding(UIElement.IsEnabledProperty, new Binding("CanEdit"));
            button.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((sender,e) => StepQuantity(sender, increase)));
            return button;
        }
        internal static bool TryQuantity(string text, out int quantity)
        {
            text = (text ?? "").Trim();
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out quantity) && quantity > 0;
        }
        private static void StepQuantity(object sender, bool increase)
        {
            var source = sender as FrameworkElement;
            var row = source == null ? null : source.DataContext as ImportBookSelectionRow;
            if (row == null || !row.CanEdit) return;
            int quantity;
            if (!TryQuantity(row.SoLuongText, out quantity)) quantity = 1;
            if (increase && quantity == int.MaxValue) return;
            row.SoLuongText = (increase ? quantity + 1 : Math.Max(1, quantity - 1)).ToString(CultureInfo.InvariantCulture);
        }
        private static void QuantityPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = e.Text.Any(c => c < '0' || c > '9');
        }
        private static void QuantityPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(DataFormats.UnicodeText)) { e.CancelCommand(); return; }
            string text = e.DataObject.GetData(DataFormats.UnicodeText) as string;
            if (string.IsNullOrEmpty(text) || text.Any(c => c < '0' || c > '9')) e.CancelCommand();
        }
        private static void PriceLostFocus(object sender, RoutedEventArgs e)
        {
            var box = sender as TextBox;
            var row = box == null ? null : box.DataContext as ImportBookSelectionRow;
            if (row == null || !row.CanEdit) return;
            decimal price;
            if (TryMoney(row.DonGiaText, out price) && price >= 0)
                row.DonGiaText = price.ToString("#,0.############################", CultureInfo.GetCultureInfo("vi-VN"));
        }

        private void AddReadOnly(string header,string path,DataGridLength width,double minWidth)
        {
            if (path == "TieuDe")
            {
                var text = new FrameworkElementFactory(typeof(TextBlock));
                text.SetBinding(TextBlock.TextProperty,new Binding(path));
                text.SetBinding(FrameworkElement.ToolTipProperty,new Binding(path));
                text.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);
                text.SetValue(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center);
                _grid.Columns.Add(new DataGridTemplateColumn { Header=header,Width=width,
                    MinWidth=minWidth,IsReadOnly=true,
                    CellTemplate=new DataTemplate { VisualTree=text } });
                return;
            }
            if (path == "TacGia" || path == "ISBN")
            {
                var label = new FrameworkElementFactory(typeof(TextBlock));
                label.SetBinding(TextBlock.TextProperty, new Binding(path));
                label.SetBinding(FrameworkElement.ToolTipProperty, new Binding(path));
                label.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
                label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
                _grid.Columns.Add(new DataGridTemplateColumn { Header=header, Width=width,
                    MinWidth=minWidth, IsReadOnly=true,
                    CellTemplate=new DataTemplate { VisualTree=label } });
                return;
            }
            _grid.Columns.Add(new DataGridTextColumn { Header=header,Binding=new Binding(path),Width=width,
                IsReadOnly=true,MinWidth=minWidth });
        }
        private void AddReadOnly(string header,string path,double width,double minWidth)
        { AddReadOnly(header,path,new DataGridLength(width),minWidth); }

        private void Reload()
        {
            try
            {
                var previous = _rows.ToDictionary(x => x.DauSachId);
                var table = _bus.LayDauSachDanhSach(string.Empty,null,null,1);
                _rows.Clear();
                foreach(DataRow record in table.Rows)
                {
                    int id = SachUi.Int(record,"DauSachId");
                    if(_excluded.Contains(id)) continue;
                    ImportBookSelectionRow existing;
                    var row = previous.TryGetValue(id,out existing) ? existing : new ImportBookSelectionRow {
                        DauSachId = id, TieuDe = SachUi.Str(record,"TieuDe"),
                        ISBN = SachUi.Str(record,"ISBN"), TacGia = SachUi.Str(record,"TacGia") };
                    if (existing == null)
                        row.PropertyChanged += (sender,args) => UpdateSummary();
                    _rows.Add(row);
                }
                ApplySearch();
            }
            catch(Exception ex) { MessageBox.Show("Không thể tải danh sách đầu sách. "+ex.Message,
                "Chọn đầu sách",MessageBoxButton.OK,MessageBoxImage.Warning); }
        }
        private void ApplySearch()
        {
            string q=(_search.Text??string.Empty).Trim();
            IEnumerable<ImportBookSelectionRow> list=_rows;
            if (q.Length>0) list=list.Where(x =>
                (x.TieuDe??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0 ||
                (x.ISBN??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0 ||
                (x.TacGia??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
            _grid.ItemsSource=list.ToList();
            UpdateSummary();
        }
        internal static bool TryMoney(string text,out decimal value)
        {
            text=(text??string.Empty).Trim();
            if (text.Length==0) { value=0; return false; }
            if (decimal.TryParse(text,NumberStyles.Number,CultureInfo.GetCultureInfo("vi-VN"),out value))return true;
            return decimal.TryParse(text,NumberStyles.Number,CultureInfo.InvariantCulture,out value);
        }
        private void UpdateSummary()
        {
            var selected = _rows.Where(x=>x.IsSelected).ToList();
            int totalCopies=0, incomplete=0; decimal total=0;
            foreach (var row in selected)
            {
                int quantity; decimal price;
                bool validQty = TryQuantity(row.SoLuongText, out quantity);
                bool validPrice = TryMoney(row.DonGiaText,out price) && price>=0;
                if (validQty) { try { totalCopies = checked(totalCopies + quantity); } catch (OverflowException) { incomplete++; } }
                if (validQty && validPrice)
                {
                    try { total = checked(total + quantity*price); }
                    catch (OverflowException) { incomplete++; }
                }
                else incomplete++;
            }
            _summary.Text = "Đã chọn: " + selected.Count + " đầu sách · " + totalCopies + " bản";
            _estimatedTotal.Text = "Tổng dự kiến: " + SachUi.Money(total);
            _incomplete.Text = incomplete>0 ? incomplete + " dòng chưa hoàn thiện số lượng/đơn giá" : "";
            _incomplete.Visibility = incomplete>0 ? Visibility.Visible : Visibility.Collapsed;
        }
        private void Accept()
        {
            _grid.CommitEdit(DataGridEditingUnit.Cell,true);
            _grid.CommitEdit(DataGridEditingUnit.Row,true);
            var validItems = new List<NhapSachItem>();
            bool invalid=false; int count=0;
            foreach(var row in _rows)
            {
                row.QuantityError = "";
                row.PriceError = "";
                if (!row.IsSelected) continue;
                count++;
                int quantity; decimal price = 0m;
                bool validQuantity = TryQuantity(row.SoLuongText, out quantity);
                bool validPrice = !string.IsNullOrWhiteSpace(row.DonGiaText) &&
                    TryMoney(row.DonGiaText, out price) && price >= 0;
                if (!validQuantity) row.QuantityError = "Số lượng phải là số nguyên lớn hơn 0.";
                if (!validPrice) row.PriceError = string.IsNullOrWhiteSpace(row.DonGiaText) ?
                    "Vui lòng nhập đơn giá." : "Đơn giá không hợp lệ hoặc âm.";
                if (!validQuantity || !validPrice) { invalid = true; continue; }
                try { SachUi.Money(checked(quantity * price)); }
                catch (OverflowException)
                { row.PriceError = "Thành tiền vượt giới hạn cho phép."; invalid=true; continue; }
                validItems.Add(new NhapSachItem { DauSachId=row.DauSachId,TieuDe=row.TieuDe,
                    ISBN=row.ISBN,SoLuong=quantity,DonGia=price });
            }
            UpdateSummary();
            if (count==0)
            { MessageBox.Show("Vui lòng chọn ít nhất một đầu sách.","Chọn đầu sách",
                MessageBoxButton.OK,MessageBoxImage.Warning); return; }
            if (invalid)
            {
                var firstInvalid = _rows.FirstOrDefault(x=>x.IsSelected && (x.HasQuantityError || x.HasPriceError));
                if (firstInvalid != null)
                {
                    // A search can hide an invalid selected book: reveal it before scrolling.
                    if (!_grid.Items.OfType<ImportBookSelectionRow>().Contains(firstInvalid)) _search.Clear();
                    _grid.SelectedItem = firstInvalid;
                    _grid.ScrollIntoView(firstInvalid);
                }
                return;
            }
            SelectedItems=validItems;
            DialogResult=true;
        }
        private void Create_Click(object sender,RoutedEventArgs e)
        {
            var edit = new DauSachEditWindow(null) { Owner=this };
            if (edit.ShowDialog()!=true) return;
            _search.Clear();
            Reload();
            var added = _rows.FirstOrDefault(row => row.DauSachId == edit.SavedId);
            if (added != null)
            {
                added.IsSelected = true;
                _grid.SelectedItem = added;
                _grid.ScrollIntoView(added);
            }
        }
    }
}
