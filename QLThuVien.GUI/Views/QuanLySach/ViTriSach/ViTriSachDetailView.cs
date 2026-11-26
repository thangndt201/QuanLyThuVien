using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class ViTriSachDetailView : UserControl
    {
        private readonly int _id;private readonly Action<UserControl> _show;private readonly UserControl _back;private readonly QuanLySachViewModel _vm=new QuanLySachViewModel();private readonly StackPanel _body=new StackPanel();
        public ViTriSachDetailView(int id,Action<UserControl> show,UserControl back){_id=id;_show=show;_back=back;Content=SachUi.DetailRoot(_body);LoadData();}
        private void LoadData()
        {
            _body.Children.Clear();var m=_vm.LayViTriSach(_id);if(m==null){_body.Children.Add(SachUi.DetailHeader("KHÔNG TÌM THẤY VỊ TRÍ","Kệ sách","Dữ liệu có thể đã thay đổi.",()=>SachUi.ReturnTo(_back,_show)));return;}
            var edit=SachUi.Button(m.DaChuanHoa?"Sửa vị trí":"Chuẩn hóa vị trí",true);edit.Click+=(s,e)=>Edit(m);
            var status=SachUi.Button(m.TrangThai?"Ngừng sử dụng":"Kích hoạt lại");status.Click+=(s,e)=>{var result=_vm.DoiTrangThaiViTriSach(_id,!m.TrangThai);MessageBox.Show(result.Message,"Kệ sách",MessageBoxButton.OK,result.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(result.Success){(_back as ISachRefresh)?.RefreshData();LoadData();}};
            string breadcrumb=m.DaChuanHoa?"Kệ sách > Tầng "+(m.Tang.HasValue?m.Tang.Value.ToString():"—")+" · "+ViTriSachDisplay.TenKhuVucDayDu(m.KhuVuc)+" · Dãy "+(m.DayKe.HasValue?m.DayKe.Value.ToString("00"):"—")+" · Kệ "+(m.SoKe.HasValue?m.SoKe.Value.ToString("00"):"—")+" · Ngăn "+(m.SoNgan.HasValue?m.SoNgan.Value.ToString("00"):"—"):"Kệ sách > Vị trí cũ";
            _body.Children.Add(SachUi.DetailHeader("Chi tiết vị trí sách",breadcrumb,"Vị trí vật lý dùng để sắp xếp bản sách trong thư viện.",()=>SachUi.ReturnTo(_back,_show),edit,status));
            if(!m.DaChuanHoa)
            {
                var warning=new Border{Background=new SolidColorBrush(Color.FromRgb(255,250,235)),BorderBrush=new SolidColorBrush(Color.FromRgb(254,223,137)),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(14),Margin=new Thickness(0,0,0,14)};
                warning.Child=new TextBlock{Text="Vị trí legacy chưa đủ dữ liệu Tầng / Dãy / Kệ / Ngăn. FK của các bản sách vẫn được giữ nguyên. Hãy chọn Chuẩn hóa vị trí để nhập dữ liệu vật lý chính xác.",TextWrapping=TextWrapping.Wrap,Foreground=new SolidColorBrush(Color.FromRgb(181,71,8))};_body.Children.Add(warning);
            }
            var info=DetailUi.Section("THÔNG TIN VỊ TRÍ");info.Children.Add(DetailUi.Badge(m.TrangThai?"Đang sử dụng":"Ngừng sử dụng"));
            if(m.DaChuanHoa){info.Children.Add(DetailUi.Field("Khu vực",ViTriSachDisplay.TenKhuVuc(m.KhuVuc,m.TenViTriLegacy)));info.Children.Add(DetailUi.Field("Tầng",m.Tang.HasValue?m.Tang.Value.ToString():"—"));info.Children.Add(DetailUi.Field("Dãy",m.DayKe.HasValue?m.DayKe.Value.ToString("00"):"—"));info.Children.Add(DetailUi.Field("Kệ",m.SoKe.HasValue?m.SoKe.Value.ToString("00"):"—"));info.Children.Add(DetailUi.Field("Ngăn",m.SoNgan.HasValue?m.SoNgan.Value.ToString("00"):"—"));}
            else{info.Children.Add(DetailUi.Field("Tên vị trí cũ",m.TenViTriLegacy??"—"));info.Children.Add(DetailUi.Field("Tầng cũ",m.TangLegacy??"—"));info.Children.Add(DetailUi.Field("Kệ cũ",m.KeLegacy??"—"));}
            info.Children.Add(DetailUi.Field("Cho mượn về",m.ChoMuonVe?"Có":"Không"));info.Children.Add(DetailUi.Field("Mô tả",string.IsNullOrWhiteSpace(m.MoTa)?"—":m.MoTa));
            var related=DetailUi.Section("BẢN SÁCH ĐANG Ở VỊ TRÍ");var count=DetailUi.Value(m.SoBanSach.ToString());count.FontSize=36;count.FontWeight=FontWeights.Bold;count.Foreground=SachUi.Blue;related.Children.Add(count);related.Children.Add(DetailUi.Value("bản sách"));related.Children.Add(DetailUi.Link("Xem các bản sách →",()=>_show(new BanSachListView(_show,null,null,this,_id))));
            _body.Children.Add(DetailUi.Columns(DetailUi.Card(info),DetailUi.Card(related),2));
        }
        private void Edit(ViTriSachEditModel model){var w=new ViTriSachEditWindow(model){Owner=Window.GetWindow(this)};if(w.ShowDialog()!=true)return;var result=_vm.LuuViTriSach(w.Model);MessageBox.Show(result.Message,"Kệ sách",MessageBoxButton.OK,result.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(result.Success){(_back as ISachRefresh)?.RefreshData();LoadData();}}
    }
}
