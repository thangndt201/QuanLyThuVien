using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.Converters;

namespace QLThuVien.GUI.DungChung
{
    // Tên cột lưu trong dữ liệu được giữ nguyên; chỉ thay đổi cách trình bày.
    public static class DisplayMetadata
    {
        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"Id","Mã nội bộ"}, {"TieuDe","Tên sách"}, {"ISBN","Mã ISBN"}, {"MaDauSach","Mã đầu sách"}, {"TenDauSach","Tên sách"},
            {"NhaXuatBanId","Nhà xuất bản"}, {"TenNhaXuatBan","Nhà xuất bản"}, {"NhaXuatBan","Nhà xuất bản"}, {"NamXuatBan","Năm xuất bản"},
            {"LanXuatBan","Lần xuất bản"}, {"NgonNgu","Ngôn ngữ"}, {"SoTrang","Số trang"}, {"MucDo","Mức độ nội dung"},
            {"DinhHuongNoiDung","Định hướng nội dung"}, {"DoiTuongPhuHop","Đối tượng phù hợp"}, {"MoTa","Mô tả"}, {"AnhBia","Đường dẫn ảnh bìa"},
            {"TrangThai","Trạng thái"}, {"DauSachId","Đầu sách"}, {"ChiTietPhieuNhapId","Chi tiết phiếu nhập"}, {"MaBanSach","Mã bản sách"},
            {"MaVach","Mã vạch"}, {"ViTriSachId","Vị trí sách"}, {"TenViTri","Vị trí sách"}, {"NgayNhap","Ngày nhập"}, {"GiaNhap","Giá nhập"},
            {"TinhTrang","Tình trạng sách"}, {"GhiChu","Ghi chú"}, {"TenTheLoai","Thể loại"}, {"TheLoaiId","Thể loại"},
            {"TenTacGia","Tác giả"}, {"TacGiaId","Tác giả"}, {"TacGia","Tác giả"}, {"TieuSu","Tiểu sử"}, {"DiaChi","Địa chỉ"},
            {"SoDienThoai","Số điện thoại"}, {"Email","Thư điện tử"}, {"MaViTri","Mã vị trí"}, {"KhuVuc","Khu vực"}, {"TangSo","Tầng"}, {"DayKe","Dãy"}, {"SoKe","Kệ"}, {"SoNgan","Ngăn"}, {"DaChuanHoa","Đã chuẩn hóa"}, {"Tang","Tầng (cũ)"}, {"Ke","Kệ (cũ)"}, {"ChoMuonVe","Cho mượn về"},
            {"NguoiDungId","Tài khoản liên kết"}, {"TenNguoiDung","Người dùng"}, {"MaDocGia","Mã độc giả"}, {"HoTen","Họ và tên"},
            {"NgaySinh","Ngày sinh"}, {"GioiTinh","Giới tính"}, {"NgayTao","Ngày tạo"}, {"NgayCapNhat","Ngày cập nhật"}, {"DocGiaId","Độc giả"},
            {"TenDocGia","Độc giả"}, {"TheDocGiaId","Thẻ thư viện"}, {"SoThe","Số thẻ"}, {"NgayCap","Ngày cấp"}, {"NgayHetHan","Ngày hết hạn"},
            {"NguoiCapId","Người cấp thẻ"}, {"HanhDong","Thao tác"}, {"NgayHetHanCu","Hạn cũ"}, {"NgayHetHanMoi","Hạn mới"},
            {"TrangThaiCu","Trạng thái cũ"}, {"TrangThaiMoi","Trạng thái mới"}, {"LyDo","Lý do"}, {"ThoiGianThucHien","Thời gian thực hiện"},
            {"MaPhieuNhap","Mã phiếu nhập"}, {"NhaCungCap","Nhà cung cấp"}, {"TongTien","Tổng tiền"}, {"SoLuong","Số lượng"}, {"DonGia","Đơn giá"},
            {"MaPhieuMuon","Mã phiếu mượn"}, {"NgayMuon","Ngày mượn"}, {"HanTra","Hạn trả"}, {"SoLanGiaHan","Số lần gia hạn"},
            {"NgayGiaHanCuoi","Lần gia hạn gần nhất"}, {"MaPhieuTra","Mã phiếu trả"}, {"NgayTra","Ngày trả"}, {"TrangThaiTra","Tình trạng khi trả"},
            {"MaKhoanPhat","Mã khoản phạt"}, {"LoaiPhat","Loại phạt"}, {"SoTien","Số tiền"}, {"MaThanhToan","Mã thanh toán"},
            {"NgayThanhToan","Ngày thanh toán"}, {"PhuongThucThanhToan","Phương thức thanh toán"}, {"NgayDat","Ngày đặt"},
            {"TenTuKhoa","Từ khóa"}, {"TuKhoaId","Từ khóa"}, {"TenDangNhap","Tên đăng nhập"}, {"TenVaiTro","Vai trò"}, {"VaiTro","Vai trò"},
            {"VaiTroId","Vai trò"}, {"QuyenId","Quyền"}, {"MaQuyen","Mã quyền"}, {"TenQuyen","Tên quyền"}, {"Module","Nhóm chức năng"},
            {"MaQuyDinh","Mã quy định"}, {"GiaTri","Giá trị"}, {"KieuDuLieu","Kiểu dữ liệu"}, {"SoNgayTre","Số ngày trễ"},
            {"SoNgayQuaHan","Số ngày quá hạn"}, {"SoLuotMuon","Số lượt mượn"}, {"TongBan","Tổng bản sách"}, {"SanSang","Sẵn sàng"},
            {"DangMuon","Đang mượn"}, {"Hong","Hư hỏng"}, {"Nam","Năm"}, {"Thang","Tháng"}, {"SoPhieuMuon","Số phiếu mượn"},
            {"SoSachMuon","Số sách đã mượn"}, {"TongThu","Tổng thu"}, {"DaThanhToan","Đã thanh toán"}, {"ConLai","Còn lại"},
            {"GiaTriBanSach","Giá trị bản sách"}, {"TrangThaiHienThi","Trạng thái"}, {"NgayCapNhatTrangThai","Ngày cập nhật trạng thái"},
            {"TinhTrangKhiTraGanNhat","Tình trạng khi trả gần nhất"}, {"LyDoGhiChuGanNhat","Lý do / ghi chú gần nhất"}, {"NguoiThucHien","Người thực hiện"},
            {"MaPhieuMuonLienQuan","Phiếu mượn liên quan"}, {"DocGiaLienQuan","Độc giả liên quan"}, {"KhoanBoiThuong","Khoản bồi thường"}, {"TrangThaiKhoanPhat","Trạng thái khoản phạt"},
            {"DocGia","Độc giả"}, {"TinhTrangKhiTraHienThi","Tình trạng khi trả"}, {"TrangThaiLuotMuon","Trạng thái lượt mượn"}, {"TrangThaiBanSach","Trạng thái bản sách"},
            {"NgayPhat","Ngày phát sinh"}, {"LoaiPhatHienThi","Loại phạt"}, {"MucPhatSnapshot","Mức phạt tại thời điểm phát sinh"}, {"GiaTriBanSachSnapshot","Giá trị sách tại thời điểm phạt"},
            {"TrangThaiDocGia","Trạng thái độc giả"}, {"TrangThaiThe","Trạng thái thẻ"}, {"SoSachDangMuon","Số sách đang mượn"}, {"SoKhoanPhatChuaThanhToan","Số khoản phạt chưa thanh toán"},
            {"TongTienChuaThanhToan","Tổng tiền chưa thanh toán"}, {"ThanhTien","Thành tiền"}, {"NguoiNhap","Người nhập"}
        };

        private static readonly Dictionary<string, string[]> Visible = new Dictionary<string, string[]>
        {
            {"DauSach", new[]{"TieuDe","ISBN","TenNhaXuatBan","NamXuatBan","NgonNgu","TrangThai"}},
            {"BanSach", new[]{"MaBanSach","TenDauSach","TenViTri","TinhTrang","TrangThai"}},
            {"DocGia", new[]{"MaDocGia","HoTen","SoDienThoai","Email","TrangThai"}},
            {"ViTriSach", new[]{"MaViTri","KhuVuc","TangSo","DayKe","SoKe","SoNgan","ChoMuonVe","TrangThai"}}
        };

        public static string Label(string name) { string label; return Labels.TryGetValue(name, out label) ? label : name; }
        public static bool ShowColumn(string table, string name)
        {
            if (name == "Id" || name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) || name == "AnhBia" || name == "MatKhauHash" || name == "KieuDuLieu") return false;
            string[] columns;
            return !Visible.TryGetValue(table ?? "", out columns) || columns.Contains(name);
        }
        public static bool Editable(ColumnInfo column)
        {
            return !column.IsIdentity && column.Name != "MatKhauHash" && column.Name != "NgayTao" && column.Name != "NgayCapNhat" && column.Name != "ChiTietPhieuNhapId";
        }

        public static List<LookupItem> Choices(string table, string column, string type)
        {
            if (type == "bit") return Options(0, column == "TrangThai" ? new[]{"Ngừng hoạt động", "Đang hoạt động"} : new[]{"Không", "Có"});
            if (column == "MucDo") return Options(1, "Cơ bản", "Trung bình", "Nâng cao");
            if (column == "DinhHuongNoiDung") return Options(1, "Lý thuyết", "Thực hành", "Cân bằng");
            if (column == "GioiTinh") return Options(1, "Nam", "Nữ", "Khác");
            if (column == "TrangThai" && table == "DocGia") return new List<LookupItem> { new LookupItem { Id = 1, Text = "Đang hoạt động" }, new LookupItem { Id = 0, Text = "Ngừng hoạt động" } };
            // Những mã chưa có ý nghĩa thống nhất trong tài liệu vẫn được ghi rõ số để không suy diễn.
            if (column == "TrangThai" && table == "BanSach") return Options(1, "Có sẵn", "Đang mượn", "Hư hỏng", "Mất", "Hủy");
            return null;
        }
        private static List<LookupItem> Options(int start, params string[] text)
        {
            return text.Select((x, i) => new LookupItem { Id = i + start, Text = x }).ToList();
        }

        public static string Role(string value)
        {
            string role = (value ?? string.Empty).Trim();
            if (role.IndexOf(',') >= 0)
                return string.Join(", ", role.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => Role(x.Trim())));
            if (role.Equals("ADMIN", StringComparison.OrdinalIgnoreCase)) return "Quản trị viên";
            if (role.Equals("DOCGIA", StringComparison.OrdinalIgnoreCase)) return "Độc giả";
            if (role.Equals("MUONTRA", StringComparison.OrdinalIgnoreCase) || role.Equals("NHANVIEN_MUONTRA", StringComparison.OrdinalIgnoreCase)) return "Nhân viên mượn trả";
            if (role.Equals("QUANLYKHO", StringComparison.OrdinalIgnoreCase)) return "Quản lý kho";
            return role;
        }

        public static void Configure(DataGrid grid, string table = "")
        {
            grid.AutoGeneratingColumn += (s, e) =>
            {
                if (!ShowColumn(table, e.PropertyName)) { e.Cancel = true; return; }
                var binding = new Binding(e.PropertyName) { Mode = BindingMode.OneWay, ConverterCulture = CultureInfo.GetCultureInfo("vi-VN"), TargetNullValue = "—" };
                var choices = Choices(table, e.PropertyName, e.PropertyType == typeof(bool) ? "bit" : "");
                if (choices != null) binding.Converter = new ChoiceConverter(choices);
                else if (e.PropertyName == "TenVaiTro" || e.PropertyName == "VaiTro") binding.Converter = new VaiTroConverter();
                else if (e.PropertyType == typeof(DateTime)) binding.StringFormat = "dd/MM/yyyy";
                else if (e.PropertyType == typeof(decimal)) binding.StringFormat = "{0:N0} đ";
                var col = new DataGridTextColumn { Header = Label(e.PropertyName), Binding = binding, MinWidth = 110, MaxWidth = 360 };
                if (e.PropertyName == "TieuDe" || e.PropertyName == "TenDauSach" || e.PropertyName == "HoTen" || e.PropertyName == "MoTa")
                { col.Width = new DataGridLength(1, DataGridLengthUnitType.Star); col.MinWidth = 200; }
                else col.Width = DataGridLength.SizeToHeader;
                if (e.PropertyName == "TrangThai") col.MinWidth = 145;
                if (e.PropertyName == "TenNhaXuatBan") col.MinWidth = 150;
                var style = new Style(typeof(TextBlock));
                style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
                style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, new Binding(e.PropertyName) { Converter = binding.Converter }));
                col.ElementStyle = style;
                e.Column = col;
            };
            grid.AutoGeneratedColumns += (s, e) =>
            {
                string[] order;
                if (!Visible.TryGetValue(table, out order)) return;
                for (int i = 0; i < order.Length; i++)
                {
                    var column = grid.Columns.OfType<DataGridTextColumn>().FirstOrDefault(c => (c.Binding as Binding)?.Path.Path == order[i]);
                    if (column != null) column.DisplayIndex = i;
                }
            };
        }

        public static DataTable ExportTable(DataTable source)
        {
            var result = new DataTable();
            var columns = source.Columns.Cast<DataColumn>().Where(x => ShowColumn("", x.ColumnName)).ToList();
            foreach (var col in columns) result.Columns.Add(Label(col.ColumnName), col.DataType);
            foreach (DataRow row in source.Rows) result.Rows.Add(columns.Select(c => row[c]).ToArray());
            return result;
        }

        private sealed class ChoiceConverter : IValueConverter
        {
            private readonly List<LookupItem> _options;
            public ChoiceConverter(List<LookupItem> options) { _options = options; }
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                if (value == null || value == DBNull.Value) return "—";
                int key = System.Convert.ToInt32(value);
                return _options.FirstOrDefault(x => x.Id == key)?.Text ?? System.Convert.ToString(value);
            }
            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) { throw new NotSupportedException(); }
        }
    }
}
