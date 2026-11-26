using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using QLThuVien.ET.QuanTriHeThong;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.ViewModels.QuanTriHeThong;

namespace QLThuVien.GUI.Views.QuanTriHeThong
{
    public partial class QuyDinhView : UserControl
    {
        private readonly QuyDinhViewModel _vm=new QuyDinhViewModel();
        private readonly NguoiDungSession _session;
        private List<QuyDinhThuVien> _items;
        private bool _loading;
        private bool _editing;
        private bool _hasInputErrors;
        private bool CanEdit { get { return _session!=null && (_session.CoVaiTro("ADMIN") || _session.CoQuyen("QUYDINH_QUANLY")); } }
        public bool CoThayDoi { get { return _items!=null && _items.Any(x=>!x.DaTonTai||x.GiaTri!=x.GiaTriBanDau); } }

        public QuyDinhView(NguoiDungSession session) : this(session, false) { }
        public QuyDinhView(NguoiDungSession session, bool embedded)
        {
            InitializeComponent();_session=session;
            if (embedded)
            {
                RootLayout.Margin = new Thickness(0);
                PageHeader.Visibility = Visibility.Collapsed;
                EmbeddedTools.Visibility = Visibility.Visible;
            }
            BtnEdit.Visibility=CanEdit?Visibility.Visible:Visibility.Collapsed;
            BtnEmbeddedEdit.Visibility=CanEdit?Visibility.Visible:Visibility.Collapsed;
            Loaded+=(s,e)=>{if(_items==null)TaiDuLieu();};
        }

        private System.Collections.IEnumerable BuildGroups()
        { return _items.GroupBy(x=>x.Nhom).Select(x=>new{Ten=x.Key,DanhSach=x.ToList()}).ToList(); }

        private void TaiDuLieu()
        {
            _loading=true;
            try
            {
                _items=_vm.LayDanhSach();var groups=BuildGroups();ViewGroups.ItemsSource=groups;EditGroups.ItemsSource=groups;
                var latest=_items.Where(x=>x.NgayCapNhat.HasValue).Select(x=>x.NgayCapNhat.Value).DefaultIfEmpty().Max();
                TxtStatus.Foreground=(Brush)FindResource("BrushMuted");
                TxtStatus.Text=_items.Any(x=>!x.DaTonTai)?"Một số quy định chưa được lưu. Đang hiển thị giá trị đề xuất.":"Cập nhật gần nhất: "+(latest==default(DateTime)?"—":latest.ToString("dd/MM/yyyy HH:mm"));
                _hasInputErrors=false;
                BtnLuu.IsEnabled=CoThayDoi;
            }
            catch(Exception ex)
            {
                _items=null;ViewGroups.ItemsSource=null;EditGroups.ItemsSource=null;BtnLuu.IsEnabled=false;TxtStatus.Foreground=(Brush)FindResource("BrushRed");TxtStatus.Text="Không tải được quy định.";TxtStatus.ToolTip=ex.Message;
            }
            finally{_loading=false;}
        }

        private void SetEditMode(bool editing)
        {
            _editing=editing;ViewGroups.Visibility=editing?Visibility.Collapsed:Visibility.Visible;EditGroups.Visibility=editing?Visibility.Visible:Visibility.Collapsed;
            EditActions.Visibility=editing?Visibility.Visible:Visibility.Collapsed;BtnEdit.Visibility=!editing&&CanEdit?Visibility.Visible:Visibility.Collapsed;
            BtnEmbeddedEdit.Visibility=!editing&&CanEdit?Visibility.Visible:Visibility.Collapsed;
            if(editing){TxtStatus.Text="Đang chỉnh sửa. Chỉ thay đổi giá trị quy định.";BtnLuu.IsEnabled=true;}
        }

