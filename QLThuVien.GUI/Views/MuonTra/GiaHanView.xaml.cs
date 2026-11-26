using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.MuonTra;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.MuonTra
{
    public partial class GiaHanView : UserControl
    {
        private bool _firstLoad=true; private readonly GiaHanViewModel _vm=new GiaHanViewModel();private readonly Action<UserControl> _navigate;private readonly int _userId;private readonly int? _openDocGiaId;private List<ThongTinGiaHan> _all=new List<ThongTinGiaHan>();private List<ThongTinMuonCuaDocGia> _readers=new List<ThongTinMuonCuaDocGia>();
        private int? _workspaceLineId;
        private int? _workspaceLoanId;
        private List<DongLichSuMuonTra> _renewalOptions = new List<DongLichSuMuonTra>();
        private Dictionary<int, ThongTinGiaHan> _renewalEligibility = new Dictionary<int, ThongTinGiaHan>();
        private bool _renewalPickerUpdating;
        public event Action RenewalSelectionChanged;
        private ThongTinGiaHan _workspaceItem;
        private Action _workspaceCompleted;
        private Action _workspaceCancelled;
        private bool _dialogProcess;
        public bool CanConfirmDialogRenewal { get { return _workspaceItem != null && _workspaceItem.CoTheGiaHan; } }
        public string DialogSubtitle { get { return _workspaceItem == null ? "" : _workspaceItem.MaPhieuMuon + " • " + _workspaceItem.HoTen; } }
        public void ConfigureDialogRenewal(int loanId, int lineId, Action completed)
        {
            _dialogProcess = true;
            _workspaceLoanId = loanId;
            ConfigureWorkspaceRenewal(lineId, completed, null);
            WorkspaceRenewActions.Visibility = Visibility.Collapsed;
            WorkspaceRenewalPanel.Margin = new Thickness(15, 14, 15, 12);
        }
        public void ConfirmDialogRenewal() { ConfirmWorkspaceRenew_Click(this, new RoutedEventArgs()); }
        public void ConfigureWorkspaceRenewal(int lineId, Action completed, Action cancelled)
        {
            _workspaceLineId = lineId > 0 ? (int?)lineId : null;
            _workspaceCompleted = completed;
            _workspaceCancelled = cancelled;
            RootLayout.Visibility = Visibility.Collapsed;
            WorkspaceRenewalPanel.Visibility = Visibility.Visible;
            if (IsLoaded) LoadData();
        }
        private void LoadWorkspaceRenewal()
        {
            try
            {
                _workspaceItem = null;
                var all = _vm.LayDanhSach();
                var allById = all.GroupBy(x => x.ChiTietPhieuMuonId)
                    .ToDictionary(g => g.Key, g => g.First());
                List<DongLichSuMuonTra> lines;
                if (_workspaceLoanId.HasValue)
                    lines = _vm.LayChiTietPhieuMuon(_workspaceLoanId.Value);
                else
                {
                    // Older standalone entry points can still select a specific line.
                    var existing = all.FirstOrDefault(x => x.ChiTietPhieuMuonId == _workspaceLineId);
                    lines = existing == null ? new List<DongLichSuMuonTra>() :
                        new List<DongLichSuMuonTra> { new DongLichSuMuonTra {
                            ChiTietPhieuMuonId = existing.ChiTietPhieuMuonId, MaBanSach = existing.MaBanSach,
                            TieuDe = existing.TieuDe, HanTra = existing.HanTra,
                            SoLanGiaHan = existing.SoLanGiaHan } };
                }
                _renewalOptions = lines.Where(x => !x.NgayTra.HasValue &&
                    allById.ContainsKey(x.ChiTietPhieuMuonId) &&
                    allById[x.ChiTietPhieuMuonId].CoTheGiaHan).ToList();
                _renewalEligibility = allById;
                RenewLoanCounts.Text = "Tổng " + lines.Count + " bản • Còn mượn " +
                    lines.Count(x => !x.NgayTra.HasValue) + " bản • Có thể gia hạn " + _renewalOptions.Count + " bản";
                _renewalPickerUpdating = true;
                RenewSearch.Text = "";
                RenewChoices.ItemsSource = _renewalOptions;
                RenewChoices.SelectedItem = null;
                _renewalPickerUpdating = false;
                BtnWorkspaceRenew.IsEnabled = false;
                RenewCopy.Text = RenewTitle.Text =
                    RenewCurrentDue.Text = RenewNextDue.Text = RenewCount.Text = "—";
                var summary = allById.Values.FirstOrDefault(x =>
                    lines.Any(l => l.ChiTietPhieuMuonId == x.ChiTietPhieuMuonId));
                RenewLoan.Text = summary == null ? "—" : summary.MaPhieuMuon;
                RenewReader.Text = summary == null ? "—" : summary.HoTen + " • " + summary.MaDocGia;
                RenewCard.Text = summary == null ? "—" : summary.SoThe;
                RenewEligibility.Text = "Vui lòng chọn bản sách để xem điều kiện và hạn dự kiến.";
                RenewPickerError.Text = _renewalOptions.Count == 0
                    ? "Phiếu không còn bản sách đủ điều kiện gia hạn theo quy định hiện tại." : "";
                RenewPickerError.Visibility = _renewalOptions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                if (_workspaceLineId.HasValue)
                {
                    var preselected = _renewalOptions.FirstOrDefault(x => x.ChiTietPhieuMuonId == _workspaceLineId.Value);
                    if (preselected != null) ChooseRenewal(preselected);
                }
                RenewalSelectionChanged?.Invoke();
            }
            catch (Exception ex)
            {
                _workspaceItem = null;
                BtnWorkspaceRenew.IsEnabled = false;
                RenewPickerError.Text = "Không thể tải bản sách gia hạn: " + ex.Message;
                RenewPickerError.Visibility = Visibility.Visible;
                RenewalSelectionChanged?.Invoke();
            }
        }

        private void ChooseRenewal(DongLichSuMuonTra line)
        {
            if (line == null) return;
            ThongTinGiaHan x;
            if (!_renewalEligibility.TryGetValue(line.ChiTietPhieuMuonId, out x) || !x.CoTheGiaHan) return;
            _workspaceItem = x;
            _workspaceLineId = x.ChiTietPhieuMuonId;
            _renewalPickerUpdating = true;
            RenewSearch.Text = line.TieuDe + " • " + line.MaBanSach;
            RenewChoices.SelectedItem = line;
            _renewalPickerUpdating = false;
            RenewPopup.IsOpen = false;
            RenewReader.Text = x.HoTen + " • " + x.MaDocGia;
            RenewCard.Text = x.SoThe;
            RenewLoan.Text = x.MaPhieuMuon;
            RenewCopy.Text = x.MaBanSach + (string.IsNullOrWhiteSpace(line.MaVach) ? "" : " • " + line.MaVach);
            RenewTitle.Text = x.TieuDe;
            RenewCurrentDue.Text = x.HanTra.ToString("dd/MM/yyyy");
            RenewNextDue.Text = x.HanMoiDuKien.HasValue ? x.HanMoiDuKien.Value.ToString("dd/MM/yyyy") : "—";
            RenewCount.Text = x.SoLanGiaHan + " / " + x.SoLanGiaHanToiDa;
            RenewEligibility.Text = x.DieuKien;
            RenewPickerError.Visibility = Visibility.Collapsed;
            BtnWorkspaceRenew.IsEnabled = true;
            RenewalSelectionChanged?.Invoke();
        }

        private void RenewSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_renewalPickerUpdating) return;
            _workspaceItem = null;
            BtnWorkspaceRenew.IsEnabled = false;
            var text = (RenewSearch.Text ?? "").Trim();
            var options = _renewalOptions.Where(x => text.Length == 0 ||
                (x.TieuDe ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (x.MaBanSach ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (x.MaVach ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            RenewChoices.ItemsSource = options;
            RenewPopup.IsOpen = options.Count > 0;
            RenewPickerError.Visibility = options.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            RenewPickerError.Text = options.Count == 0 ? "Không có bản sách đủ điều kiện khớp với từ khóa." : "";
            RenewalSelectionChanged?.Invoke();
        }
        private void RenewSearch_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        { if (RenewChoices.Items.Count > 0) RenewPopup.IsOpen = true; }
        private void RenewSearch_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // A click anywhere inside the selection field opens the same picker as the chevron.
            // The popup's StaysOpen=False still closes it on outside clicks without closing the dialog.
            if (!RenewPopup.IsOpen && RenewChoices.Items.Count > 0) RenewPopup.IsOpen = true;
        }
        private void BtnRenewDropdown_Click(object sender, RoutedEventArgs e)
        { RenewPopup.IsOpen = !RenewPopup.IsOpen && RenewChoices.Items.Count > 0; if (RenewPopup.IsOpen) RenewSearch.Focus(); }
        private void RenewPopup_Closed(object sender, EventArgs e) { }
        private void RenewChoices_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_renewalPickerUpdating || !RenewPopup.IsOpen) return;
            ChooseRenewal(RenewChoices.SelectedItem as DongLichSuMuonTra);
        }
        private void RenewSearch_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && RenewPopup.IsOpen) { RenewPopup.IsOpen = false; e.Handled = true; }
            else if (e.Key == Key.Down && RenewPopup.IsOpen && RenewChoices.Items.Count > 0)
            { RenewChoices.SelectedIndex = 0; RenewChoices.Focus(); e.Handled = true; }
            else if (e.Key == Key.Enter && RenewPopup.IsOpen && RenewChoices.Items.Count > 0)
            { ChooseRenewal(RenewChoices.Items[0] as DongLichSuMuonTra); e.Handled = true; }
        }
        private void RenewChoices_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { RenewPopup.IsOpen = false; RenewSearch.Focus(); e.Handled = true; }
            else if (e.Key == Key.Enter)
            { ChooseRenewal(RenewChoices.SelectedItem as DongLichSuMuonTra); e.Handled = true; }
        }
        private void CancelWorkspaceRenew_Click(object sender, RoutedEventArgs e) { _workspaceCancelled?.Invoke(); }
        private void ConfirmWorkspaceRenew_Click(object sender, RoutedEventArgs e)
        {
            var x = _workspaceItem;
            if (x == null || !x.CoTheGiaHan) return;
            if (!_dialogProcess && !HopThoaiMuonTra.ConfirmRenewal(Window.GetWindow(this), x)) return;
            BtnWorkspaceRenew.IsEnabled = false;
            _workspaceItem = null;
            RenewalSelectionChanged?.Invoke();
            var result = _vm.GiaHan(x);
            MessageBox.Show(result.Message, result.Success ? "Thành công" : "Không thể gia hạn",
                MessageBoxButton.OK, result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (result.Success) _workspaceCompleted?.Invoke();
            else LoadWorkspaceRenewal();
        }
        public GiaHanView() : this(null,0,null) { }
        public GiaHanView(Action<UserControl> navigate,int userId,int? openDocGiaId=null){_navigate=navigate;_userId=userId;_openDocGiaId=openDocGiaId;InitializeComponent();CboEligibility.ItemsSource=_vm.DieuKienLoc;CboEligibility.SelectedIndex=1;Loaded+=delegate{LoadData();};}
        public void SetEmbeddedMode(bool embedded)
        {
            RootLayout.Margin = embedded ? new Thickness(0) : new Thickness(24,20,24,20);
            PageHeader.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
        }
        public void RefreshData() { if (IsLoaded) LoadData(); }
        private void LoadData(){if (_dialogProcess || _workspaceLoanId.HasValue || _workspaceLineId.HasValue) { LoadWorkspaceRenewal(); return; } try{var previous=CboReader.SelectedItem as ThongTinMuonCuaDocGia;int? selected=previous==null?(_firstLoad?_openDocGiaId:null):previous.DocGiaId;_all=_vm.LayDanhSach();_readers=_vm.LayDocGia();CboReader.ItemsSource=_readers;CirculationUi.EnableContainsSearch(CboReader,x=>{var r=x as ThongTinMuonCuaDocGia;return r==null?"":r.MaDocGia+" "+r.HoTen+" "+r.SoThe+" "+r.SoDienThoai;});if(selected.HasValue)CboReader.SelectedItem=_readers.FirstOrDefault(x=>x.DocGiaId==selected.Value);_firstLoad=false;ApplyFilter();}catch(Exception ex){MessageBox.Show(ex.Message,"Gia hạn");}}
        private void FilterChanged(object sender,EventArgs e){if(IsLoaded)ApplyFilter();}
        private void ApplyFilter()
        {
            int warningDays=_vm.SoNgayCanhBaoSapDenHan;
            TxtBorrowedStat.Text=_all.Count.ToString();
            TxtSoonStat.Text=_all.Count(x=>x.HanTra.Date>=DateTime.Today&&x.HanTra.Date<=DateTime.Today.AddDays(warningDays)).ToString();
            TxtEligibleStat.Text=_all.Count(x=>x.CoTheGiaHan).ToString();
            var r=CboReader.SelectedItem as ThongTinMuonCuaDocGia;
            if(r==null)
            {
                GridData.ItemsSource=null;GridData.Visibility=Visibility.Collapsed;ReaderSummary.Visibility=Visibility.Collapsed;EmptyState.Visibility=Visibility.Visible;
                EmptyText.Text="Chọn độc giả để xem sách đang mượn";TxtListSummary.Text="Chọn độc giả để xem sách đang mượn";TxtStatus.Text="Vui lòng chọn độc giả hoặc thẻ thư viện trước khi xử lý gia hạn.";return;
            }
            IEnumerable<ThongTinGiaHan> source=_all.Where(x=>x.DocGiaId==r.DocGiaId);
            var readerAll=source.ToList();ReaderSummary.Visibility=Visibility.Visible;TxtReaderName.Text=r.HoTen+" • "+r.MaDocGia;TxtReaderCard.Text=r.SoThe+" • "+(r.TrangThaiThe==1?"Đang hoạt động":"Bị khóa");TxtReaderBorrowed.Text=readerAll.Count+" bản";TxtReaderEligible.Text=readerAll.Count(x=>x.CoTheGiaHan)+" bản";
            string search=(TxtSearch.Text??string.Empty).Trim();if(search.Length>0)source=source.Where(x=>(x.MaBanSach??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0||(x.TieuDe??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0||(x.MaPhieuMuon??"").IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0);
            int reason=CboEligibility.SelectedItem==null?(int)LyDoKhongGiaHan.Eligible:((LookupItem)CboEligibility.SelectedItem).Id;source=_vm.LocDieuKien(source,reason);var list=source.ToList();
            GridData.ItemsSource=list;GridData.Visibility=list.Count==0?Visibility.Collapsed:Visibility.Visible;EmptyState.Visibility=list.Count==0?Visibility.Visible:Visibility.Collapsed;EmptyText.Text="Không có sách phù hợp với điều kiện lọc của độc giả đã chọn.";TxtListSummary.Text=list.Count+" bản đang hiển thị";TxtStatus.Text="Độc giả: "+r.HoTen+" • Gia hạn +"+_vm.SoNgayGiaHan+" ngày, tối đa "+_vm.SoLanGiaHanToiDa+" lần";
        }
        private void ClearFilter_Click(object sender,RoutedEventArgs e){CboReader.SelectedItem=null;CboReader.Text="";TxtSearch.Clear();CboEligibility.SelectedIndex=1;ApplyFilter();}
        private ThongTinGiaHan RowFromMenu(object sender){var mi=sender as MenuItem;var cm=mi==null?null:ItemsControl.ItemsControlFromItemContainer(mi) as ContextMenu;var b=cm==null?null:cm.PlacementTarget as Button;return b==null?null:b.DataContext as ThongTinGiaHan;}
        private void More_Click(object sender,RoutedEventArgs e){var b=sender as Button;if(b==null)return;var x=b.DataContext as ThongTinGiaHan;var cm=b.ContextMenu;if(cm!=null&&cm.Items.Count>0){var renew=cm.Items[0] as MenuItem;if(renew!=null){renew.IsEnabled=x!=null&&x.CoTheGiaHan;renew.ToolTip=x==null?null:x.DieuKien;}cm.PlacementTarget=b;cm.IsOpen=true;}e.Handled=true;}
        private void RenewMenu_Click(object sender,RoutedEventArgs e){Renew(RowFromMenu(sender));}
        private void DetailMenu_Click(object sender,RoutedEventArgs e){ShowDetail(RowFromMenu(sender));}
        private void GridData_MouseDoubleClick(object sender,MouseButtonEventArgs e){ShowDetail(GridData.SelectedItem as ThongTinGiaHan);}
        private void ShowDetail(ThongTinGiaHan x)
        {
            if(x==null)return;
            var dialog=new DetailDialog(this,"Chi tiết mượn",x.MaPhieuMuon,x.CoTheGiaHan?"Có thể gia hạn":"Không thể gia hạn");
            var reader = dialog.Reader(x.HoTen, x.MaDocGia, null);
            reader.Children.Add(DetailUi.Field("Số thẻ", x.SoThe));
            var book=dialog.Section("SÁCH"); book.Children.Add(DetailUi.SelectableValue(x.TieuDe));book.Children.Add(DetailUi.Field("Mã bản sách",x.MaBanSach));
            var time=dialog.Section("THỜI GIAN & ĐIỀU KIỆN");
            time.Children.Add(DetailUi.Field("Ngày mượn",x.NgayMuon.ToString("dd/MM/yyyy")));time.Children.Add(DetailUi.Field("Hạn hiện tại",x.HanTra.ToString("dd/MM/yyyy")));
            time.Children.Add(DetailUi.Field("Số lần gia hạn",x.SoLanGiaHan+" / "+x.SoLanGiaHanToiDa));
            time.Children.Add(DetailUi.Field("Hạn mới dự kiến",x.HanMoiDuKien.HasValue?x.HanMoiDuKien.Value.ToString("dd/MM/yyyy"):"—"));time.Children.Add(DetailUi.Field("Điều kiện",x.DieuKien));
            dialog.Action("Gia hạn",()=>Renew(x),x.CoTheGiaHan,x.DieuKien);dialog.ShowDialog();
        }
        private void Renew(ThongTinGiaHan x){if(x==null)return;if(!x.CoTheGiaHan){MessageBox.Show(x.DieuKien,"Không thể gia hạn",MessageBoxButton.OK,MessageBoxImage.Warning);return;}var owner=Window.GetWindow(this);if(!HopThoaiMuonTra.ConfirmRenewal(owner,x))return;var result=_vm.GiaHan(x);MessageBox.Show(result.Message,result.Success?"Thành công":"Không thể gia hạn",MessageBoxButton.OK,result.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(result.Success)LoadData();}
    }
}
