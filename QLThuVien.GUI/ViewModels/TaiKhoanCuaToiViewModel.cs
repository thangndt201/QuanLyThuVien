using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.QuanTriHeThong;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.ViewModels.TaiKhoan
{
    public class TaiKhoanCuaToiViewModel
    {
        private readonly LibraryBUS _library=new LibraryBUS();
        private readonly QuanTriHeThongBUS _admin=new QuanTriHeThongBUS();
        public DataTable LayThongTinDocGia(NguoiDungSession session){return _library.LayThongTinDocGiaCuaToi(session);}
        public DataTable LayDangMuon(NguoiDungSession session){return _library.LaySachDangMuonCuaToi(session);}
        public DataTable LayLichSu(NguoiDungSession session){return _library.LayLichSuMuonTraCuaToi(session);}
        public DataTable LayKhoanPhat(NguoiDungSession session){return _library.LayKhoanPhatCuaToi(session);}
        public DataTable LayTaiKhoan(int userId){return _admin.LayTaiKhoanCuaToi(userId);}
        public DataTable LayQuyen(int userId){return _admin.LayQuyenCuaToi(userId);}
    }
}
