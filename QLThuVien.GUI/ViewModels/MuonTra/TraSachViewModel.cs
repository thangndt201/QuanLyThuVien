using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.MuonTra;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;

namespace QLThuVien.GUI.ViewModels.MuonTra
{
    public class TraSachViewModel
    {
        private readonly MuonTraBUS _bus=new MuonTraBUS();
        public int SoNgayCanhBaoSapDenHan { get { return _bus.SoNgayCanhBaoSapDenHan; } }
        public List<DongTraSach> LaySachChuaTra(){return _bus.LaySachChuaTra();}
        public OperationResult XacNhan(YeuCauTraSach request,int? nguoiThucHienId=null){return _bus.TraNhieuSach(request,nguoiThucHienId);}
    }
}
