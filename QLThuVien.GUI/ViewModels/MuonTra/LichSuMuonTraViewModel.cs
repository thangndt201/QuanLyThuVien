using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.MuonTra;
using QLThuVien.ET.MuonTra;

namespace QLThuVien.GUI.ViewModels.MuonTra
{
    public class LichSuMuonTraViewModel
    {
        private readonly MuonTraBUS _bus = new MuonTraBUS();
        public List<TongQuanLichSuMuonTra> LayDanhSach() { return _bus.LayLichSuMuonTra(); }
        public List<DongLichSuMuonTra> LayChiTiet(int phieuMuonId) { return _bus.LayChiTietLichSuMuonTra(phieuMuonId); }
    }
}
