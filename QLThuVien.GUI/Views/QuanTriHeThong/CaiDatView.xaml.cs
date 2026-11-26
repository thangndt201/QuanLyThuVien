using System.Linq;
using System.Windows;
using System.Windows.Controls;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.Views.QuanTriHeThong
{
    public partial class CaiDatView : UserControl
    {
        private readonly QuyDinhView _rulesView;
        private TabItem _lastTab;
        private bool _changingTab;

        public CaiDatView(NguoiDungSession session)
        {
            InitializeComponent();
            bool isAdmin = session != null && session.CoVaiTro("ADMIN");
            bool hasPermissions = session != null && session.Quyen != null && session.Quyen.Count > 0;
            bool canUsers = isAdmin || (session != null && (!hasPermissions ? false : session.CoQuyen("USER_QUANLY")));
            bool canRules = isAdmin || (session != null && session.CoQuyen("QUYDINH_QUANLY"));

            AccountsTab.Visibility = canUsers ? Visibility.Visible : Visibility.Collapsed;
            RolesTab.Visibility = canUsers ? Visibility.Visible : Visibility.Collapsed;
            RulesTab.Visibility = canRules ? Visibility.Visible : Visibility.Collapsed;

            if (canUsers)
            {
                TaiKhoanHost.Content = new QuanLyTaiKhoanView(session);
                PhanQuyenHost.Content = new QuanLyVaiTroView(session);
            }
            if (canRules)
            {
                _rulesView = new QuyDinhView(session, true);
                QuyDinhHost.Content = _rulesView;
            }

            var first = new[] { AccountsTab, RolesTab, RulesTab }.FirstOrDefault(x => x.Visibility == Visibility.Visible);
            if (first != null) { AdminTabs.SelectedItem = first; _lastTab = first; }
        }

        private void AdminTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_changingTab || e.Source != AdminTabs) return;
            var next = AdminTabs.SelectedItem as TabItem;
            if (_lastTab == RulesTab && next != RulesTab && _rulesView != null)
            {
                if (!_rulesView.ChoPhepRoiTrang())
                {
                    _changingTab = true;
                    AdminTabs.SelectedItem = RulesTab;
                    _changingTab = false;
                    return;
                }
                _rulesView.HuyThayDoiKhongLuu();
            }
            _lastTab = next;
        }

        public bool ChoPhepRoiTrang()
        {
            return _rulesView == null || _rulesView.ChoPhepRoiTrang();
        }
    }
}
