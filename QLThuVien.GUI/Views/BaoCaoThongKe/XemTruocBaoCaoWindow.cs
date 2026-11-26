using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using QLThuVien.BUS.BaoCaoThongKe;
using QLThuVien.ET.BaoCaoThongKe;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Services.BaoCaoThongKe;
using QLThuVien.GUI.ViewModels.BaoCaoThongKe;

namespace QLThuVien.GUI.Views.BaoCaoThongKe
{
    // Cửa sổ xem trước và in báo cáo (thay cho xuất CSV): bố cục như một biểu mẫu báo cáo có tiêu đề,
    // bộ lọc, số liệu tổng quan, bảng chi tiết và chỗ ký tên. Dùng chung cho mọi trang có nút "Báo cáo".
    internal sealed class XemTruocBaoCaoWindow : Window
    {
        private static Brush B(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        private readonly FlowDocument _doc;
        private readonly string _title;

        // Mở báo cáo theo bộ lọc (dùng BaoCaoBUS có sẵn). filterLines là các dòng mô tả bộ lọc hiển thị trên báo cáo.
        public static void Open(Window owner, BoLocBaoCao filter, string title, IList<string> filterLines = null)
        {
            try
            {
                var result = new BaoCaoViewModel().XuatBaoCao(filter);
                if (result.Items == null || result.Items.Rows.Count == 0)
                {
                    MessageBox.Show("Không có dữ liệu để lập báo cáo theo bộ lọc hiện tại.", "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var summary = result.Summary == null ? new List<string>() : result.Summary.Select(x => x.Label + ": " + x.DisplayValue).ToList();
                // Ưu tiên Crystal Reports (đúng mẫu thầy dạy); máy chưa cài Crystal thì dùng bản xem trước bên dưới.
                string rpt = null;
                switch (filter.ReportCode)
                {
                    case MaBaoCao.Circulation: rpt = "MuonTra.rpt"; break;
                    case MaBaoCao.Penalty: rpt = "KhoanPhat.rpt"; break;
                    case MaBaoCao.Acquisition: rpt = "NhapSach.rpt"; break;
                    case MaBaoCao.Inventory: rpt = "TinhTrangKho.rpt"; break;
                    case MaBaoCao.Reader: rpt = "DocGia.rpt"; break;
                }
                var tenNguoi = owner == null ? null : owner.FindName("TxtTenNhanVien") as TextBlock;
                if (rpt != null && InBaoCaoCrystalService.Xem(owner, title, rpt, result.Items, filterLines ?? DefaultFilterLines(filter), summary, tenNguoi == null ? "" : tenNguoi.Text)) return;
                var table = BaoCaoView.PrepareExportTable(DisplayMetadata.ExportTable(result.Items));
                Show(owner, title, filterLines ?? DefaultFilterLines(filter), summary, table);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không lập được báo cáo.\n" + ex.Message, "Báo cáo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public static void Show(Window owner, string title, IEnumerable<string> filters, IEnumerable<string> summary, DataTable table)
        {
            var w = new XemTruocBaoCaoWindow(title, filters, summary, table);
            if (owner != null) w.Owner = owner;
            w.ShowDialog();
        }

        private static IList<string> DefaultFilterLines(BoLocBaoCao f)
        {
            var lines = new List<string>();
            if (!string.IsNullOrWhiteSpace(f.SearchText)) lines.Add("Tìm kiếm: " + f.SearchText.Trim());
            if (f.TuNgay.HasValue) lines.Add("Từ ngày: " + f.TuNgay.Value.ToString("dd/MM/yyyy"));
            if (f.DenNgay.HasValue) lines.Add("Đến ngày: " + f.DenNgay.Value.ToString("dd/MM/yyyy"));
            if (lines.Count == 0) lines.Add("Toàn bộ dữ liệu (không áp dụng bộ lọc)");
            return lines;
        }

        private XemTruocBaoCaoWindow(string title, IEnumerable<string> filters, IEnumerable<string> summary, DataTable table)
        {
            _title = title;
            Title = "Báo cáo - " + title;
            Width = 1280; Height = 860; MinWidth = 760; MinHeight = 520;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowState = WindowState.Maximized;   // báo cáo bật lên full màn hình
            Background = B("#EEF1F6");
            FontFamily = new FontFamily("Segoe UI");

            _doc = BuildDocument(title, filters, summary, table);
            var viewer = new FlowDocumentReader { Document = _doc, Margin = new Thickness(0), ViewingMode = FlowDocumentReaderViewingMode.Page, IsFindEnabled = false, IsTwoPageViewEnabled = false, IsScrollViewEnabled = true, IsPageViewEnabled = true, Zoom = 135 };
            // FlowDocumentReader hiển thị FlowDocument theo trang (có thanh chọn chế độ xem và phóng to). Nền xám để giấy nổi bật.
            viewer.Background = B("#DDE3EC");

            var bar = new Border { Background = Brushes.White, BorderBrush = B("#E2E8F0"), BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(18, 12, 18, 12) };
            var barGrid = new Grid();
            barGrid.ColumnDefinitions.Add(new ColumnDefinition());
            barGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var head = new StackPanel();
            head.Children.Add(new TextBlock { Text = title.ToUpperInvariant(), FontSize = 16, FontWeight = FontWeights.Bold, Foreground = B("#0F2748") });
            head.Children.Add(new TextBlock { Text = (table == null ? 0 : table.Rows.Count).ToString("N0", Vi) + " dòng dữ liệu  •  Lập lúc " + DateTime.Now.ToString("HH:mm dd/MM/yyyy"), FontSize = 12, Foreground = B("#64748B"), Margin = new Thickness(0, 3, 0, 0) });
            barGrid.Children.Add(head);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var print = MakeButton("In báo cáo / Lưu PDF", true);
            print.Click += (s, e) => PrintReport();
            var close = MakeButton("Đóng", false);
            close.Margin = new Thickness(8, 0, 0, 0);
            close.Click += (s, e) => Close();
            buttons.Children.Add(print); buttons.Children.Add(close);
            Grid.SetColumn(buttons, 1);
            barGrid.Children.Add(buttons);
            bar.Child = barGrid;

            var root = new DockPanel();
            DockPanel.SetDock(bar, Dock.Top);
            root.Children.Add(bar);
            root.Children.Add(viewer);
            Content = root;
        }

        private static Button MakeButton(string text, bool primary)
        {
            var b = new Button { Content = text, Height = 38, MinWidth = 96, Padding = new Thickness(18, 0, 18, 0), FontWeight = FontWeights.SemiBold, Cursor = System.Windows.Input.Cursors.Hand, BorderThickness = new Thickness(1) };
            b.Background = primary ? B("#1D4ED8") : Brushes.White;
            b.Foreground = primary ? Brushes.White : B("#1E293B");
            b.BorderBrush = primary ? B("#1D4ED8") : B("#CBD5E1");
            return b;
        }

        private void PrintReport()
        {
            var dlg = new PrintDialog();
            if (dlg.ShowDialog() != true) return;
            var paginator = ((IDocumentPaginatorSource)_doc).DocumentPaginator;
            // Căn lại khổ giấy theo máy in nhưng giữ hướng giấy đã chọn khi dựng báo cáo.
            bool landscape = _doc.PageWidth > _doc.PageHeight;
            double w = landscape ? Math.Max(dlg.PrintableAreaWidth, dlg.PrintableAreaHeight) : Math.Min(dlg.PrintableAreaWidth, dlg.PrintableAreaHeight);
            double h = landscape ? Math.Min(dlg.PrintableAreaWidth, dlg.PrintableAreaHeight) : Math.Max(dlg.PrintableAreaWidth, dlg.PrintableAreaHeight);
            if (w > 0 && h > 0) paginator.PageSize = new Size(w, h);
            dlg.PrintDocument(paginator, "Báo cáo - " + _title);
        }

        // ---------------- dựng tài liệu ----------------
        private static FlowDocument BuildDocument(string title, IEnumerable<string> filters, IEnumerable<string> summary, DataTable table)
        {
            int cols = table == null ? 0 : table.Columns.Count;
            bool landscape = cols > 6;
            var doc = new FlowDocument
            {
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = cols > 9 ? 9.5 : 11,
                PagePadding = new Thickness(44, 40, 44, 44),
                PageWidth = landscape ? 1122 : 794,   // A4 @96dpi
                PageHeight = landscape ? 794 : 1122,
                ColumnGap = 0,
                IsOptimalParagraphEnabled = false,
                Background = Brushes.White
            };

            doc.ColumnWidth = doc.PageWidth - doc.PagePadding.Left - doc.PagePadding.Right;   // một cột duy nhất, đúng bề rộng nội dung
            doc.IsColumnWidthFlexible = false;

            // Đầu trang: tên đơn vị + quốc hiệu kiểu biểu mẫu
            var org = new Table { CellSpacing = 0 };
            org.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
            org.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
            var orgRow = new TableRow();
            var logoImg = new System.Windows.Controls.Image { Height = 56, Stretch = Stretch.Uniform };
            try { logoImg.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Images/LogoDHQG.png", UriKind.Absolute)); } catch (Exception) { }
            orgRow.Cells.Add(new TableCell(new Paragraph(new InlineUIContainer(logoImg)) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 6) }));
            orgRow.Cells[0].Blocks.Add(new Paragraph(new Run("THƯ VIỆN ĐẠI HỌC QUỐC GIA") { FontWeight = FontWeights.Bold, Foreground = B("#0F2748") }) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) });
            orgRow.Cells[0].Blocks.Add(new Paragraph(new Run("Hệ thống quản lý thư viện") { FontSize = 10, Foreground = B("#64748B") }) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) });
            var right = new TableCell(new Paragraph(new Run("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM") { FontWeight = FontWeights.Bold, FontSize = 10.5 }) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) });
            right.Blocks.Add(new Paragraph(new Run("Độc lập - Tự do - Hạnh phúc") { FontStyle = FontStyles.Italic, FontSize = 10.5 }) { TextAlignment = TextAlignment.Center, Margin = new Thickness(0) });
            orgRow.Cells.Add(right);
            var grp = new TableRowGroup(); grp.Rows.Add(orgRow); org.RowGroups.Add(grp);
            doc.Blocks.Add(org);

