using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    /// <summary>Catalog-specific UI hosted in the existing Danh Mục tab, not a new module.</summary>
    public sealed class NhaCungCapTabView : UserControl, ISachRefresh
    {
        private readonly QuanLySachViewModel _vm = new QuanLySachViewModel();
        private readonly TextBox _search = SachUi.TextBox();
        private readonly DataGrid _grid = SachUi.Grid();
        private readonly StackPanel _details = new StackPanel();
        private readonly TextBlock _counter = new TextBlock();
        private DataRowView _selected;
        private Button _statusButton;
        private int _loadId;

        public NhaCungCapTabView()
        {
            var root=new Grid { Background=Brushes.White,Margin=new Thickness(16) };
            root.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
            root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(1,GridUnitType.Star)});
            var toolbar=new DockPanel { Margin=new Thickness(0,0,0,14),LastChildFill=true };
            var buttons=new StackPanel {Orientation=Orientation.Horizontal};
            var add=SachUi.Button("+ Thêm mới",true);add.Click+=(s,e)=>Edit(null);buttons.Children.Add(add);
            var refresh=SachUi.Button("Làm mới");refresh.Click+=(s,e)=>RefreshData();buttons.Children.Add(refresh);
            DockPanel.SetDock(buttons,Dock.Right);toolbar.Children.Add(buttons);
            var left=new StackPanel {Orientation=Orientation.Horizontal};
            _search.MinWidth=245;_search.Width=350;_search.ToolTip="Tìm tên, mã, số điện thoại hoặc email";
            _search.KeyDown+=(s,e)=>{if(e.Key==Key.Enter) RefreshData();};
            left.Children.Add(_search);
            var searchButton=SachUi.Button("Tìm kiếm");searchButton.Click+=(s,e)=>RefreshData();left.Children.Add(searchButton);
            toolbar.Children.Add(left);
            root.Children.Add(toolbar);
            var two=new Grid();two.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(65,GridUnitType.Star)});
            two.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(35,GridUnitType.Star)});
            var listPanel=new Grid {Margin=new Thickness(0,0,14,0)};
            listPanel.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
            listPanel.RowDefinitions.Add(new RowDefinition {Height=new GridLength(1,GridUnitType.Star)});
            _counter.Margin=new Thickness(0,0,0,10);_counter.Foreground=SachUi.Muted;listPanel.Children.Add(_counter);
            _grid.AutoGenerateColumns=false;_grid.SelectionMode=DataGridSelectionMode.Single;
            Col("Mã","MaNhaCungCap",115);Col("Nhà cung cấp","TenNhaCungCap",220);
            Col("Số điện thoại","SoDienThoai",125);Col("Email","Email",180);Col("Trạng thái","TrangThaiText",120);
            SachUi.MenuColumn(_grid,(button,value)=>
            {
                var selected=value as DataRowView;if(selected==null)return;
                int id=Convert.ToInt32(selected["Id"]);
                bool active=Convert.ToBoolean(selected["TrangThai"]);
                var menu=SachUi.NewMenu();
                SachUi.AddMenu(menu,"Chỉnh sửa",()=>Edit(selected));
                SachUi.AddMenu(menu,active?"Ngừng sử dụng":"Kích hoạt lại",()=>Toggle(id,active),active);
                SachUi.OpenMenu(button,menu);
            });
            _grid.SelectionChanged+=(s,e)=>Display();Grid.SetRow(_grid,1);listPanel.Children.Add(_grid);
            two.Children.Add(listPanel);
            var side=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            var inner=new StackPanel {Margin=new Thickness(10,0,6,0)};
            inner.Children.Add(new TextBlock {Text="THÔNG TIN CHI TIẾT",FontSize=16,FontWeight=FontWeights.SemiBold,Foreground=SachUi.Navy,Margin=new Thickness(0,0,0,14)});
            inner.Children.Add(_details);
            var actions=new WrapPanel {Margin=new Thickness(0,16,0,0)};
            var edit=SachUi.Button("Chỉnh sửa",true);edit.Click+=(s,e)=>{if(_selected!=null)Edit(_selected);};actions.Children.Add(edit);
            var status=SachUi.Button("Ngừng sử dụng");_statusButton=status;
            status.Click+=(s,e)=>Toggle();actions.Children.Add(status);
            inner.Children.Add(actions);
            side.Content=inner;Grid.SetColumn(side,1);two.Children.Add(side);
            Grid.SetRow(two,1);root.Children.Add(two);Content=root;
            Loaded+=(s,e)=>{if(_grid.ItemsSource==null) RefreshData();};
        }
        private void Col(string name,string field,double width)
        { _grid.Columns.Add(new DataGridTextColumn {Header=name,Binding=new System.Windows.Data.Binding(field),Width=new DataGridLength(width)}); }
        public async void RefreshData()
        {
            int request=++_loadId;int previous=_selected==null?0:Convert.ToInt32(_selected["Id"]);
            try
            {
                DataTable table=await _vm.LayNhaCungCapAsync(_search.Text);
                if(request!=_loadId)return;
                if(!table.Columns.Contains("TrangThaiText"))table.Columns.Add("TrangThaiText",typeof(string));
                foreach(DataRow r in table.Rows)r["TrangThaiText"]=Convert.ToBoolean(r["TrangThai"])?"Hoạt động":"Ngừng sử dụng";
                _grid.ItemsSource=table.DefaultView;_counter.Text=table.Rows.Count+" nhà cung cấp";
                _grid.SelectedItem=table.DefaultView.Cast<DataRowView>().FirstOrDefault(r=>Convert.ToInt32(r["Id"])==previous)
                    ??table.DefaultView.Cast<DataRowView>().FirstOrDefault();
                Display();
            }
            catch(Exception ex){_counter.Text="Không thể tải danh mục nhà cung cấp: "+ex.Message;}
        }
        private void Display()
        {
            _selected=_grid.SelectedItem as DataRowView;_details.Children.Clear();
            if(_selected==null){_details.Children.Add(DetailUi.Value("Chọn một nhà cung cấp để xem chi tiết."));return;}
            Detail("Mã nhà cung cấp","MaNhaCungCap");Detail("Tên nhà cung cấp","TenNhaCungCap");
            Detail("Địa chỉ","DiaChi");Detail("Số điện thoại","SoDienThoai");
            Detail("Email","Email");Detail("Ghi chú","GhiChu");
            bool isActive=Convert.ToBoolean(_selected["TrangThai"]);
            _details.Children.Add(DetailUi.Badge(isActive?"Hoạt động":"Ngừng sử dụng"));
            if(_statusButton!=null)_statusButton.Content=isActive?"Ngừng sử dụng":"Kích hoạt lại";
        }
        private void Detail(string title,string name)
        { _details.Children.Add(DetailUi.Field(title,_selected[name]==DBNull.Value?null:Convert.ToString(_selected[name]))); }
        private void Edit(DataRowView row)
        {
            int id=row==null?0:Convert.ToInt32(row["Id"]);
            var value=new NhaCungCap {Id=id,MaNhaCungCap=row==null?null:Convert.ToString(row["MaNhaCungCap"]),
                TenNhaCungCap=row==null?null:Convert.ToString(row["TenNhaCungCap"]),
                DiaChi=Get(row,"DiaChi"),SoDienThoai=Get(row,"SoDienThoai"),Email=Get(row,"Email"),GhiChu=Get(row,"GhiChu")};
            int created=SupplierEditor.Open(this,_vm,value);
            if(created>0)RefreshData();
        }
        private static string Get(DataRowView row,string col)
        {return row==null||row[col]==DBNull.Value?null:Convert.ToString(row[col]);}
        private void Toggle()
        {
            if(_selected==null)return;
            int id=Convert.ToInt32(_selected["Id"]);bool active=Convert.ToBoolean(_selected["TrangThai"]);
            Toggle(id,active);
        }
        private void Toggle(int id,bool active)
        {
            string msg=active?"Nhà cung cấp này sẽ không còn được chọn cho phiếu nhập mới. Các phiếu cũ vẫn được giữ nguyên. Bạn có muốn tiếp tục?":"Kích hoạt lại nhà cung cấp này?";
            if(MessageBox.Show(msg,"Nhà cung cấp",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            var result=_vm.DoiTrangThaiNhaCungCap(id,!active);
            if(!result.Success)MessageBox.Show(result.Message,"Nhà cung cấp",MessageBoxButton.OK,MessageBoxImage.Warning);
            RefreshData();
        }
    }

    /// <summary>Reused by Danh mục and quick-add within receipt form.</summary>
    internal static class SupplierEditor
    {
        public static int Open(FrameworkElement owner, QuanLySachViewModel vm, NhaCungCap source=null)
        {
            source=source??new NhaCungCap();
            var win=new Window {Title=source.Id>0?"Chỉnh sửa nhà cung cấp":"Thêm nhà cung cấp",
                Owner=Window.GetWindow(owner),WindowStartupLocation=Window.GetWindow(owner)==null?WindowStartupLocation.CenterScreen:WindowStartupLocation.CenterOwner,
                Style=DetailUi.Style("DetailDialogWindowStyle")};
            PopupSizing.Apply(win,PopupSizeGroup.Standard,660);
            win.SizeToContent=SizeToContent.Manual;win.Height=Math.Min(win.MaxHeight,600);
            var outer=new Border {Style=DetailUi.Style("PopupShellStyle"),Padding=new Thickness(0)};
            var layout=new Grid();layout.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
            layout.RowDefinitions.Add(new RowDefinition {Height=new GridLength(1,GridUnitType.Star)});
            layout.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
            var header=new DockPanel {LastChildFill=true};
            var close=new Button { Content="×", Width=36, Height=36, MinWidth=0, ToolTip="Đóng",
                Style=Application.Current.TryFindResource("NavyHeaderIconButtonStyle") as Style };
            close.Click+=(s,e)=>win.Close();
            DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
            header.Children.Add(new TextBlock {Text=win.Title,Foreground=Brushes.White,FontSize=20,FontWeight=FontWeights.SemiBold});
            var surface=new Border {Style=DetailUi.Style("DetailDialogHeaderPanelStyle"),Child=header};layout.Children.Add(surface);
            var content=new StackPanel {Margin=new Thickness(22,18,22,10)};
            var fields=new Dictionary<string,TextBox>();
            var fieldErrors=new Dictionary<string,TextBlock>();
            string[] names={"Tên nhà cung cấp *","Địa chỉ","Số điện thoại","Email","Ghi chú"};
            string[] vals={source.TenNhaCungCap,source.DiaChi,source.SoDienThoai,source.Email,source.GhiChu};
            string[] keys={"TenNhaCungCap","DiaChi","SoDienThoai","Email","GhiChu"};
            foreach(var name in names.Select((n,i)=>new {n,i}))
            {
                content.Children.Add(new TextBlock {Text=name.n,FontSize=13,Foreground=SachUi.Navy,Margin=new Thickness(0,0,0,4)});
                var t=SachUi.TextBox(vals[name.i]);t.Margin=new Thickness(0,0,0,10);
                if(name.i==4){t.Height=68;t.AcceptsReturn=true;t.TextWrapping=TextWrapping.Wrap;t.VerticalContentAlignment=VerticalAlignment.Top;}
                fields[name.n]=t;content.Children.Add(t);
                var fieldError=new TextBlock {Foreground=Brushes.Firebrick,FontSize=12,
                    TextWrapping=TextWrapping.Wrap,Visibility=Visibility.Collapsed,Margin=new Thickness(0,-6,0,8)};
                fieldErrors[name.n]=fieldError;content.Children.Add(fieldError);
                t.TextChanged+=(sender,args)=>{fieldError.Visibility=Visibility.Collapsed;};
            }
            var error=new TextBlock {Foreground=Brushes.Firebrick,TextWrapping=TextWrapping.Wrap,Visibility=Visibility.Collapsed,Margin=new Thickness(0,0,0,8)};
            content.Children.Add(error);foreach(var box in fields.Values)box.TextChanged+=(s,e)=>error.Visibility=Visibility.Collapsed;
            var scroll=new ScrollViewer {Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            Grid.SetRow(scroll,1);layout.Children.Add(scroll);
            var bar=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            var cancel=SachUi.Button("Hủy");cancel.Click+=(s,e)=>win.Close();bar.Children.Add(cancel);
            var save=SachUi.Button("Lưu",true);bar.Children.Add(save);
            var bottom=new Border {Style=DetailUi.Style("DetailDialogFooterPanelStyle"),Child=bar};Grid.SetRow(bottom,2);layout.Children.Add(bottom);
            outer.Child=layout;win.Content=outer;
            int resultId=0;
            save.Click+=(s,e)=>
            {
                foreach (var fieldError in fieldErrors.Values) fieldError.Visibility = Visibility.Collapsed;
                error.Visibility = Visibility.Collapsed;
                var draft = new NhaCungCap
                {
                    Id = source.Id, TrangThai = source.TrangThai,
                    TenNhaCungCap = fields[names[0]].Text, DiaChi = fields[names[1]].Text,
                    SoDienThoai = fields[names[2]].Text, Email = fields[names[3]].Text,
                    GhiChu = fields[names[4]].Text
                };
                var result = vm.LuuNhaCungCap(draft);
                if (result.Success) { resultId = Convert.ToInt32(result.Code); win.DialogResult = true; return; }

                int index = Array.IndexOf(keys, result.Code);
                if (index >= 0)
                {
                    var label = fieldErrors[names[index]];
                    label.Text = result.Message;
                    label.Visibility = Visibility.Visible;
                    fields[names[index]].Focus();
                    win.Dispatcher.BeginInvoke(new Action(() => label.BringIntoView()));
                }
                else
                {
                    error.Text = result.Message;
                    error.Visibility = Visibility.Visible;
                    error.BringIntoView();
                }
            };
            win.ShowDialog();return resultId;
        }
    }
}
