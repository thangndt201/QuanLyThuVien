using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    internal sealed class XepViTriHangLoatWindow : Window
    {
        private readonly int _phieuNhapId;
        private readonly List<int> _copyIds;
        private readonly QuanLySachViewModel _vm;
        private readonly ChonViTriSachControl _picker = new ChonViTriSachControl();
        private readonly TextBlock _error = new TextBlock { Foreground = Brushes.Firebrick,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        private bool _saving;
        private bool _saved;

        internal XepViTriHangLoatWindow(FrameworkElement owner, int phieuNhapId, IList<int> copyIds,
            IEnumerable<string> displayCopies, QuanLySachViewModel vm)
        {
            _phieuNhapId = phieuNhapId;
            _copyIds = copyIds.ToList();
            _vm = vm;
            Owner = Window.GetWindow(owner);
            WindowStartupLocation = Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            Title = "Xếp vị trí hàng loạt";
            Width = 715;
            Height = 610;
            MinWidth = 500;
            MinHeight = 445;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Background = Brushes.White;
            PopupSizing.Apply(this, PopupSizeGroup.Standard, 715);
            Height = Math.Min(610, MaxHeight);

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new Border { Background = SachUi.Navy, Padding = new Thickness(20, 14, 12, 14) };
            var headerRow = new DockPanel();
            var exit = new Button { Content = "✕", Width = 34, Height = 34, MinWidth = 0,
                BorderThickness = new Thickness(0), Background = Brushes.Transparent,
                Foreground = Brushes.White, FontSize = 17, Cursor = Cursors.Hand,
                ToolTip = "Đóng", Style = Application.Current.TryFindResource("NavyHeaderIconButtonStyle") as Style };
            exit.Click += (sender, args) => Close();
            DockPanel.SetDock(exit, Dock.Right);
            headerRow.Children.Add(exit);
            var title = new StackPanel();
            title.Children.Add(new TextBlock { Text = "XẾP VỊ TRÍ HÀNG LOẠT", FontWeight = FontWeights.Bold,
                FontSize = 20, Foreground = Brushes.White });
            title.Children.Add(new TextBlock { Text = _copyIds.Count + " bản sách được chọn",
                Foreground = Brushes.WhiteSmoke, FontSize = 12.5, Margin = new Thickness(0, 3, 0, 0) });
            headerRow.Children.Add(title);
            header.Child = headerRow;
            root.Children.Add(header);

            var content = new StackPanel { Margin = new Thickness(20, 15, 20, 12) };
            content.Children.Add(SachUi.Label("CÁC BẢN SÁCH ĐÃ CHỌN"));
            var selection = new TextBox { Text = string.Join(Environment.NewLine, displayCopies),
                IsReadOnly = true, Height = 105, TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(10) };
            content.Children.Add(selection);
            content.Children.Add(new TextBlock { Text = "XẾP VÀO VỊ TRÍ *", Margin = new Thickness(0, 14, 0, 7),
                FontWeight = FontWeights.SemiBold, Foreground = SachUi.Navy });
            content.Children.Add(_picker);
            content.Children.Add(_error);
            var scroll = new ScrollViewer { Content = content,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);

            var footerBorder = new Border { Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                BorderBrush = SachUi.BorderBrush, BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(20, 12, 12, 12) };
            var footer = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = SachUi.Button("Hủy");
            cancel.Click += (sender, args) => Close();
            var save = SachUi.Button("Xác nhận xếp vị trí", true);
            save.Click += (sender, args) =>
            {
                if (_saving) return;
                if (!_picker.SelectedPositionId.HasValue)
                {
                    _picker.ShowError("Vui lòng chọn vị trí xếp.");
                    _picker.FocusInput();
                    return;
                }
                _error.Text = string.Empty;
                _saving = true;
                try
                {
                    var result = _vm.XepViTriHangLoat(_phieuNhapId, _copyIds, _picker.SelectedPositionId.Value);
                    if (!result.Success) { _error.Text = result.Message; return; }
                    _saved = true;
                    MessageBox.Show(this, result.Message, "Xếp vị trí", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                catch (Exception ex) { _error.Text = "Không thể lưu vị trí: " + ex.Message; }
                finally { _saving = false; }
            };
            footer.Children.Add(cancel);
            footer.Children.Add(save);
            footerBorder.Child = footer;
            Grid.SetRow(footerBorder, 2);
            root.Children.Add(footerBorder);
            Content = new Border { BorderBrush = SachUi.BorderBrush, BorderThickness = new Thickness(1), Child = root };
            PreviewKeyDown += (sender, args) =>
            {
                if (args.Key == Key.Escape)
                {
                    args.Handled = true;
                    if (_picker.CloseDropdownIfOpen()) return;
                    Close();
                }
            };
            Closing += (sender, args) =>
            {
                if (!_saved && _picker.SelectedPositionId.HasValue &&
                    MessageBox.Show(this, "Bạn đã chọn vị trí nhưng chưa lưu. Bỏ thao tác xếp vị trí?",
                        "Xếp vị trí", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    args.Cancel = true;
            };
            try { _picker.Load(_vm.LayViTriChoXep()); }
            catch (Exception ex) { _error.Text = "Không thể tải vị trí: " + ex.Message; }
        }
    }
}