        private void BtnEdit_Click(object sender,RoutedEventArgs e){if(CanEdit)SetEditMode(true);}
        private void BtnCancel_Click(object sender,RoutedEventArgs e){if(!CoThayDoi||MessageBox.Show("Bỏ các thay đổi chưa lưu?","Hủy chỉnh sửa",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){TaiDuLieu();SetEditMode(false);}}
        private void GiaTri_TextChanged(object sender,TextChangedEventArgs e)
        {
            if(_loading||!_editing||_items==null)return;
            var box=sender as TextBox; if(box!=null)ValidateNumericField(box);
            _hasInputErrors=!AreItemsValidForUi();
            BtnLuu.IsEnabled=true;
            TxtStatus.Text=_hasInputErrors?"Vui lòng sửa các giá trị không hợp lệ.":CoThayDoi?"Có thay đổi chưa lưu.":"Chưa có thay đổi.";
            TxtStatus.Foreground=(Brush)FindResource(_hasInputErrors?"BrushRed":"BrushMuted");
        }

        private void GiaTri_PreviewTextInput(object sender,TextCompositionEventArgs e)
        {
            var box=sender as TextBox; if(box==null)return;
            if(!Regex.IsMatch(e.Text??string.Empty,@"^[0-9]+$"))
            {
                e.Handled=true; ShowNumericError(box,"Chỉ được nhập số."); _hasInputErrors=true; BtnLuu.IsEnabled=true;
            }
        }

        private void GiaTri_Pasting(object sender,DataObjectPastingEventArgs e)
        {
            var box=sender as TextBox; if(box==null)return;
            string text=e.DataObject.GetDataPresent(DataFormats.UnicodeText)?Convert.ToString(e.DataObject.GetData(DataFormats.UnicodeText)):string.Empty;
            if(string.IsNullOrEmpty(text)||!Regex.IsMatch(text,@"^[0-9]+$"))
            {
                e.CancelCommand(); ShowNumericError(box,"Chỉ được nhập số."); _hasInputErrors=true; BtnLuu.IsEnabled=true;
            }
        }

        private bool AreItemsValidForUi()
        {
            if(_items==null)return false;
            foreach(var item in _items)
            {
                decimal value;
                if(string.IsNullOrWhiteSpace(item.GiaTri)||!Regex.IsMatch(item.GiaTri,@"^[0-9]+$")||!decimal.TryParse(item.GiaTri,out value)||value<item.ToiThieu||value>item.ToiDa)return false;
            }
            return true;
        }

        private static TextBlock FindNumericError(TextBox box)
        {
            var grid=box.Parent as Grid; if(grid==null)return null;
            foreach(var child in grid.Children)
            {
                var tb=child as TextBlock; if(tb!=null&&Convert.ToString(tb.Tag)=="NumericError")return tb;
            }
            return null;
        }

        private void ShowNumericError(TextBox box,string message)
        {
            var error=FindNumericError(box); if(error==null)return; error.Text=message; error.Visibility=string.IsNullOrEmpty(message)?Visibility.Collapsed:Visibility.Visible;
        }

        private void ValidateNumericField(TextBox box)
        {
            var item=box.DataContext as QuyDinhThuVien; if(item==null)return;
            string text=box.Text??string.Empty; decimal value; string message=string.Empty;
            if(string.IsNullOrWhiteSpace(text)||!Regex.IsMatch(text,@"^[0-9]+$"))message="Chỉ được nhập số.";
            else if(!decimal.TryParse(text,out value)||value<item.ToiThieu||value>item.ToiDa)message="Giá trị phải từ "+item.ToiThieu.ToString("N0")+" đến "+item.ToiDa.ToString("N0")+".";
            ShowNumericError(box,message);
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            if(parent==null) yield break;
            for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);i++)
            {
                var child=System.Windows.Media.VisualTreeHelper.GetChild(parent,i);
                var item=child as T;
                if(item!=null) yield return item;
                foreach(var nested in FindVisualChildren<T>(child)) yield return nested;
            }
        }

        private void Luu_Click(object sender,RoutedEventArgs e)
        {
            _hasInputErrors=!AreItemsValidForUi();
            if(_hasInputErrors){
                foreach(var group in FindVisualChildren<TextBox>(EditGroups)) ValidateNumericField(group);
                TxtStatus.Text="Vui lòng sửa các giá trị không hợp lệ.";
                TxtStatus.Foreground=(Brush)FindResource("BrushRed");return;}
            var result=_vm.Luu(_session,_items);
            if(result.Success){TaiDuLieu();SetEditMode(false);TxtStatus.Text="✓ Cập nhật quy định thành công.";TxtStatus.Foreground=(Brush)FindResource("BrushGreen");}
            else{TxtStatus.Text=result.Message;TxtStatus.Foreground=(Brush)FindResource("BrushRed");}
        }
        public bool ChoPhepRoiTrang(){return !_editing||!CoThayDoi||MessageBox.Show("Bạn có thay đổi quy định chưa lưu. Bỏ các thay đổi này?","Thay đổi chưa lưu",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}
        public void HuyThayDoiKhongLuu(){if(_editing&&CoThayDoi){TaiDuLieu();SetEditMode(false);}}
    }
}
