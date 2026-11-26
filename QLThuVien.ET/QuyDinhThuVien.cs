using System;

namespace QLThuVien.ET.QuanTriHeThong
{
    public class QuyDinhThuVien
    {
        public string Ma { get; set; }
        public string Ten { get; set; }
        public string Nhom { get; set; }
        public string MoTa { get; set; }
        public string DonVi { get; set; }
        public string GiaTri { get; set; }
        public string GiaTriBanDau { get; set; }
        public bool DaTonTai { get; set; }
        public string KieuDuLieu { get; set; }
        public decimal ToiThieu { get; set; }
        public decimal ToiDa { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public string PhamVi => "Từ " + ToiThieu.ToString("N0") + " đến " + ToiDa.ToString("N0") + " " + DonVi;
    }
}
