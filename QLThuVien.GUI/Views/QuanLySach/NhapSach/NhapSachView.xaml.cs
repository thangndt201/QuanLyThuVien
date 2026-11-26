using System;
using System.Windows;
using System.Windows.Controls;
using QLThuVien.BUS.DungChung;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public partial class NhapSachView : UserControl
    {
        private readonly LibraryBUS _bus=new LibraryBUS();
        public NhapSachView(){InitializeComponent();TxtMa.Text="PN"+DateTime.Now.ToString("yyyyMMddHHmmss");Loaded+=(s,e)=>LoadData();}
        void LoadData(){try{CboDauSach.ItemsSource=_bus.LayDauSachHoatDong();CboDauSach.DisplayMemberPath="Text";CboDauSach.SelectedValuePath="Id";if(CboDauSach.Items.Count>0)CboDauSach.SelectedIndex=0;GridData.ItemsSource=_bus.LayPhieuNhap().DefaultView;}catch(Exception ex){MessageBox.Show(ex.Message);}}
        void BtnNhap_Click(object s,RoutedEventArgs e){int sl;decimal gia;if(CboDauSach.SelectedValue==null||!int.TryParse(TxtSoLuong.Text,out sl)||!decimal.TryParse(TxtDonGia.Text,out gia)){MessageBox.Show("Kiểm tra số lượng và đơn giá.");return;}var r=_bus.NhapSach(TxtMa.Text,Convert.ToInt32(CboDauSach.SelectedValue),sl,gia,TxtNcc.Text,TxtGhiChu.Text);MessageBox.Show(r.Message);if(r.Success){TxtMa.Text="PN"+DateTime.Now.ToString("yyyyMMddHHmmss");LoadData();}}
    }
}
