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
    public class PhieuNhapDetailView : UserControl
    {
        private readonly int _id; private readonly Action<UserControl> _show; private readonly UserControl _back; private readonly bool _popupHosted; private readonly Action<int> _showBook; private readonly Action _showUnplaced; private readonly QuanLySachViewModel _bus = new QuanLySachViewModel(); private StackPanel _body; private Grid _popupDetailGrid;
        internal int ImportId { get { return _id; } }
        internal string ImportCode { get; private set; }
        internal int LineCount { get; private set; }
        public PhieuNhapDetailView(int id, Action<UserControl> show, UserControl back, bool popupHosted = false, Action<int> showBook = null, Action showUnplaced = null) { _showUnplaced = showUnplaced; _id = id; _show = show; _back = back; _popupHosted = popupHosted; _showBook = showBook; Build(); LoadData(); }
        private void Build()
        {
            _body = new StackPanel();
            if (!_popupHosted) { Content = SachUi.DetailRoot(_body); return; }
            // The table is in a STAR row, not in a ScrollViewer/StackPanel.
            // WPF can now measure its viewport and keep its own header visible.
            _popupDetailGrid = new Grid { Background = Brushes.White, Margin = new Thickness(16,12,16,12) };
            _popupDetailGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _popupDetailGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _popupDetailGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Content = _popupDetailGrid;
        }
        private void FinishHostedLayout()
        {
            if (!_popupHosted || _popupDetailGrid == null) return;
            if (_body.Children.Count < 4)
            {
                _popupDetailGrid.Children.Add(_body);
                return;
            }
            // Information and placement progress share one compact row; neither
            // steals the DataGrid's scrollable height at 1366x768.
            var overview = new Grid { Margin = new Thickness(0,0,0,10) };
            overview.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
            overview.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            var info = (UIElement)_body.Children[0];
            var progress = (UIElement)_body.Children[1];
            var lines = (UIElement)_body.Children[2];
            var total = (UIElement)_body.Children[3];
            _body.Children.Clear();
            var infoCard = info as FrameworkElement;
            if (infoCard != null) infoCard.Margin = new Thickness(0,0,10,0);
            Grid.SetColumn(progress,1);
            overview.Children.Add(info); overview.Children.Add(progress);
            // On narrow desktops stack the two cards; keep their scroll area
            // bounded so the DataGrid never collapses to zero height.
            var topScroll = new ScrollViewer { Content = overview,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = 220 };
            Action adjust = () =>
            {
                bool narrow = _popupDetailGrid.ActualWidth < 800;
                overview.RowDefinitions.Clear();
                if (narrow)
                {
                    overview.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    overview.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }
                Grid.SetColumn(progress,narrow ? 0 : 1);
                Grid.SetRow(progress,narrow ? 1 : 0);
                Grid.SetColumnSpan(info,narrow ? 2 : 1);
                Grid.SetColumnSpan(progress,narrow ? 2 : 1);
                if (infoCard != null) infoCard.Margin = narrow ? new Thickness(0,0,0,8) : new Thickness(0,0,10,0);
                topScroll.MaxHeight = Math.Max(105, Math.Min(narrow ? 250 : 220,
                    _popupDetailGrid.ActualHeight * .45));
            };
            _popupDetailGrid.SizeChanged += (sender,args) => adjust();
            Grid.SetRow(topScroll,0); _popupDetailGrid.Children.Add(topScroll);
            var table = lines as FrameworkElement;
            if (table != null) { table.MinHeight = 0; table.VerticalAlignment = VerticalAlignment.Stretch; }
            Grid.SetRow(lines,1); _popupDetailGrid.Children.Add(lines);
            Grid.SetRow(total,2); _popupDetailGrid.Children.Add(total);
        }
        private void LoadData() { try { var t = _bus.LayPhieuNhapChiTiet(_id);
                LineCount = t.Rows.Cast<DataRow>().Count(detailRow => detailRow["ChiTietId"] != DBNull.Value); if (t.Rows.Count == 0) { _body.Children.Add(new TextBlock { Text = "Không tìm thấy phiếu nhập.", Foreground = SachUi.Muted }); FinishHostedLayout(); return; } var r = t.Rows[0]; ImportCode = SachUi.Str(r,"MaPhieuNhap"); bool canEdit=Convert.ToBoolean(r["CoTheChinhSua"]);
                var edit=canEdit ? SachUi.Button("Chỉnh sửa phiếu nhập",true) : null;
                if(edit!=null) edit.Click+=(s,e)=>{
                    if(!_bus.CoTheChinhSuaPhieuNhap(_id)) { MessageBox.Show("Phiếu đã hết hạn chỉnh sửa.","Nhập sách");return; }
                    _show(new PhieuNhapFormView(_show,_back,null,_id));
                };
                if (!_popupHosted) _body.Children.Add(edit==null
                    ? SachUi.DetailHeader("Chi tiết phiếu nhập", "Nhập sách > " + SachUi.Str(r, "MaPhieuNhap"), "Chỉ xem – đã hết hạn chỉnh sửa hoặc phiếu cũ không có giờ tạo.",()=>SachUi.ReturnTo(_back,_show))
                    : SachUi.DetailHeader("Chi tiết phiếu nhập", "Nhập sách > " + SachUi.Str(r, "MaPhieuNhap"), "Chi tiết phiếu và các đầu sách đã nhập.",()=>SachUi.ReturnTo(_back,_show),edit)); var header = new Grid();
                header.ColumnDefinitions.Add(new ColumnDefinition()); header.ColumnDefinitions.Add(new ColumnDefinition());
                header.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                header.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var importDate = Line("Ngày nhập", (r["NgayNhap"] == DBNull.Value ? "—" : Convert.ToDateTime(r["NgayNhap"]).ToString("dd/MM/yyyy")));
                var supplier = Line("Nhà cung cấp", SachUi.Str(r, "NhaCungCap"));
                var creator = Line("Người tạo", SachUi.Str(r, "NguoiTao"));
                var note = Line("Ghi chú", SachUi.Str(r, "GhiChu"));
                Grid.SetRow(supplier,0); Grid.SetColumn(supplier,1);
                Grid.SetRow(creator,1); Grid.SetColumn(creator,0);
                Grid.SetRow(note,1); Grid.SetColumn(note,1);
                header.Children.Add(importDate); header.Children.Add(supplier);
                int editHours = _bus.SoGioChinhSuaPhieuNhap;
                string editDeadline = "Thời gian cho phép chỉnh sửa phiếu nhập: " +
                    (editHours % 24 == 0 ? (editHours / 24) + " ngày" : editHours + " giờ") +
                    " kể từ thời điểm tạo.";
                header.Children.Add(creator); header.Children.Add(note);
                // Keep the compact two-column information card in the first slot.
                // FinishHostedLayout relies on the four top-level slots being:
                // receipt information, placement progress, detail table, total.
                header.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var editInfo = new TextBlock { Text = editDeadline, FontSize = 12,
                    Foreground = SachUi.Muted, TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 10, 0, 0) };
                Grid.SetRow(editInfo, 2);
                Grid.SetColumnSpan(editInfo, 2);
                header.Children.Add(editInfo);
                _body.Children.Add(SachUi.Card(header));
                // Tổng hợp theo BẢN SÁCH thực tế, không theo số dòng đầu sách.
                var placement = _bus.LayTienDoXepViTriPhieuNhap(_id);
                int totalCopies = placement.Rows.Count;
                int placedCopies = placement.Rows.Cast<DataRow>().Count(copy => Convert.ToBoolean(copy["DaXep"]));
                int pendingCopies = totalCopies - placedCopies;
                var placementBox = new StackPanel();
                placementBox.Children.Add(new TextBlock { Text = "TÌNH TRẠNG XẾP VỊ TRÍ",
                    FontWeight = FontWeights.Bold, FontSize = 13.5, Foreground = SachUi.Blue,
                    Margin = new Thickness(0,0,0,8) });
                var summaryRow = new DockPanel { LastChildFill = true };
                var progressText = new TextBlock {
                    Text = totalCopies == 0 ? "Chưa có bản sách để thống kê"
                         : string.Format("{0} / {1} bản đã xếp", placedCopies,totalCopies),
                    FontWeight = FontWeights.SemiBold, Foreground = SachUi.Navy,
                    VerticalAlignment = VerticalAlignment.Center };
                if (totalCopies > 0) {
                    var badge = NhapSachPopupLayout.PlacementBadge(pendingCopies == 0 ? "Đã xếp đủ"
                        : placedCopies == 0 ? "Chưa xếp" : "Chưa xếp đủ", pendingCopies == 0);
                    badge.Margin = new Thickness(10,0,0,0);
                    DockPanel.SetDock(badge,Dock.Right); summaryRow.Children.Add(badge);
                }
                summaryRow.Children.Add(progressText); placementBox.Children.Add(summaryRow);
                var pendingBar = new DockPanel { LastChildFill = true, Margin = new Thickness(0,3,0,0) };
                if (pendingCopies > 0 && _showUnplaced != null) {
                    var assign = SachUi.Button("Xếp ngay →", true);
                    assign.Height = 34; assign.MinWidth = 100; assign.Margin = new Thickness(12,0,0,0);
                    assign.Click += (sender,args) => _showUnplaced();
                    DockPanel.SetDock(assign,Dock.Right); pendingBar.Children.Add(assign);
                }
                pendingBar.Children.Add(SachUi.MutedText(totalCopies == 0 ? "Không có dữ liệu xếp vị trí."
                    : pendingCopies == 0 ? "Tất cả bản sách đã được xếp vào vị trí hợp lệ."
                    : "Còn " + pendingCopies + " bản sách chưa có vị trí hợp lệ."));
                placementBox.Children.Add(pendingBar);
                _body.Children.Add(SachUi.Card(placementBox));
                var perLine = placement.Rows.Cast<DataRow>().GroupBy(copy => Convert.ToInt32(copy["ChiTietId"]))
                    .ToDictionary(group => group.Key, group => new {
                        Total = group.Count(), Placed = group.Count(copy => Convert.ToBoolean(copy["DaXep"])) });
                var grid = SachUi.Grid(); SachUi.Col(grid, "Đầu sách", "TieuDe", 250); SachUi.Col(grid, "Số lượng", "SoLuong", 100); SachUi.Col(grid, "Đơn giá", "DonGiaText", 130); SachUi.Col(grid, "Thành tiền", "ThanhTienText", 130);
                NhapSachPopupLayout.PlacementColumn(grid, "Xếp vị trí", "TienDoXep", "TienDoHoanTat", 145);
                var dt = t.Copy(); dt.Columns.Add("TienDoXep", typeof(string));
                dt.Columns.Add("TienDoHoanTat", typeof(bool)); dt.Columns.Add("DonGiaText", typeof(string)); dt.Columns.Add("ThanhTienText", typeof(string)); foreach (DataRow x in dt.Rows) { x["DonGiaText"] = SachUi.Money(x["DonGia"]); x["ThanhTienText"] = SachUi.Money(x["ThanhTien"]);
                    if (x["ChiTietId"] != DBNull.Value) {
                        int lineId = Convert.ToInt32(x["ChiTietId"]);
                        var count = perLine.ContainsKey(lineId) ? perLine[lineId] : null;
                        int total = count == null ? 0 : count.Total;
                        int done = count == null ? 0 : count.Placed;
                        x["TienDoXep"] = total == 0 ? "Chưa có bản" : done + "/" + total + " đã xếp";
                        x["TienDoHoanTat"] = total > 0 && done == total;
                    }
                } SachUi.MenuColumn(grid,(button,value)=>{var row=value as DataRowView;if(row==null||SachUi.Int(row,"DauSachId")==0)return;var menu=SachUi.NewMenu();SachUi.AddMenu(menu,"Xem chi tiết đầu sách",()=>{ int bookId = SachUi.Int(row,"DauSachId"); if (_showBook != null) _showBook(bookId); else _show(new DauSachDetailView(bookId,_show,this)); });SachUi.OpenMenu(button,menu);});
                grid.MouseDoubleClick+=(s,e)=>{if(!SachUi.IsDataRowDoubleClick(grid,e))return;var row=grid.SelectedItem as DataRowView;if(row!=null&&SachUi.Int(row,"DauSachId")>0) { int bookId = SachUi.Int(row,"DauSachId"); if (_showBook != null) _showBook(bookId); else _show(new DauSachDetailView(bookId,_show,this)); }};
                dt.DefaultView.RowFilter="ChiTietId IS NOT NULL"; grid.ItemsSource = dt.DefaultView;
                grid.MinHeight = 0; grid.VerticalAlignment = VerticalAlignment.Stretch;
                grid.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                _body.Children.Add(SachUi.Card(grid));
                _body.Children.Add(Line("Tổng tiền", SachUi.Money(r["TongTien"])));
 } catch (Exception ex) { _body.Children.Add(new TextBlock { Text = "Không thể tải chi tiết phiếu nhập: " + ex.Message, Foreground = Brushes.DarkRed }); }
            FinishHostedLayout();
        }
        private static StackPanel Line(string l, string v) { var p = new StackPanel { Margin = new Thickness(0,8,0,0) }; p.Children.Add(new TextBlock { Text = l, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = SachUi.Muted }); p.Children.Add(DetailUi.SelectableValue(v)); return p; }
    }
}
