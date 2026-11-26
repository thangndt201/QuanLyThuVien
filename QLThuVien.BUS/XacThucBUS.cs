using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using QLThuVien.BUS.DungChung;
using QLThuVien.DAL.TaiKhoan;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.BUS.TaiKhoan
{
    public class XacThucBUS
    {
        private readonly XacThucDAL _dal = new XacThucDAL();
        private const int Iterations = 100000;
        public const int LyDoKhoaToiDa = 500;
        private static int _authenticatedUserId;
        private static NguoiDungSession _currentSession;

        public static void KetThucPhien()
        {
            Interlocked.Exchange(ref _currentSession, null);
            Interlocked.Exchange(ref _authenticatedUserId, 0);
        }

        public static NguoiDungSession BatDauPhienKhach()
        {
            KetThucPhien();
            var guest = NguoiDungSession.TaoKhach();
            Interlocked.Exchange(ref _currentSession, guest);
            return guest;
        }

        internal static int AuthenticatedUserId { get { return Volatile.Read(ref _authenticatedUserId); } }
        internal static OperationResult CheckBusinessPermission(string permission)
        {
            int id = AuthenticatedUserId;
            if (id <= 0) return OperationResult.Fail("Vui lòng đăng nhập để thực hiện thao tác.");
            try
            {
                var account = new XacThucDAL().LayTaiKhoanTheoId(id);
                if (account == null || !account.TrangThai) return OperationResult.Fail("Phiên đăng nhập không còn hợp lệ. Vui lòng đăng nhập lại.");
                var session = TaoSession(account);
                bool allowed = session.CoVaiTro("ADMIN") || session.CoQuyen(permission);
                if (!allowed && session.Quyen.Count == 0)
                    allowed = (permission == "SACH_QUANLY" || permission == "NHAPSACH_QUANLY")
                        ? session.CoVaiTro("QUANLYKHO") : session.CoVaiTro("NHANVIEN_MUONTRA");
                return allowed ? OperationResult.Ok("Đủ quyền.") : OperationResult.Fail("Tài khoản của bạn không có quyền thực hiện thao tác này.");
            }
            catch { return OperationResult.Fail("Không thể kiểm tra quyền. Vui lòng thử lại."); }
        }
        private readonly Dictionary<string, ResetVerification> _resetVerifications = new Dictionary<string, ResetVerification>(StringComparer.Ordinal);

        private sealed class ResetVerification
        {
            public int UserId { get; set; }
            public DateTime ExpiresAt { get; set; }
        }

        public OperationResult DangNhap(string tenDangNhap, string matKhau, out NguoiDungSession session)
        {
            session = null;
            try
            {
                tenDangNhap = (tenDangNhap ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrEmpty(matKhau)) return OperationResult.Fail("Vui lòng nhập tên đăng nhập và mật khẩu.");
                var account = _dal.LayTaiKhoanTheoTenDangNhap(tenDangNhap);
                if (account == null) return OperationResult.Fail("Tên đăng nhập hoặc mật khẩu không đúng.");
                if (!account.TrangThai) return OperationResult.Fail("Tài khoản đang bị khóa. Vui lòng liên hệ quản trị viên.");
                bool legacy;
                if (!KiemTraMatKhau(matKhau, account.MatKhauHash, out legacy)) return OperationResult.Fail("Tên đăng nhập hoặc mật khẩu không đúng.");
                if (legacy) { try { _dal.CapNhatMatKhauHash(account.Id, BamMatKhau(matKhau)); } catch { } }
                session = TaoSession(account);
                Interlocked.Exchange(ref _authenticatedUserId, account.Id);
                Interlocked.Exchange(ref _currentSession, session);
                return OperationResult.Ok("Đăng nhập thành công.");
            }
            catch (Exception) { return OperationResult.Fail("Không thể đăng nhập lúc này. Vui lòng thử lại hoặc kiểm tra kết nối cơ sở dữ liệu.", "DB_ERROR"); }
        }

        private static NguoiDungSession TaoSession(TaiKhoanAuth account)
        {
            return new NguoiDungSession { Id=account.Id,TenDangNhap=account.TenDangNhap,HoTen=account.HoTen,Email=account.Email,SoDienThoai=account.SoDienThoai,VaiTro=account.VaiTro==null?new System.Collections.Generic.List<string>():account.VaiTro.ToList(),Quyen=account.Quyen==null?new System.Collections.Generic.List<string>():account.Quyen.ToList() };
        }

        internal static bool LaPhienTroLyAIHienTai(NguoiDungSession session)
        {
            if (session == null || !ReferenceEquals(session, Volatile.Read(ref _currentSession))) return false;
            int id = AuthenticatedUserId;
            return session.Id == id && (session.IsGuest ? id == 0 : id > 0);
        }

        internal static NguoiDungSession LayPhienTroLyAI(NguoiDungSession session)
        {
            if (!LaPhienTroLyAIHienTai(session)) return null;
            if (session.IsGuest) return session;
            int userId = AuthenticatedUserId;
            var account = new XacThucDAL().LayTaiKhoanTheoId(userId);
            return account != null && account.TrangThai && LaPhienTroLyAIHienTai(session) ? TaoSession(account) : null;
        }

        public OperationResult CapTaiKhoanChoDocGia(int docGiaId, string tenDangNhap, string matKhauTam, string xacNhanMatKhau)
        {
            try
            {
                tenDangNhap = (tenDangNhap ?? string.Empty).Trim();
                if (docGiaId <= 0) return OperationResult.Fail("Độc giả không hợp lệ.");
                if (!Regex.IsMatch(tenDangNhap, @"^[A-Za-z0-9._]{4,50}$"))
                    return OperationResult.Fail("Tên đăng nhập phải từ 4-50 ký tự và chỉ gồm chữ, số, dấu chấm hoặc gạch dưới.", "USERNAME_INVALID");
                if (string.IsNullOrEmpty(matKhauTam) || matKhauTam.Length < 8)
                    return OperationResult.Fail("Mật khẩu tạm thời phải có ít nhất 8 ký tự.", "PASSWORD_INVALID");
                if (matKhauTam != xacNhanMatKhau)
                    return OperationResult.Fail("Xác nhận mật khẩu không khớp.", "PASSWORD_CONFIRM");
                if (_dal.TenDangNhapTonTai(tenDangNhap))
                    return OperationResult.Fail("Tên đăng nhập đã tồn tại.", "USERNAME_EXISTS");

                _dal.CapTaiKhoanChoDocGia(docGiaId, tenDangNhap, BamMatKhau(matKhauTam));
                return OperationResult.Ok("Đã tạo tài khoản " + tenDangNhap + " và liên kết với độc giả.");
            }
            catch (InvalidOperationException ex)
            {
                if (ex.Message == "USERNAME_EXISTS") return OperationResult.Fail("Tên đăng nhập đã tồn tại.", "USERNAME_EXISTS");
                if (ex.Message == "EMAIL_EXISTS") return OperationResult.Fail("Email của độc giả đã được sử dụng bởi tài khoản khác.", "EMAIL_EXISTS");
                if (ex.Message == "DOCGIA_ALREADY_LINKED") return OperationResult.Fail("Độc giả này đã có tài khoản đăng nhập.", "DOCGIA_ALREADY_LINKED");
                if (ex.Message == "DOCGIA_NOT_FOUND") return OperationResult.Fail("Không tìm thấy độc giả.");
                if (ex.Message == "DOCGIA_ROLE_MISSING") return OperationResult.Fail("Hệ thống chưa cấu hình vai trò Độc giả. Vui lòng liên hệ quản trị viên.");
                return OperationResult.Fail("Không thể cấp tài khoản lúc này. Vui lòng thử lại.");
            }
            catch (Exception)
            {
                return OperationResult.Fail("Không thể cấp tài khoản lúc này. Vui lòng thử lại.");
            }
        }

        public OperationResult XacMinhQuenMatKhau(string tenDangNhap, string email, out int userId, out string verificationToken)
        {
            userId = 0;
            verificationToken = null;
            try
            {
                tenDangNhap = (tenDangNhap ?? string.Empty).Trim();
                email = (email ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(email))
                    return OperationResult.Fail("Vui lòng nhập đầy đủ tên đăng nhập và email.");
                if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return OperationResult.Fail("Email không đúng định dạng.");

                var id = _dal.XacMinhTaiKhoanQuenMatKhau(tenDangNhap, email);
                if (!id.HasValue)
                    return OperationResult.Fail("Tên đăng nhập và email không khớp, hoặc tài khoản đang bị khóa.");

                userId = id.Value;
                verificationToken = Guid.NewGuid().ToString("N");
                _resetVerifications[verificationToken] = new ResetVerification
                {
                    UserId = userId,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(10)
                };
                return OperationResult.Ok("Xác minh tài khoản thành công.");
            }
            catch (Exception)
            {
                return OperationResult.Fail("Không thể xác minh tài khoản lúc này. Vui lòng thử lại.", "DB_ERROR");
            }
        }

        public OperationResult DatLaiMatKhauQuen(int userId, string verificationToken, string matKhauMoi, string xacNhan)
        {
            try
            {
                if (userId <= 0 || string.IsNullOrWhiteSpace(verificationToken))
                    return OperationResult.Fail("Phiên xác minh không hợp lệ. Vui lòng xác minh lại tài khoản.");

                ResetVerification verification;
                if (!_resetVerifications.TryGetValue(verificationToken, out verification)
                    || verification.UserId != userId
                    || verification.ExpiresAt < DateTime.UtcNow)
                {
                    _resetVerifications.Remove(verificationToken);
                    return OperationResult.Fail("Phiên xác minh đã hết hạn hoặc không hợp lệ. Vui lòng xác minh lại tài khoản.");
                }

                if (string.IsNullOrEmpty(matKhauMoi) || matKhauMoi.Length < 8)
                    return OperationResult.Fail("Mật khẩu mới phải có ít nhất 8 ký tự.");
                if (matKhauMoi != xacNhan)
                    return OperationResult.Fail("Xác nhận mật khẩu mới không khớp.");

                var account = _dal.LayTaiKhoanTheoId(userId);
                if (account == null || !account.TrangThai)
                    return OperationResult.Fail("Tài khoản không tồn tại hoặc đang bị khóa.");

                _dal.CapNhatMatKhauHash(userId, BamMatKhau(matKhauMoi));
                _resetVerifications.Remove(verificationToken);
                return OperationResult.Ok("Đặt lại mật khẩu thành công.");
            }
            catch (Exception)
            {
                return OperationResult.Fail("Không thể đặt lại mật khẩu lúc này. Vui lòng thử lại.", "DB_ERROR");
            }
        }

        public OperationResult CapNhatThongTin(NguoiDungSession session,string hoTen,string email,string soDienThoai)
        {
            try
            {
                if(session==null)return OperationResult.Fail("Phiên đăng nhập không hợp lệ.");
                hoTen=ChuanHoaHoTen(hoTen); email=(email??"").Trim(); soDienThoai=(soDienThoai??"").Trim();
                var v=KiemTraThongTin(hoTen,email,soDienThoai,false); if(!v.Success)return v;
                if(_dal.EmailTonTai(email,session.Id))return OperationResult.Fail("Email đã được tài khoản khác sử dụng.");
                _dal.CapNhatThongTin(session.Id,hoTen,email,soDienThoai);
                session.HoTen=hoTen;session.Email=email;session.SoDienThoai=soDienThoai;
                return OperationResult.Ok("Đã cập nhật thông tin cá nhân.");
            }
            catch(Exception){return OperationResult.Fail("Không thể cập nhật thông tin lúc này. Vui lòng thử lại.");}
        }

        public byte[] LayAnhDaiDien(NguoiDungSession session)
        {
            if (session == null || session.IsGuest || session.Id <= 0) return null;
            return _dal.LayAnhDaiDien(session.Id);
        }

        public OperationResult CapNhatAnhDaiDien(NguoiDungSession session, byte[] imageBytes)
        {
            try
            {
                if (session == null || session.IsGuest || session.Id <= 0) return OperationResult.Fail("Phiên đăng nhập không hợp lệ.");
                if (imageBytes != null && imageBytes.Length > 1024 * 1024) return OperationResult.Fail("Ảnh sau xử lý vượt quá dung lượng cho phép.");
                _dal.CapNhatAnhDaiDien(session.Id, imageBytes);
                return OperationResult.Ok(imageBytes == null || imageBytes.Length == 0 ? "Đã xóa ảnh đại diện." : "Đã cập nhật ảnh đại diện.");
            }
            catch (Exception) { return OperationResult.Fail("Không thể cập nhật ảnh đại diện lúc này. Vui lòng thử lại."); }
        }

        public OperationResult DoiMatKhau(NguoiDungSession session,string matKhauCu,string matKhauMoi,string xacNhan)
        {
            try
            {
                if(session==null)return OperationResult.Fail("Phiên đăng nhập không hợp lệ.");
                if(string.IsNullOrEmpty(matKhauMoi)||matKhauMoi.Length<8)return OperationResult.Fail("Mật khẩu mới phải có ít nhất 8 ký tự.");
                if(matKhauMoi!=xacNhan)return OperationResult.Fail("Xác nhận mật khẩu mới không khớp.");
                var account=_dal.LayTaiKhoanTheoId(session.Id); if(account==null)return OperationResult.Fail("Không tìm thấy tài khoản.");
                bool legacy; if(!KiemTraMatKhau(matKhauCu,account.MatKhauHash,out legacy))return OperationResult.Fail("Mật khẩu hiện tại không đúng.");
                _dal.CapNhatMatKhauHash(session.Id,BamMatKhau(matKhauMoi)); return OperationResult.Ok("Đổi mật khẩu thành công.");
            }
            catch(Exception){return OperationResult.Fail("Không thể đổi mật khẩu lúc này. Vui lòng thử lại.");}
        }

        private bool CoQuyenQuanLyTaiKhoan(int userId)
        {
            return _dal.LaAdmin(userId) || _dal.CoQuyen(userId, "USER_QUANLY");
        }

        public DataTable LayDanhSachTaiKhoan(int adminId)
        { if(!CoQuyenQuanLyTaiKhoan(adminId))throw new UnauthorizedAccessException("Bạn không có quyền quản trị tài khoản."); return _dal.LayDanhSachTaiKhoan(); }
        public PagedDataTableResult LayDanhSachTaiKhoanPage(int adminId,string search,string role,int status,string accountGroup,int pageNumber,int pageSize)
        { if(!CoQuyenQuanLyTaiKhoan(adminId))throw new UnauthorizedAccessException("Bạn không có quyền quản trị tài khoản."); return _dal.LayDanhSachTaiKhoanPage(search,role,status,accountGroup,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize)); }

        public OperationResult ThemTaiKhoanNhanVien(int adminId,string hoTen,string tenDangNhap,string email,string soDienThoai,string matKhauTam,string xacNhanMatKhau,IEnumerable<int> roleIds,out int userId)
        {
            userId=0;
            try
            {
                if(!CoQuyenQuanLyTaiKhoan(adminId))return OperationResult.Fail("Bạn không có quyền quản trị tài khoản.");
                hoTen=ChuanHoaHoTen(hoTen);
                tenDangNhap=tenDangNhap??string.Empty;
                email=(email??string.Empty).Trim().ToLowerInvariant();
                soDienThoai=(soDienThoai??string.Empty).Trim();
                var roles=(roleIds??Enumerable.Empty<int>()).Where(x=>x>0).Distinct().ToList();

                if(string.IsNullOrWhiteSpace(hoTen)||hoTen.Length<2||hoTen.Length>150)return OperationResult.Fail("Họ tên là bắt buộc và không được vượt quá 150 ký tự.","FULLNAME_INVALID");
                if(string.IsNullOrWhiteSpace(tenDangNhap))return OperationResult.Fail("Vui lòng nhập tên đăng nhập.","USERNAME_INVALID");
                if(tenDangNhap.Length<4||tenDangNhap.Length>30)return OperationResult.Fail("Tên đăng nhập phải có từ 4 đến 30 ký tự.","USERNAME_INVALID");
                if(!Regex.IsMatch(tenDangNhap,@"^[A-Za-z0-9]+$"))return OperationResult.Fail("Tên đăng nhập chỉ được chứa chữ cái không dấu và chữ số.","USERNAME_INVALID");
                if(string.IsNullOrWhiteSpace(email))return OperationResult.Fail("Email là bắt buộc.","EMAIL_REQUIRED");
                if(!Regex.IsMatch(email,@"^[^@\s]+@[^@\s]+\.[^@\s]+$"))return OperationResult.Fail("Email không đúng định dạng.","EMAIL_INVALID");
                if(string.IsNullOrWhiteSpace(soDienThoai))return OperationResult.Fail("Số điện thoại là bắt buộc.","PHONE_REQUIRED");
                if(!Regex.IsMatch(soDienThoai,@"^[0-9]{10,11}$"))return OperationResult.Fail("Số điện thoại phải gồm từ 10 đến 11 chữ số.","PHONE_INVALID");
                if(string.IsNullOrEmpty(matKhauTam))return OperationResult.Fail("Vui lòng nhập mật khẩu tạm thời.","PASSWORD_INVALID");
                if(matKhauTam.Length<8)return OperationResult.Fail("Mật khẩu phải có ít nhất 8 ký tự.","PASSWORD_INVALID");
                if(matKhauTam.Length>128)return OperationResult.Fail("Mật khẩu không được vượt quá 128 ký tự.","PASSWORD_INVALID");
                if(string.IsNullOrEmpty(xacNhanMatKhau))return OperationResult.Fail("Vui lòng xác nhận mật khẩu.","PASSWORD_CONFIRM");
                if(!string.Equals(matKhauTam,xacNhanMatKhau,StringComparison.Ordinal))return OperationResult.Fail("Mật khẩu xác nhận không khớp.","PASSWORD_CONFIRM");
                if(roles.Count==0)return OperationResult.Fail("Vui lòng chọn ít nhất một vai trò nhân viên.","ROLE_REQUIRED");
                if(_dal.TenDangNhapTonTai(tenDangNhap))return OperationResult.Fail("Tên đăng nhập đã được sử dụng.","USERNAME_EXISTS");
                if(_dal.EmailTonTai(email))return OperationResult.Fail("Email đã được tài khoản khác sử dụng.","EMAIL_EXISTS");

                userId=_dal.TaoTaiKhoanNhanVien(hoTen,tenDangNhap,email,soDienThoai,BamMatKhau(matKhauTam),roles);
                return OperationResult.Ok("Đã tạo tài khoản nhân viên "+tenDangNhap+".");
            }
            catch(InvalidOperationException ex)
            {
                if(ex.Message=="USERNAME_EXISTS")return OperationResult.Fail("Tên đăng nhập đã được sử dụng.","USERNAME_EXISTS");
                if(ex.Message=="EMAIL_EXISTS")return OperationResult.Fail("Email đã được tài khoản khác sử dụng.","EMAIL_EXISTS");
                if(ex.Message=="STAFF_ROLE_REQUIRED")return OperationResult.Fail("Vui lòng chọn ít nhất một vai trò nhân viên.","ROLE_REQUIRED");
                if(ex.Message=="STAFF_ROLE_INVALID")return OperationResult.Fail("Vai trò đã chọn không hợp lệ hoặc không còn hoạt động.","ROLE_INVALID");
                return OperationResult.Fail("Không thể tạo tài khoản nhân viên lúc này. Vui lòng thử lại.");
            }
            catch(Exception){return OperationResult.Fail("Không thể tạo tài khoản nhân viên lúc này. Vui lòng thử lại.");}
        }

        public OperationResult DoiTrangThaiTaiKhoan(int adminId,int targetId,bool enabled,string lyDo = null)
        {
            try
            {
                if(!CoQuyenQuanLyTaiKhoan(adminId))return OperationResult.Fail("Bạn không có quyền quản trị tài khoản.");
                if(adminId==targetId&&!enabled)return OperationResult.Fail("Không thể khóa tài khoản đang đăng nhập.");

                lyDo = (lyDo ?? string.Empty).Trim();
                if (!enabled && lyDo.Length == 0)
                    return OperationResult.Fail("Vui lòng nhập lý do khóa tài khoản.", "LOCK_REASON_REQUIRED");
                if (!enabled && lyDo.Length > LyDoKhoaToiDa)
                    return OperationResult.Fail("Lý do khóa không được vượt quá " + LyDoKhoaToiDa + " ký tự.", "LOCK_REASON_TOO_LONG");

                var account=_dal.LayTaiKhoanTheoId(targetId);
                if(account==null)return OperationResult.Fail("Không tìm thấy tài khoản.");

                _dal.DoiTrangThaiTaiKhoan(targetId,enabled,adminId,lyDo);
                return OperationResult.Ok(enabled
                    ? "Đã mở khóa tài khoản "+account.TenDangNhap+"."
                    : "Đã khóa tài khoản "+account.TenDangNhap+".");
            }
            catch(InvalidOperationException ex)
            {
                if(ex.Message=="LAST_ACTIVE_ADMIN")return OperationResult.Fail("Không thể khóa tài khoản ADMIN đang hoạt động cuối cùng của hệ thống.");
                if(ex.Message=="ACCOUNT_NOT_FOUND")return OperationResult.Fail("Không tìm thấy tài khoản.");
                return OperationResult.Fail("Không thể thực hiện thao tác lúc này. Vui lòng thử lại.");
            }
            catch(Exception){return OperationResult.Fail("Không thể thực hiện thao tác lúc này. Vui lòng thử lại.");}
        }

        public DataTable LayLichSuTrangThaiTaiKhoan(int adminId, int targetId)
        {
            if (!CoQuyenQuanLyTaiKhoan(adminId))
                throw new UnauthorizedAccessException("Bạn không có quyền quản trị tài khoản.");
            return _dal.LayLichSuTrangThaiTaiKhoan(targetId);
        }

        public OperationResult DatLaiMatKhau(int adminId,int targetId,string newPassword)
        {
            try{if(!CoQuyenQuanLyTaiKhoan(adminId))return OperationResult.Fail("Bạn không có quyền quản trị tài khoản.");if(string.IsNullOrEmpty(newPassword)||newPassword.Length<8)return OperationResult.Fail("Mật khẩu mới phải có ít nhất 8 ký tự.");_dal.CapNhatMatKhauHash(targetId,BamMatKhau(newPassword));return OperationResult.Ok("Đã đặt lại mật khẩu.");}catch(Exception){return OperationResult.Fail("Không thể thực hiện thao tác lúc này. Vui lòng thử lại.");}
        }

        private static OperationResult KiemTraThongTin(string hoTen,string email,string sdt,bool batBuocSoDienThoai)
        {
            if(string.IsNullOrWhiteSpace(hoTen)||hoTen.Length<2||hoTen.Length>150)return OperationResult.Fail("Họ tên không hợp lệ.");
            if(!string.IsNullOrWhiteSpace(email)&&!Regex.IsMatch(email,@"^[^@\s]+@[^@\s]+\.[^@\s]+$"))return OperationResult.Fail("Email không đúng định dạng.");
            if(batBuocSoDienThoai&&string.IsNullOrWhiteSpace(sdt))return OperationResult.Fail("Số điện thoại là bắt buộc.");
            if(!string.IsNullOrWhiteSpace(sdt)&&!Regex.IsMatch(sdt,@"^[0-9]{10,11}$"))return OperationResult.Fail("Số điện thoại phải gồm từ 10 đến 11 chữ số.");
            return OperationResult.Ok("OK");
        }

        private static string ChuanHoaHoTen(string value)
        {
            value=(value??string.Empty).Trim();
            return Regex.Replace(value,@"\s+"," ");
        }

        private static string BamMatKhau(string password){var salt=new byte[16];using(var rng=new RNGCryptoServiceProvider())rng.GetBytes(salt);byte[] hash;using(var p=new Rfc2898DeriveBytes(password,salt,Iterations))hash=p.GetBytes(32);return "PBKDF2$"+Iterations+"$"+Convert.ToBase64String(salt)+"$"+Convert.ToBase64String(hash);}
        private static bool KiemTraMatKhau(string password,string stored,out bool legacy){legacy=false;if(string.IsNullOrEmpty(stored))return false;if(!stored.StartsWith("PBKDF2$",StringComparison.Ordinal)){legacy=true;return string.Equals(password,stored,StringComparison.Ordinal);}try{var parts=stored.Split('$');if(parts.Length!=4)return false;int iterations;if(!int.TryParse(parts[1],out iterations))return false;var salt=Convert.FromBase64String(parts[2]);var expected=Convert.FromBase64String(parts[3]);byte[] actual;using(var p=new Rfc2898DeriveBytes(password,salt,iterations))actual=p.GetBytes(expected.Length);return ConstantTimeEquals(actual,expected);}catch{return false;}}
        private static bool ConstantTimeEquals(byte[] a,byte[] b){if(a==null||b==null||a.Length!=b.Length)return false;int diff=0;for(int i=0;i<a.Length;i++)diff|=a[i]^b[i];return diff==0;}
    }
}
