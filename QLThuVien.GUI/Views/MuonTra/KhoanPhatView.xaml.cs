using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using QLThuVien.GUI.Controls;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.ViewModels.MuonTra;
using QLThuVien.GUI.Views.DungChung;
using QLThuVien.GUI.Views.QuanLySach;

namespace QLThuVien.GUI.Views.MuonTra
{
    public partial class KhoanPhatView : UserControl
    {
        private readonly KhoanPhatViewModel _vm = new KhoanPhatViewModel();
        private readonly Action<UserControl> _navigate;
        private readonly int _userId;
        private readonly PaginationControl _pager = PaginationControl.WithoutPageSize();
        private readonly DispatcherTimer _searchTimer;
        private readonly SearchSuggestionPopup _fineSuggestions;
        private bool _showFineSuggestions;
        private int _currentPage = 1;
        private int _pageSize = 20;
        private bool _loadingFilters;

        public KhoanPhatView() : this(null, 0) { }
        public KhoanPhatView(Action<UserControl> navigate, int userId)
        {
            _navigate = navigate;
            _userId = userId;
            InitializeComponent();
            PagerHost.Content = _pager;
            _pager.PageRequested = page => { _currentPage = page; LoadData(false); };
            _pager.PageSizeChanged = size => { _pageSize = size; _currentPage = 1; LoadData(false); };
            _fineSuggestions = new SearchSuggestionPopup(TxtSearch, ApplyFineSuggestion);
            _searchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(270) };
            _searchTimer.Tick += delegate { _searchTimer.Stop(); if (!_loadingFilters) LoadData(true); };
            Loaded += delegate { LoadData(false); };
        }

        private void LoadData() { LoadData(false); }
        private void LoadData(bool resetPage)
        {
            if (resetPage) _currentPage = 1;
            try
            {
                int status = TabsStatus.SelectedIndex == 1 ? 1 : TabsStatus.SelectedIndex == 2 ? 2 : 0;
                int? type = null;
                var ci = CboType.SelectedItem as ComboBoxItem;
                int parsed;
                if (ci != null && ci.Tag != null && int.TryParse(Convert.ToString(ci.Tag), out parsed)) type = parsed;
                var result = _vm.LayDanhSachPage((TxtSearch.Text ?? string.Empty).Trim(), status, type, _currentPage, _pageSize);
                GridData.ItemsSource = result.Items.DefaultView;
                _pager.Update(result);
                _currentPage = result.PageNumber <= 0 ? 1 : result.PageNumber;
                TxtSummary.Text = result.TotalItems + " khoản phạt";
                EmptyText.Visibility = result.TotalItems == 0 ? Visibility.Visible : Visibility.Collapsed;
                if (_showFineSuggestions) _fineSuggestions.Show(SearchSuggestionFactory.ForFines(result.Items, (TxtSearch.Text ?? "").Trim()));
                else _fineSuggestions.Hide();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể tải khoản phạt. " + ex.Message, "Khoản phạt");
            }
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            if (!IsLoaded || _loadingFilters) return;
            if (sender is TextBox)
            {
                _showFineSuggestions = true;
                _fineSuggestions.Hide();
                _searchTimer.Stop();
                _searchTimer.Start();
            }
            else
            {
                _showFineSuggestions = false;
                _fineSuggestions.Hide();
                _searchTimer.Stop();
                LoadData(true);
            }
        }

        private void ApplyFineSuggestion(SearchSuggestionItem suggestion)
        {
            _searchTimer.Stop(); _fineSuggestions.Hide(); _showFineSuggestions = false;
            _loadingFilters = true; TxtSearch.Text = suggestion.SearchValue;
            _loadingFilters = false; LoadData(true);
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            _searchTimer.Stop(); _fineSuggestions.Hide(); _showFineSuggestions = false;
            _loadingFilters = true;
            TxtSearch.Clear();
            CboType.SelectedIndex = 0;
            TabsStatus.SelectedIndex = 0;
            _loadingFilters = false;
            LoadData(true);
        }

