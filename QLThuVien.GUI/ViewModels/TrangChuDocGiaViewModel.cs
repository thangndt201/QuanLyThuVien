using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.DungChung;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.ViewModels.TrangChu
{
    public class TrangChuDocGiaViewModel
    {
        private readonly LibraryBUS _library=new LibraryBUS();
        public DataTable LayTongQuan(NguoiDungSession session){return _library.LayTongQuanDocGiaCuaToi(session);}
        public DataTable LayDangMuon(NguoiDungSession session){return _library.LaySachDangMuonCuaToi(session);}
        public DataTable LayKhoanPhat(NguoiDungSession session){return _library.LayKhoanPhatCuaToi(session);}
    }
}
