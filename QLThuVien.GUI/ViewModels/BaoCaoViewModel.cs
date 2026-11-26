using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.BaoCaoThongKe;
using QLThuVien.ET.BaoCaoThongKe;
using QLThuVien.ET.DungChung;

namespace QLThuVien.GUI.ViewModels.BaoCaoThongKe
{
    public class BaoCaoViewModel
    {
        private readonly BaoCaoBUS _bus=new BaoCaoBUS();
        public DuLieuBaoCao TaiBaoCao(BoLocBaoCao filter){return _bus.Load(filter);}
        public DuLieuXuatBaoCao XuatBaoCao(BoLocBaoCao filter){return _bus.Export(filter);}
        public List<LookupItem> LayTheLoai(){return _bus.LayTheLoai();}
        public List<string> LayKhuVuc(){return _bus.LayKhuVuc();}
        public List<int> LayTang(){return _bus.LayTang();}
    }
}
