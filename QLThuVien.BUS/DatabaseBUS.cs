using QLThuVien.DAL.CoSoDuLieu;

namespace QLThuVien.BUS.CoSoDuLieu
{
    public class DatabaseBUS
    {
        public bool KiemTraKetNoi(out string message)
        {
            return KetNoiCSDLHelper.KiemTraKetNoi(out message);
        }
    }
}
