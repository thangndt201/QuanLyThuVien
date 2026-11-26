using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.MuonTra;

namespace QLThuVien.GUI.Views.MuonTra
{
    internal static class HopThoaiMuonTra
    {
        public static bool ConfirmRenewal(Window owner, ThongTinGiaHan item)
        {
            var w=CirculationUi.NewDialog("Gia hạn sách",480,390);w.Owner=owner;
            var root=new Grid{Margin=new Thickness(24)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var title=new StackPanel();title.Children.Add(new TextBlock{Text="Gia hạn sách",FontSize=19,FontWeight=FontWeights.SemiBold});title.Children.Add(new TextBlock{Text=item.TieuDe+" • "+item.MaBanSach,Margin=new Thickness(0,4,0,0),Foreground=System.Windows.Media.Brushes.DimGray});Grid.SetRow(title,0);root.Children.Add(title);
            var body=new StackPanel{Margin=new Thickness(0,18,0,0)};body.Children.Add(Line("Độc giả",item.HoTen+" • "+item.SoThe));body.Children.Add(Line("Hạn hiện tại",item.HanTra.ToString("dd/MM/yyyy")));body.Children.Add(Line("Số lần gia hạn",item.SoLanGiaHan+" / "+item.SoLanGiaHanToiDa));body.Children.Add(Line("Hạn mới",item.HanMoiDuKien.HasValue?item.HanMoiDuKien.Value.ToString("dd/MM/yyyy"):"—"));Grid.SetRow(body,1);root.Children.Add(body);
            var foot=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};var cancel=CirculationUi.Button("Hủy",false);var ok=CirculationUi.Button("Xác nhận gia hạn",true);cancel.Click+=(s,e)=>{w.DialogResult=false;};ok.Click+=(s,e)=>{w.DialogResult=true;};foot.Children.Add(cancel);foot.Children.Add(ok);Grid.SetRow(foot,2);root.Children.Add(foot);w.Content=root;return w.ShowDialog()==true;
        }

        public static bool PayFine(Window owner, DataRowView row, out string note, out bool goBackToDetail)
        {
            note = null; goBackToDetail = false;
            bool back = false;
            var w = new Window { Title = "Xác nhận thanh toán",
                Style = DetailUi.Style("DetailDialogWindowStyle"), Owner = owner,
                WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner };
            PopupSizing.Apply(w, PopupSizeGroup.Standard, 620);
            w.SizeToContent = SizeToContent.Manual;
            w.Height = Math.Min(570, w.MaxHeight);

            var shell = new Border { Style = DetailUi.Style("PopupShellStyle"), Padding = new Thickness(0) };
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1,GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var header = new DockPanel { Background = (Brush)Application.Current.FindResource("BrushPopupHeader"),
                Margin = new Thickness(0), LastChildFill = true };
            var close = new Button { Content = "\uE8BB", Style = DetailUi.Style("DetailDialogCloseButtonStyle"),
                FontFamily = new FontFamily("Segoe MDL2 Assets"), ToolTip = "Đóng về danh sách" };
            close.Click += (sender,args) => w.DialogResult = false;
            DockPanel.SetDock(close,Dock.Right); header.Children.Add(close);
            var backButton = new Button { Content = "←", Style = DetailUi.Style("DetailDialogCloseButtonStyle"),
                FontSize = 19, ToolTip = "Quay lại chi tiết khoản phạt" };
            backButton.Click += (sender,args) => { back = true; w.DialogResult = false; };
            DockPanel.SetDock(backButton,Dock.Left); header.Children.Add(backButton);
            var titles = new StackPanel { Margin = new Thickness(8,16,10,15) };
            titles.Children.Add(new TextBlock { Text = "Xác nhận thanh toán", Foreground = Brushes.White,
                FontSize = 19, FontWeight = FontWeights.SemiBold });
            titles.Children.Add(new TextBlock { Text = Convert.ToString(row["MaKhoanPhat"]),
                Foreground = Brushes.LightSteelBlue, Margin = new Thickness(0,4,0,0) });
            header.Children.Add(titles);
            layout.Children.Add(header);

            var bodyPanel = new StackPanel { Margin = new Thickness(22,16,22,14) };
            bodyPanel.Children.Add(Line("Mã khoản phạt", Convert.ToString(row["MaKhoanPhat"])));
            bodyPanel.Children.Add(Line("Độc giả", Convert.ToString(row["HoTen"])));
            bodyPanel.Children.Add(Line("Sách", Convert.ToString(row["TieuDe"])));
            bodyPanel.Children.Add(Line("Mã bản", Convert.ToString(row["MaBanSach"])));
            bodyPanel.Children.Add(Line("Loại phạt", Convert.ToString(row["LoaiPhatText"])));
            bodyPanel.Children.Add(new TextBlock { Text = "Số tiền", Foreground = Brushes.DimGray,
                Margin = new Thickness(0,10,0,3) });
            bodyPanel.Children.Add(new TextBlock { Text = Convert.ToDecimal(row["SoTien"]).ToString("N0") + " đ",
                FontSize = 25, FontWeight = FontWeights.Bold,
                Foreground = (Brush)new BrushConverter().ConvertFromString("#175CD3") });
            bodyPanel.Children.Add(CirculationUi.Label("Ghi chú"));
            var txt = new TextBox { Height = 100, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                Padding = new Thickness(8), MaxLength = 500 }; bodyPanel.Children.Add(txt);
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = bodyPanel };
            Grid.SetRow(scroll,1); layout.Children.Add(scroll);
            var footer = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle") };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = CirculationUi.Button("Hủy",false); cancel.IsCancel = true;
            var ok = CirculationUi.Button("Xác nhận thanh toán",true); ok.IsDefault = true;
            cancel.Click += (sender,args) => w.DialogResult = false;
            ok.Click += (sender,args) => { ok.IsEnabled=false; w.DialogResult = true; };
            actions.Children.Add(cancel); actions.Children.Add(ok); footer.Child = actions;
            Grid.SetRow(footer,2); layout.Children.Add(footer);
            shell.Child = layout; w.Content = shell;
            bool confirmed = w.ShowDialog() == true;
            goBackToDetail = back;
            if (!confirmed) return false;
            note = txt.Text;
            return true;
        }

