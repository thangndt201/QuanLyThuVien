using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using QLThuVien.ET.TaiKhoan;
using QLThuVien.GUI.ViewModels.TrangChu;
using QLThuVien.GUI.Views.TaiKhoan;

namespace QLThuVien.GUI.Views.TrangChu
{
    public partial class TrangChuDocGiaView : UserControl, IHienThiAnhDaiDien
    {
        /// <summary>Hiện ảnh đại diện trong banner chào mừng; avatar = null thì quay về biểu tượng mặc định.</summary>
        public void ApplyAvatar(Brush avatar)
        {
            if (avatar != null)
            {
                HomeAvatar.Background = avatar;
                HomeAvatarGlyph.Visibility = Visibility.Collapsed;
            }
            else
            {
                HomeAvatar.Background = (Brush)new BrushConverter().ConvertFrom("#30FFFFFF");
                HomeAvatarGlyph.Visibility = Visibility.Visible;
            }
        }

        private readonly NguoiDungSession _session;
        private readonly TrangChuDocGiaViewModel _vm = new TrangChuDocGiaViewModel();
        public event Action<string> NavigateRequested;

        public TrangChuDocGiaView(NguoiDungSession session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            InitializeComponent();
            Loaded += (s, e) => LoadData();
        }

        private void LoadData()
        {
            try
            {
                var summary = _vm.LayTongQuan(_session);
                if (summary == null || summary.Rows.Count == 0)
                {
                    ShowUnavailable("Tài khoản chưa được liên kết với hồ sơ độc giả. Vui lòng liên hệ quản trị viên thư viện để được hỗ trợ.");
                    return;
                }

                var r = summary.Rows[0];
                TxtWelcome.Text = "Xin chào, " + (string.IsNullOrWhiteSpace(Convert.ToString(r["HoTen"])) ? _session.HoTen : Convert.ToString(r["HoTen"]));
                if (Convert.ToInt32(r["TrangThaiDocGia"]) != 1)
                {
                    ShowUnavailable("Hồ sơ độc giả của bạn hiện đã ngừng hoạt động. Vui lòng liên hệ thư viện để được hỗ trợ.");
                    return;
                }

                AccessWarning.Visibility = Visibility.Collapsed;
                ReaderContent.Visibility = Visibility.Visible;
                TxtBorrowed.Text = Convert.ToInt32(r["SoSachDangMuon"]).ToString();
                TxtDueSoon.Text = Convert.ToInt32(r["SoSachSapDenHan"]).ToString();
                TxtDueSoonWindow.Text = "Từ hôm nay đến " + Convert.ToInt32(r["SoNgayCanhBao"]) + " ngày tới";
                TxtOverdue.Text = Convert.ToInt32(r["SoSachQuaHan"]).ToString();
                TxtFineCount.Text = Convert.ToInt32(r["SoKhoanPhatChuaThanhToan"]) + " khoản";
                TxtFine.Text = Convert.ToDecimal(r["TongPhatConLai"]).ToString("N0") + " đ";

                if (r["SoThe"] == DBNull.Value)
                {
                    TxtCardStatus.Text = "Chưa có thẻ";
                    TxtCardExpiry.Text = "Liên hệ quầy thư viện khi cần cấp thẻ";
                }
                else
                {
                    bool active = r["TrangThaiThe"] != DBNull.Value && Convert.ToInt32(r["TrangThaiThe"]) == 1;
                    TxtCardStatus.Text = active ? "Đang hoạt động" : "Đang bị khóa";
                    TxtCardExpiry.Text = r["NgayHetHan"] == DBNull.Value ? "—" : "Hết hạn: " + Convert.ToDateTime(r["NgayHetHan"]).ToString("dd/MM/yyyy");
                    TxtCardStatus.Foreground = active
                        ? (System.Windows.Media.Brush)FindResource("BrushGreen")
                        : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(180, 35, 24));

                    if (!active)
                    {
                        CardNotice.Visibility = Visibility.Visible;
                        TxtNoticeTitle.Text = "Thẻ thư viện đang bị khóa";
                        string reason = r.Table.Columns.Contains("GhiChuThe") && r["GhiChuThe"] != DBNull.Value ? Convert.ToString(r["GhiChuThe"]) : string.Empty;
                        TxtNotice.Text = string.IsNullOrWhiteSpace(reason)
                            ? "Bạn vẫn có thể tra cứu thông tin. Vui lòng liên hệ quầy thư viện để được hỗ trợ về trạng thái thẻ."
                            : "Lý do/Ghi chú: " + reason;
                    }
                    else if (r["NgayHetHan"] != DBNull.Value && Convert.ToDateTime(r["NgayHetHan"]).Date < DateTime.Today)
                    {
                        CardNotice.Visibility = Visibility.Visible;
                        TxtNoticeTitle.Text = "Thẻ thư viện đã hết hạn";
                        TxtNotice.Text = "Vui lòng liên hệ quầy thư viện để được hỗ trợ gia hạn thẻ.";
                    }
                    else CardNotice.Visibility = Visibility.Collapsed;
                }

                LoadAttentionSafely();
            }
            catch (UnauthorizedAccessException ex)
            {
                Trace.TraceError("[ReaderDashboard][Authorization] " + ex);
                ShowUnavailable(ex.Message);
            }
            catch (SqlException ex)
            {
                Trace.TraceError("[ReaderDashboard][SQL] " + ex);
                ShowUnavailable(IsConnectionFailure(ex)
                    ? "Không thể kết nối đến cơ sở dữ liệu lúc này. Vui lòng kiểm tra SQL Server và thử lại."
                    : "Không thể tải dữ liệu Cổng độc giả lúc này. Vui lòng thử lại hoặc liên hệ quản trị viên.");
            }
            catch (Exception ex)
            {
                Trace.TraceError("[ReaderDashboard][Unexpected] " + ex);
                ShowUnavailable("Không thể tải dữ liệu Cổng độc giả lúc này. Vui lòng thử lại hoặc liên hệ quản trị viên.");
            }
        }


