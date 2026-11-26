using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using QLThuVien.ET.BaoCaoThongKe;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Services.Excel;
using QLThuVien.GUI.ViewModels.BaoCaoThongKe;
using QLThuVien.GUI.Views.QuanLyDocGia;

namespace QLThuVien.GUI.Views.BaoCaoThongKe
{
    public partial class BaoCaoView : UserControl
    {
        private sealed class Option
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public Option(int id,string text){Id=id;Text=text;}
        }

        private sealed class AreaOption
        {
            public string Code { get; private set; }
            public string Text { get; private set; }
            public AreaOption(string code,string text){Code=code??string.Empty;Text=text??string.Empty;}
            public override string ToString(){return Text;}
        }

        private sealed class MetricPalette
        {
            public string Accent { get; private set; }
            public string Background { get; private set; }
            public MetricPalette(string accent,string background){Accent=accent;Background=background;}
        }

        private readonly BaoCaoViewModel _vm=new BaoCaoViewModel();
        private readonly DispatcherTimer _debounce;
        private readonly PaginationControl _pager;
        private bool _loadingUi;
        private int _currentPage=1;
        private int _pageSize=20;
        private DuLieuBaoCao _lastResult;
        private static readonly string[] Codes={MaBaoCao.Inventory,MaBaoCao.Circulation,MaBaoCao.Penalty,MaBaoCao.Reader,MaBaoCao.Acquisition};

        public BaoCaoView()
        {
            InitializeComponent();
            DisplayMetadata.Configure(GridData);
            _pager=new PaginationControl();
            _pager.PageRequested=page=>{_currentPage=page;LoadReport();};
            _pager.PageSizeChanged=size=>{_pageSize=size;_currentPage=1;LoadReport();};
            PaginationHost.Content=_pager;
            _debounce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
            _debounce.Tick+=(s,e)=>{_debounce.Stop();if(_loadingUi)return;_currentPage=1;LoadReport();};
            ConfigureReportDatePicker(DpTuNgay);
            ConfigureReportDatePicker(DpDenNgay);
            Loaded+=(s,e)=>{if(ConfigureFiltersSafe())LoadReport();};
        }

        private string Code(){int i=TabsBaoCao.SelectedIndex;return Codes[i<0?0:Math.Min(i,Codes.Length-1)];}
        private string ReportTitle(){return Convert.ToString((TabsBaoCao.SelectedItem as TabItem)?.Header)??"Báo cáo";}

        private void TabsBaoCao_SelectionChanged(object sender,SelectionChangedEventArgs e)
        {
            if(!IsLoaded||_loadingUi)return;
            _loadingUi=true;
            try{TxtSearch.Clear();DpTuNgay.SelectedDate=null;DpDenNgay.SelectedDate=null;TxtDateError.Visibility=Visibility.Collapsed;}finally{_loadingUi=false;}
            _currentPage=1;if(ConfigureFiltersSafe())LoadReport();
        }

        private bool ConfigureFiltersSafe()
        {
            try{ConfigureFilters();return true;}
            catch(Exception ex){MessageBox.Show(ex.Message,"Không thể tải bộ lọc báo cáo",MessageBoxButton.OK,MessageBoxImage.Warning);return false;}
        }

