using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using QLThuVien.DAL.QuanTriHeThong;
using QLThuVien.DAL.TaiKhoan;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanTriHeThong;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.BUS.QuanTriHeThong
{
    public class QuyDinhBUS
    {
        public static List<QuyDinhThuVien> DanhMuc()
        {
            return new List<QuyDinhThuVien>
            {
                Tao("SO_SACH_MUON_TOI_DA", "Số sách mượn tối đa", "Mượn sách", "Giới hạn số cuốn một độc giả được giữ cùng lúc.", "cuốn", "5", 1, 100),
                Tao("SO_NGAY_MUON_MAC_DINH", "Thời gian mượn mặc định", "Mượn sách", "Dùng để gợi ý hạn trả khi lập phiếu mượn mới.", "ngày", "14", 1, 365),
                Tao("SO_GIO_CHINH_SUA_PHIEU_NHAP", "Thời gian cho phép chỉnh sửa phiếu nhập", "Nhập sách", "Số giờ tính từ thời điểm tạo thực tế; hết hạn chỉ xem phiếu, không cản trở xếp vị trí.", "giờ", "72", 1, 8760),
                Tao("SO_GIO_CHINH_SUA_PHIEU_MUON", "Thời gian cho phép chỉnh sửa phiếu mượn", "Mượn sách", "Số giờ tính từ lúc lập phiếu; phiếu đã trả, gia hạn, quá hạn hoặc phát sinh khoản phạt vẫn bị khóa.", "giờ", "24", 1, 168),
                Tao("SO_NGAY_CANH_BAO_SAP_DEN_HAN", "Số ngày cảnh báo sách sắp đến hạn", "Mượn sách", "Cảnh báo từ hôm nay đến ngày hạn trả trong số ngày này; không thay đổi hạn trả hay phát sinh phạt.", "ngày", "3", 0, 30),
                Tao("SO_LAN_GIA_HAN_TOI_DA", "Số lần gia hạn tối đa", "Gia hạn sách", "Áp dụng cho từng cuốn trong một lượt mượn. Nhập 0 để tắt gia hạn.", "lần", "2", 0, 20),
                Tao("SO_NGAY_GIA_HAN_MAC_DINH", "Thời gian gia hạn mặc định", "Gia hạn sách", "Số ngày được gợi ý khi độc giả hoặc nhân viên gia hạn sách.", "ngày", "7", 1, 90),
                Tao("THOI_HAN_THE_THANG", "Thời hạn thẻ thư viện", "Thẻ thư viện", "Dùng khi cấp thẻ mới và cộng thêm khi gia hạn thẻ.", "tháng", "12", 1, 120),
                Tao("TIEN_PHAT_QUA_HAN_MOI_NGAY", "Mức phạt trả sách quá hạn", "Khoản phạt", "Tính trên mỗi cuốn, mỗi ngày trễ. Nhập 0 để không thu phạt quá hạn.", "đ/ngày", "5000", 0, 1000000, "DECIMAL"),
                Tao("MUC_PHAT_HU_HONG_NHE", "Mức phạt hư hỏng nhẹ", "Khoản phạt", "Mức phạt cố định khi trả sách ở tình trạng hư hỏng nhẹ. Nhập 0 để không thu loại phạt này.", "đồng", "", 0, 100000000, "DECIMAL"),
                Tao("TY_LE_BOI_THUONG_HU_HONG_NANG", "Tỷ lệ bồi thường hư hỏng nặng", "Khoản phạt", "Tỷ lệ trên giá nhập bản sách tại thời điểm trả; giữ số tiền đã phát sinh.", "%", "100", 1, 100),
                Tao("TY_LE_BOI_THUONG_MAT_SACH", "Tỷ lệ bồi thường mất sách", "Khoản phạt", "Tỷ lệ độc lập áp dụng trên giá nhập bản sách khi báo mất.", "%", "100", 1, 100)
            };
        }

        private static QuyDinhThuVien Tao(string ma, string ten, string nhom, string moTa, string donVi, string giaTri, decimal min, decimal max, string kieu = "INT")
        {
            return new QuyDinhThuVien { Ma = ma, Ten = ten, Nhom = nhom, MoTa = moTa, DonVi = donVi, GiaTri = giaTri, KieuDuLieu = kieu, ToiThieu = min, ToiDa = max };
        }

        public List<QuyDinhThuVien> LayDanhSach()
        {
            var saved = QuyDinhDAL.LayTatCa();
            var items = DanhMuc();
            foreach (var item in items)
            {
                var current = saved.FirstOrDefault(x => x.Ma == item.Ma);
                if (current != null)
                {
                    item.GiaTri = current.GiaTri;
                    item.GiaTriBanDau = current.GiaTri;
                    item.DaTonTai = true;
                    item.NgayCapNhat = current.NgayCapNhat;
                }
            }
            return items;
        }

        public static OperationResult KiemTra(IEnumerable<QuyDinhThuVien> items)
        {
            if (items == null) return OperationResult.Fail("Chưa có quy định để lưu.");
            var list = items.ToList();
            var definitions = DanhMuc();
            if (list.Count != definitions.Count || list.Select(x => x.Ma).Distinct().Count() != definitions.Count)
                return OperationResult.Fail("Danh sách quy định chưa đầy đủ. Vui lòng tải lại.");
            foreach (var item in list)
            {
                var definition = definitions.FirstOrDefault(x => x.Ma == item.Ma);
                if (definition == null) return OperationResult.Fail("Quy định không được hỗ trợ.");
                decimal value;
                // Chỉ nhận số nguyên đồng/ngày, tránh nhập dấu phân cách gây hiểu sai giá trị.
                if (!decimal.TryParse(item.GiaTri, NumberStyles.None, CultureInfo.InvariantCulture, out value) ||
                    value < definition.ToiThieu || value > definition.ToiDa)
                    return OperationResult.Fail(definition.Ten + ": nhập số nguyên từ " + definition.ToiThieu.ToString("N0") + " đến " + definition.ToiDa.ToString("N0") + ".", definition.Ma);
            }
            return OperationResult.Ok("Thông tin hợp lệ.");
        }

        public OperationResult Luu(NguoiDungSession session, IList<QuyDinhThuVien> items)
        {
            try
            {
                var auth = new XacThucDAL();
                if (session == null || (!auth.LaAdmin(session.Id) && !auth.CoQuyen(session.Id, "QUYDINH_QUANLY")))
                    return OperationResult.Fail("Bạn không có quyền thay đổi quy định thư viện.");
                var result = KiemTra(items);
                if (!result.Success) return result;
                QuyDinhDAL.Luu(items, session.Id);
                return OperationResult.Ok("Đã lưu quy định. Các thao tác tiếp theo sẽ dùng giá trị mới.");
            }
            catch (Exception ex) { return OperationResult.Fail("Không thể lưu quy định. " + ex.Message); }
        }

        public int SoGioChinhSuaPhieuNhap => QuyDinhDAL.LayIntMoi("SO_GIO_CHINH_SUA_PHIEU_NHAP", 72, 1, 8760);
        public int SoNgayMuon => QuyDinhDAL.LayInt("SO_NGAY_MUON_MAC_DINH", 14);
        public int SoNgayGiaHan => QuyDinhDAL.LayInt("SO_NGAY_GIA_HAN_MAC_DINH", 7);
        public int ThoiHanTheThang => QuyDinhDAL.LayInt("THOI_HAN_THE_THANG", 12);
    }
}