        public static bool EditLoan(Window owner, PhieuMuonChinhSua source, Func<string, BanSachTraCuu> findBook, Func<List<BanSachTraCuu>> loadBooks, Func<PhieuMuonChinhSua, OperationResult> saveLoan, Action backToDetail, out PhieuMuonChinhSua edited)
        {
            PhieuMuonChinhSua localEdited = null;
            edited = null;
            if (source == null) return false;

            var working = new PhieuMuonChinhSua
            {
                OriginalSnapshot = source.OriginalSnapshot,
                PhieuMuonId = source.PhieuMuonId, MaPhieuMuon = source.MaPhieuMuon, TheDocGiaId = source.TheDocGiaId, DocGiaId = source.DocGiaId,
                HoTen = source.HoTen, SoThe = source.SoThe, NgayMuon = source.NgayMuon, TrangThai = source.TrangThai, GhiChu = source.GhiChu,
                Items = source.Items.Select(x => new DongChinhSuaPhieuMuon
                {
                    ChiTietPhieuMuonId = x.ChiTietPhieuMuonId, BanSachId = x.BanSachId, DauSachId = x.DauSachId, MaBanSach = x.MaBanSach,
                    MaVach = x.MaVach, TieuDe = x.TieuDe, ViTri = x.ViTri, HanTra = x.HanTra, DaTra = x.DaTra, LaDongGoc = x.LaDongGoc
                }).ToList()
            };

            // Embed the original editing fields in the same themed modal shell used by Return/Renew.
            // The nested Windows title bar and duplicate footer have been removed.
            var editorContent = new UserControl();
            var w = new ThaoTacMuonTraWindow(owner, "CHỈNH SỬA PHIẾU MƯỢN",
                working.MaPhieuMuon + " • " + working.HoTen + " • " + working.SoThe,
                editorContent, "Lưu thay đổi", true);
            w.Width = Math.Min(w.MaxWidth, 900);
            w.Height = Math.Min(w.MaxHeight, 680);
            bool saved = false;
            bool backRequested = false;
            var root = new Grid { Margin = new Thickness(22) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new StackPanel();

            header.Children.Add(new TextBlock { Text = "Các dòng đã trả chỉ được xem. Có thể thêm/bỏ bản chưa trả và sửa ghi chú.", Foreground = System.Windows.Media.Brushes.DimGray, Margin = new Thickness(0, 5, 0, 0), TextWrapping = TextWrapping.Wrap });
            Grid.SetRow(header, 0); root.Children.Add(header);

            var body = new Grid { Margin = new Thickness(0, 16, 0, 0) };
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var addRow = new Grid(); addRow.ColumnDefinitions.Add(new ColumnDefinition()); addRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var code = new ComboBox
            {
                Height = 42, Tag = "Tìm tên sách, mã bản, barcode hoặc ISBN...",
                DisplayMemberPath = "GoiYChinhSua", SelectedValuePath = "BanSachId",
                ToolTip = "Gõ tên sách, mã bản, barcode hoặc ISBN; chọn đúng bản sách trong danh sách",
                MaxDropDownHeight = 310, MinWidth = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemContainerStyle = Application.Current.TryFindResource("LoanEditBookSuggestionItemStyle") as Style
            };
            CirculationUi.MatchSearchPopupToField(code, 310);
            // Dùng lại lookup đủ điều kiện đang có (BUS/DAL của Lập phiếu mượn).
            // Gõ tự do không được coi là lựa chọn hợp lệ.
            var availableBooks = (loadBooks == null ? new List<BanSachTraCuu>() : loadBooks())
                .Where(x => x != null && x.TrangThai == BanSachTrangThai.CoSan && x.ChoMuonVe)
                .OrderBy(x => x.TieuDe).ThenBy(x => x.MaBanSach).ToList();
            code.ItemsSource = availableBooks;
            CirculationUi.EnableContainsSearch(code, x =>
            {
                var book = x as BanSachTraCuu;
                return book == null ? string.Empty : book.TieuDe + " " + book.MaBanSach + " "
                    + book.MaVach + " " + book.ISBN + " " + book.ViTri;
            });
            var add = CirculationUi.Button("Thêm bản sách", true); add.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(add, 1); addRow.Children.Add(code); addRow.Children.Add(add); body.Children.Add(addRow);

            var grid = new DataGrid { AutoGenerateColumns = false, CanUserAddRows = false, IsReadOnly = true, Margin = new Thickness(0, 12, 0, 0), RowHeight = 40 };
            grid.Columns.Add(new DataGridTextColumn { Header = "Mã bản", Binding = new System.Windows.Data.Binding("MaBanSach"), Width = 110 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Tên sách", Binding = new System.Windows.Data.Binding("TieuDe"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            grid.Columns.Add(new DataGridTextColumn { Header = "Hạn trả", Binding = new System.Windows.Data.Binding("HanTra") { StringFormat = "dd/MM/yyyy" }, Width = 105 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Trạng thái", Binding = new System.Windows.Data.Binding("TrangThaiText"), Width = 135 });
            Grid.SetRow(grid, 1); body.Children.Add(grid);
            var notePanel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; notePanel.Children.Add(CirculationUi.Label("Ghi chú phiếu"));
            var noteBox = new TextBox { Height = 70, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(10), MaxLength = 500, Text = working.GhiChu ?? string.Empty };
            notePanel.Children.Add(noteBox); Grid.SetRow(notePanel, 2); body.Children.Add(notePanel); Grid.SetRow(body, 1); root.Children.Add(body);

            Action refresh = () => { grid.ItemsSource = null; grid.ItemsSource = working.Items.ToList(); }; refresh();
            Action addBook = () =>
            {
                var selected = code.SelectedItem as BanSachTraCuu;
                if (selected == null)
                {
                    MessageBox.Show("Vui lòng chọn một bản sách hợp lệ từ danh sách gợi ý.", "Phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    code.Focus(); return;
                }
                // Tra lại theo mã bản trước khi thêm; BUS/DAL sẽ kiểm tra lại lúc lưu.
                var b = findBook == null ? null : findBook(selected.MaBanSach);
                if (b == null || b.BanSachId != selected.BanSachId)
                {
                    MessageBox.Show(b == null ? "Không tìm thấy bản sách với mã hoặc barcode đã nhập." :
                        "Bản sách được tra cứu không khớp ID đã chọn. Vui lòng chọn lại.",
                        "Phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (working.Items.Any(x => x.BanSachId == b.BanSachId)) { MessageBox.Show("Bản sách này đã có trong phiếu mượn.", "Phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                if (!string.IsNullOrEmpty(b.LyDoKhongMuon))
                {
                    MessageBox.Show(b.LyDoKhongMuon, "Phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var due = working.NgayMuon.Date.AddDays(new QLThuVien.GUI.ViewModels.MuonTra.MuonSachViewModel().SoNgayMuon);
                working.Items.Add(new DongChinhSuaPhieuMuon { BanSachId = b.BanSachId, DauSachId = b.DauSachId, MaBanSach = b.MaBanSach, MaVach = b.MaVach, TieuDe = b.TieuDe, ViTri = b.ViTri, HanTra = due, DaTra = false, LaDongGoc = false });
                code.SelectedItem = null;
                code.Text = string.Empty;
                refresh(); code.Focus();
            };
            add.Click += (s, e) => addBook();
            // Enter chọn gợi ý trong dropdown; nút Thêm thực hiện kiểm tra và bổ sung dòng.
            code.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Escape && code.IsDropDownOpen)
                { code.IsDropDownOpen = false; e.Handled = true; }
            };

            var footer = new Grid { Margin = new Thickness(0, 12, 0, 0) };
            var remove = CirculationUi.Button("Bỏ bản đang chọn", false);
            remove.HorizontalAlignment = HorizontalAlignment.Left;
            remove.Click += (s, e) =>
            {
                var item = grid.SelectedItem as DongChinhSuaPhieuMuon;
                if (item == null) { MessageBox.Show("Vui lòng chọn bản sách cần bỏ khỏi phiếu.", "Phiếu mượn"); return; }
                if (item.DaTra) { MessageBox.Show("Bản sách đã trả là lịch sử và không thể xóa khỏi phiếu.",
                    "Phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                working.Items.Remove(item); refresh();
            };
            footer.Children.Add(remove); Grid.SetRow(footer, 2); root.Children.Add(footer);
            editorContent.Content = root;
            var originalIds = source.Items.Select(x => x.BanSachId).OrderBy(x => x).ToArray();
            Func<bool> dirty = () => (noteBox.Text ?? "") != (source.GhiChu ?? "") ||
                !originalIds.SequenceEqual(working.Items.Select(x => x.BanSachId).OrderBy(x => x));
            w.Closing += (s, e) =>
            {
                if (!saved && dirty() && MessageBox.Show("Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn quay lại?",
                    "Chỉnh sửa phiếu mượn", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    e.Cancel = true;
            };
            w.BackButton.Visibility = Visibility.Visible;
            w.BackButton.Click += (s, e) => { backRequested = true; w.Close(); if (w.IsVisible) backRequested = false; };
            w.SubmitButton.Click += (s, e) =>
            {
                if (!working.Items.Any(x => !x.DaTra))
                {
                    MessageBox.Show("Phiếu đang hoạt động phải còn ít nhất một bản sách chưa trả.",
                        "Phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                working.GhiChu = (noteBox.Text ?? string.Empty).Trim();
                if (saveLoan == null) return;
                OperationResult saveOutcome;
                try { saveOutcome = saveLoan(working); }
                catch (Exception ex) { saveOutcome = OperationResult.Fail(ex.Message); }
                if (!saveOutcome.Success)
                {
                    MessageBox.Show(saveOutcome.Message, "Không thể chỉnh sửa phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return; // Keep all inputs and selection in the same popup on failure.
                }
                localEdited = working;
                saved = true;
                MessageBox.Show(saveOutcome.Message, "Chỉnh sửa phiếu mượn", MessageBoxButton.OK, MessageBoxImage.Information);
                w.DialogResult = true;
            };
            bool result = w.ShowDialog() == true;
            edited = localEdited;
            if (backRequested && backToDetail != null) backToDetail();
            return result;
        }

        public static bool InspectReturnBook(
    Window owner,
    DongTraSach item,
    out TinhTrangKhiTraSach condition,
    out string note)
        {
            // Local variable để lambda sử dụng.
            TinhTrangKhiTraSach selectedCondition =
                TinhTrangKhiTraSach.ChuaKiemTra;

            string selectedNote = null;

            var w = CirculationUi.NewDialog(
                "Kiểm tra tình trạng sách",
                560,
                600);

            w.Owner = owner;

            var root = new StackPanel
            {
                Margin = new Thickness(24)
            };

            root.Children.Add(new TextBlock
            {
                Text = "KIỂM TRA TÌNH TRẠNG SÁCH",
                FontSize = 19,
                FontWeight = FontWeights.SemiBold
            });

            root.Children.Add(
                Line("Tên sách", item.TieuDe));

            root.Children.Add(
                Line("Mã bản", item.MaBanSach));

            root.Children.Add(
                Line(
                    "Barcode",
                    string.IsNullOrWhiteSpace(item.MaVach)
                        ? "—"
                        : item.MaVach));

            root.Children.Add(
                Line(
                    "Giá trị",
                    item.GiaTriBanSach.HasValue
                        ? item.GiaTriBanSach.Value.ToString("N0") + " đ"
                        : "—"));

            root.Children.Add(
                CirculationUi.Label("Tình trạng khi trả *"));

            var cbo = new ComboBox
            {
                Height = 42,
                DisplayMemberPath = "Text",
                SelectedValuePath = "Id"
            };

            cbo.ItemsSource = new[]
            {
        new LookupItem
        {
            Id = 1,
            Text = "Bình thường"
        },
        new LookupItem
        {
            Id = 2,
            Text = "Hư hỏng nhẹ"
        },
        new LookupItem
        {
            Id = 3,
            Text = "Hư hỏng nặng"
        },
        new LookupItem
        {
            Id = 4,
            Text = "Mất"
        }
    };

            root.Children.Add(cbo);

            root.Children.Add(
                CirculationUi.Label("Ghi chú tình trạng"));

            var txt = new TextBox
            {
                Height = 95,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Padding = new Thickness(10),
                MaxLength = 500
            };

            root.Children.Add(txt);
            var noteError = new TextBlock
            {
                Foreground = Brushes.Firebrick, FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0), Visibility = Visibility.Collapsed
            };
            root.Children.Add(noteError);
            txt.TextChanged += (sender,args) =>
            {
                if (!string.IsNullOrWhiteSpace(txt.Text))
                { noteError.Text = string.Empty; noteError.Visibility = Visibility.Collapsed; }
            };

            var hint = new TextBlock
            {
                Text =
                    "Hư hỏng nhẹ / Hư hỏng nặng / Mất bắt buộc phải có ghi chú.",
                Foreground =
                    System.Windows.Media.Brushes.DimGray,
                Margin =
                    new Thickness(0, 5, 0, 0),
                TextWrapping =
                    TextWrapping.Wrap
            };

            root.Children.Add(hint);

            // Ghi chú gợi ý theo từng mức đánh giá để đánh giá và ghi chú luôn khớp nhau.
            Func<int, string> suggest = id =>
            {
                switch (id)
                {
                    case 1: return "Sách nguyên vẹn, không hư hỏng.";
                    case 2: return "Hư hỏng nhẹ: ";
                    case 3: return "Hư hỏng nặng: ";
                    case 4: return "Sách bị mất: ";
                    default: return "";
                }
            };
            string lastSuggestion = "";
            bool loadingRating = true;
            cbo.SelectionChanged += (s, e) =>
            {
                var picked = cbo.SelectedItem as LookupItem;
                if (picked == null) return;
                string current = (txt.Text ?? string.Empty).Trim();
                // Chỉ thay ghi chú khi đang trống hoặc vẫn là câu gợi ý của mức trước đó (không ghi đè chữ người dùng đã gõ).
                if (!loadingRating && (current.Length == 0 || current == lastSuggestion.Trim()))
                {
                    lastSuggestion = suggest(picked.Id);
                    txt.Text = lastSuggestion;
                    txt.CaretIndex = txt.Text.Length;
                }
                hint.Text = picked.Id == 1
                    ? "Bình thường: ghi chú chỉ nên nói sách còn tốt, không mô tả hư hỏng."
                    : "Mức \"" + picked.Text + "\" bắt buộc mô tả cụ thể tình trạng trong ghi chú (ví dụ: rách bìa, mất trang 12...).";
            };
            // Hiện lại đánh giá và ghi chú đã nhập trước đó nếu người dùng mở lại hộp thoại.
            if (item.DaKiemTra)
            {
                cbo.SelectedValue = (int)item.TinhTrangKhiTra;
                txt.Text = item.GhiChu ?? string.Empty;
                lastSuggestion = "";
            }
            loadingRating = false;


            var foot = new StackPanel
            {
                Orientation =
                    Orientation.Horizontal,
                HorizontalAlignment =
                    HorizontalAlignment.Right,
                Margin =
                    new Thickness(0, 20, 0, 0)
            };

            var cancel =
                CirculationUi.Button("Hủy", false);

            var ok =
                CirculationUi.Button(
                    "Xác nhận kiểm tra",
                    true);

            foot.Children.Add(cancel);
            foot.Children.Add(ok);

            root.Children.Add(foot);

            cancel.Click += (s, e) =>
            {
                w.DialogResult = false;
            };

            ok.Click += (s, e) =>
            {
                var x =
                    cbo.SelectedItem as LookupItem;

                if (x == null)
                {
                    MessageBox.Show(
                        "Vui lòng chọn tình trạng khi trả.",
                        "Kiểm tra sách",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                if (x.Id != 1 &&
                    string.IsNullOrWhiteSpace(txt.Text))
                {
                    noteError.Text = "Vui lòng nhập ghi chú tình trạng.";
                    noteError.Visibility = Visibility.Visible;
                    txt.Focus();
                    return;
                }

                // Đánh giá phải khớp với ghi chú: không cho "Bình thường" mà ghi chú tả hư hỏng / mất,
                // và không cho mức hư hỏng / mất mà ghi chú lại nói sách bình thường hoặc chỉ có câu gợi ý.
                string noteText = (txt.Text ?? string.Empty).Trim();
                string mismatch = CheckRatingMatchesNote(x.Id, noteText, suggest(x.Id));
                if (mismatch != null)
                {
                    MessageBox.Show(mismatch, "Đánh giá chưa khớp ghi chú",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Không gán trực tiếp condition/note.
                selectedCondition =
                    (TinhTrangKhiTraSach)x.Id;

                selectedNote =
                    (txt.Text ?? string.Empty).Trim();

                w.DialogResult = true;
            };

            w.Content = root;

            bool result =
                w.ShowDialog() == true;

            // Gán OUT sau khi dialog kết thúc.
            condition = selectedCondition;
            note = selectedNote;

            return result;
        }

        private static readonly string[] DamageWords =
        {
            "rách", "xé", "ướt", "thấm nước", "mốc", "mọt", "gãy", "nát", "bong", "bung", "cháy", "ố vàng", "bẩn", "dơ",
            "vẽ", "viết bậy", "thiếu trang", "mất trang", "hư", "hỏng", "móp", "trầy", "lỏng gáy", "sờn", "mất", "thất lạc", "đánh rơi"
        };
        private static readonly string[] GoodWords =
        {
            "bình thường", "nguyên vẹn", "còn tốt", "không hư", "không rách", "tốt"
        };

        // Trả về thông báo lỗi nếu mức đánh giá mâu thuẫn với ghi chú; null nếu khớp.
        private static string CheckRatingMatchesNote(int rating, string note, string suggestion)
        {
            string lower = (note ?? string.Empty).ToLowerInvariant();
            if (rating == 1)
            {
                // Cho phép cụm phủ định như "không hư hỏng", "không rách" của câu gợi ý.
                string cleaned = lower.Replace("không hư hỏng", "").Replace("không hư", "").Replace("không rách", "").Replace("không mất", "").Replace("không bị", "");
                foreach (var w in DamageWords)
                    if (cleaned.Contains(w))
                        return "Ghi chú đang mô tả tình trạng \"" + w + "\" nhưng đánh giá là \"Bình thường\".\n\nHãy chọn mức hư hỏng / mất cho đúng hoặc sửa lại ghi chú.";
                return null;
            }
            string detail = lower;
            string prefix = (suggestion ?? string.Empty).Trim().ToLowerInvariant();
            if (prefix.Length > 0 && detail.StartsWith(prefix)) detail = detail.Substring(prefix.Length).Trim();
            if (detail.Length < 3)
                return "Vui lòng mô tả cụ thể tình trạng sau phần gợi ý (ví dụ: rách bìa, mất trang 12...).";
            foreach (var w in GoodWords)
                if (lower.Contains(w) && !lower.Contains("không " + w))
                    return "Ghi chú đang nói sách \"" + w + "\" nhưng đánh giá lại là hư hỏng / mất.\n\nHãy chọn \"Bình thường\" hoặc sửa lại ghi chú cho khớp.";
            return null;
        }

        private static FrameworkElement Line(string label,string value)
        {
            var g=new Grid{Margin=new Thickness(0,10,0,0)};g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(145)});g.ColumnDefinitions.Add(new ColumnDefinition());var a=new TextBlock{Text=label,Foreground=System.Windows.Media.Brushes.DimGray};var b=DetailUi.SelectableValue(value);b.FontWeight=FontWeights.SemiBold;b.TextWrapping=TextWrapping.Wrap;Grid.SetColumn(b,1);g.Children.Add(a);g.Children.Add(b);return g;
        }
    }
}