        private void ConfigureFilters()
        {
            _loadingUi=true;
            try
            {
                PanelNgay.Visibility=Visibility.Visible;PanelTrangThai.Visibility=Visibility.Visible;PanelPhu.Visibility=Visibility.Visible;
                PanelKhuVuc.Visibility=Visibility.Collapsed;PanelTang.Visibility=Visibility.Collapsed;TxtKhuVucLabel.Text="Khu vực";TxtTangLabel.Text="Tầng";
                CboTrangThai.ItemsSource=null;CboPhu.ItemsSource=null;CboKhuVuc.Items.Clear();CboTang.ItemsSource=null;
                string code=Code();
                if(code==MaBaoCao.Inventory)
                {
                    TxtNgayLabel.Text="Ngày cập nhật trạng thái";TxtTrangThaiLabel.Text="Trạng thái bản sách";TxtPhuLabel.Text="Thể loại";
                    CboTrangThai.ItemsSource=new[]{new Option(0,"Tất cả"),new Option(1,"Có sẵn"),new Option(2,"Đang mượn"),new Option(3,"Hư hỏng"),new Option(4,"Mất"),new Option(5,"Hủy")};
                    var cats=new List<Option>{new Option(0,"Tất cả thể loại")};cats.AddRange(_vm.LayTheLoai().Select(x=>new Option(x.Id,x.Text)));CboPhu.ItemsSource=cats;
                    CboKhuVuc.Items.Add(new AreaOption(string.Empty,"Tất cả khu vực"));foreach(var x in _vm.LayKhuVuc())CboKhuVuc.Items.Add(new AreaOption(x,ViTriSachDisplay.TenKhuVuc(x)));CboKhuVuc.SelectedIndex=0;
                    var floors=new List<Option>{new Option(0,"Tất cả")};floors.AddRange(_vm.LayTang().Select(x=>new Option(x,"Tầng "+x)));CboTang.ItemsSource=floors;CboTang.SelectedIndex=0;
                    PanelKhuVuc.Visibility=Visibility.Visible;PanelTang.Visibility=Visibility.Visible;
                    TxtFilterHint.Text="Khoảng ngày lọc theo ngày cập nhật trạng thái gần nhất; nếu chưa có lịch sử thì dùng ngày nhập sách.";
                }
                else if(code==MaBaoCao.Circulation)
                {
                    TxtNgayLabel.Text="Ngày mượn";TxtTrangThaiLabel.Text="Trạng thái lượt mượn";TxtPhuLabel.Text="Tình trạng khi trả";
                    CboTrangThai.ItemsSource=new[]{new Option(0,"Tất cả"),new Option(1,"Đang mượn"),new Option(2,"Đã trả"),new Option(3,"Quá hạn")};
                    CboPhu.ItemsSource=new[]{new Option(0,"Tất cả"),new Option(1,"Bình thường"),new Option(2,"Hư hỏng nhẹ"),new Option(3,"Hư hỏng nặng"),new Option(4,"Mất")};
                    TxtFilterHint.Text="Khoảng ngày lọc theo ngày mượn. Quá hạn của sách đã trả dùng ngày trả; sách chưa trả dùng ngày hiện tại.";
                }
                else if(code==MaBaoCao.Penalty)
                {
                    TxtNgayLabel.Text="Ngày phát sinh";TxtTrangThaiLabel.Text="Trạng thái thanh toán";TxtPhuLabel.Text="Loại phạt";
                    CboTrangThai.ItemsSource=new[]{new Option(0,"Tất cả"),new Option(1,"Chưa thanh toán"),new Option(2,"Đã thanh toán")};
                    CboPhu.ItemsSource=new[]{new Option(0,"Tất cả loại"),new Option(1,"Quá hạn"),new Option(2,"Hư hỏng nhẹ"),new Option(3,"Hư hỏng nặng"),new Option(4,"Mất sách")};
                    TxtFilterHint.Text="Khoản legacy thiếu bản sách vẫn được giữ và hiển thị rõ là dữ liệu cũ; không tạo lại trạng thái Đã miễn.";
                }
                else if(code==MaBaoCao.Reader)
                {
                    PanelNgay.Visibility=Visibility.Collapsed;TxtTrangThaiLabel.Text="Trạng thái độc giả";TxtPhuLabel.Text="Trạng thái thẻ";
                    CboTrangThai.ItemsSource=new[]{new Option(-1,"Tất cả"),new Option(1,"Đang hoạt động"),new Option(0,"Ngừng hoạt động")};
                    CboPhu.ItemsSource=new[]{new Option(-1,"Tất cả thẻ"),new Option(1,"Đang hoạt động"),new Option(0,"Bị khóa")};
                    TxtKhuVucLabel.Text="Sách đang mượn";CboKhuVuc.Items.Add("Tất cả");CboKhuVuc.Items.Add("Có");CboKhuVuc.Items.Add("Không");CboKhuVuc.SelectedIndex=0;PanelKhuVuc.Visibility=Visibility.Visible;
                    TxtTangLabel.Text="Phạt chưa thanh toán";CboTang.ItemsSource=new[]{new Option(-1,"Tất cả"),new Option(1,"Có"),new Option(0,"Không")};CboTang.SelectedIndex=0;PanelTang.Visibility=Visibility.Visible;
                    TxtFilterHint.Text="Số sách đang mượn và khoản phạt chưa thanh toán được tính trên toàn bộ hồ sơ của từng độc giả.";
                }
                else
                {
                    TxtNgayLabel.Text="Ngày nhập";PanelTrangThai.Visibility=Visibility.Collapsed;PanelPhu.Visibility=Visibility.Collapsed;
                    TxtFilterHint.Text="Khoảng ngày lọc theo ngày nhập; tìm theo mã phiếu, tên sách, nhà cung cấp hoặc người nhập.";
                }
                if(PanelTrangThai.Visibility==Visibility.Visible)CboTrangThai.SelectedIndex=0;
                if(PanelPhu.Visibility==Visibility.Visible)CboPhu.SelectedIndex=0;
                ConfigureColumns();
            }
            finally{_loadingUi=false;}
        }

