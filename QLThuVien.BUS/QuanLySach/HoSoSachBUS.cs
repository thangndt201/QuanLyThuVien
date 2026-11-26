using System;
using System.Data;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.BUS.QuanLySach
{
    public class HoSoSachBUS
    {
        private readonly HoSoSachDAL _dal = new HoSoSachDAL();
        private OperationResult Run(string table, int id, Func<SachRecordSession, OperationResult> action)
        {
            if (id <= 0 || !HoSoSachDAL.IsSupported(table)) return OperationResult.Fail("Dữ liệu không hợp lệ.");
            var access=XacThucBUS.CheckBusinessPermission(table=="PhieuNhapSach"?"NHAPSACH_QUANLY":"SACH_QUANLY");
            if(!access.Success)return access;
            try { return _dal.Execute(action); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(ex.ToString());
                return OperationResult.Fail("Không thể thực hiện thao tác. Dữ liệu có thể đã thay đổi; vui lòng tải lại và thử lại.");
            }
        }
        public static OperationResult DeletePolicy(string table, SachRecordState state)
        {
            if (!state.Exists) return OperationResult.Fail("Không tìm thấy dữ liệu.");
            if (table == "ViTriSach") return OperationResult.Fail("Vị trí sách không được xóa tự do. Hãy chuyển hết bản sách và dùng nghiệp vụ Ngừng sử dụng.", "POSITION_SOFT_STATUS");
            if (state.References > 0 || (table == "BanSach" && (state.OpenLoan || state.Status == 2)))
                return OperationResult.Fail(table == "PhieuNhapSach"
                    ? "Không thể xóa phiếu nhập vì đã phát sinh bản sách hoặc dữ liệu liên quan. Hãy kiểm tra các bản sách đã tạo; giữ phiếu để bảo toàn lịch sử."
                    : "Không thể xóa vì dữ liệu đang được tham chiếu hoặc đã phát sinh nghiệp vụ. Bạn có thể ngừng sử dụng thay vì xóa.", "IN_USE");
            return OperationResult.Ok("Có thể xóa.");
        }
        public static OperationResult StatusPolicy(string table, SachRecordState state, bool active)
        {
            if (!state.Exists) return OperationResult.Fail("Không tìm thấy dữ liệu.");
            if (table == "PhieuNhapSach") return OperationResult.Fail("Phiếu nhập không có trạng thái hoạt động.");
            if (table == "TuKhoa")
            {
                if (state.Status == (active ? 1 : 0))
                    return OperationResult.Fail(active ? "Từ khóa đã ở trạng thái đang sử dụng." : "Từ khóa đã ngừng sử dụng.");
                return OperationResult.Ok("Có thể thay đổi trạng thái từ khóa.");
            }
            if (table == "BanSach")
                return OperationResult.Fail("Trạng thái bản sách chỉ được thay đổi qua nghiệp vụ Mượn, Trả, Báo mất, Hủy hoặc Đưa vào sử dụng lại.");
            if (table == "ViTriSach")
                return OperationResult.Fail("Trạng thái vị trí sách phải thay đổi qua module Kệ sách để kiểm tra số bản đang lưu tại vị trí.");
            return OperationResult.Ok("Có thể thay đổi trạng thái.");
        }
        public OperationResult CanDelete(string table, int id)
        { return Run(table, id, tx => table == "PhieuNhapSach" && !tx.CoTheThayDoiPhieuNhap(id)
            ? OperationResult.Fail("Phiếu nhập đã hết thời hạn chỉnh sửa hoặc không có giờ tạo xác thực; chỉ được xem.")
            : DeletePolicy(table, tx.Read(table, id))); }
        public OperationResult Delete(string table, int id)
        {
            return Run(table, id, tx => {
                if(table == "PhieuNhapSach" && !tx.CoTheThayDoiPhieuNhap(id))
                    return OperationResult.Fail("Phiếu nhập đã hết thời hạn chỉnh sửa; không được xóa.");
                var check = DeletePolicy(table, tx.Read(table, id));
                if (!check.Success) return check;
                tx.Delete(table, id); return OperationResult.Ok("Đã xóa dữ liệu.");
            });
        }
        public OperationResult CanSetActive(string table, int id, bool active)
        { return Run(table, id, tx => StatusPolicy(table, tx.Read(table, id), active)); }
        public OperationResult SetActive(string table, int id, bool active)
        {
            return Run(table, id, tx => {
                var check = StatusPolicy(table, tx.Read(table, id), active);
                if (!check.Success) return check;
                tx.SetStatus(table, id, active ? 1 : 0);
                return OperationResult.Ok(active ? "Đã kích hoạt lại." : "Đã ngừng sử dụng. Lịch sử được giữ nguyên.");
            });
        }
        public OperationResult UpdateCopy(int id, string barcode, int? position, string condition, string note)
        { return UpdateCopy(id,barcode,position,condition,note,null); }
        public OperationResult UpdateCopy(int id, string barcode, int? position, string condition, string note, string expectedSnapshot)
        {
            return Run("BanSach", id, tx => {
                var state = tx.Read("BanSach", id);
                if (!state.Exists) return OperationResult.Fail("Không tìm thấy bản sách.");
                if(expectedSnapshot!=null)tx.CheckCopySnapshot(id,expectedSnapshot);
                if (state.OpenLoan) return OperationResult.Fail("Bản sách còn lượt mượn chưa trả. Vui lòng kiểm tra lại dữ liệu.");
                if (state.Status != (int)BanSachTrangThai.CoSan) return OperationResult.Fail("Chỉ bản sách đang ở trạng thái Có sẵn mới được sửa thông tin. Trạng thái vòng đời phải thay đổi qua nghiệp vụ riêng.");
                if (!position.HasValue) return OperationResult.Fail("Vui lòng chọn vị trí sách.");
                if (!tx.CanAssignPosition(id,position)) return OperationResult.Fail("Vị trí đã ngừng sử dụng, chưa được chuẩn hóa hoặc không tồn tại.");
                tx.UpdateCopy(id, barcode, position, condition, note);
                return OperationResult.Ok("Cập nhật bản sách thành công.");
            });
        }
        // Bản đang mượn chỉ được cập nhật ghi chú quản lý; BUS không cho gửi các trường khác.
        public OperationResult UpdateBorrowedCopyNote(int id, string note, string expectedSnapshot)
        {
            if (note != null && note.Trim().Length > 500)
                return OperationResult.Fail("Ghi chú không được vượt quá 500 ký tự.");
            return Run("BanSach", id, tx => {
                var state = tx.Read("BanSach", id);
                if (!state.Exists) return OperationResult.Fail("Không tìm thấy bản sách.");
                if (state.Status != (int)BanSachTrangThai.DangMuon || !state.OpenLoan)
                    return OperationResult.Fail("Bản sách đã thay đổi trạng thái, không thể lưu ghi chú của bản đang mượn.");
                if (expectedSnapshot != null) tx.CheckCopySnapshot(id, expectedSnapshot);
                tx.UpdateBorrowedCopyNote(id, note);
                return OperationResult.Ok("Đã cập nhật ghi chú quản lý bản sách.");
            });
        }
        public void SaveCatalog(string table, DataRowView row, System.Collections.Generic.Dictionary<string,string> values)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) throw new UnauthorizedAccessException(access.Message);
            if (!HoSoSachDAL.IsSupported(table) || table == "DauSach" || table == "BanSach" || table == "PhieuNhapSach" || table == "ViTriSach")
                throw new InvalidOperationException("Danh mục không hợp lệ.");
            values = new System.Collections.Generic.Dictionary<string,string>(values);
            // Status changes must go through the dedicated business operation.
            values.Remove("TrangThai");
            var crud = new CrudBUS();
            if (row == null) crud.Them(table, values); else crud.Sua(table, row, values);
        }
        public DataTable Detail(string table, int id) { return _dal.Detail(table, id); }
        public int RelatedCount(string table, int id) { return _dal.RelatedCount(table, id); }
    }
}
