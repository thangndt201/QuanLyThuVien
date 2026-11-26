using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using QLThuVien.ET.DungChung;

namespace QLThuVien.ET.BaoCaoThongKe
{
    public static class MaBaoCao
    {
        public const string Inventory = "KHO";
        public const string Circulation = "MUON_TRA";
        public const string Penalty = "KHOAN_PHAT";
        public const string Reader = "DOC_GIA";
        public const string Acquisition = "NHAP_SACH";
    }

    /// <summary>
    /// Bộ lọc dùng chung giữa grid, summary và export của Phase 7.
    /// Ý nghĩa TrangThai/Phu thuộc từng loại báo cáo và được BaoCaoDAL xử lý theo whitelist cố định.
    /// </summary>
    public class BoLocBaoCao
    {
        public string ReportCode { get; set; }
        public string SearchText { get; set; }
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }
        public int TrangThai { get; set; }
        public int Phu { get; set; }
        public int? TheLoaiId { get; set; }
        public string KhuVuc { get; set; }
        public int? Tang { get; set; }
        public int CoSachDangMuon { get; set; }
        public int CoPhatChuaThanhToan { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }

        public BoLocBaoCao()
        {
            ReportCode = MaBaoCao.Inventory;
            SearchText = string.Empty;
            KhuVuc = string.Empty;
            CoSachDangMuon = -1;
            CoPhatChuaThanhToan = -1;
            PageNumber = 1;
            PageSize = 20;
        }
    }

    public class ChiSoBaoCao
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public bool IsMoney { get; set; }

        public string DisplayValue
        {
            get
            {
                if (IsMoney) return Value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";
                return Value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
            }
        }
    }

    public class DuLieuBaoCao
    {
        public PagedDataTableResult Page { get; set; }
        public List<ChiSoBaoCao> Summary { get; set; }

        public DuLieuBaoCao()
        {
            Page = new PagedDataTableResult();
            Summary = new List<ChiSoBaoCao>();
        }
    }

    public class DuLieuXuatBaoCao
    {
        public DataTable Items { get; set; }
        public List<ChiSoBaoCao> Summary { get; set; }

        public DuLieuXuatBaoCao()
        {
            Items = new DataTable();
            Summary = new List<ChiSoBaoCao>();
        }
    }
}
