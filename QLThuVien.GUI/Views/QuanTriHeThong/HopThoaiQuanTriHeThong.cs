using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using QLThuVien.ET.DungChung;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanTriHeThong;
using QLThuVien.GUI.Views.DungChung;

namespace QLThuVien.GUI.Views.QuanTriHeThong
{
    internal static class HopThoaiQuanTriHeThong
    {
        public static void ShowAccountDetail(FrameworkElement owner, DataRowView row, NguoiDungSession session, AccountListMode mode, Action refresh)
        {
            if (row == null) return;
            var vm = new QuanTriHeThongViewModel();
            int id = Convert.ToInt32(row["Id"]);
            bool active = Convert.ToBoolean(row["TrangThai"]);
            var d = new DetailDialog(owner, "Chi tiết tài khoản", Convert.ToString(row["TenDangNhap"]), active ? "Hoạt động" : "Bị khóa");
            var info = d.Section("THÔNG TIN TÀI KHOẢN");
            info.Children.Add(DetailUi.Field("Tên đăng nhập", Convert.ToString(row["TenDangNhap"])));
            info.Children.Add(DetailUi.Field("Họ tên", Convert.ToString(row["HoTen"])));
            info.Children.Add(DetailUi.Field("Email", Convert.ToString(row["Email"])));
            info.Children.Add(DetailUi.Field("Số điện thoại", Convert.ToString(row["SoDienThoai"])));
            info.Children.Add(DetailUi.Field("Vai trò", DisplayRoles(Convert.ToString(row["VaiTro"]))));
            info.Children.Add(DetailUi.Field("Ngày tạo", row["NgayTao"] == DBNull.Value ? "—" : Convert.ToDateTime(row["NgayTao"]).ToString("dd/MM/yyyy")));
            var status = d.Section("TRẠNG THÁI");
            status.Children.Add(DetailUi.Badge(active ? "Hoạt động" : "Bị khóa"));
            try
            {
                var history = vm.LayLichSuTrangThaiTaiKhoan(session.Id, id);
                if (!active)
                {
                    var last = history.Rows.Cast<DataRow>().FirstOrDefault();
                    string reason = last != null && !Convert.ToBoolean(last["TrangThaiMoi"])
                        ? Convert.ToString(last["LyDo"]) : null;
                    status.Children.Add(DetailUi.Field("Lý do khóa", string.IsNullOrWhiteSpace(reason) ? "Chưa ghi nhận lý do" : reason));
                }
                if (history.Rows.Count > 0)
                {
                    var audit = d.Section("LỊCH SỬ KHÓA / MỞ KHÓA GẦN NHẤT");
                    foreach (DataRow entry in history.Rows)
                    {
                        bool opened = Convert.ToBoolean(entry["TrangThaiMoi"]);
                        audit.Children.Add(DetailUi.Field(
                            (opened ? "Mở khóa" : "Khóa") + " · " + Convert.ToDateTime(entry["ThoiGianThucHien"]).ToString("dd/MM/yyyy HH:mm:ss"),
                            "Người thực hiện: " + entry["NguoiThucHien"] + (opened ? "" : "\nLý do: " + entry["LyDo"])));
                    }
                }
            }
            catch (Exception)
            {
                status.Children.Add(DetailUi.Field("Lịch sử tài khoản", "Không thể tải lịch sử tài khoản. Vui lòng mở lại chi tiết."));
            }
            d.Action("Sửa thông tin", delegate { if (EditAccount(owner, row, session, vm, mode)) refresh?.Invoke(); });
            d.Action("Đặt lại mật khẩu", delegate { ResetPassword(owner, id, Convert.ToString(row["TenDangNhap"]), session, vm); });
            d.Action(active ? "Khóa tài khoản" : "Mở khóa tài khoản", delegate
            {
                ChangeAccountStatus(owner, row, session, vm, refresh);
            }, true, null, active);
            d.ShowDialog();
        }

        public static void ChangeAccountStatus(FrameworkElement owner, DataRowView row, NguoiDungSession session, QuanTriHeThongViewModel vm, Action refresh)
        {
            if (row == null || session == null || vm == null) return;

            int id = Convert.ToInt32(row["Id"]);
            bool active = Convert.ToBoolean(row["TrangThai"]);
            string username = Convert.ToString(row["TenDangNhap"]);
            string fullName = Convert.ToString(row["HoTen"]);

            if (active && id == session.Id)
            {
                MessageBox.Show("Không thể khóa tài khoản đang đăng nhập.", "Khóa tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool locking = active;
            var w = NewWindow(locking ? "Khóa tài khoản" : "Mở khóa tài khoản", 570, locking ? 610 : 390, owner);
            var root = FormShell(
                w,
                locking ? "KHÓA TÀI KHOẢN" : "MỞ KHÓA TÀI KHOẢN",
                locking ? "Bạn có chắc muốn khóa tài khoản này?" : "Bạn có chắc muốn mở khóa tài khoản " + username + "?",
                out StackPanel form,
                out StackPanel footer);

            form.Children.Add(DetailUi.Field("Tên đăng nhập", username));
            form.Children.Add(DetailUi.Field("Họ tên", string.IsNullOrWhiteSpace(fullName) ? "—" : fullName));

            TextBox reasonInput = null;
            TextBlock reasonError = null;
            if (locking)
            {
                form.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(254, 243, 242)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(254, 205, 202)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 14, 0, 0),
                    Child = new TextBlock
                    {
                        Text = "Sau khi khóa, tài khoản sẽ không thể đăng nhập vào hệ thống.",
                        Foreground = new SolidColorBrush(Color.FromRgb(180, 35, 24)),
                        TextWrapping = TextWrapping.Wrap,
                        FontWeight = FontWeights.SemiBold
                    }
                });
                reasonInput = TextInput(form, "Lý do khóa *", "");
                reasonInput.Name = "TxtLyDoKhoa";
                reasonInput.Height = 100;
                reasonInput.AcceptsReturn = true;
                reasonInput.TextWrapping = TextWrapping.Wrap;
                reasonInput.VerticalContentAlignment = VerticalAlignment.Top;
                reasonInput.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                reasonInput.MaxLength = XacThucBUS.LyDoKhoaToiDa;
                System.Windows.Automation.AutomationProperties.SetName(reasonInput, "Lý do khóa");
                reasonError = InlineError();
                form.Children.Add(reasonError);
                reasonInput.TextChanged += (s, e) => reasonError.Text = string.Empty;
                w.Loaded += (s, e) => reasonInput.Focus();
            }

