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
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class PhieuNhapFormView : UserControl
    {
        private readonly Action<UserControl> _show; private readonly UserControl _back; private readonly int? _nguoiTaoId; private readonly int? _editingId; private readonly QuanLySachViewModel _bus = new QuanLySachViewModel(); private readonly ObservableCollection<NhapSachItem> _items = new ObservableCollection<NhapSachItem>(); private TextBox _code, _note; private ComboBox _supplier; private TextBlock _supplierError; private int? _selectedSupplierId; private bool _supplierLoading; private TextBox _date; private DataGrid _grid; private TextBlock _total; private PhieuNhapDraft _original; private readonly bool _popupHosted; private readonly Action<int,bool> _popupSaved;
        private string _initialSnapshot; private TextBlock _inlineError;
        internal int? EditingId { get { return _editingId; } }
        internal int LineCount { get { return _items.Count; } }
        public PhieuNhapFormView(Action<UserControl> show, UserControl back, int? nguoiTaoId = null, int? editingId = null, bool popupHosted = false, Action<int,bool> popupSaved = null)
        {
            _show = show; _back = back; _nguoiTaoId = nguoiTaoId; _editingId=editingId; _popupHosted=popupHosted; _popupSaved=popupSaved;
            Build();
            if(_editingId.HasValue) LoadEdit();
            else
            {
                RefreshNewImportCode();
                // Ngày nhập chỉ hiển thị; mã phiếu được DAL sinh lại theo ngày SQL Server khi lưu.
            }
            _initialSnapshot = CaptureSnapshot();
        }
        private string CaptureSnapshot()
        {
            // Snapshot the actual FK, not the display text which arrives after the
            // asynchronous lookup. This avoids a false dirty-state on Edit.
            string supplierValue = _selectedSupplierId.HasValue
                ? _selectedSupplierId.Value.ToString(CultureInfo.InvariantCulture)
                : (_supplier.Text ?? string.Empty);
            return string.Join("|",new[] { (_date.Text ?? string.Empty),
                supplierValue, _note.Text ?? "" }) + "|" +
                string.Join(";",_items.OrderBy(x => x.DauSachId).Select(x => x.DauSachId + ":" + x.ChiTietId + ":" +
                    x.SoLuong + ":" + x.DonGia.ToString(CultureInfo.InvariantCulture)));
        }
        public bool ConfirmDiscard()
        {
            if (CaptureSnapshot() == _initialSnapshot) return true;
            return MessageBox.Show("Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn tiếp tục?",
                "Phiếu nhập",MessageBoxButton.YesNo,MessageBoxImage.Question) == MessageBoxResult.Yes;
        }
        private void HideInlineError() { if (_inlineError != null) _inlineError.Visibility = Visibility.Collapsed; }
        private void Build() { var root = new DockPanel { Background = _popupHosted ? Brushes.White : SachUi.Bg, Margin = new Thickness(_popupHosted ? 14 : 24) }; var cancel = SachUi.Button("Hủy"); cancel.Click += (s, e) => TryLeave(); var save = SachUi.Button(_editingId.HasValue?"Lưu thay đổi":"Lưu phiếu nhập", true); save.Click += Save_Click; var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; footer.Children.Add(cancel); footer.Children.Add(save); UIElement footerElement = _popupHosted ? (UIElement)new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = footer } : footer; DockPanel.SetDock(footerElement, Dock.Bottom); root.Children.Add(footerElement); var content = new StackPanel(); if (!_popupHosted) { content.Children.Add(SachUi.BackButton(TryLeave)); content.Children.Add(SachUi.Header(_editingId.HasValue?"Chỉnh sửa phiếu nhập":"Tạo phiếu nhập", _editingId.HasValue?"Dòng có bản sách đã xếp vị trí, phát sinh mượn/trả, khoản phạt, lịch sử trạng thái hoặc không còn Có sẵn sẽ bị khóa chỉnh sửa số lượng/đơn giá.":"Chọn đầu sách, nhập số lượng và đơn giá để tạo các bản sách vào kho.")); }
            _inlineError = new TextBlock { Foreground = Brushes.Firebrick, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12), Visibility = Visibility.Collapsed }; content.Children.Add(_inlineError);
            var g = new Grid(); for (int i = 0; i < 2; i++) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); Add(g, 0, 0, "Mã phiếu nhập", "", out _code); _code.IsReadOnly=true; _code.IsTabStop=false; _code.ToolTip="Mã phiếu nhập được hệ thống tự sinh khi lưu."; _code.Background=new SolidColorBrush(Color.FromRgb(248,250,252)); Add(g, 0, 1, "Ngày nhập", (_editingId.HasValue ? VietNamToday() : LayNgayNhapDuKien()).ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN")), out _date); _date.IsReadOnly = true; _date.IsReadOnlyCaretVisible = false; _date.IsTabStop = false; _date.Height = 44; _date.Background = new SolidColorBrush(Color.FromRgb(248,250,252)); _date.ToolTip = "Ngày nhập do hệ thống tự ghi nhận khi lưu phiếu (giờ Việt Nam)."; AddSupplier(g, 1, 0, "Nhà cung cấp *", out _supplier); Add(g, 1, 1, "Ghi chú", "", out _note); content.Children.Add(SachUi.Card(g));
            var bookBar = new Grid { Margin = new Thickness(0, 2, 0, 10) };
            bookBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bookBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bookBar.Children.Add(new TextBlock { Text = "Danh sách đầu sách", FontSize = 16,
                FontWeight = FontWeights.SemiBold, Foreground = SachUi.Navy,
                VerticalAlignment = VerticalAlignment.Center });
            var add = SachUi.Button("+ Chọn đầu sách", true);
            add.MinWidth = 0; add.Height = 38; add.Padding = new Thickness(14,0,14,0);
            add.Margin = new Thickness(8,0,0,0); add.HorizontalAlignment = HorizontalAlignment.Right;
            add.Click += AddBook_Click; Grid.SetColumn(add,1); bookBar.Children.Add(add);
            content.Children.Add(bookBar); _grid = SachUi.Grid(); SachUi.Col(_grid, "Đầu sách", "TieuDe", 280); SachUi.Col(_grid, "ISBN", "ISBN", 130); SachUi.Col(_grid, "Số lượng", "SoLuong", 90); SachUi.Col(_grid, "Đơn giá", "DonGiaText", 130); SachUi.Col(_grid, "Thành tiền", "ThanhTienText", 140); SachUi.MenuColumn(_grid,(button,row)=>{
                    var menu=SachUi.NewMenu();
                    var property=row == null ? null : row.GetType().GetProperty("DauSachId");
                    int id=property==null?0:Convert.ToInt32(property.GetValue(row,null));
                    var current=_items.FirstOrDefault(x=>x.DauSachId==id);
                    SachUi.AddMenu(menu,"Sửa số lượng / đơn giá",()=>EditImportItem(current));
                    SachUi.AddMenu(menu,"Xóa khỏi phiếu",()=>{if(current!=null&&!current.CoTheSuaSoLuong){MessageBox.Show("Dòng này đã có bản sách phát sinh sử dụng nên không thể xóa.","Phiếu nhập",MessageBoxButton.OK,MessageBoxImage.Warning);return;}if(SachUi.Confirm(this,"Xóa khỏi phiếu","Bỏ đầu sách này khỏi phiếu đang soạn?","Xóa",true))RemoveItem_Click(button,new RoutedEventArgs());},true);
                    SachUi.OpenMenu(button,menu);
                });
                _grid.ItemsSource = _items;
                var tableCard = SachUi.Card(_grid); content.Children.Add(tableCard); _total = new TextBlock { Text = "Tổng tiền: 0 đ", FontSize = 17, FontWeight = FontWeights.Bold, Foreground = SachUi.Navy, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 15) }; if (_popupHosted) { _total.VerticalAlignment = VerticalAlignment.Center; _total.Margin = new Thickness(0,0,18,0); footer.Children.Insert(0,_total); footer.Margin = new Thickness(0,12,0,0); } else content.Children.Add(_total);
            if (_popupHosted)
            {
                // Form fields occupy an AUTO row, the DataGrid a genuine STAR
                // viewport, and the fixed footer its own AUTO row.
                root.Children.Remove(footerElement);
                content.Children.Remove(tableCard);
                var formLayout = new Grid { Margin = new Thickness(8), Background = Brushes.White };
                formLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                formLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                formLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var fields = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
                Grid.SetRow(fields,0); formLayout.Children.Add(fields);
                // Do not give the header form a scrolling viewport that hides the book toolbar.
                // Grid allocates remaining height to the DataGrid (its own scrollbar).
                // Two compact information rows and the book toolbar fit without an outer
                // scrollbar at 1366x768. For exceptional validation/compact screens,
                // only the header fields scroll while DataGrid keeps its own viewport.
                fields.MaxHeight = 340;
                fields.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                _grid.MinHeight = 0;
                _grid.VerticalAlignment = VerticalAlignment.Stretch;
                _grid.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                Grid.SetRow(tableCard,1); formLayout.Children.Add(tableCard);
                Grid.SetRow(footerElement,2); formLayout.Children.Add(footerElement);
                Content = formLayout;
            }
            else
            {
                root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = content });
                Content = root;
            }
            _supplier.KeyUp += (s,e) => { if (e.Key != Key.Up && e.Key != Key.Down && e.Key != Key.Enter && e.Key != Key.Escape && e.Key != Key.Tab && _supplier.IsKeyboardFocusWithin) FilterSupplierSuggestions(); HideInlineError(); };
            _supplier.SelectionChanged += (s,e) => {
                if (!_supplierLoading)
                {
                    var item = _supplier.SelectedItem as NhaCungCap;
                    if (item != null)
                    {
                        _selectedSupplierId = item.Id;
                        // Restore full collection *after* selection settles, without losing ID.
                        Dispatcher.BeginInvoke(new Action(() => ChooseSupplier(item.Id)),
                            System.Windows.Threading.DispatcherPriority.Background);
                    }
                }
                HideInlineError();
            };
            bool supplierInitialized = false;
            Loaded += async (s,e) => {
                if (supplierInitialized) return;
                supplierInitialized = true;
                await LoadSupplierSuggestionsAsync();
                var input = _supplier.Template?.FindName("PART_EditableTextBox",_supplier) as TextBox;
                if (input != null) input.TextChanged += (sender,args) => {
                    if (!_supplierLoading && _supplier.IsKeyboardFocusWithin)
                    {
                        var chosen = _supplier.SelectedItem as NhaCungCap;
                        if (chosen == null || !string.Equals(chosen.TenNhaCungCap,input.Text,StringComparison.Ordinal))
                            _selectedSupplierId = null;
                    }
                };
            }; _note.TextChanged += (s,e) => HideInlineError();  }
        private void TryLeave()
        {
            if (!ConfirmDiscard()) return;
            if (_popupHosted && _editingId.HasValue)
                _show(new PhieuNhapDetailView(_editingId.Value,_show,_back,true));
            else _show(_back);
        }
        private void AddBook_Click(object sender, RoutedEventArgs e)
        {
            var w = new ChonDauSachWindow(_items.Select(x => x.DauSachId)) { Owner = Window.GetWindow(this) };
            if (w.ShowDialog() != true || w.SelectedItems.Count == 0) return;
            foreach (var item in w.SelectedItems) if (!_items.Any(x => x.DauSachId == item.DauSachId)) _items.Add(item);
            RefreshItems();
        }
        private void RemoveItem_Click(object sender, RoutedEventArgs e) { var b = sender as Button; var row = b == null ? null : b.DataContext; var idProperty = row == null ? null : row.GetType().GetProperty("DauSachId"); var id = idProperty == null ? 0 : Convert.ToInt32(idProperty.GetValue(row, null)); var item = _items.FirstOrDefault(x => x.DauSachId == id); if (item != null) { _items.Remove(item); RefreshItems(); } }
        private void RefreshItems() { HideInlineError(); foreach (var c in _grid.Columns.OfType<DataGridTextColumn>().Where(x => x.Header.ToString() == "Đơn giá" || x.Header.ToString() == "Thành tiền").ToList()) { } _grid.ItemsSource = null; var rows = _items.Select(x => new { x.ChiTietId, x.DauSachId, x.TieuDe, x.ISBN, x.SoLuong, x.SoBanDaPhatSinhSuDung, DonGiaText = SachUi.Money(x.DonGia), ThanhTienText = SachUi.Money(x.ThanhTien) }).ToList(); _grid.ItemsSource = rows; _total.Text = "Tổng tiền: " + SachUi.Money(_items.Sum(x => x.ThanhTien));
        }
        private bool _savingReceipt, _savedReceipt;
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if(_savingReceipt||_savedReceipt)return;
            _savingReceipt=true;
            var button=sender as Button;
            if(button!=null)button.IsEnabled=false;
            try
            {
            // Cập nhật ngày hiển thị ngay trước khi gửi; DAL vẫn quyết định ngày thực tế theo SQL Server.
            DateTime ngayNhapDuKien = _editingId.HasValue ? _original.NgayNhap : LayNgayNhapDuKien();
            if (!_editingId.HasValue) _date.Text = ngayNhapDuKien.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"));
            var draft = new PhieuNhapDraft { OriginalSnapshot=_original==null?null:_original.OriginalSnapshot,Id=_editingId,NguoiTaoId = _original!=null?_original.NguoiTaoId:_nguoiTaoId,
                MaPhieuNhap = _editingId.HasValue?_code.Text:null, NgayNhap = ngayNhapDuKien,
                NhaCungCapId = SelectedSupplierId(), NhaCungCap = _supplier.Text,
                GhiChu = _note.Text, ChiTiet = _items.ToList() };
            if (!draft.NhaCungCapId.HasValue || draft.NhaCungCapId.Value <= 0)
            {
                _supplierError.Text = "Vui lòng chọn nhà cung cấp.";
                _supplierError.Visibility = Visibility.Visible;
                _supplier.Focus();
                return;
            }
            var result = _editingId.HasValue?_bus.CapNhatPhieuNhap(draft):_bus.TaoPhieuNhap(draft);
            if(result.Success)_savedReceipt=true;
            if (!result.Success && _popupHosted)
            { _inlineError.Text = result.Message; _inlineError.Visibility = Visibility.Visible; return; }
            MessageBox.Show(result.Message, "Nhập sách", MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (result.Success)
            {
                if (_popupSaved != null) _popupSaved(Convert.ToInt32(result.Code), !_editingId.HasValue);
                else _show(new PhieuNhapDetailView(Convert.ToInt32(result.Code), _show, _back));
            }
            else if (!_editingId.HasValue) RefreshNewImportCode();
            }
            catch(Exception ex)
            { MessageBox.Show(ex.Message,"Nhập sách",MessageBoxButton.OK,MessageBoxImage.Warning); }
            finally
            { _savingReceipt=false;if(button!=null)button.IsEnabled=!_savedReceipt; }
        }
        private DateTime LayNgayNhapDuKien()
        {
            // Đọc ngày theo SQL Server cho UI; không dùng giá trị preview để quyết định ngày lưu.
            try { return _bus.LayNgayNhapHienTai(); }
            catch (Exception ex)
            {
                Trace.TraceError("Không thể đọc ngày nhập dự kiến từ SQL Server: " + ex);
                return VietNamToday(); // Chỉ dự phòng cho hiển thị; DAL vẫn chốt ngày SQL khi tạo.
            }
        }
        private static DateTime VietNamToday()
        {
            // Việt Nam dùng UTC+07:00 quanh năm; đây chỉ là giá trị HIỂN THỊ trước khi lưu.
            return DateTime.UtcNow.AddHours(7).Date;
        }
        private void RefreshNewImportCode()
        {
            if(_editingId.HasValue||_code==null)return;
            try
            {
                int year = LayNgayNhapDuKien().Year;
                _code.Text=_bus.LayMaPhieuNhapTiepTheo(year);
            }
            catch(Exception ex)
            {
                Trace.TraceError("Không thể lấy mã phiếu nhập preview: "+ex);
                _code.Text="Tự sinh khi lưu";
            }
        }
        private void LoadEdit(){
            if(!_bus.CoTheChinhSuaPhieuNhap(_editingId.Value)) {
                MessageBox.Show("Phiếu nhập đã hết thời hạn chỉnh sửa hoặc chưa có giờ tạo chính xác.","Nhập sách",MessageBoxButton.OK,MessageBoxImage.Warning);
                _show(_back);return;
            }
            _original=_bus.LayPhieuNhapDraft(_editingId.Value);if(_original==null){MessageBox.Show("Không tìm thấy phiếu nhập.","Nhập sách",MessageBoxButton.OK,MessageBoxImage.Warning);_show(_back);return;}_code.Text=_original.MaPhieuNhap;_code.IsReadOnly=true;_date.Text=_original.NgayNhap.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN")); _selectedSupplierId=_original.NhaCungCapId; _note.Text=_original.GhiChu??string.Empty;_items.Clear();foreach(var x in _original.ChiTiet)_items.Add(new NhapSachItem{ChiTietId=x.ChiTietId,DauSachId=x.DauSachId,TieuDe=x.TieuDe,ISBN=x.ISBN,SoLuong=x.SoLuong,DonGia=x.DonGia,SoBanDaPhatSinhSuDung=x.SoBanDaPhatSinhSuDung});RefreshItems();}
        private void EditImportItem(NhapSachItem item){if(item==null)return;if(!item.CoTheSuaSoLuong){MessageBox.Show("Dòng này có bản đã xếp vị trí, mượn/trả, khoản phạt hoặc lịch sử trạng thái; không thể sửa số lượng/đơn giá.","Phiếu nhập",MessageBoxButton.OK,MessageBoxImage.Warning);return;}var q=new QuickAddWindow("Sửa dòng phiếu nhập","Số lượng","Đơn giá"){Owner=Window.GetWindow(this)};q.SetValue("Số lượng",item.SoLuong.ToString(CultureInfo.InvariantCulture));q.SetValue("Đơn giá",item.DonGia.ToString(CultureInfo.InvariantCulture));if(q.ShowDialog()!=true)return;int qty;decimal price;if(!int.TryParse(q.Values["Số lượng"],out qty)||qty<=0||!decimal.TryParse(q.Values["Đơn giá"],NumberStyles.Number,CultureInfo.InvariantCulture,out price)||price<0){MessageBox.Show("Số lượng hoặc đơn giá không hợp lệ.","Phiếu nhập",MessageBoxButton.OK,MessageBoxImage.Warning);return;}item.SoLuong=qty;item.DonGia=price;RefreshItems();}
        private List<NhaCungCap> _supplierSuggestions = new List<NhaCungCap>();
        private int _supplierLookupVersion;
        private int? SelectedSupplierId()
        {
            // A selected ID is authoritative. An uncommitted search string is never saved.
            return _selectedSupplierId;
        }
        private void ChooseSupplier(int? id)
        {
            _supplierLoading = true;
            try
            {
                _selectedSupplierId = id;
                var item = id.HasValue ? _supplierSuggestions.FirstOrDefault(n=>n.Id==id.Value) : null;
                _supplier.ItemsSource = _supplierSuggestions;
                _supplier.SelectedValue = item == null ? (object)null : item.Id;
                if (_supplierError != null) _supplierError.Visibility = Visibility.Collapsed;
            }
            finally { _supplierLoading = false; }
        }
        private async Task LoadSupplierSuggestionsAsync(int? selectedId = null)
        {
            var version = ++_supplierLookupVersion;
            try
            {
                var data=await _bus.LayNhaCungCapAsync();
                // Kết quả lúc mở form không được ghi đè nhà cung cấp vừa thêm nhanh.
                if (version != _supplierLookupVersion) return;
                var all=data.Rows.Cast<DataRow>().Select(r=>new NhaCungCap {
                    Id=Convert.ToInt32(r["Id"]),MaNhaCungCap=Convert.ToString(r["MaNhaCungCap"]),
                    TenNhaCungCap=Convert.ToString(r["TenNhaCungCap"]),
                    SoDienThoai=r["SoDienThoai"]==DBNull.Value?null:Convert.ToString(r["SoDienThoai"]),
                    TrangThai=Convert.ToBoolean(r["TrangThai"])
                }).ToList();
                // A disabled historical supplier must remain visible only on its own receipt.
                _supplierSuggestions=all.Where(n=>n.TrangThai || (_original!=null&&_original.NhaCungCapId==n.Id)).ToList();
                int? id=selectedId??_selectedSupplierId??_original?.NhaCungCapId;
                ChooseSupplier(id);
            }
            catch(Exception ex) {Trace.TraceError("Supplier master lookup: "+ex);}
        }
        private void FilterSupplierSuggestions(bool open = true)
        {
            if (_supplier == null || _supplierLoading) return;
            string input = _supplier.Text ?? string.Empty;
            // Only after editing the text manually do we clear the old selection.
            _selectedSupplierId = null;
            var matches = _supplierSuggestions.Where(n=>
                n.TenNhaCungCap.IndexOf(input,StringComparison.OrdinalIgnoreCase)>=0 ||
                n.MaNhaCungCap.IndexOf(input,StringComparison.OrdinalIgnoreCase)>=0 ||
                (n.SoDienThoai??string.Empty).IndexOf(input,StringComparison.OrdinalIgnoreCase)>=0).Take(8).ToList();
            _supplierLoading = true;
            try
            {
                var editor=_supplier.Template?.FindName("PART_EditableTextBox",_supplier) as TextBox;
                int caret=editor==null?0:editor.CaretIndex;
                _supplier.ItemsSource=matches;
                _supplier.Text=input;
                if(editor!=null)editor.CaretIndex=Math.Min(caret,editor.Text.Length);
            }
            finally { _supplierLoading=false; }
            if(open)_supplier.IsDropDownOpen=matches.Count>0;
        }
        private void AddSupplier(Grid g, int row, int col, string label, out ComboBox combo)
        {
            combo = new ComboBox { Style = Application.Current.FindResource("AcademicSearchableComboBoxStyle") as Style,
                Tag = "Chọn hoặc tìm nhà cung cấp...", Height=44,IsEditable=true,IsTextSearchEnabled=false,
                StaysOpenOnEdit=true,MaxDropDownHeight=240,
                DisplayMemberPath="TenNhaCungCap",SelectedValuePath="Id",
                VerticalContentAlignment=VerticalAlignment.Center };
            TextSearch.SetTextPath(combo, "TenNhaCungCap");
            var outer=new StackPanel {Margin=new Thickness(col==0?0:10,0,10,8)};
            var bar=new DockPanel {Margin=new Thickness(0,0,0,5)};
            var quick=SachUi.Button("+ Nhà cung cấp mới");
            quick.FontSize=11;quick.MinWidth=0;quick.Height=28;
            quick.Padding=new Thickness(8,1,8,1);quick.Margin=new Thickness(0);
            quick.Click+=async (sender,args)=>
            {
                int added=SupplierEditor.Open(this,_bus,new NhaCungCap());
                if(added>0)await LoadSupplierSuggestionsAsync(added);
            };
            DockPanel.SetDock(quick,Dock.Right);bar.Children.Add(quick);
            bar.Children.Add(SachUi.Label(label));outer.Children.Add(bar);
            outer.Children.Add(combo);
            _supplierError = new TextBlock { Foreground = Brushes.Firebrick, FontSize = 12,
                Text = "Vui lòng chọn nhà cung cấp.", Margin = new Thickness(0,4,0,0),
                Visibility = Visibility.Collapsed };
            outer.Children.Add(_supplierError);
            Grid.SetRow(outer,row);Grid.SetColumn(outer,col);g.Children.Add(outer);
        }
        private static void Add(Grid g, int r, int c, string label, string value, out TextBox box) { box = SachUi.TextBox(value); var p = new StackPanel { Margin = new Thickness(c == 0 ? 0 : 10, 0, 10, 12) }; p.Children.Add(SachUi.Label(label)); p.Children.Add(box); Grid.SetRow(p, r); Grid.SetColumn(p, c); g.Children.Add(p); }
        private static void Add(Grid g, int r, int c, string label, DatePicker picker, out DatePicker result) { result = picker; var p = new StackPanel { Margin = new Thickness(c == 0 ? 0 : 10, 0, 10, 12) }; p.Children.Add(SachUi.Label(label)); p.Children.Add(picker); Grid.SetRow(p, r); Grid.SetColumn(p, c); g.Children.Add(p); }
    }
}