            doc.Blocks.Add(new Paragraph(new Run(title.ToUpperInvariant())) { FontSize = 20, FontWeight = FontWeights.Bold, Foreground = B("#C2181B"), TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 18, 0, 2) });
            doc.Blocks.Add(new Paragraph(new Run("Ngày lập: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"))) { FontSize = 10.5, Foreground = B("#64748B"), TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 12) });

            var f = (filters ?? Enumerable.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            if (f.Count > 0)
            {
                var p = new Paragraph { Margin = new Thickness(0, 0, 0, 6) };
                p.Inlines.Add(new Run("Điều kiện lọc: ") { FontWeight = FontWeights.SemiBold });
                p.Inlines.Add(new Run(string.Join("  |  ", f)));
                doc.Blocks.Add(p);
            }

            var s = (summary ?? Enumerable.Empty<string>()).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
            if (s.Count > 0)
            {
                doc.Blocks.Add(new Paragraph(new Run("TỔNG QUAN")) { FontWeight = FontWeights.Bold, Foreground = B("#0F2748"), Margin = new Thickness(0, 8, 0, 4) });
                var st = new Table { CellSpacing = 0, BorderBrush = B("#CBD5E1"), BorderThickness = new Thickness(0.8) };
                int per = Math.Min(4, s.Count);
                for (int i = 0; i < per; i++) st.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
                var g = new TableRowGroup();
                for (int i = 0; i < s.Count; i += per)
                {
                    var row = new TableRow();
                    for (int j = 0; j < per; j++)
                    {
                        string text = i + j < s.Count ? s[i + j] : "";
                        string label = text, value = "";
                        int k = text.LastIndexOf(": ", StringComparison.Ordinal);
                        if (k > 0) { label = text.Substring(0, k); value = text.Substring(k + 2); }
                        var cell = new TableCell { Padding = new Thickness(8, 6, 8, 6), BorderBrush = B("#E2E8F0"), BorderThickness = new Thickness(0.6), Background = B("#F8FAFC") };
                        var pl = new Paragraph(new Run(label) { FontSize = 9.5, Foreground = B("#64748B") }) { Margin = new Thickness(0) };
                        var pv = new Paragraph(new Run(value) { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = B("#0F2748") }) { Margin = new Thickness(0, 2, 0, 0) };
                        cell.Blocks.Add(pl); cell.Blocks.Add(pv);
                        row.Cells.Add(cell);
                    }
                    g.Rows.Add(row);
                }
                st.RowGroups.Add(g);
                doc.Blocks.Add(st);
            }

            doc.Blocks.Add(new Paragraph(new Run("CHI TIẾT")) { FontWeight = FontWeights.Bold, Foreground = B("#0F2748"), Margin = new Thickness(0, 14, 0, 4) });

            if (table != null && cols > 0)
            {
                var t = new Table { CellSpacing = 0, BorderBrush = B("#94A3B8"), BorderThickness = new Thickness(0.8) };
                // độ rộng cột theo độ dài nội dung (giới hạn để cột không quá to)
                var weights = new double[cols];
                for (int c = 0; c < cols; c++)
                {
                    int max = table.Columns[c].ColumnName.Length;
                    foreach (DataRow r in table.Rows.Cast<DataRow>().Take(60)) { int len = Text(r[c]).Length; if (len > max) max = len; }
                    weights[c] = Math.Max(9, Math.Min(34, max));
                }
                double rongNoiDung = doc.PageWidth - doc.PagePadding.Left - doc.PagePadding.Right - 4;
                double tongTrongSo = weights.Sum();
                t.Columns.Add(new TableColumn { Width = new GridLength(34) });   // STT
                for (int c = 0; c < cols; c++) t.Columns.Add(new TableColumn { Width = new GridLength(Math.Max(40, (rongNoiDung - 34) * weights[c] / tongTrongSo)) });   // px tính sẵn theo bề rộng trang
                var grpHead = new TableRowGroup();
                var hr = new TableRow { Background = B("#0F2748") };
                hr.Cells.Add(HeaderCell("STT"));
                for (int c = 0; c < cols; c++) hr.Cells.Add(HeaderCell(table.Columns[c].ColumnName));
                grpHead.Rows.Add(hr);
                t.RowGroups.Add(grpHead);
                var body = new TableRowGroup();
                int idx = 0;
                foreach (DataRow r in table.Rows)
                {
                    idx++;
                    var row = new TableRow { Background = idx % 2 == 0 ? B("#F1F5F9") : Brushes.White };
                    row.Cells.Add(BodyCell(idx.ToString(Vi), TextAlignment.Center, false));
                    for (int c = 0; c < cols; c++)
                    {
                        string v = Text(r[c]);
                        bool num = IsNumber(v) || table.Columns[c].DataType == typeof(int) || table.Columns[c].DataType == typeof(decimal) || table.Columns[c].DataType == typeof(long);
                        bool money = v.EndsWith("VNĐ", StringComparison.Ordinal);
                        row.Cells.Add(BodyCell(v, num || money ? TextAlignment.Right : TextAlignment.Left, false));
                    }
                    body.Rows.Add(row);
                }
                t.RowGroups.Add(body);
                doc.Blocks.Add(t);
                doc.Blocks.Add(new Paragraph(new Run("Tổng cộng: " + table.Rows.Count.ToString("N0", Vi) + " dòng.")) { FontStyle = FontStyles.Italic, Margin = new Thickness(0, 8, 0, 0) });
            }

            // Chữ ký
            var sign = new Table { CellSpacing = 0, Margin = new Thickness(0, 26, 0, 0) };
            sign.Columns.Add(new TableColumn()); sign.Columns.Add(new TableColumn());
            var sg = new TableRowGroup(); var sr = new TableRow();
            sr.Cells.Add(SignCell("Người lập báo cáo", "(Ký, ghi rõ họ tên)"));
            sr.Cells.Add(SignCell("Thủ thư / Quản lý thư viện", "(Ký, ghi rõ họ tên)"));
            sg.Rows.Add(sr); sign.RowGroups.Add(sg);
            doc.Blocks.Add(sign);
            return doc;
        }

        private static string Text(object o)
        {
            if (o == null || o == DBNull.Value) return "";
            if (o is DateTime) return ((DateTime)o).ToString("dd/MM/yyyy HH:mm");
            return Convert.ToString(o, Vi) ?? "";
        }
        private static bool IsNumber(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 14) return false;
            foreach (char ch in s) if (!(char.IsDigit(ch) || ch == '.' || ch == ',')) return false;
            return true;
        }
        private static TableCell HeaderCell(string text)
        {
            return new TableCell(new Paragraph(new Run(text)) { FontWeight = FontWeights.Bold, Foreground = Brushes.White, TextAlignment = TextAlignment.Center, Margin = new Thickness(0) })
            { Padding = new Thickness(4, 5, 4, 5), BorderBrush = B("#334155"), BorderThickness = new Thickness(0.5) };
        }
        private static TableCell BodyCell(string text, TextAlignment align, bool bold)
        {
            return new TableCell(new Paragraph(new Run(text)) { TextAlignment = align, Margin = new Thickness(0), FontWeight = bold ? FontWeights.Bold : FontWeights.Normal })
            { Padding = new Thickness(4, 3, 4, 3), BorderBrush = B("#CBD5E1"), BorderThickness = new Thickness(0.5) };
        }
        private static TableCell SignCell(string role, string hint)
        {
            var c = new TableCell();
            c.Blocks.Add(new Paragraph(new Run("Ngày ..... tháng ..... năm ........")) { TextAlignment = TextAlignment.Center, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 0, 0, 2) });
            c.Blocks.Add(new Paragraph(new Run(role)) { TextAlignment = TextAlignment.Center, FontWeight = FontWeights.Bold, Margin = new Thickness(0) });
            c.Blocks.Add(new Paragraph(new Run(hint)) { TextAlignment = TextAlignment.Center, FontSize = 9.5, Foreground = B("#64748B"), Margin = new Thickness(0, 0, 0, 48) });
            return c;
        }
    }
}










