using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using QLThuVien.DAL.QuanTriHeThong;
using QLThuVien.DAL.TaiKhoan;
using QLThuVien.ET.DungChung;

namespace QLThuVien.BUS.QuanTriHeThong
{
    public class QuanTriHeThongBUS
    {
        private readonly QuanTriHeThongDAL _dal = new QuanTriHeThongDAL();
        private readonly XacThucDAL _auth = new XacThucDAL();
        private static readonly string[] SystemRoles = { "ADMIN", "QUANLYKHO", "NHANVIEN_MUONTRA", "DOCGIA" };

        private bool CanManageSystem(int userId) { return _auth.LaAdmin(userId) || _auth.CoQuyen(userId, "USER_QUANLY"); }
        private void RequireManageSystem(int userId) { if (!CanManageSystem(userId)) throw new UnauthorizedAccessException("Bạn không có quyền quản trị hệ thống."); }

        public DataTable LayTaiKhoanCuaToi(int userId) { return _dal.LayTaiKhoan(userId); }
        public DataTable LayQuyenCuaToi(int userId) { return _dal.LayQuyenNguoiDung(userId); }
        public List<LookupItem> LayVaiTroLuaChon(int adminId) { RequireManageSystem(adminId); return _dal.LayVaiTroLuaChon(); }
        public List<LookupItem> LayVaiTroNhanVienLuaChon(int adminId)
        {
            RequireManageSystem(adminId);
            return _dal.LayVaiTroLuaChon()
                .Where(x => !string.Equals(x.Text,"ADMIN",StringComparison.OrdinalIgnoreCase)
                         && !string.Equals(x.Text,"DOCGIA",StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        public List<int> LayVaiTroIds(int adminId,int targetId) { RequireManageSystem(adminId); return _dal.LayVaiTroIdsCuaNguoiDung(targetId); }
        public DataTable LayDanhSachVaiTro(int adminId)
        {
            RequireManageSystem(adminId);
            try { return _dal.LayDanhSachVaiTro(); }
            catch (Exception) { throw new InvalidOperationException("Không thể tải danh sách vai trò lúc này."); }
        }
        public DataTable LayVaiTro(int adminId,int roleId)
        {
            RequireManageSystem(adminId);
            try { return _dal.LayVaiTro(roleId); }
            catch (Exception) { throw new InvalidOperationException("Không thể tải thông tin vai trò lúc này."); }
        }
        public DataTable LayTatCaQuyen(int adminId)
        {
            RequireManageSystem(adminId);
            try { return _dal.LayTatCaQuyen(); }
            catch (Exception) { throw new InvalidOperationException("Không thể tải danh sách quyền lúc này."); }
        }
        public DataTable LayQuyenVaiTro(int adminId,int roleId)
        {
            RequireManageSystem(adminId);
            try { return _dal.LayTatCaQuyen(roleId); }
            catch (Exception) { throw new InvalidOperationException("Không thể tải quyền của vai trò lúc này."); }
        }

        public OperationResult CapNhatTaiKhoan(int adminId,int targetId,string hoTen,string email,string phone,IEnumerable<int> roleIds)
        {
            try
            {
                RequireManageSystem(adminId);
                hoTen=(hoTen??"").Trim();email=(email??"").Trim();phone=(phone??"").Trim();
                if(hoTen.Length<2||hoTen.Length>150)return OperationResult.Fail("Họ tên không hợp lệ.");
                var roles=(roleIds??Enumerable.Empty<int>()).Distinct().ToList();
                if(roles.Count==0)return OperationResult.Fail("Tài khoản phải có ít nhất một vai trò.");
                if(adminId==targetId && _auth.LaAdmin(targetId) && !_dal.DanhSachVaiTroCoTen(roles,"ADMIN")) return OperationResult.Fail("Không thể tự gỡ vai trò ADMIN khỏi tài khoản đang đăng nhập.");
                if(_auth.EmailTonTai(email,targetId))return OperationResult.Fail("Email đã được tài khoản khác sử dụng.");
                _auth.CapNhatThongTin(targetId,hoTen,email,phone);
                _dal.CapNhatVaiTroNguoiDung(targetId,roles);
                return OperationResult.Ok("Đã cập nhật thông tin tài khoản.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(Exception){return OperationResult.Fail("Không thể cập nhật tài khoản lúc này. Vui lòng thử lại.");}
        }

        public OperationResult CapNhatTaiKhoanDocGia(int adminId,int targetId,string hoTen,string email,string phone)
        {
            try
            {
                RequireManageSystem(adminId);
                if(!_dal.LaTaiKhoanDocGiaThuan(targetId))return OperationResult.Fail("Tài khoản không thuộc nhóm độc giả hoặc dữ liệu liên kết không hợp lệ.");
                hoTen=ChuanHoaKhoangTrang(hoTen); email=(email??string.Empty).Trim(); phone=(phone??string.Empty).Trim();
                if(hoTen.Length<2||hoTen.Length>150)return OperationResult.Fail("Họ tên không hợp lệ.");
                if(!string.IsNullOrWhiteSpace(email)&&!Regex.IsMatch(email,@"^[^@\s]+@[^@\s]+\.[^@\s]+$"))return OperationResult.Fail("Email không đúng định dạng.");
                if(!string.IsNullOrWhiteSpace(phone)&&!Regex.IsMatch(phone,@"^[0-9]{10,11}$"))return OperationResult.Fail("Số điện thoại phải gồm từ 10 đến 11 chữ số.");
                if(_auth.EmailTonTai(email,targetId))return OperationResult.Fail("Email đã được tài khoản khác sử dụng.");
                _auth.CapNhatThongTin(targetId,hoTen,email,phone);
                return OperationResult.Ok("Đã cập nhật thông tin tài khoản độc giả.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(Exception){return OperationResult.Fail("Không thể cập nhật tài khoản độc giả lúc này. Vui lòng thử lại.");}
        }

        public OperationResult CapNhatTaiKhoanNhanVien(int adminId,int targetId,string hoTen,string email,string phone,IEnumerable<int> roleIds)
        {
            try
            {
                RequireManageSystem(adminId);
                if(!_dal.LaTaiKhoanNhanVien(targetId))return OperationResult.Fail("Tài khoản không thuộc nhóm nhân viên hoặc không được phép quản lý tại đây.");
                hoTen=ChuanHoaKhoangTrang(hoTen); email=(email??string.Empty).Trim(); phone=(phone??string.Empty).Trim();
                var roles=(roleIds??Enumerable.Empty<int>()).Where(x=>x>0).Distinct().ToList();
                if(hoTen.Length<2||hoTen.Length>150)return OperationResult.Fail("Họ tên không hợp lệ.");
                if(string.IsNullOrWhiteSpace(email))return OperationResult.Fail("Email là bắt buộc đối với tài khoản nhân viên.");
                if(string.IsNullOrWhiteSpace(phone))return OperationResult.Fail("Số điện thoại là bắt buộc đối với tài khoản nhân viên.");
                if(roles.Count==0)return OperationResult.Fail("Tài khoản nhân viên phải có ít nhất một vai trò nhân viên.");
                if(!_dal.DanhSachVaiTroNhanVienHopLe(roles))return OperationResult.Fail("Danh sách vai trò nhân viên không hợp lệ hoặc có vai trò đã ngừng sử dụng.");
                if(!Regex.IsMatch(email,@"^[^@\s]+@[^@\s]+\.[^@\s]+$"))return OperationResult.Fail("Email không đúng định dạng.");
                if(!Regex.IsMatch(phone,@"^[0-9]{10,11}$"))return OperationResult.Fail("Số điện thoại phải gồm từ 10 đến 11 chữ số.");
                if(_auth.EmailTonTai(email,targetId))return OperationResult.Fail("Email đã được tài khoản khác sử dụng.");
                _auth.CapNhatThongTin(targetId,hoTen,email,phone);
                _dal.CapNhatVaiTroNguoiDung(targetId,roles);
                return OperationResult.Ok("Đã cập nhật thông tin tài khoản nhân viên.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(Exception){return OperationResult.Fail("Không thể cập nhật tài khoản nhân viên lúc này. Vui lòng thử lại.");}
        }

        public OperationResult ThemVaiTro(int adminId,string name,string description,IEnumerable<int> permissionIds,out int roleId)
        {
            roleId=0;
            try
            {
                RequireManageSystem(adminId);
                name=ChuanHoaKhoangTrang(name);
                description=ChuanHoaMoTa(description);
                var ids=(permissionIds??Enumerable.Empty<int>()).Where(x=>x>0).Distinct().ToList();
                if(string.IsNullOrWhiteSpace(name))return OperationResult.Fail("Tên vai trò là bắt buộc.","ROLE_NAME_REQUIRED");
                if(name.Length<2||name.Length>100)return OperationResult.Fail("Tên vai trò phải từ 2 đến 100 ký tự.","ROLE_NAME_INVALID");
                if(description!=null&&description.Length>500)return OperationResult.Fail("Mô tả không được vượt quá 500 ký tự.","ROLE_DESCRIPTION_TOO_LONG");
                if(ids.Count==0)return OperationResult.Fail("Vui lòng chọn ít nhất một quyền cho vai trò.","ROLE_PERMISSION_REQUIRED");
                if(TrungTenHienThiVaiTroHeThong(name)||_dal.TenVaiTroTonTai(name))return OperationResult.Fail("Tên vai trò đã tồn tại.","ROLE_NAME_EXISTS");
                roleId=_dal.ThemVaiTroVaQuyen(name,description,ids);
                return OperationResult.Ok("Đã thêm vai trò và phân quyền.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(InvalidOperationException ex)
            {
                if(ex.Message=="ROLE_NAME_EXISTS")return OperationResult.Fail("Tên vai trò đã tồn tại.","ROLE_NAME_EXISTS");
                if(ex.Message=="PERMISSION_REQUIRED")return OperationResult.Fail("Vui lòng chọn ít nhất một quyền cho vai trò.","ROLE_PERMISSION_REQUIRED");
                if(ex.Message=="PERMISSION_INVALID")return OperationResult.Fail("Danh sách quyền không hợp lệ. Vui lòng tải lại và thử lại.","ROLE_PERMISSION_INVALID");
                return OperationResult.Fail("Không thể thêm vai trò lúc này. Vui lòng thử lại.");
            }
            catch(Exception){return OperationResult.Fail("Không thể thêm vai trò lúc này. Vui lòng thử lại.");}
        }

        private static string ChuanHoaKhoangTrang(string value)
        {
            return Regex.Replace((value??string.Empty).Trim(), @"\s+", " ");
        }

        private static string ChuanHoaMoTa(string value)
        {
            var text=(value??string.Empty).Trim();
            return text.Length==0?null:text;
        }

        private static bool TrungTenHienThiVaiTroHeThong(string name)
        {
            string normalized=ChuanHoaKhoangTrang(name);
            return string.Equals(normalized,"Quản trị viên",StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized,"Độc giả",StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized,"Nhân viên mượn trả",StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalized,"Quản lý kho",StringComparison.OrdinalIgnoreCase);
        }


        public OperationResult CapNhatVaiTro(int adminId,int roleId,string name,string description,bool enabled)
        {
            try
            {
                RequireManageSystem(adminId);
                var dt=_dal.LayVaiTro(roleId);if(dt.Rows.Count==0)return OperationResult.Fail("Không tìm thấy vai trò.");
                var old=Convert.ToString(dt.Rows[0]["TenVaiTro"]);name=(name??"").Trim();
                bool system=SystemRoles.Contains(old,StringComparer.OrdinalIgnoreCase);
                if(system&&!string.Equals(old,name,StringComparison.OrdinalIgnoreCase))return OperationResult.Fail("Không thể đổi tên vai trò hệ thống vì source đang sử dụng mã vai trò này.");
                if(string.Equals(old,"ADMIN",StringComparison.OrdinalIgnoreCase)&&!enabled)return OperationResult.Fail("Không thể ngừng vai trò ADMIN của hệ thống.");
                if(name.Length<2||name.Length>100)return OperationResult.Fail("Tên vai trò không hợp lệ.");
                if((!system&&TrungTenHienThiVaiTroHeThong(name))||_dal.TenVaiTroTonTai(name,roleId))return OperationResult.Fail("Tên vai trò đã tồn tại.");
                _dal.CapNhatVaiTro(roleId,name,(description??"").Trim(),enabled);
                return OperationResult.Ok("Đã cập nhật vai trò.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(Exception){return OperationResult.Fail("Không thể cập nhật vai trò lúc này. Vui lòng thử lại.");}
        }

        public OperationResult CapNhatVaiTroVaQuyen(int adminId,int roleId,string name,string description,bool enabled,IEnumerable<int> permissionIds)
        {
            try
            {
                RequireManageSystem(adminId);
                var role=_dal.LayVaiTro(roleId);if(role.Rows.Count==0)return OperationResult.Fail("Không tìm thấy vai trò.");
                string old=Convert.ToString(role.Rows[0]["TenVaiTro"]);
                name=(name??"").Trim();description=(description??"").Trim();
                var ids=(permissionIds??Enumerable.Empty<int>()).Distinct().ToList();
                bool system=SystemRoles.Contains(old,StringComparer.OrdinalIgnoreCase);
                bool admin=string.Equals(old,"ADMIN",StringComparison.OrdinalIgnoreCase);

                if(system&&!string.Equals(old,name,StringComparison.OrdinalIgnoreCase))return OperationResult.Fail("Không thể đổi tên vai trò hệ thống.");
                if(admin&&!enabled)return OperationResult.Fail("Không thể ngừng vai trò ADMIN của hệ thống.");
                if(name.Length<2||name.Length>100)return OperationResult.Fail("Tên vai trò phải từ 2 đến 100 ký tự.");
                if((!system&&TrungTenHienThiVaiTroHeThong(name))||_dal.TenVaiTroTonTai(name,roleId))return OperationResult.Fail("Tên vai trò đã tồn tại.");

                if(admin)
                {
                    // ADMIN luôn giữ nguyên tập quyền hiện tại; chỉ cho sửa mô tả.
                    _dal.CapNhatVaiTro(roleId,old,description,true);
                    return OperationResult.Ok("Đã cập nhật thông tin vai trò ADMIN.");
                }

                if(ids.Count==0)return OperationResult.Fail("Vui lòng chọn ít nhất một quyền cho vai trò.");
                _dal.CapNhatVaiTroVaQuyen(roleId,name,description,enabled,ids);
                return OperationResult.Ok("Đã cập nhật vai trò và quyền.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(InvalidOperationException ex)
            {
                if(ex.Message=="ROLE_NAME_EXISTS")return OperationResult.Fail("Tên vai trò đã tồn tại.");
                if(ex.Message=="ROLE_NOT_FOUND")return OperationResult.Fail("Không tìm thấy vai trò.");
                return OperationResult.Fail("Không thể cập nhật vai trò lúc này. Vui lòng thử lại.");
            }
            catch(Exception){return OperationResult.Fail("Không thể cập nhật vai trò lúc này. Vui lòng thử lại.");}
        }

        public OperationResult LuuPhanQuyen(int adminId,int roleId,IEnumerable<int> permissionIds)
        {
            try
            {
                RequireManageSystem(adminId);
                var role=_dal.LayVaiTro(roleId);if(role.Rows.Count==0)return OperationResult.Fail("Không tìm thấy vai trò.");
                string roleName=Convert.ToString(role.Rows[0]["TenVaiTro"]);
                if(string.Equals(roleName,"ADMIN",StringComparison.OrdinalIgnoreCase)) return OperationResult.Fail("Vai trò ADMIN hệ thống luôn giữ toàn bộ quyền và không chỉnh trực tiếp tại đây.");
                var ids=(permissionIds??Enumerable.Empty<int>()).Distinct().ToList();
                if(ids.Count==0)return OperationResult.Fail("Vui lòng chọn ít nhất một quyền cho vai trò.");
                _dal.CapNhatQuyenVaiTro(roleId,ids);
                return OperationResult.Ok("Đã cập nhật phân quyền.");
            }
            catch(UnauthorizedAccessException ex){return OperationResult.Fail(ex.Message);}
            catch(Exception){return OperationResult.Fail("Không thể cập nhật phân quyền lúc này. Vui lòng thử lại.");}
        }
    }
}