        private DataRowView RowFromMenu(object sender)
        {
            var mi = sender as MenuItem;
            var cm = mi == null ? null : ItemsControl.ItemsControlFromItemContainer(mi) as ContextMenu;
            var b = cm == null ? null : cm.PlacementTarget as Button;
            return b == null ? null : b.DataContext as DataRowView;
        }

        private static bool IsLegacyWaived(DataRowView row)
        {
            return row != null && row.Row.Table.Columns.Contains("LaMienLegacy") && row["LaMienLegacy"] != DBNull.Value && Convert.ToBoolean(row["LaMienLegacy"]);
        }

        private void More_Click(object sender, RoutedEventArgs e)
        {
            var b = sender as Button;
            if (b == null) return;
            var row = b.DataContext as DataRowView;
            var cm = b.ContextMenu;
            if (cm != null && cm.Items.Count > 1)
            {
                var pay = cm.Items[1] as MenuItem;
                if (pay != null)
                {
                    bool canPay = row != null && Convert.ToByte(row["TrangThai"]) == 1 && !IsLegacyWaived(row);
                    pay.IsEnabled = canPay;
                    pay.Visibility = canPay ? Visibility.Visible : Visibility.Collapsed;
                }
                cm.PlacementTarget = b;
                cm.IsOpen = true;
            }
            e.Handled = true;
        }

        private void DetailMenu_Click(object sender, RoutedEventArgs e) { ShowDetail(RowFromMenu(sender)); }
        private void PayMenu_Click(object sender, RoutedEventArgs e) { Pay(RowFromMenu(sender)); }
        private void GridData_MouseDoubleClick(object sender, MouseButtonEventArgs e) { ShowDetail(GridData.SelectedItem as DataRowView); }

        private static string DateText(object value, string format = "dd/MM/yyyy")
        {
            return value == null || value == DBNull.Value ? "—" : Convert.ToDateTime(value).ToString(format);
        }
        private static string TextOrDash(object value)
        {
            string text = value == null || value == DBNull.Value ? string.Empty : Convert.ToString(value);
            return string.IsNullOrWhiteSpace(text) ? "—" : text;
        }
        private static string MoneyText(object value)
        {
            return value == null || value == DBNull.Value ? "—" : Convert.ToDecimal(value).ToString("N0") + " đ";
        }

