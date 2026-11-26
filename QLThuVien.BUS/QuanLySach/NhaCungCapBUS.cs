using System;
using System.Data;
using System.Collections.Generic;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.BUS.QuanLySach
{
    public sealed class NhaCungCapBUS
    {
        private readonly NhaCungCapDAL _dal=new NhaCungCapDAL();
        public DataTable TimKiem(string search="",bool onlyActive=false) { return _dal.TimKiem(search,onlyActive); }
        public NhaCungCap LayTheoId(int id) { return _dal.LayTheoId(id); }
        public bool DaDuocSuDung(int id){return _dal.DaDuocSuDung(id);}
        public OperationResult Luu(NhaCungCap n)
        {
            var access=XacThucBUS.CheckBusinessPermission("SACH_QUANLY");if(!access.Success)return access;
            if(n==null)return OperationResult.Fail("Dữ liệu nhà cung cấp không hợp lệ.");
            var values = new Dictionary<string, string>
            {
                {"TenNhaCungCap", n.TenNhaCungCap}, {"DiaChi", n.DiaChi},
                {"SoDienThoai", n.SoDienThoai}, {"Email", n.Email}, {"GhiChu", n.GhiChu}
            };
            try { CrudBUS.ValidateCatalogFields("NhaCungCap", values); }
            catch (CrudBUS.CatalogFieldException ex) { return OperationResult.Fail(ex.Message, ex.Field); }
            n.TenNhaCungCap = values["TenNhaCungCap"];
            n.DiaChi = values["DiaChi"];
            n.SoDienThoai = values["SoDienThoai"];
            n.Email = values["Email"];
            n.GhiChu = values["GhiChu"];
            return _dal.Luu(n);
        }
        public OperationResult DoiTrangThai(int id,bool active)
        { var access=XacThucBUS.CheckBusinessPermission("SACH_QUANLY");if(!access.Success)return access;return id<=0?OperationResult.Fail("Nhà cung cấp không hợp lệ."):_dal.DoiTrangThai(id,active); }
    }
}
