using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using QLThuVien.BUS.TroLyAI;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.ET.TroLyAI;
using QLThuVien.GUI.Services.TroLyAI;

namespace QLThuVien.GUI.ViewModels.TroLyAI
{
    public class AiChatBubble
    {
        public string Role { get; set; }
        public string Text { get; set; }
        public bool IsUser { get { return string.Equals(Role, "user", StringComparison.OrdinalIgnoreCase); } }
        public bool IsTyping { get; set; }
        public DateTime Time { get; set; }
        public string TimeText { get { return Time.ToString("HH:mm"); } }
    }

    public class AiChatViewModel : INotifyPropertyChanged
    {
        private readonly AiChatBUS _bus = new AiChatBUS();
        private readonly NguoiDungSession _session;
        private bool _sessionEnded;
        private bool _isBusy;
        private string _statusText;
        private string _statusKind;

        public ObservableCollection<AiChatBubble> Messages { get; private set; }
        public ObservableCollection<string> QuickPrompts { get; private set; }

        public bool IsBusy
        {
            get { return _isBusy; }
            private set { if (_isBusy == value) return; _isBusy = value; OnPropertyChanged(); }
        }

        public string StatusText
        {
            get { return _statusText; }
            private set { if (_statusText == value) return; _statusText = value; OnPropertyChanged(); }
        }

        public string StatusKind
        {
            get { return _statusKind; }
            private set { if (_statusKind == value) return; _statusKind = value; OnPropertyChanged(); }
        }

        public Visibility EmptyStateVisibility { get { return Messages.Count == 0 ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility ConversationVisibility { get { return Messages.Count == 0 ? Visibility.Collapsed : Visibility.Visible; } }

        public bool CanConfigure
        {
            get
            {
                if (_session == null || _session.IsGuest || _session.IsReaderPortal) return false;
                if (_session.CoVaiTro("ADMIN")) return true;
                return _session.CoQuyen("USER_QUANLY") || _session.CoQuyen("AI_CAUHINH");
            }
        }

        public AiChatViewModel(NguoiDungSession session)
        {
            _session = session;
            Messages = new ObservableCollection<AiChatBubble>();
            QuickPrompts = new ObservableCollection<string>(AiChatBUS.LayGoiY(session));
            RefreshSettingsState();
            Messages.CollectionChanged += (s, e) =>
            {
                OnPropertyChanged("EmptyStateVisibility");
                OnPropertyChanged("ConversationVisibility");
            };
        }

        public void RefreshSettingsState()
        {
            var loiCauHinh = AiChatBUS.LayLoiCauHinh(AiSettingsStore.Load());
            StatusText = loiCauHinh ?? "Sẵn sàng";
            StatusKind = loiCauHinh == null ? "ready" : "warning";
        }

        internal async Task RefreshPromptsAsync()
        {
            try
            {
                var prompts = await AiChatBUS.TaiGoiYAsync(_session);
                if (_sessionEnded) return;
                QuickPrompts.Clear();
                foreach (string prompt in prompts) QuickPrompts.Add(prompt);
            }
            catch (Exception ex)
            {
                if (!_sessionEnded) QuickPrompts.Clear();
                Trace.TraceWarning("Không thể tải gợi ý Trợ lý AI: " + ex.GetType().Name);
            }
        }

        public async Task SendAsync(string question)
        {
            if (_sessionEnded || IsBusy || string.IsNullOrWhiteSpace(question)) return;
            question = question.Trim();

            Messages.Add(new AiChatBubble { Role = "user", Text = question, Time = DateTime.Now });
            var typing = new AiChatBubble { Role = "assistant", Text = "AI đang trả lời •••", IsTyping = true, Time = DateTime.Now };
            Messages.Add(typing);
            IsBusy = true;
            StatusText = "Đang tra cứu dữ liệu thư viện...";
            StatusKind = "busy";

            try
            {
                var settings = AiSettingsStore.Load();
                string answer = await _bus.HoiAsync(question, settings, _session);
                if (_sessionEnded) return;
                Messages.Remove(typing);
                Messages.Add(new AiChatBubble { Role = "assistant", Text = answer, Time = DateTime.Now });
                RefreshSettingsState();
            }
            catch (Exception ex)
            {
                if (_sessionEnded) return;
                var loiAi = ex as AiChatBUS.AiRequestException;
                if (loiAi == null) Trace.TraceError("AI request failed: " + ex);
                Messages.Remove(typing);
                Messages.Add(new AiChatBubble
                {
                    Role = "assistant",
                    Text = loiAi?.Message ?? "Không thể xử lý câu hỏi lúc này. Vui lòng thử lại sau.",
                    Time = DateTime.Now
                });
                StatusText = "Không thể trả lời";
                StatusKind = "error";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public void ClearConversation()
        {
            Messages.Clear();
            RefreshSettingsState();
        }

        internal void EndSession()
        {
            _sessionEnded = true;
            Messages.Clear();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
