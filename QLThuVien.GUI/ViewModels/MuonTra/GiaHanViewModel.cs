using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.MuonTra;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;

namespace QLThuVien.GUI.ViewModels.MuonTra
{
    public class GiaHanViewModel
    {
        private readonly MuonTraBUS _warningBus=new MuonTraBUS();
        public int SoNgayCanhBaoSapDenHan { get { return _warningBus.SoNgayCanhBaoSapDenHan; } }
        public List<LookupItem> DieuKienLoc { get { return new List<LookupItem> {
            new LookupItem {Id=-1,Text="Tất cả"},
            new LookupItem {Id=(int)LyDoKhongGiaHan.Eligible,Text="Có thể gia hạn"},
            new LookupItem {Id=-2,Text="Không thể gia hạn"}
        }; } }
        public IEnumerable<ThongTinGiaHan> LocDieuKien(IEnumerable<ThongTinGiaHan> items,int reason)
        {
            if(reason==-1)return items;
            if(reason==-2)return items.Where(x=>!x.CoTheGiaHan);
            return items.Where(x=>x.CoTheGiaHan);
        }
        private readonly MuonTraBUS _bus=new MuonTraBUS();
        public int SoNgayGiaHan { get { return _bus.SoNgayGiaHan; } }
        public int SoLanGiaHanToiDa { get { return _bus.SoLanGiaHanToiDa; } }
        public List<ThongTinMuonCuaDocGia> LayDocGia(){return _bus.LayDocGiaMuonLookup();}
        public List<ThongTinGiaHan> LayDanhSach(){return _bus.LayDanhSachGiaHan();}
        public List<DongLichSuMuonTra> LayChiTietPhieuMuon(int phieuMuonId){return _bus.LayChiTietLichSuMuonTra(phieuMuonId);}
        public OperationResult GiaHan(int id){return _bus.GiaHan(id);}
        public OperationResult GiaHan(ThongTinGiaHan item){return _bus.GiaHan(item.ChiTietPhieuMuonId,item.HanTra,item.SoLanGiaHan);}
    }
}
