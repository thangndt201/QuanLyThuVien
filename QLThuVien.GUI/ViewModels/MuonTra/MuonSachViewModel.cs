using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.MuonTra;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;

namespace QLThuVien.GUI.ViewModels.MuonTra
{
    public class MuonSachViewModel
    {
        private readonly MuonTraBUS _bus=new MuonTraBUS();
        public int SoNgayMuon { get { return _bus.SoNgayMuon; } }
        public int SoNgayCanhBaoSapDenHan { get { return _bus.SoNgayCanhBaoSapDenHan; } }
        public List<ThongTinMuonCuaDocGia> LayDocGia(){return _bus.LayDocGiaMuonLookup();}
        public List<BanSachTraCuu> LayBanSach(){return _bus.LayBanSachLookup();}
        public BanSachTraCuu TimBanSachTheoMa(string ma){return _bus.TimBanSachTheoMa(ma);}
        public DataTable LayDangMuon(){return _bus.LaySachDangMuon();}
        public List<DongLichSuMuonTra> LayChiTietPhieuMuon(int phieuMuonId) { return _bus.LayChiTietLichSuMuonTra(phieuMuonId); }
        public PagedDataTableResult LayDangMuonPage(string search,string dueFilter,int pageNumber,int pageSize){return _bus.LaySachDangMuonPage(search,dueFilter,pageNumber,pageSize);}
        public OperationResult KiemTraThem(ThongTinMuonCuaDocGia r,BanSachTraCuu b,IEnumerable<DongPhieuMuonMoi> items){return _bus.KiemTraThemBanSach(r,b,items);}
        public OperationResult XacNhan(ThongTinMuonCuaDocGia r,IList<DongPhieuMuonMoi> items,string ghiChu,int? nguoiThucHienId=null){return _bus.MuonNhieuSach(r,items,ghiChu,nguoiThucHienId);}
        public OperationResult KiemTraChinhSuaPhieuMuon(int phieuMuonId) { return _bus.KiemTraChinhSuaPhieuMuon(phieuMuonId); }
        public PhieuMuonChinhSua LayPhieuMuonChinhSua(int phieuMuonId){return _bus.LayPhieuMuonChinhSua(phieuMuonId);}
        public OperationResult CapNhatPhieuMuon(PhieuMuonChinhSua model,int? nguoiThucHienId=null){return _bus.CapNhatPhieuMuon(model,nguoiThucHienId);}
    }
}
