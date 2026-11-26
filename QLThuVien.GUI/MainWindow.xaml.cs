using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.BUS.TroLyAI;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;
using QLThuVien.GUI.Views.BaoCaoThongKe;
using QLThuVien.GUI.Views.MuonTra;
using QLThuVien.GUI.Views.QuanLyDocGia;
using QLThuVien.GUI.Views.QuanLySach;
using QLThuVien.GUI.Views.QuanTriHeThong;
using QLThuVien.GUI.Views.TaiKhoan;
using QLThuVien.GUI.Views.TrangChu;
using QLThuVien.GUI.Views.TroLyAI;

namespace QLThuVien.GUI
{
    public partial class MainWindow : Window
    {
        private readonly NguoiDungSession _session;
        private readonly Dictionary<string, UserControl> _viewCache = new Dictionary<string, UserControl>(StringComparer.OrdinalIgnoreCase);

        internal ImageBrush AccountAvatar { get; private set; }
        private IHienThiAnhDaiDien _homeView;

        public MainWindow(NguoiDungSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            InitializeComponent();
            HienThiNguoiDung();
            ApDungPhanQuyen();
            Closing += (s, e) =>
            {
                if (!_session.IsGuest && IsVisible && !ChoPhepRoiTrangHienTai()) e.Cancel = true;
            };
            Closed += (s, e) => EndAiSession();

            if (_session.IsGuest)
            {
                CapNhatMenuDangChon(BtnTraCuuSach, "Tra cứu sách");
                VungNoiDung.Content = GetCachedView("TraCuuSach", () => new TraCuuSachView(_session, ShowCatalogView));
            }
            else
            {
                CapNhatMenuDangChon(BtnTrangChu, _session.IsReaderPortal ? "Cổng độc giả" : "Tổng quan");
                VungNoiDung.Content = TaoTrangChu();
            }
        }

        private void HienThiNguoiDung()
        {
            if (_session.IsGuest)
            {
                TxtTenNhanVien.Text = "Khách";
                TxtVaiTroNhanVien.Text = "Tra cứu công khai";
                BtnHoSo.IsHitTestVisible = false;
                BtnHoSo.ToolTip = null;
                BtnDangXuat.Content = "Đăng nhập";
                var primary = TryFindResource("PrimaryButton") as Style;
                if (primary != null) BtnDangXuat.Style = primary;
                return;
            }

            TxtTenNhanVien.Text = string.IsNullOrWhiteSpace(_session.HoTen) ? _session.TenDangNhap : _session.HoTen;
            TxtVaiTroNhanVien.Text = LayTenVaiTroHienThi(_session.VaiTroChinh);
            try
            {
                SetAccountAvatar(new XacThucBUS().LayAnhDaiDien(_session));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[MainWindow][Avatar] " + ex.Message);
            }
        }

        internal void SetAccountAvatar(byte[] data)
        {
            AccountAvatar = AnhDaiDienHelper.ToImageBrush(data);
            HeaderAvatar.Background = AccountAvatar ?? (Brush)FindResource("BrushAccentGradient");
            HeaderAvatarFallback.Visibility = AccountAvatar == null ? Visibility.Visible : Visibility.Collapsed;
            if (_homeView != null) _homeView.ApplyAvatar(AccountAvatar);   // Trang chủ đổi ảnh ngay, không cần mở lại
        }

        private UserControl TaoTrangChu()
        {
            if (_session.IsReaderPortal)
            {
                var reader = new TrangChuDocGiaView(_session);
                reader.NavigateRequested += HandleReaderNavigation;
                _homeView = reader;
                reader.ApplyAvatar(AccountAvatar);
                return reader;
            }

            var view = new TrangChuView();
            _homeView = view;
            view.ApplyAvatar(AccountAvatar);
            // Bấm "Xem tất cả" / "Mở màn hình" trên Trang chủ: chuyển sang đúng menu như khi bấm ở thanh bên.
            view.YeuCauMoTrang += key =>
            {
                var target = TimTatCaButton(SidebarPanel).FirstOrDefault(b => Convert.ToString(b.Tag) == key && b != BtnGuestTroLyAI);
                if (target != null) target.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            };
            view.YeuCauTraCuu += question =>
            {
                var button = TimTatCaButton(SidebarPanel).FirstOrDefault(b => Convert.ToString(b.Tag) == "TroLyAI" && b != BtnGuestTroLyAI);
                if (button == null || !CoQuyenMenu("TroLyAI")) return;
                CapNhatMenuDangChon(button, "Trợ lý AI");
                var ai = GetCachedView("TroLyAI", () => new TraCuuAIView(_session)) as TraCuuAIView;
                VungNoiDung.Content = ai;
                if (ai != null) ai.SendQuestion(question);
            };
            return view;
        }

