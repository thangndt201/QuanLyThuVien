using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.MuonTra;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.MuonTra
{
    public partial class MuonSachView : UserControl
    {
        private readonly MuonSachViewModel _vm = new MuonSachViewModel();
        private readonly Action<UserControl> _navigate; private readonly int _userId; private readonly int? _openDocGiaId;
        private List<ThongTinMuonCuaDocGia> _readers = new List<ThongTinMuonCuaDocGia>();
        private List<BanSachTraCuu> _books = new List<BanSachTraCuu>();
        private readonly ObservableCollection<DongPhieuMuonMoi> _draft = new ObservableCollection<DongPhieuMuonMoi>();
        private bool _initialized;
        private int _loanLoadVersion;
        private bool _embedded;
        public Action RequestOpenCreate { get; set; }
        private readonly PaginationControl _loanPager = PaginationControl.WithoutPageSize();
        private readonly DispatcherTimer _loanSearchTimer;
        private readonly SearchSuggestionPopup _loanSuggestions;
        private bool _showLoanSuggestions;
        private int _loanCurrentPage = 1;
        private int _loanPageSize = 20;
        private bool _loadingLoanFilters;
        private string _lastReceipt;
        private int? _selectedLoanId;
        private List<ThongTinGiaHan> _renewalCache;
        private bool _canReturnAction;
        private bool _canRenewAction;
        private bool _canEditAction;
        public Action<int,int> RequestReturn { get; set; }
        public Action<int,int> RequestRenew { get; set; }
        public Action DataChanged { get; set; }
        private Action _dialogBorrowCompleted;
        private bool _borrowSubmitting;
        private bool _borrowCompleted;
        private Action<int, string> _dialogSummaryChanged;
        public void ConfigureDialogCreate(Action completed, Action<int, string> summaryChanged)
        {
            _dialogBorrowCompleted = completed;
            _dialogSummaryChanged = summaryChanged;
            BtnCreateConfirm.Visibility = Visibility.Collapsed;
            CreateInlineFooter.Visibility = Visibility.Collapsed;
            CreatePage.Padding = new Thickness(20, 18, 20, 12);
            CreatePage.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            CirculationUi.MatchSearchPopupToField(CboReader, 300);
            CirculationUi.MatchSearchPopupToField(CboBook, 300);
            UpdateDraftSummary();
        }
        public void ConfirmDialogBorrow() { BtnConfirmBorrow_Click(this, new RoutedEventArgs()); }
        public void FocusCreateReader() { CboReader.Focus(); }
        public bool CloseCreateSearchDropdown()
        {
            if (CboBook.IsDropDownOpen) { CboBook.IsDropDownOpen = false; return true; }
            if (CboReader.IsDropDownOpen) { CboReader.IsDropDownOpen = false; return true; }
            return false;
        }
        // The workspace now passes the loan ID, not a detail-line ID.
        public void ShowDetailForLoan(int loanId)
        {
            var rows = GridLoans.ItemsSource as DataView;
            var row = rows == null ? null : rows.Cast<DataRowView>()
                .FirstOrDefault(item => Convert.ToInt32(item["PhieuMuonId"]) == loanId);
            if (row != null) ShowLoanDetail(row);
        }

        public void ConfigureWorkspaceActions(bool canReturn, bool canRenew, bool canEdit,
            Action<int,int> onReturn, Action<int,int> onRenew, Action onDataChanged)
        {
            _canReturnAction = canReturn;
            _canRenewAction = canRenew;
            _canEditAction = canEdit;
            RequestReturn = onReturn;
            RequestRenew = onRenew;
            DataChanged = onDataChanged;
        }
        private ThongTinMuonCuaDocGia SelectedReader { get { return CboReader.SelectedItem as ThongTinMuonCuaDocGia; } }

        public MuonSachView() : this(null, 0, null) { }
        public MuonSachView(Action<UserControl> navigate, int userId, int? openDocGiaId=null)
        {
            _navigate=navigate;_userId=userId;_openDocGiaId=openDocGiaId;InitializeComponent(); GridDraft.ItemsSource = _draft;
            LoanPaginationHost.Content = _loanPager;
            _loanPager.PageRequested = page => { _loanCurrentPage = page; LoadLoans(false); };
            _loanPager.PageSizeChanged = size => { _loanPageSize = size; _loanCurrentPage = 1; LoadLoans(false); };
            _loanSuggestions = new SearchSuggestionPopup(TxtLoanSearch, ApplyLoanSuggestion);
            _loanSearchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(270) };
            _loanSearchTimer.Tick += delegate { _loanSearchTimer.Stop(); if (!_loadingLoanFilters) LoadLoans(true); };
            Loaded += delegate
            {
                bool openReaderForm = !_initialized && _openDocGiaId.HasValue;
                _initialized = true;
                if (openReaderForm) ShowCreate();
                else if (CreatePage.Visibility == Visibility.Visible) LoadCreateLookups();
                else if (ListPage.Visibility == Visibility.Visible) RefreshLoans();
            };
            Unloaded += delegate
            {
                _loanSearchTimer.Stop();
                _loanSuggestions.Hide();
                ++_loanLoadVersion;
            };
        }

        private void LoadCreateLookups()
        {
            try
            {
                _readers=_vm.LayDocGia();CboReader.ItemsSource=_readers;
                _books=_vm.LayBanSach();RefreshBookChoices();
                CirculationUi.EnableContainsSearch(CboReader,x=>{var r=x as ThongTinMuonCuaDocGia;return r==null?"":r.SoThe+" "+r.MaDocGia+" "+r.HoTen+" "+r.SoDienThoai;});
                CirculationUi.EnableContainsSearch(CboBook,x=>{var b=x as BanSachTraCuu;return b==null?"":b.TieuDe+" "+b.MaBanSach+" "+b.MaVach+" "+b.ISBN+" "+b.ViTri;}); // barcode/mã bản chỉ tra exact ở ô nhập bên cạnh
                if(_openDocGiaId.HasValue){var selected=_readers.FirstOrDefault(x=>x.DocGiaId==_openDocGiaId.Value);if(selected!=null)CboReader.SelectedItem=selected;}
                UpdateDraftSummary();
            }
            catch(Exception ex){MessageBox.Show("Không thể tải màn hình mượn sách. "+ex.Message,"Mượn sách",MessageBoxButton.OK,MessageBoxImage.Warning);}
        }

        private void CboReader_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var r=SelectedReader;if(r==null){TxtReaderName.Text=TxtCardInfo.Text=TxtBorrowCount.Text=TxtFineInfo.Text="—";TxtReaderWarning.Text="";return;}
            TxtReaderName.Text=r.HoTen+" • "+r.MaDocGia;TxtCardInfo.Text=r.SoThe+" • "+r.NgayHetHan.ToString("dd/MM/yyyy");TxtBorrowCount.Text=r.DangMuon+" / "+r.GioiHanMuon+" cuốn";TxtFineInfo.Text=r.PhatChuaXuLy.ToString("N0")+" đ";TxtReaderWarning.Text=r.DuDieuKien?"":"⚠ "+r.LyDoKhongDuDieuKien;UpdateDraftSummary();
        }

        private void TxtBarcode_KeyDown(object sender, KeyEventArgs e){if(e.Key==Key.Enter){AddByBarcode();e.Handled=true;}}
        private void BtnAddBook_Click(object sender, RoutedEventArgs e)
        {
            var selected = CboBook.SelectedItem as BanSachTraCuu;
            if (!string.IsNullOrWhiteSpace(TxtBarcode.Text))
            {
                // Ô mã/barcode được ưu tiên khi đã nhập, nhưng không được âm thầm bỏ qua lựa chọn khác.
                var exact = _vm.TimBanSachTheoMa(TxtBarcode.Text.Trim());
                if (selected != null && exact != null && exact.BanSachId != selected.BanSachId)
                {
                    MessageBox.Show("Mã/barcode đang nhập khác với bản sách đã chọn. Vui lòng xóa một trong hai lựa chọn.",
                        "Không thể thêm sách", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                AddBook(exact); return;
            }
            AddBook(selected);
        }
        private void AddByBarcode(){string q=(TxtBarcode.Text??"").Trim();if(q.Length==0){TxtBarcode.Focus();return;}var b=_vm.TimBanSachTheoMa(q);AddBook(b);}
        private void AddBook(BanSachTraCuu b)
        {
            var check=_vm.KiemTraThem(SelectedReader,b,_draft);if(!check.Success){MessageBox.Show(check.Message,"Không thể thêm sách",MessageBoxButton.OK,MessageBoxImage.Warning);TxtBarcode.Focus();return;}
            var d=new DongPhieuMuonMoi{BanSachId=b.BanSachId,DauSachId=b.DauSachId,MaBanSach=b.MaBanSach,MaVach=b.MaVach,TieuDe=b.TieuDe,ViTri=b.ViTri,HanTra=DateTime.Today.AddDays(_vm.SoNgayMuon),TrangThaiKiemTra="✓ Hợp lệ"};_draft.Add(d);TxtBarcode.Clear();CboBook.SelectedItem=null;RefreshBookChoices();UpdateDraftSummary();TxtBarcode.Focus();
        }
        private void ShowCreate()
        {
            ListPage.Visibility = SuccessPage.Visibility = Visibility.Collapsed;
            CreatePage.Visibility = Visibility.Visible;
            if (IsLoaded) LoadCreateLookups();
        }
        public void ShowCreateForWorkspace() { ShowCreate(); }
        public void RefreshLoans()
        {
            _renewalCache = null;
            if (IsLoaded && ListPage.Visibility == Visibility.Visible) LoadLoans(false);
        }
        public void SetEmbeddedMode(bool embedded)
        {
            _embedded = embedded;
            RootLayout.Margin = embedded ? new Thickness(0) : new Thickness(24,20,24,20);
            ListHeader.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
            ListActions.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
            CreateBackButton.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
            CreateTitle.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
            CreateSubtitle.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
        }
        private void CreateLoan_Click(object sender,RoutedEventArgs e)
        {
            if (_embedded && RequestOpenCreate != null) { RequestOpenCreate(); return; }
            ShowCreate();
        }
        public bool ConfirmDiscardWorkspaceDraft()
        {
            bool hasDraft = _draft.Count > 0 || SelectedReader != null ||
                !string.IsNullOrWhiteSpace(TxtNote.Text) || !string.IsNullOrWhiteSpace(TxtBarcode.Text) ||
                !string.IsNullOrWhiteSpace(CboReader.Text) || !string.IsNullOrWhiteSpace(CboBook.Text);
            return !hasDraft || MessageBox.Show("Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn quay lại?", "Lập phiếu mượn",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }
        public bool TryDiscardWorkspaceDraft()
        {
            if (!ConfirmDiscardWorkspaceDraft()) return false;
            _draft.Clear(); TxtNote.Clear(); TxtBarcode.Clear(); CboReader.SelectedItem = null; CboBook.SelectedItem = null;
            _borrowCompleted = false;
            BtnCreateConfirm.IsEnabled = true;
            RefreshBookChoices(); UpdateDraftSummary();
            CreatePage.Visibility = SuccessPage.Visibility = Visibility.Collapsed;
            ListPage.Visibility = Visibility.Visible;
            RefreshLoans();
            return true;
        }
        private void BackLoans_Click(object sender, RoutedEventArgs e) { TryDiscardWorkspaceDraft(); }
        private void ClearLoans_Click(object sender,RoutedEventArgs e)
        {
            _loanSearchTimer.Stop(); _loanSuggestions.Hide(); _showLoanSuggestions = false;
            _loadingLoanFilters = true; TxtLoanSearch.Clear(); CboDueFilter.SelectedIndex = 0;
            _loadingLoanFilters = false; LoadLoans(true);
        }
        private void ApplyLoanSuggestion(SearchSuggestionItem suggestion)
        {
            _loanSearchTimer.Stop(); _loanSuggestions.Hide(); _showLoanSuggestions = false;
            _loadingLoanFilters = true; TxtLoanSearch.Text = suggestion.SearchValue;
            _loadingLoanFilters = false; LoadLoans(true);
        }
        private void Receipt_Click(object sender,RoutedEventArgs e)
        {
            var dialog=new DetailDialog(this,"Chi tiết phiếu mượn","Phiếu vừa lập","Thành công");
            dialog.Section("THÔNG TIN PHIẾU").Children.Add(DetailUi.SelectableValue(_lastReceipt)); dialog.ShowDialog();
        }
        private void DraftMore_Click(object sender,RoutedEventArgs e) {
            var button=(Button)sender; var menu=new ContextMenu(); var remove=new MenuItem {Header="Bỏ khỏi danh sách"};
            remove.Click+=(s,a)=>RemoveDraft_Click(button,a);menu.Items.Add(remove);menu.PlacementTarget=button;menu.IsOpen=true;e.Handled=true;
        }
        private void RemoveDraft_Click(object sender, RoutedEventArgs e){var b=sender as Button;var item=b==null?null:b.DataContext as DongPhieuMuonMoi;if(item!=null)_draft.Remove(item);RefreshBookChoices();UpdateDraftSummary();}
        private void RefreshBookChoices()
        {
            var used = new HashSet<int>(_draft.Select(x => x.BanSachId));
            CboBook.ItemsSource = (_books ?? new List<BanSachTraCuu>()).Where(x => !used.Contains(x.BanSachId)).ToList();
        }
        private void UpdateDraftSummary()
        {
            var due = DateTime.Today.AddDays(_vm.SoNgayMuon).ToString("dd/MM/yyyy");
            TxtDraftCount.Text = _draft.Count + " cuốn";
            TxtDueDate.Text = "Hạn trả dự kiến: " + due;
            _dialogSummaryChanged?.Invoke(_draft.Count, due);
        }
        private void BtnConfirmBorrow_Click(object sender, RoutedEventArgs e)
        {
            // Keep the existing BUS transaction; guard against repeated UI submission.
            if (_borrowSubmitting || _borrowCompleted) return;
            _borrowSubmitting = true;
            BtnCreateConfirm.IsEnabled = false;
            try
            {
                var receiptLines = string.Join("\n",_draft.Select(x=>x.MaBanSach+" • "+x.TieuDe+" • Hạn trả "+x.HanTra.ToString("dd/MM/yyyy")));
                var readerInfo=SelectedReader==null?"":SelectedReader.HienThi;
                var r=_vm.XacNhan(SelectedReader,_draft.ToList(),TxtNote.Text,_userId>0?(int?)_userId:null);
                if(!r.Success){MessageBox.Show(r.Message,"Không thể mượn sách",MessageBoxButton.OK,MessageBoxImage.Warning);return;}
                _borrowCompleted = true;
                _lastReceipt=r.Message+"\nĐộc giả: "+readerInfo+"\n\n"+receiptLines;
                TxtBorrowSuccess.Text=r.Message; CreatePage.Visibility=ListPage.Visibility=Visibility.Collapsed;SuccessPage.Visibility=Visibility.Visible;
                _draft.Clear();TxtNote.Clear();CboReader.SelectedItem=null;_readers=_vm.LayDocGia();CboReader.ItemsSource=_readers;_books=_vm.LayBanSach();RefreshBookChoices();LoadLoans();UpdateDraftSummary();DataChanged?.Invoke();
                _dialogBorrowCompleted?.Invoke();
            }
            finally
            {
                _borrowSubmitting = false;
                BtnCreateConfirm.IsEnabled = !_borrowCompleted;
            }
        }

        private void LoadLoans() { LoadLoans(false); }
        private async void LoadLoans(bool resetPage)
        {
            if (resetPage) _loanCurrentPage = 1;
            int loadVersion = ++_loanLoadVersion;
            var state = Convert.ToString((CboDueFilter.SelectedItem as ComboBoxItem)?.Content);
            if (state == "Tất cả") state = string.Empty;
            string search = (TxtLoanSearch.Text ?? string.Empty).Trim();
            int page = _loanCurrentPage;
            int size = _loanPageSize;
            try
            {
                var result = await Task.Run(() => _vm.LayDangMuonPage(search, state, page, size));
                if (loadVersion != _loanLoadVersion) return;
                int? priorId = _selectedLoanId;
                GridLoans.ItemsSource = result.Items.DefaultView;
                if (priorId.HasValue)
                {
                    var match = result.Items.DefaultView.Cast<DataRowView>()
                        .FirstOrDefault(x => Convert.ToInt32(x["PhieuMuonId"]) == priorId.Value);
                    GridLoans.SelectedItem = match;
                    if (match == null) _selectedLoanId = null;
                }
                _loanPager.Update(result);
                _loanCurrentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                TxtLoanCount.Text = result.TotalItems + " kết quả";
                TxtLoanSummary.Text = result.TotalItems + " phiếu đang mượn";
                EmptyLoans.Visibility = result.TotalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
                if (_showLoanSuggestions) _loanSuggestions.Show(SearchSuggestionFactory.ForLoans(result.Items, search));
                else _loanSuggestions.Hide();
            }
            catch (Exception ex)
            {
                if (loadVersion != _loanLoadVersion) return;
                MessageBox.Show("Không thể tải danh sách đang mượn. " + ex.Message, "Mượn sách", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        private void LoanFilter_Changed(object sender, EventArgs e)
        {
            if (!IsLoaded || _loadingLoanFilters) return;
            if (sender is TextBox)
            {
                ++_loanLoadVersion;
                _showLoanSuggestions = true;
                _loanSuggestions.Hide();
                _loanSearchTimer.Stop();
                _loanSearchTimer.Start();
            }
            else
            {
                _showLoanSuggestions = false;
                _loanSuggestions.Hide();
                _loanSearchTimer.Stop();
                LoadLoans(true);
            }
        }

        private DataRowView SelectedLoan { get { return GridLoans.SelectedItem as DataRowView; } }

        private void GridLoans_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var row = SelectedLoan;
            _selectedLoanId = row == null ? (int?)null : Convert.ToInt32(row["PhieuMuonId"]);
        }

        // Single click selects only; detail is opened explicitly or by double click on a row.
        private void GridLoans_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            while (source != null && !(source is DataGridRow) && source != GridLoans)
                source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
            var gridRow = source as DataGridRow;
            if (gridRow == null) return;
            ShowLoanDetail(gridRow.Item as DataRowView);
            e.Handled = true;
        }

        private ThongTinGiaHan Eligibility(int detailId, out string reason)
        {
            reason = "Không tìm thấy điều kiện gia hạn hiện tại.";
            try
            {
                if (_renewalCache == null) _renewalCache = new GiaHanViewModel().LayDanhSach();
                var eligibility = _renewalCache.FirstOrDefault(item => item.ChiTietPhieuMuonId == detailId);
                if (eligibility != null) reason = eligibility.DieuKien;
                return eligibility;
            }
            catch (Exception ex)
            {
                reason = "Không thể kiểm tra điều kiện gia hạn: " + ex.Message;
                return null;
            }
        }

        private static string Cell(DataRowView row, string key)
        {
            if (row == null || !row.Row.Table.Columns.Contains(key) || row[key] == DBNull.Value) return "—";
            string value = Convert.ToString(row[key]);
            return string.IsNullOrWhiteSpace(value) ? "—" : value;
        }
        private static string DateCell(DataRowView row, string key)
        {
            return row[key] == DBNull.Value ? "—" : Convert.ToDateTime(row[key]).ToString("dd/MM/yyyy");
        }
        private static void AddPair(StackPanel section, string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            var columns = new Grid();
            columns.ColumnDefinitions.Add(new ColumnDefinition());
            columns.ColumnDefinitions.Add(new ColumnDefinition());
            var left = DetailUi.Field(leftLabel, leftValue);
            var right = DetailUi.Field(rightLabel, rightValue);
            left.Margin = new Thickness(0, 0, 10, 3);
            right.Margin = new Thickness(10, 0, 0, 3);
            Grid.SetColumn(right, 1);
            columns.Children.Add(left);
            columns.Children.Add(right);
            section.Children.Add(columns);
        }

        private OperationResult CheckEditPermission(int loanId)
        {
            if (!_canEditAction) return OperationResult.Fail("Bạn không có quyền chỉnh sửa phiếu mượn.");
            try { return _vm.KiemTraChinhSuaPhieuMuon(loanId); }
            catch (Exception ex) { return OperationResult.Fail("Không thể kiểm tra điều kiện chỉnh sửa: " + ex.Message); }
        }

        private void ShowLoanDetail(DataRowView row, bool chooseRenewal = false)
        {
            if (row == null) return;
            int loanId = Convert.ToInt32(row["PhieuMuonId"]);
            List<DongLichSuMuonTra> lines;
            try { lines = _vm.LayChiTietPhieuMuon(loanId); }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể tải toàn bộ bản sách trong phiếu. " + ex.Message,
                    "Chi tiết phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (chooseRenewal)
            {
                // Renewal is a line-level action. The picker lives inside the existing
                // GiaHanView dialog and never renews the entire receipt.
                OpenRenewal(loanId, 0);
                return;
            }
            int total = lines.Count;
            int returned = lines.Count(x => x.NgayTra.HasValue);
            int active = total - returned;
            var dialog = new DetailDialog(this,
                chooseRenewal ? "Chọn bản sách gia hạn" : "Chi tiết phiếu mượn",
                Cell(row, "MaPhieuMuon"), Cell(row, "TrangThaiHan"));
            var reader = dialog.Reader(Cell(row, "HoTen"), Cell(row, "MaDocGia"), null);
            reader.Children.Add(DetailUi.Field("Số thẻ", Cell(row, "SoThe")));
            reader.Children.Add(DetailUi.Field("Ngày mượn", DateCell(row, "NgayMuon")));
            if (Cell(row, "GhiChu") != "—")
                reader.Children.Add(DetailUi.Field("Ghi chú phiếu", Cell(row, "GhiChu")));
            var summary = dialog.Section("TỔNG QUAN PHIẾU");
            summary.Children.Add(DetailUi.Pair("Tổng số bản", total + " cuốn",
                "Đã trả / Còn mượn", returned + " / " + active + " cuốn"));
            summary.Children.Add(DetailUi.Pair("Hạn trả gần nhất", active > 0 ? DateCell(row,"HanTra") : "—",
                "Tình trạng hạn trả", active > 0 ? Cell(row,"TrangThaiHan") : "Đã trả hết"));
            var books = dialog.Section("DANH SÁCH BẢN SÁCH (" + total + ")");
            int warningDays = _vm.SoNgayCanhBaoSapDenHan;
            if (total == 0) books.Children.Add(DetailUi.Value("Phiếu chưa có bản sách."));
            foreach (var line in lines)
            {
                var entry = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                entry.Children.Add(new TextBlock { Text = line.TieuDe,
                    FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 7) });
                entry.Children.Add(DetailUi.Field("Mã bản / Barcode", line.MaBanSach + " / " +
                    (string.IsNullOrWhiteSpace(line.MaVach) ? "—" : line.MaVach)));
                entry.Children.Add(DetailUi.Field("Hạn trả", line.HanTra.ToString("dd/MM/yyyy")));
                entry.Children.Add(DetailUi.Field("Ngày trả", line.NgayTra.HasValue
                    ? line.NgayTra.Value.ToString("dd/MM/yyyy HH:mm") : "Chưa trả"));
                entry.Children.Add(DetailUi.Field("Gia hạn", line.SoLanGiaHan + " lần"));
                string lineState = line.NgayTra.HasValue ? "Đã trả" :
                    line.HanTra.Date < DateTime.Today ? "Quá hạn" :
                    line.HanTra.Date <= DateTime.Today.AddDays(warningDays)
                        ? "Sắp đến hạn" : "Còn hạn";
                entry.Children.Add(DetailUi.Field("Trạng thái bản", lineState));
                if (line.NgayTra.HasValue && !string.IsNullOrWhiteSpace(line.TinhTrangTra))
                    entry.Children.Add(DetailUi.Field("Tình trạng khi trả", line.TinhTrangTra));
                if (line.TongPhat > 0)
                    entry.Children.Add(DetailUi.Field("Khoản phạt", line.TongPhat.ToString("N0") + " đ"));
                if (!string.IsNullOrWhiteSpace(line.GhiChu))
                    entry.Children.Add(DetailUi.Field("Ghi chú khi trả", line.GhiChu));
                if (!line.NgayTra.HasValue)
                {
                    string reason;
                    var eligibility = Eligibility(line.ChiTietPhieuMuonId, out reason);
                    bool allowRenew = _canRenewAction && RequestRenew != null &&
                        eligibility != null && eligibility.CoTheGiaHan;
                    var renewButton = new Button {
                        Content = "Gia hạn bản này", Margin = new Thickness(0, 9, 0, 0),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        Style = Application.Current.TryFindResource("SecondaryButton") as Style,
                        IsEnabled = allowRenew,
                        ToolTip = !_canRenewAction ? "Bạn không có quyền gia hạn." : reason
                    };
                    ToolTipService.SetShowOnDisabled(renewButton, true);
                    int detailId = line.ChiTietPhieuMuonId;
                    renewButton.Click += (sender, args) => { dialog.Close(); OpenRenewal(loanId, detailId); };
                    entry.Children.Add(renewButton);
                }
                books.Children.Add(DetailUi.Card(entry));
            }
            var canEdit = CheckEditPermission(loanId);
            if (!chooseRenewal)
                dialog.Action("Chỉnh sửa phiếu mượn", () => EditLoan(loanId),
                    canEdit.Success, canEdit.Success ? null : canEdit.Message);
            if (!chooseRenewal)
                dialog.Action("Xử lý trả sách", () => OpenReturn(loanId),
                    _canReturnAction && RequestReturn != null && active > 0,
                    "Chọn một hoặc nhiều bản chưa trả ở màn xử lý trả sách.");
            dialog.ShowDialog();
        }

        private void OpenRenewal(int loanId, int detailId)
        {
            if (!_canRenewAction || RequestRenew == null) return;
            string reason = "Bản sách không đủ điều kiện gia hạn.";
            var eligibility = detailId > 0 ? Eligibility(detailId, out reason) : null;
            if (detailId > 0 && (eligibility == null || !eligibility.CoTheGiaHan))
            {
                MessageBox.Show(reason, "Gia hạn", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            RequestRenew(loanId, detailId);
        }
        private void OpenReturn(int loanId)
        {
            if (!_canReturnAction || RequestReturn == null) return;
            // Zero denotes no preselected line: the return workflow displays every unreturned copy.
            RequestReturn(loanId, 0);
        }
        private void LoanMore_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var row = button == null ? null : button.DataContext as DataRowView;
            if (row == null) return;
            GridLoans.SelectedItem = row;
            int loanId = Convert.ToInt32(row["PhieuMuonId"]);
            var menu = new ContextMenu();
            var detail = new MenuItem { Header = "Xem chi tiết phiếu" };
            detail.Click += (s,a) => ShowLoanDetail(row);
            var renew = new MenuItem { Header = "Gia hạn (chọn bản sách)",
                IsEnabled = _canRenewAction && RequestRenew != null,
                ToolTip = "Chọn chính xác bản chưa trả và đủ điều kiện gia hạn." };
            renew.Click += (s,a) => ShowLoanDetail(row, true);
            var canEdit = CheckEditPermission(loanId);
            var edit = new MenuItem { Header = "Chỉnh sửa phiếu mượn", IsEnabled = canEdit.Success,
                ToolTip = canEdit.Success ? null : canEdit.Message };
            ToolTipService.SetShowOnDisabled(edit, true);
            edit.Click += (s,a) => EditLoan(loanId);
            var ret = new MenuItem { Header = "Xử lý trả sách", IsEnabled = _canReturnAction && RequestReturn != null };
            ret.Click += (s,a) => OpenReturn(loanId);
            menu.Items.Add(detail); menu.Items.Add(renew); menu.Items.Add(edit); menu.Items.Add(ret);
            menu.PlacementTarget = button; menu.IsOpen = true; e.Handled = true;
        }

        private void EditLoan(int phieuMuonId)
        {
            if (!_canEditAction) return;
            var permitted = CheckEditPermission(phieuMuonId);
            if (!permitted.Success)
            {
                MessageBox.Show(permitted.Message, "Chỉnh sửa phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var model = _vm.LayPhieuMuonChinhSua(phieuMuonId);
            if (model == null) { MessageBox.Show("Không tìm thấy phiếu mượn.", "Mượn sách"); return; }
            if (model.TrangThai != 1)
            {
                MessageBox.Show("Chỉ phiếu mượn đang hoạt động mới được chỉnh sửa.", "Mượn sách");
                return;
            }
            PhieuMuonChinhSua edited;
            if (!HopThoaiMuonTra.EditLoan(Window.GetWindow(this), model, _vm.TimBanSachTheoMa, _vm.LayBanSach,
                data => _vm.CapNhatPhieuMuon(data, _userId > 0 ? (int?)_userId : null),
                () => ShowDetailForLoan(phieuMuonId), out edited) || edited == null) return;
            _readers = _vm.LayDocGia(); CboReader.ItemsSource = _readers;
            _books = _vm.LayBanSach(); CboBook.ItemsSource = _books;
            _renewalCache = null; LoadLoans(false); DataChanged?.Invoke();
            ShowDetailForLoan(phieuMuonId);
        }
    }
}

