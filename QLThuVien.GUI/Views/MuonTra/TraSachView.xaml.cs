using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.MuonTra;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.MuonTra
{
    public partial class TraSachView : UserControl
    {
        private sealed class OpenLoanSummary
        {
            public int PhieuMuonId { get; set; }
            public string MaPhieuMuon { get; set; }
            public string HoTen { get; set; }
            public string SoThe { get; set; }
            public DateTime NgayMuon { get; set; }
            public DateTime HanTra { get; set; }
            public int SoSachChuaTra { get; set; }
            public string TrangThaiHan { get; set; }
        }
        private readonly TraSachViewModel _vm=new TraSachViewModel(); private readonly Action<UserControl> _navigate; private readonly int _userId; private readonly int? _openLoanId;
        private bool _workspaceProcess;
        private int? _workspaceLoanId;
        private int? _workspaceLineId;
        private Action _workspaceCompleted;
        public string DialogSubtitle { get { return TxtProcessingSubTitle.Text; } }
        public void ConfigureDialogProcess(int loanId, int lineId, Action onCompleted)
        {
            ConfigureWorkspaceProcess(loanId, lineId, onCompleted);
            ReturnProcessTitle.Visibility = Visibility.Collapsed;
            TxtProcessingSubTitle.Visibility = Visibility.Collapsed;
            BtnEmbeddedReturn.Visibility = Visibility.Collapsed;
            ContentStack.Margin = new Thickness(15, 12, 15, 12);
        }
        public void ConfirmDialogReturn() { BtnReturn_Click(this, new RoutedEventArgs()); }
        public void ConfigureWorkspaceProcess(int loanId, int lineId, Action onCompleted)
        {
            _workspaceProcess = true;
            _workspaceLoanId = loanId;
            _workspaceLineId = lineId;
            _workspaceCompleted = onCompleted;
            SetEmbeddedMode(true);
            ReturnScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            ReturnStats.Visibility = Visibility.Collapsed;
            ReturnFindSection.Visibility = Visibility.Collapsed;
            OpenLoanSection.Visibility = Visibility.Collapsed;
            var back = ReturnDetailSection.Children.OfType<Button>().FirstOrDefault();
            if (back != null) back.Visibility = Visibility.Collapsed;
            if (IsLoaded) LoadData();
        }
        public bool TryDiscardWorkspaceChanges(bool closingDialog = false)
        {
            GridReturn.CommitEdit(DataGridEditingUnit.Cell, true);
            GridReturn.CommitEdit(DataGridEditingUnit.Row, true);
            bool hasDraft = !string.IsNullOrWhiteSpace(TxtNote.Text) ||
                _current.Any(x => x.Chon || x.DaKiemTra || !string.IsNullOrWhiteSpace(x.GhiChu));
            if (hasDraft && MessageBox.Show(closingDialog
                    ? "Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn đóng?"
                    : "Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn quay lại danh sách?",
                "Xử lý trả sách", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return false;
            TxtNote.Clear();
            ShowLoan(null);
            return true;
        }
        private List<DongTraSach> _all=new List<DongTraSach>();
        private List<DongTraSach> _current=new List<DongTraSach>();
        private List<OpenLoanSummary> _summaries=new List<OpenLoanSummary>();
        public TraSachView() : this(null,0,null) { }
        public TraSachView(Action<UserControl> navigate,int userId,int? openLoanId=null){_navigate=navigate;_userId=userId;_openLoanId=openLoanId;InitializeComponent();Loaded+=delegate{LoadData();};}
        public void SetEmbeddedMode(bool embedded)
        {
            ContentStack.Margin = embedded ? new Thickness(0) : new Thickness(24,20,24,20);
            PageHeader.Visibility = embedded ? Visibility.Collapsed : Visibility.Visible;
            ReturnScroll.VerticalScrollBarVisibility = embedded ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        }
        // Return mode has one vertical scroll owner; the DataGrid is measured
        // inside a StackPanel and does not need to consume the page wheel.
        private void ReturnScroll_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Handled || ReturnScroll.ScrollableHeight <= 0) return;
            ReturnScroll.ScrollToVerticalOffset(ReturnScroll.VerticalOffset - e.Delta / 3.0);
            e.Handled = true;
        }
        public void RefreshData() { if (IsLoaded) LoadData(); }
        private void LoadData()
        {
            try{
                _all=_vm.LaySachChuaTra();
                int warningDays=_vm.SoNgayCanhBaoSapDenHan;
                var summaries=_all.GroupBy(x=>x.PhieuMuonId).Select(g=>new OpenLoanSummary{PhieuMuonId=g.Key,MaPhieuMuon=g.First().MaPhieuMuon,HoTen=g.First().HoTen,SoThe=g.First().SoThe,NgayMuon=g.Min(x=>x.NgayMuon),HanTra=g.Min(x=>x.HanTra),SoSachChuaTra=g.Count(),TrangThaiHan=g.Any(x=>x.HanTra.Date<DateTime.Today)?"Quá hạn":g.Any(x=>x.HanTra.Date<=DateTime.Today.AddDays(warningDays))?"Sắp đến hạn":"Còn hạn"}).OrderBy(x=>x.HanTra).ToList();
                _summaries=summaries;
                GridOpenLoans.ItemsSource=summaries;EmptyOpenLoans.Visibility=summaries.Count==0?Visibility.Visible:Visibility.Collapsed;
                TxtOpenLoanStat.Text=summaries.Count.ToString();TxtDueSoonStat.Text=_all.Count(x=>x.HanTra.Date>=DateTime.Today&&x.HanTra.Date<=DateTime.Today.AddDays(warningDays)).ToString();TxtOverdueStat.Text=_all.Count(x=>x.HanTra.Date<DateTime.Today).ToString();
                var loans=_all.GroupBy(x=>x.PhieuMuonId).Select(g=>new LookupItem{Id=g.Key,Text=g.First().MaPhieuMuon+" - "+g.First().HoTen+" - "+g.First().SoThe+" • "+g.First().MaDocGia}).ToList();CboLoan.ItemsSource=loans;
                CirculationUi.EnableContainsSearch(CboLoan,x=>{var l=x as LookupItem;return l==null?"":l.Text;});
                int? targetId = _workspaceProcess ? _workspaceLoanId : _openLoanId;
                if (_workspaceProcess)
                {
                    if (targetId.HasValue && loans.Any(x => x.Id == targetId.Value))
                        ShowLoan(targetId);
                    else
                        MessageBox.Show("Giao dịch đã hoàn tất hoặc không còn sách chờ trả.", "Trả sách",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    ShowLoan(null);
                    if (targetId.HasValue && loans.Any(x => x.Id == targetId.Value))
                        GridOpenLoans.SelectedItem = _summaries.FirstOrDefault(x => x.PhieuMuonId == targetId.Value);
                }
            }catch(Exception ex){MessageBox.Show("Không thể tải dữ liệu trả sách. "+ex.Message,"Trả sách",MessageBoxButton.OK,MessageBoxImage.Warning);}
        }
        private void CboLoan_SelectionChanged(object sender,SelectionChangedEventArgs e)
        {
            var selected=CboLoan.SelectedItem as LookupItem;
            if (selected==null) return;
            var row=_summaries.FirstOrDefault(x=>x.PhieuMuonId==selected.Id);
            if (row!=null) {GridOpenLoans.SelectedItem=row;GridOpenLoans.ScrollIntoView(row);}
        }
        private void ShowLoan(int? id)
        {
            _current=id.HasValue?_all.Where(x=>x.PhieuMuonId==id.Value).ToList():new List<DongTraSach>();
            foreach(var x in _current)
            {
                x.PropertyChanged -= ReturnLine_PropertyChanged;
                x.Chon=false;
                x.TinhTrangKhiTra=TinhTrangKhiTraSach.ChuaKiemTra;
                x.TrangThaiTra=0;
                x.TinhTrangTra="Chưa kiểm tra";
                x.GhiChu=string.Empty;
                x.PropertyChanged += ReturnLine_PropertyChanged;
            }
            OpenLoanSection.Visibility=_current.Count==0?Visibility.Visible:Visibility.Collapsed;
            ReturnDetailSection.Visibility=_current.Count==0?Visibility.Collapsed:Visibility.Visible;
            GridReturn.ItemsSource=null;GridReturn.ItemsSource=_current;
            var first=_current.FirstOrDefault();
            TxtReader.Text=first==null?"—":first.HoTen+" • "+first.MaDocGia;
            TxtLoanInfo.Text=first==null?"—":first.SoThe+" • "+first.MaPhieuMuon;
            TxtBorrowDate.Text=first==null?"—":first.NgayMuon.ToString("dd/MM/yyyy");
            TxtReturnCount.Text=_current.Count+" cuốn";
            TxtProcessingSubTitle.Text=first==null?string.Empty:first.MaPhieuMuon+" - "+first.HoTen;
            UpdateFine();
            if (_workspaceProcess)
            {
                OpenLoanSection.Visibility = Visibility.Collapsed;
                if (id.HasValue && _workspaceLineId.HasValue)
                {
                    var target = _current.FirstOrDefault(x => x.ChiTietPhieuMuonId == _workspaceLineId.Value);
                    if (target != null) { GridReturn.SelectedItem = target; GridReturn.ScrollIntoView(target); }
                }
            }
            if (id.HasValue) ReturnScroll.ScrollToHome();
        }
        private void LoanMore_Click(object sender,RoutedEventArgs e)
        {
            var button=sender as Button;var row=button?.DataContext as OpenLoanSummary;
            if(row==null)return;
            var menu=new ContextMenu();
            var detail=new MenuItem{Header="Xem chi tiết"};
            detail.Click+=(s,a)=>ShowLoanDetail(row);
            var process=new MenuItem{Header="Xử lý trả sách"};
            process.Click+=(s,a)=>{ ShowLoan(row.PhieuMuonId); };
            menu.Items.Add(detail);menu.Items.Add(process);
            menu.PlacementTarget=button;menu.IsOpen=true;e.Handled=true;
        }
        private void ShowLoanDetail(OpenLoanSummary row)
        {
            var books=_all.Where(x=>x.PhieuMuonId==row.PhieuMuonId).ToList();
            var dialog=new DetailDialog(this,"Chi tiết phiếu đang mượn",row.MaPhieuMuon,row.TrangThaiHan);
            var info=dialog.Section("THÔNG TIN GIAO DỊCH");
            info.Children.Add(DetailUi.Field("Độc giả / Mã độc giả",row.HoTen+" • "+(books.FirstOrDefault()?.MaDocGia??"—")));
            info.Children.Add(DetailUi.Field("Số thẻ",row.SoThe));
            info.Children.Add(DetailUi.Field("Ngày mượn",row.NgayMuon.ToString("dd/MM/yyyy")));
            info.Children.Add(DetailUi.Field("Hạn trả gần nhất",row.HanTra.ToString("dd/MM/yyyy")));
            var section=dialog.Section("SÁCH CHƯA TRẢ ("+books.Count+")");
            foreach(var book in books)
                section.Children.Add(DetailUi.Field(book.TieuDe,
                    "Mã bản: "+book.MaBanSach+" • Barcode: "+(string.IsNullOrWhiteSpace(book.MaVach)?"—":book.MaVach)
                    +"\nHạn trả: "+book.HanTra.ToString("dd/MM/yyyy")+" • "+book.TrangThaiHan
                    +" • Số lần gia hạn: "+book.SoLanGiaHan));
            dialog.ShowDialog();
        }
        private void BackToList_Click(object sender,RoutedEventArgs e)
        {
            bool hasDraft=!string.IsNullOrWhiteSpace(TxtNote.Text) || _current.Any(x=>x.Chon||x.DaKiemTra||!string.IsNullOrWhiteSpace(x.GhiChu));
            if(hasDraft && MessageBox.Show("Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn quay lại?","Xử lý trả sách",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
            TxtNote.Clear();ShowLoan(null);ReturnScroll.ScrollToHome();
        }
        private void TxtScan_KeyDown(object sender,KeyEventArgs e){if(e.Key==Key.Enter){FindByCode();e.Handled=true;}}
        private void FindByCode_Click(object sender,RoutedEventArgs e){FindByCode();}
        private void ClearFilter_Click(object sender,RoutedEventArgs e){TxtScan.Clear();GridOpenLoans.SelectedItem=null;CboLoan.SelectedItem=null;CboLoan.Text="";TxtNote.Clear();ShowLoan(null);TxtScan.Focus();}
        private void FindByCode()
        {
            string q=(TxtScan.Text??"").Trim();if(q.Length==0){TxtScan.Focus();return;}
            var item=_all.FirstOrDefault(x=>string.Equals(x.MaVach,q,StringComparison.OrdinalIgnoreCase))
                ??_all.FirstOrDefault(x=>string.Equals(x.MaBanSach,q,StringComparison.OrdinalIgnoreCase));
            if(item==null){MessageBox.Show("Không tìm thấy lượt mượn chưa trả của bản sách này.","Trả sách",MessageBoxButton.OK,MessageBoxImage.Warning);TxtScan.Focus();return;}
            var row=_summaries.FirstOrDefault(x=>x.PhieuMuonId==item.PhieuMuonId);
            if(row!=null){GridOpenLoans.SelectedItem=row;GridOpenLoans.ScrollIntoView(row);}
            TxtScan.Clear();TxtScan.Focus();
        }
        private void ReturnLine_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DongTraSach.Chon)) UpdateFine();
        }
        private void UpdateFine(){TxtFinePreview.Text="Phạt quá hạn dự kiến: "+_current.Where(x=>x.Chon).Sum(x=>x.PhatQuaHanDuKien).ToString("N0")+" đ";}
        private void Inspect_Click(object sender,RoutedEventArgs e)
        {
            var button=sender as Button;var item=button==null?null:button.DataContext as DongTraSach;if(item==null)return;
            // Finish checkbox/cell edits before opening the inspection dialog.
            // Refreshing a CollectionView inside an EditItem transaction throws InvalidOperationException.
            GridReturn.CommitEdit(DataGridEditingUnit.Cell, true);
            GridReturn.CommitEdit(DataGridEditingUnit.Row, true);
            TinhTrangKhiTraSach condition;string note;
            if(!HopThoaiMuonTra.InspectReturnBook(Window.GetWindow(this),item,out condition,out note))return;
            item.TinhTrangKhiTra=condition;item.GhiChu=note;item.TinhTrangTra=condition==TinhTrangKhiTraSach.BinhThuong?"Bình thường":condition==TinhTrangKhiTraSach.HuHongNhe?"Hư hỏng nhẹ":condition==TinhTrangKhiTraSach.HuHongNang?"Hư hỏng nặng":"Mất";
            item.TrangThaiTra=condition==TinhTrangKhiTraSach.BinhThuong?1:condition==TinhTrangKhiTraSach.Mat?3:2;item.Chon=true;
            // DongTraSach raises PropertyChanged for condition, note and selection.
            UpdateFine();
        }

        private void BtnReturn_Click(object sender,RoutedEventArgs e)
        {
            GridReturn.CommitEdit(DataGridEditingUnit.Cell,true);GridReturn.CommitEdit(DataGridEditingUnit.Row,true);UpdateFine();var f=_current.FirstOrDefault();if(f==null)return;
            var req=new YeuCauTraSach{PhieuMuonId=f.PhieuMuonId,GhiChu=TxtNote.Text,Items=_current};var r=_vm.XacNhan(req,_userId>0?(int?)_userId:null);MessageBox.Show(r.Message,r.Success?"Thành công":"Không thể trả sách",MessageBoxButton.OK,r.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(r.Success){bool coPhat=r.Message.IndexOf("phạt",StringComparison.OrdinalIgnoreCase)>=0;TxtNote.Clear();TxtScan.Clear();if(_workspaceProcess){_workspaceCompleted?.Invoke();return;}LoadData();TxtScan.Focus();if(coPhat&&_navigate!=null&&MessageBox.Show("Có khoản phạt hoặc bồi thường phát sinh. Mở màn hình Khoản phạt để xử lý ngay?","Trả sách",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)_navigate(new KhoanPhatView(_navigate,_userId));}
        }
    }
}
