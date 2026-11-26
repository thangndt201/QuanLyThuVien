using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Views.QuanLySach;

namespace QLThuVien.GUI.Views.MuonTra
{
    // Reuses existing UserControls: no duplicate return/renewal ViewModel or business logic.
    // The hosted view owns vertical scrolling; header and footer remain fixed.
    internal sealed class ThaoTacMuonTraWindow : Window
    {
        public Button SubmitButton { get; private set; }
        public Button BackButton { get; private set; }
        public TextBlock FooterInfo { get; private set; }
        public TextBlock SubtitleText { get; private set; }

        public ThaoTacMuonTraWindow(FrameworkElement source, string heading, string subtitle,
            UserControl content, string submitCaption, bool large)
        {
            Style = DetailUi.Style("DetailDialogWindowStyle");
            Title = heading;
            Owner = Window.GetWindow(source);
            WindowStartupLocation = Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            PopupSizing.Apply(this, large ? PopupSizeGroup.Detail : PopupSizeGroup.Standard,
                large ? 1020 : 680);
            if (!large)
            {
                SizeToContent = SizeToContent.Manual;
                Height = Math.Min(MaxHeight, 580);
            }

            var shell = new Border { Style = DetailUi.Style("PopupShellStyle"), Padding = new Thickness(0) };
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new DockPanel();
            var x = new Button { Content = "\uE8BB", Style = DetailUi.Style("DetailDialogCloseButtonStyle"),
                FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12, ToolTip = "Đóng" };
            x.Click += (sender, args) => Close();
            DockPanel.SetDock(x, Dock.Right); header.Children.Add(x);
            BackButton = new Button { Content = "←", FontSize = 20, FontWeight = FontWeights.SemiBold,
                Style = DetailUi.Style("DetailDialogCloseButtonStyle"), ToolTip = "Quay lại chi tiết giao dịch",
                Visibility = Visibility.Collapsed, Margin = new Thickness(0,0,12,0) };
            DockPanel.SetDock(BackButton, Dock.Left); header.Children.Add(BackButton);
            var titles = new StackPanel();
            titles.Children.Add(new TextBlock { Text = heading, Style = DetailUi.Style("DetailDialogHeaderStyle") });
            SubtitleText = new TextBlock { Text = subtitle ?? "", Margin = new Thickness(0, 6, 0, 0),
                Foreground = Brushes.White, Opacity = .85, TextWrapping = TextWrapping.Wrap, FontSize = 13 };
            titles.Children.Add(SubtitleText); header.Children.Add(titles);
            var headerSurface = new Border { Style = DetailUi.Style("DetailDialogHeaderPanelStyle"), Child = header };
            layout.Children.Add(headerSurface);

            var host = new ContentControl { Content = content, Background = Brushes.White };
            Grid.SetRow(host, 1); layout.Children.Add(host);

            var footer = new DockPanel { LastChildFill = false };
            FooterInfo = new TextBlock { Margin = new Thickness(0,0,16,0),
                VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap };
            DockPanel.SetDock(FooterInfo, Dock.Left); footer.Children.Add(FooterInfo);
            var footerActions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(footerActions, Dock.Right); footer.Children.Add(footerActions);
            var cancel = SachUi.Button("Hủy", false); cancel.IsCancel = true;
            cancel.Click += (sender, args) => Close();
            SubmitButton = SachUi.Button(submitCaption, true);
            footerActions.Children.Add(cancel); footerActions.Children.Add(SubmitButton);
            var footerSurface = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = footer };
            Grid.SetRow(footerSurface, 2); layout.Children.Add(footerSurface);
            shell.Child = layout; Content = shell;
        }
    }
}
