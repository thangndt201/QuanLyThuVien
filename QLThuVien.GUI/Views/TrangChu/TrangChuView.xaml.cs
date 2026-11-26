using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using QLThuVien.BUS.TrangChu;
using QLThuVien.ET.TrangChu;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Views.DungChung;
using QLThuVien.GUI.Views.TaiKhoan;

namespace QLThuVien.GUI.Views.TrangChu
{
    public partial class TrangChuView : UserControl, IHienThiAnhDaiDien
    {
        /// <summary>Hiện ảnh đại diện trong banner chào mừng; avatar = null thì quay về biểu tượng mặc định.</summary>
        public void ApplyAvatar(Brush avatar)
        {
            if (avatar != null)
            {
                HomeAvatar.CornerRadius = new CornerRadius(HomeAvatar.Width / 2);
                HomeAvatar.Background = avatar;
                HomeAvatarGlyph.Visibility = Visibility.Collapsed;
            }
            else
            {
                HomeAvatar.CornerRadius = new CornerRadius(14);
                HomeAvatar.Background = (Brush)new BrushConverter().ConvertFrom("#30FFFFFF");
                HomeAvatarGlyph.Visibility = Visibility.Visible;
            }
        }

        /// <summary>Phat ra khi nguoi dung gui cau hoi AI tu trang chu.</summary>
        public event Action<string> YeuCauTraCuu;

        /// <summary>Phát ra khi bấm "Xem tất cả" / "Mở màn hình" trên một thẻ (tham số là Tag menu: MuonTraWorkspace, KhoanPhat...).</summary>
        public event Action<string> YeuCauMoTrang;

        private readonly TrangChuBUS _dal = new TrangChuBUS();
        private List<MucMuonTheoThang> _duLieuBieuDoDuong = new List<MucMuonTheoThang>();
        private int _soThangBieuDo = 6;   // khoảng thời gian của biểu đồ đường (người dùng chọn 3 / 6 / 12 tháng)
        private int _chartLoadVersion;
        private List<ThongBaoItem> _thongBao = new List<ThongBaoItem>();

        public class PhieuMuonItem
        {
            public string MaPhieuMuon { get; set; }
            public string TenSach { get; set; }
            public DateTime NgayMuon { get; set; }
            public DateTime HanTra { get; set; }
            public string TrangThai { get; set; }
            public Brush MauTrangThai { get; set; }
        }

        public class ThongBaoItem
        {
            public string TieuDe { get; set; }
            public DateTime ThoiGian { get; set; }
            public string Loai { get; set; }
            public Brush MauCham { get; set; }
            public Brush MauNen { get; set; }
            public string BieuTuong { get; set; }
            public string ThoiGianTuongDoi { get; set; }
            public string LoaiHienThi { get; set; }
        }

        private static readonly Brush[] BangMauTheLoai =
        {
            (Brush)new BrushConverter().ConvertFrom("#2F6FED"),
            (Brush)new BrushConverter().ConvertFrom("#16A34A"),
            (Brush)new BrushConverter().ConvertFrom("#F59E0B"),
            (Brush)new BrushConverter().ConvertFrom("#7C3AED"),
            (Brush)new BrushConverter().ConvertFrom("#DC2626"),
        };

        public TrangChuView()
        {
            InitializeComponent();
            Loaded += TrangChuView_Loaded;
            CanvasBieuDoDuong.SizeChanged += (s, e) => VeBieuDoDuong(_duLieuBieuDoDuong);
        }

        private async void TrangChuView_Loaded(object sender, RoutedEventArgs e)
        {
            await NapDuLieuAsync();
        }

        private void HienThiGiaTriMacDinh()
        {
            TxtTongDauSach.Text = "0";
            TxtDocGiaHoatDong.Text = "0";
            TxtPhieuMuonHomNay.Text = "0";
            TxtQuaHan.Text = "0";

            ListPhieuMuonGanDay.ItemsSource = null;
            ListSachQuaHan.ItemsSource = null;
            ListThongBao.ItemsSource = null;
            TxtSoThongBao.Text = "0";
            CanvasBieuDoDuong.Children.Clear();
            CanvasBieuDoTron.Children.Clear();
            ListChuThichTheLoai.ItemsSource = null;
        }

