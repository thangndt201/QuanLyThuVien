using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using QLThuVien.ET.DungChung;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public interface ISachRefresh { void RefreshData(); }

    internal static partial class SachUi
    {
        public static void ReturnTo(UserControl back, Action<UserControl> show)
        {
            string key = back is DauSachListView ? "DauSach"
                : back is BanSachListView ? "BanSach"
                : back is NhapSachListView ? "NhapSach"
                : back is DanhMucView || back is DanhMucTabView ? "DanhMuc"
                : back is TraCuuSachView ? "TraCuuSach" : null;
            if (!string.IsNullOrWhiteSpace(key) && ModuleCacheState.IsDirty(key))
            {
                var refresh = back as ISachRefresh;
                if (refresh != null) refresh.RefreshData();
            }
            show(back);
        }
        public static Button BackButton(Action back)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(new TextBlock { Text = "\uE72B", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0,0,7,0) });
            content.Children.Add(new TextBlock { Text = "Quay lại", VerticalAlignment = VerticalAlignment.Center });
            var button = new Button { Content = content, HorizontalAlignment = HorizontalAlignment.Left };
            var style = Application.Current == null ? null : Application.Current.TryFindResource("BackNavigationButtonStyle") as Style;
            if (style != null) button.Style = style;
            button.Click += (s,e) => back();
            return button;
        }
        public static StackPanel DetailHeader(string title, string breadcrumb, string subtitle, Action back, params Button[] actions)
        {
            return DetailUi.Header(title, "Quản lý sách > " + breadcrumb, subtitle, back, actions);
        }
        public static ScrollViewer DetailRoot(StackPanel body)
        { return new ScrollViewer { Background = Bg, Padding = new Thickness(24), VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = body }; }
        public static void SetItems(DataGrid grid, DataView view)
        {
            var sort = (grid.ItemsSource as DataView)?.Sort;
            if (!string.IsNullOrWhiteSpace(sort)) try { view.Sort = sort; } catch (EvaluateException) { }
            grid.ItemsSource = view;
        }
        public static void MenuColumn(DataGrid grid, Action<Button, object> open)
        {
            var column = new DataGridTemplateColumn { Header = "Thao tác", Width = 82, MinWidth = 78, CanUserResize = false, CanUserSort = false };
            var headerStyle = Application.Current == null ? null : Application.Current.TryFindResource("DataGridActionHeaderStyle") as Style;
            if (headerStyle != null) column.HeaderStyle = headerStyle;
            var factory = new FrameworkElementFactory(typeof(Button));
            factory.SetValue(System.Windows.Controls.Button.ContentProperty, string.Empty);
            factory.SetValue(System.Windows.Controls.Button.WidthProperty, 34d);
            factory.SetValue(System.Windows.Controls.Button.HeightProperty, 34d);
            factory.SetValue(System.Windows.Controls.Button.MinWidthProperty, 0d);
            factory.SetValue(System.Windows.Controls.Button.MarginProperty, new Thickness(0));
            factory.SetValue(System.Windows.Controls.Button.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            factory.SetValue(System.Windows.Controls.Button.VerticalAlignmentProperty, VerticalAlignment.Center);
            factory.SetValue(System.Windows.Controls.Button.ToolTipProperty, "Thao tác");
            var actionStyle = Application.Current == null ? null : Application.Current.TryFindResource("DataGridActionButtonStyle") as Style;
            if (actionStyle != null) factory.SetValue(FrameworkElement.StyleProperty, actionStyle);
            else
            {
                factory.SetValue(System.Windows.Controls.Button.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets"));
                factory.SetValue(System.Windows.Controls.Button.FontSizeProperty, 16d);
                factory.SetValue(System.Windows.Controls.Button.BackgroundProperty, Brushes.Transparent);
                factory.SetValue(System.Windows.Controls.Button.BorderThicknessProperty, new Thickness(0));
            }
            factory.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((s,e) => {
                e.Handled = true; var button = (Button)s;
                try { open(button, button.DataContext); }
                catch (Exception ex) { System.Diagnostics.Trace.TraceError(ex.ToString()); MessageBox.Show("Không thể tải thao tác. Vui lòng thử lại.", "Quản lý sách"); }
            }));
            column.CellTemplate = new DataTemplate { VisualTree = factory }; grid.Columns.Add(column);
        }
        public static ContextMenu NewMenu()
        {
            var menu = new ContextMenu { Background = Brushes.White, BorderBrush = BorderBrush, BorderThickness = new Thickness(1), Padding = new Thickness(5) };
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(System.Windows.Controls.Border.BackgroundProperty, Brushes.White);
            border.SetValue(System.Windows.Controls.Border.BorderBrushProperty, BorderBrush);
            border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new Thickness(1));
            border.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(System.Windows.Controls.Border.PaddingProperty, new Thickness(5));
            border.SetValue(UIElement.EffectProperty, new DropShadowEffect { BlurRadius = 12, ShadowDepth = 2, Opacity = .15 });
            border.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
            menu.Template = new ControlTemplate(typeof(ContextMenu)) { VisualTree = border };
            var style = new Style(typeof(MenuItem));
            style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12,9,12,9)));
            style.Setters.Add(new Setter(Control.FontSizeProperty, 13d));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Navy));
            var itemBorder = new FrameworkElementFactory(typeof(Border), "ItemBorder");
            itemBorder.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(5));
            itemBorder.SetValue(System.Windows.Controls.Border.BackgroundProperty, Brushes.Transparent);
            itemBorder.SetBinding(System.Windows.Controls.Border.PaddingProperty, new Binding("Padding") { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent) });
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.ContentSourceProperty, "Header");
            itemBorder.AppendChild(presenter);
            var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = itemBorder };
            var hover = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
            hover.Setters.Add(new Setter(System.Windows.Controls.Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(235,243,255)), "ItemBorder"));
            template.Triggers.Add(hover);
            var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, .45)); template.Triggers.Add(disabled);
            style.Setters.Add(new Setter(Control.TemplateProperty, template)); menu.Resources.Add(typeof(MenuItem), style);
            return menu;
        }
        public static void AddMenu(ContextMenu menu, string text, Action action, bool danger = false, OperationResult allowed = null)
        {
            var item = new MenuItem { Header = text, IsEnabled = allowed == null || allowed.Success };
            if (danger) item.Foreground = Brushes.Firebrick;
            if (allowed != null && !allowed.Success) { item.ToolTip = allowed.Message; ToolTipService.SetShowOnDisabled(item, true); }
            item.Click += (s,e) => action(); menu.Items.Add(item);
        }
        public static void OpenMenu(Button target, ContextMenu menu)
        { target.ContextMenu = menu; menu.PlacementTarget = target; menu.Placement = PlacementMode.Bottom; menu.IsOpen = true; }
        public static Window ConfirmationWindow(FrameworkElement owner, string title, string message, string accept, bool danger = false)
        {
            var window = new Window { Title = title, Width = 480, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window.GetWindow(owner), Background = Bg };
            PopupSizing.Apply(window, PopupSizeGroup.Small, 480);
            var content = new StackPanel { Margin = new Thickness(24) };
            content.Children.Add(Label(title,18)); var text = MutedText(message); text.FontSize = 14; text.Margin = new Thickness(0,8,0,22); content.Children.Add(text);
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = Button("Hủy"); cancel.IsCancel = true; cancel.IsDefault = true; cancel.Click += (s,e) => window.DialogResult = false;
            var ok = Button(accept, true);
            if (danger) { ok.Background = Brushes.Firebrick; ok.BorderBrush = Brushes.Firebrick; }
            ok.Click += (s,e) => window.DialogResult = true; buttons.Children.Add(cancel); buttons.Children.Add(ok);
            content.Children.Add(buttons); window.Content = content; window.Loaded += (s,e) => cancel.Focus();
            return window;
        }
        public static bool Confirm(FrameworkElement owner, string title, string message, string accept, bool danger = false)
        { return ConfirmationWindow(owner,title,message,accept,danger).ShowDialog()==true; }

        public static bool PromptNote(FrameworkElement owner, string title, string description, string label, bool required, string accept, out string value, bool danger = false)
        {
            value = string.Empty;
            string captured = string.Empty;
            var window = new Window { Title = title, Width = 540, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window.GetWindow(owner), Background = Bg };
            PopupSizing.Apply(window, PopupSizeGroup.Standard, 620);
            var content = new StackPanel { Margin = new Thickness(24) };
            content.Children.Add(Label(title,18));
            if (!string.IsNullOrWhiteSpace(description))
            {
                var info = MutedText(description); info.FontSize = 13.5; info.Margin = new Thickness(0,8,0,18); content.Children.Add(info);
            }
            content.Children.Add(Label(label));
            var input = TextBox(); input.AcceptsReturn = true; input.TextWrapping = TextWrapping.Wrap; input.Height = 105; input.MaxLength = 500;
            content.Children.Add(input);
            var validation = new TextBlock { Foreground = Brushes.Firebrick, Margin = new Thickness(0,6,0,0), Visibility = Visibility.Collapsed };
            content.Children.Add(validation);
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,20,0,0) };
            var cancel = Button("Hủy thao tác"); cancel.IsCancel = true; cancel.Click += (s,e) => window.DialogResult = false;
            var ok = Button(accept,true); if (danger) { ok.Background = Brushes.Firebrick; ok.BorderBrush = Brushes.Firebrick; }
            ok.Click += (s,e) =>
            {
                var text = (input.Text ?? string.Empty).Trim();
                if (required && text.Length == 0)
                { validation.Text = "Vui lòng nhập lý do."; validation.Visibility = Visibility.Visible; input.Focus(); return; }
                captured = text; window.DialogResult = true;
            };
            buttons.Children.Add(cancel); buttons.Children.Add(ok); content.Children.Add(buttons); window.Content = content; window.Loaded += (s,e) => input.Focus();
            bool accepted = window.ShowDialog() == true;
            if (accepted) value = captured;
            return accepted;
        }
        public static void ChangeState(FrameworkElement owner, QuanLySachViewModel vm, string table, int id, string name, bool active, Action refresh)
        {
            string verb = active ? "Kích hoạt lại" : "Ngừng sử dụng";
            string message = "Bạn có chắc muốn " + verb.ToLowerInvariant() + " “" + name + "”?" + Environment.NewLine + Environment.NewLine +
                (active ? "Dữ liệu có thể được sử dụng trở lại trong nghiệp vụ mới." :
                "Dữ liệu sẽ không được sử dụng trong các nghiệp vụ mới; lịch sử vẫn được giữ lại.");
            if (!Confirm(owner, verb, message, "Xác nhận")) return;
            var result = vm.SetActive(table,id,active); MessageBox.Show(result.Message,"Quản lý sách");
            if (result.Success) refresh();
        }
        public static void DeleteRecord(FrameworkElement owner, QuanLySachViewModel vm, string table, int id, string name, bool active, Action refresh)
        {
            if (!Confirm(owner, "Xác nhận xóa", "Bạn có chắc muốn xóa “" + name + "”?" + Environment.NewLine + Environment.NewLine + "Dữ liệu sau khi xóa không thể khôi phục.", "Xóa", true)) return;
            var result = vm.Delete(table,id);
            if (result.Success) { refresh(); MessageBox.Show(result.Message,"Quản lý sách"); return; }
            if (result.Code == "IN_USE" && active && table != "PhieuNhapSach" && vm.CanSetActive(table,id,false).Success)
            {
                if (Confirm(owner,"Không thể xóa",result.Message,"Ngừng sử dụng"))
                { var changed = vm.SetActive(table,id,false); MessageBox.Show(changed.Message,"Quản lý sách"); if(changed.Success) refresh(); }
            }
            else MessageBox.Show(result.Message,"Không thể xóa");
        }
        public static ContextMenu BuildRecordMenu(Button button, QuanLySachViewModel vm, string table, int id, string name, bool active,
            Action view, Action edit, Action refresh, Action related = null)
        {
            var menu = NewMenu(); AddMenu(menu,"Xem chi tiết",view);
            if (table == "BanSach") return menu; // Vòng đời bản sách chỉ đổi qua nghiệp vụ Phase 4.
            if (table == "PhieuNhapSach") { if (edit != null) AddMenu(menu,"Chỉnh sửa phiếu nhập",edit); AddMenu(menu,"Xem các bản sách đã tạo",related); }
            else AddMenu(menu,table == "DauSach" ? "Sửa thông tin" : "Sửa",edit);
            menu.Items.Add(new Separator());
            if (table != "PhieuNhapSach")
                AddMenu(menu,active ? "Ngừng sử dụng" : "Kích hoạt lại",
                    () => ChangeState(button,vm,table,id,name,!active,refresh),false,vm.CanSetActive(table,id,!active));
            if(table != "PhieuNhapSach" || edit != null)
                AddMenu(menu,table == "PhieuNhapSach" ? "Xóa phiếu" : "Xóa",
                    () => DeleteRecord(button,vm,table,id,name,active,refresh),true,vm.CanDelete(table,id));
            return menu;
        }
        public static void RecordMenu(Button button, QuanLySachViewModel vm, string table, int id, string name, bool active,
            Action view, Action edit, Action refresh, Action related = null)
        { OpenMenu(button,BuildRecordMenu(button,vm,table,id,name,active,view,edit,refresh,related)); }

    }
}
