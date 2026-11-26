using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;
using System.Windows.Media.Imaging;
using System.Linq;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Views.QuanLySach;

namespace QLThuVien.GUI.Views.DungChung
{
    public partial class GenericCrudView : UserControl
    {
        private readonly CrudBUS _dal = new CrudBUS();
        private readonly DauSachBUS _bookBus = new DauSachBUS();
        private readonly string _tableName;
        private readonly string _title;
        private readonly bool _readOnly;

        public GenericCrudView(string title, string tableName, bool readOnly = false)
        {
            InitializeComponent();
            _title = title;
            _tableName = tableName;
            _readOnly = readOnly;
            TxtTitle.Text = title;
            TxtTable.Text = readOnly ? "Chế độ xem" : "Quản lý dữ liệu";
            TxtDescription.Text = readOnly ? "Tra cứu thông tin trong danh sách bên dưới." : "Tìm kiếm và chọn một dòng để cập nhật thông tin.";
            DisplayMetadata.Configure(GridData, tableName);
            BtnSua.IsEnabled = BtnXoa.IsEnabled = false;
            BtnThem.Visibility = BtnSua.Visibility = BtnXoa.Visibility = readOnly ? Visibility.Collapsed : Visibility.Visible;
            if (string.Equals(_tableName, "DauSach", StringComparison.OrdinalIgnoreCase))
            {
                PreviewColumn.Width = new GridLength(260);
                BookPreview.Visibility = Visibility.Visible;
                ResetPreview();
            }
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                var dt = _dal.LayDuLieu(_tableName, TxtSearch.Text);
                GridData.ItemsSource = dt.DefaultView;
                TxtStatus.Text = "Hiển thị " + dt.Rows.Count + " kết quả" + (dt.Rows.Count == 500 ? " đầu tiên. Thu hẹp từ khóa để tìm chính xác hơn." : ".");
                EmptyState.Visibility = dt.Rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                if (!_readOnly) BtnSua.Visibility = _dal.LayCot(_tableName).Any(c => !c.IsPrimaryKey && !c.IsIdentity && DisplayMetadata.Editable(c)) ? Visibility.Visible : Visibility.Collapsed;
                ResetPreview();
                if (dt.Rows.Count > 0) GridData.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Lỗi: " + ex.Message;
                MessageBox.Show(ex.Message, "Lỗi tải dữ liệu", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private DataRowView SelectedRow => GridData.SelectedItem as DataRowView;

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.Equals(_tableName, "DauSach", StringComparison.OrdinalIgnoreCase))
                {
                    var bookWindow = new DauSachEditWindow(null) { Owner = Window.GetWindow(this) };
                    if (bookWindow.ShowDialog() == true) LoadData();
                    return;
                }
                var wnd = new EditRecordWindow("Thêm – " + _title, _dal.LayCot(_tableName), null, _tableName, _dal.LayLuaChon(_tableName)) { Owner = Window.GetWindow(this) };
                if (EditRecordWindow.UsesCatalogValidation(_tableName))
                    wnd.SaveAction = values => _dal.Them(_tableName, values);
                if (wnd.ShowDialog() == true)
                {
                    if (wnd.SaveAction == null) _dal.Them(_tableName, wnd.Values);
                    LoadData();
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể thêm", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BtnSua_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedRow == null) { MessageBox.Show("Hãy chọn một dòng cần sửa."); return; }
            try
            {
                if (string.Equals(_tableName, "DauSach", StringComparison.OrdinalIgnoreCase))
                {
                    var id = Convert.ToInt32(SelectedRow["Id"]);
                    var bookWindow = new DauSachEditWindow(_bookBus.Lay(id)) { Owner = Window.GetWindow(this) };
                    if (bookWindow.ShowDialog() == true) LoadData();
                    return;
                }
                var wnd = new EditRecordWindow("Cập nhật – " + _title, _dal.LayCot(_tableName), SelectedRow, _tableName, _dal.LayLuaChon(_tableName)) { Owner = Window.GetWindow(this) };
                if (EditRecordWindow.UsesCatalogValidation(_tableName))
                    wnd.SaveAction = values => _dal.Sua(_tableName, SelectedRow, values);
                if (wnd.ShowDialog() == true)
                {
                    if (wnd.SaveAction == null) _dal.Sua(_tableName, SelectedRow, wnd.Values);
                    LoadData();
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể sửa", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BtnXoa_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedRow == null) { MessageBox.Show("Hãy chọn một dòng cần xóa."); return; }
            if (MessageBox.Show("Bạn muốn xóa mục đang chọn? Nếu mục này đã được sử dụng trong nghiệp vụ, hãy chuyển sang trạng thái ngừng hoạt động.", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                _dal.Xoa(_tableName, SelectedRow);
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Không thể xóa", MessageBoxButton.OK, MessageBoxImage.Error); }
        }


        private void GridData_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            BtnSua.IsEnabled = BtnXoa.IsEnabled = !_readOnly && SelectedRow != null;
            if (!string.Equals(_tableName, "DauSach", StringComparison.OrdinalIgnoreCase) || SelectedRow == null) return;
            TxtBookTitle.Text = Convert.ToString(SelectedRow["TieuDe"]);
            var isbn = SelectedRow.Row.Table.Columns.Contains("ISBN") ? Convert.ToString(SelectedRow["ISBN"]) : "";
            var nam = SelectedRow.Row.Table.Columns.Contains("NamXuatBan") ? Convert.ToString(SelectedRow["NamXuatBan"]) : "";
            TxtBookMeta.Text = "ISBN: " + (string.IsNullOrWhiteSpace(isbn) ? "—" : isbn) + "   •   Năm: " + (string.IsNullOrWhiteSpace(nam) ? "—" : nam);
            TxtBookDesc.Text = SelectedRow.Row.Table.Columns.Contains("MoTa") ? Convert.ToString(SelectedRow["MoTa"]) : "";
            ImgCover.Source = null;
            if (SelectedRow.Row.Table.Columns.Contains("AnhBia"))
            {
                var raw = Convert.ToString(SelectedRow["AnhBia"]);
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    try
                    {
                        var path = Path.IsPathRooted(raw) ? raw : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, raw.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(path))
                        {
                            var bmp = new BitmapImage();
                            bmp.BeginInit(); bmp.CacheOption = BitmapCacheOption.OnLoad; bmp.UriSource = new Uri(path, UriKind.Absolute); bmp.EndInit();
                            ImgCover.Source = bmp;
                        }
                    }
                    catch { }
                }
            }
        }

        private void ResetPreview()
        {
            ImgCover.Source = null;
            TxtBookTitle.Text = "Chọn sách để xem chi tiết";
            TxtBookMeta.Text = "Thông tin xuất bản";
            TxtBookDesc.Text = "Bìa sách và mô tả sẽ xuất hiện tại đây.";
        }

        private void BtnLamMoi_Click(object sender, RoutedEventArgs e) { TxtSearch.Clear(); LoadData(); }
        private void BtnTim_Click(object sender, RoutedEventArgs e) { LoadData(); }
        private void TxtSearch_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) LoadData(); }
    }
}
