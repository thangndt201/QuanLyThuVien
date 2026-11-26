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
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class KeSachView : UserControl, ISachRefresh
    {
        private readonly Action<UserControl> _show;
        private readonly UserControl _backOwner;
        private readonly QuanLySachViewModel _vm = new QuanLySachViewModel();
        private TextBox _search;
        private ComboBox _floor,_status,_loanFilter;
        private DataGrid _grid;
        private TextBlock _inlineCount,_statusText,_detailTitle;
        private StackPanel _emptyState,_detailBody;
        private Border _detailPanel;
        private ScrollViewer _detailScroll;
        private Button _editPositionButton;
        private Button _togglePositionButton;
        private DataRowView _selectedPosition;
        private int _loadGeneration;

        public KeSachView(Action<UserControl> show, UserControl backOwner = null)
        {
            _show=show;_backOwner=backOwner;Build();Loaded+=(s,e)=>{if(_grid.ItemsSource==null)Reload();};
        }
        public void RefreshData(){Reload(false);}

        private void Build()
        {
            // Keep the shelf tab visually aligned with the other catalog tabs (especially Từ khóa).
            var root=new Grid{Background=Brushes.White,Margin=new Thickness(18)};
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});

            var heading=new TextBlock{Text="Quản lý kệ sách",FontSize=17,FontWeight=FontWeights.Bold,Foreground=ResourceBrush("BrushText",SachUi.Navy)};
            Grid.SetRow(heading,0);root.Children.Add(heading);

            var toolbar=new Grid{Margin=new Thickness(0,14,0,14)};
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(145)});
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(170)});
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(155)});
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            toolbar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});

            _search=SachUi.TextBox();_search.Height=40;_search.Margin=new Thickness(0);_search.ToolTip="Tìm theo khu vực hoặc mã vị trí";_search.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Reload(true);};
            toolbar.Children.Add(_search);

            _floor=SachUi.Combo();_floor.Height=40;_floor.Margin=new Thickness(12,0,0,0);
            var floors=new List<LookupItem>{new LookupItem{Id=0,Text="Tất cả tầng"}};for(int i=1;i<=20;i++)floors.Add(new LookupItem{Id=i,Text="Tầng "+i});_floor.ItemsSource=floors;_floor.SelectedIndex=0;
            Grid.SetColumn(_floor,1);toolbar.Children.Add(_floor);

            _status=SachUi.Combo();_status.Height=40;_status.Margin=new Thickness(12,0,0,0);_status.ItemsSource=new[]{new LookupItem{Id=-1,Text="Tất cả trạng thái"},new LookupItem{Id=1,Text="Đang sử dụng"},new LookupItem{Id=0,Text="Ngừng sử dụng"}};_status.SelectedIndex=0;
            Grid.SetColumn(_status,2);toolbar.Children.Add(_status);

            _loanFilter=SachUi.Combo();_loanFilter.Height=40;_loanFilter.Margin=new Thickness(12,0,0,0);
            _loanFilter.ItemsSource=new[]{new LookupItem{Id=-1,Text="Tất cả lưu thông"},
                new LookupItem{Id=1,Text="Cho mượn về"},new LookupItem{Id=0,Text="Chỉ đọc tại chỗ"}};
            _loanFilter.SelectedIndex=0;
            _loanFilter.SelectionChanged+=(s,e)=>{if(IsLoaded)Reload(true);};
            Grid.SetColumn(_loanFilter,3);toolbar.Children.Add(_loanFilter);

            var find=CatalogButton("Tìm kiếm",false,100);find.Margin=new Thickness(12,0,0,0);find.Click+=(s,e)=>Reload(true);Grid.SetColumn(find,4);toolbar.Children.Add(find);
            var add=CatalogButton("+ Thêm vị trí",true,120);add.Margin=new Thickness(8,0,0,0);add.Click+=(s,e)=>EditPosition(null);Grid.SetColumn(add,5);toolbar.Children.Add(add);
            var clear=CatalogButton("Xóa bộ lọc",false,105);clear.Margin=new Thickness(8,0,0,0);clear.Click+=(s,e)=>{_search.Clear();_floor.SelectedIndex=0;_status.SelectedIndex=0;
                _loanFilter.SelectedIndex=0;Reload(true);};Grid.SetColumn(clear,6);toolbar.Children.Add(clear);
            Grid.SetRow(toolbar,1);root.Children.Add(toolbar);

            _grid=SachUi.Grid();_grid.BorderThickness=new Thickness(0);_grid.RowHeight=48;_grid.FontSize=13;
            SachUi.Col(_grid,"Khu vực","KhuVucText",150);SachUi.Col(_grid,"Tầng","TangText",72);SachUi.Col(_grid,"Dãy","DayText",65);SachUi.Col(_grid,"Kệ","KeText",65);SachUi.Col(_grid,"Ngăn","NganText",65);SachUi.Col(_grid,"Số bản sách","SoBanSach",95);SachUi.Col(_grid,"Cho mượn về","ChoMuonVeText",105);SachUi.StatusCol(_grid,"Trạng thái","TrangThaiText",125);SachUi.MenuColumn(_grid,OpenActions);
            _grid.SelectionChanged+=(s,e)=>ShowPositionDetail();

            var listBorder=new Border{BorderBrush=new SolidColorBrush(Color.FromRgb(234,236,240)),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Background=Brushes.White};
            var listGrid=new Grid();listGrid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});listGrid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            var listToolbar=new Border();var listToolbarStyle=Application.Current==null?null:Application.Current.TryFindResource("ListToolbarStyle") as Style;if(listToolbarStyle!=null)listToolbar.Style=listToolbarStyle;else{listToolbar.Background=new SolidColorBrush(Color.FromRgb(250,251,252));listToolbar.Padding=new Thickness(16,12,16,12);}
            var listToolbarContent=new StackPanel{Orientation=Orientation.Horizontal};
            listToolbarContent.Children.Add(new TextBlock{Text="\uE838",FontFamily=ResourceFont("IconFont",new FontFamily("Segoe MDL2 Assets")),FontSize=15,Foreground=ResourceBrush("BrushAccent",SachUi.Blue),Margin=new Thickness(0,0,9,0),VerticalAlignment=VerticalAlignment.Center});
            _inlineCount=new TextBlock{VerticalAlignment=VerticalAlignment.Center};var summaryStyle=Application.Current==null?null:Application.Current.TryFindResource("ModuleSummaryStyle") as Style;if(summaryStyle!=null)_inlineCount.Style=summaryStyle;else{_inlineCount.FontWeight=FontWeights.SemiBold;_inlineCount.Foreground=SachUi.Navy;}
            listToolbarContent.Children.Add(_inlineCount);listToolbar.Child=listToolbarContent;listGrid.Children.Add(listToolbar);

            var dataArea=new Grid();dataArea.Children.Add(_grid);
            _emptyState=new StackPanel{Visibility=Visibility.Collapsed,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,IsHitTestVisible=false};
            _emptyState.Children.Add(new TextBlock{Text="Không tìm thấy vị trí",FontSize=16,FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center});
            _emptyState.Children.Add(new TextBlock{Text="Thử bộ lọc khác hoặc bấm Xóa bộ lọc.",Foreground=ResourceBrush("BrushMuted",SachUi.Muted),Margin=new Thickness(0,7,0,0)});
            dataArea.Children.Add(_emptyState);Grid.SetRow(dataArea,1);listGrid.Children.Add(dataArea);listBorder.Child=listGrid;
            var master=new Grid();master.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(3,GridUnitType.Star)});master.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(14)});master.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)});master.Children.Add(listBorder);
            _detailBody=new StackPanel();
            _detailTitle=new TextBlock{FontSize=17,FontWeight=FontWeights.SemiBold,
                Foreground=ResourceBrush("BrushText",SachUi.Navy),TextWrapping=TextWrapping.Wrap,
                Margin=new Thickness(0,6,0,0)};
            // Header and actions are outside the scrolling body. Short details require no scrolling;
            // long descriptions and small windows can still scroll without clipping action buttons.
            var detailLayout=new Grid();
            detailLayout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            detailLayout.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            detailLayout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var detailHeader=new StackPanel{Margin=new Thickness(0,0,0,14)};
            detailHeader.Children.Add(new TextBlock{Text="THÔNG TIN VỊ TRÍ",FontSize=12.5,
                FontWeight=FontWeights.Bold,Foreground=ResourceBrush("BrushMuted",SachUi.Muted)});
            detailHeader.Children.Add(_detailTitle);
            detailLayout.Children.Add(detailHeader);
            _detailScroll=new ScrollViewer{Content=_detailBody,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            Grid.SetRow(_detailScroll,1);detailLayout.Children.Add(_detailScroll);
            var editDetail=CatalogButton("Chỉnh sửa vị trí",true,142);
            editDetail.Margin=new Thickness(0,0,8,4);
            editDetail.Click+=(s,e)=>{if(_selectedPosition!=null)EditPosition(SachUi.Int(_selectedPosition,"ViTriSachId"));};
            _editPositionButton=editDetail;
            var toggleDetail=CatalogButton("Đổi trạng thái",false,112);
            toggleDetail.Margin=new Thickness(0,0,0,4);
            toggleDetail.Click+=(s,e)=>{if(_selectedPosition!=null)ChangeStatus(SachUi.Int(_selectedPosition,"ViTriSachId"),!Convert.ToBoolean(_selectedPosition["TrangThai"]));};
            _togglePositionButton=toggleDetail;
            var actions=new WrapPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,
                Margin=new Thickness(0,12,0,0)};
            actions.Children.Add(editDetail);actions.Children.Add(toggleDetail);
            Grid.SetRow(actions,2);detailLayout.Children.Add(actions);
            _detailPanel=new Border{BorderBrush=new SolidColorBrush(Color.FromRgb(234,236,240)),
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),
                Background=new SolidColorBrush(Color.FromRgb(252,252,253)),Padding=new Thickness(20),Child=detailLayout};
            Grid.SetColumn(_detailPanel,2);master.Children.Add(_detailPanel);
            Grid.SetRow(master,2);root.Children.Add(master);

            _statusText=new TextBlock{Foreground=ResourceBrush("BrushMuted",SachUi.Muted),Margin=new Thickness(4,10,0,0)};Grid.SetRow(_statusText,3);root.Children.Add(_statusText);
            Content=root;
        }

        private async void Reload(bool resetPage=false)
        {
            int generation=++_loadGeneration;
            int? previousSelection = _grid.SelectedItem is DataRowView ?
                (int?)SachUi.Int((DataRowView)_grid.SelectedItem, "ViTriSachId") : null;
            try
            {
                int? floor=_floor.SelectedIndex<=0?(int?)null:Convert.ToInt32(_floor.SelectedValue);int statusValue=_status.SelectedIndex<0?-1:Convert.ToInt32(_status.SelectedValue);int? status=statusValue<0?(int?)null:statusValue;
                var t=await _vm.LayViTriSachDanhSachAsync(_search.Text,floor,status);if(generation!=_loadGeneration)return;
                t.Columns.Add("TangText",typeof(string));t.Columns.Add("KhuVucText",typeof(string));t.Columns.Add("DayText",typeof(string));t.Columns.Add("KeText",typeof(string));t.Columns.Add("NganText",typeof(string));t.Columns.Add("ChoMuonVeText",typeof(string));t.Columns.Add("TrangThaiText",typeof(string));
                foreach(DataRow r in t.Rows)
                {
                    r["TangText"]=r["TangSo"]==DBNull.Value?(string.IsNullOrWhiteSpace(SachUi.Str(r,"TangLegacy"))?"—":SachUi.Str(r,"TangLegacy")):Convert.ToString(r["TangSo"]);
                    r["KhuVucText"]=string.IsNullOrWhiteSpace(SachUi.Str(r,"KhuVuc"))?"—":ViTriSachDisplay.TenKhuVuc(SachUi.Str(r,"KhuVuc"),SachUi.Str(r,"TenViTri"));r["DayText"]=r["DayKe"]==DBNull.Value?"—":Convert.ToInt32(r["DayKe"]).ToString("00");r["KeText"]=r["SoKe"]==DBNull.Value?"—":Convert.ToInt32(r["SoKe"]).ToString("00");r["NganText"]=r["SoNgan"]==DBNull.Value?"—":Convert.ToInt32(r["SoNgan"]).ToString("00");
                    r["ChoMuonVeText"]=Convert.ToBoolean(r["ChoMuonVe"])?"Có":"Không";r["TrangThaiText"]=Convert.ToBoolean(r["TrangThai"])?"Đang sử dụng":"Ngừng sử dụng";
                }
                var visible=t.DefaultView;
                int loanMode=_loanFilter.SelectedIndex<0?-1:Convert.ToInt32(_loanFilter.SelectedValue);
                visible.RowFilter=loanMode<0?string.Empty:"[ChoMuonVe] = "+(loanMode==1?"true":"false");
                SachUi.SetItems(_grid,visible);_emptyState.Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
                _inlineCount.Text=visible.Count+" vị trí";_statusText.Text="Hiển thị "+visible.Count+" kết quả.";
                if (visible.Count > 0)
                {
                    DataRowView matching = null;
                    if (previousSelection.HasValue)
                        matching = visible.Cast<DataRowView>().FirstOrDefault(x => SachUi.Int(x, "ViTriSachId") == previousSelection.Value);
                    _grid.SelectedItem = matching ?? visible[0];
                    ShowPositionDetail();
                }
                else { _grid.SelectedItem = null; ShowPositionDetail(); }
                ModuleCacheState.Consume("KeSach");
            }
            catch(Exception ex){Trace.TraceError(ex.ToString());_statusText.Text="Không thể tải danh sách kệ sách. Vui lòng kiểm tra kết nối và thử lại.";}
        }
        private void OpenActions(Button button,object value)
        {
            var row=value as DataRowView;if(row==null)return;int id=SachUi.Int(row,"ViTriSachId");bool active=Convert.ToBoolean(row["TrangThai"]);bool standard=Convert.ToBoolean(row["DaChuanHoa"]);
            var menu=SachUi.NewMenu();SachUi.AddMenu(menu,standard?"Sửa vị trí":"Chuẩn hóa vị trí",()=>EditPosition(id));menu.Items.Add(new Separator());SachUi.AddMenu(menu,active?"Ngừng sử dụng":"Kích hoạt lại",()=>ChangeStatus(id,!active),active);SachUi.OpenMenu(button,menu);
        }
        private void ShowPositionDetail()
        {
            _selectedPosition=_grid.SelectedItem as DataRowView;
            if(_detailBody==null||_detailPanel==null)return;
            _detailBody.Children.Clear();
            if(_detailScroll!=null)_detailScroll.ScrollToTop();
            if(_editPositionButton!=null)_editPositionButton.IsEnabled=_selectedPosition!=null;
            if(_togglePositionButton!=null)_togglePositionButton.IsEnabled=_selectedPosition!=null;
            if(_selectedPosition==null)
            {
                _detailTitle.Text="Chọn một vị trí để xem chi tiết";
                _detailTitle.ToolTip=null;
                _detailPanel.Opacity=0.75;
                return;
            }
            _detailPanel.Opacity=1;
            _detailTitle.Text="Tầng "+SachUi.Str(_selectedPosition,"TangText")+" · "+
                ViTriSachDisplay.TenKhuVucDayDu(SachUi.Str(_selectedPosition,"KhuVuc"));
            _detailTitle.ToolTip=_detailTitle.Text;

            var info=new Grid();
            info.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            info.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            for(int i=0;i<3;i++)info.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            AddPositionDetailCell(info,0,0,"Dãy",SachUi.Str(_selectedPosition,"DayText"));
            AddPositionDetailCell(info,0,1,"Kệ",SachUi.Str(_selectedPosition,"KeText"));
            AddPositionDetailCell(info,1,0,"Ngăn",SachUi.Str(_selectedPosition,"NganText"));
            AddPositionDetailCell(info,1,1,"Số bản sách",SachUi.Str(_selectedPosition,"SoBanSach"));
            AddPositionDetailCell(info,2,0,"Cho mượn về",SachUi.Str(_selectedPosition,"ChoMuonVeText"));
            AddPositionDetailCell(info,2,1,"Trạng thái",SachUi.Str(_selectedPosition,"TrangThaiText"));
            _detailBody.Children.Add(info);
            if(_selectedPosition.Row.Table.Columns.Contains("MoTa"))
            {
                var description=PositionDetailField("Mô tả",SachUi.Str(_selectedPosition,"MoTa"));
                description.Margin=new Thickness(0,4,0,0);
                _detailBody.Children.Add(description);
            }
        }
        private FrameworkElement PositionDetailField(string label,string value)
        {
            var item=new StackPanel{Margin=new Thickness(0,0,0,10)};
            item.Children.Add(new TextBlock{Text=label,FontSize=12,
                Foreground=ResourceBrush("BrushMuted",SachUi.Muted)});
            var full=string.IsNullOrWhiteSpace(value)?"—":value;
            item.Children.Add(new TextBlock{Text=full,TextWrapping=TextWrapping.Wrap,
                FontSize=14,Foreground=ResourceBrush("BrushText",SachUi.Navy),
                Margin=new Thickness(0,3,0,0),ToolTip=full});
            return item;
        }
        private void AddPositionDetailCell(Grid grid,int row,int column,string label,string value)
        {
            var item=PositionDetailField(label,value);
            item.Margin=new Thickness(column==0?0:10,0,column==0?10:0,8);
            Grid.SetRow(item,row);Grid.SetColumn(item,column);
            grid.Children.Add(item);
        }
        private void EditPosition(int? id)
        {
            var model=id.HasValue?_vm.LayViTriSach(id.Value):new ViTriSachEditModel();if(id.HasValue&&model==null){MessageBox.Show("Không tìm thấy vị trí.","Kệ sách",MessageBoxButton.OK,MessageBoxImage.Warning);return;}
            var w=new ViTriSachEditWindow(model){Owner=Window.GetWindow(this)};if(w.ShowDialog()!=true)return;var result=_vm.LuuViTriSach(w.Model);MessageBox.Show(result.Message,"Kệ sách",MessageBoxButton.OK,result.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(result.Success)Reload(false);
        }
        private void ChangeStatus(int id,bool active)
        {
            var result=_vm.DoiTrangThaiViTriSach(id,active);MessageBox.Show(result.Message,"Kệ sách",MessageBoxButton.OK,result.Success?MessageBoxImage.Information:MessageBoxImage.Warning);if(result.Success)Reload(false);
        }
        private static Button CatalogButton(string text,bool primary,double minWidth)
        {
            var b=new Button{Content=text,Height=40,MinWidth=minWidth,FontWeight=FontWeights.SemiBold,Cursor=Cursors.Hand};var style=Application.Current==null?null:Application.Current.TryFindResource(primary?"PrimaryButton":"SecondaryButton") as Style;if(style!=null)b.Style=style;return b;
        }
        private static Brush ResourceBrush(string key,Brush fallback){return Application.Current==null?fallback:(Application.Current.TryFindResource(key) as Brush??fallback);}
        private static FontFamily ResourceFont(string key,FontFamily fallback){return Application.Current==null?fallback:(Application.Current.TryFindResource(key) as FontFamily??fallback);}
    }
}
