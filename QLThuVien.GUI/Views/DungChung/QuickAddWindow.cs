using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.GUI.DungChung;
using QLThuVien.BUS.DungChung;

namespace QLThuVien.GUI.Views.DungChung
{
    public class QuickAddWindow : Window
    {
        private readonly Dictionary<string, TextBox> _inputs = new Dictionary<string, TextBox>();
        public Dictionary<string, string> Values { get; private set; }

        private readonly Dictionary<string, TextBlock> _fieldErrors = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, string> _labelsByKey = new Dictionary<string, string>();
        private readonly Func<Dictionary<string, string>, int> _saveCatalog;
        private readonly TextBlock _generalError = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };

        public int SavedId { get; private set; }

        public QuickAddWindow(string title, params string[] fields) : this(title, null, null, fields) { }

        internal QuickAddWindow(string title, Func<Dictionary<string, string>, int> saveCatalog, string[] keys, params string[] fields)
        {
            _saveCatalog = saveCatalog;
            Title = title;
            Width = 520;
            if (keys != null && Array.Exists(keys, IsMultilineField))
                SizeToContent = SizeToContent.Height;
            else
                Height = Math.Max(310, 180 + fields.Length * 78);
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            Background = (Brush)Application.Current.FindResource("BrushPopupBody");
            PopupSizing.Apply(this, PopupSizeGroup.Standard, 520);
            var root = new DockPanel();
            var header = new Border { Background = (Brush)Application.Current.FindResource("BrushPopupHeader"), Padding = new Thickness(24, 18, 24, 18) };
            header.Child = new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
            DockPanel.SetDock(header, Dock.Top); root.Children.Add(header);
            var footer = new Border { Background = (Brush)Application.Current.FindResource("BrushPopupFooter"), BorderBrush = (Brush)Application.Current.FindResource("BrushPopupSectionBorder"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(20, 14, 20, 14) };
            var footerPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = new Button { Content = "Hủy", IsCancel = true, MinWidth = 95, Height = 38, Style = (Style)Application.Current.FindResource("SecondaryButton") };
            var save = new Button { Content = _saveCatalog == null ? "Thêm" : title, IsDefault = true, MinWidth = 110, Height = 38, Margin = new Thickness(10, 0, 0, 0), Style = (Style)Application.Current.FindResource("PrimaryButton") };
            cancel.Click += (s, e) => DialogResult = false; save.Click += Save_Click;
            footerPanel.Children.Add(cancel); footerPanel.Children.Add(save); footer.Child = footerPanel;
            DockPanel.SetDock(footer, Dock.Bottom); root.Children.Add(footer);
            var form = new StackPanel { Margin = new Thickness(24) };
            for (int i = 0; i < fields.Length; i++)
            {
                string field = fields[i];
                var label = new TextBlock { Text = field + (_saveCatalog != null && i == 0 ? " *" : ""), FontWeight = FontWeights.SemiBold, Foreground = (Brush)Application.Current.FindResource("BrushText"), Margin = new Thickness(0, 0, 0, 6) };
                var input = new TextBox { Height = 38, Padding = new Thickness(10, 5, 10, 5), Style = (Style)Application.Current.FindResource("ModernTextBox") };
                _inputs[field] = input;
                form.Children.Add(label);
                form.Children.Add(input);
                if (_saveCatalog != null)
                {
                    _labelsByKey[keys[i]] = field;
                    if (IsMultilineField(keys[i]))
                    {
                        input.Height = 100;
                        input.AcceptsReturn = true;
                        input.TextWrapping = TextWrapping.Wrap;
                        input.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                        input.VerticalContentAlignment = VerticalAlignment.Top;
                    }
                    var error = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
                    _fieldErrors[field] = error;
                    form.Children.Add(error);
                    input.TextChanged += (sender, args) => error.Visibility = Visibility.Collapsed;
                }
                form.Children.Add(new Border { Height = 12, Background = Brushes.Transparent });
            }
            form.Children.Add(_generalError);
            root.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = form });
            Content = root;
        }

        private static bool IsMultilineField(string key)
        {
            return key == "MoTa" || key == "TieuSu";
        }

        public void SetValue(string field,string value)
        {
            TextBox box;
            if(_inputs.TryGetValue(field,out box))box.Text=value??string.Empty;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            Values = new Dictionary<string, string>();
            foreach (var pair in _inputs)
            {
                if (_saveCatalog == null && string.IsNullOrWhiteSpace(pair.Value.Text))
                {
                    MessageBox.Show("Vui lòng nhập " + pair.Key.ToLowerInvariant() + ".", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    pair.Value.Focus();
                    return;
                }
                Values[pair.Key] = pair.Value.Text.Trim();
            }
            if (_saveCatalog != null)
            {
                foreach (var error in _fieldErrors.Values) error.Visibility = Visibility.Collapsed;
                _generalError.Visibility = Visibility.Collapsed;
                try { SavedId = _saveCatalog(Values); }
                catch (CrudBUS.CatalogFieldException ex)
                {
                    string label;
                    if (_labelsByKey.TryGetValue(ex.Field, out label))
                    {
                        var error = _fieldErrors[label];
                        error.Text = ex.Message;
                        error.Visibility = Visibility.Visible;
                        _inputs[label].Focus();
                        Dispatcher.BeginInvoke(new Action(() => error.BringIntoView()));
                    }
                    else ShowGeneralError(ex.Message);
                    return;
                }
                catch (UnauthorizedAccessException ex) { ShowGeneralError(ex.Message); return; }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError(ex.ToString());
                    ShowGeneralError("Không thể thêm danh mục. Vui lòng thử lại.");
                    return;
                }
            }
            DialogResult = true;
        }

        private void ShowGeneralError(string message)
        {
            _generalError.Text = message;
            _generalError.Visibility = Visibility.Visible;
            _generalError.BringIntoView();
        }
    }

    public class CatalogQuickAddWindow : Window
    {
        private readonly TextBox _name;
        private readonly TextBox _description;
        public string ItemName { get; private set; }
        public string Description { get; private set; }

        public CatalogQuickAddWindow(string title, string nameLabel, bool showDescription, string confirmText)
        {
            Title = title;
            Width = 520;
            Height = showDescription ? 390 : 300;
            MinWidth = 500;
            MinHeight = showDescription ? 360 : 280;
            MaxWidth = 560;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = System.Windows.SizeToContent.Manual;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Segoe UI");
            Background = (Brush)Application.Current.FindResource("BrushPopupBody");
            PopupSizing.Apply(this, PopupSizeGroup.Standard, 520);

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var header = new Border
            {
                Background = (Brush)Application.Current.FindResource("BrushPopupHeader"),
                Padding = new Thickness(24, 18, 24, 18)
            };
            header.Child = new TextBlock
            {
                Text = title.ToUpperInvariant(),
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(header, 0);
            root.Children.Add(header);

            var body = new Grid { Margin = new Thickness(24, 20, 24, 18) };
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            if (showDescription)
            {
                body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            var nameLabelBlock = new TextBlock
            {
                Text = nameLabel + " *",
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)Application.Current.FindResource("BrushText"),
                Margin = new Thickness(0, 0, 0, 7)
            };
            Grid.SetRow(nameLabelBlock, 0);
            body.Children.Add(nameLabelBlock);

            _name = new TextBox
            {
                Height = 43,
                Padding = new Thickness(10, 6, 10, 6),
                MaxLength = 100,
                Style = (Style)Application.Current.FindResource("ModernTextBox"),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(_name, 1);
            body.Children.Add(_name);

            _description = null;
            if (showDescription)
            {
                var descriptionLabel = new TextBlock
                {
                    Text = "Mô tả",
                    FontWeight = FontWeights.SemiBold,
                    Foreground = (Brush)Application.Current.FindResource("BrushText"),
                    Margin = new Thickness(0, 18, 0, 7)
                };
                Grid.SetRow(descriptionLabel, 2);
                body.Children.Add(descriptionLabel);

                _description = new TextBox
                {
                    Height = 100,
                    MinHeight = 90,
                    AcceptsReturn = true,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalContentAlignment = VerticalAlignment.Top,
                    Padding = new Thickness(10),
                    MaxLength = 500,
                    Style = (Style)Application.Current.FindResource("ModernTextBox")
                };
                Grid.SetRow(_description, 3);
                body.Children.Add(_description);
            }
            Grid.SetRow(body, 1);
            root.Children.Add(body);

            var footer = new Border
            {
                Background = Brushes.White,
                BorderBrush = (Brush)Application.Current.FindResource("BrushBorder"),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(20, 14, 20, 14)
            };
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = new Button
            {
                Content = "Hủy",
                IsCancel = true,
                MinWidth = 95,
                Height = 38,
                Style = (Style)Application.Current.FindResource("SecondaryButton")
            };
            var save = new Button
            {
                Content = confirmText,
                IsDefault = true,
                MinWidth = 125,
                Height = 38,
                Margin = new Thickness(10, 0, 0, 0),
                Style = (Style)Application.Current.FindResource("PrimaryButton")
            };
            cancel.Click += (s, e) => DialogResult = false;
            save.Click += Save_Click;
            actions.Children.Add(cancel);
            actions.Children.Add(save);
            footer.Child = actions;
            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = root;
            Loaded += (s, e) =>
            {
                _name.Focus();
                _name.SelectAll();
            };
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var value = (_name.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                MessageBox.Show("Vui lòng nhập " + Title.ToLowerInvariant() + ".", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                _name.Focus();
                return;
            }
            ItemName = value;
            Description = _description == null || string.IsNullOrWhiteSpace(_description.Text) ? null : _description.Text.Trim();
            DialogResult = true;
        }
    }

}