        private void TxtSearch_TextChanged(object sender,TextChangedEventArgs e)
        {if(!IsLoaded||_loadingUi)return;_debounce.Stop();_debounce.Start();}
        private void Filter_Changed(object sender,SelectionChangedEventArgs e)
        {if(!IsLoaded||_loadingUi)return;_currentPage=1;LoadReport();}
        private void FilterDate_Changed(object sender,SelectionChangedEventArgs e)
        {
            if(!IsLoaded||_loadingUi)return;
            if(!ValidateDateRange())return;
            _currentPage=1;LoadReport();
        }

        private static void ConfigureReportDatePicker(DatePicker picker)
        {
            if(picker==null)return;
            DocGiaDialogUi.MakeDatePickerTextReadOnly(picker);
            picker.Loaded+=delegate
            {
                picker.ApplyTemplate();
                var textBox=picker.Template==null?null:picker.Template.FindName("PART_TextBox",picker) as DatePickerTextBox;
                if(textBox==null)return;
                textBox.AllowDrop=false;
                DataObject.AddPastingHandler(textBox,ReportDatePicker_Pasting);
            };
        }

        private static void ReportDatePicker_Pasting(object sender,DataObjectPastingEventArgs e)
        {e.CancelCommand();}

        private void ReportDatePicker_PreviewKeyDown(object sender,KeyEventArgs e)
        {
            if(e.Key!=Key.Delete&&e.Key!=Key.Back)return;
            var picker=sender as DatePicker;if(picker==null)return;
            picker.SelectedDate=null;e.Handled=true;
        }

        private bool ValidateDateRange()
        {
            bool invalid=PanelNgay.Visibility==Visibility.Visible&&DpTuNgay.SelectedDate.HasValue&&DpDenNgay.SelectedDate.HasValue&&DpTuNgay.SelectedDate.Value.Date>DpDenNgay.SelectedDate.Value.Date;
            TxtDateError.Visibility=invalid?Visibility.Visible:Visibility.Collapsed;
            return !invalid;
        }

        private BoLocBaoCao BuildFilter()
        {
            string code=Code();
            var f=new BoLocBaoCao{ReportCode=code,SearchText=TxtSearch.Text,TuNgay=DpTuNgay.SelectedDate,DenNgay=DpDenNgay.SelectedDate,PageNumber=_currentPage,PageSize=_pageSize};
            var status=CboTrangThai.SelectedItem as Option;var secondary=CboPhu.SelectedItem as Option;
            if(code==MaBaoCao.Reader){f.TrangThai=status==null?-1:status.Id;f.Phu=secondary==null?-1:secondary.Id;}
            else{f.TrangThai=status==null?0:status.Id;f.Phu=secondary==null?0:secondary.Id;}
            if(code==MaBaoCao.Inventory)
            {
                f.TheLoaiId=secondary!=null&&secondary.Id>0?(int?)secondary.Id:null;
                var area=CboKhuVuc.SelectedItem as AreaOption;f.KhuVuc=area==null?string.Empty:area.Code;
                var floor=CboTang.SelectedItem as Option;f.Tang=floor!=null&&floor.Id>0?(int?)floor.Id:null;
            }
            else if(code==MaBaoCao.Reader)
            {
                f.CoSachDangMuon=CboKhuVuc.SelectedIndex==1?1:CboKhuVuc.SelectedIndex==2?0:-1;
                var fine=CboTang.SelectedItem as Option;f.CoPhatChuaThanhToan=fine==null?-1:fine.Id;
            }
            return f;
        }

