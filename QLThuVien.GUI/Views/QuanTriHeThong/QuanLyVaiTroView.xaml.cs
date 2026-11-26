using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.ViewModels.QuanTriHeThong;

namespace QLThuVien.GUI.Views.QuanTriHeThong
{
    public partial class QuanLyVaiTroView : UserControl
    {
        private readonly NguoiDungSession _session;private readonly QuanTriHeThongViewModel _vm=new QuanTriHeThongViewModel();private DataTable _source;
        public QuanLyVaiTroView(NguoiDungSession session){_session=session;InitializeComponent();Loaded+=(s,e)=>LoadData();}
        private void LoadData(){try{_source=_vm.LayDanhSachVaiTro(_session.Id);ApplyFilter();}catch(Exception ex){MessageBox.Show(ex.Message,"Vai trò",MessageBoxButton.OK,MessageBoxImage.Warning);}}
        private void ApplyFilter(){if(_source==null)return;var q=(TxtSearch.Text??"").Trim();var dt=_source.Clone();foreach(DataRow r in _source.Rows)if(string.IsNullOrWhiteSpace(q)||Convert.ToString(r["TenVaiTro"]).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||Convert.ToString(r["MoTa"]).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0)dt.ImportRow(r);GridRoles.ItemsSource=dt.DefaultView;TxtCount.Text=dt.Rows.Count+" vai trò";EmptyState.Visibility=dt.Rows.Count==0?Visibility.Visible:Visibility.Collapsed;}
        private DataRowView RowFrom(object sender){var b=sender as FrameworkElement;return b==null?null:b.DataContext as DataRowView;}
        private void TxtSearch_TextChanged(object sender,TextChangedEventArgs e){if(IsLoaded)ApplyFilter();}
        private void GridRoles_MouseDoubleClick(object sender,System.Windows.Input.MouseButtonEventArgs e){var row=GridRoles.SelectedItem as DataRowView;if(row!=null)HopThoaiQuanTriHeThong.ShowRoleDetail(this,row,_session,LoadData);}
        private void BtnAdd_Click(object sender,RoutedEventArgs e){if(HopThoaiQuanTriHeThong.AddRole(this,_session,_vm))LoadData();}
        private void BtnMenu_Click(object sender,RoutedEventArgs e)
        {
            var row=RowFrom(sender);if(row==null)return;var menu=new ContextMenu();
            Add(menu,"Xem chi tiết",()=>HopThoaiQuanTriHeThong.ShowRoleDetail(this,row,_session,LoadData));
            Add(menu,"Chỉnh sửa vai trò",()=>{if(HopThoaiQuanTriHeThong.EditRole(this,row,_session,_vm))LoadData();});
            var permItem=new MenuItem{Header="Phân quyền",IsEnabled=!string.Equals(Convert.ToString(row["TenVaiTro"]),"ADMIN",StringComparison.OrdinalIgnoreCase)};permItem.Click+=(s2,e2)=>{if(HopThoaiQuanTriHeThong.EditPermissions(this,Convert.ToInt32(row["Id"]),Convert.ToString(row["TenVaiTro"]),_session,_vm))LoadData();};menu.Items.Add(permItem);
            bool admin=string.Equals(Convert.ToString(row["TenVaiTro"]),"ADMIN",StringComparison.OrdinalIgnoreCase);
            if(!admin){menu.Items.Add(new Separator());bool active=Convert.ToBoolean(row["TrangThai"]);Add(menu,active?"Ngừng sử dụng":"Kích hoạt lại",()=>HopThoaiQuanTriHeThong.ChangeRoleStatus(this,row,_session,_vm,LoadData));}
            menu.IsOpen=true;
        }
        private static void Add(ContextMenu menu,string text,Action action){var item=new MenuItem{Header=text};item.Click+=(s,e)=>action();menu.Items.Add(item);}
    }
}