        private void LoadAttentionSafely()
        {
            try
            {
                var loans = _vm.LayDangMuon(_session);
                DataTable preview = null;
                if (loans != null && loans.Rows.Count > 0)
                {
                    preview = loans.Clone();
                    for (int i = 0; i < loans.Rows.Count && i < 5; i++) preview.ImportRow(loans.Rows[i]);
                }

                GridAttention.ItemsSource = preview == null ? null : preview.DefaultView;
                bool empty = loans == null || loans.Rows.Count == 0;
                EmptyAttention.Text = "Bạn hiện không có sách đang mượn.";
                EmptyAttention.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                GridAttention.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (UnauthorizedAccessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Trace.TraceError("[ReaderDashboard][Attention] " + ex);
                GridAttention.ItemsSource = null;
                GridAttention.Visibility = Visibility.Collapsed;
                EmptyAttention.Text = "Không thể tải danh sách sách đang mượn lúc này.";
                EmptyAttention.Visibility = Visibility.Visible;
            }
        }

        private static bool IsConnectionFailure(SqlException ex)
        {
            if (ex == null) return false;
            switch (ex.Number)
            {
                case -1:
                case 2:
                case 53:
                case 233:
                case 18456:
                case 10060:
                case 10061:
                case 11001:
                    return true;
                default:
                    return false;
            }
        }

        private void ShowUnavailable(string message)
        {
            ReaderContent.Visibility = Visibility.Collapsed;
            AccessWarning.Visibility = Visibility.Visible;
            TxtAccessWarning.Text = message;
        }

        private void Quick_Click(object sender, RoutedEventArgs e)
        {
            var key = Convert.ToString((sender as Button)?.Tag);
            if (!string.IsNullOrWhiteSpace(key) && NavigateRequested != null) NavigateRequested(key);
        }
    }

}
