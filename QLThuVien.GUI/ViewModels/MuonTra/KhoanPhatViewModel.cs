using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.MuonTra;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;

namespace QLThuVien.GUI.ViewModels.MuonTra
{
    public class KhoanPhatViewModel
    {
        private readonly MuonTraBUS _bus=new MuonTraBUS();
        public DataTable LayDanhSach(){return _bus.LayKhoanPhat();}
        public List<ThongTinMuonCuaDocGia> LayDocGia(){return _bus.LayDocGiaMuonLookup();}
        public PagedDataTableResult LayDanhSachPage(string search,int status,int? loaiPhat,int pageNumber,int pageSize){return _bus.LayKhoanPhatPage(search,status,loaiPhat,pageNumber,pageSize);}
        public OperationResult ThanhToan(int id,string ghiChu,int? nguoiThuId){return _bus.ThanhToanPhat(id,ghiChu,nguoiThuId);}
    }
}
