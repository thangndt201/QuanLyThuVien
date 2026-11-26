using System;

namespace QLThuVien.ET.TrangChu
{
    public class ThongBaoHeThong
    {
        public string TieuDe { get; set; }
        public DateTime ThoiGian { get; set; }

        /// <summary>
        /// Loai thong bao dung de chon mau cham tron: "info", "warning", "success"
        /// </summary>
        public string Loai { get; set; }
    }
}
