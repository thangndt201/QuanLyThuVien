using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using QLThuVien.BUS.BaoCaoThongKe;
using QLThuVien.BUS.MuonTra;
using QLThuVien.BUS.QuanLyDocGia;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.BUS.QuanTriHeThong;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.DungChung;
using QLThuVien.DAL.TroLyAI;
using QLThuVien.ET.BaoCaoThongKe;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.BUS.TroLyAI
{
    internal sealed class AiChatTraCuu
    {
        private const int MaxRows = 20;
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
        private readonly AiChatDAL _dal = new AiChatDAL();
        private readonly LibraryDAL _library = new LibraryDAL();

        internal static bool CoQuyen(NguoiDungSession session, AiChuDe topic)
        {
            switch (topic)
            {
                case AiChuDe.TaiKhoanCuaToi:
                    return !session.IsGuest;
                case AiChuDe.HoSoCuaToi:
                case AiChuDe.TheCuaToi:
                case AiChuDe.DangMuonCuaToi:
                case AiChuDe.LichSuCuaToi:
                case AiChuDe.PhatCuaToi:
                    return session.IsReaderPortal;
                case AiChuDe.DauSach:
                case AiChuDe.BanSach:
                    return CoQuyenNoiBo(session, "SACH_XEM", "SACH_QUANLY");
                case AiChuDe.NhapSach:
                case AiChuDe.NhaCungCap:
                    return CoQuyenNoiBo(session, "NHAPSACH_QUANLY");
                case AiChuDe.DocGia:
                    return CoQuyenNoiBo(session, "DOCGIA_XEM", "DOCGIA_QUANLY");
                case AiChuDe.The:
                    return CoQuyenNoiBo(session, "THE_QUANLY");
                case AiChuDe.Muon:
                    return CoQuyenNoiBo(session, "MUON_QUANLY");
                case AiChuDe.Tra:
                    return CoQuyenNoiBo(session, "TRA_QUANLY");
                case AiChuDe.GiaHan:
                    return CoQuyenNoiBo(session, "GIAHAN_QUANLY");
                case AiChuDe.LichSu:
                    return CoQuyenNoiBo(session, "MUON_QUANLY") && CoQuyenNoiBo(session, "TRA_QUANLY");
                case AiChuDe.Phat:
                    return CoQuyenNoiBo(session, "PHAT_QUANLY");
                case AiChuDe.BaoCao:
                    return CoQuyenNoiBo(session, "BAOCAO_XEM");
                case AiChuDe.TaiKhoan:
                    return CoQuyenNoiBo(session, "USER_QUANLY");
                case AiChuDe.QuyDinhNoiBo:
                    return CoQuyenNoiBo(session, "QUYDINH_QUANLY");
                default:
                    return true;
            }
        }

        internal static bool CoQuyenNoiBo(NguoiDungSession session, params string[] permissions)
        {
            return !session.IsGuest && !session.IsReaderPortal
                && (session.CoVaiTro("ADMIN") || permissions.Any(session.CoQuyen));
        }

        internal string TraLoi(AiChatCauHoi q, NguoiDungSession session)
        {
            if (!CoQuyen(session, q.ChuDe))
                return "Tài khoản của bạn không có quyền tra cứu thông tin này.";

            var tuKhoa = q.TuKhoa;
            switch (q.ChuDe)
            {
                case AiChuDe.BiMat:
                    return "Trợ lý không cung cấp thông tin xác thực.";
                case AiChuDe.ThaoTac:
                    return "Trợ lý chỉ tra cứu. Hãy thực hiện thao tác tại màn hình nghiệp vụ tương ứng.";
                case AiChuDe.QuyDinh:
                    return QuyDinh(q, false);
                case AiChuDe.QuyDinhNoiBo:
                    return QuyDinh(q, true);
                case AiChuDe.TaiKhoanCuaToi:
                    return $"**Tài khoản của bạn**\n- Tên đăng nhập: {session.TenDangNhap}\n- Họ tên: {session.HoTen}"
                        + $"\n- Email: {session.Email}\n- Điện thoại: {session.SoDienThoai}"
                        + $"\n- Vai trò: {string.Join(", ", session.VaiTro)}\n- Trạng thái: Đang hoạt động";
                case AiChuDe.HoSoCuaToi:
                case AiChuDe.TheCuaToi:
                    return HoSoCuaToi(session.Id, q.ChuDe == AiChuDe.TheCuaToi);
                case AiChuDe.DangMuonCuaToi:
                    return CacDong("Sách bạn đang mượn", _library.LaySachDangMuonTheoNguoiDung(session.Id, MaxRows + 1),
                        r => $"{r["TieuDe"]} | Phiếu {r["MaPhieuMuon"]} | Hạn trả {Ngay(r, "HanTra")} | {r["TrangThai"]} | {r["KhaNangGiaHan"]}");
                case AiChuDe.LichSuCuaToi:
                    return CacDong("Lịch sử trả sách của bạn", _library.LayLichSuMuonTraTheoNguoiDung(session.Id, MaxRows + 1),
                        r => $"{r["TieuDe"]} | Phiếu {r["MaPhieuMuon"]} | Mượn {Ngay(r, "NgayMuon")} | Trả {Ngay(r, "NgayTra")} | {r["TinhTrangKhiTra"]}");
                case AiChuDe.PhatCuaToi:
                    return PhatCuaToi(q, session.Id);
                case AiChuDe.Phat:
                    return Phat(q);
                case AiChuDe.NhapSach:
                    return NhapSach(q);
                case AiChuDe.NhaCungCap:
                    return CacDong("Nhà cung cấp", _dal.LayNhaCungCap(tuKhoa),
                        r => $"{r["MaNhaCungCap"]} | {r["TenNhaCungCap"]} | {HoatDong(r["TrangThai"])}");
                case AiChuDe.DauSach:
                    return DauSach(tuKhoa);
                case AiChuDe.BanSach:
                    return BanSach(q);
                case AiChuDe.DocGia:
                    return DocGia(tuKhoa);
                case AiChuDe.The:
                    return The(q);
                case AiChuDe.Muon:
                    return Muon(q);
                case AiChuDe.Tra:
                case AiChuDe.GiaHan:
                case AiChuDe.LichSu:
                    return TraGiaHan(q);
                case AiChuDe.BaoCao:
                    return BaoCao(q);
                case AiChuDe.TaiKhoan:
                    if (tuKhoa.Length == 0) return "Bạn cần tra cứu tài khoản nào? Hãy nhập: Tài khoản: tên đăng nhập.";
                    return CacDong("Tài khoản", new XacThucBUS().LayDanhSachTaiKhoanPage(session.Id, tuKhoa, "", -1, "", 1, MaxRows),
                        r => $"{r["TenDangNhap"]} | {r["HoTen"]} | Vai trò: {r["VaiTro"]} | "
                            + (Convert.ToBoolean(r["TrangThai"]) ? "Đang hoạt động" : "Đã khóa"));
                default:
                    return "Bạn muốn tra cứu nội dung nào? Hãy chọn một câu hỏi gợi ý hoặc nêu rõ tên sách hay nghiệp vụ.";
            }
        }

        private static string QuyDinh(AiChatCauHoi q, bool noiBo)
        {
            if (noiBo)
            {
                var danhSach = new QuyDinhBUS().LayDanhSach();
                return "**Quy định nội bộ**\n" + string.Join("\n", danhSach.Select(r =>
                    $"- {r.Ten}: {(r.DaTonTai ? r.GiaTri + " " + r.DonVi : "Chưa cấu hình")}"));
            }

            var policy = new MuonTraBUS().LayQuyDinh();
            string boiThuong = $"Khi báo mất sách, tiền bồi thường bằng giá nhập của bản sách tại lúc xử lý trả/báo mất × **{policy.LostBookPercent}%**, làm tròn đến hai chữ số thập phân. "
                + "Nếu sách đã quá hạn, khoản phạt quá hạn được tính riêng. Khoản đã ghi nhận giữ số tiền tại thời điểm phát sinh.";
            if (q.Co("mat sach", "boi thuong mat")) return boiThuong;

            string hanThe = new QuyDinhBUS().LayDanhSach().First(r => r.Ma == "THOI_HAN_THE_THANG" && r.DaTonTai).GiaTri;
            return "**Quy định công khai đang áp dụng**\n"
                + $"- Mượn tối đa {policy.MaxBooks} cuốn, thời hạn mặc định {policy.BorrowDays} ngày.\n"
                + $"- Gia hạn tối đa {policy.MaxRenewals} lần mỗi cuốn, mặc định {policy.RenewalDays} ngày mỗi lần.\n"
                + $"- Thời hạn thẻ thư viện: {hanThe} tháng.\n"
                + $"- Trả trễ: {Tien(policy.DailyFine)} mỗi cuốn mỗi ngày.\n"
                + $"- Hư hỏng nhẹ: {Tien(policy.LightDamageFine)} mỗi cuốn. Hư hỏng nặng: {policy.HeavyDamagePercent}% giá nhập của bản sách.\n"
                + "- " + boiThuong;
        }

        private string HoSoCuaToi(int id, bool chiThe)
        {
            var rows = _library.LayThongTinDocGiaTheoNguoiDung(id);
            if (rows.Rows.Count == 0) return "Tài khoản của bạn chưa liên kết với hồ sơ độc giả.";
            var r = rows.Rows[0];
            string the = r.IsNull("SoThe") ? "Bạn chưa được cấp thẻ thư viện."
                : $"**Thẻ của bạn**\n- Số thẻ: {r["SoThe"]}\n- Hạn thẻ: {Ngay(r, "NgayHetHan")}\n- Trạng thái: {TrangThaiThe(r)}";
            if (chiThe) return the;
            return $"**Hồ sơ của bạn**\n- Mã độc giả: {r["MaDocGia"]}\n- Họ tên: {r["HoTen"]}\n- Ngày sinh: {Ngay(r, "NgaySinh")}"
                + $"\n- Email: {r["Email"]}\n- Điện thoại: {r["SoDienThoai"]}\n- Địa chỉ: {r["DiaChi"]}"
                + $"\n- Trạng thái hồ sơ: {HoatDong(r["TrangThai"])}\n\n{the}";
        }

        private string PhatCuaToi(AiChatCauHoi q, int id)
        {
            bool chiConLai = q.Co("con phai tra", "con no", "chua thanh toan", "tien phat");
            // Bộ lọc định danh luôn lấy từ phiên. Từ khóa trong câu hỏi không tham gia truy vấn này.
            var table = _dal.LayKhoanPhat("", chiConLai ? 1 : 0, id);
            string tong = table.Rows.Count == 0 ? Tien(0) : Tien(table.Rows[0]["TongConLai"]);
            string title = "**Tổng số tiền phạt bạn còn phải trả: " + tong + "**";
            if (table.Rows.Count == 0) return title + "\nBạn không có khoản phạt trong phạm vi này.";
            return title + "\n\n" + CacDong("Khoản phạt của bạn", table, r =>
                $"{r["MaKhoanPhat"]} | {Ngay(r, "NgayTao")} | {r["TrangThai"]} | Đã ghi nhận {Tien(r["SoTien"])} | Còn lại {Tien(r["ConLai"])}");
        }

        private string Phat(AiChatCauHoi q)
        {
            int status = q.Co("chua thanh toan", "dang co", "con no", "con phai tra") ? 1 : q.Co("da thanh toan") ? 2 : 0;
            if (q.TuKhoa.Length == 0 && status == 1)
                return CacDong("Độc giả còn khoản phạt chưa thanh toán", _dal.LayDocGiaConPhat(),
                    r => $"{r["MaDocGia"]} | {r["HoTen"]} | Còn phải trả {Tien(r["ConLai"])}");
            if (q.TuKhoa.Length == 0 && q.Co("cua"))
                return "Hãy nhập mã độc giả, số thẻ hoặc mã khoản phạt sau dấu hai chấm.";
            return CacDong("Khoản phạt", _dal.LayKhoanPhat(q.TuKhoa, status), r =>
                $"{r["MaKhoanPhat"]} | {r["MaDocGia"]} | {r["HoTen"]} | {r["TrangThai"]} | Còn lại {Tien(r["ConLai"])}");
        }

        private string NhapSach(AiChatCauHoi q)
        {
            string ma = q.TimMa("PN").Replace(" ", "");
            if (ma.Length != 0)
            {
                var items = _dal.LayPhieuNhapTheoMa(ma);
                if (items.Rows.Count == 0) return "Không tìm thấy phiếu nhập trong phạm vi được phép xem.";
                var pn = items.Rows[0];
                var header = $"**Phiếu {pn["MaPhieuNhap"]}** | Nhập {Ngay(pn, "NgayNhap")} | Nhà cung cấp: {pn["NhaCungCap"]} | Tổng tiền {Tien(pn["TongTien"])}";
                if (pn.IsNull("TieuDe")) return header + "\nPhiếu chưa có dòng sách.";
                return header + "\n\n" + CacDong("Sách trong phiếu", items,
                    r => $"{r["TieuDe"]} | {r["SoLuong"]} bản | Đơn giá {Tien(r["DonGia"])}");
            }

            DateTime? tu, den;
            if (!q.ThuLayKhoangNgay(out tu, out den) || (!tu.HasValue && q.TuKhoa.Length == 0))
                return "Hãy nhập mã phiếu nhập (PN…) hoặc khoảng thời gian theo mẫu: Phiếu nhập từ 01/10/2026 đến 31/10/2026.";
            return CacDong("Phiếu nhập", new QuanLySachBUS().LayPhieuNhapDanhSachPage(q.TuKhoa, tu, den, 1, MaxRows),
                r => $"{r["MaPhieuNhap"]} | {Ngay(r, "NgayNhap")} | {r["NhaCungCap"]} | {r["TongSoLuong"]} bản | {Tien(r["TongTien"])}");
        }

        private static string DauSach(string tuKhoa)
        {
            var bus = new QuanLySachBUS();
            if (System.Text.RegularExpressions.Regex.IsMatch(tuKhoa, @"(?i)^DS\d+$"))
            {
                int id;
                if (!int.TryParse(tuKhoa.Substring(2), out id)) return "Mã đầu sách không hợp lệ.";
                return CacDong("Đầu sách", bus.LayDauSachChiTiet(id),
                    r => $"{r["TieuDe"]} | ISBN: {r["ISBN"]} | {r["CoSan"]}/{r["TongBan"]} bản có sẵn | {HoatDong(r["TrangThai"])}");
            }
            var page = bus.LayDauSachDanhSachPage(tuKhoa, null, null, null, null, null, 1, MaxRows);
            return CacDong("Đầu sách", page, r => $"{r["MaDauSach"]} | {r["TieuDe"]} | {r["CoSan"]}/{r["TongBan"]} bản có sẵn | {HoatDong(r["TrangThai"])}");
        }

        private static string BanSach(AiChatCauHoi q)
        {
            int? status = null;
            if (q.Co("co san")) status = 1;
            if (q.Co("hu hong")) status = 3;
            if (q.Co("da mat")) status = 4;
            if (q.Co("da huy")) status = 5;
            return CacDong("Bản sách trong kho", new QuanLySachBUS().LayBanSachDanhSachPage(q.TuKhoa, null, status, null, "", null, 1, MaxRows),
                r => $"{r["MaBanSach"]} | {r["TieuDe"]} | {r["ViTri"]} | {TrangThaiBanSach(r["TrangThai"])}");
        }

        private static string DocGia(string tuKhoa)
        {
            if (tuKhoa.Length == 0) return "Hãy nhập mã độc giả hoặc tên sau dấu hai chấm, ví dụ: Hồ sơ độc giả: DG000001.";
            var bus = new DocGiaBUS();
            var page = bus.LayDanhSachPage(tuKhoa, -1, "", 1, MaxRows);
            var exact = page.Items.Rows.Cast<DataRow>().FirstOrDefault(r =>
                string.Equals(Convert.ToString(r["MaDocGia"]), tuKhoa, StringComparison.OrdinalIgnoreCase));
            if (exact != null)
                return CacDong("Hồ sơ độc giả", bus.LayChiTiet(Convert.ToInt32(exact["Id"])),
                    r => $"{r["MaDocGia"]} | {r["HoTen"]} | {HoatDong(r["TrangThai"])} | Ngày sinh {Ngay(r, "NgaySinh")}"
                        + $" | Email: {r["Email"]} | Điện thoại: {r["SoDienThoai"]} | Địa chỉ: {r["DiaChi"]}");
            return CacDong("Độc giả", page, r => $"{r["MaDocGia"]} | {r["HoTen"]} | {HoatDong(r["TrangThai"])}");
        }

        private static string The(AiChatCauHoi q)
        {
            string han = q.Co("sap het han") ? "30" : q.Co("het han") ? "HETHAN" : "";
            if (q.TuKhoa.Length == 0 && han.Length == 0 && !q.Co("danh sach the"))
                return "Hãy nhập số thẻ hoặc mã độc giả, ví dụ: Thẻ thư viện: THE0001.";
            return CacDong("Thẻ thư viện", new DocGiaBUS().LayDanhSachThePage(q.TuKhoa, "", han, 1, MaxRows),
                r => $"{r["SoThe"]} | {r["MaDocGia"]} | {r["HoTen"]} | Hạn {Ngay(r, "NgayHetHan")} | {TrangThaiThe(r)}");
        }

        private string Muon(AiChatCauHoi q)
        {
            string due = q.Co("qua han") ? "Quá hạn" : q.Co("sap den han") ? "Sắp đến hạn" : "";
            string ma = q.TimMa("PM").Replace(" ", "");
            if (ma.Length > 0 && due.Length == 0)
                return CacDong("Sách còn đang mượn trong phiếu", _dal.LayDongChuaTra(ma), r =>
                    $"{r["MaPhieuMuon"]} | {r["MaDocGia"]} | {r["MaBanSach"]} {r["TieuDe"]} | Hạn trả {Ngay(r, "HanTra")}");
            if (q.TuKhoa.Length == 0 && due.Length == 0 && !q.Co("dang muon", "danh sach phieu muon"))
                return "Hãy nhập mã phiếu mượn, mã độc giả hoặc số thẻ.";
            return CacDong("Phiếu còn sách đang mượn", new MuonTraBUS().LaySachDangMuonPage(q.TuKhoa, due, 1, MaxRows),
                r => $"{r["MaPhieuMuon"]} | {r["MaDocGia"]} | {r["HoTen"]} | Còn {r["SoSachHienThi"]} | Hạn gần nhất {Ngay(r, "HanTra")}");
        }

        private string TraGiaHan(AiChatCauHoi q)
        {
            if (q.TuKhoa.Length == 0) return "Hãy nhập mã phiếu, mã độc giả hoặc số thẻ để tra cứu.";
            if (q.ChuDe == AiChuDe.LichSu || (q.ChuDe == AiChuDe.Tra && (q.Co("da tra") || q.TimMa("PT").Length != 0)))
                return CacDong("Sách đã trả", _dal.LayDongDaTra(q.TuKhoa), r =>
                    $"{r["MaPhieuTra"]} | Phiếu mượn {r["MaPhieuMuon"]} | {r["MaBanSach"]} {r["TieuDe"]} | {Ngay(r, "NgayTra")} | {r["TinhTrang"]}");

            var rows = _dal.LayDongChuaTra(q.TuKhoa);
            if (q.ChuDe == AiChuDe.Tra)
                return CacDong("Sách chờ trả", rows, r =>
                    $"{r["MaPhieuMuon"]} | {r["MaDocGia"]} | {r["MaBanSach"]} {r["TieuDe"]} | Hạn trả {Ngay(r, "HanTra")}");

            var policy = new MuonTraBUS().LayQuyDinh();
            return CacDong("Điều kiện gia hạn", rows, r =>
            {
                var item = new ThongTinGiaHan
                {
                    HanTra = Convert.ToDateTime(r["HanTra"]),
                    HanThe = Convert.ToDateTime(r["NgayHetHan"]),
                    TrangThaiDocGia = Convert.ToByte(r["TrangThaiDocGia"]),
                    TrangThaiThe = Convert.ToByte(r["TrangThaiThe"]),
                    SoLanGiaHan = Convert.ToInt32(r["SoLanGiaHan"])
                };
                MuonTraBUS.DanhGiaGiaHan(item, policy, DateTime.Today);
                return $"{r["MaPhieuMuon"]} | {r["MaBanSach"]} {r["TieuDe"]} | Hạn trả {Ngay(r, "HanTra")}"
                    + $" | {item.DieuKien}" + (item.HanMoiDuKien.HasValue ? $", hạn dự kiến {item.HanMoiDuKien:dd/MM/yyyy}" : "");
            });
        }

        private static string BaoCao(AiChatCauHoi q)
        {
            string code;
            if (q.Co("khoan phat", "tien phat")) code = MaBaoCao.Penalty;
            else if (q.Co("nhap sach", "phieu nhap")) code = MaBaoCao.Acquisition;
            else if (q.Co("muon tra", "muon", "qua han")) code = MaBaoCao.Circulation;
            else if (q.Co("doc gia")) code = MaBaoCao.Reader;
            else if (q.Co("kho", "ton kho")) code = MaBaoCao.Inventory;
            else return "Bạn muốn tổng hợp báo cáo kho, nhập sách, mượn trả, độc giả hay khoản phạt?";

            DateTime? tu, den;
            if (!q.ThuLayKhoangNgay(out tu, out den) ||
                (!tu.HasValue && (code == MaBaoCao.Circulation || code == MaBaoCao.Acquisition || code == MaBaoCao.Penalty)))
                return "Hãy nhập khoảng thời gian (ví dụ: từ 01/10/2026 đến 31/10/2026 hoặc tháng này).";
            if (tu.HasValue && (code == MaBaoCao.Reader || code == MaBaoCao.Inventory))
                return "Báo cáo này thể hiện tình trạng hiện tại. Hãy hỏi lại với tên báo cáo và bỏ khoảng thời gian.";

            var result = new BaoCaoBUS().Load(new BoLocBaoCao
            {
                ReportCode = code, TuNgay = tu, DenNgay = den,
                TrangThai = code == MaBaoCao.Reader ? -1 : 0, Phu = code == MaBaoCao.Reader ? -1 : 0,
                PageNumber = 1, PageSize = MaxRows
            });
            if (result.Page.TotalItems == 0) return "Không có dữ liệu báo cáo trong phạm vi này.";
            string title = tu.HasValue ? $"**Tổng hợp từ {tu:dd/MM/yyyy} đến {den:dd/MM/yyyy}**" : "**Tổng hợp hiện tại**";
            return title + "\n" + string.Join("\n", result.Summary.Select(x => $"- {x.Label}: {x.DisplayValue}"));
        }

        private static string HoatDong(object value) => Convert.ToBoolean(value) ? "Đang hoạt động" : "Ngừng hoạt động";
        private static string TrangThaiThe(DataRow row)
        {
            string column = row.Table.Columns.Contains("TrangThaiThe") ? "TrangThaiThe" : "TrangThai";
            if (!Convert.ToBoolean(row[column])) return "Bị khóa";
            return Convert.ToDateTime(row["NgayHetHan"]).Date < DateTime.Today ? "Hết hạn" : "Đang hoạt động";
        }

        private static string TrangThaiBanSach(object value)
        {
            switch (Convert.ToInt32(value))
            {
                case 1: return "Có sẵn";
                case 2: return "Đang mượn";
                case 3: return "Hư hỏng";
                case 4: return "Mất";
                case 5: return "Đã hủy";
                default: return "Chưa rõ";
            }
        }

        private static string Tien(object value) => Convert.ToDecimal(value).ToString("#,0.##", Vi) + " đ";
        private static string Ngay(DataRow row, string name) => row.IsNull(name) ? "—" : Convert.ToDateTime(row[name]).ToString("dd/MM/yyyy");

        private static string CacDong(string title, PagedDataTableResult page, Func<DataRow, string> format)
            => CacDong(title, page.Items, format, page.TotalItems);

        private static string CacDong(string title, DataTable table, Func<DataRow, string> format, int? total = null)
        {
            if (table.Rows.Count == 0) return "Không tìm thấy dữ liệu trong phạm vi được phép xem.";
            var lines = table.Rows.Cast<DataRow>().Take(MaxRows).Select(r => "- " + format(r));
            string suffix = total.GetValueOrDefault(table.Rows.Count) > MaxRows
                ? $"\n\nHiển thị tối đa {MaxRows} kết quả. Nhập mã hoặc từ khóa cụ thể để thu hẹp." : "";
            return "**" + title + "**\n" + string.Join("\n", lines) + suffix;
        }
    }
}
