using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    /// <summary>Màn xem trước dữ liệu nhập sách đọc từ Excel: hiện từng dòng cùng kết quả kiểm tra; bấm Lưu mới tạo phiếu nhập.</summary>
    public class NhapSachImportPreviewWindow : Window
    {
        private readonly List<NhapSachImportCheck> _checks;
        private readonly Func<List<NhapSachImportRow>, Task<NhapSachImportResult>> _save;
        private readonly DataGrid _grid;
        private readonly TextBlock _summary;
        private readonly Button _saveButton;
        private readonly Button _closeButton;

        public bool Saved { get; private set; }
        public List<int> PhieuIds { get; private set; }

        public NhapSachImportPreviewWindow(IEnumerable<NhapSachImportCheck> checks, Func<List<NhapSachImportRow>, Task<NhapSachImportResult>> save)
        {
            _checks = checks.ToList();
            _save = save;
            PhieuIds = new List<int>();

            Title = "Nhập sách nhanh từ Excel";
            Width = 1240; Height = 700; MinWidth = 1000; MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            var bg = Application.Current == null ? null : Application.Current.TryFindResource("BrushBg") as Brush;
            Background = bg ?? Brushes.WhiteSmoke;

            var root = new DockPanel();

            var header = new Border { Padding = new Thickness(24, 16, 24, 16), Background = new SolidColorBrush(Color.FromRgb(31, 78, 150)) };
            var hp = new StackPanel();
            hp.Children.Add(new TextBlock { Text = "Xem trước dữ liệu nhập sách từ Excel", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            _summary = new TextBlock { FontSize = 12.5, Foreground = new SolidColorBrush(Color.FromRgb(0xCF, 0xE0, 0xFB)), Margin = new Thickness(0, 4, 0, 0) };
            hp.Children.Add(_summary);
            header.Child = hp;
            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            var footer = new Border { Background = Brushes.White, BorderBrush = SachUi.BorderBrush, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 12, 24, 12) };
            var fg = new Grid();
            fg.ColumnDefinitions.Add(new ColumnDefinition());
            fg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var rules = SachUi.MutedText("Ràng buộc: xác định đầu sách bằng ISBN hoặc Tiêu đề (đầu sách phải có sẵn và đang sử dụng) • Nhà cung cấp phải có trong Danh mục • " +
                "Số lượng là số nguyên từ 1 đến " + QLThuVien.BUS.QuanLySach.NhapSachExcelBUS.MaxQuantity + " • Đơn giá từ 0 đến 1.000.000.000 đ (để trống = 0) • " +
                "Mỗi nhà cung cấp tạo 1 phiếu nhập • Dòng trùng (cùng đầu sách, cùng nhà cung cấp) sẽ bị bỏ qua.");
            rules.Margin = new Thickness(0, 0, 20, 0);
            fg.Children.Add(rules);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(buttons, 1);
            _closeButton = SachUi.Button("Hủy");
            _closeButton.Click += (s, e) => Close();
            _saveButton = SachUi.Button("Lưu", true);
            _saveButton.Margin = new Thickness(0);
            _saveButton.Click += Save_Click;
            buttons.Children.Add(_closeButton); buttons.Children.Add(_saveButton);
            fg.Children.Add(buttons);
            footer.Child = fg;
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            _grid = SachUi.Grid();
            _grid.RowHeight = 40;
            SachUi.Col(_grid, "STT", "Stt", 55);
            SachUi.Col(_grid, "Dòng Excel", "RowNumber", 100);
            SachUi.Col(_grid, "ISBN", "ISBN", 125);
            SachUi.Col(_grid, "Tiêu đề", "TieuDe", 230);
            SachUi.Col(_grid, "Nhà cung cấp", "NhaCungCap", 160);
            SachUi.Col(_grid, "SL", "SoLuong", 55);
            SachUi.Col(_grid, "Đơn giá", "DonGia", 110);
            SachUi.Col(_grid, "Kết quả", "TrangThai", 85);
            var wrap = new Style(typeof(TextBlock));
            wrap.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
            wrap.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
            wrap.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(0, 4, 0, 4)));
            _grid.Columns.Add(new DataGridTextColumn { Header = "Ghi chú", Binding = new System.Windows.Data.Binding("GhiChu"), ElementStyle = wrap, Width = new DataGridLength(1, DataGridLengthUnitType.Star), MinWidth = 260 });
            _grid.RowHeight = double.NaN; _grid.MinRowHeight = 40;
            _grid.LoadingRow += (s, e) => { var c = e.Row.Item as NhapSachImportCheck; if (c != null) e.Row.Background = RowBrush(c.TrangThai); };
            _grid.ItemsSource = _checks;
            var host = new Border { Margin = new Thickness(20, 16, 20, 16), Child = _grid };
            root.Children.Add(host);

            Content = root;
            UpdateSummary();
        }

        private static Brush RowBrush(string status)
        {
            switch (status)
            {
                case "Hợp lệ": return new SolidColorBrush(Color.FromRgb(0xEC, 0xFD, 0xF3));
                case "Bỏ qua": return new SolidColorBrush(Color.FromRgb(0xFF, 0xFA, 0xEB));
                case "Lỗi": return new SolidColorBrush(Color.FromRgb(0xFE, 0xF3, 0xF2));
                case "Đã lưu": return new SolidColorBrush(Color.FromRgb(0xEF, 0xF6, 0xFF));
            }
            return Brushes.White;
        }

        private void UpdateSummary()
        {
            var valid = _checks.Where(x => x.TrangThai == "Hợp lệ").ToList();
            int ok = valid.Count;
            int saved = _checks.Count(x => x.TrangThai == "Đã lưu");
            int skip = _checks.Count(x => x.TrangThai == "Bỏ qua");
            int err = _checks.Count(x => x.TrangThai == "Lỗi");
            var text = "Đọc được " + _checks.Count + " dòng";
            if (saved > 0) text += "  •  Đã lưu " + saved;
            else
            {
                text += "  •  Hợp lệ " + ok;
                if (ok > 0) text += " (tạo " + valid.Select(x => x.NhaCungCapId).Distinct().Count() + " phiếu nhập, tổng " + SachUi.Money(valid.Sum(x => x.ThanhTien)) + ")";
            }
            text += "  •  Bỏ qua " + skip + "  •  Lỗi " + err;
            _summary.Text = text;
            _saveButton.Content = ok > 0 ? "Lưu " + ok + " đầu sách" : "Lưu";
            _saveButton.IsEnabled = ok > 0;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            var valid = _checks.Where(c => c.HopLe).ToList();
            if (valid.Count == 0) return;
            _saveButton.IsEnabled = false; _closeButton.IsEnabled = false;
            var previous = Mouse.OverrideCursor;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                var result = await _save(valid.Select(c => c.Dong).ToList());
                if (!string.IsNullOrEmpty(result.Message))
                {
                    MessageBox.Show(this, result.Message, "Nhập sách nhanh", MessageBoxButton.OK, MessageBoxImage.Warning);
                    _saveButton.IsEnabled = true;
                    return;
                }
                foreach (var c in valid)
                {
                    var issue = result.Issues.FirstOrDefault(i => i.RowNumber == c.RowNumber);
                    string code;
                    if (issue == null && result.PhieuTheoDong.TryGetValue(c.RowNumber, out code)) { c.TrangThai = "Đã lưu"; c.GhiChu = "Đã tạo phiếu nhập " + code + "."; }
                    else if (issue == null) { c.TrangThai = "Đã lưu"; c.GhiChu = "Đã lưu."; }
                    else { c.TrangThai = issue.Skipped ? "Bỏ qua" : "Lỗi"; c.GhiChu = issue.Message; }
                }
                PhieuIds = result.PhieuIds;
                Saved = result.SavedRows > 0;
                _grid.Items.Refresh();
                UpdateSummary();
                _saveButton.Visibility = Visibility.Collapsed;
                _closeButton.Content = "Đóng";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                MessageBox.Show(this, "Không thể tạo phiếu nhập. Vui lòng kiểm tra kết nối và thử lại.", "Nhập sách nhanh", MessageBoxButton.OK, MessageBoxImage.Warning);
                _saveButton.IsEnabled = true;
            }
            finally
            {
                Mouse.OverrideCursor = previous;
                _closeButton.IsEnabled = true;
            }
        }
    }
}
