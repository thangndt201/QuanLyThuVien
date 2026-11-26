using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Views.QuanLySach;

namespace QLThuVien.GUI.Views.DungChung
{
    internal sealed class DetailDialog : Window
    {
        public StackPanel Body { get; private set; }
        private readonly WrapPanel _footer;
        private readonly Brush _accent;
        private Button _primaryAction;
        public DetailDialog(FrameworkElement owner, string title, string reference, string status)
        {
            Style = DetailUi.Style("DetailDialogWindowStyle"); Title = title;
            Owner = Window.GetWindow(owner); WindowStartupLocation = Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            PopupSizing.Apply(this, PopupSizeGroup.Detail, 760);
            _accent = AccentFor(title);
            var shell = new Border { Style = DetailUi.Style("PopupShellStyle"), Padding = new Thickness(0) };
            var layout = new Grid(); layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerSurface = new Border { Style = DetailUi.Style("DetailDialogHeaderPanelStyle") };
            var header = new DockPanel();
            var close = new Button { Content = "\uE8BB", Style = DetailUi.Style("DetailDialogCloseButtonStyle"), FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12 }; close.Click += (s,e) => Close(); close.ToolTip = "Đóng";
            System.Windows.Automation.AutomationProperties.SetName(close, "Đóng chi tiết");
            DockPanel.SetDock(close,Dock.Right); header.Children.Add(close);
            var heading = new StackPanel(); heading.Children.Add(new TextBlock { Text = title, Style = DetailUi.Style("DetailDialogHeaderStyle") });
            var meta = new WrapPanel(); var referenceBox = DetailUi.SelectableValue(reference); referenceBox.FontFamily = new FontFamily("Consolas"); referenceBox.Foreground = (Brush)new BrushConverter().ConvertFromString("#DCE9FA"); referenceBox.FontWeight = FontWeights.SemiBold; referenceBox.Margin = new Thickness(0,7,16,5); meta.Children.Add(referenceBox);
            if (!string.IsNullOrWhiteSpace(status)) meta.Children.Add(DetailUi.Badge(status)); heading.Children.Add(meta); header.Children.Add(heading);
            header.MouseLeftButtonDown += (s,e) => { if (e.OriginalSource is TextBlock && e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            headerSurface.Child = header;
            layout.Children.Add(headerSurface); Body = new StackPanel { Margin = new Thickness(20,18,20,8) };

            var scroll = new ScrollViewer { Content = Body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(scroll,1); layout.Children.Add(scroll);

            _footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            var dismiss = SachUi.Button("Đóng"); dismiss.IsCancel = true; dismiss.Click += (s,e) => Close(); _footer.Children.Add(dismiss);
            var footerSurface = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = _footer };
            Grid.SetRow(footerSurface,2); layout.Children.Add(footerSurface);
            shell.Child = layout; Content = shell;
            PreviewKeyDown += (s,e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
            Loaded += (s,e) => dismiss.Focus();
        }
        public StackPanel Section(string title)
        {
            var p = DetailUi.Section(title);
            var titleBlock = p.Children.Count > 0 ? p.Children[0] as TextBlock : null;
            if (titleBlock != null) titleBlock.Foreground = _accent;
            var border = new Border { Style = DetailUi.Style("DetailDialogSectionStyle"), Child = p, Margin = new Thickness(0,0,0,12) };
            Body.Children.Add(border); return p;
        }
        private static Brush AccentFor(string title)
        {
            string key = (title ?? "").ToLowerInvariant();
            string color = "#2563EB";
            if (key.Contains("độc giả") || key.Contains("thẻ")) color = "#7C3AED";
            else if (key.Contains("mượn") || key.Contains("trả") || key.Contains("gia hạn")) color = "#0F9F8F";
            else if (key.Contains("phạt")) color = "#DC4C4C";
            else if (key.Contains("tài khoản") || key.Contains("vai trò")) color = "#475467";
            return (Brush)new BrushConverter().ConvertFromString(color);
        }

        public StackPanel Reader(string name, string reference, Action profile)
        {
            var p = Section("ĐỘC GIẢ"); p.Children.Add(DetailUi.SelectableValue(name + " • " + reference));
            if (profile != null) p.Children.Add(DetailUi.Link("Xem hồ sơ độc giả →", () => { Close(); profile(); }));
            return p;
        }
        public void Action(string caption, Action action, bool enabled = true, string reason = null, bool danger = false)
        {
            Button b;
            if (danger)
            {
                b = SachUi.Button(caption, false);
                var dangerStyle = Application.Current.TryFindResource("DangerButtonStyle") as Style;
                if (dangerStyle != null) b.Style = dangerStyle;
            }
            else
            {
                // Chỉ action thường cuối cùng là Primary; action trước đó tự hạ về Secondary.
                if (_primaryAction != null)
                {
                    var secondaryStyle = Application.Current.TryFindResource("SecondaryButton") as Style;
                    if (secondaryStyle != null) _primaryAction.Style = secondaryStyle;
                }
                b = SachUi.Button(caption, true);
                _primaryAction = b;
            }
            b.IsEnabled = enabled; b.ToolTip = reason;
            ToolTipService.SetShowOnDisabled(b, true);
            b.Click += (s,e) => { Close(); action(); }; _footer.Children.Add(b);
        }
    }
}