        private async Task NapDuLieuAsync()
        {
            int soThang = _soThangBieuDo;
            int chartVersion = ++_chartLoadVersion;
            try
            {
                var (tongQuan, phieuMuonGanDay, sachQuaHan, thongBao, muonTheoThang, tyLeTheLoai) =
                    await Task.Run(() => (_dal.LayThongKeTongQuan(), _dal.LayPhieuMuonGanDay(5),
                        _dal.LaySachQuaHan(5), _dal.LayThongBaoGanDay(),
                        _dal.LayMuonTheoThang(soThang), _dal.LayTyLeMuonTheoTheLoai(5)));
                if (!IsLoaded) return;

                TxtTongDauSach.Text = tongQuan.TongDauSach.ToString("N0");
                TxtDocGiaHoatDong.Text = tongQuan.DocGiaHoatDong.ToString("N0");
                TxtPhieuMuonHomNay.Text = tongQuan.PhieuMuonHomNay.ToString("N0");
                TxtQuaHan.Text = tongQuan.SoLuotQuaHan.ToString("N0");

                ListPhieuMuonGanDay.ItemsSource = phieuMuonGanDay.Select(x => new PhieuMuonItem
                {
                    MaPhieuMuon = x.MaPhieuMuon,
                    TenSach = x.TenSach,
                    NgayMuon = x.NgayMuon,
                    HanTra = x.HanTra,
                    TrangThai = x.TrangThai,
                    MauTrangThai = x.TrangThai == "Quá hạn"
                        ? (Brush)new BrushConverter().ConvertFrom("#DC2626")
                        : (Brush)new BrushConverter().ConvertFrom("#16A34A")
                }).ToList();

                ListSachQuaHan.ItemsSource = sachQuaHan;
                TxtKhongQuaHan.Visibility = sachQuaHan.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                // Thông báo lấy từ số liệu thật (xem TrangChuDAL.LayThongBaoGanDay): quá hạn, khoản phạt, thẻ hết hạn, sách sắp đến hạn...
                _thongBao = thongBao.Take(5).Select(x => new ThongBaoItem
                {
                    TieuDe = x.TieuDe,
                    ThoiGian = x.ThoiGian,
                    Loai = x.Loai,
                    LoaiHienThi = x.Loai == "warning" ? "Lưu ý" : x.Loai == "success" ? "Cập nhật" : "Thông tin",
                    MauCham = MauTheoLoaiThongBao(x.Loai),
                    MauNen = (Brush)new BrushConverter().ConvertFrom(x.Loai == "warning" ? "#FFF4E0" : x.Loai == "success" ? "#E7F8EE" : "#E8F0FE"),
                    BieuTuong = x.Loai == "warning" ? "" : x.Loai == "success" ? "" : "",
                    ThoiGianTuongDoi = TuongDoi(x.ThoiGian)
                }).ToList();
                ListThongBao.ItemsSource = _thongBao;
                TxtSoThongBao.Text = _thongBao.Count(x => x.Loai != "success").ToString();

                if (chartVersion == _chartLoadVersion)
                {
                    _duLieuBieuDoDuong = muonTheoThang;
                    VeBieuDoDuong(muonTheoThang);
                }
                VeBieuDoTron(tyLeTheLoai);
            }
            catch (Exception ex)
            {
                if (!IsLoaded) return;
                HienThiGiaTriMacDinh();
                MessageBox.Show(
                    "Không thể đọc dữ liệu Trang chủ.\n\n" +
                    "Chi tiết: " + ex.Message,
                    "Lỗi tải dữ liệu", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private Brush MauTheoLoaiThongBao(string loai)
        {
            switch (loai)
            {
                case "warning": return (Brush)new BrushConverter().ConvertFrom("#F59E0B");
                case "success": return (Brush)new BrushConverter().ConvertFrom("#16A34A");
                default: return (Brush)new BrushConverter().ConvertFrom("#2F6FED");
            }
        }

        /// <summary>Đổi khoảng thời gian (3 / 6 / 12 tháng) của biểu đồ đường rồi nạp lại dữ liệu.</summary>
        private async void CboKhoangThang_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!IsLoaded) return;
            var item = CboKhoangThang.SelectedItem as ComboBoxItem;
            int soThang;
            if (item == null || !int.TryParse(Convert.ToString(item.Tag), out soThang) || soThang == _soThangBieuDo) return;
            _soThangBieuDo = soThang;
            int chartVersion = ++_chartLoadVersion;
            TxtPhuDeBieuDoDuong.Text = "Số phiếu mượn " + soThang + " tháng gần nhất";
            try
            {
                var du = await Task.Run(() => _dal.LayMuonTheoThang(soThang));
                if (chartVersion != _chartLoadVersion || !IsLoaded) return;
                _duLieuBieuDoDuong = du;
                VeBieuDoDuong(du);
            }
            catch (Exception) { }
        }

        // Làm tròn bước chia trục tung về số "đẹp" (1, 2, 5, 10, 20, 50...).
        private static int BuocChiaDep(double toiThieu)
        {
            if (toiThieu <= 1) return 1;
            double luyThua = Math.Pow(10, Math.Floor(Math.Log10(toiThieu)));
            foreach (double h in new[] { 1.0, 2.0, 5.0, 10.0 })
                if (h * luyThua >= toiThieu) return (int)(h * luyThua);
            return (int)(10 * luyThua);
        }

        private static Brush Mau(string hex) { return (Brush)new BrushConverter().ConvertFrom(hex); }

        /// <summary>Vẽ biểu đồ đường mềm (đường cong), có nhãn trục tung, vùng tô mờ, số liệu trên từng điểm và tooltip khi rê chuột.</summary>
        private void VeBieuDoDuong(List<MucMuonTheoThang> duLieu)
        {
            CanvasBieuDoDuong.Children.Clear();
            if (duLieu == null || duLieu.Count == 0) return;

            double rong = CanvasBieuDoDuong.ActualWidth;
            double cao = CanvasBieuDoDuong.ActualHeight;
            if (rong <= 0 || cao <= 0) return;

            double leTren = 26, leDuoi = 24, leTrai = 34, lePhai = 18;
            double rongVe = rong - leTrai - lePhai;
            double caoVe = cao - leTren - leDuoi;
            if (rongVe <= 0 || caoVe <= 0) return;

            int maxGiaTri = Math.Max(1, duLieu.Max(x => x.SoLuotMuon));
            int buoc = BuocChiaDep(maxGiaTri * 1.1 / 3.0);
            int dinhTruc = buoc * 3;                 // 4 vạch: 0, buoc, 2*buoc, 3*buoc
            int soDiem = duLieu.Count;
            double khoangCach = soDiem > 1 ? rongVe / (soDiem - 1) : 0;
            double yDay = leTren + caoVe;

            // Lưới ngang + nhãn trục tung
            for (int g = 0; g <= 3; g++)
            {
                double yl = leTren + caoVe * (3 - g) / 3.0;
                CanvasBieuDoDuong.Children.Add(new Line
                {
                    X1 = leTrai, X2 = leTrai + rongVe, Y1 = yl, Y2 = yl,
                    Stroke = Mau(g == 0 ? "#D5DCE8" : "#E8EDF5"), StrokeThickness = 1,
                    StrokeDashArray = g == 0 ? null : new DoubleCollection { 3, 3 }
                });
                var nhanY = new TextBlock { Text = (g * buoc).ToString(), FontSize = 10, Foreground = Mau("#9AA4B5") };
                nhanY.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(nhanY, leTrai - 8 - nhanY.DesiredSize.Width);
                Canvas.SetTop(nhanY, yl - nhanY.DesiredSize.Height / 2);
                CanvasBieuDoDuong.Children.Add(nhanY);
            }

            var diem = new List<Point>();
            for (int i = 0; i < soDiem; i++)
            {
                double x = soDiem > 1 ? leTrai + i * khoangCach : leTrai + rongVe / 2;
                double y = yDay - duLieu[i].SoLuotMuon / (double)dinhTruc * caoVe;
                diem.Add(new Point(x, y));
            }

            // Đường cong mềm: tiếp tuyến nằm ngang tại từng điểm nên đường không bao giờ vọt qua đỉnh hay chìm xuống dưới trục.
            Func<bool, PathFigure> taoHinh = (khep) =>
            {
                var hinh = new PathFigure { StartPoint = khep ? new Point(diem[0].X, yDay) : diem[0], IsClosed = khep, IsFilled = khep };
                if (khep) hinh.Segments.Add(new LineSegment(diem[0], false));
                for (int i = 1; i < diem.Count; i++)
                {
                    double dx = (diem[i].X - diem[i - 1].X) * 0.5;
                    hinh.Segments.Add(new BezierSegment(new Point(diem[i - 1].X + dx, diem[i - 1].Y), new Point(diem[i].X - dx, diem[i].Y), diem[i], false));
                }
                if (khep) hinh.Segments.Add(new LineSegment(new Point(diem[diem.Count - 1].X, yDay), false));
                return hinh;
            };

            if (diem.Count > 1)
            {
                var hinhVung = new PathGeometry(); hinhVung.Figures.Add(taoHinh(true));
                CanvasBieuDoDuong.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = hinhVung,
                    Fill = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#402F6FED"), (Color)ColorConverter.ConvertFromString("#052F6FED"), 90)
                });
                var hinhDuong = new PathGeometry(); hinhDuong.Figures.Add(taoHinh(false));
                CanvasBieuDoDuong.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = hinhDuong, Stroke = Mau("#2F6FED"), StrokeThickness = 3,
                    StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
                });
            }

            for (int i = 0; i < soDiem; i++)
            {
                double x = diem[i].X, y = diem[i].Y;
                bool cuoi = i == soDiem - 1;   // tháng hiện tại được nhấn mạnh
                string tip = duLieu[i].NhanThang + ": " + duLieu[i].SoLuotMuon + " phiếu mượn";

                if (cuoi)
                {
                    var quang = new Ellipse { Width = 20, Height = 20, Fill = Mau("#332F6FED"), IsHitTestVisible = false };
                    Canvas.SetLeft(quang, x - 10); Canvas.SetTop(quang, y - 10);
                    CanvasBieuDoDuong.Children.Add(quang);
                }
                var cham = new Ellipse
                {
                    Width = cuoi ? 11 : 9, Height = cuoi ? 11 : 9,
                    Fill = cuoi ? Mau("#2F6FED") : Brushes.White,
                    Stroke = cuoi ? Brushes.White : Mau("#2F6FED"), StrokeThickness = 2,
                    ToolTip = tip, Cursor = Cursors.Hand
                };
                Canvas.SetLeft(cham, x - cham.Width / 2); Canvas.SetTop(cham, y - cham.Height / 2);
                CanvasBieuDoDuong.Children.Add(cham);

                // Số liệu trên điểm: canh giữa theo điểm, luôn nằm trong khung
                var giaTri = new TextBlock
                {
                    Text = duLieu[i].SoLuotMuon.ToString(), FontSize = 11, FontWeight = FontWeights.SemiBold,
                    Foreground = Mau(cuoi ? "#1D4ED8" : "#475569"), IsHitTestVisible = false
                };
                giaTri.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(giaTri, Math.Max(0, Math.Min(rong - giaTri.DesiredSize.Width, x - giaTri.DesiredSize.Width / 2)));
                Canvas.SetTop(giaTri, Math.Max(0, y - 22));
                CanvasBieuDoDuong.Children.Add(giaTri);

                var nhan = new TextBlock { Text = duLieu[i].NhanThang, FontSize = 10.5, Foreground = Mau(cuoi ? "#1D4ED8" : "#6B7280"), FontWeight = cuoi ? FontWeights.SemiBold : FontWeights.Normal };
                nhan.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                Canvas.SetLeft(nhan, Math.Max(0, Math.Min(rong - nhan.DesiredSize.Width, x - nhan.DesiredSize.Width / 2)));
                Canvas.SetTop(nhan, yDay + 6);
                CanvasBieuDoDuong.Children.Add(nhan);
            }
        }

        /// <summary>Ve bieu do tron (dang donut) the hien ty le muon theo the loai.</summary>
        private void VeBieuDoTron(List<TyLeTheLoai> duLieu)
        {
            CanvasBieuDoTron.Children.Clear();
            ListChuThichTheLoai.ItemsSource = null;
            if (duLieu == null || duLieu.Count == 0) return;

            double kichThuoc = 130, banKinh = 60;
            var tam = new Point(kichThuoc / 2, kichThuoc / 2);
            double gocBatDau = -90;

            int tongSoLuot = duLieu.Sum(x => x.SoLuot);
            if (tongSoLuot == 0) return;

            var chuThich = new List<object>();

            for (int i = 0; i < duLieu.Count; i++)
            {
                double tyLe = duLieu[i].SoLuot / (double)tongSoLuot;
                double gocQuet = tyLe * 360;
                Brush mau = BangMauTheLoai[i % BangMauTheLoai.Length];

                var mieng = TaoMiengBanhDonut(tam, banKinh, gocBatDau, gocQuet, mau);
                CanvasBieuDoTron.Children.Add(mieng);

                chuThich.Add(new
                {
                    NhanChuThich = $"{duLieu[i].TenTheLoai} ({duLieu[i].TyLePhanTram:0.#}%)",
                    MauSac = mau
                });

                gocBatDau += gocQuet;
            }

            ListChuThichTheLoai.ItemsSource = chuThich;

            // Tổng số lượt ở giữa vòng donut.
            var tong = new TextBlock { Text = tongSoLuot.ToString("N0"), FontSize = 20, FontWeight = FontWeights.Bold, Foreground = (Brush)new BrushConverter().ConvertFrom("#0F2748"), TextAlignment = TextAlignment.Center, Width = kichThuoc };
            var cap = new TextBlock { Text = "lượt mượn", FontSize = 10.5, Foreground = (Brush)new BrushConverter().ConvertFrom("#6B7280"), TextAlignment = TextAlignment.Center, Width = kichThuoc };
            Canvas.SetLeft(tong, 0); Canvas.SetTop(tong, kichThuoc / 2 - 20);
            Canvas.SetLeft(cap, 0); Canvas.SetTop(cap, kichThuoc / 2 + 4);
            CanvasBieuDoTron.Children.Add(tong); CanvasBieuDoTron.Children.Add(cap);
        }

        private Path TaoMiengBanhDonut(Point tam, double banKinh, double gocBatDauDo, double gocQuetDo, Brush mau)
        {
            double doSangRadian = Math.PI / 180.0;
            double goc1 = gocBatDauDo * doSangRadian;
            double goc2 = (gocBatDauDo + gocQuetDo) * doSangRadian;

            double banKinhTrong = banKinh * 0.55;

            Point diemNgoai1 = new Point(tam.X + banKinh * Math.Cos(goc1), tam.Y + banKinh * Math.Sin(goc1));
            Point diemNgoai2 = new Point(tam.X + banKinh * Math.Cos(goc2), tam.Y + banKinh * Math.Sin(goc2));
            Point diemTrong1 = new Point(tam.X + banKinhTrong * Math.Cos(goc2), tam.Y + banKinhTrong * Math.Sin(goc2));
            Point diemTrong2 = new Point(tam.X + banKinhTrong * Math.Cos(goc1), tam.Y + banKinhTrong * Math.Sin(goc1));

            bool gocLon = gocQuetDo > 180;

            var figure = new System.Windows.Media.PathFigure { StartPoint = diemNgoai1, IsClosed = true };
            figure.Segments.Add(new System.Windows.Media.ArcSegment(diemNgoai2, new Size(banKinh, banKinh), 0, gocLon, System.Windows.Media.SweepDirection.Clockwise, true));
            figure.Segments.Add(new System.Windows.Media.LineSegment(diemTrong1, true));
            figure.Segments.Add(new System.Windows.Media.ArcSegment(diemTrong2, new Size(banKinhTrong, banKinhTrong), 0, gocLon, System.Windows.Media.SweepDirection.Counterclockwise, true));

            var geometry = new System.Windows.Media.PathGeometry();
            geometry.Figures.Add(figure);

            return new Path { Data = geometry, Fill = mau };
        }

        private static string TuongDoi(DateTime t)
        {
            int ngay = (DateTime.Today - t.Date).Days;
            if (ngay <= 0) return "Hôm nay";
            if (ngay == 1) return "Hôm qua";
            if (ngay < 30) return ngay + " ngày trước";
            return (ngay / 30) + " tháng trước";
        }

        private void MoTrang(string key) { var h = YeuCauMoTrang; if (h != null) h(key); }
        private void XemTatCaMuonTra_Click(object sender, RoutedEventArgs e) { MoTrang("MuonTraWorkspace"); }
        private void XemTatCaQuaHan_Click(object sender, RoutedEventArgs e) { MoTrang("MuonTraWorkspace"); }

        private void XemTatCaThongBao_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new DetailDialog(this, "Tất cả thông báo", _thongBao.Count + " thông báo", null);
            var section = dialog.Section("THÔNG BÁO HỆ THỐNG");
            if (_thongBao.Count == 0) section.Children.Add(DetailUi.Value("Hiện chưa có thông báo nào."));
            foreach (var tb in _thongBao)
            {
                var card = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
                card.Children.Add(new TextBlock { Text = tb.TieuDe, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
                card.Children.Add(new TextBlock { Text = tb.ThoiGian.ToString("dd/MM/yyyy") + "  •  " + tb.ThoiGianTuongDoi, Foreground = tb.MauCham, FontSize = 11.5, Margin = new Thickness(0, 3, 0, 0) });
                section.Children.Add(DetailUi.Card(card));
            }
            dialog.ShowDialog();
        }

        private static object Du(object sender) { var fe = sender as FrameworkElement; return fe == null ? null : fe.DataContext; }

        private void PhieuMuonItem_Click(object sender, MouseButtonEventArgs e)
        {
            var x = Du(sender) as PhieuMuonItem; if (x == null) return;
            var dialog = new DetailDialog(this, "Chi tiết phiếu mượn", x.MaPhieuMuon, x.TrangThai);
            var info = dialog.Section("THÔNG TIN PHIẾU MƯỢN");
            info.Children.Add(DetailUi.Field("Sách", x.TenSach));
            info.Children.Add(DetailUi.Pair("Ngày mượn", x.NgayMuon.ToString("dd/MM/yyyy"), "Hạn trả", x.HanTra.ToString("dd/MM/yyyy")));
            int tre = (DateTime.Today - x.HanTra.Date).Days;
            string text = x.TrangThai == "Đã trả" ? "Đã hoàn tất" : tre > 0 ? "Quá hạn " + tre + " ngày" : tre == 0 ? "Đến hạn hôm nay" : "Còn " + (-tre) + " ngày";
            info.Children.Add(DetailUi.PairColored("Trạng thái", x.TrangThai, "Thời hạn", text, tre > 0 && x.TrangThai != "Đã trả" ? "#B91C1C" : "#15803D"));
            dialog.Action("Mở màn hình Mượn - trả", () => { dialog.Close(); MoTrang("MuonTraWorkspace"); });
            dialog.ShowDialog();
        }

        private void QuaHanItem_Click(object sender, MouseButtonEventArgs e)
        {
            var x = Du(sender) as SachQuaHan; if (x == null) return;
            var dialog = new DetailDialog(this, "Chi tiết sách quá hạn", x.MaPhieuMuon, "Quá hạn");
            var info = dialog.Section("THÔNG TIN QUÁ HẠN");
            info.Children.Add(DetailUi.Field("Sách", x.TenSach));
            info.Children.Add(DetailUi.Field("Độc giả", string.IsNullOrWhiteSpace(x.TenDocGia) ? "—" : x.TenDocGia));
            info.Children.Add(DetailUi.PairColored("Phiếu mượn", x.MaPhieuMuon, "Số ngày quá hạn", x.SoNgayQuaHan + " ngày", "#B91C1C"));
            info.Children.Add(DetailUi.Field("Thời gian mượn", x.NgayMuon.ToString("dd/MM/yyyy") + " → hạn trả " + x.HanTra.ToString("dd/MM/yyyy")));
            dialog.Action("Mở màn hình Mượn - trả", () => { dialog.Close(); MoTrang("MuonTraWorkspace"); });
            dialog.ShowDialog();
        }

        private void ThongBaoItem_Click(object sender, MouseButtonEventArgs e)
        {
            var x = Du(sender) as ThongBaoItem; if (x == null) return;
            string loai = x.Loai == "warning" ? "Cảnh báo" : x.Loai == "success" ? "Thành công" : "Thông tin";
            var dialog = new DetailDialog(this, "Chi tiết thông báo", x.ThoiGian.ToString("dd/MM/yyyy"), null);
            var info = dialog.Section(loai.ToUpperInvariant());
            info.Children.Add(DetailUi.Field("Nội dung", x.TieuDe));
            info.Children.Add(DetailUi.PairColored("Ngày", x.ThoiGian.ToString("dd/MM/yyyy"), "Thời gian", x.ThoiGianTuongDoi, x.Loai == "warning" ? "#C2410C" : x.Loai == "success" ? "#15803D" : "#1D4ED8"));
            dialog.ShowDialog();
        }

        private void GoiYAI_Click(object sender, RoutedEventArgs e)
        {
            // Bấm một gợi ý là gửi luôn câu hỏi sang trang Trợ lý AI.
            if (sender is Button btn)
            {
                TxtCauHoiAI.Text = btn.Content?.ToString();
                GuiCauHoiAI();
            }
        }

        private void BtnGuiCauHoiAI_Click(object sender, RoutedEventArgs e)
        {
            GuiCauHoiAI();
        }

        private void TxtCauHoiAI_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            GuiCauHoiAI();
        }

        /// <summary>Chuyen cau hoi sang trang Tro ly AI (MainWindow xu ly su kien YeuCauTraCuu).</summary>
        private void GuiCauHoiAI()
        {
            var cauHoi = TxtCauHoiAI.Text?.Trim();
            if (string.IsNullOrWhiteSpace(cauHoi)) return;

            TxtCauHoiAI.Clear();
            YeuCauTraCuu?.Invoke(cauHoi);
        }
    }
}