            AddCancel(w, footer);
            var confirm = new Button
            {
                Content = locking ? "Khóa tài khoản" : "Mở khóa",
                MinWidth = locking ? 130 : 110,
                Height = 40,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = true,
                Style = locking
                    ? (Style)(Application.Current.TryFindResource("DangerButtonStyle") ?? Application.Current.FindResource("PrimaryButton"))
                    : (Style)Application.Current.FindResource("PrimaryButton")
            };
            footer.Children.Add(confirm);

            confirm.Click += (s, e) =>
            {
                string reason = locking ? reasonInput.Text.Trim() : null;
                if (locking && reason.Length == 0)
                {
                    reasonError.Text = "Vui lòng nhập lý do khóa tài khoản.";
                    reasonInput.Focus();
                    return;
                }

                var result = vm.DoiTrangThaiTaiKhoan(session.Id, id, !active, reason);
                if (!result.Success)
                {
                    if (locking && (result.Code == "LOCK_REASON_REQUIRED" || result.Code == "LOCK_REASON_TOO_LONG"))
                    {
                        reasonError.Text = result.Message;
                        reasonInput.Focus();
                        return;
                    }
                    ShowResult(result);
                    return;
                }

                w.DialogResult = true;
                refresh?.Invoke();
                MessageBox.Show(result.Message, "Tài khoản", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            w.Content = root;
            w.ShowDialog();
        }

        public static bool EditAccount(FrameworkElement owner, DataRowView row, NguoiDungSession session, QuanTriHeThongViewModel vm, AccountListMode mode)
        {
            int id = Convert.ToInt32(row["Id"]);
            var selected = new HashSet<int>(vm.LayVaiTroIds(session.Id, id));
            var roles = mode == AccountListMode.Staff ? vm.LayVaiTroNhanVienLuaChon(session.Id) : vm.LayVaiTroLuaChon(session.Id);
            var w = NewWindow("Sửa thông tin tài khoản", 620, 650, owner);
            var root = FormShell(w, "SỬA THÔNG TIN TÀI KHOẢN", Convert.ToString(row["TenDangNhap"]), out StackPanel form, out StackPanel footer);
            bool staffMode = mode == AccountListMode.Staff;
            var name = TextInput(form, staffMode ? "Họ tên *" : "Họ tên", Convert.ToString(row["HoTen"]));
            var email = TextInput(form, staffMode ? "Email *" : "Email", Convert.ToString(row["Email"]));
            var phone = TextInput(form, staffMode ? "Số điện thoại *" : "Số điện thoại", Convert.ToString(row["SoDienThoai"]));

            var checks = new Dictionary<int, CheckBox>();
            form.Children.Add(Label("Vai trò"));
            if (mode == AccountListMode.Staff)
            {
                var rolePanel = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                foreach (var role in roles)
                {
                    var cb = new CheckBox { Content = DisplayMetadata.Role(role.Text), Tag = role, IsChecked = selected.Contains(role.Id), Padding = new Thickness(3, 7, 3, 7) };
                    checks[role.Id] = cb;
                    rolePanel.Children.Add(cb);
                }
                form.Children.Add(new Border { Style = DetailUi.Style("DetailDialogSectionStyle"), Padding = new Thickness(12), Child = rolePanel });
            }
            else
            {
                form.Children.Add(new Border
                {
                    Style = DetailUi.Style("DetailDialogSectionStyle"),
                    Padding = new Thickness(12),
                    Child = new TextBlock { Text = "Độc giả", FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("BrushText") }
                });
            }

            AddCancel(w, footer);
            var save = Primary("Lưu thay đổi");
            footer.Children.Add(save);
            save.Click += (s, e) =>
            {
                var ids = mode == AccountListMode.Staff
                    ? checks.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToList()
                    : selected.ToList();
                var r = mode == AccountListMode.Staff
                    ? vm.CapNhatTaiKhoanNhanVien(session.Id, id, name.Text, email.Text, phone.Text, ids)
                    : vm.CapNhatTaiKhoanDocGia(session.Id, id, name.Text, email.Text, phone.Text);
                if (!r.Success) { ShowResult(r); return; }
                if (id == session.Id)
                {
                    session.HoTen = name.Text.Trim();
                    session.Email = email.Text.Trim();
                    session.SoDienThoai = phone.Text.Trim();
                    if (mode == AccountListMode.Staff)
                    {
                        session.VaiTro = roles.Where(x => ids.Contains(x.Id)).Select(x => x.Text).ToList();
                        session.Quyen = vm.LayQuyenCuaToi(session.Id).Rows.Cast<DataRow>().Select(x => Convert.ToString(x["MaQuyen"])).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                    }
                }
                w.DialogResult = true;
            };
            w.Content = root;
            bool ok = w.ShowDialog() == true;
            if (ok) MessageBox.Show("Đã cập nhật thông tin tài khoản.", "Tài khoản", MessageBoxButton.OK, MessageBoxImage.Information);
            return ok;
        }

        public static bool AddStaffAccount(FrameworkElement owner, NguoiDungSession session, QuanTriHeThongViewModel vm)
        {
            var roles = vm.LayVaiTroNhanVienLuaChon(session.Id);
            if (roles == null || roles.Count == 0)
            {
                MessageBox.Show("Chưa có vai trò nhân viên đang hoạt động để cấp cho tài khoản. Hãy tạo hoặc kích hoạt vai trò phù hợp trước.", "Tài khoản nhân viên", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }

            var w = NewWindow("Thêm tài khoản nhân viên", 720, 760, owner);
            var root = FormShell(w, "THÊM TÀI KHOẢN NHÂN VIÊN", "Tạo tài khoản đăng nhập và gán vai trò nhân viên.", out StackPanel form, out StackPanel footer);
            var name = TextInput(form, "Họ tên *", "");
            name.MaxLength = 150;
            var nameError = InlineError(); form.Children.Add(nameError);
            var username = TextInput(form, "Tên đăng nhập *", "");
            username.MaxLength = 50;
            var usernameError = InlineError(); form.Children.Add(usernameError);
            var email = TextInput(form, "Email *", "");
            email.MaxLength = 100;
            var emailError = InlineError(); form.Children.Add(emailError);
            var phone = TextInput(form, "Số điện thoại *", "");
            phone.MaxLength = 11;
            var phoneError = InlineError(); form.Children.Add(phoneError);

            form.Children.Add(Label("Mật khẩu tạm thời *"));
            var password = new PasswordInputControl { Height = 44 };
            form.Children.Add(password);
            var passwordError = InlineError(); form.Children.Add(passwordError);
            form.Children.Add(Label("Xác nhận mật khẩu *"));
            var confirm = new PasswordInputControl { Height = 44 };
            form.Children.Add(confirm);
            var confirmError = InlineError(); form.Children.Add(confirmError);

            form.Children.Add(SectionTitle("VAI TRÒ NHÂN VIÊN *"));
            var rolePanel = new StackPanel();
            var checks = new Dictionary<int, CheckBox>();
            foreach (var role in roles)
            {
                var cb = new CheckBox
                {
                    Content = DisplayMetadata.Role(role.Text),
                    Tag = role,
                    Padding = new Thickness(3, 7, 3, 7),
                    ToolTip = "Vai trò và quyền truy cập sẽ được áp dụng ngay khi tài khoản đăng nhập."
                };
                checks[role.Id] = cb;
                rolePanel.Children.Add(cb);
            }
            form.Children.Add(new Border { Style = DetailUi.Style("DetailDialogSectionStyle"), Padding = new Thickness(12), Child = rolePanel });
            var roleError = InlineError(); form.Children.Add(roleError);
            var generalError = InlineError(); form.Children.Add(generalError);

            AddCancel(w, footer);
            var save = Primary("Thêm tài khoản");
            footer.Children.Add(save);
            bool hasSubmitted = false;
            bool isSubmitting = false;

            Action validateName = delegate
            {
                if (!hasSubmitted) return;
                string value = NormalizeWhitespace(name.Text);
                nameError.Text = string.IsNullOrWhiteSpace(value) ? "Họ tên là bắt buộc." : (value.Length > 150 ? "Họ tên không được vượt quá 150 ký tự." : string.Empty);
            };
            Action validateUsername = delegate
            {
                if (!hasSubmitted) return;
                string value = username.Text ?? string.Empty;
                if (string.IsNullOrWhiteSpace(value))
                    usernameError.Text = "Vui lòng nhập tên đăng nhập.";
                else if (value.Length < 4 || value.Length > 30)
                    usernameError.Text = "Tên đăng nhập phải có từ 4 đến 30 ký tự.";
                else if (!System.Text.RegularExpressions.Regex.IsMatch(value, @"^[A-Za-z0-9]+$"))
                    usernameError.Text = "Tên đăng nhập chỉ được chứa chữ cái không dấu và chữ số.";
                else
                    usernameError.Text = string.Empty;
            };
            Action validateEmail = delegate
            {
                if (!hasSubmitted) return;
                string value = (email.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(value)) emailError.Text = "Email là bắt buộc.";
                else emailError.Text = System.Text.RegularExpressions.Regex.IsMatch(value, @"^[^@\s]+@[^@\s]+\.[^@\s]+$") ? string.Empty : "Email không đúng định dạng.";
            };
            Action validatePhone = delegate
            {
                if (!hasSubmitted) return;
                string value = (phone.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(value)) phoneError.Text = "Số điện thoại là bắt buộc.";
                else phoneError.Text = System.Text.RegularExpressions.Regex.IsMatch(value, @"^[0-9]{10,11}$") ? string.Empty : "Số điện thoại phải gồm từ 10 đến 11 chữ số.";
            };
            Action validatePassword = delegate
            {
                if (!hasSubmitted) return;
                if (string.IsNullOrEmpty(password.Password))
                    passwordError.Text = "Vui lòng nhập mật khẩu tạm thời.";
                else if (password.Password.Length < 8)
                    passwordError.Text = "Mật khẩu phải có ít nhất 8 ký tự.";
                else if (password.Password.Length > 128)
                    passwordError.Text = "Mật khẩu không được vượt quá 128 ký tự.";
                else
                    passwordError.Text = string.Empty;
            };
            Action validateConfirm = delegate
            {
                if (!hasSubmitted) return;
                if (string.IsNullOrEmpty(confirm.Password))
                    confirmError.Text = "Vui lòng xác nhận mật khẩu.";
                else
                    confirmError.Text = confirm.Password == password.Password ? string.Empty : "Mật khẩu xác nhận không khớp.";
            };
            Action validateRoles = delegate
            {
                if (!hasSubmitted) return;
                roleError.Text = checks.Any(x => x.Value.IsChecked == true) ? string.Empty : "Vui lòng chọn ít nhất một vai trò nhân viên.";
            };

            name.TextChanged += (s, e) => validateName();
            username.TextChanged += (s, e) => validateUsername();
            email.TextChanged += (s, e) => validateEmail();
            phone.TextChanged += (s, e) => validatePhone();
            password.PasswordChanged += (s, e) => { validatePassword(); validateConfirm(); };
            confirm.PasswordChanged += (s, e) => validateConfirm();
            foreach (var cb in checks.Values)
            {
                cb.Checked += (s, e) => validateRoles();
                cb.Unchecked += (s, e) => validateRoles();
            }

            save.Click += (s, e) =>
            {
                if (isSubmitting) return;
                hasSubmitted = true;
                generalError.Text = string.Empty;
                validateName(); validateUsername(); validateEmail(); validatePhone(); validatePassword(); validateConfirm(); validateRoles();
                if (!string.IsNullOrEmpty(nameError.Text) || !string.IsNullOrEmpty(usernameError.Text) || !string.IsNullOrEmpty(emailError.Text)
                    || !string.IsNullOrEmpty(phoneError.Text) || !string.IsNullOrEmpty(passwordError.Text) || !string.IsNullOrEmpty(confirmError.Text) || !string.IsNullOrEmpty(roleError.Text))
                    return;

                name.Text = NormalizeWhitespace(name.Text);
                username.Text = username.Text ?? string.Empty;
                email.Text = (email.Text ?? string.Empty).Trim();
                phone.Text = (phone.Text ?? string.Empty).Trim();
                var roleIds = checks.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToList();
                int userId;
                OperationResult result;
                isSubmitting = true;
                save.IsEnabled = false;
                try
                {
                    result = vm.ThemTaiKhoanNhanVien(session.Id, name.Text, username.Text, email.Text, phone.Text, password.Password, confirm.Password, roleIds, out userId);
                }
                finally
                {
                    isSubmitting = false;
                    save.IsEnabled = true;
                }

                if (!result.Success)
                {
                    if (result.Code == "FULLNAME_INVALID") nameError.Text = result.Message;
                    else if (result.Code == "USERNAME_INVALID" || result.Code == "USERNAME_EXISTS") usernameError.Text = result.Message;
                    else if (result.Code == "EMAIL_REQUIRED" || result.Code == "EMAIL_INVALID" || result.Code == "EMAIL_EXISTS") emailError.Text = result.Message;
                    else if (result.Code == "PHONE_REQUIRED" || result.Code == "PHONE_INVALID") phoneError.Text = result.Message;
                    else if (result.Code == "PASSWORD_INVALID") passwordError.Text = result.Message;
                    else if (result.Code == "PASSWORD_CONFIRM") confirmError.Text = result.Message;
                    else if (result.Code == "ROLE_REQUIRED" || result.Code == "ROLE_INVALID") roleError.Text = result.Message;
                    else generalError.Text = result.Message;
                    return;
                }

                w.DialogResult = true;
            };

            w.Content = root;
            bool created = w.ShowDialog() == true;
            if (created) MessageBox.Show("Đã thêm tài khoản nhân viên.", "Tài khoản nhân viên", MessageBoxButton.OK, MessageBoxImage.Information);
            return created;
        }

        public static void ResetPassword(FrameworkElement owner, int id, string username, NguoiDungSession session, QuanTriHeThongViewModel vm)
        {
            var w = NewWindow("Đặt lại mật khẩu", 540, 470, owner);
            var root = FormShell(w, "ĐẶT LẠI MẬT KHẨU", "Tài khoản: " + username, out StackPanel form, out StackPanel footer);
            form.Children.Add(Label("Mật khẩu mới *"));
            var p1 = new PasswordInputControl { Height = 42 };
            form.Children.Add(p1);
            form.Children.Add(Label("Xác nhận mật khẩu *"));
            var p2 = new PasswordInputControl { Height = 42 };
            form.Children.Add(p2);
            form.Children.Add(new TextBlock { Text = "Mật khẩu tối thiểu 8 ký tự.", Foreground = (Brush)Application.Current.FindResource("BrushMuted"), Margin = new Thickness(0, 6, 0, 0) });
            AddCancel(w, footer);
            var ok = Primary("Xác nhận");
            footer.Children.Add(ok);
            ok.Click += (s, e) =>
            {
                if (p1.Password != p2.Password)
                {
                    MessageBox.Show("Xác nhận mật khẩu không khớp.", "Mật khẩu", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var r = vm.DatLaiMatKhau(session.Id, id, p1.Password);
                ShowResult(r);
                if (r.Success) w.DialogResult = true;
            };
            w.Content = root;
            w.ShowDialog();
        }

        public static void ShowRoleDetail(FrameworkElement owner, DataRowView row, NguoiDungSession session, Action refresh)
        {
            if (row == null) return;
            var vm = new QuanTriHeThongViewModel();
            int id = Convert.ToInt32(row["Id"]);
            bool active = Convert.ToBoolean(row["TrangThai"]);
            string name = Convert.ToString(row["TenVaiTro"]);
            bool admin = string.Equals(name, "ADMIN", StringComparison.OrdinalIgnoreCase);
            var d = new DetailDialog(owner, "Chi tiết vai trò", DisplayMetadata.Role(name), active ? "Hoạt động" : "Ngừng sử dụng");
            var info = d.Section("THÔNG TIN");
            info.Children.Add(DetailUi.Field("Tên vai trò", DisplayMetadata.Role(name)));
            info.Children.Add(DetailUi.Field("Mô tả", Convert.ToString(row["MoTa"])));
            info.Children.Add(DetailUi.Field("Số tài khoản", Convert.ToString(row["SoTaiKhoan"])));
            if (row.Row.Table.Columns.Contains("SoQuyen")) info.Children.Add(DetailUi.Field("Số quyền", Convert.ToString(row["SoQuyen"])));
            var perms = d.Section("QUYỀN");
            var dt = vm.LayQuyenVaiTro(session.Id, id);
            int permissionCount = 0;
            foreach (DataRow p in dt.Rows)
            {
                if (!Convert.ToBoolean(p["DuocCap"])) continue;
                permissionCount++;
                var permission = DetailUi.SelectableValue("✓ " + Convert.ToString(p["TenQuyen"]));
                permission.Margin = new Thickness(0, 3, 0, 3);
                permission.Foreground = (Brush)Application.Current.FindResource("BrushText");
                perms.Children.Add(permission);
            }
            if (permissionCount == 0) perms.Children.Add(DetailUi.Value("Chưa cấp quyền"));
            d.Action("Chỉnh sửa vai trò", delegate { if (EditRole(owner, row, session, vm)) refresh?.Invoke(); });
            d.Action("Phân quyền", delegate { if (EditPermissions(owner, id, name, session, vm)) refresh?.Invoke(); }, !admin, admin ? "Vai trò ADMIN luôn giữ tập quyền hệ thống." : null);
            if (!admin)
                d.Action(active ? "Ngừng sử dụng" : "Kích hoạt lại", delegate
                {
                    ChangeRoleStatus(owner, row, session, vm, refresh);
                }, true, null, active);
            d.ShowDialog();
        }

        public static bool AddRole(FrameworkElement owner, NguoiDungSession session, QuanTriHeThongViewModel vm)
        {
            var permissions = vm.LayTatCaQuyen(session.Id);
            var w = NewWindow("Thêm vai trò", 840, 720, owner);
            var root = FormShell(w, "THÊM VAI TRÒ", "Tạo vai trò và cấp quyền trong cùng một lần lưu.", out StackPanel form, out StackPanel footer);
            var name = TextInput(form, "Tên vai trò *", "");
            name.MaxLength = 100;
            var nameError = InlineError();
            form.Children.Add(nameError);

            var desc = TextInput(form, "Mô tả", "");
            desc.MaxLength = 500;
            desc.Height = 82;
            desc.AcceptsReturn = true;
            desc.TextWrapping = TextWrapping.Wrap;
            form.Children.Add(SectionTitle("QUYỀN CỦA VAI TRÒ *"));
            var checks = AddPermissionGroups(form, permissions, false);
            var permissionError = InlineError();
            form.Children.Add(permissionError);
            var generalError = InlineError();
            form.Children.Add(generalError);

            AddCancel(w, footer);
            var ok = Primary("Thêm vai trò");
            footer.Children.Add(ok);

            // Submit luôn active khi mở form. Chỉ khóa tạm trong lúc đang gọi Save để chống double click.
            bool hasSubmitted = false;
            bool isSubmitting = false;
            ok.IsEnabled = true;

            name.TextChanged += (s, e) =>
            {
                if (!hasSubmitted) return;
                string normalized = NormalizeWhitespace(name.Text);
                if (string.IsNullOrWhiteSpace(normalized)) nameError.Text = "Tên vai trò là bắt buộc.";
                else if (normalized.Length < 2 || normalized.Length > 100) nameError.Text = "Tên vai trò phải từ 2 đến 100 ký tự.";
                else nameError.Text = string.Empty;
            };

            Action validatePermissionAfterSubmit = delegate
            {
                if (!hasSubmitted) return;
                permissionError.Text = SelectedPermissionIds(checks).Count == 0
                    ? "Vui lòng chọn ít nhất một quyền cho vai trò."
                    : string.Empty;
            };
            foreach (var cb in checks.Values)
            {
                cb.Checked += (s, e) => validatePermissionAfterSubmit();
                cb.Unchecked += (s, e) => validatePermissionAfterSubmit();
            }

            ok.Click += (s, e) =>
            {
                if (isSubmitting) return;
                hasSubmitted = true;
                nameError.Text = string.Empty;
                permissionError.Text = string.Empty;
                generalError.Text = string.Empty;

                // Validate toàn bộ trong một lần click để có thể hiện đồng thời lỗi Tên vai trò + Quyền.
                string normalizedName = NormalizeWhitespace(name.Text);
                var ids = SelectedPermissionIds(checks);
                bool valid = true;

                if (string.IsNullOrWhiteSpace(normalizedName))
                {
                    nameError.Text = "Tên vai trò là bắt buộc.";
                    valid = false;
                }
                else if (normalizedName.Length < 2 || normalizedName.Length > 100)
                {
                    nameError.Text = "Tên vai trò phải từ 2 đến 100 ký tự.";
                    valid = false;
                }

                if (ids.Count == 0)
                {
                    permissionError.Text = "Vui lòng chọn ít nhất một quyền cho vai trò.";
                    valid = false;
                }

                if (!valid)
                {
                    if (!string.IsNullOrEmpty(nameError.Text)) name.Focus();
                    return;
                }

                name.Text = normalizedName;
                desc.Text = (desc.Text ?? string.Empty).Trim();
                int roleId;
                OperationResult r;
                isSubmitting = true;
                ok.IsEnabled = false;
                try
                {
                    r = vm.ThemVaiTro(session.Id, name.Text, desc.Text, ids, out roleId);
                }
                finally
                {
                    isSubmitting = false;
                    ok.IsEnabled = true;
                }

                if (!r.Success)
                {
                    if (r.Code == "ROLE_NAME_REQUIRED" || r.Code == "ROLE_NAME_INVALID" || r.Code == "ROLE_NAME_EXISTS")
                    {
                        nameError.Text = r.Message;
                        name.Focus();
                    }
                    else if (r.Code == "ROLE_PERMISSION_REQUIRED" || r.Code == "ROLE_PERMISSION_INVALID")
                    {
                        permissionError.Text = r.Message;
                    }
                    else
                    {
                        generalError.Text = r.Message;
                    }
                    return;
                }
                w.DialogResult = true;
            };
            w.Content = root;
            bool result = w.ShowDialog() == true;
            if (result) MessageBox.Show("Đã thêm vai trò và phân quyền.", "Vai trò", MessageBoxButton.OK, MessageBoxImage.Information);
            return result;
        }

        public static bool EditRole(FrameworkElement owner, DataRowView row, NguoiDungSession session, QuanTriHeThongViewModel vm)
        {
            int roleId = Convert.ToInt32(row["Id"]);
            string roleName = Convert.ToString(row["TenVaiTro"]);
            bool admin = string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase);
            bool systemRole = IsSystemRole(roleName);
            bool originalActive = Convert.ToBoolean(row["TrangThai"]);
            var permissions = vm.LayQuyenVaiTro(session.Id, roleId);
            var w = NewWindow("Chỉnh sửa vai trò", 840, 720, owner);
            var root = FormShell(w, "CHỈNH SỬA VAI TRÒ", DisplayMetadata.Role(roleName), out StackPanel form, out StackPanel footer);
            var name = TextInput(form, "Tên vai trò *", systemRole ? DisplayMetadata.Role(roleName) : roleName);
            name.IsReadOnly = systemRole;
            if (systemRole) name.ToolTip = "Tên hiển thị của vai trò hệ thống. Mã kỹ thuật được giữ nguyên để bảo toàn phân quyền.";
            var desc = TextInput(form, "Mô tả", Convert.ToString(row["MoTa"]));
            desc.Height = 82;
            desc.AcceptsReturn = true;
            desc.TextWrapping = TextWrapping.Wrap;
            form.Children.Add(Label("Trạng thái"));
            var active = new CheckBox { Content = "Đang hoạt động", IsChecked = originalActive, Margin = new Thickness(0, 5, 0, 8), IsEnabled = !admin };
            form.Children.Add(active);
            form.Children.Add(SectionTitle("QUYỀN CỦA VAI TRÒ"));
            var checks = AddPermissionGroups(form, permissions, admin);
            if (admin)
                form.Children.Add(new TextBlock { Text = "Vai trò ADMIN luôn giữ tập quyền hệ thống và không thể gỡ quyền tại đây.", Foreground = (Brush)Application.Current.FindResource("BrushMuted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) });

            AddCancel(w, footer);
            var ok = Primary("Lưu thay đổi");
            footer.Children.Add(ok);
            ok.Click += (s, e) =>
            {
                var ids = SelectedPermissionIds(checks);
                string nameToSave = systemRole ? roleName : name.Text;
                bool enabled = active.IsChecked == true;
                if (enabled != originalActive)
                {
                    int accountCount = row.Row.Table.Columns.Contains("SoTaiKhoan") ? Convert.ToInt32(row["SoTaiKhoan"]) : 0;
                    string displayName = systemRole ? DisplayMetadata.Role(roleName) : (name.Text ?? "").Trim();
                    if (!ConfirmRoleStatusChange(w, displayName, originalActive, accountCount)) return;
                }
                var r = vm.CapNhatVaiTroVaQuyen(session.Id, roleId, nameToSave, desc.Text, enabled, ids);
                if (!r.Success) { ShowResult(r); return; }
                w.DialogResult = true;
            };
            w.Content = root;
            bool result = w.ShowDialog() == true;
            if (result) MessageBox.Show("Đã cập nhật vai trò.", "Vai trò", MessageBoxButton.OK, MessageBoxImage.Information);
            return result;
        }

        public static bool EditPermissions(FrameworkElement owner, int roleId, string roleName, NguoiDungSession session, QuanTriHeThongViewModel vm)
        {
            if (string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Vai trò Quản trị viên luôn giữ tập quyền hệ thống và không thể chỉnh quyền trực tiếp.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }

            var dt = vm.LayQuyenVaiTro(session.Id, roleId);
            var w = NewWindow("Phân quyền", 720, 720, owner);
            var root = FormShell(w, "PHÂN QUYỀN", DisplayMetadata.Role(roleName), out StackPanel form, out StackPanel footer);
            var checks = AddPermissionGroups(form, dt, false);
            AddCancel(w, footer);
            var save = Primary("Lưu phân quyền");
            footer.Children.Add(save);
            save.Click += (s, e) =>
            {
                var ids = SelectedPermissionIds(checks);
                var r = vm.LuuPhanQuyen(session.Id, roleId, ids);
                if (!r.Success) { ShowResult(r); return; }
                w.DialogResult = true;
            };
            w.Content = root;
            bool ok = w.ShowDialog() == true;
            if (ok) MessageBox.Show("Đã cập nhật phân quyền.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Information);
            return ok;
        }

        public static void ChangeRoleStatus(FrameworkElement owner, DataRowView row, NguoiDungSession session, QuanTriHeThongViewModel vm, Action refresh)
        {
            if (row == null || session == null || vm == null) return;

            int roleId = Convert.ToInt32(row["Id"]);
            bool active = Convert.ToBoolean(row["TrangThai"]);
            string roleCode = Convert.ToString(row["TenVaiTro"]);
            string roleDisplayName = DisplayMetadata.Role(roleCode);
            string description = Convert.ToString(row["MoTa"]);

            // Giữ nguyên rule nghiệp vụ hiện tại: ADMIN không được ngưng sử dụng.
            if (active && string.Equals(roleCode, "ADMIN", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Không thể ngừng vai trò Quản trị viên của hệ thống.", "Vai trò", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int accountCount = row.Row.Table.Columns.Contains("SoTaiKhoan") ? Convert.ToInt32(row["SoTaiKhoan"]) : 0;
            if (!ConfirmRoleStatusChange(owner, roleDisplayName, active, accountCount)) return;

            var result = vm.CapNhatVaiTro(session.Id, roleId, roleCode, description, !active);
            if (!result.Success)
            {
                ShowResult(result);
                return;
            }

            refresh?.Invoke();
            MessageBox.Show(
                active
                    ? "Đã ngưng sử dụng vai trò " + roleDisplayName + "."
                    : "Đã kích hoạt lại vai trò " + roleDisplayName + ".",
                "Vai trò",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private static bool ConfirmRoleStatusChange(FrameworkElement owner, string roleDisplayName, bool disabling, int accountCount)
        {
            var w = NewWindow(disabling ? "Ngưng sử dụng vai trò" : "Kích hoạt lại vai trò", 570, disabling ? 440 : 390, owner);
            var root = FormShell(
                w,
                disabling ? "NGƯNG SỬ DỤNG VAI TRÒ" : "KÍCH HOẠT LẠI VAI TRÒ",
                disabling ? "Bạn có chắc muốn ngưng sử dụng vai trò này?" : "Bạn có chắc muốn kích hoạt lại vai trò này?",
                out StackPanel form,
                out StackPanel footer);

            form.Children.Add(DetailUi.Field("Vai trò", roleDisplayName));

            if (disabling)
            {
                var warning = new StackPanel();
                warning.Children.Add(new TextBlock
                {
                    Text = "Sau khi ngưng sử dụng, vai trò này không thể tiếp tục được gán cho tài khoản mới.",
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = new SolidColorBrush(Color.FromRgb(180, 35, 24)),
                    FontWeight = FontWeights.SemiBold
                });
                if (accountCount > 0)
                {
                    warning.Children.Add(new TextBlock
                    {
                        Text = "Hiện có " + accountCount + " tài khoản đang gán vai trò này. Liên kết tài khoản hiện tại được giữ nguyên.",
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = new SolidColorBrush(Color.FromRgb(127, 29, 29)),
                        Margin = new Thickness(0, 6, 0, 0)
                    });
                }
                form.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(254, 243, 242)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(254, 205, 202)),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 14, 0, 0),
                    Child = warning
                });
            }

            AddCancel(w, footer);
            var confirm = new Button
            {
                Content = disabling ? "Ngưng sử dụng" : "Kích hoạt lại",
                MinWidth = 120,
                Height = 40,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = true,
                Style = disabling
                    ? (Style)(Application.Current.TryFindResource("DangerButtonStyle") ?? Application.Current.FindResource("PrimaryButton"))
                    : (Style)Application.Current.FindResource("PrimaryButton")
            };
            footer.Children.Add(confirm);
            confirm.Click += (s, e) => w.DialogResult = true;

            w.Content = root;
            return w.ShowDialog() == true;
        }

        private static Dictionary<int, CheckBox> AddPermissionGroups(Panel form, DataTable dt, bool readOnly)
        {
            var checks = new Dictionary<int, CheckBox>();
            foreach (var group in dt.Rows.Cast<DataRow>().GroupBy(x => PermissionGroupTitle(Convert.ToString(x["Module"]))))
            {
                form.Children.Add(new TextBlock
                {
                    Text = group.Key,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)Application.Current.FindResource("BrushText"),
                    Margin = new Thickness(0, 12, 0, 5)
                });
                var box = new WrapPanel { Orientation = Orientation.Vertical };
                foreach (var row in group)
                {
                    int id = Convert.ToInt32(row["Id"]);
                    bool selected = dt.Columns.Contains("DuocCap") && Convert.ToBoolean(row["DuocCap"]);
                    var cb = new CheckBox
                    {
                        Content = Convert.ToString(row["TenQuyen"]),
                        IsChecked = selected,
                        IsEnabled = !readOnly,
                        Padding = new Thickness(2, 6, 2, 6),
                        ToolTip = Convert.ToString(row["MoTa"]),
                        MinWidth = 280
                    };
                    checks[id] = cb;
                    box.Children.Add(cb);
                }
                form.Children.Add(new Border { Style = DetailUi.Style("DetailDialogSectionStyle"), Padding = new Thickness(12), Child = box });
            }
            return checks;
        }

        private static List<int> SelectedPermissionIds(Dictionary<int, CheckBox> checks)
        {
            return checks.Where(x => x.Value.IsChecked == true).Select(x => x.Key).Distinct().ToList();
        }

        private static string PermissionGroupTitle(string module)
        {
            if (string.IsNullOrWhiteSpace(module)) return "KHÁC";
            string key = module.Trim().ToUpperInvariant();
            if (key == "BAOCAO") return "BÁO CÁO";
            if (key == "HETHONG") return "HỆ THỐNG";
            if (key.Contains("SACH") || key.Contains("KHO")) return "QUẢN LÝ SÁCH";
            if (key.Contains("DOCGIA") || key.Contains("THE")) return "QUẢN LÝ ĐỘC GIẢ";
            if (key.Contains("MUON") || key.Contains("TRA") || key.Contains("PHAT") || key.Contains("GIAHAN")) return "MƯỢN - TRẢ";
            if (key.Contains("USER") || key.Contains("HE_THONG") || key.Contains("SYSTEM") || key.Contains("QUANTRI")) return "HỆ THỐNG";
            return module.ToUpperInvariant();
        }

        private static bool IsSystemRole(string roleName)
        {
            return string.Equals(roleName, "ADMIN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleName, "DOCGIA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleName, "QUANLYKHO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(roleName, "NHANVIEN_MUONTRA", StringComparison.OrdinalIgnoreCase);
        }

        private static TextBlock InlineError()
        {
            var text = new TextBlock();
            var style = Application.Current.TryFindResource("InlineValidationErrorTextStyle") as Style;
            if (style != null) text.Style = style;
            return text;
        }

        private static string NormalizeWhitespace(string value)
        {
            return string.Join(" ", (value ?? string.Empty).Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static TextBlock SectionTitle(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)Application.Current.FindResource("BrushText"),
                Margin = new Thickness(0, 16, 0, 2)
            };
        }

        private static string DisplayRoles(string csv)
        {
            return string.Join(", ", (csv ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => DisplayMetadata.Role(x.Trim())));
        }

        private static Window NewWindow(string title, double width, double height, FrameworkElement owner)
        {
            var workArea = SystemParameters.WorkArea;
            var window = new Window
            {
                Title = title,
                Width = Math.Min(width, Math.Max(520, workArea.Width - 60)),
                Height = Math.Min(height, Math.Max(460, workArea.Height - 60)),
                MinWidth = Math.Min(width, 520),
                MinHeight = Math.Min(height, 420),
                MaxHeight = Math.Max(460, workArea.Height - 30),
                Owner = Window.GetWindow(owner),
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.CanResize,
                Style = DetailUi.Style("DetailDialogWindowStyle"),
                Background = Brushes.Transparent
            };
            bool confirm = title.Contains("Khóa tài khoản") || title.Contains("Mở khóa tài khoản") ||
                title.Contains("Ngưng sử dụng vai trò") || title.Contains("Kích hoạt lại vai trò");
            PopupSizing.Apply(window, confirm ? PopupSizeGroup.Small : PopupSizeGroup.Standard,
                confirm ? 500 : Math.Max(620, width));
            return window;
        }

        private static Border FormShell(Window w, string title, string subtitle, out StackPanel form, out StackPanel footer)
        {
            var shell = new Border { Style = DetailUi.Style("PopupShellStyle") };
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition());
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var head = new DockPanel();
            var close = new Button { Content = "✕", Style = DetailUi.Style("DetailDialogCloseButtonStyle") };
            close.Click += (s, e) => w.Close();
            DockPanel.SetDock(close, Dock.Right);
            head.Children.Add(close);
            var hs = new StackPanel();
            hs.Children.Add(new TextBlock { Text = title, Style = DetailUi.Style("DetailDialogHeaderStyle") });
            if (!string.IsNullOrWhiteSpace(subtitle)) hs.Children.Add(new TextBlock { Text = subtitle, Foreground = new SolidColorBrush(Color.FromRgb(217, 230, 246)), Margin = new Thickness(0, 4, 0, 0), TextWrapping = TextWrapping.Wrap });
            head.Children.Add(hs);
            grid.Children.Add(new Border { Style = DetailUi.Style("DetailDialogHeaderPanelStyle"), Child = head });
            form = new StackPanel { Margin = new Thickness(24, 16, 24, 12) };
            var scroll = new ScrollViewer { Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetRow(scroll, 1);
            grid.Children.Add(scroll);
            footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var footerSurface = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = footer };
            Grid.SetRow(footerSurface, 2);
            grid.Children.Add(footerSurface);
            shell.Child = grid;
            return shell;
        }

        private static TextBlock Label(string text)
        {
            return new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("FieldLabel"), Margin = new Thickness(0, 8, 0, 5) };
        }

        private static TextBox TextInput(Panel form, string label, string value)
        {
            form.Children.Add(Label(label));
            var tb = new TextBox { Text = value ?? "", Height = 42, Style = (Style)Application.Current.FindResource("ModernTextBox") };
            form.Children.Add(tb);
            return tb;
        }

        private static Button Primary(string text)
        {
            return new Button { Content = text, Style = (Style)Application.Current.FindResource("PrimaryButton"), MinWidth = 110, Height = 40, Margin = new Thickness(8, 0, 0, 0) };
        }

        private static void AddCancel(Window w, Panel footer)
        {
            var b = new Button { Content = "Hủy", Style = (Style)Application.Current.FindResource("SecondaryButton"), MinWidth = 90, Height = 40, IsCancel = true };
            b.Click += (s, e) => w.DialogResult = false;
            footer.Children.Add(b);
        }

        private static void ShowResult(OperationResult r)
        {
            MessageBox.Show(r.Message, r.Success ? "Thành công" : "Không thể thực hiện", MessageBoxButton.OK, r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
    }
}
