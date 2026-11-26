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
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    internal enum NhapSachPopupMode { Create, Detail, Edit, CreatedCopies }

    internal sealed class NhapSachPopupWindow : Window
    {
        private readonly NhapSachListView _list;
        private readonly QuanLySachViewModel _policyViewModel = new QuanLySachViewModel();
        private readonly Action<UserControl> _externalShow;
        private readonly int? _creatorId;
        private readonly ContentControl _body = new ContentControl();
        private readonly TextBlock _title = new TextBlock { FontSize = 24, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
        private readonly TextBlock _reference = new TextBlock { FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(220,233,250)), Margin = new Thickness(0,4,0,0) };
        private readonly WrapPanel _actions = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        private readonly Border _footerSurface;
        private readonly Button _back;
        private NhapSachPopupMode _mode;
        private int? _receiptId; private string _receiptCode;
        private PhieuNhapFormView _currentForm;
        private bool _confirmedClosing;

        public NhapSachPopupWindow(NhapSachListView list, Action<UserControl> externalShow, int? creatorId,
            NhapSachPopupMode mode, int? receiptId)
        {
            _list = list; _externalShow = externalShow; _creatorId = creatorId;
            Owner = Window.GetWindow(list);
            WindowStartupLocation = Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
            Style = DetailUi.Style("DetailDialogWindowStyle");
            NhapSachPopupLayout.Apply(this, NhapSachPopupKind.Receipt);
            var shell = new Border { Style = DetailUi.Style("PopupShellStyle"), Padding = new Thickness(0) };
            var layout = new Grid();
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerSurface = new Border { Style = DetailUi.Style("DetailDialogHeaderPanelStyle") };
            var header = new DockPanel();
            var close = new Button { Content = "\uE8BB", FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Style = DetailUi.Style("DetailDialogCloseButtonStyle"), ToolTip = "Đóng popup" };
            close.Click += (s,e) => Close();
            DockPanel.SetDock(close, Dock.Right); header.Children.Add(close);
            _back = SachUi.Button("←", false); _back.MinWidth = 42; _back.Width = 42;
            _back.Margin = new Thickness(0,0,16,0); _back.ToolTip = "Quay về chi tiết phiếu nhập";
            _back.Click += (s,e) => Back();
            DockPanel.SetDock(_back, Dock.Left); header.Children.Add(_back);
            var heading = new StackPanel(); heading.Children.Add(_title); heading.Children.Add(_reference);
            header.Children.Add(heading); headerSurface.Child = header; layout.Children.Add(headerSurface);

            _body.Background = Brushes.White;
            Grid.SetRow(_body,1); layout.Children.Add(_body);
            _footerSurface = new Border { Style = DetailUi.Style("DetailDialogFooterPanelStyle"), Child = _actions };
            Grid.SetRow(_footerSurface,2); layout.Children.Add(_footerSurface);
            shell.Child = layout; Content = shell;
            Closing += (s,e) => { if (!_confirmedClosing && !ConfirmDiscard()) e.Cancel = true; };
            PreviewKeyDown += (s,e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };
            ShowMode(mode,receiptId);
        }

        private bool ConfirmDiscard()
        {
            return _currentForm == null || _currentForm.ConfirmDiscard();
        }
        private void AddFooter(string caption, Action action, bool primary = false)
        {
            var button = SachUi.Button(caption, primary); button.Click += (s,e) => action();
            _actions.Children.Add(button);
        }
        private void Back()
        {
            if (_mode == NhapSachPopupMode.Create || _mode == NhapSachPopupMode.Detail) { Close(); return; }
            if (!ConfirmDiscard()) return;
            ShowMode(NhapSachPopupMode.Detail,_receiptId);
        }
        private void Navigate(UserControl view)
        {
            // Preserve existing in-form _show callbacks without navigating MainWindow.
            if (view == null || ReferenceEquals(view,_list)) { _confirmedClosing = true; Close(); return; }
            var detail = view as PhieuNhapDetailView;
            if (detail != null) { ShowMode(NhapSachPopupMode.Detail,detail.ImportId); return; }
            var form = view as PhieuNhapFormView;
            if (form != null) { ShowMode(form.EditingId.HasValue ? NhapSachPopupMode.Edit : NhapSachPopupMode.Create,form.EditingId); return; }
            // Existing 'Xem chi tiết đầu sách' action remains an explicit cross-module action.
            _confirmedClosing = true; Close(); _externalShow(view);
        }
        private void OpenBookFromImport(int bookId)
        {
            // Cross-module book details intentionally continue to use the existing navigation.
            // Their Back callback points to the preserved Import list rather than this closed popup.
            _confirmedClosing = true;
            Close();
            _externalShow(new DauSachDetailView(bookId,_externalShow,_list));
        }
        private void Saved(int id, bool newlyCreated)
        {
            _list.RefreshData();
            if (newlyCreated) { _confirmedClosing = true; Close(); }
            else ShowMode(NhapSachPopupMode.Detail,id);
        }
        private void ShowMode(NhapSachPopupMode mode, int? id, bool pendingOnly = false)
        {
            if (mode == NhapSachPopupMode.Edit && id.HasValue)
            {
                try
                {
                    if (!_policyViewModel.CoTheChinhSuaPhieuNhap(id.Value))
                    {
                        MessageBox.Show("Phiếu nhập đã hết thời hạn chỉnh sửa hoặc là phiếu cũ chưa có giờ tạo chính xác. Vẫn có thể xem chi tiết và xếp vị trí sách.",
                            "Phiếu nhập", MessageBoxButton.OK, MessageBoxImage.Information);
                        mode = NhapSachPopupMode.Detail;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Không thể kiểm tra thời hạn chỉnh sửa: " + ex.Message, "Phiếu nhập", MessageBoxButton.OK, MessageBoxImage.Warning);
                    mode = NhapSachPopupMode.Detail;
                }
            }
            _mode = mode; _receiptId = id;
            NhapSachPopupLayout.ApplyWindowSizeOnly(this,
                mode == NhapSachPopupMode.CreatedCopies ? NhapSachPopupKind.CreatedCopies : NhapSachPopupKind.Receipt);
            if (mode == NhapSachPopupMode.Create) _receiptCode = null;
            _currentForm = null; _actions.Children.Clear(); _footerSurface.Visibility = Visibility.Visible;
            _back.Visibility = mode == NhapSachPopupMode.Create || mode == NhapSachPopupMode.Detail ? Visibility.Collapsed : Visibility.Visible;
            _reference.Text = id.HasValue ? (_receiptCode ?? "Phiếu nhập #" + id.Value) : "Tạo phiếu nhập mới";
            if (mode == NhapSachPopupMode.Create || mode == NhapSachPopupMode.Edit)
            {
                _title.Text = mode == NhapSachPopupMode.Create ? "Tạo phiếu nhập" : "Chỉnh sửa phiếu nhập";
                _currentForm = new PhieuNhapFormView(Navigate,_list,_creatorId,
                    mode == NhapSachPopupMode.Edit ? id : null,true,Saved);
                _body.Content = _currentForm;
                // Form reuses its fixed, DockPanel-managed footer (total, Cancel, Save).
                _footerSurface.Visibility = Visibility.Collapsed;
            }
            else if (mode == NhapSachPopupMode.Detail)
            {
                _title.Text = "Chi tiết phiếu nhập";
                var detail = new PhieuNhapDetailView(id.Value,Navigate,_list,true,OpenBookFromImport,
                    () => ShowMode(NhapSachPopupMode.CreatedCopies,id,true));
                _receiptCode = detail.ImportCode; _reference.Text = string.IsNullOrEmpty(_receiptCode) ? "Phiếu nhập #" + id.Value : _receiptCode;
                _body.Content = detail;
                AddFooter("Đóng", () => Close());
                if (_policyViewModel.CoTheChinhSuaPhieuNhap(id.Value))
                    AddFooter("Chỉnh sửa phiếu nhập", () => ShowMode(NhapSachPopupMode.Edit,id),true);
            }
            else
            {
                _title.Text = "Các bản sách đã tạo";
                var copies = new BanSachListView(Navigate,null,id,null,null,null,true,pendingOnly);
                _body.Content = copies;
                AddFooter("Quay lại chi tiết", () => Back());
                AddFooter("Đóng", () => Close());
            }
        }
    }
}
