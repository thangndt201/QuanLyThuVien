using System;
using System.Collections.Generic;
using System.Data;
using QLThuVien.BUS.QuanLyDocGia;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.ET.DungChung;

namespace QLThuVien.GUI.ViewModels.QuanLyDocGia
{
    public class DocGiaViewModel
    {
        private readonly DocGiaBUS _bus = new DocGiaBUS();
        private readonly XacThucBUS _auth = new XacThucBUS();
        public DataTable Tim(string q, int trangThai, string trangThaiTaiKhoan) { return _bus.LayDanhSach(q, trangThai, trangThaiTaiKhoan); }
        public PagedDataTableResult TimPage(string q,int trangThai,string trangThaiTaiKhoan,int pageNumber,int pageSize) { return _bus.LayDanhSachPage(q,trangThai,trangThaiTaiKhoan,pageNumber,pageSize); }
        public DataTable ChiTiet(int id) { return _bus.LayChiTiet(id); }
        public DataTable DangMuon(int id) { return _bus.LayDangMuon(id); }
        public DataTable LichSu(int id) { return _bus.LayLichSuMuonTra(id); }
        public DataTable KhoanPhat(int id) { return _bus.LayKhoanPhat(id); }
        public List<LookupItem> DocGiaChuaCoThe() { return _bus.LayDocGiaChuaCoThe(); }
        public OperationResult Them(string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email, string diaChi, int? userId) { return _bus.Them(hoTen, ngaySinh, gioiTinh, sdt, email, diaChi, userId); }
        public OperationResult Sua(int id, string hoTen, DateTime? ngaySinh, byte? gioiTinh, string sdt, string email, string diaChi) { return _bus.Sua(id, hoTen, ngaySinh, gioiTinh, sdt, email, diaChi); }
        public OperationResult Xoa(int id) { return _bus.Xoa(id); }
        public OperationResult NgungHoatDong(int id, string lyDo, int? userId) { return _bus.NgungHoatDong(id, lyDo, userId); }
        public OperationResult KichHoatLai(int id, int? userId) { return _bus.KichHoatLai(id, userId); }
        public OperationResult CapTaiKhoan(int docGiaId, string username, string password, string confirmPassword) { return _auth.CapTaiKhoanChoDocGia(docGiaId, username, password, confirmPassword); }
        public OperationResult CapThe(int docGiaId, DateTime ngayCap, DateTime ngayHetHan, string ghiChu, int? userId) { return _bus.CapThe(docGiaId, ngayCap, ngayHetHan, ghiChu, userId); }
        public OperationResult CapTheMacDinh(int docGiaId,string ghiChu,int? userId){return _bus.CapTheMacDinh(docGiaId,ghiChu,userId);}
        public OperationResult GiaHanTheMacDinh(int theId,int? userId){return _bus.GiaHanTheMacDinh(theId,userId);}
    }
}
