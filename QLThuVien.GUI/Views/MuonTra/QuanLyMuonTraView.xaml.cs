using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.Views.MuonTra
{
    public partial class QuanLyMuonTraView : UserControl
    {
        private readonly NguoiDungSession _session;
        private readonly Action<UserControl> _navigate;
        private MuonSachView _openLoans;
        private bool _actionDialogOpen;
        private LichSuMuonTraView _historyView;
        private bool _canCreate;
        private MuonSachView _createPanelForm;
        private bool _createPanelClosing;
        private bool _createPanelSaved;
        private int _createPanelAnimationVersion;

        public QuanLyMuonTraView(NguoiDungSession session, Action<UserControl> navigate, UserControl initialView = null)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _navigate = navigate;
            InitializeComponent();
            BuildWorkspace(initialView);
        }

        private bool HasPermission(string permission)
        {
            if (_session.CoVaiTro("ADMIN")) return true;
            if (_session.Quyen != null && _session.Quyen.Count > 0) return _session.CoQuyen(permission);
            return _session.CoVaiTro("NHANVIEN_MUONTRA");
        }

        private void BuildWorkspace(UserControl initialView)
        {
            bool canBorrow = HasPermission("MUON_QUANLY");
            bool canReturn = HasPermission("TRA_QUANLY");
            bool canRenew = HasPermission("GIAHAN_QUANLY");
            bool canSeeTransactions = canBorrow || canReturn || canRenew;
            _canCreate = canBorrow;
            OpenLoansTab.Visibility = canSeeTransactions ? Visibility.Visible : Visibility.Collapsed;
            HistoryTab.Visibility = canSeeTransactions ? Visibility.Visible : Visibility.Collapsed;
            BtnCreateLoan.Visibility = canBorrow ? Visibility.Visible : Visibility.Collapsed;

            if (canSeeTransactions)
            {
                _openLoans = initialView as MuonSachView ?? new MuonSachView(_navigate, _session.Id);
                _openLoans.SetEmbeddedMode(true);
                _openLoans.ConfigureWorkspaceActions(canReturn, canRenew, canBorrow,
                    OpenReturn, OpenExtend, RefreshHistory);
                OpenLoansHost.Content = _openLoans;
                _historyView = new LichSuMuonTraView();
                HistoryHost.Content = _historyView;
            }
            WorkspaceTabs.SelectedItem = OpenLoansTab;
        }

        private void OpenCreateLoan()
        {
            if (!_canCreate || _actionDialogOpen || LoanSlideLayer.Visibility == Visibility.Visible) return;
            // Rehost the original MuonSachView form, not its BUS/save logic.
            var create = new MuonSachView(_navigate, _session.Id);
            create.SetEmbeddedMode(true);
            create.ShowCreateForWorkspace();
            _createPanelForm = create;
            _createPanelSaved = false;
            _createPanelClosing = false;
            create.ConfigureDialogCreate(() =>
            {
                _createPanelSaved = true;
                // Only refresh existing views; preserve selected tab/search/page/scroll.
                CloseCreateLoanPanel(true);
            }, (count, due) =>
            {
                LoanSlideSummaryCount.Text = count + " cuốn";
                LoanSlideSummaryDue.Text = "Hạn trả dự kiến: " + due;
            });
            LoanSlideBody.Content = create;
            _actionDialogOpen = true;
            UpdateCreatePanelWidth(WorkspaceRoot.ActualWidth);
            LoanSlideLayer.Visibility = Visibility.Visible;
            LoanSlideLayer.IsHitTestVisible = true;
            LoanSlideBackdrop.BeginAnimation(UIElement.OpacityProperty, null);
            LoanSlideBackdrop.Opacity = 0;
            ++_createPanelAnimationVersion;
            AnimateCreatePanel(0, 230);
            LoanSlideBackdrop.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(210)));
            LoanSlideSubmit.IsEnabled = true;
            // Keep keyboard focus inside the overlay, including when opened by keyboard.
            create.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (LoanSlideLayer.Visibility == Visibility.Visible && !_createPanelClosing)
                    create.FocusCreateReader();
            }), System.Windows.Threading.DispatcherPriority.Input);
        }

        private void UpdateCreatePanelWidth(double width)
        {
            if (width <= 0) return;
            LoanSlidePanel.Width = Math.Min(width, Math.Max(Math.Min(width, 500), width * .75));
            if (LoanSlideLayer.Visibility != Visibility.Visible)
                LoanSlideOffset.X = LoanSlidePanel.Width;
        }
        private void WorkspaceRoot_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateCreatePanelWidth(e.NewSize.Width);
        }
        private void AnimateCreatePanel(double destination, int milliseconds, EventHandler completed = null)
        {
            double start = LoanSlideOffset.X;
            LoanSlideOffset.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
            var animation = new DoubleAnimation(start, destination, TimeSpan.FromMilliseconds(milliseconds))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            if (completed != null) animation.Completed += completed;
            LoanSlideOffset.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, animation);
        }
        private void CloseCreateLoanPanel(bool saved = false)
        {
            if (LoanSlideLayer.Visibility != Visibility.Visible || _createPanelClosing) return;
            if (!saved && !_createPanelSaved && _createPanelForm != null &&
                !_createPanelForm.ConfirmDiscardWorkspaceDraft()) return;
            if (_createPanelForm != null) _createPanelForm.CloseCreateSearchDropdown();
            _createPanelClosing = true;
            LoanSlideLayer.IsHitTestVisible = false;
            LoanSlideSubmit.IsEnabled = false;
            int generation = ++_createPanelAnimationVersion;
            AnimateCreatePanel(LoanSlidePanel.Width, 220, (sender, args) =>
            {
                if (generation != _createPanelAnimationVersion) return;
                LoanSlideLayer.Visibility = Visibility.Collapsed;
                LoanSlideOffset.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
                LoanSlideOffset.X = LoanSlidePanel.Width;
                LoanSlideBody.Content = null;
                _createPanelForm = null;
                _createPanelClosing = false;
                _actionDialogOpen = false;
                if (_createPanelSaved)
                {
                    _openLoans?.RefreshLoans();
                    RefreshHistory();
                    // The existing form's success text is replaced by the normal workspace list.
                    MessageBox.Show("Lập phiếu mượn thành công.", "Mượn - Trả",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            });
            LoanSlideBackdrop.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
        }
        private void BtnCreateLoan_Click(object sender, RoutedEventArgs e) { OpenCreateLoan(); }
        private void LoanSlideBack_Click(object sender, RoutedEventArgs e) { CloseCreateLoanPanel(); }
        private void LoanSlideClose_Click(object sender, RoutedEventArgs e) { CloseCreateLoanPanel(); }
        private void LoanSlideCancel_Click(object sender, RoutedEventArgs e) { CloseCreateLoanPanel(); }
        private void LoanSlideBackdrop_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            CloseCreateLoanPanel();
        }
        private void LoanSlideSubmit_Click(object sender, RoutedEventArgs e)
        {
            if (_createPanelForm == null || _createPanelClosing || _createPanelSaved) return;
            _createPanelForm.ConfirmDialogBorrow();
        }
        private void LoanSlideLayer_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || LoanSlideLayer.Visibility != Visibility.Visible) return;
            e.Handled = true;
            // Escape should dismiss an open ComboBox before dismissing the whole panel.
            if (_createPanelForm != null && _createPanelForm.CloseCreateSearchDropdown()) return;
            CloseCreateLoanPanel();
        }

        private void OpenReturn(int loanId, int lineId)
        {
            if (_actionDialogOpen || !HasPermission("TRA_QUANLY")) return;
            var process = new TraSachView(_navigate, _session.Id, loanId);
            bool completed = false;
            ThaoTacMuonTraWindow dialog = null;
            dialog = new ThaoTacMuonTraWindow(this, "XỬ LÝ TRẢ SÁCH", "", process,
                "Xác nhận trả sách", true);
            process.ConfigureDialogProcess(loanId, lineId, () =>
            {
                completed = true;
                dialog.Close();
                ReturnToList(true);
            });
            process.Loaded += (sender, args) => dialog.SubtitleText.Text = process.DialogSubtitle;
            dialog.SubmitButton.Click += (sender, args) => process.ConfirmDialogReturn();
            dialog.Closing += (sender, args) =>
            {
                if (!completed && !process.TryDiscardWorkspaceChanges(true)) args.Cancel = true;
            };
            bool goBack = false;
            dialog.BackButton.Visibility = Visibility.Visible;
            dialog.BackButton.Click += (sender, args) => { goBack = true; dialog.Close(); if (dialog.IsVisible) goBack = false; };
            _actionDialogOpen = true;
            try { dialog.ShowDialog(); }
            finally { _actionDialogOpen = false; }
            if (goBack) _openLoans?.ShowDetailForLoan(loanId);
        }
        private void OpenExtend(int loanId, int lineId)
        {
            if (_actionDialogOpen || !HasPermission("GIAHAN_QUANLY")) return;
            var process = new GiaHanView(_navigate, _session.Id);
            ThaoTacMuonTraWindow dialog = null;
            dialog = new ThaoTacMuonTraWindow(this, "CHỌN BẢN SÁCH GIA HẠN", "", process,
                "Xác nhận gia hạn", false);
            process.ConfigureDialogRenewal(loanId, lineId, () =>
            {
                dialog.Close();
                ReturnToList(true);
            });
            dialog.SubmitButton.IsEnabled = false;
            process.Loaded += (sender, args) =>
            {
                dialog.SubtitleText.Text = process.DialogSubtitle;
                dialog.SubmitButton.IsEnabled = process.CanConfirmDialogRenewal;
                dialog.SubmitButton.ToolTip = process.CanConfirmDialogRenewal ? null : "Bản sách không đủ điều kiện gia hạn.";
            };
            process.RenewalSelectionChanged += () =>
            {
                dialog.SubmitButton.IsEnabled = process.CanConfirmDialogRenewal;
                dialog.SubmitButton.ToolTip = process.CanConfirmDialogRenewal ? null : "Hãy chọn bản sách đủ điều kiện gia hạn.";
            };
            dialog.SubmitButton.Click += (sender, args) => process.ConfirmDialogRenewal();
            bool goBack = false;
            dialog.BackButton.Visibility = Visibility.Visible;
            dialog.BackButton.Click += (sender, args) => { goBack = true; dialog.Close(); if (dialog.IsVisible) goBack = false; };
            _actionDialogOpen = true;
            try { dialog.ShowDialog(); }
            finally { _actionDialogOpen = false; }
            if (goBack) _openLoans?.ShowDetailForLoan(loanId);
        }
        private void RefreshHistory()
        {
            _historyView?.RefreshData();
        }
        private void ReturnToList(bool refresh)
        {
            if (WorkspaceTabs.SelectedItem != OpenLoansTab) WorkspaceTabs.SelectedItem = OpenLoansTab;
            if (refresh)
            {
                _openLoans?.RefreshLoans();
                RefreshHistory();
            }
        }
    }
}

