using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.ViewModels.TroLyAI;

namespace QLThuVien.GUI.Views.TroLyAI
{
    public partial class TraCuuAIView : UserControl
    {
        private readonly AiChatViewModel _vm;

        public TraCuuAIView(NguoiDungSession session, string cauHoi = null)
        {
            InitializeComponent();
            _vm = new AiChatViewModel(session);
            DataContext = _vm;
            BtnCauHinh.Visibility = _vm.CanConfigure ? Visibility.Visible : Visibility.Collapsed;
            _vm.Messages.CollectionChanged += Messages_CollectionChanged;
            _vm.PropertyChanged += Vm_PropertyChanged;
            Loaded += async (s, e) => await _vm.RefreshPromptsAsync();

            if (!string.IsNullOrWhiteSpace(cauHoi))
            {
                TxtQuery.Text = cauHoi;
                Loaded += async (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(TxtQuery.Text)) await SendAsync();
                };
            }
        }

        public async void SendQuestion(string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return;
            await SendAsync(question);
        }

        private void Vm_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "IsBusy") BtnGui.IsEnabled = !_vm.IsBusy;
        }

        internal void EndSession()
        {
            TxtQuery.Clear();
            _vm.EndSession();
        }

        private void Messages_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() => ChatScroll.ScrollToEnd()), DispatcherPriority.Background);
        }

        private async Task SendAsync(string explicitQuestion = null)
        {
            if (!BtnGui.IsEnabled || _vm.IsBusy) return;
            string question = string.IsNullOrWhiteSpace(explicitQuestion) ? (TxtQuery.Text ?? string.Empty).Trim() : explicitQuestion.Trim();
            if (string.IsNullOrWhiteSpace(question)) return;
            TxtQuery.Clear();
            await _vm.SendAsync(question);
            TxtQuery.Focus();
        }

        private async void BtnGui_Click(object sender, RoutedEventArgs e) { await SendAsync(); }

        private async void TxtQuery_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || (Keyboard.Modifiers & ModifierKeys.Shift) != 0) return;

            e.Handled = true;
            if (e.IsRepeat) return;

            await SendAsync();
        }

        private async void QuickPrompt_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            string prompt = button == null ? null : Convert.ToString(button.Tag);
            if (!string.IsNullOrWhiteSpace(prompt)) await SendAsync(prompt);
        }

        private void BtnMore_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null) return;
            var menu = new ContextMenu();
            var clear = new MenuItem { Header = "Xóa hội thoại" };
            clear.Click += (s, args) =>
            {
                if (_vm.IsBusy) return;
                var result = MessageBox.Show("Bạn có chắc muốn xóa hội thoại hiện tại?", "Xóa hội thoại",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes) _vm.ClearConversation();
            };
            menu.Items.Add(clear);
            menu.PlacementTarget = button;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void BtnCauHinh_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CaiDatAIWindow { Owner = Window.GetWindow(this) };
            dialog.ShowDialog();
            _vm.RefreshSettingsState();
        }
    }
}
