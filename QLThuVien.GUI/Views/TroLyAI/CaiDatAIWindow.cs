using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.BUS.TroLyAI;
using QLThuVien.ET.TroLyAI;
using QLThuVien.GUI.Services.TroLyAI;

namespace QLThuVien.GUI.Views.TroLyAI
{
    public class CaiDatAIWindow : Window
    {
        TextBox txtEndpoint, txtModel; PasswordBox txtApiKey; CheckBox chkEnabled;

        public CaiDatAIWindow()
        {
            Title = "Cấu hình trợ lý AI";
            Width = 620; Height = 560;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            FontFamily = new FontFamily("Segoe UI");
            Background = (Brush)Application.Current.FindResource("BrushBg");

            var root = new DockPanel();

            var header = new Border { Background = (Brush)Application.Current.FindResource("BrushAccentGradient"), Padding = new Thickness(24, 18, 24, 18) };
            var hp = new StackPanel();
            hp.Children.Add(new TextBlock { Text = "Cấu hình trợ lý AI", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = Brushes.White });
            hp.Children.Add(new TextBlock { Text = "Kết nối tới dịch vụ AI tương thích OpenAI (ai-box.vn, Ollama, LM Studio...)", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(0xCF, 0xE0, 0xFB)), Margin = new Thickness(0, 3, 0, 0) });
            header.Child = hp;
            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            var footerBorder = new Border { Background = Brushes.White, BorderBrush = (Brush)Application.Current.FindResource("BrushBorder"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(24, 14, 24, 14) };
            var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var cancel = new Button { Content = "Hủy", MinWidth = 100, Height = 40, Margin = new Thickness(0, 0, 10, 0), Style = (Style)Application.Current.FindResource("SecondaryButton") };
            cancel.Click += (s, e) => Close();
            var save = new Button { Content = "Lưu cấu hình", MinWidth = 120, Height = 40, IsDefault = true, Style = (Style)Application.Current.FindResource("PrimaryButton") };
            save.Click += Save_Click;
            var test = new Button { Content = "Kiểm tra kết nối", MinWidth = 150, Height = 40, Margin = new Thickness(0, 0, 10, 0), Style = (Style)Application.Current.FindResource("SecondaryButton") };
            test.Click += Test_Click;
            p.Children.Add(test); p.Children.Add(cancel); p.Children.Add(save);
            footerBorder.Child = p;
            DockPanel.SetDock(footerBorder, Dock.Bottom);
            root.Children.Add(footerBorder);

            var card = new Border { Style = (Style)Application.Current.FindResource("CardBorder"), Margin = new Thickness(20), Padding = new Thickness(22) };
            var form = new StackPanel();
            chkEnabled = new CheckBox { Content = "Bật trợ lý AI trực tuyến", Margin = new Thickness(0, 0, 0, 16) };
            form.Children.Add(chkEnabled);
            form.Children.Add(Label("Địa chỉ dịch vụ AI"));
            txtEndpoint = new TextBox { Margin = new Thickness(0, 0, 0, 14) }; form.Children.Add(txtEndpoint);
            form.Children.Add(Label("Mô hình AI"));
            txtModel = new TextBox { Margin = new Thickness(0, 0, 0, 14) }; form.Children.Add(txtModel);
            form.Children.Add(Label("Khóa truy cập dịch vụ"));
            txtApiKey = new PasswordBox { Height = 40, VerticalContentAlignment = VerticalAlignment.Center }; form.Children.Add(txtApiKey);
            form.Children.Add(new TextBlock { Text = "Ví dụ: https://api.ai-box.vn/v1/chat/completions (hoặc chỉ cần https://api.ai-box.vn/v1). Ollama: http://localhost:11434/v1/chat/completions", Style = (Style)Application.Current.FindResource("HintText"), Margin = new Thickness(0, 10, 0, 0) });
            card.Child = form;
            root.Children.Add(card);

            Content = root;
            LoadData();
        }

        static TextBlock Label(string text) { return new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("FieldLabel") }; }

        void LoadData() { var s = AiSettingsStore.Load(); chkEnabled.IsChecked = s.Enabled; txtEndpoint.Text = s.Endpoint; txtModel.Text = s.Model; txtApiKey.Password = s.ApiKey; }

        async void Test_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            var oldContent = button.Content;
            button.IsEnabled = false; button.Content = "Đang kiểm tra...";
            try
            {
                var settings = new AiSettings { Enabled = true, Endpoint = txtEndpoint.Text.Trim(), Model = txtModel.Text.Trim(), ApiKey = txtApiKey.Password.Trim() };
                var result = await new QLThuVien.BUS.TroLyAI.AiChatBUS().KiemTraKetNoiAsync(settings);
                if (result.Ok) MessageBox.Show(this, "Kết nối thành công!\nMô hình phản hồi: " + result.Message, "Kiểm tra kết nối AI", MessageBoxButton.OK, MessageBoxImage.Information);
                else MessageBox.Show(this, "Không kết nối được: " + result.Message, "Kiểm tra kết nối AI", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Kiểm tra kết nối AI", MessageBoxButton.OK, MessageBoxImage.Warning); }
            finally { button.Content = oldContent; button.IsEnabled = true; }
        }

        void Save_Click(object s, RoutedEventArgs e) { try { AiSettingsStore.Save(new AiSettings { Enabled = chkEnabled.IsChecked == true, Endpoint = txtEndpoint.Text.Trim(), Model = txtModel.Text.Trim(), ApiKey = txtApiKey.Password.Trim() }); MessageBox.Show("Đã lưu cấu hình AI."); DialogResult = true; } catch (Exception ex) { MessageBox.Show(ex.Message); } }
    }
}
