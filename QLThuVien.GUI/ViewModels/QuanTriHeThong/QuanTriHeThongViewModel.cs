using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.QuanTriHeThong;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.DungChung;

namespace QLThuVien.GUI.ViewModels.QuanTriHeThong
{
    public class QuanTriHeThongViewModel
    {
        private readonly XacThucBUS _auth=new XacThucBUS();
        private readonly QuanTriHeThongBUS _admin=new QuanTriHeThongBUS();
        public DataTable LayTaiKhoan(int adminId){return _auth.LayDanhSachTaiKhoan(adminId);}
        public PagedDataTableResult LayTaiKhoanPage(int adminId,string search,string role,int status,string accountGroup,int pageNumber,int pageSize){return _auth.LayDanhSachTaiKhoanPage(adminId,search,role,status,accountGroup,pageNumber,pageSize);}
        public OperationResult DoiTrangThaiTaiKhoan(int adminId,int targetId,bool enabled,string lyDo = null){return _auth.DoiTrangThaiTaiKhoan(adminId,targetId,enabled,lyDo);}
        public DataTable LayLichSuTrangThaiTaiKhoan(int adminId,int targetId){return _auth.LayLichSuTrangThaiTaiKhoan(adminId,targetId);}
        public OperationResult DatLaiMatKhau(int adminId,int targetId,string password){return _auth.DatLaiMatKhau(adminId,targetId,password);}
        public List<LookupItem> LayVaiTroLuaChon(int adminId){return _admin.LayVaiTroLuaChon(adminId);}
        public List<LookupItem> LayVaiTroNhanVienLuaChon(int adminId){return _admin.LayVaiTroNhanVienLuaChon(adminId);}
        public OperationResult ThemTaiKhoanNhanVien(int adminId,string hoTen,string tenDangNhap,string email,string phone,string password,string confirm,IEnumerable<int> roleIds,out int userId){return _auth.ThemTaiKhoanNhanVien(adminId,hoTen,tenDangNhap,email,phone,password,confirm,roleIds,out userId);}
        public List<int> LayVaiTroIds(int adminId,int targetId){return _admin.LayVaiTroIds(adminId,targetId);}
        public OperationResult CapNhatTaiKhoan(int adminId,int targetId,string name,string email,string phone,IEnumerable<int> roleIds){return _admin.CapNhatTaiKhoan(adminId,targetId,name,email,phone,roleIds);}
        public OperationResult CapNhatTaiKhoanDocGia(int adminId,int targetId,string name,string email,string phone){return _admin.CapNhatTaiKhoanDocGia(adminId,targetId,name,email,phone);}
        public OperationResult CapNhatTaiKhoanNhanVien(int adminId,int targetId,string name,string email,string phone,IEnumerable<int> roleIds){return _admin.CapNhatTaiKhoanNhanVien(adminId,targetId,name,email,phone,roleIds);}
        public DataTable LayDanhSachVaiTro(int adminId){return _admin.LayDanhSachVaiTro(adminId);}
        public DataTable LayVaiTro(int adminId,int roleId){return _admin.LayVaiTro(adminId,roleId);}
        public DataTable LayTatCaQuyen(int adminId){return _admin.LayTatCaQuyen(adminId);}
        public DataTable LayQuyenVaiTro(int adminId,int roleId){return _admin.LayQuyenVaiTro(adminId,roleId);}
        public OperationResult ThemVaiTro(int adminId,string name,string description,IEnumerable<int> permissionIds,out int roleId){return _admin.ThemVaiTro(adminId,name,description,permissionIds,out roleId);}
        public OperationResult CapNhatVaiTro(int adminId,int roleId,string name,string description,bool enabled){return _admin.CapNhatVaiTro(adminId,roleId,name,description,enabled);}
        public OperationResult CapNhatVaiTroVaQuyen(int adminId,int roleId,string name,string description,bool enabled,IEnumerable<int> permissionIds){return _admin.CapNhatVaiTroVaQuyen(adminId,roleId,name,description,enabled,permissionIds);}
        public OperationResult LuuPhanQuyen(int adminId,int roleId,IEnumerable<int> permissionIds){return _admin.LuuPhanQuyen(adminId,roleId,permissionIds);}
        public DataTable LayQuyenCuaToi(int userId){return _admin.LayQuyenCuaToi(userId);}
        public DataTable LayTaiKhoanCuaToi(int userId){return _admin.LayTaiKhoanCuaToi(userId);}
    }
}