        private bool LoadReport()
        {
            if(!ValidateDateRange())return false;
            try
            {
                var result=_vm.TaiBaoCao(BuildFilter());_lastResult=result;
                GridData.ItemsSource=result.Page.Items.DefaultView;
                _pager.Update(result.Page);
                if(result.Page.TotalPages>0)_currentPage=result.Page.PageNumber;else _currentPage=1;
                RenderSummary(result.Summary);
                TxtTong.Text=result.Page.TotalItems==0?"0 kết quả":result.Page.TotalItems.ToString("N0",CultureInfo.GetCultureInfo("vi-VN"))+" dòng phù hợp";
                TxtThoiGian.Text="Cập nhật: "+DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                EmptyState.Visibility=result.Page.TotalItems==0?Visibility.Visible:Visibility.Collapsed;
                return true;
            }
            catch(Exception ex)
            {
                _lastResult=null;GridData.ItemsSource=null;_pager.Update(0,0,_pageSize,0);SummaryPanel.Children.Clear();
                TxtTong.Text="Không tải được báo cáo";TxtThoiGian.Text="";EmptyState.Visibility=Visibility.Visible;
                MessageBox.Show(ex.Message,"Không thể tải báo cáo",MessageBoxButton.OK,MessageBoxImage.Warning);return false;
            }
        }

        private void RenderSummary(IEnumerable<ChiSoBaoCao> metrics)
        {
            SummaryPanel.Children.Clear();
            var list=(metrics??Enumerable.Empty<ChiSoBaoCao>()).ToList();
            int count=Math.Max(1,list.Count);
            SummaryPanel.Columns=count;
            SummaryPanel.MinWidth=count*118;

            foreach(var metric in list)
            {
                var palette=MetricColors(metric.Label);
                var body=new Grid();
                body.RowDefinitions.Add(new RowDefinition{Height=new GridLength(3)});
                body.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});

                var accent=new Border
                {
                    Background=Brush(palette.Accent),
                    CornerRadius=new CornerRadius(7,7,0,0)
                };
                body.Children.Add(accent);

                var stack=new StackPanel
                {
                    HorizontalAlignment=HorizontalAlignment.Stretch,
                    VerticalAlignment=VerticalAlignment.Center,
                    Margin=new Thickness(6,4,6,5)
                };
                stack.Children.Add(new TextBlock
                {
                    Text=metric.Label,
                    FontSize=10.5,
                    FontWeight=FontWeights.SemiBold,
                    Foreground=Brush("#667085"),
                    TextAlignment=TextAlignment.Center,
                    HorizontalAlignment=HorizontalAlignment.Stretch,
                    TextWrapping=TextWrapping.Wrap,
                    LineHeight=13
                });
                stack.Children.Add(new TextBlock
                {
                    Text=metric.DisplayValue,
                    FontSize=metric.IsMoney?14.5:18,
                    FontWeight=FontWeights.Bold,
                    Foreground=Brush(palette.Accent),
                    Margin=new Thickness(0,3,0,0),
                    TextAlignment=TextAlignment.Center,
                    HorizontalAlignment=HorizontalAlignment.Stretch,
                    TextTrimming=TextTrimming.None
                });
                Grid.SetRow(stack,1);
                body.Children.Add(stack);

