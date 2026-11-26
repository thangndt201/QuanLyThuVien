using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.QuanLySach
{
    internal static class RecordDetailDialogs
    {
        public static void ShowBanSach(FrameworkElement owner, int id, Action<UserControl> show,
            UserControl listView, int? nguoiThucHienId = null, BanSachPopupMode mode = BanSachPopupMode.Detail,
            bool allowModification = true, bool importPlacementFlow = false, int? phieuNhapId = null)
        {
            new BanSachActionDialog(owner, id, show, listView, nguoiThucHienId, mode, allowModification, importPlacementFlow, phieuNhapId).ShowDialog();
        }

        // Shared operation for both the row menu and the in-dialog actions.
        public static bool CancelBanSach(FrameworkElement owner, int id, int? userId, Action refresh)
        {
            var vm = new QuanLySachViewModel();
            var data = vm.LayBanSachChiTiet(id);
            if (data.Rows.Count == 0) return false;
            var record = data.Rows[0];
            string description = "Mã bản: " + SachUi.Str(record, "MaBanSach") + Environment.NewLine +
                "Tên sách: " + SachUi.Str(record, "TieuDe") + Environment.NewLine +
                "Barcode: " + SachUi.Str(record, "MaVach") + Environment.NewLine +
                "Trạng thái hiện tại: " + SachUi.Status(record["TrangThai"]) + Environment.NewLine +
                "Giá trị: " + SachUi.Money(record["GiaNhap"]);
            string reason;
            if (!SachUi.PromptNote(owner, "HỦY BẢN SÁCH", description, "Lý do hủy *", true,
                "Xác nhận hủy bản sách", out reason, true)) return false;
            var result = vm.HuyBanSach(id, reason, userId);
            MessageBox.Show(Window.GetWindow(owner), result.Message, "Bản sách", MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (result.Success && refresh != null) refresh();
            return result.Success;
        }

        public static bool RestoreBanSach(FrameworkElement owner, int id, int? userId, Action refresh)
        {
            var vm = new QuanLySachViewModel();
            var data = vm.LayBanSachChiTiet(id);
            if (data.Rows.Count == 0) return false;
            var record = data.Rows[0];
            string description = "Mã bản: " + SachUi.Str(record, "MaBanSach") + Environment.NewLine +
                "Tên sách: " + SachUi.Str(record, "TieuDe") + Environment.NewLine + "Trạng thái hiện tại: Hư hỏng";
            string note;
            if (!SachUi.PromptNote(owner, "ĐƯA VÀO SỬ DỤNG LẠI", description, "Ghi chú xử lý", false,
                "Xác nhận đã xử lý", out note)) return false;
            var result = vm.DuaVaoSuDungLai(id, note, userId);
            MessageBox.Show(Window.GetWindow(owner), result.Message, "Bản sách", MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (result.Success && refresh != null) refresh();
            return result.Success;
        }

        public static void ShowDanhMuc(FrameworkElement owner, string table, string title, int id,
            Action<UserControl> show, UserControl listView, Action refresh)
        {
            var vm = new QuanLySachViewModel();
            var data = vm.Detail(table, id);
            if (data.Rows.Count == 0)
            {
                MessageBox.Show("Không tìm thấy dữ liệu.", "Danh mục", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var row = data.Rows[0];
            string name = Convert.ToString(row[table == "TheLoai" ? "TenTheLoai" : table == "TacGia" ? "TenTacGia" : table == "NhaXuatBan" ? "TenNhaXuatBan" : table == "ViTriSach" ? "MaViTri" : "TenTuKhoa"]);
            bool hasStatus = row.Table.Columns.Contains("TrangThai");
            bool active = !hasStatus || Convert.ToBoolean(row["TrangThai"]);
            var dialog = new DetailDialog(owner, "Chi tiết " + title.ToLowerInvariant(), name, hasStatus ? (active ? "Hoạt động" : "Ngừng sử dụng") : null);

            var info = dialog.Section("THÔNG TIN");
            string[] columns;
            switch (table)
            {
                case "TheLoai": columns = new[] { "TenTheLoai", "MoTa" }; break;
                case "TacGia": columns = new[] { "TenTacGia", "TieuSu" }; break;
                case "NhaXuatBan": columns = new[] { "TenNhaXuatBan", "DiaChi", "SoDienThoai", "Email" }; break;
                case "ViTriSach": columns = new[] { "MaViTri", "KhuVuc", "TangSo", "DayKe", "SoKe", "SoNgan", "ChoMuonVe", "MoTa", "TrangThai" }; break;
                default: columns = new[] { "TenTuKhoa" }; break;
            }

            foreach (var column in columns)
            {
                string value = row[column] == DBNull.Value ? "—" : column == "ChoMuonVe" ? (Convert.ToBoolean(row[column]) ? "Có" : "Không") :
                    column == "KhuVuc" ? ViTriSachDisplay.TenKhuVuc(Convert.ToString(row[column])) : Convert.ToString(row[column]);
                info.Children.Add(DetailUi.Field(DisplayMetadata.Label(column), value));
            }

            var related = dialog.Section("DỮ LIỆU LIÊN QUAN");
            int count = vm.RelatedCount(table, id);
            related.Children.Add(DetailUi.Value(count + (table == "ViTriSach" ? " bản sách đang ở vị trí này" : " đầu sách đang sử dụng")));
            related.Children.Add(DetailUi.Link(table == "ViTriSach" ? "Xem các bản sách →" : "Xem đầu sách liên quan →", delegate
            {
                dialog.Close();
                if (table == "ViTriSach")
                    show(new BanSachListView(show, null, null, listView, id));
                else
                    show(new DauSachListView(show,
                        table == "TheLoai" ? (int?)id : null,
                        table == "TacGia" ? (int?)id : null,
                        table == "NhaXuatBan" ? (int?)id : null,
                        table == "TuKhoa" ? (int?)id : null,
                        listView));
            }));

            dialog.Action("Sửa", delegate
            {
                if (DanhMucTabView.EditRecord(owner, vm, table, title, data.DefaultView[0]) && refresh != null) refresh();
            });

            if (hasStatus)
            {
                var allowed = vm.CanSetActive(table, id, !active);
                dialog.Action(active ? "Ngừng sử dụng" : "Kích hoạt lại", delegate
                {
                    SachUi.ChangeState(owner, vm, table, id, name, !active, refresh);
                }, allowed.Success, allowed.Message, active);
            }

            dialog.ShowDialog();
        }
    }
    // Single modal owner for Detail / Edit. All changes still go through QuanLySachViewModel.
    internal enum BanSachPopupMode { Detail, Edit, Place }

    internal sealed class BanSachActionDialog : Window
    {
        private readonly int _id;
        private readonly int? _userId;
        private readonly bool _allowModification;
        private readonly bool _importPlacementFlow;
        private readonly int? _placementReceiptId;
        private readonly Action<UserControl> _navigate;
        private readonly UserControl _list;
        private readonly QuanLySachViewModel _vm = new QuanLySachViewModel();
        private readonly StackPanel _body = new StackPanel { Margin = new Thickness(20, 18, 20, 8) };
        private readonly WrapPanel _footer = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        private readonly TextBlock _heading = new TextBlock { Style = DetailUi.Style("DetailDialogHeaderStyle") };
        private readonly StackPanel _meta = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly ScrollViewer _scroll;
        private readonly List<Tuple<FrameworkElement, FrameworkElement>> _inlineEditors =
            new List<Tuple<FrameworkElement, FrameworkElement>>();
        private Button _bookLink;
        private Border _historyCard;
        private BanSachPopupMode _mode;
        private DataRow _record;
        private TextBox _condition, _note;
        private string _originalBarcode;
        private ChonViTriSachControl _positionPicker;
        private bool _positionDataLoaded;
        private TextBlock _validation;
        private int? _oldPosition;
        private string _oldCondition, _oldNote;
        private bool _allowClose;

        public BanSachActionDialog(FrameworkElement owner, int id, Action<UserControl> navigate,
            UserControl list, int? userId, BanSachPopupMode initialMode, bool allowModification, bool importPlacementFlow, int? phieuNhapId)
        {
            _id = id; _navigate = navigate; _list = list; _userId = userId;
            _allowModification = allowModification; _importPlacementFlow = importPlacementFlow; _placementReceiptId = phieuNhapId;
            Title = "Chi tiết bản sách";
            Style = DetailUi.Style("DetailDialogWindowStyle");
            Owner = Window.GetWindow(owner);
            WindowStartupLocation = Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            // Both modes share the very same Detail window, size, sections and scroll position.
            PopupSizing.Apply(this, PopupSizeGroup.Detail, 760);
            var shell = new Border { Style = DetailUi.Style("PopupShellStyle"), Padding = new Thickness(0) };
            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headingRow = new DockPanel();
            var exit = new Button { Content = "\uE8BB", Style = DetailUi.Style("DetailDialogCloseButtonStyle"),
                FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 12, ToolTip = "Đóng popup" };
            exit.Click += (sender, args) => Close();
            DockPanel.SetDock(exit, Dock.Right); headingRow.Children.Add(exit);
            var titleBlock = new StackPanel();
            titleBlock.Children.Add(_heading);
            _meta.Margin = new Thickness(0, 7, 0, 0); titleBlock.Children.Add(_meta);
            headingRow.Children.Add(titleBlock);
            root.Children.Add(new Border { Style = DetailUi.Style("DetailDialogHeaderPanelStyle"), Child = headingRow });
            _scroll = new ScrollViewer { Content = _body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Background = Brushes.White };
            Grid.SetRow(_scroll, 1); root.Children.Add(_scroll);
            var footerSurface = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = _footer };
            Grid.SetRow(footerSurface, 2); root.Children.Add(footerSurface);
            shell.Child = root; Content = shell;
            Closing += (sender, args) => { if (!_allowClose && !CanDiscard()) args.Cancel = true; };
            PreviewKeyDown += (sender, args) =>
            {
                if (args.Key != Key.Escape) return;
                args.Handled = true;
                if (_positionPicker != null && _positionPicker.CloseDropdownIfOpen()) return;
                Close();
            };
            Render(initialMode, true);
        }

        private bool LoadRecord()
        {
            var result = _vm.LayBanSachChiTiet(_id);
            if (result == null || result.Rows.Count == 0)
            {
                return false;
            }
            _record = result.Rows[0];
            return true;
        }

        private void Render(BanSachPopupMode requestedMode, bool reload)
        {
            try
            {
                if ((reload || _record == null) && !LoadRecord())
                {
                    _body.Children.Clear(); _footer.Children.Clear();
                    _body.Children.Add(new TextBlock { Text = "Không tìm thấy bản sách.", Margin = new Thickness(0, 0, 0, 12) });
                    AddButton("Đóng", () => Close());
                    return;
                }
                var status = (BanSachTrangThai)SachUi.Int(_record, "TrangThai");
                _mode = BanSachPopupMode.Detail;
                _heading.Text = "Chi tiết bản sách";
                Title = "Chi tiết bản sách";
                // Do not resize/recreate the Window when switching VIEW and EDIT.
                Width = Math.Min(MaxWidth, 760);
                Height = MaxHeight;
                _body.Margin = new Thickness(20, 18, 20, 8);
                _meta.Children.Clear();
                var code = DetailUi.SelectableValue(SachUi.Str(_record, "MaBanSach"));
                code.FontFamily = new FontFamily("Consolas"); code.Foreground = Brushes.White;
                code.FontWeight = FontWeights.SemiBold; code.Margin = new Thickness(0, 0, 14, 0);
                _meta.Children.Add(code);
                _meta.Children.Add(DetailUi.Badge(SachUi.Status(_record["TrangThai"])));
                _body.Children.Clear(); _footer.Children.Clear();
                _inlineEditors.Clear();
                _condition = null; _note = null; _positionPicker = null; _positionDataLoaded = false; _validation = null;
                _bookLink = null; _historyCard = null;
                if (requestedMode == BanSachPopupMode.Place && _importPlacementFlow &&
                    _allowModification && status == BanSachTrangThai.CoSan)
                {
                    _mode = BanSachPopupMode.Place;
                    Title = "Xếp bản sách";
                    _heading.Text = "XẾP BẢN SÁCH";
                    Height = Math.Min(MaxHeight, 545);
                    BuildPlacement();
                    _scroll.ScrollToHome();
                    return;
                }
                BuildDetail(status);
                ApplyMode();
                if (_allowModification && requestedMode == BanSachPopupMode.Edit &&
                    (status == BanSachTrangThai.CoSan || status == BanSachTrangThai.DangMuon))
                    EnterEdit();
                _scroll.ScrollToHome();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                MessageBox.Show(this, "Không thể tải giao diện bản sách. Vui lòng thử lại.", "Bản sách",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                _mode = BanSachPopupMode.Detail;
                _body.Children.Clear(); _footer.Children.Clear();
                _body.Children.Add(new TextBlock { Text = "Không thể tải chi tiết bản sách.", Margin = new Thickness(0, 0, 0, 12) });
                AddButton("Đóng", () => Close());
            }
        }

        private StackPanel Section(string title, bool compact = false)
        {
            var section = DetailUi.Section(title);
            section.Children.Add(new Border { Height = 1, Margin = new Thickness(0, 1, 0, compact ? 8 : 10),
                Background = (Brush)Application.Current.FindResource("BrushPopupSectionBorder") });
            _body.Children.Add(new Border { Style = DetailUi.Style("DetailDialogSectionStyle"),
                Child = section, Padding = new Thickness(compact ? 14 : 16),
                Margin = new Thickness(0, 0, 0, compact ? 4 : 12) });
            return section;
        }

        private Button AddButton(string text, Action onClick, bool primary = false, bool danger = false)
        {
            var button = SachUi.Button(text, primary);
            if (danger)
            {
                var style = Application.Current.TryFindResource("DangerButtonStyle") as Style;
                if (style != null) button.Style = style;
            }
            button.Click += (sender, args) => onClick();
            _footer.Children.Add(button);
            return button;
        }

        // The original detail cards are shared by VIEW and EDIT; only editable values
        // toggle between their read-only presentation and the existing input controls.
        private static Grid DetailPair(FrameworkElement left, FrameworkElement right)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            left.Margin = new Thickness(0, 0, 10, 4);
            right.Margin = new Thickness(10, 0, 0, 4);
            Grid.SetColumn(right, 1);
            grid.Children.Add(left); grid.Children.Add(right);
            return grid;
        }

        private StackPanel EditableField(string label, string value, FrameworkElement input)
        {
            var field = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            field.Children.Add(new TextBlock { Text = label, Style = DetailUi.Style("DetailLabelStyle") });
            var display = DetailUi.SelectableValue(value);
            field.Children.Add(display);
            field.Children.Add(input);
            _inlineEditors.Add(Tuple.Create<FrameworkElement, FrameworkElement>(display, input));
            return field;
        }

        private void Validation(StackPanel parent)
        {
            _validation = new TextBlock { Foreground = Brushes.Firebrick, FontSize = 13,
                Margin = new Thickness(0, 4, 0, 10), TextWrapping = TextWrapping.Wrap,
                Visibility = Visibility.Collapsed };
            parent.Children.Add(_validation);
        }

        private void ShowError(string message)
        {
            if (_validation == null) return;
            _validation.Text = message;
            _validation.Visibility = string.IsNullOrEmpty(message) ? Visibility.Collapsed : Visibility.Visible;
        }

        // Compact placement-only mode; detail and edit retain their original fields and actions.
        // Uses the existing batch placement transaction for one copy, so a concurrent placement
        // is rejected without silently relocating an already assigned copy.
        private void BuildPlacement()
        {
            _oldPosition = _record["ViTriSachId"] == DBNull.Value ? (int?)null :
                Convert.ToInt32(_record["ViTriSachId"]);
            var identification = Section("BẢN SÁCH CẦN XẾP", true);
            identification.Children.Add(DetailUi.Field("Đầu sách", SachUi.Str(_record, "TieuDe")));
            identification.Children.Add(DetailUi.Pair("Mã bản sách", SachUi.Str(_record, "MaBanSach"),
                "Barcode", SachUi.Str(_record, "MaVach")));
            identification.Children.Add(DetailUi.Field("Vị trí hiện tại", SachUi.Str(_record, "ViTri")));
            var placement = Section("CHỌN VỊ TRÍ XẾP SÁCH", true);
            placement.Children.Add(SachUi.Label("XẾP VÀO VỊ TRÍ *"));
            _positionPicker = new ChonViTriSachControl();
            placement.Children.Add(_positionPicker);
            Validation(placement);
            try { _positionPicker.Load(_vm.LayViTriChoXep()); }
            catch (Exception ex) { ShowError("Không thể tải danh sách vị trí: " + ex.Message); }
            if (_oldPosition.HasValue)
                ShowError("Bản sách đã được xếp vị trí. Hãy làm mới danh sách để tránh chuyển vị trí ngoài ý muốn.");
            AddButton("Hủy", () => Close());
            AddButton("Xác nhận xếp vị trí", SavePlacement, true);
        }

        private void SavePlacement()
        {
            if (_mode != BanSachPopupMode.Place || _positionPicker == null) return;
            if (!_placementReceiptId.HasValue)
            { ShowError("Không xác định được phiếu nhập của bản sách."); return; }
            if (_oldPosition.HasValue)
            { ShowError("Bản sách đã có vị trí. Không thể xếp mới từ phiếu nhập."); return; }
            int? selected = _positionPicker.SelectedPositionId;
            if (!selected.HasValue)
            {
                _positionPicker.ShowError("Vui lòng chọn vị trí để xếp bản sách.");
                _positionPicker.FocusInput();
                return;
            }
            // The batch method rechecks receipt ownership, copy state and destination
            // under one SQL transaction, including the single-copy case.
            var result = _vm.XepViTriHangLoat(_placementReceiptId.Value, new[] { _id }, selected.Value);
            if (!result.Success) { ShowError(result.Message); return; }
            _allowClose = true;
            RefreshList();
            MessageBox.Show(this, result.Message, "Xếp bản sách", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }

        private void BuildDetail(BanSachTrangThai status)
        {
            var book = Section("ĐẦU SÁCH");
            var title = DetailUi.SelectableValue(SachUi.Str(_record, "TieuDe"));
            title.FontSize = 17; title.FontWeight = FontWeights.SemiBold; book.Children.Add(title);
            book.Children.Add(DetailUi.Field("ISBN", SachUi.Str(_record, "ISBN")));
            _bookLink = DetailUi.Link("Xem đầu sách →", () =>
            {
                // Navigation is available only in VIEW MODE.
                if (_mode == BanSachPopupMode.Edit) return;
                int bookId = SachUi.Int(_record, "DauSachId");
                _allowClose = true; Close();
                _navigate(new DauSachDetailView(bookId, _navigate, _list));
            });
            book.Children.Add(_bookLink);

            _originalBarcode = SachUi.Str(_record, "MaVach");
            _oldPosition = _record["ViTriSachId"] == DBNull.Value ? (int?)null : Convert.ToInt32(_record["ViTriSachId"]);
            _oldCondition = SachUi.Str(_record, "TinhTrang");
            _oldNote = SachUi.Str(_record, "GhiChu");
            _positionPicker = new ChonViTriSachControl();
            _condition = SachUi.TextBox(_oldCondition);
            _note = SachUi.TextBox(_oldNote);
            _note.AcceptsReturn = true; _note.TextWrapping = TextWrapping.Wrap;
            _note.Height = 88; _note.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _condition.TextChanged += (sender, args) => ShowError(null);
            _note.TextChanged += (sender, args) => ShowError(null);

            var info = Section("THÔNG TIN BẢN");
            // Barcode was IsReadOnly in the original Edit form; do not make it editable.
            info.Children.Add(DetailUi.Pair("Mã bản sách", SachUi.Str(_record, "MaBanSach"),
                "Barcode", _originalBarcode));
            info.Children.Add(DetailUi.Pair("Ngày nhập",
                _record["NgayNhap"] == DBNull.Value ? "—" : Convert.ToDateTime(_record["NgayNhap"]).ToString("dd/MM/yyyy"),
                "Giá trị", SachUi.Money(_record["GiaNhap"])));
            // Không hiển thị/cho sửa Tình trạng vật lý tự do; giữ giá trị cũ trong dữ liệu
            // để nghiệp vụ Mượn – Trả và lịch sử kiểm tra khi trả vẫn hoạt động.
            info.Children.Add(EditableField("Vị trí", SachUi.Str(_record, "ViTri"), _positionPicker));
            info.Children.Add(EditableField("Ghi chú", _oldNote, _note));
            Validation(info);

            if ((status == BanSachTrangThai.HuHong || status == BanSachTrangThai.Mat || status == BanSachTrangThai.Huy) &&
                _record.Table.Columns.Contains("LichSuNgayThayDoi") && _record["LichSuNgayThayDoi"] != DBNull.Value)
            {
                var history = Section("THAY ĐỔI TRẠNG THÁI GẦN NHẤT");
                _historyCard = _body.Children[_body.Children.Count - 1] as Border;
                history.Children.Add(DetailUi.Field("Loại thay đổi", SachUi.Str(_record, "LichSuLoaiThayDoi")));
                history.Children.Add(DetailUi.Field("Lý do / ghi chú", SachUi.Str(_record, "LichSuGhiChu")));
                history.Children.Add(DetailUi.Field("Thời gian", Convert.ToDateTime(_record["LichSuNgayThayDoi"]).ToString("dd/MM/yyyy HH:mm")));
                history.Children.Add(DetailUi.Field("Người thực hiện", SachUi.Str(_record, "LichSuNguoiThucHien")));
            }
        }

        private void ApplyMode()
        {
            bool editing = _mode == BanSachPopupMode.Edit;
            // Trong khi mượn chỉ cho sửa ghi chú. Vị trí/tình trạng vật lý giữ read-only.
            bool noteOnly = editing && (BanSachTrangThai)SachUi.Int(_record,"TrangThai") == BanSachTrangThai.DangMuon;
            _heading.Text = !editing ? "Chi tiết bản sách" : noteOnly ? "SỬA GHI CHÚ BẢN ĐANG MƯỢN" : "CHỈNH SỬA BẢN SÁCH";
            if (noteOnly && _note != null)
                _note.ToolTip = "Chỉ ghi chú quản lý được phép sửa khi bản sách đang mượn. Tình trạng vật lý, vị trí và trạng thái giữ nguyên.";
            foreach (var pair in _inlineEditors)
            {
                bool canEditField = editing && (!noteOnly || pair.Item2 == _note);
                pair.Item1.Visibility = canEditField ? Visibility.Collapsed : Visibility.Visible;
                pair.Item2.Visibility = canEditField ? Visibility.Visible : Visibility.Collapsed;
            }
            if (_bookLink != null) _bookLink.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
            if (_historyCard != null) _historyCard.Visibility = editing ? Visibility.Collapsed : Visibility.Visible;
            if (_validation != null && !editing) ShowError(null);
            _footer.Children.Clear();
            if (editing)
            {
                AddButton("Hủy chỉnh sửa", CancelEdit);
                AddButton("Lưu thay đổi", SaveEdit, true);
                return;
            }
            var status = (BanSachTrangThai)SachUi.Int(_record, "TrangThai");
            AddButton("Đóng", () => Close());
            if (_allowModification && (status == BanSachTrangThai.CoSan || status == BanSachTrangThai.DangMuon))
                AddButton(status == BanSachTrangThai.DangMuon ? "Sửa ghi chú" : "Sửa thông tin", EnterEdit);
            if (_allowModification && status == BanSachTrangThai.HuHong)
                AddButton("Đưa vào sử dụng lại", Restore);
            if (_allowModification && (status == BanSachTrangThai.CoSan || status == BanSachTrangThai.HuHong || status == BanSachTrangThai.Mat))
                AddButton("Hủy bản sách", CancelCopy, false, true);
        }

        private void EnterEdit()
        {
            if (!_allowModification) return;
            var state = (BanSachTrangThai)SachUi.Int(_record, "TrangThai");
            if (state != BanSachTrangThai.CoSan && state != BanSachTrangThai.DangMuon) return;
            try
            {
                // Reuse the lookup and selection semantics of the old edit form.
                if (state == BanSachTrangThai.CoSan && !_positionDataLoaded)
                {
                    _positionPicker.Load(_vm.LayViTriChoXep(), _oldPosition,
                        _oldPosition.HasValue ? _vm.LayViTriSach(_oldPosition.Value) : null);
                    _positionDataLoaded = true;
                }
                RestoreInputs();
                _mode = BanSachPopupMode.Edit;
                ApplyMode();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                MessageBox.Show(this, "Không thể tải dữ liệu vị trí sách. Vui lòng thử lại.", "Bản sách",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RestoreInputs()
        {
            if (_positionDataLoaded) _positionPicker.SetSelectedPositionId(_oldPosition);
            _condition.Text = _oldCondition;
            _note.Text = _oldNote;
            ShowError(null);
        }

        private void CancelEdit()
        {
            RestoreInputs();
            _mode = BanSachPopupMode.Detail;
            ApplyMode();
        }

        private int? SelectedPosition()
        {
            return _positionPicker == null ? (int?)null : _positionPicker.SelectedPositionId;
        }
        private bool IsDirty()
        {
            if (_mode == BanSachPopupMode.Place && _positionPicker != null)
                return SelectedPosition().HasValue && SelectedPosition() != _oldPosition;
            if (_mode == BanSachPopupMode.Edit && _condition != null && _note != null)
            {
                if ((BanSachTrangThai)SachUi.Int(_record,"TrangThai") == BanSachTrangThai.DangMuon)
                    return !string.Equals(_note.Text ?? "", _oldNote ?? "", StringComparison.Ordinal);
                return SelectedPosition() != _oldPosition ||
                    !string.Equals(_condition.Text ?? "", _oldCondition ?? "", StringComparison.Ordinal) ||
                    !string.Equals(_note.Text ?? "", _oldNote ?? "", StringComparison.Ordinal);
            }
            return false;
        }
        private bool CanDiscard()
        {
            if (!IsDirty()) return true;
            var confirmation = SachUi.ConfirmationWindow(this, "Bỏ thay đổi?",
                "Các thay đổi chưa lưu sẽ bị hủy. Bạn có muốn đóng?",
                "Bỏ thay đổi", true);
            var panel = confirmation.Content as StackPanel;
            var actions = panel == null || panel.Children.Count == 0 ? null :
                panel.Children[panel.Children.Count - 1] as WrapPanel;
            var keepEditing = actions == null || actions.Children.Count == 0 ? null : actions.Children[0] as Button;
            if (keepEditing != null) { keepEditing.Content = "Tiếp tục chỉnh sửa"; keepEditing.MinWidth = 148; }
            return confirmation.ShowDialog() == true;
        }
        private void RefreshList()
        {
            var refresher = _list as ISachRefresh;
            if (refresher != null) refresher.RefreshData();
        }
        private void SaveEdit()
        {
            bool borrowed = (BanSachTrangThai)SachUi.Int(_record,"TrangThai") == BanSachTrangThai.DangMuon;
            if (!borrowed && !SelectedPosition().HasValue) { _positionPicker.ShowError("Vui lòng chọn vị trí sách."); _positionPicker.FocusInput(); return; }
            var result = borrowed
                ? _vm.CapNhatGhiChuBanDangMuon(_id, _note.Text, Convert.ToString(_record["OriginalSnapshot"]))
                : _vm.CapNhatBanSach(_id, _originalBarcode, SelectedPosition(), _condition.Text, _note.Text, Convert.ToString(_record["OriginalSnapshot"]));
            if (!result.Success) { ShowError(result.Message); return; }
            RefreshList();
            MessageBox.Show(this, result.Message, "Bản sách", MessageBoxButton.OK, MessageBoxImage.Information);
            if (_importPlacementFlow) { Close(); return; } // Back to the same receipt-copy list; no follow-up relocation from here.
            Render(BanSachPopupMode.Detail, true);
        }
        private void CancelCopy()
        {
            if (RecordDetailDialogs.CancelBanSach(this, _id, _userId, RefreshList))
                Render(BanSachPopupMode.Detail, true);
        }
        private void Restore()
        {
            if (RecordDetailDialogs.RestoreBanSach(this, _id, _userId, RefreshList))
                Render(BanSachPopupMode.Detail, true);
        }

    }

}
