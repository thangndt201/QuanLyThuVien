using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using QLThuVien.BUS.QuanLyDocGia;
using QLThuVien.ET.DungChung;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.Views.QuanLyDocGia
{
    internal sealed class DocGiaDialogLayout
    {
        public StackPanel Form { get; set; }
        public StackPanel Footer { get; set; }
    }

    internal static class DocGiaDialogUi
    {
        public static Window CreateWindow(string title, int width, int minHeight)
        {
            var group = title.Contains("Lý do") || title.Contains("Ngừng") ? PopupSizeGroup.Small : PopupSizeGroup.Standard;
            var window = new Window
            {
                Title = title,
                MinHeight = minHeight,
                SizeToContent = System.Windows.SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Background = Brushes.White,
                FontFamily = new FontFamily("Segoe UI")
            };
            // Preserve content-dependent differences inside each size group.
            double preferredWidth = group == PopupSizeGroup.Small ? Math.Min(520, width) :
                Math.Max(600, Math.Min(680, width + 80));
            PopupSizing.Apply(window, group, preferredWidth);
            return window;
        }

        public static DocGiaDialogLayout BuildLayout(Window window, string heading, string subtitle)
        {
            var root = new Grid { Background = (Brush)Application.Current.FindResource("BrushPopupBody") };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new StackPanel { Margin = new Thickness(24, 22, 24, 12) };
            header.Children.Add(new TextBlock
            {
                Text = heading,
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                header.Children.Add(new TextBlock
                {
                    Text = subtitle,
                    Foreground = Brush("#D9E6F6"),
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 0)
                });
            }
            var headerSurface = new Border
            {
                Background = (Brush)Application.Current.FindResource("BrushPopupHeader"),
                BorderBrush = Brush("#284766"),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = header
            };
            Grid.SetRow(headerSurface, 0);
            root.Children.Add(headerSurface);

            var form = new StackPanel { Margin = new Thickness(24, 0, 24, 8) };
            var scroll = new ScrollViewer
            {
                Content = form,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = Math.Max(190, SystemParameters.WorkArea.Height * 0.55),
                PanningMode = PanningMode.VerticalOnly
            };
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);

            var footerBorder = new Border
            {
                BorderBrush = (Brush)Application.Current.FindResource("BrushPopupSectionBorder"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(24, 16, 24, 20),
                Background = (Brush)Application.Current.FindResource("BrushPopupFooter")
            };
            var footer = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            footerBorder.Child = footer;
            Grid.SetRow(footerBorder, 2);
            root.Children.Add(footerBorder);

            window.Content = root;
            return new DocGiaDialogLayout { Form = form, Footer = footer };
        }

        public static TextBlock Label(string text)
        {
            var label = new TextBlock { Text = text, Margin = new Thickness(0, 10, 0, 5) };
            ApplyStyle(label, "FieldLabel");
            return label;
        }

        public static TextBlock ErrorText()
        {
            var text = new TextBlock { Visibility = Visibility.Collapsed };
            ApplyStyle(text, "InlineValidationErrorTextStyle");
            return text;
        }

        public static Button Button(string text, bool primary)
        {
            var b = new Button
            {
                Content = text,
                Height = 40,
                MinWidth = 105,
                Margin = new Thickness(8, 0, 0, 0)
            };
            ApplyStyle(b, primary ? "PrimaryButton" : "SecondaryButton");
            return b;
        }

        public static void StyleTextBox(TextBox box)
        {
            ApplyStyle(box, "ModernTextBox");
            box.FontWeight = FontWeights.Normal;
        }

        public static void StyleDialogComboBox(ComboBox combo)
        {
            ApplyStyle(combo, "ReaderDialogComboBoxStyle");
            combo.FontWeight = FontWeights.Normal;
            combo.MaxDropDownHeight = 280;
            combo.IsTextSearchEnabled = true;
        }

        public static void Add(StackPanel panel, string label, UIElement input)
        {
            panel.Children.Add(Label(label));
            panel.Children.Add(input);
        }

        public static void Add(StackPanel panel, string label, UIElement input, TextBlock error)
        {
            Add(panel, label, input);
            if (error != null) panel.Children.Add(error);
        }

        public static void MakeDatePickerTextReadOnly(DatePicker picker)
        {
            if (picker == null) return;
            picker.Loaded += delegate
            {
                picker.ApplyTemplate();
                var textBox = picker.Template == null ? null : picker.Template.FindName("PART_TextBox", picker) as DatePickerTextBox;
                if (textBox != null)
                {
                    textBox.IsReadOnly = true;
                    textBox.IsTabStop = false;
                }
            };
        }

        public static void ApplyStyle(FrameworkElement element, string key)
        {
            if (Application.Current == null) return;
            var style = Application.Current.TryFindResource(key) as Style;
            if (style != null) element.Style = style;
        }

        private static Brush Brush(string hex)
        {
            return (Brush)new BrushConverter().ConvertFromString(hex);
        }
    }

    public class DocGiaEditDialog : Window
    {
        private readonly TextBox _hoTen = new TextBox { Height = 40 };
        private readonly DatePicker _ngaySinh = new DatePicker { Height = 40 };
        private readonly ComboBox _gioiTinh = new ComboBox { Height = 40 };
        private readonly TextBox _sdt = new TextBox { Height = 40 };
        private readonly TextBox _email = new TextBox { Height = 40 };
        private readonly TextBox _diaChi = new TextBox { Height = 76, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top };
        private readonly TextBlock _hoTenError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _ngaySinhError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _gioiTinhError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _sdtError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _emailError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _generalError = DocGiaDialogUi.ErrorText();
        private readonly Button _ok;
        private readonly bool _isCreate;
        private bool _hasSubmitted;
        private bool _isSubmitting;
        private bool _inlineMode;
        private string _baseline;
        public event Action InlineCancelled;
        public event Action InlineSaved;
        public bool IsDirty { get { return Snapshot() != _baseline; } }
        private string Snapshot()
        {
            return string.Join("|", _hoTen.Text, _ngaySinh.SelectedDate.HasValue ? _ngaySinh.SelectedDate.Value.ToString("yyyyMMdd") : "",
                _gioiTinh.SelectedIndex.ToString(), _sdt.Text, _email.Text, _diaChi.Text);
        }
        // Rehost the *same* edit controls/SaveAction in reader detail slide-over; no second form implementation.
        public UIElement DetachForInline(Action goBack, Action closePanel)
        {
            _inlineMode = true;
            var ui = Content as UIElement;
            Content = null;
            var grid = ui as Grid;
            if (grid != null && grid.RowDefinitions.Count >= 3)
            {
                // In embedded edit mode, Back navigates to reader detail, X closes the entire slide.
                var headerSurface = grid.Children.Cast<UIElement>()
                    .FirstOrDefault(c => Grid.GetRow(c) == 0) as Border;
                var headings = headerSurface == null ? null : headerSurface.Child as StackPanel;
                if (headings != null)
                {
                    var tools = new DockPanel { LastChildFill = false, Margin = new Thickness(0,0,0,7) };
                    var back = new Button { Content = "←", Width = 40, Height = 32,
                        Style = DetailUi.Style("DetailDialogCloseButtonStyle"), ToolTip = "Quay lại chi tiết độc giả" };
                    back.Click += (sender,args) => goBack();
                    tools.Children.Add(back);
                    var close = new Button { Content = "✕", Width = 40, Height = 32,
                        Style = DetailUi.Style("DetailDialogCloseButtonStyle"), ToolTip = "Đóng panel" };
                    DockPanel.SetDock(close,Dock.Right);
                    close.Click += (sender,args) => closePanel();
                    tools.Children.Add(close);
                    headings.Children.Insert(0, tools);
                }
                grid.RowDefinitions[1].Height = new GridLength(1, GridUnitType.Star);
                foreach (UIElement child in grid.Children)
                {
                    var scroll = child as ScrollViewer;
                    if (scroll != null && Grid.GetRow(scroll) == 1)
                    {
                        scroll.MaxHeight = double.PositiveInfinity;
                        scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                    }
                }
            }
            return ui;
        }


        public string HoTen { get { return _hoTen.Text; } }
        public DateTime? NgaySinh { get { return _ngaySinh.SelectedDate; } }
        public byte? GioiTinh { get { return _gioiTinh.SelectedIndex <= 0 || _gioiTinh.SelectedIndex > 2 ? (byte?)null : (byte)_gioiTinh.SelectedIndex; } }
        public string SoDienThoai { get { return _sdt.Text; } }
        public string Email { get { return _email.Text; } }
        public string DiaChi { get { return _diaChi.Text; } }
        public Func<OperationResult> SaveAction { get; set; }
        public OperationResult SaveResult { get; private set; }

        public DocGiaEditDialog(DataRowView row)
        {
            _isCreate = row == null;
            string title = _isCreate ? "Thêm độc giả" : "Sửa thông tin độc giả";
            var w = DocGiaDialogUi.CreateWindow(title, 520, 500);
            CopyWindowSettings(w);

            DocGiaDialogUi.StyleTextBox(_hoTen);
            DocGiaDialogUi.StyleTextBox(_sdt);
            DocGiaDialogUi.StyleTextBox(_email);
            DocGiaDialogUi.StyleTextBox(_diaChi);
            DocGiaDialogUi.StyleDialogComboBox(_gioiTinh);
            _hoTen.MaxLength = 150; _sdt.MaxLength = 20; _email.MaxLength = 100; _diaChi.MaxLength = 300;
            DocGiaDialogUi.MakeDatePickerTextReadOnly(_ngaySinh);

            _gioiTinh.Items.Add("— Chưa chọn —");
            _gioiTinh.Items.Add("Nam");
            _gioiTinh.Items.Add("Nữ");
            // "Khác" is historical display-only and cannot be submitted by Add/Edit.
            _gioiTinh.SelectedIndex = 0;

            if (row != null)
            {
                _hoTen.Text = Convert.ToString(row["HoTen"]);
                _sdt.Text = Convert.ToString(row["SoDienThoai"]);
                _email.Text = Convert.ToString(row["Email"]);
                _diaChi.Text = Convert.ToString(row["DiaChi"]);
                if (row["NgaySinh"] != DBNull.Value) _ngaySinh.SelectedDate = Convert.ToDateTime(row["NgaySinh"]);
                if (row["GioiTinh"] != DBNull.Value)
                {
                    int value = Convert.ToInt32(row["GioiTinh"]);
                    if (value == 3)
                    {
                        _gioiTinh.Items.Add("Khác (dữ liệu cũ - vui lòng chọn Nam/Nữ)");
                        _gioiTinh.SelectedIndex = 3;
                    }
                    else _gioiTinh.SelectedIndex = value == 1 || value == 2 ? value : 0;
                }
            }

            // Keep historical out-of-range dates visible without mutating them on load.
            DateTime today = DateTime.Today;
            if (!_ngaySinh.SelectedDate.HasValue || string.IsNullOrEmpty(DocGiaBUS.KiemTraNgaySinh(_ngaySinh.SelectedDate)))
            {
                _ngaySinh.DisplayDateStart = today.AddYears(-101).AddDays(1);
                _ngaySinh.DisplayDateEnd = today.AddYears(-16);
            }
            var layout = DocGiaDialogUi.BuildLayout(this, title.ToUpperInvariant(), _isCreate ? "" : "Mã độc giả không được thay đổi.");
            DocGiaDialogUi.Add(layout.Form, "Họ tên *", _hoTen, _hoTenError);
            DocGiaDialogUi.Add(layout.Form, "Ngày sinh *", _ngaySinh, _ngaySinhError);
            DocGiaDialogUi.Add(layout.Form, "Giới tính *", _gioiTinh, _gioiTinhError);
            DocGiaDialogUi.Add(layout.Form, "Số điện thoại *", _sdt, _sdtError);
            DocGiaDialogUi.Add(layout.Form, "Email *", _email, _emailError);
            DocGiaDialogUi.Add(layout.Form, "Địa chỉ", _diaChi);
            layout.Form.Children.Add(_generalError);

            var cancel = DocGiaDialogUi.Button("Hủy", false);
            _ok = DocGiaDialogUi.Button(_isCreate ? "Thêm độc giả" : "Lưu thay đổi", true);
            cancel.Click += delegate { if (!_isSubmitting) { if (_inlineMode) InlineCancelled?.Invoke(); else DialogResult = false; } };
            _ok.Click += delegate
            {
                if (_isSubmitting) return;
                _hasSubmitted = true;

                // Submit luôn chạy được. Khi click mới validate toàn bộ form và giữ nguyên dữ liệu nếu có lỗi.
                if (!ValidateForm(true)) return;

                _hoTen.Text = NormalizeSpaces(_hoTen.Text);
                _sdt.Text = (_sdt.Text ?? string.Empty).Trim();
                _email.Text = (_email.Text ?? string.Empty).Trim().ToLowerInvariant();
                _diaChi.Text = (_diaChi.Text ?? string.Empty).Trim();
                _generalError.Visibility = Visibility.Collapsed;

                if (SaveAction != null)
                {
                    SetSubmitting(true);
                    try
                    {
                        SaveResult = SaveAction();
                    }
                    catch
                    {
                        SaveResult = OperationResult.Fail("Không thể lưu độc giả lúc này.");
                    }

                    if (SaveResult == null || !SaveResult.Success)
                    {
                        SetSubmitting(false);
                        ShowBusinessError(SaveResult == null ? OperationResult.Fail("Không thể lưu độc giả lúc này.") : SaveResult);
                        return;
                    }
                }
                if (_inlineMode) { _baseline = Snapshot(); InlineSaved?.Invoke(); } else DialogResult = true;
            };
            layout.Footer.Children.Add(cancel);
            layout.Footer.Children.Add(_ok);
            _hoTen.TextChanged += delegate { ValidateForm(false); };
            _sdt.TextChanged += delegate { ValidateForm(false); };
            _email.TextChanged += delegate { ValidateForm(false); };
            _ngaySinh.SelectedDateChanged += delegate { ValidateForm(false); };
            _gioiTinh.SelectionChanged += delegate { ValidateForm(false); };
            ValidateForm(false);
            _baseline = Snapshot();
        }

        private bool ValidateForm(bool showErrors)
        {
            string hoTen = NormalizeSpaces(_hoTen.Text);
            string sdt = (_sdt.Text ?? string.Empty).Trim();
            string email = (_email.Text ?? string.Empty).Trim();

            string hoTenMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(hoTen)) hoTenMessage = "Họ tên là bắt buộc.";
            else if (hoTen.Length > 150) hoTenMessage = "Họ tên tối đa 150 ký tự.";
            else if (!IsValidName(hoTen)) hoTenMessage = "Họ tên chỉ nên gồm chữ cái và các dấu tên hợp lệ.";

            string ngaySinhMessage = DocGiaBUS.KiemTraNgaySinh(_ngaySinh.SelectedDate);
            string gioiTinhMessage = _gioiTinh.SelectedIndex <= 0 || _gioiTinh.SelectedIndex > 2 ? "Vui lòng chọn giới tính Nam hoặc Nữ." : string.Empty;

            string sdtMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(sdt)) sdtMessage = "Số điện thoại là bắt buộc.";
            else if (!Regex.IsMatch(sdt, @"^[0-9]+$")) sdtMessage = "Số điện thoại chỉ được chứa chữ số.";
            else if (sdt.Length < 10 || sdt.Length > 11) sdtMessage = "Số điện thoại phải gồm từ 10 đến 11 chữ số.";

            string emailMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(email)) emailMessage = "Email là bắt buộc.";
            else if (!Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$")) emailMessage = "Email không đúng định dạng.";

            // Với form Thêm: trước Submit đầu tiên tuyệt đối không hiện lỗi đỏ.
            // Sau Submit, mỗi lần user sửa field thì ValidateForm(false) cập nhật lỗi ngay.
            bool showCreateErrors = showErrors || _hasSubmitted;
            SetError(_hoTenError, hoTenMessage, showCreateErrors);
            SetError(_ngaySinhError, ngaySinhMessage, showCreateErrors);
            SetError(_gioiTinhError, gioiTinhMessage, showCreateErrors);
            SetError(_sdtError, sdtMessage, showCreateErrors);
            SetError(_emailError, emailMessage, showCreateErrors);

            bool valid = string.IsNullOrEmpty(hoTenMessage) && string.IsNullOrEmpty(ngaySinhMessage)
                && string.IsNullOrEmpty(gioiTinhMessage) && string.IsNullOrEmpty(sdtMessage) && string.IsNullOrEmpty(emailMessage);

            // Form Thêm độc giả: nút luôn active, chỉ disable tạm khi đang Save để chống double click.
            // Form Sửa giữ nguyên behavior trước đây để không thay đổi ngoài phạm vi yêu cầu.
            _ok.IsEnabled = !_isSubmitting;
            return valid;
        }


        private void SetSubmitting(bool value)
        {
            _isSubmitting = value;
            _ok.IsEnabled = !value;
        }

        private void ShowBusinessError(OperationResult result)
        {
            string code = result == null ? string.Empty : result.Code ?? string.Empty;
            string message = result == null ? "Không thể lưu độc giả lúc này." : result.Message;
            if (code == "DOCGIA_EMAIL_EXISTS" || code.StartsWith("EMAIL", StringComparison.OrdinalIgnoreCase))
            {
                SetError(_emailError, message, true);
                _email.Focus();
                return;
            }
            if (code == "DOCGIA_PHONE_EXISTS" || code.StartsWith("SDT", StringComparison.OrdinalIgnoreCase))
            {
                SetError(_sdtError, message, true);
                _sdt.Focus();
                return;
            }
            if (code.StartsWith("HOTEN", StringComparison.OrdinalIgnoreCase)) { SetError(_hoTenError, message, true); _hoTen.Focus(); return; }
            if (code.StartsWith("NGAYSINH", StringComparison.OrdinalIgnoreCase)) { SetError(_ngaySinhError, message, true); return; }
            if (code.StartsWith("GIOITINH", StringComparison.OrdinalIgnoreCase)) { SetError(_gioiTinhError, message, true); return; }
            _generalError.Text = message;
            _generalError.Visibility = Visibility.Visible;
        }

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace((value ?? string.Empty).Trim(), @"\s+", " ");
        }

        private static bool IsValidName(string value)
        {
            bool hasLetter = false;
            foreach (char c in value)
            {
                if (char.IsLetter(c)) { hasLetter = true; continue; }
                if (char.IsWhiteSpace(c) || c == '-' || c == '\'' || c == '’' || c == '.') continue;
                return false;
            }
            return hasLetter;
        }

        private static void SetError(TextBlock block, string message, bool show)
        {
            block.Text = message;
            block.Visibility = show && !string.IsNullOrEmpty(message) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void CopyWindowSettings(Window source)
        {
            Title = source.Title; Width = source.Width; MinWidth = source.MinWidth; MinHeight = source.MinHeight; MaxHeight = source.MaxHeight;
            SizeToContent = source.SizeToContent; WindowStartupLocation = source.WindowStartupLocation; ResizeMode = source.ResizeMode;
            ShowInTaskbar = source.ShowInTaskbar; Background = source.Background; FontFamily = source.FontFamily;
        }
    }

    public class CapTaiKhoanDocGiaDialog : Window
    {
        private readonly TextBox _username = new TextBox { Height = 40, MaxLength = 50 };
        private readonly TextBox _email = new TextBox { Height = 40, IsReadOnly = true };
        private readonly PasswordInputControl _password = new PasswordInputControl { Height = 42 };
        private readonly PasswordInputControl _confirmPassword = new PasswordInputControl { Height = 42 };
        private readonly TextBlock _usernameError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _passwordError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _confirmError = DocGiaDialogUi.ErrorText();
        private readonly TextBlock _generalError = DocGiaDialogUi.ErrorText();
        private readonly Button _ok;

        public string TenDangNhap { get { return (_username.Text ?? string.Empty).Trim(); } }
        public string MatKhauTam { get { return _password.Password; } }
        public string XacNhanMatKhau { get { return _confirmPassword.Password; } }
        public Func<OperationResult> SaveAction { get; set; }
        public OperationResult SaveResult { get; private set; }

        public CapTaiKhoanDocGiaDialog(string maDocGia, string hoTen, string email)
        {
            var w = DocGiaDialogUi.CreateWindow("Cấp tài khoản", 560, 520);
            CopyWindowSettings(w);
            DocGiaDialogUi.StyleTextBox(_username);
            DocGiaDialogUi.StyleTextBox(_email);
            _email.Text = string.IsNullOrWhiteSpace(email) ? "—" : email.Trim();

            var layout = DocGiaDialogUi.BuildLayout(this, "CẤP TÀI KHOẢN", "Tạo tài khoản đăng nhập và liên kết với hồ sơ độc giả hiện có.");
            layout.Form.Children.Add(DocGiaDialogUi.Label("Độc giả"));
            var reader = DetailUi.SelectableValue((maDocGia ?? string.Empty) + " - " + (hoTen ?? string.Empty));
            reader.FontWeight = FontWeights.SemiBold;
            layout.Form.Children.Add(reader);
            DocGiaDialogUi.Add(layout.Form, "Tên đăng nhập *", _username, _usernameError);
            DocGiaDialogUi.Add(layout.Form, "Email", _email);
            DocGiaDialogUi.Add(layout.Form, "Mật khẩu tạm thời *", _password, _passwordError);
            DocGiaDialogUi.Add(layout.Form, "Xác nhận mật khẩu *", _confirmPassword, _confirmError);
            layout.Form.Children.Add(DocGiaDialogUi.Label("Vai trò"));
            var role = DetailUi.SelectableValue("Độc giả");
            role.FontWeight = FontWeights.SemiBold;
            layout.Form.Children.Add(role);
            layout.Form.Children.Add(_generalError);

            var cancel = DocGiaDialogUi.Button("Hủy", false);
            _ok = DocGiaDialogUi.Button("Tạo tài khoản", true);
            cancel.Click += delegate { DialogResult = false; };
            _ok.Click += delegate
            {
                if (!ValidateForm(true)) return;
                _generalError.Visibility = Visibility.Collapsed;
                if (SaveAction != null)
                {
                    SaveResult = SaveAction();
                    if (SaveResult == null || !SaveResult.Success)
                    {
                        ShowBusinessError(SaveResult == null ? OperationResult.Fail("Không thể tạo tài khoản lúc này.") : SaveResult);
                        return;
                    }
                }
                DialogResult = true;
            };
            layout.Footer.Children.Add(cancel);
            layout.Footer.Children.Add(_ok);
            _username.TextChanged += delegate { ValidateForm(false); };
            ValidateForm(false);
        }

        private bool ValidateForm(bool showErrors)
        {
            string username = TenDangNhap;
            string userMessage = string.Empty;
            if (username.Length == 0) userMessage = "Tên đăng nhập là bắt buộc.";
            else if (!Regex.IsMatch(username, @"^[A-Za-z0-9._]{4,50}$")) userMessage = "Tên đăng nhập phải từ 4-50 ký tự và chỉ gồm chữ, số, dấu chấm hoặc gạch dưới.";

            string passwordMessage = string.Empty;
            if (string.IsNullOrEmpty(MatKhauTam)) passwordMessage = "Mật khẩu tạm thời là bắt buộc.";
            else if (MatKhauTam.Length < 8) passwordMessage = "Mật khẩu tạm thời phải có ít nhất 8 ký tự.";

            string confirmMessage = string.Empty;
            if (string.IsNullOrEmpty(XacNhanMatKhau)) confirmMessage = "Vui lòng xác nhận mật khẩu.";
            else if (MatKhauTam != XacNhanMatKhau) confirmMessage = "Xác nhận mật khẩu không khớp.";

            SetError(_usernameError, userMessage, showErrors || username.Length > 0);
            SetError(_passwordError, passwordMessage, showErrors);
            SetError(_confirmError, confirmMessage, showErrors);
            bool valid = string.IsNullOrEmpty(userMessage) && string.IsNullOrEmpty(passwordMessage) && string.IsNullOrEmpty(confirmMessage);
            // PasswordInputControl không phát TextChanged công khai; giữ nút khả dụng và luôn validate lại khi bấm Save.
            _ok.IsEnabled = true;
            return valid;
        }

        private void ShowBusinessError(OperationResult result)
        {
            if (result != null && (result.Code == "USERNAME_EXISTS" || result.Code == "USERNAME_INVALID"))
            {
                SetError(_usernameError, result.Message, true);
                _username.Focus();
                return;
            }
            if (result != null && result.Code == "PASSWORD_INVALID")
            {
                SetError(_passwordError, result.Message, true);
                return;
            }
            if (result != null && result.Code == "PASSWORD_CONFIRM")
            {
                SetError(_confirmError, result.Message, true);
                return;
            }
            _generalError.Text = result == null ? "Không thể tạo tài khoản lúc này." : result.Message;
            _generalError.Visibility = Visibility.Visible;
        }

        private static void SetError(TextBlock block, string message, bool show)
        {
            block.Text = message;
            block.Visibility = show && !string.IsNullOrEmpty(message) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void CopyWindowSettings(Window source)
        {
            Title = source.Title; Width = source.Width; MinWidth = source.MinWidth; MinHeight = source.MinHeight; MaxHeight = source.MaxHeight;
            SizeToContent = source.SizeToContent; WindowStartupLocation = source.WindowStartupLocation; ResizeMode = source.ResizeMode;
            ShowInTaskbar = source.ShowInTaskbar; Background = source.Background; FontFamily = source.FontFamily;
        }
    }

    public class CapTheDialog : Window
    {
        private readonly ComboBox _docGia = new ComboBox { Height = 42, DisplayMemberPath = "Text", SelectedValuePath = "Id" };
        private readonly TextBox _ghiChu = new TextBox { Height = 82, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top };
        private readonly TextBlock _emptyText = new TextBlock { Foreground = Brushes.Gray, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 0), Visibility = Visibility.Collapsed };
        private readonly TextBlock _errorText = DocGiaDialogUi.ErrorText();
        private readonly Button _ok;

        public int? DocGiaId { get { return _docGia.SelectedValue == null ? (int?)null : Convert.ToInt32(_docGia.SelectedValue); } }
        public DateTime? NgayCap { get { return DateTime.Today; } }
        public DateTime? NgayHetHan { get { return DateTime.Today.AddYears(1); } }
        public string GhiChu { get { return _ghiChu.Text; } }

        public CapTheDialog(IEnumerable<LookupItem> docGia, DateTime ngayCap, DateTime ngayHetHan, int? preselectDocGiaId)
        {
            var w = DocGiaDialogUi.CreateWindow("Cấp thẻ thư viện", 540, 430);
            CopyWindowSettings(w);
            DocGiaDialogUi.StyleDialogComboBox(_docGia);
            DocGiaDialogUi.StyleTextBox(_ghiChu);
            _docGia.MaxDropDownHeight = 260;

            var items = docGia == null ? new List<LookupItem>() : new List<LookupItem>(docGia);
            _docGia.ItemsSource = items;
            if (preselectDocGiaId.HasValue) _docGia.SelectedValue = preselectDocGiaId.Value;
            if (_docGia.SelectedIndex < 0 && items.Count > 0) _docGia.SelectedIndex = 0;

            var layout = DocGiaDialogUi.BuildLayout(this, "CẤP THẺ THƯ VIỆN", "Thời hạn thẻ được hệ thống đặt tự động 1 năm.");
            DocGiaDialogUi.Add(layout.Form, "Độc giả *", _docGia);
            if (items.Count == 0)
            {
                _emptyText.Text = "Không còn độc giả đang hoạt động chưa được cấp thẻ.";
                _emptyText.Visibility = Visibility.Visible;
                _docGia.IsEnabled = false;
            }
            layout.Form.Children.Add(_emptyText);
            layout.Form.Children.Add(DocGiaDialogUi.Label("Ngày cấp"));
            var cap = DetailUi.SelectableValue(DateTime.Today.ToString("dd/MM/yyyy")); cap.FontWeight = FontWeights.SemiBold; layout.Form.Children.Add(cap);
            layout.Form.Children.Add(DocGiaDialogUi.Label("Ngày hết hạn"));
            var het = DetailUi.SelectableValue(DateTime.Today.AddYears(1).ToString("dd/MM/yyyy")); het.FontWeight = FontWeights.SemiBold; layout.Form.Children.Add(het);
            layout.Form.Children.Add(_errorText);
            DocGiaDialogUi.Add(layout.Form, "Ghi chú", _ghiChu);

            var cancel = DocGiaDialogUi.Button("Hủy", false);
            _ok = DocGiaDialogUi.Button("Cấp thẻ", true);
            cancel.Click += delegate { DialogResult = false; };
            _ok.Click += delegate { if (!ValidateForm(true)) return; DialogResult = true; };
            layout.Footer.Children.Add(cancel); layout.Footer.Children.Add(_ok);
            _docGia.SelectionChanged += delegate { ValidateForm(false); };
            ValidateForm(false);
        }

        private bool ValidateForm(bool showMessage)
        {
            string message = string.Empty;
            if (_docGia.Items.Count == 0) message = "Không còn độc giả phù hợp để cấp thẻ.";
            else if (_docGia.SelectedValue == null) message = "Vui lòng chọn độc giả.";
            bool valid = string.IsNullOrEmpty(message);
            _ok.IsEnabled = valid; _errorText.Text = message;
            _errorText.Visibility = !valid && (_docGia.Items.Count > 0 || showMessage) ? Visibility.Visible : Visibility.Collapsed;
            return valid;
        }

        private void CopyWindowSettings(Window source)
        {
            Title = source.Title; Width = source.Width; MinWidth = source.MinWidth; MinHeight = source.MinHeight; MaxHeight = source.MaxHeight;
            SizeToContent = source.SizeToContent; WindowStartupLocation = source.WindowStartupLocation; ResizeMode = source.ResizeMode;
            ShowInTaskbar = source.ShowInTaskbar; Background = source.Background; FontFamily = source.FontFamily;
        }
    }

    public class GiaHanTheDialog : Window
    {
        private readonly TextBox _lyDo = new TextBox { Height = 82, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top };
        private readonly DateTime _hanCu;
        private readonly DateTime _hanMoi;
        public DateTime? HanMoi { get { return _hanMoi; } }
        public string LyDo { get { return (_lyDo.Text ?? string.Empty).Trim(); } }

        public GiaHanTheDialog(string hoTen, string soThe, DateTime hanCu, DateTime hanGoiY)
        {
            _hanCu = hanCu.Date;
            var moc = _hanCu > DateTime.Today ? _hanCu : DateTime.Today;
            _hanMoi = moc.AddYears(1);
            var w = DocGiaDialogUi.CreateWindow("Gia hạn thẻ", 520, 400);
            CopyWindowSettings(w);
            DocGiaDialogUi.StyleTextBox(_lyDo);

            var layout = DocGiaDialogUi.BuildLayout(this, "GIA HẠN THẺ", hoTen + "  •  " + soThe);
            layout.Form.Children.Add(DocGiaDialogUi.Label("Hạn hiện tại"));
            var hienTai = DetailUi.SelectableValue(_hanCu.ToString("dd/MM/yyyy")); hienTai.FontWeight = FontWeights.SemiBold; layout.Form.Children.Add(hienTai);
            layout.Form.Children.Add(DocGiaDialogUi.Label("Hạn sau gia hạn"));
            var moi = DetailUi.SelectableValue(_hanMoi.ToString("dd/MM/yyyy")); moi.FontWeight = FontWeights.SemiBold; layout.Form.Children.Add(moi);
            layout.Form.Children.Add(new TextBlock { Text = _hanCu > DateTime.Today ? "Thẻ còn hạn: hệ thống cộng thêm 1 năm từ ngày hết hạn hiện tại." : "Thẻ đã hết hạn: hệ thống tính 1 năm từ ngày hôm nay.", Foreground = Brushes.DimGray, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,6) });
            DocGiaDialogUi.Add(layout.Form, "Lý do / Ghi chú", _lyDo);

            var cancel = DocGiaDialogUi.Button("Hủy", false);
            var ok = DocGiaDialogUi.Button("Xác nhận gia hạn", true);
            cancel.Click += delegate { DialogResult = false; }; ok.Click += delegate { DialogResult = true; };
            layout.Footer.Children.Add(cancel); layout.Footer.Children.Add(ok);
        }

        private void CopyWindowSettings(Window source)
        {
            Title = source.Title; Width = source.Width; MinWidth = source.MinWidth; MinHeight = source.MinHeight; MaxHeight = source.MaxHeight;
            SizeToContent = source.SizeToContent; WindowStartupLocation = source.WindowStartupLocation; ResizeMode = source.ResizeMode;
            ShowInTaskbar = source.ShowInTaskbar; Background = source.Background; FontFamily = source.FontFamily;
        }
    }

    public class SuaGhiChuTheDialog : Window
    {
        private readonly TextBox _ghiChu = new TextBox { Height = 100, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, MaxLength = 500 };
        public string GhiChu { get { return string.IsNullOrWhiteSpace(_ghiChu.Text) ? null : _ghiChu.Text.Trim(); } }

        public SuaGhiChuTheDialog(string soThe, string hoTen, string ghiChuHienTai)
        {
            var w = DocGiaDialogUi.CreateWindow("Sửa ghi chú thẻ", 520, 350);
            CopyWindowSettings(w);
            DocGiaDialogUi.StyleTextBox(_ghiChu);
            _ghiChu.Text = ghiChuHienTai ?? string.Empty;

            var layout = DocGiaDialogUi.BuildLayout(this, "SỬA GHI CHÚ", "Chỉ cập nhật ghi chú; các thông tin thẻ khác được giữ nguyên.");
            layout.Form.Children.Add(DocGiaDialogUi.Label("Số thẻ"));
            var soTheValue = DetailUi.SelectableValue(soThe); soTheValue.FontWeight = FontWeights.SemiBold; layout.Form.Children.Add(soTheValue);
            layout.Form.Children.Add(DocGiaDialogUi.Label("Độc giả"));
            var hoTenValue = DetailUi.SelectableValue(hoTen); hoTenValue.FontWeight = FontWeights.SemiBold; layout.Form.Children.Add(hoTenValue);
            DocGiaDialogUi.Add(layout.Form, "Ghi chú", _ghiChu);

            var cancel = DocGiaDialogUi.Button("Hủy", false);
            var save = DocGiaDialogUi.Button("Lưu thay đổi", true);
            cancel.Click += delegate { DialogResult = false; };
            save.Click += delegate { DialogResult = true; };
            layout.Footer.Children.Add(cancel); layout.Footer.Children.Add(save);
        }

        private void CopyWindowSettings(Window source)
        {
            Title = source.Title; Width = source.Width; MinWidth = source.MinWidth; MinHeight = source.MinHeight; MaxHeight = source.MaxHeight;
            SizeToContent = source.SizeToContent; WindowStartupLocation = source.WindowStartupLocation; ResizeMode = source.ResizeMode;
            ShowInTaskbar = source.ShowInTaskbar; Background = source.Background; FontFamily = source.FontFamily;
        }
    }

    public class LyDoTheDialog : Window
    {
        private readonly TextBox _lyDo = new TextBox { Height = 84, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top, MaxLength = 500 };
        private readonly TextBlock _errorText = DocGiaDialogUi.ErrorText();
        public string LyDo { get { return (_lyDo.Text ?? string.Empty).Trim(); } }

        public LyDoTheDialog(string title, string soThe, string hoTen, bool batBuoc)
        {
            var w = DocGiaDialogUi.CreateWindow(title, 500, 320);
            CopyWindowSettings(w);
            DocGiaDialogUi.StyleTextBox(_lyDo);

            bool khoaThe = title.IndexOf("Khóa thẻ", StringComparison.OrdinalIgnoreCase) >= 0;
            var layout = DocGiaDialogUi.BuildLayout(this, title.ToUpperInvariant(), soThe + "  •  " + hoTen);
            DocGiaDialogUi.Add(layout.Form, batBuoc ? (khoaThe ? "Lý do khóa *" : "Lý do ngừng hoạt động *") : "Lý do / Ghi chú", _lyDo);
            layout.Form.Children.Add(_errorText);

            var cancel = DocGiaDialogUi.Button("Hủy", false);
            var ok = DocGiaDialogUi.Button(khoaThe ? "Khóa thẻ" : "Xác nhận", true);
            cancel.Click += delegate { DialogResult = false; };
            ok.Click += delegate
            {
                if (batBuoc && string.IsNullOrWhiteSpace(_lyDo.Text))
                {
                    _errorText.Text = khoaThe ? "Vui lòng nhập lý do khóa thẻ." : "Vui lòng nhập lý do ngừng hoạt động.";
                    _errorText.Visibility = Visibility.Visible;
                    return;
                }
                DialogResult = true;
            };
            layout.Footer.Children.Add(cancel);
            layout.Footer.Children.Add(ok);
        }

        private void CopyWindowSettings(Window source)
        {
            Title = source.Title; Width = source.Width; MinWidth = source.MinWidth; MinHeight = source.MinHeight; MaxHeight = source.MaxHeight;
            SizeToContent = source.SizeToContent; WindowStartupLocation = source.WindowStartupLocation; ResizeMode = source.ResizeMode;
            ShowInTaskbar = source.ShowInTaskbar; Background = source.Background; FontFamily = source.FontFamily;
        }
    }

}
