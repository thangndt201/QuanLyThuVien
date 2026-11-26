using System;
using System.Collections.Generic;
using System.Data;
using QLThuVien.BUS.QuanLyDocGia;
using QLThuVien.ET.DungChung;

namespace QLThuVien.GUI.ViewModels.QuanLyDocGia
{
    public class TheDocGiaViewModel
    {
        private readonly DocGiaBUS _bus = new DocGiaBUS();
        public DataTable Tim(string q, string trangThai, string thoiHan) { return _bus.LayDanhSachThe(q, trangThai, thoiHan); }
        public PagedDataTableResult TimPage(string q,string trangThai,string thoiHan,int pageNumber,int pageSize) { return _bus.LayDanhSachThePage(q,trangThai,thoiHan,pageNumber,pageSize); }
        public DataTable ChiTiet(int id) { return _bus.LayChiTietThe(id); }
        public DataTable LichSu(string q, int hanhDong, DateTime? tuNgay, DateTime? denNgay) { return _bus.LayLichSuThe(q, hanhDong, tuNgay, denNgay); }
        public DataTable LichSuTheoThe(int theId) { return _bus.LayLichSuTheTheoThe(theId); }
        public List<LookupItem> DocGiaChuaCoThe() { return _bus.LayDocGiaChuaCoThe(); }
        public OperationResult Cap(int docGiaId, DateTime ngayCap, DateTime ngayHetHan, string ghiChu, int? userId) { return _bus.CapThe(docGiaId, ngayCap, ngayHetHan, ghiChu, userId); }
        public OperationResult GiaHan(int theId, DateTime hanMoi, string lyDo, int? userId) { return _bus.GiaHanThe(theId, hanMoi, lyDo, userId); }
        public OperationResult CapMacDinh(int docGiaId,string ghiChu,int? userId){return _bus.CapTheMacDinh(docGiaId,ghiChu,userId);}
        public OperationResult GiaHanMacDinh(int theId,int? userId){return _bus.GiaHanTheMacDinh(theId,userId);}
        public OperationResult CapNhatGhiChu(int theId,string ghiChu){return _bus.CapNhatGhiChuThe(theId,ghiChu);}
        public OperationResult NgungHoatDong(int theId, string lyDo, int? userId) { return _bus.NgungHoatDongThe(theId, lyDo, userId); }
        public OperationResult KichHoatLai(int theId, int? userId) { return _bus.KichHoatLaiThe(theId, userId); }
    }
}
