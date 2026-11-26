using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    // One searchable input + one bounded suggestion popup, shared by single and batch placement.
    // Avoids the project ComboBox template's items-host/measurement path that can collapse the list.
    internal sealed class ChonViTriSachControl : StackPanel
    {
        private readonly TextBox _input;
        private readonly Popup _popup;
        private readonly ListBox _list;
        private readonly TextBlock _empty;
        private readonly TextBlock _preview;
        private readonly TextBlock _help;
        private readonly Button[] _filters;
        private readonly List<ViTriSachLookupItem> _all = new List<ViTriSachLookupItem>();
        private ViTriSachLookupItem _selected;
        private bool _showingSelection;
        private bool _settingText;
        private int _filter; // 0 all, 1 loanable, 2 reading-room only
        private Window _hostWindow;

        internal int? SelectedPositionId { get { return _selected == null ? (int?)null : _selected.Id; } }
        internal void FocusInput() { _input.Focus(); }
        internal bool CloseDropdownIfOpen()
        {
            if (!_popup.IsOpen) return false;
            _popup.IsOpen = false;
            return true;
        }

        internal ChonViTriSachControl()
        {
            Orientation = Orientation.Vertical;
            var line = new Grid { Height = 42, Margin = new Thickness(0, 0, 0, 7) };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            _input = SachUi.TextBox();
            _input.Height = 42;
            _input.Margin = new Thickness(0);
            _input.ToolTip = "Tìm hoặc chọn theo tầng, khu vực, dãy, kệ, ngăn";
            line.Children.Add(_input);
            var arrowIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M 3,6 L 9,12 L 15,6"), Stroke = SachUi.Navy,
                StrokeThickness = 2.1, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round, Width = 18, Height = 18,
                Stretch = Stretch.None
            };
            var arrow = new Button { Content = arrowIcon, Height = 34, Width = 34, MinWidth = 0,
                Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Foreground = SachUi.Navy, ToolTip = "Mở/đóng danh sách vị trí", Cursor = Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            var arrowStyle = Application.Current == null ? null :
                Application.Current.TryFindResource("PositionPickerArrowButtonStyle") as Style;
            if (arrowStyle != null) arrow.Style = arrowStyle;
            Grid.SetColumn(arrow, 1);
            line.Children.Add(arrow);
            Children.Add(line);
            // Visible hint outside the TextBox's template; does not intercept input or selection.
            var hint = new TextBlock { Text = "Tìm tầng, khu vực, dãy, kệ, ngăn...", Foreground = SachUi.Muted,
                Margin = new Thickness(12, 0, 42, 0), VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false, FontSize = 12.5 };
            Grid.SetColumnSpan(hint, 2);
            line.Children.Add(hint);
            Panel.SetZIndex(arrow, 1);
            _input.TextChanged += (sender, args) =>
            {
                hint.Visibility = string.IsNullOrEmpty(_input.Text) ? Visibility.Visible : Visibility.Collapsed;
                if (_settingText) return;
                _selected = null;
                _showingSelection = false;
                Refresh();
                if (_input.IsKeyboardFocusWithin) Open();
            };

            var filterBar = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
            string[] labels = { "Tất cả", "Cho mượn về", "Chỉ đọc tại chỗ" };
            _filters = new Button[3];
            for (int i = 0; i < labels.Length; i++)
            {
                int filter = i;
                var button = SachUi.Button(labels[i]);
                button.Height = 28;
                button.MinWidth = 0;
                button.Padding = new Thickness(7, 2, 7, 2);
                button.FontSize = 11;
                button.Margin = new Thickness(0, 0, 5, 3);
                button.Click += (sender, args) => { _filter = filter; Refresh(); Open(); };
                _filters[i] = button;
                filterBar.Children.Add(button);
            }
            Children.Add(filterBar);

            _list = new ListBox { BorderThickness = new Thickness(0), Background = Brushes.White,
                MaxHeight = 302, MinHeight = 40, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            _list.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
            _list.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
            _list.ItemTemplate = CreateItemTemplate();
            var itemStyle = new Style(typeof(ListBoxItem));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 5, 8, 5)));
            itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            itemStyle.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding("Text")));
            var hover = new Trigger { Property = ListBoxItem.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(234, 242, 255))));
            itemStyle.Triggers.Add(hover);
            var invalid = new DataTrigger { Binding = new Binding("CoTheXep"), Value = false };
            invalid.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
            invalid.Setters.Add(new Setter(UIElement.OpacityProperty, .55));
            itemStyle.Triggers.Add(invalid);
            _list.ItemContainerStyle = itemStyle;

            _empty = new TextBlock { Text = "Không có vị trí phù hợp. Hãy kiểm tra tìm kiếm/bộ lọc.",
                Margin = new Thickness(10, 10, 10, 10), Foreground = SachUi.Muted,
                FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
            var popupContent = new StackPanel { Background = Brushes.White };
            popupContent.Children.Add(_list);
            popupContent.Children.Add(_empty);
            var border = new Border { Background = Brushes.White, BorderBrush = SachUi.BorderBrush,
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8),
                MaxHeight = 320, MinHeight = 38, Child = popupContent };
            border.SetBinding(FrameworkElement.WidthProperty, new Binding("ActualWidth") { Source = line });
            _popup = new Popup { PlacementTarget = line, Placement = PlacementMode.Bottom,
                VerticalOffset = 2, StaysOpen = true, AllowsTransparency = true,
                PopupAnimation = PopupAnimation.Fade, Child = border };
            Children.Add(_popup);
            Loaded += (sender, args) => AttachWindowHandlers();
            Unloaded += (sender, args) => DetachWindowHandlers();
            _list.AddHandler(UIElement.MouseLeftButtonUpEvent,
                new MouseButtonEventHandler((sender, args) => Commit(_list.SelectedItem as ViTriSachLookupItem)), true);
            _list.KeyDown += (sender, args) =>
            {
                if (args.Key == Key.Enter) { Commit(_list.SelectedItem as ViTriSachLookupItem); args.Handled = true; }
                if (args.Key == Key.Escape) { _input.Focus(); _popup.IsOpen = false; args.Handled = true; }
            };
            _input.KeyDown += (sender, args) =>
            {
                if (args.Key == Key.Escape && _popup.IsOpen) { _popup.IsOpen = false; args.Handled = true; }
                else if (args.Key == Key.Down)
                {
                    Open();
                    if (_list.Items.Count > 0) { _list.SelectedIndex = 0; _list.Focus(); }
                    args.Handled = true;
                }
                else if (args.Key == Key.Enter && _popup.IsOpen)
                {
                    if (_list.SelectedItem == null && _list.Items.Count > 0) _list.SelectedIndex = 0;
                    Commit(_list.SelectedItem as ViTriSachLookupItem);
                    args.Handled = true;
                }
            };
            _input.PreviewMouseLeftButtonUp += (sender, args) => Open();
            arrow.Click += (sender, args) => { if (_popup.IsOpen) _popup.IsOpen = false; else { Open(); _input.Focus(); } };
            _preview = new TextBlock { Margin = new Thickness(0, 4, 0, 0),
                FontWeight = FontWeights.SemiBold, Foreground = SachUi.Muted, FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap };
            _help = new TextBlock { Margin = new Thickness(0, 2, 0, 0),
                FontSize = 11.5, Foreground = SachUi.Muted, TextWrapping = TextWrapping.Wrap };
            Children.Add(_preview);
            Children.Add(_help);
            Refresh();
        }

        private static DataTemplate CreateItemTemplate()
        {
            var root = new FrameworkElementFactory(typeof(StackPanel));
            root.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));
            var first = new FrameworkElementFactory(typeof(TextBlock));
            first.SetBinding(TextBlock.TextProperty, new Binding("DongDau"));
            first.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            first.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            first.SetValue(TextBlock.FontSizeProperty, 12.5);
            root.AppendChild(first);
            var secondRow = new FrameworkElementFactory(typeof(DockPanel));
            secondRow.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 3, 0, 0));
            var badge = new FrameworkElementFactory(typeof(Border));
            badge.SetValue(DockPanel.DockProperty, Dock.Right);
            badge.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
            badge.SetValue(Border.PaddingProperty, new Thickness(6, 2, 6, 2));
            badge.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            var badgeStyle = new Style(typeof(Border));
            badgeStyle.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromRgb(255, 247, 231))));
            var loanable = new DataTrigger { Binding = new Binding("ChoMuonVe"), Value = true };
            loanable.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromRgb(228, 248, 237))));
            badgeStyle.Triggers.Add(loanable);
            badge.SetValue(FrameworkElement.StyleProperty, badgeStyle);
            var badgeText = new FrameworkElementFactory(typeof(TextBlock));
            badgeText.SetBinding(TextBlock.TextProperty, new Binding("QuyenMuon"));
            badgeText.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
            badgeText.SetValue(TextBlock.FontSizeProperty, 10.5);
            var textStyle = new Style(typeof(TextBlock));
            textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty,
                new SolidColorBrush(Color.FromRgb(181, 71, 8))));
            var green = new DataTrigger { Binding = new Binding("ChoMuonVe"), Value = true };
            green.Setters.Add(new Setter(TextBlock.ForegroundProperty,
                new SolidColorBrush(Color.FromRgb(3, 117, 68))));
            textStyle.Triggers.Add(green);
            badgeText.SetValue(FrameworkElement.StyleProperty, textStyle);
            badge.AppendChild(badgeText);
            secondRow.AppendChild(badge);
            var second = new FrameworkElementFactory(typeof(TextBlock));
            second.SetBinding(TextBlock.TextProperty, new Binding("DongChiTiet"));
            second.SetValue(TextBlock.ForegroundProperty, SachUi.Muted);
            second.SetValue(TextBlock.FontSizeProperty, 12.0);
            second.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            second.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 8, 0));
            secondRow.AppendChild(second);
            root.AppendChild(secondRow);
            return new DataTemplate { VisualTree = root };
        }

        internal void Load(IEnumerable<ViTriSachLookupItem> items, int? previousId = null, ViTriSachEditModel previous = null)
        {
            _all.Clear();
            if (items != null) _all.AddRange(items);
            if (previousId.HasValue && _all.All(x => x.Id != previousId.Value))
                _all.Add(new ViTriSachLookupItem { Id = previousId.Value,
                    Text = previous == null ? "Vị trí cũ không còn hợp lệ" :
                        ViTriSachDisplay.DinhDang(previous.DaChuanHoa, previous.Tang, previous.KhuVuc,
                            previous.DayKe, previous.SoKe, previous.SoNgan, previous.TenViTriLegacy,
                            previous.MaViTri, previous.TangLegacy, previous.KeLegacy),
                    DongDau = "Vị trí cũ - không đủ điều kiện xếp mới",
                    DongChiTiet = "Đã ngừng sử dụng hoặc chưa chuẩn hóa",
                    ChoMuonVe = previous != null && previous.ChoMuonVe, CoTheXep = false });
            _filter = 0;
            _selected = previousId.HasValue ? _all.FirstOrDefault(x => x.Id == previousId.Value) : null;
            SetInputText(_selected == null ? "" : _selected.Text, _selected != null);
            _popup.IsOpen = false;
            Refresh();
        }

        internal void SetSelectedPositionId(int? positionId)
        {
            _selected = positionId.HasValue ? _all.FirstOrDefault(x => x.Id == positionId.Value) : null;
            SetInputText(_selected == null ? "" : _selected.Text, _selected != null);
            Refresh();
        }

        private void SetInputText(string text, bool selected)
        {
            _settingText = true;
            _input.Text = text ?? "";
            _input.CaretIndex = _input.Text.Length;
            _showingSelection = selected;
            _settingText = false;
        }

        internal void ResetError() { DisplaySelection(); }
        internal void ShowError(string error)
        {
            _help.Text = error ?? "";
            _help.Foreground = Brushes.Firebrick;
        }

        private void Refresh()
        {
            if (_list == null) return;
            string search = _showingSelection ? "" : (_input.Text ?? "").Trim();
            var entries = _all.Where(x => (_filter == 0 || x.ChoMuonVe == (_filter == 1)) &&
                (search.Length == 0 || (x.Text + " " + x.QuyenMuon + " " + x.DongChiTiet)
                    .IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0)).ToList();
            _list.ItemsSource = entries;
            _list.SelectedIndex = -1;
            _empty.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            _list.Visibility = entries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            for (int i = 0; i < _filters.Length; i++)
            {
                _filters[i].Background = i == _filter ? SachUi.Blue : Brushes.White;
                _filters[i].Foreground = i == _filter ? Brushes.White : SachUi.Blue;
            }
            DisplaySelection();
        }

        private void DisplaySelection()
        {
            _preview.Text = _selected == null ? "Chưa chọn vị trí" :
                "Vị trí đã chọn: " + _selected.Text + "  •  " + _selected.QuyenMuon;
            _preview.Foreground = _selected == null ? SachUi.Muted : _selected.ChoMuonVe ?
                new SolidColorBrush(Color.FromRgb(3, 117, 68)) :
                new SolidColorBrush(Color.FromRgb(181, 71, 8));
            _help.Foreground = SachUi.Muted;
            _help.Text = _selected == null ? (_all.Count == 0 ? "Chưa có vị trí đang sử dụng và đã chuẩn hóa." : "") :
                !_selected.CoTheXep ? "Vị trí cũ không hợp lệ, vui lòng chọn một vị trí đang sử dụng." :
                _selected.ChoMuonVe ? "Bản sách ở vị trí này có thể được mượn khi đủ điều kiện thư viện." :
                "Những bản sách tại vị trí này chỉ được đọc tại chỗ, không được mượn về.";
        }

        private void AttachWindowHandlers()
        {
            var host = Window.GetWindow(this);
            if (ReferenceEquals(_hostWindow, host)) return;
            DetachWindowHandlers();
            _hostWindow = host;
            if (_hostWindow == null) return;
            _hostWindow.AddHandler(UIElement.PreviewMouseDownEvent,
                new MouseButtonEventHandler(HostPreviewMouseDown), true);
            _hostWindow.PreviewKeyDown += HostPreviewKeyDown;
            _hostWindow.Deactivated += HostDeactivated;
        }

        private void DetachWindowHandlers()
        {
            if (_hostWindow != null)
            {
                _hostWindow.RemoveHandler(UIElement.PreviewMouseDownEvent,
                    new MouseButtonEventHandler(HostPreviewMouseDown));
                _hostWindow.PreviewKeyDown -= HostPreviewKeyDown;
                _hostWindow.Deactivated -= HostDeactivated;
                _hostWindow = null;
            }
            _popup.IsOpen = false;
        }

        private static bool IsInside(DependencyObject source, DependencyObject ancestor)
        {
            for (var current = source; current != null;)
            {
                if (ReferenceEquals(current, ancestor)) return true;
                var visual = current as Visual;
                var visual3d = current as System.Windows.Media.Media3D.Visual3D;
                if (visual != null || visual3d != null)
                    current = VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current);
                else current = LogicalTreeHelper.GetParent(current);
            }
            return false;
        }

        private void HostPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!_popup.IsOpen) return;
            var clicked = e.OriginalSource as DependencyObject;
            // Picker search, filter and arrow are internal controls. Popup content has
            // its own presentation root, so its mouse events do not bubble to host window.
            if (clicked == null || !IsInside(clicked, this)) _popup.IsOpen = false;
        }
        private void HostPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || !_popup.IsOpen) return;
            _popup.IsOpen = false;
            e.Handled = true; // Do not close the enclosing edit/batch dialog.
        }
        private void HostDeactivated(object sender, EventArgs e) { _popup.IsOpen = false; }

        private void Open()
        {
            if (!IsLoaded || !IsEnabled) return;
            _popup.IsOpen = true;
        }

        private void Commit(ViTriSachLookupItem item)
        {
            if (item == null || !item.CoTheXep) return;
            _selected = item;
            SetInputText(item.Text, true);
            Refresh();
            _input.Focus();
            _popup.IsOpen = false;
        }
    }
}
