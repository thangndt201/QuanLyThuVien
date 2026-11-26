using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class DauSachEditWindow : Window
    {
        public int SavedId { get; private set; }

        public DauSachEditWindow(DauSachEditModel model)
        {
            Title = model != null && model.Id.HasValue ? "Cập nhật đầu sách" : "Thêm đầu sách";
            Width = 980;
            Height = 800;
            MinWidth = 820;
            MinHeight = 620;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            Background = (Brush)Application.Current.FindResource("BrushBg");
            BuildLayout(model);
        }

        private void BuildLayout(DauSachEditModel model)
        {
            var root = new DockPanel();
            var header = new Border { Background = (Brush)Application.Current.FindResource("BrushAccentGradient"), Padding = new Thickness(26, 18, 26, 18) };
            var headerPanel = new StackPanel();
            headerPanel.Children.Add(new TextBlock { Text = Title, FontSize = 20, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            headerPanel.Children.Add(new TextBlock { Text = "Quản lý thông tin, phân loại và từ khóa trong cùng một lần lưu.", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(207,224,251)), Margin = new Thickness(0, 5, 0, 0) });
            header.Child = headerPanel;
            DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);

            var footer = new Border { Background = Brushes.White, BorderBrush = (Brush)Application.Current.FindResource("BrushBorder"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 14, 24, 14) };
            var footerPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = new Button { Content = "Hủy", IsCancel = true, MinWidth = 100, Height = 40, Style = (Style)Application.Current.FindResource("SecondaryButton") };
            var save = new Button { Content = "Lưu đầu sách", IsDefault = true, MinWidth = 140, Height = 40, Margin = new Thickness(10, 0, 0, 0), Style = (Style)Application.Current.FindResource("PrimaryButton") };
            cancel.Click += (s, e) => DialogResult = false;
            footerPanel.Children.Add(cancel); footerPanel.Children.Add(save); footer.Child = footerPanel;
            DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);

            var form = new DauSachFormView(model, null, null, id =>
            {
                SavedId = id;
                DialogResult = true;
            }, true);
            save.Click += (s, e) => form.SaveFromPanel();
            root.Children.Add(new ScrollViewer
            {
                Margin = new Thickness(22),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = form
            });
            Content = root;
        }
    }
}
