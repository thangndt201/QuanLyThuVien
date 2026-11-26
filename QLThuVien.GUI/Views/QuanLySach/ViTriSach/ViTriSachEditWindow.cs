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
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class ViTriSachEditWindow : Window
    {
        private readonly ViTriSachEditModel _source;
        private sealed class AreaDisplay
        {
            public string Code { get; set; }
            public string Name { get; set; }
        }
        private readonly ComboBox _area,_floor,_row,_shelf,_compartment;
        private readonly TextBox _note;
        private readonly CheckBox _loanable;
        private readonly List<string> _areas;
        public ViTriSachEditModel Model{get;private set;}
        private bool _saved;

        public ViTriSachEditWindow(ViTriSachEditModel source)
        {
            _source=source??new ViTriSachEditModel();
            Title=_source.Id.HasValue?(_source.DaChuanHoa?"Sửa vị trí sách":"Chuẩn hóa vị trí cũ"):"Thêm vị trí sách";
            Width=760;MinWidth=680;MinHeight=520;ResizeMode=ResizeMode.CanResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=SachUi.Bg;
            MaxHeight=Math.Max(540,SystemParameters.WorkArea.Height-40);
            Height=Math.Min(670,Math.Max(540,SystemParameters.WorkArea.Height-80));

            var root=new Grid{Margin=new Thickness(22)};
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});

            var header=SachUi.Header(Title,"Chọn khu vực và vị trí vật lý của bản sách trong thư viện.");
            Grid.SetRow(header,0);root.Children.Add(header);

            _areas=(new QuanLySachViewModel().LayKhuVucDaChuanHoa()??new List<string>())
                .Where(x=>!string.IsNullOrWhiteSpace(x)).Select(QuanLySachViewModel.ChuanHoaKhuVuc)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToList();
            if(!string.IsNullOrWhiteSpace(_source.KhuVuc)&&!_areas.Any(x=>string.Equals(x,_source.KhuVuc,StringComparison.OrdinalIgnoreCase)))_areas.Add(QuanLySachViewModel.ChuanHoaKhuVuc(_source.KhuVuc));
            _areas.Sort(StringComparer.CurrentCultureIgnoreCase);
            _area=BuildAreaCombo();ApplyAreaItems(string.IsNullOrWhiteSpace(_source.KhuVuc)?null:_source.KhuVuc);
            _floor=NumberCombo(1,20,_source.Tang);_row=NumberCombo(1,99,_source.DayKe);_shelf=NumberCombo(1,99,_source.SoKe);_compartment=NumberCombo(1,99,_source.SoNgan);
            _loanable=new CheckBox{Content="Cho phép mượn về",IsChecked=_source.Id.HasValue?_source.ChoMuonVe:true,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,7,0,0)};
            _note=SachUi.TextBox(_source.MoTa);_note.Height=96;_note.MinHeight=88;_note.AcceptsReturn=true;_note.TextWrapping=TextWrapping.Wrap;_note.VerticalContentAlignment=VerticalAlignment.Top;

            var content=new StackPanel{Margin=new Thickness(0,14,0,0)};
            if(_source.Id.HasValue&&!_source.DaChuanHoa)
            {
                var legacy=new Border{Background=new SolidColorBrush(Color.FromRgb(255,250,235)),BorderBrush=new SolidColorBrush(Color.FromRgb(254,223,137)),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(12),Margin=new Thickness(0,0,0,12)};
                legacy.Child=new TextBlock{Text="Dữ liệu cũ: "+(_source.TenViTriLegacy??_source.MaViTri)+" · "+(_source.TangLegacy??"?")+" · "+(_source.KeLegacy??"?")+". Hãy nhập lại vị trí vật lý chính xác.",TextWrapping=TextWrapping.Wrap,Foreground=new SolidColorBrush(Color.FromRgb(181,71,8))};content.Children.Add(legacy);
            }

            var form=new Grid{Margin=new Thickness(2,2,2,0)};
            for(int i=0;i<4;i++)form.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            form.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            form.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});

            var areaPanel=new Grid();
            areaPanel.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            areaPanel.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            areaPanel.Children.Add(_area);
            var newArea=SachUi.Button("+ Khu vực mới");newArea.MinWidth=122;newArea.Height=43;newArea.Margin=new Thickness(10,0,0,0);newArea.Click+=(s,e)=>ThemKhuVucMoi();Grid.SetColumn(newArea,1);areaPanel.Children.Add(newArea);

            Add(form,0,0,"Khu vực *",areaPanel);Add(form,0,1,"Tầng *",_floor);
            Add(form,1,0,"Dãy *",_row);Add(form,1,1,"Kệ *",_shelf);
            Add(form,2,0,"Ngăn *",_compartment);
            var loanPanel=new StackPanel{Margin=new Thickness(10,0,10,14),VerticalAlignment=VerticalAlignment.Center};loanPanel.Children.Add(SachUi.Label("Lưu thông"));loanPanel.Children.Add(_loanable);Grid.SetRow(loanPanel,2);Grid.SetColumn(loanPanel,1);form.Children.Add(loanPanel);
            Add(form,3,0,"Mô tả",_note,2);
            content.Children.Add(SachUi.Card(form));

            var scroll=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Padding=new Thickness(0,0,4,0)};Grid.SetRow(scroll,1);root.Children.Add(scroll);

            var footerBorder=new Border{BorderBrush=SachUi.BorderBrush,BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(0,14,0,0),Margin=new Thickness(0,10,0,0)};
            var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            var cancel=SachUi.Button("Hủy");cancel.Click+=(s,e)=>DialogResult=false;var save=SachUi.Button("Lưu vị trí",true);save.Click+=Save_Click;footer.Children.Add(cancel);footer.Children.Add(save);footerBorder.Child=footer;Grid.SetRow(footerBorder,2);root.Children.Add(footerBorder);
            Content=root;
            Closing += (sender, args) =>
            {
                if (_saved || !HasUnsavedChanges()) return;
                if (MessageBox.Show(this, "Bạn đã thay đổi thông tin vị trí nhưng chưa lưu. Bạn muốn hủy các thay đổi?",
                    "Bỏ thay đổi?", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                    args.Cancel = true;
            };
        }

        private bool HasUnsavedChanges()
        {
            if (_source == null) return false;
            string startingArea = _source.Id.HasValue ? (_source.KhuVuc ?? "") :
                (_areas.Count > 0 ? _areas[0] : "");
            return !string.Equals(Convert.ToString(_area.SelectedValue) ?? "", startingArea, StringComparison.OrdinalIgnoreCase) ||
                Selected(_floor) != _source.Tang || Selected(_row) != _source.DayKe ||
                Selected(_shelf) != _source.SoKe || Selected(_compartment) != _source.SoNgan ||
                !string.Equals(_note.Text ?? "", _source.MoTa ?? "", StringComparison.Ordinal) ||
                (_loanable.IsChecked == true) != (_source.Id.HasValue ? _source.ChoMuonVe : true);
        }

        private void ThemKhuVucMoi()
        {
            var w=new Window
            {
                Title = "Khu vực mới",
                Width = 520, MinWidth = 500, MinHeight = 280,
                MaxHeight = Math.Max(280, SystemParameters.WorkArea.Height - 32),
                SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this, Background = SachUi.Bg
            };
            var root=new Grid();
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
            root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});

            var header=new Border{Background=new SolidColorBrush(Color.FromRgb(31,59,112)),Padding=new Thickness(24,18,24,18)};
            header.Child=new StackPanel{Children={new TextBlock{Text="KHU VỰC MỚI",FontSize=18,FontWeight=FontWeights.Bold,Foreground=Brushes.White},new TextBlock{Text="Thêm tên khu vực để dùng cho vị trí đang tạo.",FontSize=12,Foreground=new SolidColorBrush(Color.FromRgb(219,234,254)),Margin=new Thickness(0,4,0,0)}}};
            Grid.SetRow(header,0);root.Children.Add(header);

            var body=new StackPanel{Margin=new Thickness(24,22,24,16)};
            body.Children.Add(SachUi.Label("Tên khu vực *"));
            var box=SachUi.TextBox();box.Height=42;box.MaxLength=60;body.Children.Add(box);
            var hint = SachUi.MutedText("Tên sẽ được Trim và chuẩn hóa khoảng trắng; không tạo trùng khác hoa/thường.");
            hint.Margin = new Thickness(0, 6, 0, 0);
            body.Children.Add(hint);
            var scroll = new ScrollViewer
            {
                Content = body,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);

            var footer=new Border{Background=Brushes.White,BorderBrush=SachUi.BorderBrush,BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(20,14,20,14)};
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
            var cancel=SachUi.Button("Hủy");cancel.IsCancel=true;
            var ok=SachUi.Button("Thêm khu vực",true);ok.IsDefault=true;
            cancel.Click+=(s,e)=>w.DialogResult=false;
            Action submit=()=>
            {
                string value=QuanLySachViewModel.ChuanHoaKhuVuc(box.Text);
                if(string.IsNullOrWhiteSpace(value)){MessageBox.Show("Vui lòng nhập tên khu vực.","Khu vực",MessageBoxButton.OK,MessageBoxImage.Warning);box.Focus();return;}
                if(value.Length>60){MessageBox.Show("Tên khu vực không được vượt quá 60 ký tự.","Khu vực",MessageBoxButton.OK,MessageBoxImage.Warning);box.Focus();return;}
                var existing=_areas.FirstOrDefault(x=>
                    string.Equals(QuanLySachViewModel.ChuanHoaKhuVuc(x),value,StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(QuanLySachViewModel.ChuanHoaKhuVuc(ViTriSachDisplay.TenKhuVuc(x)),value,StringComparison.CurrentCultureIgnoreCase));
                if(existing!=null)
                {
                    ApplyAreaItems(existing);
                    MessageBox.Show("Khu vực này đã tồn tại. Hệ thống đã chọn khu vực hiện có.","Khu vực",MessageBoxButton.OK,MessageBoxImage.Information);
                    w.DialogResult=true;return;
                }
                _areas.Add(value);_areas.Sort(StringComparer.CurrentCultureIgnoreCase);ApplyAreaItems(value);w.DialogResult=true;
            };
            ok.Click+=(s,e)=>submit();
            box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){submit();e.Handled=true;}};
            actions.Children.Add(cancel);actions.Children.Add(ok);footer.Child=actions;Grid.SetRow(footer,2);root.Children.Add(footer);
            w.Content=root;w.Loaded+=(s,e)=>box.Focus();w.ShowDialog();
        }

        private ComboBox BuildAreaCombo()
        {
            var combo = new ComboBox
            {
                Height = 43, MaxDropDownHeight = 240, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center,
                SelectedValuePath = nameof(AreaDisplay.Code)
            };
            var style=Application.Current==null?null:Application.Current.TryFindResource("FilterComboBoxStyle") as Style;if(style!=null)combo.Style=style;

            var label = new FrameworkElementFactory(typeof(TextBlock));
            label.SetBinding(TextBlock.TextProperty, new Binding(nameof(AreaDisplay.Name)));
            label.SetBinding(ToolTipProperty, new Binding(nameof(AreaDisplay.Name)));
            label.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            combo.ItemTemplate = new DataTemplate { VisualTree = label };
            combo.SetBinding(ToolTipProperty, new Binding("SelectedItem.Name") { Source = combo });
            TextSearch.SetTextPath(combo, nameof(AreaDisplay.Name));
            var itemStyle=new Style(typeof(ComboBoxItem));
            itemStyle.Setters.Add(new Setter(Control.MinHeightProperty,38d));
            itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,8,10,8)));
            itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,new SolidColorBrush(Color.FromRgb(52,64,84))));
            itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
            var hover=new Trigger{Property=ComboBoxItem.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Control.BackgroundProperty,new SolidColorBrush(Color.FromRgb(242,244,247))));itemStyle.Triggers.Add(hover);
            var selected=new Trigger{Property=ComboBoxItem.IsSelectedProperty,Value=true};selected.Setters.Add(new Setter(Control.BackgroundProperty,new SolidColorBrush(Color.FromRgb(238,244,255))));selected.Setters.Add(new Setter(Control.ForegroundProperty,SachUi.Navy));itemStyle.Triggers.Add(selected);
            combo.ItemContainerStyle=itemStyle;
            return combo;
        }

        private void ApplyAreaItems(string selected)
        {
            _area.ItemsSource=null;
            if(_areas.Count==0)
            {
                _area.ItemsSource=new[]{new AreaDisplay { Name = "Chưa có khu vực" }};_area.SelectedIndex=0;_area.IsEnabled=false;return;
            }
            _area.IsEnabled=true;
            _area.ItemsSource=_areas.Select(x=>new AreaDisplay{Code=x,Name=ViTriSachDisplay.TenKhuVuc(x)}).ToList();
            if(!string.IsNullOrWhiteSpace(selected))_area.SelectedValue=_areas.FirstOrDefault(x=>string.Equals(x,selected,StringComparison.OrdinalIgnoreCase));
            if(_area.SelectedItem==null)_area.SelectedIndex=0;
        }

        private static ComboBox NumberCombo(int min,int max,int? selected)
        {
            var c=SachUi.Combo();
            c.Height=43;c.MaxDropDownHeight=240;c.VerticalContentAlignment=VerticalAlignment.Center;
            var list=new List<LookupItem>();
            for(int i=min;i<=max;i++)list.Add(new LookupItem{Id=i,Text=i.ToString("00")});
            c.ItemsSource=list;if(selected.HasValue)c.SelectedValue=selected.Value;return c;
        }
        private int? Selected(ComboBox c){return c.SelectedValue==null?(int?)null:Convert.ToInt32(c.SelectedValue);}

        private void Save_Click(object sender,RoutedEventArgs e)
        {
            string selectedArea=Convert.ToString(_area.SelectedValue);
            var candidate=new ViTriSachEditModel{OriginalSnapshot=_source.OriginalSnapshot,Id=_source.Id,KhuVuc=selectedArea,Tang=Selected(_floor),DayKe=Selected(_row),SoKe=Selected(_shelf),SoNgan=Selected(_compartment),MoTa=_note.Text,ChoMuonVe=_loanable.IsChecked==true,TrangThai=_source.Id.HasValue?_source.TrangThai:true,SoBanSach=_source.SoBanSach};
            if(_areas.Count==0||!_areas.Any(x=>string.Equals(x,selectedArea,StringComparison.OrdinalIgnoreCase))||string.IsNullOrWhiteSpace(candidate.KhuVuc)||!candidate.Tang.HasValue||!candidate.DayKe.HasValue||!candidate.SoKe.HasValue||!candidate.SoNgan.HasValue)
            {MessageBox.Show("Vui lòng chọn đầy đủ Khu vực, Tầng, Dãy, Kệ và Ngăn.","Vị trí sách",MessageBoxButton.OK,MessageBoxImage.Warning);return;}
            bool changed=_source.Id.HasValue&&(!_source.DaChuanHoa||!string.Equals((_source.KhuVuc??"").Trim(),(candidate.KhuVuc??"").Trim(),StringComparison.OrdinalIgnoreCase)||_source.Tang!=candidate.Tang||_source.DayKe!=candidate.DayKe||_source.SoKe!=candidate.SoKe||_source.SoNgan!=candidate.SoNgan);
            if(changed&&_source.SoBanSach>0&&MessageBox.Show("Vị trí này hiện được "+_source.SoBanSach+" bản sách sử dụng.\nThay đổi địa chỉ vị trí sẽ ảnh hưởng thông tin vị trí của các bản sách này.\nBạn có muốn tiếp tục?","Xác nhận thay đổi vị trí",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
            Model=candidate;_saved=true;DialogResult=true;
        }

        private static void Add(Grid g,int r,int c,string label,UIElement element,int span=1)
        {
            var p=new StackPanel{Margin=new Thickness(c==0?0:10,0,10,12)};p.Children.Add(SachUi.Label(label));p.Children.Add(element);
            Grid.SetRow(p,r);Grid.SetColumn(p,c);if(span>1)Grid.SetColumnSpan(p,span);g.Children.Add(p);
        }
    }
}