        private void HandleReaderNavigation(string target)
        {
            if (!_session.IsReaderPortal || string.IsNullOrWhiteSpace(target)) return;
            var parts = target.Split(new[] { ':' }, 2);
            string key = parts[0];
            if (!CoQuyenMenu(key)) return;

            if (string.Equals(key, "TaiKhoan", StringComparison.OrdinalIgnoreCase))
            {
                CapNhatMenuDangChon(BtnReaderTaiKhoan, "Tài khoản");
                var account = GetCachedView("TaiKhoan", () => new TaiKhoanCuaToiView(_session, ShowCatalogView)) as TaiKhoanCuaToiView;
                VungNoiDung.Content = account;
                if (account != null && parts.Length > 1) account.SelectReaderTab(parts[1]);
                return;
            }

            var button = key == "TraCuuSach" ? BtnTraCuuSach : key == "TroLyAI" ? BtnGuestTroLyAI : BtnTrangChu;
            CapNhatMenuDangChon(button, key == "TraCuuSach" ? "Tra cứu sách" : key == "TroLyAI" ? "Trợ lý AI" : "Cổng độc giả");
            if (key == "TraCuuSach") VungNoiDung.Content = GetCachedView("TraCuuSach", () => new TraCuuSachView(_session, ShowCatalogView));
            else if (key == "TroLyAI") VungNoiDung.Content = GetCachedView("TroLyAI", () => new TraCuuAIView(_session));
            else VungNoiDung.Content = TaoTrangChu();
        }

        private static string LayTenVaiTroHienThi(string role)
        {
            switch ((role ?? string.Empty).ToUpperInvariant())
            {
                case "ADMIN": return "Quản trị viên";
                case "QUANLYKHO": return "Quản lý kho";
                case "NHANVIEN_MUONTRA": return "Nhân viên mượn trả";
                case "DOCGIA": return "Độc giả";
                case "GUEST": return "Tra cứu công khai";
                default: return role ?? "Người dùng";
            }
        }

