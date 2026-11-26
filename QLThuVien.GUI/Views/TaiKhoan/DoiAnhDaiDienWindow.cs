using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.Views.TaiKhoan
{
    internal sealed class DoiAnhDaiDienWindow : Window
    {
        private readonly NguoiDungSession _session;
        private readonly XacThucBUS _bus = new XacThucBUS();
        private readonly Ellipse _preview;
        private readonly TextBlock _fallback;
        private readonly TextBlock _error;
        private byte[] _pending;
        private bool _remove;

        public byte[] SavedImage { get; private set; }

        public DoiAnhDaiDienWindow(NguoiDungSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            Title = "Ảnh đại diện";
            Height = 520;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            PopupSizing.Apply(this, PopupSizeGroup.Standard, 540);
            Background = (Brush)Application.Current.FindResource("BrushBg"); FontFamily = new FontFamily("Segoe UI");
            var shell = new Border { Margin = new Thickness(18), Padding = new Thickness(24), Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(208,213,221)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14) };
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            shell.Child = layout;

            var root = new StackPanel();
            layout.Children.Add(new ScrollViewer
            {
                Content = root,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            });
            root.Children.Add(new TextBlock { Text = "ĐỔI ẢNH ĐẠI DIỆN", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = (Brush)Application.Current.FindResource("BrushText") });
            root.Children.Add(new TextBlock { Text = "PNG/JPG/JPEG, tối đa 2 MB. Ảnh được lưu vào tài khoản và không phụ thuộc file gốc.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,6,0,18), Foreground = (Brush)Application.Current.FindResource("BrushMuted") });
            var previewGrid = new Grid { Width = 148, Height = 148, HorizontalAlignment = HorizontalAlignment.Center };
            _preview = new Ellipse { Width = 140, Height = 140, Fill = (Brush)Application.Current.FindResource("BrushAccentSoft"), Stroke = new SolidColorBrush(Color.FromRgb(208,213,221)), StrokeThickness = 1 };
            _fallback = new TextBlock { Text = "\uE77B", FontFamily = (FontFamily)Application.Current.FindResource("IconFont"), FontSize = 50, Foreground = (Brush)Application.Current.FindResource("BrushAccent"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            previewGrid.Children.Add(_preview); previewGrid.Children.Add(_fallback); root.Children.Add(previewGrid);
            _error = new TextBlock { Foreground = new SolidColorBrush(Color.FromRgb(180,35,24)), TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0,10,0,0) }; root.Children.Add(_error);
            var chooseRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0,14,0,0) };
            var choose = ButtonOf("Chọn ảnh", false); choose.Click += Choose_Click;
            var remove = ButtonOf("Xóa ảnh", false); remove.Margin = new Thickness(8,0,0,0); remove.Click += Remove_Click;
            chooseRow.Children.Add(choose); chooseRow.Children.Add(remove); root.Children.Add(chooseRow);
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,18,0,0) };
            var cancel = ButtonOf("Hủy", false); cancel.Click += (s,e) => { DialogResult = false; };
            var save = ButtonOf("Lưu ảnh", true); save.Margin = new Thickness(8,0,0,0); save.Click += Save_Click;
            footer.Children.Add(cancel);
            footer.Children.Add(save);
            Grid.SetRow(footer, 1);
            layout.Children.Add(footer);
            Content = shell;
            try { _pending = _bus.LayAnhDaiDien(_session); } catch { _pending = null; }
            UpdatePreview();
        }

        private static Button ButtonOf(string text, bool primary)
        {
            var b = new Button { Content = text, MinWidth = 92, Height = 38, Padding = new Thickness(14,0,14,0) };
            var style = Application.Current.TryFindResource(primary ? "PrimaryButton" : "SecondaryButton") as Style; if (style != null) b.Style = style;
            return b;
        }
        private void Choose_Click(object sender, RoutedEventArgs e)
        {
            _error.Text = string.Empty;
            var dlg = new OpenFileDialog { Title = "Chọn ảnh đại diện", Filter = "Ảnh (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg", Multiselect = false };
            if (dlg.ShowDialog(this) != true) return;
            try { _pending = AnhDaiDienHelper.Normalize(dlg.FileName); _remove = false; UpdatePreview(); }
            catch (Exception ex) { _error.Text = ex.Message; }
        }
        private void Remove_Click(object sender, RoutedEventArgs e) { _pending = null; _remove = true; _error.Text = string.Empty; UpdatePreview(); }
        private void UpdatePreview()
        {
            var brush = AnhDaiDienHelper.ToImageBrush(_pending);
            _preview.Fill = brush ?? (Brush)Application.Current.FindResource("BrushAccentSoft");
            _fallback.Visibility = brush == null ? Visibility.Visible : Visibility.Collapsed;
        }
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var image = _remove ? null : _pending;
            var result = _bus.CapNhatAnhDaiDien(_session, image);
            if (!result.Success)
            {
                _error.Text = result.Message;
                _error.BringIntoView();
                return;
            }
            SavedImage = image;
            DialogResult = true;
        }
    }
}
