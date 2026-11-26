using System.Collections.Generic;
using System.Data;
using System.Linq;
using QLThuVien.BUS.QuanTriHeThong;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanTriHeThong;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.GUI.ViewModels.QuanTriHeThong
{
    public class QuyDinhViewModel
    {
        private readonly QuyDinhBUS _bus=new QuyDinhBUS();
        public List<QuyDinhThuVien> LayDanhSach(){return _bus.LayDanhSach();}
        public OperationResult Luu(NguoiDungSession session,IEnumerable<QuyDinhThuVien> items){return _bus.Luu(session,items.ToList());}
    }
}
