using System;

namespace QLThuVien.ET.TrangChu
{
    public class SachQuaHan
    {
        public string TenSach { get; set; }
        public string MaPhieuMuon { get; set; }
        public int SoNgayQuaHan { get; set; }
        public DateTime NgayMuon { get; set; }
        public DateTime HanTra { get; set; }
        public string TenDocGia { get; set; }
        public string TextQuaHan { get { return "Quá hạn " + SoNgayQuaHan + " ngày"; } }
    }
}