        private void ApDungPhanQuyen()
        {
            if (_session.IsGuest)
            {
                foreach (var button in TimTatCaButton(SidebarPanel))
                    button.Visibility = (button == BtnTraCuuSach || button == BtnGuestTroLyAI)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                foreach (var group in SidebarPanel.Children.OfType<Expander>()) group.Visibility = Visibility.Collapsed;
                return;
            }

            if (_session.IsReaderPortal)
            {
                foreach (var button in TimTatCaButton(SidebarPanel))
                    button.Visibility = (button == BtnTrangChu || button == BtnTraCuuSach || button == BtnReaderTaiKhoan || button == BtnGuestTroLyAI)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                foreach (var group in SidebarPanel.Children.OfType<Expander>()) group.Visibility = Visibility.Collapsed;
                return;
            }

            foreach (var button in TimTatCaButton(SidebarPanel))
            {
                if (button == BtnGuestTroLyAI || button == BtnReaderTaiKhoan)
                {
                    button.Visibility = Visibility.Collapsed;
                    continue;
                }

                var key = button.Tag as string;
                if (!string.IsNullOrWhiteSpace(key))
                    button.Visibility = CoQuyenMenu(key) ? Visibility.Visible : Visibility.Collapsed;
            }
            foreach (var group in SidebarPanel.Children.OfType<Expander>())
                group.Visibility = TimTatCaButton(group).Any(b => b.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
        }

        private static IEnumerable<Button> TimTatCaButton(DependencyObject parent)
        {
            if (parent == null) yield break;
            foreach (var obj in LogicalTreeHelper.GetChildren(parent))
            {
                var child = obj as DependencyObject;
                if (child == null) continue;
                var button = child as Button;
                if (button != null) yield return button;
                foreach (var nested in TimTatCaButton(child)) yield return nested;
            }
        }

        private bool CoQuyenMenu(string key)
        {
            if (string.Equals(key, "TroLyAI", StringComparison.OrdinalIgnoreCase))
                return AiChatBUS.CoTheMo(_session);

            if (_session.IsGuest)
                return string.Equals(key, "TraCuuSach", StringComparison.OrdinalIgnoreCase);

            if (_session.IsReaderPortal)
                return string.Equals(key, "TrangChu", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "TraCuuSach", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "TaiKhoan", StringComparison.OrdinalIgnoreCase);

            if (key == "TaiKhoan" || key == "TraCuuSach") return true;
            if (_session.CoVaiTro("ADMIN")) return true;

            // Database cũ có thể chưa có dữ liệu bảng quyền; khi đó giữ fallback theo vai trò
            // để không làm mất menu đang dùng. Khi đã có quyền, ưu tiên quyền thực tế.
            bool hasPermissions = _session.Quyen != null && _session.Quyen.Count > 0;
            if (hasPermissions)
            {
                switch (key)
                {
                    case "TrangChu": return _session.CoQuyen("TRANGCHU_XEM");
                    case "DauSach": case "BanSach": case "DanhMuc": return _session.CoQuyen("SACH_XEM") || _session.CoQuyen("SACH_QUANLY");
                    case "NhapSach": return _session.CoQuyen("NHAPSACH_QUANLY");
                    case "DocGia": case "DanhSachDocGia": return _session.CoQuyen("DOCGIA_XEM") || _session.CoQuyen("DOCGIA_QUANLY") || _session.CoQuyen("THE_QUANLY");
                    case "MuonTraWorkspace": return _session.CoQuyen("MUON_QUANLY") || _session.CoQuyen("TRA_QUANLY") || _session.CoQuyen("GIAHAN_QUANLY");
                    case "KhoanPhat": return _session.CoQuyen("PHAT_QUANLY");
                    case "BaoCao": return _session.CoQuyen("BAOCAO_XEM");
                    case "CaiDat": return _session.CoQuyen("USER_QUANLY") || _session.CoQuyen("QUYDINH_QUANLY");
                }
            }

            var kho = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "TrangChu", "TraCuuSach", "DauSach", "BanSach", "DanhMuc", "NhapSach", "BaoCao" };
            var muonTra = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "TrangChu", "TraCuuSach", "DocGia", "DanhSachDocGia", "MuonTraWorkspace", "KhoanPhat", "BaoCao" };
            var docGia = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "TrangChu", "TraCuuSach", "TaiKhoan" };
            if (_session.CoVaiTro("QUANLYKHO") && kho.Contains(key)) return true;
            if (_session.CoVaiTro("NHANVIEN_MUONTRA") && muonTra.Contains(key)) return true;
            if (_session.CoVaiTro("DOCGIA") && docGia.Contains(key)) return true;
            return key == "TrangChu";
        }

        private UserControl GetCachedView(string key, Func<UserControl> factory)
        {
            UserControl view;
            if (!_viewCache.TryGetValue(key, out view))
            {
                var sw = Stopwatch.StartNew();
                view = factory();
                sw.Stop();
                Trace.WriteLine("[Perf] Create view " + key + ": " + sw.ElapsedMilliseconds + " ms");
                _viewCache[key] = view;
                ModuleCacheState.Consume(key);
                return view;
            }

            if (ModuleCacheState.IsDirty(key))
            {
                var refresh = view as ISachRefresh;
                if (refresh != null) refresh.RefreshData();
            }
            Trace.WriteLine("[Perf] Reuse cached view " + key);
            return view;
        }

        private void EndAiSession()
        {
            UserControl view;
            if (_viewCache.TryGetValue("TroLyAI", out view))
                ((TraCuuAIView)view).EndSession();
        }

        internal void ClearNavigationCache()
        {
            EndAiSession();
            _viewCache.Clear();
            ModuleCacheState.Clear();
            QuanLySachViewModel.ClearSharedCaches();
        }

        private void BtnHoSo_Click(object sender, RoutedEventArgs e)
        {
            if (_session.IsGuest) return;
            var button = _session.IsReaderPortal ? BtnReaderTaiKhoan : TimTatCaButton(SidebarPanel).FirstOrDefault(b => Convert.ToString(b.Tag) == "TaiKhoan" && b != BtnReaderTaiKhoan);
            if (button != null) CapNhatMenuDangChon(button, "Tài khoản");
            VungNoiDung.Content = GetCachedView("TaiKhoan", () => new TaiKhoanCuaToiView(_session, ShowCatalogView));
        }

        private void BtnDangXuat_Click(object sender, RoutedEventArgs e)
        {
            if (_session.IsGuest)
            {
                ((App)Application.Current).DangNhapTuCheDoKhach(this);
                return;
            }

            if (!ChoPhepRoiTrangHienTai()) return;
            ((App)Application.Current).DangXuat(this);
        }

        private void CapNhatMenuDangChon(Button selectedButton, string pageTitle)
        {
            TxtPageTitle.Text = pageTitle;
            foreach (var button in TimTatCaButton(SidebarPanel))
            {
                bool isMain = button == BtnTrangChu || button == BtnTraCuuSach || button == BtnGuestTroLyAI || button == BtnReaderTaiKhoan;
                bool isSelected = button == selectedButton;
                string styleKey = isSelected
                    ? (isMain ? "SidebarButtonActive" : "SidebarSubButtonActive")
                    : (isMain ? "SidebarButton" : "SidebarSubButton");
                button.Style = (Style)FindResource(styleKey);
            }
        }

        private void Menu_Click(object sender, RoutedEventArgs e)
        {
            var key = (sender as Button)?.Tag as string;
            if (string.IsNullOrWhiteSpace(key)) return;
            if (!CoQuyenMenu(key))
            {
                MessageBox.Show(_session.IsGuest
                        ? "Chế độ tra cứu công khai chỉ được sử dụng Tra cứu sách và Trợ lý AI."
                        : "Tài khoản của bạn không có quyền sử dụng chức năng này.",
                    "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var titles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "TrangChu", "Tổng quan" }, { "TraCuuSach", "Thư viện số" },
                { "DauSach", "Quản lý sách" }, { "BanSach", "Quản lý sách" }, { "DanhMuc", "Quản lý sách" }, { "NhapSach", "Quản lý sách" },
                { "DocGia", "Quản lý độc giả" }, { "DanhSachDocGia", "Quản lý độc giả" },
                { "MuonTraWorkspace", "Mượn - Trả" }, { "KhoanPhat", "Mượn - Trả" },
                { "BaoCao", "Hệ thống" }, { "TaiKhoan", "Tài khoản" }, { "TroLyAI", "Hệ thống" }, { "CaiDat", "Hệ thống" }
            };
            if (!_session.IsGuest && !ChoPhepRoiTrangHienTai()) return;
            string pageTitle = titles.ContainsKey(key) ? titles[key] : "Hệ thống thư viện";
            if (_session.IsGuest && string.Equals(key, "TraCuuSach", StringComparison.OrdinalIgnoreCase)) pageTitle = "Tra cứu sách";
            if (_session.IsGuest && string.Equals(key, "TroLyAI", StringComparison.OrdinalIgnoreCase)) pageTitle = "Trợ lý AI";
            if (_session.IsReaderPortal && string.Equals(key, "TrangChu", StringComparison.OrdinalIgnoreCase)) pageTitle = "Cổng độc giả";
            if (_session.IsReaderPortal && string.Equals(key, "TraCuuSach", StringComparison.OrdinalIgnoreCase)) pageTitle = "Tra cứu sách";
            if (_session.IsReaderPortal && string.Equals(key, "TroLyAI", StringComparison.OrdinalIgnoreCase)) pageTitle = "Trợ lý AI";
            if (_session.IsReaderPortal && string.Equals(key, "TaiKhoan", StringComparison.OrdinalIgnoreCase)) pageTitle = "Tài khoản";
            CapNhatMenuDangChon(sender as Button, pageTitle);

            switch (key)
            {
                case "TrangChu": VungNoiDung.Content = TaoTrangChu(); break;
                case "TraCuuSach": VungNoiDung.Content = GetCachedView("TraCuuSach", () => new TraCuuSachView(_session, ShowCatalogView)); break;
                case "DauSach": VungNoiDung.Content = GetCachedView("DauSach", () => new DauSachListView(ShowBookView)); break;
                case "BanSach":
                    var copies = (BanSachListView)GetCachedView("BanSach", () => new BanSachListView(ShowBookView, null, null, null, null, _session.Id));
                    copies.ResetStatusFilter();
                    VungNoiDung.Content = copies;
                    break;
                case "DanhMuc": VungNoiDung.Content = GetCachedView("DanhMuc", () => new DanhMucView(ShowBookView)); break;
                case "NhapSach": VungNoiDung.Content = GetCachedView("NhapSach", () => new NhapSachListView(ShowBookView, _session.Id)); break;
                case "DocGia": VungNoiDung.Content = new DocGiaView(ShowReaderView, _session.Id); break;
                case "DanhSachDocGia": VungNoiDung.Content = new DocGiaView(ShowReaderView, _session.Id); break;
                case "MuonTraWorkspace": VungNoiDung.Content = new QuanLyMuonTraView(_session, ShowWorkflowView); break;
                case "KhoanPhat": VungNoiDung.Content = new KhoanPhatView(ShowWorkflowView, _session.Id); break;
                case "BaoCao": VungNoiDung.Content = new BaoCaoView(); break;
                case "TaiKhoan": VungNoiDung.Content = GetCachedView("TaiKhoan", () => new TaiKhoanCuaToiView(_session, ShowCatalogView)); break;
                case "TroLyAI": VungNoiDung.Content = GetCachedView("TroLyAI", () => new TraCuuAIView(_session)); break;
                case "CaiDat": VungNoiDung.Content = new CaiDatView(_session); break;
            }
        }

        private bool ChoPhepRoiTrangHienTai()
        {
            var rules = VungNoiDung.Content as QuyDinhView;
            if (rules != null) return rules.ChoPhepRoiTrang();
            var admin = VungNoiDung.Content as CaiDatView;
            if (admin != null) return admin.ChoPhepRoiTrang();
            return true;
        }

        private void ShowCatalogView(UserControl view)
        {
            if (view is TraCuuSachView)
            {
                var button = BtnTraCuuSach;
                CapNhatMenuDangChon(button, (_session.IsGuest || _session.IsReaderPortal) ? "Tra cứu sách" : "Thư viện số");
            }
            VungNoiDung.Content = view;
        }

        private bool CoQuyenNghiepVuMuonTra(string permission)
        {
            if (_session.CoVaiTro("ADMIN")) return true;
            if (_session.Quyen != null && _session.Quyen.Count > 0) return _session.CoQuyen(permission);
            return _session.CoVaiTro("NHANVIEN_MUONTRA");
        }

        private void ShowWorkflowView(UserControl view)
        {
            if (_session.IsGuest || _session.IsReaderPortal || view == null) return;
            if (view is DocGiaView || view is TheThuVienView) { ShowReaderView(view); return; }
            if (view is TraSachView && !CoQuyenNghiepVuMuonTra("TRA_QUANLY")) { MessageBox.Show("Tài khoản của bạn không có quyền xử lý trả sách.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (view is GiaHanView && !CoQuyenNghiepVuMuonTra("GIAHAN_QUANLY")) { MessageBox.Show("Tài khoản của bạn không có quyền gia hạn sách.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (view is MuonSachView && !CoQuyenNghiepVuMuonTra("MUON_QUANLY")) { MessageBox.Show("Tài khoản của bạn không có quyền quản lý mượn sách.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (view is KhoanPhatView && !CoQuyenMenu("KhoanPhat")) { MessageBox.Show("Tài khoản của bạn không có quyền quản lý khoản phạt.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            string key = view is KhoanPhatView ? "KhoanPhat" : "MuonTraWorkspace";
            var button = TimTatCaButton(SidebarPanel).FirstOrDefault(b => string.Equals(Convert.ToString(b.Tag), key, StringComparison.OrdinalIgnoreCase));
            if (button != null) CapNhatMenuDangChon(button, "Mượn - Trả");

            if (view is MuonSachView || view is TraSachView || view is GiaHanView)
                VungNoiDung.Content = new QuanLyMuonTraView(_session, ShowWorkflowView, view);
            else
                VungNoiDung.Content = view;
        }

        private void ShowReaderView(UserControl view)
        {
            if (_session.IsGuest || _session.IsReaderPortal) return;
            if (!CoQuyenMenu("DocGia")) { MessageBox.Show("Tài khoản của bạn không có quyền xem thông tin độc giả.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (view is DocGiaView || view is TheThuVienView)
            {
                var button = TimTatCaButton(SidebarPanel).FirstOrDefault(b => string.Equals(Convert.ToString(b.Tag), "DocGia", StringComparison.OrdinalIgnoreCase));
                if (button != null) CapNhatMenuDangChon(button, "Quản lý độc giả");
            }
            VungNoiDung.Content = view;
        }

        private void ShowBookView(UserControl view)
        {
            if (_session.IsGuest || _session.IsReaderPortal) return;
            string key = view is DauSachListView || view is DauSachDetailView || view is DauSachFormView ? "DauSach"
                : view is BanSachListView ? "BanSach"
                : view is NhapSachListView || view is PhieuNhapDetailView || view is PhieuNhapFormView ? "NhapSach"
                : view is DanhMucView || view is DanhMucDetailView || view is KeSachView || view is ViTriSachDetailView ? "DanhMuc" : null;
            if (key != null)
            {
                var button = TimTatCaButton(SidebarPanel).FirstOrDefault(b => Convert.ToString(b.Tag) == key);
                if (button != null) CapNhatMenuDangChon(button, "Quản lý sách");
            }
            VungNoiDung.Content = view;
        }
    }
}

