using System;
using System.Collections.Generic;
using System.Data;
using QLThuVien.BUS.MuonTra;
using QLThuVien.BUS.QuanLyDocGia;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.BUS.DungChung
{
    public class LibraryBUS
    {
        private readonly LibraryDAL _dal = new LibraryDAL();
        private readonly DocGiaBUS _docGia = new DocGiaBUS();
        public List<LookupItem> LayDocGiaHoatDong(){return _dal.LayDocGiaHoatDong();}
        public List<LookupItem> LayDauSachHoatDong(){return _dal.LayDauSachHoatDong();}
        public DataTable LaySachDangMuon(){return _dal.LaySachDangMuon();}
        public OperationResult MuonSach(string soThe,string maBanSach,DateTime hanTra,string ghiChu)
        {
            var flow=new MuonTraBUS();
            var reader=flow.LayDocGiaMuonLookup().Find(x=>string.Equals(x.SoThe,(soThe??"").Trim(),StringComparison.OrdinalIgnoreCase));
            var copy=flow.TimBanSachTheoMa(maBanSach);
            if(copy==null)return OperationResult.Fail("Không tìm thấy bản sách.");
            return flow.MuonNhieuSach(reader,new List<DongPhieuMuonMoi>{new DongPhieuMuonMoi{BanSachId=copy.BanSachId}},ghiChu);
        }

        public DataTable LayDanhSachTraSach(){return _dal.LayDanhSachTraSach();}
        public OperationResult TraSach(string maPhieuMuon,string maBanSach,byte tinhTrangKhiTra,string tinhTrang,string ghiChu)
        {
            if(string.IsNullOrWhiteSpace(maPhieuMuon)||string.IsNullOrWhiteSpace(maBanSach)) return OperationResult.Fail("Vui lòng nhập mã phiếu mượn và mã bản sách.");
            if(tinhTrangKhiTra<1||tinhTrangKhiTra>4) return OperationResult.Fail("Tình trạng khi trả không hợp lệ.");
            if(tinhTrangKhiTra!=(byte)TinhTrangKhiTraSach.BinhThuong && string.IsNullOrWhiteSpace(ghiChu)) return OperationResult.Fail("Vui lòng nhập ghi chú tình trạng khi sách hư hỏng hoặc mất.");
            var flow=new MuonTraBUS();
            var selected=flow.LaySachChuaTra().Find(x=>string.Equals(x.MaPhieuMuon,maPhieuMuon.Trim(),StringComparison.OrdinalIgnoreCase)&&
                (string.Equals(x.MaBanSach,maBanSach.Trim(),StringComparison.OrdinalIgnoreCase)||string.Equals(x.MaVach,maBanSach.Trim(),StringComparison.OrdinalIgnoreCase)));
            if(selected==null)return OperationResult.Fail("Không tìm thấy lượt mượn chưa trả.");
            selected.Chon=true;selected.TinhTrangKhiTra=(TinhTrangKhiTraSach)tinhTrangKhiTra;selected.GhiChu=ghiChu;
            return flow.TraNhieuSach(new YeuCauTraSach{PhieuMuonId=selected.PhieuMuonId,Items=new List<DongTraSach>{selected}});
        }
        public DataTable LayDanhSachGiaHan(){return _dal.LayDanhSachGiaHan();}
        public OperationResult GiaHan(int chiTietId,int soNgay){var flow=new MuonTraBUS();if(soNgay!=flow.SoNgayGiaHan)return OperationResult.Fail("Số ngày gia hạn phải theo Quy định thư viện.");return flow.GiaHan(chiTietId);}
        public DataTable LayTheDocGia(){return _docGia.LayDanhSachThe(string.Empty,string.Empty,string.Empty);}
        public OperationResult CapThe(int docGiaId,DateTime ngayHetHan){return _docGia.CapThe(docGiaId,DateTime.Today,ngayHetHan,string.Empty,null);}
        public OperationResult GiaHanThe(int id){return _docGia.GiaHanTheMacDinh(id,null);}
        public DataTable LayPhieuNhap(){return _dal.LayPhieuNhap();}
        public OperationResult NhapSach(string ma,int dauSachId,int soLuong,decimal donGia,string ncc,string ghiChu)
        {
            int? supplier=null;
            foreach(DataRow row in new NhaCungCapBUS().TimKiem("",true).Rows)
                if(string.Equals(Convert.ToString(row["TenNhaCungCap"]),(ncc??"").Trim(),StringComparison.OrdinalIgnoreCase))supplier=Convert.ToInt32(row["Id"]);
            return new QuanLySachBUS().TaoPhieuNhap(new PhieuNhapDraft{NgayNhap=DateTime.Today,NhaCungCapId=supplier,GhiChu=ghiChu,ChiTiet=new List<NhapSachItem>{new NhapSachItem{DauSachId=dauSachId,SoLuong=soLuong,DonGia=donGia}}});
        }
        public DataTable LayKhoanPhat(){return _dal.LayKhoanPhat();}
        public DataTable LayChiTietSachCongKhai(int dauSachId){return _dal.LayChiTietSachCongKhai(dauSachId);}
        public DataTable LayViTriSachCongKhai(int dauSachId){return _dal.LayViTriSachCongKhai(dauSachId);}
        public DataTable LayThongTinDocGiaCuaToi(NguoiDungSession session){RequireReaderSession(session);return _dal.LayThongTinDocGiaTheoNguoiDung(session.Id);}
        public DataTable LayTongQuanDocGiaCuaToi(NguoiDungSession session){RequireReaderSession(session);return _dal.LayTongQuanDocGiaTheoNguoiDung(session.Id);}
        public DataTable LaySachDangMuonCuaToi(NguoiDungSession session){RequireActiveReaderSession(session);return _dal.LaySachDangMuonTheoNguoiDung(session.Id);}
        public DataTable LayLichSuMuonTraCuaToi(NguoiDungSession session){RequireActiveReaderSession(session);return _dal.LayLichSuMuonTraTheoNguoiDung(session.Id);}
        public DataTable LayKhoanPhatCuaToi(NguoiDungSession session){RequireActiveReaderSession(session);return _dal.LayKhoanPhatTheoNguoiDung(session.Id);}

        public DataTable TraCuuSachDungChung(string q){return _dal.TraCuuSachDungChung(q);}
        public PagedDataTableResult TraCuuSachDungChungPage(string q,int? theLoaiId,int? tacGiaId,int availability,int pageNumber,int pageSize){return _dal.TraCuuSachDungChungPage(q,theLoaiId,tacGiaId,availability,QuyTacPhanTrang.NormalizePageNumber(pageNumber),QuyTacPhanTrang.NormalizePageSize(pageSize));}

        // Đối chiếu loại phiên và quyền độc giả trước khi đọc dữ liệu cá nhân.
        private static void RequireReaderSession(NguoiDungSession session)
        {
            if(session==null||session.IsGuest||session.Id<=0||!session.CoVaiTro("DOCGIA"))
                throw new UnauthorizedAccessException("Phiên độc giả không hợp lệ.");
        }

        private void RequireActiveReaderSession(NguoiDungSession session)
        {
            RequireReaderSession(session);
            if(!_dal.LaDocGiaHoatDongTheoNguoiDung(session.Id))
                throw new UnauthorizedAccessException("Hồ sơ độc giả chưa được liên kết hoặc đã ngừng hoạt động. Vui lòng liên hệ thư viện.");
        }

        public DataTable LayLichSuTheDocGia(){return _docGia.LayLichSuThe(string.Empty,0,null,null);}

    }
}
