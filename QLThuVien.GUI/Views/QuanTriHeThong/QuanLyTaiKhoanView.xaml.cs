using System.Windows.Controls;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.Views.QuanTriHeThong
{
    public partial class QuanLyTaiKhoanView : UserControl
    {
        public QuanLyTaiKhoanView(NguoiDungSession session)
        {
            InitializeComponent();
            ReaderAccountsHost.Content = new DanhSachTaiKhoanView(session, AccountListMode.Reader);
            StaffAccountsHost.Content = new DanhSachTaiKhoanView(session, AccountListMode.Staff);
        }
    }
}