                SummaryPanel.Children.Add(new Border
                {
                    Child=body,
                    Height=70,
                    Margin=new Thickness(3),
                    Background=Brush(palette.Background),
                    BorderBrush=Brush("#E4E7EC"),
                    BorderThickness=new Thickness(1),
                    CornerRadius=new CornerRadius(7)
                });
            }
        }

        private static MetricPalette MetricColors(string label)
        {
            switch((label??string.Empty).Trim())
            {
                // Tổng quan / màu trung tính theo ý nghĩa nghiệp vụ.
                case "Tổng bản":
                case "Tổng phiếu mượn":
                case "Tổng khoản phạt":
                case "Tổng độc giả":
                case "Số phiếu nhập":
                    return new MetricPalette("#2F6BFF","#F5F8FF");

                // Trạng thái tích cực / hoàn tất.
                case "Có sẵn":
                case "Đã trả":
                case "Đã thanh toán":
                case "Đang hoạt động":
                    return new MetricPalette("#1F9D68","#F1FBF6");

                // Lưu thông / giá trị đã thu / còn sử dụng được.
                case "Còn sử dụng được":
                case "Tổng bản đã mượn":
                case "Tiền đã thanh toán":
                case "Tổng bản đã nhập":
                    return new MetricPalette("#0E9384","#EFFCF9");

                // Giao dịch đang diễn ra / chỉ số phân loại.
                case "Đang mượn":
                case "Đang có sách mượn":
                case "Tổng tiền phát sinh":
                case "Số đầu sách":
                    return new MetricPalette("#6C5CE7","#F7F5FF");

                // Cảnh báo cần theo dõi.
                case "Hư hỏng":
                case "Quá hạn":
                case "Chưa thanh toán":
                    return new MetricPalette("#E98A15","#FFF8EB");

                // Sự cố nghiêm trọng / công nợ chưa thu.
                case "Mất":
                case "Tiền chưa thanh toán":
                    return new MetricPalette("#D92D20","#FFF5F5");

                // Cần chú ý nhưng không dùng đỏ đậm.
                case "Có phạt chưa thanh toán":
                    return new MetricPalette("#D85A30","#FFF4ED");

                // Trạng thái không còn hoạt động / hủy.
                case "Hủy":
                case "Ngừng hoạt động":
                    return new MetricPalette("#667085","#F8F9FB");

                // Giá trị tài chính / tài sản.
                case "Tổng giá trị tài sản":
                case "Tổng giá trị nhập":
                    return new MetricPalette("#A66F00","#FFFAEB");

                default:
                    return new MetricPalette("#2F6BFF","#F8FAFC");
            }
        }

        private void ConfigureColumns()
        {
            GridData.Columns.Clear();
            string code=Code();
            if(code==MaBaoCao.Inventory)
            {
                AddColumn("Mã bản","MaBanSach",100);AddColumn("Barcode","MaVach",115);AddColumn("Tên sách","TenDauSach",230);AddColumn("Thể loại","TheLoai",145);AddColumn("Vị trí","ViTri",290);AddMoneyColumn("Giá trị","GiaTriBanSach",115);AddColumn("Trạng thái","TrangThaiHienThi",115);AddDateColumn("Ngày cập nhật","NgayCapNhatTrangThai",125);AddColumn("Tình trạng trả gần nhất","TinhTrangKhiTraGanNhat",155);AddColumn("Lý do / Ghi chú","LyDoGhiChuGanNhat",230);
            }
            else if(code==MaBaoCao.Circulation)
            {
                AddColumn("Mã phiếu","MaPhieuMuon",105);AddColumn("Độc giả","DocGia",155);AddColumn("Số thẻ","SoThe",105);AddColumn("Mã bản","MaBanSach",100);AddColumn("Tên sách","TenDauSach",230);AddDateColumn("Ngày mượn","NgayMuon",105);AddDateColumn("Hạn trả","HanTra",105);AddDateColumn("Ngày trả","NgayTra",110);AddColumn("Quá hạn","SoNgayQuaHan",80);AddColumn("Tình trạng khi trả","TinhTrangKhiTraHienThi",150);
            }
            else if(code==MaBaoCao.Penalty)
            {
                AddColumn("Mã phạt","MaKhoanPhat",110);AddColumn("Độc giả","DocGia",150);AddColumn("Sách","TenDauSach",220);AddColumn("Mã bản","MaBanSach",105);AddColumn("Loại phạt","LoaiPhatHienThi",135);AddDateColumn("Ngày phát sinh","NgayPhat",115);AddMoneyColumn("Số tiền","SoTien",115);AddColumn("Trạng thái","TrangThaiHienThi",130);AddDateColumn("Ngày thanh toán","NgayThanhToan",125);
            }
            else if(code==MaBaoCao.Reader)
            {
                AddColumn("Mã độc giả","MaDocGia",105);AddColumn("Họ tên","HoTen",180);AddColumn("Số thẻ","SoThe",105);AddDateColumn("Ngày hết hạn","NgayHetHan",110);AddColumn("Trạng thái độc giả","TrangThaiDocGia",140);AddColumn("Trạng thái thẻ","TrangThaiThe",125);AddColumn("Sách đang mượn","SoSachDangMuon",115);AddColumn("Phạt chưa thanh toán","SoKhoanPhatChuaThanhToan",145);AddMoneyColumn("Tiền chưa thanh toán","TongTienChuaThanhToan",145);
            }
            else
            {
                AddColumn("Mã phiếu","MaPhieuNhap",110);AddDateColumn("Ngày nhập","NgayNhap",105);AddColumn("Nhà cung cấp","NhaCungCap",160);AddColumn("Tên sách","TenDauSach",230);AddColumn("Số lượng","SoLuong",80);AddMoneyColumn("Đơn giá","DonGia",110);AddMoneyColumn("Thành tiền","ThanhTien",125);AddColumn("Người nhập","NguoiNhap",140);
            }
        }
        private void AddColumn(string header,string path,double width)
        {GridData.Columns.Add(new DataGridTextColumn{Header=header,Binding=new Binding(path),Width=new DataGridLength(width)});}
        private void AddDateColumn(string header,string path,double width)
        {GridData.Columns.Add(new DataGridTextColumn{Header=header,Binding=new Binding(path){StringFormat="dd/MM/yyyy"},Width=new DataGridLength(width)});}
        private void AddMoneyColumn(string header,string path,double width)
        {GridData.Columns.Add(new DataGridTextColumn{Header=header,Binding=new Binding(path){StringFormat="{0:#,##0} đ"},Width=new DataGridLength(width)});}

        private void BtnXuatExcel_Click(object sender,RoutedEventArgs e){Export(true);}
        private void BtnXemBaoCao_Click(object sender,RoutedEventArgs e){if(!ValidateDateRange())return;var filter=BuildFilter();XemTruocBaoCaoWindow.Open(Window.GetWindow(this),filter,ReportTitle(),DescribeFilters(filter));}
        private void Export(bool excel)
        {
            if(!ValidateDateRange())return;
            try
            {
                var filter=BuildFilter();var result=_vm.XuatBaoCao(filter);
                if(result.Items==null||result.Items.Rows.Count==0){MessageBox.Show("Không có dữ liệu phù hợp để xuất.","Xuất báo cáo");return;}
                string extension=excel?".xlsx":".csv";
                var dialog=new SaveFileDialog{Filter=excel?"Tệp Excel (*.xlsx)|*.xlsx":"Tệp CSV (*.csv)|*.csv",FileName=ExportFilePrefix()+"_"+DateTime.Now.ToString("yyyyMMdd")+extension};
                if(dialog.ShowDialog()!=true)return;
                var table=PrepareExportTable(DisplayMetadata.ExportTable(result.Items));var filters=DescribeFilters(filter);var summary=result.Summary.Select(x=>x.Label+": "+x.DisplayValue).ToList();
                if(excel)ExcelExportService.Export(table,dialog.FileName,ReportTitle(),filters,summary);
                else ExportCsv(table,dialog.FileName,ReportTitle(),filters,summary);
                MessageBox.Show("Đã xuất "+result.Items.Rows.Count.ToString("N0",CultureInfo.GetCultureInfo("vi-VN"))+" dòng theo bộ lọc hiện tại.","Xuất báo cáo",MessageBoxButton.OK,MessageBoxImage.Information);
            }
            catch(Exception ex){MessageBox.Show("Không xuất được báo cáo.\n"+ex.Message,"Xuất báo cáo",MessageBoxButton.OK,MessageBoxImage.Warning);}
        }

        private List<string> DescribeFilters(BoLocBaoCao f)
        {
            var lines=new List<string>();
            if(!string.IsNullOrWhiteSpace(f.SearchText))lines.Add("Tìm kiếm: "+f.SearchText.Trim());
            if(f.TuNgay.HasValue)lines.Add("Từ ngày: "+f.TuNgay.Value.ToString("dd/MM/yyyy"));
            if(f.DenNgay.HasValue)lines.Add("Đến ngày: "+f.DenNgay.Value.ToString("dd/MM/yyyy"));
            if(PanelTrangThai.Visibility==Visibility.Visible&&CboTrangThai.SelectedItem is Option)lines.Add(TxtTrangThaiLabel.Text+": "+((Option)CboTrangThai.SelectedItem).Text);
            if(PanelPhu.Visibility==Visibility.Visible&&CboPhu.SelectedItem is Option)lines.Add(TxtPhuLabel.Text+": "+((Option)CboPhu.SelectedItem).Text);
            if(PanelKhuVuc.Visibility==Visibility.Visible&&CboKhuVuc.SelectedIndex>0)lines.Add(TxtKhuVucLabel.Text+": "+Convert.ToString(CboKhuVuc.SelectedItem));
            if(PanelTang.Visibility==Visibility.Visible&&CboTang.SelectedItem is Option)
            {
                var option=(Option)CboTang.SelectedItem;
                if((Code()==MaBaoCao.Inventory&&option.Id>0)||(Code()!=MaBaoCao.Inventory&&option.Id!=-1))lines.Add(TxtTangLabel.Text+": "+option.Text);
            }
            if(lines.Count==0)lines.Add("Không áp dụng bộ lọc bổ sung");
            return lines;
        }

        private string ExportFilePrefix()
        {
            switch(Code())
            {
                case MaBaoCao.Inventory:return "BaoCaoTinhTrangKho";
                case MaBaoCao.Circulation:return "BaoCaoMuonTra";
                case MaBaoCao.Penalty:return "BaoCaoKhoanPhat";
                case MaBaoCao.Reader:return "BaoCaoDocGia";
                default:return "BaoCaoNhapSach";
            }
        }

        internal static DataTable PrepareExportTable(DataTable source)
        {
            var result=new DataTable();
            foreach(DataColumn c in source.Columns)result.Columns.Add(c.ColumnName,IsMoneyColumn(c.ColumnName)?typeof(string):c.DataType);
            foreach(DataRow row in source.Rows)
            {
                var values=new object[source.Columns.Count];
                for(int i=0;i<source.Columns.Count;i++)
                {
                    object value=row[i];
                    if(value!=DBNull.Value&&IsMoneyColumn(source.Columns[i].ColumnName))value=Convert.ToDecimal(value).ToString("N0",CultureInfo.GetCultureInfo("vi-VN"))+" VNĐ";
                    values[i]=value;
                }
                result.Rows.Add(values);
            }
            return result;
        }
        private static bool IsMoneyColumn(string name)
        {
            string text=(name??string.Empty).ToLowerInvariant();
            return text.Contains("tiền")||text.Contains("giá trị")||text.Contains("đơn giá")||text.Contains("thành tiền")||text.Contains("bồi thường")||text.Contains("mức phạt")||text.Contains("tổng thu");
        }

        private static void ExportCsv(DataTable table,string path,string title,IEnumerable<string> filters,IEnumerable<string> summary)
        {
            var text=new StringBuilder();
            text.AppendLine(CsvCell("HỆ THỐNG QUẢN LÝ THƯ VIỆN ĐẠI HỌC QUỐC GIA"));
            text.AppendLine(CsvCell(title.ToUpperInvariant()));
            text.AppendLine(CsvCell("Thời gian xuất: "+DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
            text.AppendLine(CsvCell("Bộ lọc: "+string.Join(" | ",filters??Enumerable.Empty<string>())));
            text.AppendLine(CsvCell("Tổng quan: "+string.Join(" | ",summary??Enumerable.Empty<string>())));
            text.AppendLine();
            text.AppendLine(string.Join(",",table.Columns.Cast<DataColumn>().Select(x=>CsvCell(x.ColumnName))));
            foreach(DataRow row in table.Rows)text.AppendLine(string.Join(",",row.ItemArray.Select(CsvCell)));
            File.WriteAllText(path,text.ToString(),new UTF8Encoding(true));
        }
        private static string CsvCell(object value)
        {string s=value is DateTime?((DateTime)value).ToString("dd/MM/yyyy HH:mm"):Convert.ToString(value,CultureInfo.GetCultureInfo("vi-VN"))??string.Empty;if(s.Length>0&&"=+-@\t\r".IndexOf(s[0])>=0)s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}
        private static Brush Brush(string value){return (Brush)new BrushConverter().ConvertFromString(value);}
    }
}


