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
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Services.Excel;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class NhapSachListView : UserControl, ISachRefresh
    {
        public void RefreshData() { ReloadPreservingState(); }
        private readonly Action<UserControl> _show; private readonly int? _nguoiTaoId; private readonly QuanLySachViewModel _bus = new QuanLySachViewModel(); private TextBox _search; private DatePicker _from, _to; private DataGrid _grid; private int _loadGeneration;
        private readonly PaginationControl _pager = new PaginationControl(); private int _currentPage = 1; private int _pageSize = 20;
        private int? _restoreSelectedId; private double? _restoreVertical, _restoreHorizontal;
        private void OpenImport(NhapSachPopupMode mode, int? id = null)
        { new NhapSachPopupWindow(this,_show,_nguoiTaoId,mode,id).ShowDialog(); }
        private void ReloadPreservingState()
        {
            var selected = _grid.SelectedItem as DataRowView;
            _restoreSelectedId = selected == null ? (int?)null : SachUi.Int(selected,"PhieuNhapId");
            var scroll = SachUi.TimThanhCuon(_grid);
            _restoreVertical = scroll == null ? (double?)null : scroll.VerticalOffset;
            _restoreHorizontal = scroll == null ? (double?)null : scroll.HorizontalOffset;
            Reload(false);
        }
        public NhapSachListView(Action<UserControl> show, int? nguoiTaoId = null) { _show = show; _nguoiTaoId = nguoiTaoId; Build(); Loaded += (s, e) => { if (_grid.ItemsSource == null) Reload(); }; }
        private void Build()
        {
            var add = SachUi.Button("+ Tạo phiếu nhập", true);
            add.Click += (s, e) => OpenImport(NhapSachPopupMode.Create);
            var quick = SachUi.Button("Nhập sách nhanh"); quick.ToolTip = "Nhập nhanh phiếu nhập sách từ file Excel (.xlsx)";
            quick.Click += (s, e) => ImportFromExcel();
            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            actions.Children.Add(quick); actions.Children.Add(add);
            var heading = SachUi.ListHeading("Nhập sách", "Quản lý các phiếu nhập sách vào thư viện.", actions);
            var filters = new WrapPanel(); _search = SachUi.TextBox();
            _search.KeyDown += (s, e) => { if (e.Key == Key.Enter) Reload(true); };
            filters.Children.Add(SachUi.FilterField("Mã phiếu / nhà cung cấp", _search, 310));
            _from = SachUi.DateField("Từ ngày"); _to = SachUi.DateField("Đến ngày");
            filters.Children.Add(SachUi.FilterField("Từ ngày", _from, 155));
            filters.Children.Add(SachUi.FilterField("Đến ngày", _to, 155));
            var buttons = new WrapPanel { Margin = new Thickness(0, 22, 0, 0) };
            var find = SachUi.Button("Tìm kiếm"); find.Click += (s, e) => Reload(true); buttons.Children.Add(find);
            var clear = SachUi.Button("Xóa bộ lọc"); clear.Click += (s, e) => { _search.Clear(); _from.SelectedDate = null; _to.SelectedDate = null; Reload(true); };
            buttons.Children.Add(clear);
            filters.Children.Add(buttons);
            _grid = SachUi.Grid(); SachUi.Col(_grid, "Mã phiếu", "MaPhieuNhap", 180);
            SachUi.Col(_grid, "Ngày nhập", "NgayNhap", 110); SachUi.Col(_grid, "Nhà cung cấp", "NhaCungCap", 200);
            SachUi.Col(_grid, "Số đầu sách", "SoDauSach", 110); SachUi.Col(_grid, "Tổng số lượng", "TongSoLuong", 120);
            SachUi.Col(_grid, "Tổng tiền", "TongTienText", 130); SachUi.Col(_grid, "Người tạo", "NguoiTao", 170);
            SachUi.MenuColumn(_grid,(button,value) => {
                var row=value as DataRowView; if(row==null)return; int id=SachUi.Int(row,"PhieuNhapId");
                SachUi.RecordMenu(button,_bus,"PhieuNhapSach",id,SachUi.Str(row,"MaPhieuNhap"),false,
                    ()=>OpenImport(NhapSachPopupMode.Detail,id),
                    Convert.ToBoolean(row["CoTheChinhSua"]) ? (Action)(()=>OpenImport(NhapSachPopupMode.Edit,id)) : null,RefreshData,
                    ()=>OpenImport(NhapSachPopupMode.CreatedCopies,id));
            });
            _grid.MouseDoubleClick += (s, e) => { if (!SachUi.IsDataRowDoubleClick(_grid, e)) return; var row = _grid.SelectedItem as DataRowView; if (row != null) OpenImport(NhapSachPopupMode.Detail,SachUi.Int(row, "PhieuNhapId")); };
            _pager.PageRequested = page => { _currentPage = page; Reload(false); };
            _pager.PageSizeChanged = size => { _pageSize = size; _currentPage = 1; Reload(false); };
            Content = SachUi.ListLayout(heading, filters, _grid, "Chưa có phiếu nhập phù hợp. Bạn có thể tạo phiếu nhập mới.", "phiếu nhập", _pager);
        }
        private bool _importing;
        private async void ImportFromExcel()
        {
            if (_importing) return;
            var dialog = new OpenFileDialog { Title = "Chọn file Excel (.xlsx) chứa danh sách sách cần nhập", Filter = "Excel (*.xlsx)|*.xlsx", CheckFileExists = true };
            if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
            _importing = true;
            var previousCursor = Mouse.OverrideCursor;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                // Lỗi dữ liệu file được trả về dạng thông báo (không ném ngoại lệ qua Task) để trình gỡ lỗi không dừng giữa chừng.
                string readError = null;
                var rows = await Task.Run(() =>
                {
                    try { return ExcelImportService.ReadNhapSach(dialog.FileName); }
                    catch (InvalidOperationException ex) { readError = ex.Message; return null; }
                });
                if (readError != null) { MessageBox.Show(readError, "Nhập sách nhanh", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                if (rows.Count == 0) { MessageBox.Show("File không có dòng dữ liệu nào để nhập.", "Nhập sách nhanh", MessageBoxButton.OK, MessageBoxImage.Information); return; }

                List<NhapSachImportCheck> checks;
                try { checks = await _bus.KiemTraNhapSachTuExcelAsync(rows); }
                catch (InvalidOperationException ex) { MessageBox.Show(ex.Message, "Nhập sách nhanh", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

                Mouse.OverrideCursor = previousCursor;
                var preview = new NhapSachImportPreviewWindow(checks, valid => _bus.NhapSachTuExcelAsync(valid)) { Owner = Window.GetWindow(this) };
                preview.ShowDialog();
                if (!preview.Saved) return;

                // Đã tạo phiếu: xóa bộ lọc rồi tải lại danh sách, chọn sẵn phiếu mới nhất.
                _search.Clear(); _from.SelectedDate = null; _to.SelectedDate = null;
                if (preview.PhieuIds.Count > 0) _restoreSelectedId = preview.PhieuIds[0];
                Reload(true);
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                MessageBox.Show("Không thể nhập sách từ file Excel. Vui lòng kiểm tra kết nối cơ sở dữ liệu và thử lại.", "Nhập sách nhanh", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally { Mouse.OverrideCursor = previousCursor; _importing = false; }
        }
        private void Reload() { Reload(false); }
        private async void Reload(bool resetPage)
        {
            if (resetPage) _currentPage = 1;
            int generation = ++_loadGeneration;
            try
            {
                if (_from != null && _to != null && _from.SelectedDate.HasValue && _to.SelectedDate.HasValue && _from.SelectedDate.Value.Date > _to.SelectedDate.Value.Date)
                {
                    MessageBox.Show("Từ ngày không được lớn hơn Đến ngày.", "Nhập sách", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var result = await _bus.LayPhieuNhapDanhSachPageAsync(_search == null ? "" : _search.Text, _from == null ? (DateTime?)null : _from.SelectedDate, _to == null ? (DateTime?)null : _to.SelectedDate, _currentPage, _pageSize);
                // Bỏ qua kết quả cũ nếu người dùng đã chuyển bộ lọc hoặc trang trong lúc chờ truy vấn.
                if (generation != _loadGeneration) return;
                var t = result.Items;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                t.Columns.Add("TongTienText", typeof(string)); foreach (DataRow r in t.Rows) r["TongTienText"] = SachUi.Money(r["TongTien"]);
                var bindSw = Stopwatch.StartNew();
                SachUi.SetItems(_grid,t.DefaultView);
                if (_restoreSelectedId.HasValue || _restoreVertical.HasValue)
                {
                    var selectedId = _restoreSelectedId; var y = _restoreVertical; var x = _restoreHorizontal;
                    _restoreSelectedId = null; _restoreVertical = null; _restoreHorizontal = null;
                    _ = Dispatcher.BeginInvoke(new Action(() => {
                        if (selectedId.HasValue)
                            foreach (var item in _grid.Items.OfType<DataRowView>())
                                if (SachUi.Int(item,"PhieuNhapId") == selectedId.Value) { _grid.SelectedItem = item; break; }
                        var scroll = SachUi.TimThanhCuon(_grid);
                        if (scroll != null) { if (y.HasValue) scroll.ScrollToVerticalOffset(y.Value); if (x.HasValue) scroll.ScrollToHorizontalOffset(x.Value); }
                    }), DispatcherPriority.Loaded);
                }
                bindSw.Stop();
                Trace.WriteLine("[Perf] NhapSach bind " + t.Rows.Count + " rows: " + bindSw.ElapsedMilliseconds + " ms");
                ModuleCacheState.Consume("NhapSach");
            }
            catch (Exception ex) { Trace.TraceError(ex.ToString()); MessageBox.Show("Không thể tải phiếu nhập. Vui lòng thử lại.", "Nhập sách", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
    }
}