        private void ShowDetail(DataRowView r)
        {
            if (r == null) return;
            byte status = Convert.ToByte(r["TrangThai"]);
            bool legacyWaived = IsLegacyWaived(r);
            string statusText = legacyWaived ? "Miễn - dữ liệu cũ" : status == 1 ? "Chưa thanh toán" : "Đã thanh toán";
            var dialog = new DetailDialog(this, "Chi tiết khoản phạt", Convert.ToString(r["MaKhoanPhat"]), statusText);
            var reader = dialog.Reader(Convert.ToString(r["HoTen"]), Convert.ToString(r["MaDocGia"]), null);
            reader.Children.Add(DetailUi.Field("Số thẻ", TextOrDash(r["SoThe"])));

            var borrow = dialog.Section("GIAO DỊCH MƯỢN");
            borrow.Children.Add(DetailUi.Pair("Mã phiếu", TextOrDash(r["MaPhieuMuon"]),
                "Ngày mượn", DateText(r["NgayMuon"])));
            borrow.Children.Add(DetailUi.Pair("Hạn trả", DateText(r["HanTra"]),
                "Ngày trả / xử lý", DateText(r["NgayTra"], "dd/MM/yyyy HH:mm")));

            var book = dialog.Section("SÁCH");
            book.Children.Add(DetailUi.Field("Tên sách", TextOrDash(r["TieuDe"])));
            book.Children.Add(DetailUi.Pair("Mã bản", TextOrDash(r["MaBanSach"]),
                "Barcode", TextOrDash(r["MaVach"])));
            book.Children.Add(DetailUi.Field("Giá trị bản sách", MoneyText(r["GiaTriBanSach"])));

            var fine = dialog.Section("KHOẢN PHẠT");
            fine.Children.Add(DetailUi.Field("Loại", TextOrDash(r["LoaiPhatText"])));
            if (r["SoNgayQuaHan"] != DBNull.Value)
                fine.Children.Add(DetailUi.Field("Số ngày quá hạn", Convert.ToInt32(r["SoNgayQuaHan"]) + " ngày"));
            if (r["MucPhatSnapshot"] != DBNull.Value)
            {
                string unit = Convert.ToInt32(r["LoaiPhat"]) == 1 ? " đ/ngày" : " đ";
                fine.Children.Add(DetailUi.Field("Mức phạt tại thời điểm phát sinh", Convert.ToDecimal(r["MucPhatSnapshot"]).ToString("N0") + unit));
            }
            var amount = DetailUi.SelectableValue(Convert.ToDecimal(r["SoTien"]).ToString("N0") + " đ");
            amount.FontSize = 26; amount.FontWeight = FontWeights.SemiBold; amount.Foreground = SachUi.Blue; amount.Margin = new Thickness(0, 0, 0, 16);
            fine.Children.Add(new TextBlock { Text = "Số tiền", Style = DetailUi.Style("DetailLabelStyle") });
            fine.Children.Add(amount);
            fine.Children.Add(DetailUi.Field("Ngày phát sinh", DateText(r["NgayTao"], "dd/MM/yyyy HH:mm")));
            fine.Children.Add(DetailUi.Field("Lý do / ghi chú", TextOrDash(r["LyDo"])));
            if (r["GhiChuTinhTrang"] != DBNull.Value)
                fine.Children.Add(DetailUi.Field("Ghi chú tình trạng", TextOrDash(r["GhiChuTinhTrang"])));

            if (status == 2 && !legacyWaived)
            {
                var paid = dialog.Section("THANH TOÁN");
                paid.Children.Add(DetailUi.Field("Mã thanh toán", TextOrDash(r["MaThanhToan"])));
                paid.Children.Add(DetailUi.Field("Thời gian", DateText(r["NgayThanhToan"], "dd/MM/yyyy HH:mm")));
                paid.Children.Add(DetailUi.Field("Ghi chú", TextOrDash(r["GhiChuThanhToan"])));
            }
            else if (legacyWaived)
            {
                var legacy = dialog.Section("DỮ LIỆU LỊCH SỬ");
                legacy.Children.Add(DetailUi.Field("Trạng thái", "Miễn - dữ liệu cũ"));
                legacy.Children.Add(DetailUi.Field("Ghi chú", "Bản ghi được giữ lại để bảo toàn lịch sử; runtime Phase 5 không tạo trạng thái miễn mới."));
            }

            if (status == 1 && !legacyWaived) dialog.Action("Thanh toán", () => {
                dialog.Close(); // One modal at a time. Back on payment recreates detail for this fine.
                Pay(r);
            });
            dialog.ShowDialog();
        }

        private void Pay(DataRowView r, bool openedFromDetail = false)
        {
            if (r == null || Convert.ToByte(r["TrangThai"]) != 1 || IsLegacyWaived(r)) return;
            string note; bool returnToDetail;
            if (!HopThoaiMuonTra.PayFine(Window.GetWindow(this), r, out note, out returnToDetail))
            {
                if (returnToDetail && !openedFromDetail) ShowDetail(r);
                return;
            }
            var result = _vm.ThanhToan(Convert.ToInt32(r["Id"]), note, _userId > 0 ? (int?)_userId : null);
            MessageBox.Show(result.Message, result.Success ? "Thành công" : "Không thể thanh toán", MessageBoxButton.OK,
                result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (result.Success) LoadData();
        }
    }
}


