using System.Collections.Generic;
using QLThuVien.DAL.TrangChu;
using QLThuVien.ET.TrangChu;

namespace QLThuVien.BUS.TrangChu
{
    public class TrangChuBUS
    {
        private readonly TrangChuDAL _dal = new TrangChuDAL();
        public ThongKeTongQuan LayThongKeTongQuan() { return _dal.LayThongKeTongQuan(); }
        public List<PhieuMuonGanDay> LayPhieuMuonGanDay(int soLuong=5) { return _dal.LayPhieuMuonGanDay(soLuong); }
        public List<SachQuaHan> LaySachQuaHan(int soLuong=5) { return _dal.LaySachQuaHan(soLuong); }
        public List<MucMuonTheoThang> LayMuonTheoThang(int soThang=6) { return _dal.LayMuonTheoThang(soThang); }
        public List<TyLeTheLoai> LayTyLeMuonTheoTheLoai(int soLuong=5) { return _dal.LayTyLeMuonTheoTheLoai(soLuong); }
        public List<ThongBaoHeThong> LayThongBaoGanDay() { return _dal.LayThongBaoGanDay(); }
    }
}
