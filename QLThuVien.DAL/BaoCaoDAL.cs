using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.BaoCaoThongKe;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.BaoCaoThongKe
{
    public class BaoCaoDAL
    {
        public DuLieuBaoCao Load(BoLocBaoCao filter)
        {
            switch (filter.ReportCode)
            {
                case MaBaoCao.Inventory: return LoadInventory(filter);
                case MaBaoCao.Circulation: return LoadCirculation(filter);
                case MaBaoCao.Penalty: return LoadPenalty(filter);
                case MaBaoCao.Reader: return LoadReader(filter);
                case MaBaoCao.Acquisition: return LoadAcquisition(filter);
                default: throw new ArgumentException("Loại báo cáo không hợp lệ.");
            }
        }

        public DuLieuXuatBaoCao Export(BoLocBaoCao filter)
        {
            switch (filter.ReportCode)
            {
                case MaBaoCao.Inventory: return ExportInventory(filter);
                case MaBaoCao.Circulation: return ExportCirculation(filter);
                case MaBaoCao.Penalty: return ExportPenalty(filter);
                case MaBaoCao.Reader: return ExportReader(filter);
                case MaBaoCao.Acquisition: return ExportAcquisition(filter);
                default: throw new ArgumentException("Loại báo cáo không hợp lệ.");
            }
        }

        public List<LookupItem> LayTheLoai()
        {
            var dt = Table("SELECT Id,TenTheLoai FROM dbo.TheLoai WHERE TrangThai=1 ORDER BY TenTheLoai");
            var list = new List<LookupItem>();
            foreach (DataRow row in dt.Rows) list.Add(new LookupItem { Id = Convert.ToInt32(row["Id"]), Text = Convert.ToString(row["TenTheLoai"]) });
            return list;
        }

        public List<string> LayKhuVuc()
        {
            var dt = Table("SELECT DISTINCT LTRIM(RTRIM(KhuVuc)) KhuVuc FROM dbo.ViTriSach WHERE DaChuanHoa=1 AND NULLIF(LTRIM(RTRIM(KhuVuc)),N'') IS NOT NULL ORDER BY KhuVuc");
            var list = new List<string>();
            foreach (DataRow row in dt.Rows) list.Add(Convert.ToString(row["KhuVuc"]));
            return list;
        }

        public List<int> LayTang()
        {
            var dt = Table("SELECT DISTINCT CONVERT(INT,TangSo) TangSo FROM dbo.ViTriSach WHERE DaChuanHoa=1 AND TangSo IS NOT NULL ORDER BY TangSo");
            var list = new List<int>();
            foreach (DataRow row in dt.Rows) list.Add(Convert.ToInt32(row["TangSo"]));
            return list;
        }

        private DuLieuBaoCao LoadInventory(BoLocBaoCao f)
        {
            string from = InventoryFrom();
            string where = InventoryWhere();
            var p = InventoryParams(f);
            var page = PhanTrangDAL.Query("SELECT COUNT(*) " + from + where,
                InventorySelect() + from + where + " ORDER BY bs.MaBanSach,bs.Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",
                f.PageNumber, f.PageSize, p);
            NormalizeInventoryLocations(page.Items);
            var summary = Table(InventorySummarySelect() + from + where, p);
            return Result(page, InventoryMetrics(summary));
        }

        private DuLieuXuatBaoCao ExportInventory(BoLocBaoCao f)
        {
            string from = InventoryFrom(); string where = InventoryWhere(); var p = InventoryParams(f);
            var items=Table(InventorySelect() + from + where + " ORDER BY bs.MaBanSach,bs.Id", p);
            NormalizeInventoryLocations(items);
            return ExportResult(items,InventoryMetrics(Table(InventorySummarySelect() + from + where, p)));
        }

        private static string InventorySelect()
        {
            return @"SELECT bs.MaBanSach,ISNULL(bs.MaVach,N'') MaVach,ds.TieuDe TenDauSach,ISNULL(ds.ISBN,N'') ISBN,
ISNULL((SELECT STUFF((SELECT N', '+tl.TenTheLoai FROM dbo.DauSach_TheLoai dt JOIN dbo.TheLoai tl ON tl.Id=dt.TheLoaiId WHERE dt.DauSachId=ds.Id ORDER BY tl.TenTheLoai FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') TheLoai,
CASE WHEN vt.Id IS NULL THEN N'—' ELSE N'' END ViTri,
vt.MaViTri AS __ViTriMa,vt.KhuVuc AS __ViTriKhuVuc,vt.TangSo AS __ViTriTang,vt.DayKe AS __ViTriDay,vt.SoKe AS __ViTriKe,vt.SoNgan AS __ViTriNgan,vt.DaChuanHoa AS __ViTriChuanHoa,vt.TenViTri AS __ViTriTen,vt.Tang AS __ViTriTangCu,vt.Ke AS __ViTriKeCu,
ISNULL(bs.GiaNhap,0) GiaTriBanSach,
CASE bs.TrangThai WHEN 1 THEN N'Có sẵn' WHEN 2 THEN N'Đang mượn' WHEN 3 THEN N'Hư hỏng' WHEN 4 THEN N'Mất' WHEN 5 THEN N'Hủy' ELSE N'Không xác định' END TrangThaiHienThi,
CAST(COALESCE(ls.NgayThayDoi,CAST(bs.NgayNhap AS DATETIME2)) AS DATETIME2) NgayCapNhatTrangThai,
CASE rt.TinhTrangKhiTra WHEN 1 THEN N'Bình thường' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất' ELSE N'—' END TinhTrangKhiTraGanNhat,
ISNULL(NULLIF(ls.GhiChu,N''),N'—') LyDoGhiChuGanNhat,ISNULL(nd.HoTen,N'—') NguoiThucHien,
CASE WHEN bs.TrangThai=4 THEN ISNULL(ml.MaPhieuMuon,N'—') ELSE N'—' END MaPhieuMuonLienQuan,
CASE WHEN bs.TrangThai=4 THEN ISNULL(ml.DocGiaLienQuan,N'—') ELSE N'—' END DocGiaLienQuan,
CASE WHEN bs.TrangThai=4 THEN ml.KhoanBoiThuong ELSE NULL END KhoanBoiThuong,
CASE WHEN bs.TrangThai=4 THEN ISNULL(ml.TrangThaiKhoanPhat,N'—') ELSE N'—' END TrangThaiKhoanPhat ";
        }

        private static string InventoryFrom()
        {
            return @"FROM dbo.BanSach bs
JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN dbo.ViTriSach vt ON vt.Id=bs.ViTriSachId
OUTER APPLY (SELECT TOP 1 l.GhiChu,l.NgayThayDoi,l.NguoiThucHienId FROM dbo.LichSuTrangThaiBanSach l WHERE l.BanSachId=bs.Id AND l.TrangThaiMoi=bs.TrangThai ORDER BY l.NgayThayDoi DESC,l.Id DESC) ls
LEFT JOIN dbo.NguoiDung nd ON nd.Id=ls.NguoiThucHienId
OUTER APPLY (SELECT TOP 1 ctr.TinhTrangKhiTra,ctr.GhiChu,pt.NgayTra FROM dbo.ChiTietPhieuMuon ctm JOIN dbo.ChiTietPhieuTra ctr ON ctr.ChiTietPhieuMuonId=ctm.Id JOIN dbo.PhieuTra pt ON pt.Id=ctr.PhieuTraId WHERE ctm.BanSachId=bs.Id ORDER BY pt.NgayTra DESC,ctr.Id DESC) rt
OUTER APPLY (SELECT TOP 1 pm2.MaPhieuMuon,dg2.HoTen DocGiaLienQuan,kp2.SoTien KhoanBoiThuong,
 CASE WHEN kp2.LaMienLegacy=1 THEN N'Miễn - dữ liệu cũ' WHEN kp2.TrangThai=1 THEN N'Chưa thanh toán' WHEN kp2.TrangThai=2 THEN N'Đã thanh toán' ELSE NULL END TrangThaiKhoanPhat
 FROM dbo.ChiTietPhieuMuon ctm2 JOIN dbo.PhieuMuon pm2 ON pm2.Id=ctm2.PhieuMuonId JOIN dbo.TheDocGia td2 ON td2.Id=pm2.TheDocGiaId JOIN dbo.DocGia dg2 ON dg2.Id=td2.DocGiaId
 LEFT JOIN dbo.KhoanPhat kp2 ON kp2.ChiTietPhieuMuonId=ctm2.Id AND kp2.BanSachId=bs.Id AND kp2.LoaiPhat=4
 WHERE ctm2.BanSachId=bs.Id ORDER BY ctm2.Id DESC,kp2.Id DESC) ml ";
        }

        private static string InventoryWhere()
        {
            return @"WHERE (@Q=N'' OR bs.MaBanSach LIKE @Like ESCAPE N'~' OR ISNULL(bs.MaVach,N'') LIKE @Like ESCAPE N'~' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(ds.ISBN,N'') LIKE @Like ESCAPE N'~' OR ISNULL(vt.MaViTri,N'') LIKE @Like ESCAPE N'~' OR ISNULL(vt.KhuVuc,N'') LIKE @Like ESCAPE N'~')
AND (@TrangThai=0 OR bs.TrangThai=@TrangThai)
AND (@TheLoaiId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TheLoai x WHERE x.DauSachId=ds.Id AND x.TheLoaiId=@TheLoaiId))
AND (@KhuVuc=N'' OR LTRIM(RTRIM(ISNULL(vt.KhuVuc,N'')))=@KhuVuc)
AND (@Tang IS NULL OR vt.TangSo=@Tang)
AND (@TuNgay IS NULL OR CAST(COALESCE(ls.NgayThayDoi,CAST(bs.NgayNhap AS DATETIME2)) AS DATE)>=@TuNgay)
AND (@DenNgay IS NULL OR CAST(COALESCE(ls.NgayThayDoi,CAST(bs.NgayNhap AS DATETIME2)) AS DATE)<=@DenNgay) ";
        }

        private static string InventorySummarySelect()
        {
            return @"SELECT COUNT(*) TongBan,
ISNULL(SUM(CASE WHEN bs.TrangThai=1 THEN 1 ELSE 0 END),0) CoSan,
ISNULL(SUM(CASE WHEN bs.TrangThai=2 THEN 1 ELSE 0 END),0) DangMuon,
ISNULL(SUM(CASE WHEN bs.TrangThai=3 THEN 1 ELSE 0 END),0) HuHong,
ISNULL(SUM(CASE WHEN bs.TrangThai=4 THEN 1 ELSE 0 END),0) Mat,
ISNULL(SUM(CASE WHEN bs.TrangThai=5 THEN 1 ELSE 0 END),0) Huy,
ISNULL(SUM(CASE WHEN bs.TrangThai IN(1,2) THEN 1 ELSE 0 END),0) ConSuDungDuoc,
ISNULL(SUM(ISNULL(bs.GiaNhap,0)),0) TongGiaTri ";
        }

        private static void NormalizeInventoryLocations(DataTable table)
        {
            if(table==null||!table.Columns.Contains("ViTri"))return;
            foreach(DataRow row in table.Rows)
            {
                if(!table.Columns.Contains("__ViTriChuanHoa")||row["__ViTriChuanHoa"]==DBNull.Value)
                {row["ViTri"]="—";continue;}
                row["ViTri"]=ViTriSachDisplay.DinhDang(Convert.ToBoolean(row["__ViTriChuanHoa"]),NullableInt(row,"__ViTriTang"),Convert.ToString(row["__ViTriKhuVuc"]),NullableInt(row,"__ViTriDay"),NullableInt(row,"__ViTriKe"),NullableInt(row,"__ViTriNgan"),NullableString(row,"__ViTriTen"),NullableString(row,"__ViTriMa"),NullableString(row,"__ViTriTangCu"),NullableString(row,"__ViTriKeCu"));
            }
            string[] technical={"__ViTriMa","__ViTriKhuVuc","__ViTriTang","__ViTriDay","__ViTriKe","__ViTriNgan","__ViTriChuanHoa","__ViTriTen","__ViTriTangCu","__ViTriKeCu"};
            foreach(string column in technical)if(table.Columns.Contains(column))table.Columns.Remove(column);
        }

        private static int? NullableInt(DataRow row,string column)
        {return row==null||!row.Table.Columns.Contains(column)||row[column]==DBNull.Value?(int?)null:Convert.ToInt32(row[column]);}
        private static string NullableString(DataRow row,string column)
        {return row==null||!row.Table.Columns.Contains(column)||row[column]==DBNull.Value?null:Convert.ToString(row[column]);}

        private static SqlParameter[] InventoryParams(BoLocBaoCao f)
        {
            return new[] { Text("@Q",f.SearchText), Text("@Like",PhanTrangDAL.ContainsPattern(f.SearchText)), Int("@TrangThai",f.TrangThai), NullableInt("@TheLoaiId",f.TheLoaiId), Text("@KhuVuc",f.KhuVuc), NullableInt("@Tang",f.Tang), Date("@TuNgay",f.TuNgay), Date("@DenNgay",f.DenNgay) };
        }

        private static List<ChiSoBaoCao> InventoryMetrics(DataTable t)
        {
            return Metrics(t,new MetricSpec("TongBan","Tổng bản",false),new MetricSpec("CoSan","Có sẵn",false),new MetricSpec("DangMuon","Đang mượn",false),new MetricSpec("HuHong","Hư hỏng",false),new MetricSpec("Mat","Mất",false),new MetricSpec("Huy","Hủy",false),new MetricSpec("ConSuDungDuoc","Còn sử dụng được",false),new MetricSpec("TongGiaTri","Tổng giá trị tài sản",true));
        }

        private DuLieuBaoCao LoadCirculation(BoLocBaoCao f)
        {
            string from=CirculationFrom(),where=CirculationWhere();var p=CirculationParams(f);
            var page=PhanTrangDAL.Query("SELECT COUNT(*) "+from+where,CirculationSelect()+from+where+" ORDER BY pm.NgayMuon DESC,ctm.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",f.PageNumber,f.PageSize,p);
            return Result(page,CirculationMetrics(Table(CirculationSummarySelect()+from+where,p)));
        }
        private DuLieuXuatBaoCao ExportCirculation(BoLocBaoCao f)
        {string from=CirculationFrom(),where=CirculationWhere();var p=CirculationParams(f);return ExportResult(Table(CirculationSelect()+from+where+" ORDER BY pm.NgayMuon DESC,ctm.Id DESC",p),CirculationMetrics(Table(CirculationSummarySelect()+from+where,p)));}

        private static string CirculationFrom()
        {
            return @"FROM dbo.ChiTietPhieuMuon ctm
JOIN dbo.PhieuMuon pm ON pm.Id=ctm.PhieuMuonId
JOIN dbo.TheDocGia td ON td.Id=pm.TheDocGiaId JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
JOIN dbo.BanSach bs ON bs.Id=ctm.BanSachId JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN dbo.ChiTietPhieuTra ctr ON ctr.ChiTietPhieuMuonId=ctm.Id
LEFT JOIN dbo.PhieuTra pt ON pt.Id=ctr.PhieuTraId ";
        }
        private static string CirculationSelect()
        {
            return @"SELECT pm.MaPhieuMuon,dg.HoTen DocGia,td.SoThe,bs.MaBanSach,ds.TieuDe TenDauSach,pm.NgayMuon,ctm.HanTra,pt.NgayTra,
CASE WHEN ctr.Id IS NULL THEN CASE WHEN CAST(GETDATE() AS DATE)>ctm.HanTra THEN DATEDIFF(DAY,ctm.HanTra,CAST(GETDATE() AS DATE)) ELSE 0 END
 ELSE CASE WHEN CAST(pt.NgayTra AS DATE)>ctm.HanTra THEN DATEDIFF(DAY,ctm.HanTra,CAST(pt.NgayTra AS DATE)) ELSE 0 END END SoNgayQuaHan,
CASE ctr.TinhTrangKhiTra WHEN 1 THEN N'Bình thường' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất' ELSE N'—' END TinhTrangKhiTraHienThi,
CASE WHEN ctr.Id IS NULL AND ctm.HanTra<CAST(GETDATE() AS DATE) THEN N'Quá hạn' WHEN ctr.Id IS NULL THEN N'Đang mượn' ELSE N'Đã trả' END TrangThaiLuotMuon,
CASE bs.TrangThai WHEN 1 THEN N'Có sẵn' WHEN 2 THEN N'Đang mượn' WHEN 3 THEN N'Hư hỏng' WHEN 4 THEN N'Mất' WHEN 5 THEN N'Hủy' ELSE N'Không xác định' END TrangThaiBanSach ";
        }
        private static string CirculationWhere()
        {
            return @"WHERE (@Q=N'' OR pm.MaPhieuMuon LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~' OR td.SoThe LIKE @Like ESCAPE N'~' OR bs.MaBanSach LIKE @Like ESCAPE N'~' OR ds.TieuDe LIKE @Like ESCAPE N'~')
AND (@TuNgay IS NULL OR CAST(pm.NgayMuon AS DATE)>=@TuNgay) AND (@DenNgay IS NULL OR CAST(pm.NgayMuon AS DATE)<=@DenNgay)
AND (@TrangThai=0
 OR (@TrangThai=1 AND ctr.Id IS NULL AND ctm.HanTra>=CAST(GETDATE() AS DATE))
 OR (@TrangThai=2 AND ctr.Id IS NOT NULL)
 OR (@TrangThai=3 AND ((ctr.Id IS NULL AND ctm.HanTra<CAST(GETDATE() AS DATE)) OR (ctr.Id IS NOT NULL AND CAST(pt.NgayTra AS DATE)>ctm.HanTra))))
AND (@TinhTrangTra=0 OR ISNULL(ctr.TinhTrangKhiTra,0)=@TinhTrangTra) ";
        }
        private static string CirculationSummarySelect()
        {
            return @"SELECT COUNT(DISTINCT pm.Id) TongPhieuMuon,COUNT(*) TongBanDaMuon,
ISNULL(SUM(CASE WHEN ctr.Id IS NULL THEN 1 ELSE 0 END),0) DangMuon,
ISNULL(SUM(CASE WHEN ctr.Id IS NOT NULL THEN 1 ELSE 0 END),0) DaTra,
ISNULL(SUM(CASE WHEN (ctr.Id IS NULL AND ctm.HanTra<CAST(GETDATE() AS DATE)) OR (ctr.Id IS NOT NULL AND CAST(pt.NgayTra AS DATE)>ctm.HanTra) THEN 1 ELSE 0 END),0) QuaHan,
ISNULL(SUM(CASE WHEN ctr.TinhTrangKhiTra=4 THEN 1 ELSE 0 END),0) Mat ";
        }
        private static SqlParameter[] CirculationParams(BoLocBaoCao f)
        {return new[]{Text("@Q",f.SearchText),Text("@Like",PhanTrangDAL.ContainsPattern(f.SearchText)),Date("@TuNgay",f.TuNgay),Date("@DenNgay",f.DenNgay),Int("@TrangThai",f.TrangThai),Int("@TinhTrangTra",f.Phu)};}
        private static List<ChiSoBaoCao> CirculationMetrics(DataTable t)
        {return Metrics(t,new MetricSpec("TongPhieuMuon","Tổng phiếu mượn",false),new MetricSpec("TongBanDaMuon","Tổng bản đã mượn",false),new MetricSpec("DangMuon","Đang mượn",false),new MetricSpec("DaTra","Đã trả",false),new MetricSpec("QuaHan","Quá hạn",false),new MetricSpec("Mat","Mất",false));}

        private DuLieuBaoCao LoadPenalty(BoLocBaoCao f)
        {string from=PenaltyFrom(),where=PenaltyWhere();var p=PenaltyParams(f);var page=PhanTrangDAL.Query("SELECT COUNT(*) "+from+where,PenaltySelect()+from+where+" ORDER BY kp.NgayTao DESC,kp.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",f.PageNumber,f.PageSize,p);return Result(page,PenaltyMetrics(Table(PenaltySummarySelect()+from+where,p)));}
        private DuLieuXuatBaoCao ExportPenalty(BoLocBaoCao f)
        {string from=PenaltyFrom(),where=PenaltyWhere();var p=PenaltyParams(f);return ExportResult(Table(PenaltySelect()+from+where+" ORDER BY kp.NgayTao DESC,kp.Id DESC",p),PenaltyMetrics(Table(PenaltySummarySelect()+from+where,p)));}
        private static string PenaltyFrom()
        {return @"FROM dbo.KhoanPhat kp JOIN dbo.DocGia dg ON dg.Id=kp.DocGiaId
LEFT JOIN dbo.ChiTietPhieuMuon ctm ON ctm.Id=kp.ChiTietPhieuMuonId
LEFT JOIN dbo.PhieuMuon pm ON pm.Id=COALESCE(kp.PhieuMuonId,ctm.PhieuMuonId)
LEFT JOIN dbo.BanSach bs ON bs.Id=COALESCE(kp.BanSachId,ctm.BanSachId)
LEFT JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN dbo.ThanhToanPhat tt ON tt.KhoanPhatId=kp.Id ";}
        private static string PenaltySelect()
        {return @"SELECT kp.MaKhoanPhat,dg.MaDocGia,dg.HoTen DocGia,ISNULL(pm.MaPhieuMuon,N'—') MaPhieuMuon,
ISNULL(ds.TieuDe,N'Không xác định (dữ liệu cũ)') TenDauSach,ISNULL(bs.MaBanSach,N'Không xác định (dữ liệu cũ)') MaBanSach,
CASE WHEN kp.LoaiPhat=1 THEN N'Quá hạn' WHEN kp.LoaiPhat=2 THEN N'Hư hỏng nhẹ' WHEN kp.LoaiPhat=3 THEN N'Hư hỏng nặng' WHEN kp.LoaiPhat=4 THEN N'Mất sách' ELSE ISNULL(NULLIF(kp.LoaiPhatLegacy,N''),N'Không xác định (dữ liệu cũ)') END LoaiPhatHienThi,
kp.NgayTao NgayPhat,kp.SoTien,
CASE WHEN kp.LaMienLegacy=1 THEN N'Miễn - dữ liệu cũ' WHEN kp.TrangThai=1 THEN N'Chưa thanh toán' WHEN kp.TrangThai=2 THEN N'Đã thanh toán' ELSE N'Không xác định' END TrangThaiHienThi,
tt.NgayThanhToan,kp.SoNgayQuaHan,kp.MucPhatSnapshot,kp.GiaTriBanSachSnapshot,kp.LyDo ";}
        private static string PenaltyWhere()
        {return @"WHERE (@Q=N'' OR kp.MaKhoanPhat LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~' OR ISNULL(pm.MaPhieuMuon,N'') LIKE @Like ESCAPE N'~' OR ISNULL(bs.MaBanSach,N'') LIKE @Like ESCAPE N'~' OR ISNULL(ds.TieuDe,N'') LIKE @Like ESCAPE N'~')
AND (@TuNgay IS NULL OR CAST(kp.NgayTao AS DATE)>=@TuNgay) AND (@DenNgay IS NULL OR CAST(kp.NgayTao AS DATE)<=@DenNgay)
AND (@TrangThai=0 OR (kp.LaMienLegacy=0 AND kp.TrangThai=@TrangThai))
AND (@LoaiPhat=0 OR kp.LoaiPhat=@LoaiPhat) ";}
        private static string PenaltySummarySelect()
        {return @"SELECT COUNT(*) TongKhoanPhat,
ISNULL(SUM(CASE WHEN kp.LaMienLegacy=0 AND kp.TrangThai=1 THEN 1 ELSE 0 END),0) ChuaThanhToan,
ISNULL(SUM(CASE WHEN kp.LaMienLegacy=0 AND kp.TrangThai=2 THEN 1 ELSE 0 END),0) DaThanhToan,
ISNULL(SUM(kp.SoTien),0) TongTienPhatSinh,
ISNULL(SUM(CASE WHEN kp.LaMienLegacy=0 AND kp.TrangThai=1 THEN kp.SoTien ELSE 0 END),0) TongTienChuaThanhToan,
ISNULL(SUM(CASE WHEN kp.LaMienLegacy=0 AND kp.TrangThai=2 THEN kp.SoTien ELSE 0 END),0) TongTienDaThanhToan ";}
        private static SqlParameter[] PenaltyParams(BoLocBaoCao f)
        {return new[]{Text("@Q",f.SearchText),Text("@Like",PhanTrangDAL.ContainsPattern(f.SearchText)),Date("@TuNgay",f.TuNgay),Date("@DenNgay",f.DenNgay),Int("@TrangThai",f.TrangThai),Int("@LoaiPhat",f.Phu)};}
        private static List<ChiSoBaoCao> PenaltyMetrics(DataTable t)
        {return Metrics(t,new MetricSpec("TongKhoanPhat","Tổng khoản phạt",false),new MetricSpec("ChuaThanhToan","Chưa thanh toán",false),new MetricSpec("DaThanhToan","Đã thanh toán",false),new MetricSpec("TongTienPhatSinh","Tổng tiền phát sinh",true),new MetricSpec("TongTienChuaThanhToan","Tiền chưa thanh toán",true),new MetricSpec("TongTienDaThanhToan","Tiền đã thanh toán",true));}

        private DuLieuBaoCao LoadReader(BoLocBaoCao f)
        {string from=ReaderFrom(),where=ReaderWhere();var p=ReaderParams(f);var page=PhanTrangDAL.Query("SELECT COUNT(*) "+from+where,ReaderSelect()+from+where+" ORDER BY dg.MaDocGia,dg.Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",f.PageNumber,f.PageSize,p);return Result(page,ReaderMetrics(Table(ReaderSummarySelect()+from+where,p)));}
        private DuLieuXuatBaoCao ExportReader(BoLocBaoCao f)
        {string from=ReaderFrom(),where=ReaderWhere();var p=ReaderParams(f);return ExportResult(Table(ReaderSelect()+from+where+" ORDER BY dg.MaDocGia,dg.Id",p),ReaderMetrics(Table(ReaderSummarySelect()+from+where,p)));}
        private static string ReaderFrom()
        {return @"FROM dbo.DocGia dg LEFT JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id
OUTER APPLY (SELECT COUNT(*) SoSachDangMuon FROM dbo.PhieuMuon pm2 JOIN dbo.TheDocGia td2 ON td2.Id=pm2.TheDocGiaId JOIN dbo.ChiTietPhieuMuon ctm2 ON ctm2.PhieuMuonId=pm2.Id LEFT JOIN dbo.ChiTietPhieuTra ctr2 ON ctr2.ChiTietPhieuMuonId=ctm2.Id WHERE td2.DocGiaId=dg.Id AND ctr2.Id IS NULL) muon
OUTER APPLY (SELECT COUNT(*) SoKhoanPhatChuaThanhToan,ISNULL(SUM(kp2.SoTien),0) TongTienChuaThanhToan FROM dbo.KhoanPhat kp2 WHERE kp2.DocGiaId=dg.Id AND kp2.LaMienLegacy=0 AND kp2.TrangThai=1) phat ";}
        private static string ReaderSelect()
        {return @"SELECT dg.MaDocGia,dg.HoTen,ISNULL(td.SoThe,N'—') SoThe,td.NgayCap,td.NgayHetHan,
CASE dg.TrangThai WHEN 1 THEN N'Đang hoạt động' ELSE N'Ngừng hoạt động' END TrangThaiDocGia,
CASE WHEN td.Id IS NULL THEN N'Chưa có thẻ' WHEN td.TrangThai=1 THEN N'Đang hoạt động' ELSE N'Bị khóa' END TrangThaiThe,
ISNULL(muon.SoSachDangMuon,0) SoSachDangMuon,ISNULL(phat.SoKhoanPhatChuaThanhToan,0) SoKhoanPhatChuaThanhToan,ISNULL(phat.TongTienChuaThanhToan,0) TongTienChuaThanhToan ";}
        private static string ReaderWhere()
        {return @"WHERE (@Q=N'' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~' OR ISNULL(td.SoThe,N'') LIKE @Like ESCAPE N'~' OR ISNULL(dg.SoDienThoai,N'') LIKE @Like ESCAPE N'~')
AND (@TrangThaiDocGia=-1 OR dg.TrangThai=@TrangThaiDocGia)
AND (@TrangThaiThe=-1 OR ISNULL(CONVERT(INT,td.TrangThai),-1)=@TrangThaiThe)
AND (@CoSachDangMuon=-1 OR (@CoSachDangMuon=1 AND ISNULL(muon.SoSachDangMuon,0)>0) OR (@CoSachDangMuon=0 AND ISNULL(muon.SoSachDangMuon,0)=0))
AND (@CoPhat=-1 OR (@CoPhat=1 AND ISNULL(phat.SoKhoanPhatChuaThanhToan,0)>0) OR (@CoPhat=0 AND ISNULL(phat.SoKhoanPhatChuaThanhToan,0)=0)) ";}
        private static string ReaderSummarySelect()
        {return @"SELECT COUNT(*) TongDocGia,ISNULL(SUM(CASE WHEN dg.TrangThai=1 THEN 1 ELSE 0 END),0) DangHoatDong,ISNULL(SUM(CASE WHEN dg.TrangThai=0 THEN 1 ELSE 0 END),0) NgungHoatDong,
ISNULL(SUM(CASE WHEN ISNULL(muon.SoSachDangMuon,0)>0 THEN 1 ELSE 0 END),0) CoSachDangMuon,
ISNULL(SUM(CASE WHEN ISNULL(phat.SoKhoanPhatChuaThanhToan,0)>0 THEN 1 ELSE 0 END),0) CoPhatChuaThanhToan ";}
        private static SqlParameter[] ReaderParams(BoLocBaoCao f)
        {return new[]{Text("@Q",f.SearchText),Text("@Like",PhanTrangDAL.ContainsPattern(f.SearchText)),Int("@TrangThaiDocGia",f.TrangThai),Int("@TrangThaiThe",f.Phu),Int("@CoSachDangMuon",f.CoSachDangMuon),Int("@CoPhat",f.CoPhatChuaThanhToan)};}
        private static List<ChiSoBaoCao> ReaderMetrics(DataTable t)
        {return Metrics(t,new MetricSpec("TongDocGia","Tổng độc giả",false),new MetricSpec("DangHoatDong","Đang hoạt động",false),new MetricSpec("NgungHoatDong","Ngừng hoạt động",false),new MetricSpec("CoSachDangMuon","Đang có sách mượn",false),new MetricSpec("CoPhatChuaThanhToan","Có phạt chưa thanh toán",false));}

        private DuLieuBaoCao LoadAcquisition(BoLocBaoCao f)
        {string from=AcquisitionFrom(),where=AcquisitionWhere();var p=AcquisitionParams(f);var page=PhanTrangDAL.Query("SELECT COUNT(*) "+from+where,AcquisitionSelect()+from+where+" ORDER BY pn.NgayNhap DESC,pn.Id DESC,ct.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY",f.PageNumber,f.PageSize,p);return Result(page,AcquisitionMetrics(Table(AcquisitionSummarySelect()+from+where,p)));}
        private DuLieuXuatBaoCao ExportAcquisition(BoLocBaoCao f)
        {string from=AcquisitionFrom(),where=AcquisitionWhere();var p=AcquisitionParams(f);return ExportResult(Table(AcquisitionSelect()+from+where+" ORDER BY pn.NgayNhap DESC,pn.Id DESC,ct.Id DESC",p),AcquisitionMetrics(Table(AcquisitionSummarySelect()+from+where,p)));}
        private static string AcquisitionFrom()
        {return @"FROM dbo.ChiTietPhieuNhap ct JOIN dbo.PhieuNhapSach pn ON pn.Id=ct.PhieuNhapSachId JOIN dbo.DauSach ds ON ds.Id=ct.DauSachId LEFT JOIN dbo.NguoiDung nd ON nd.Id=pn.NguoiTaoId LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId ";}
        private static string AcquisitionSelect()
        {return @"SELECT pn.MaPhieuNhap,pn.NgayNhap,ISNULL(COALESCE(ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT, pn.NhaCungCap COLLATE DATABASE_DEFAULT),N'—') NhaCungCap,ds.TieuDe TenDauSach,ct.SoLuong,ct.DonGia,CONVERT(DECIMAL(18,2),ct.SoLuong*ct.DonGia) ThanhTien,ISNULL(nd.HoTen,N'—') NguoiNhap ";}
        private static string AcquisitionWhere()
        {return @"WHERE (@Q=N'' OR pn.MaPhieuNhap LIKE @Like ESCAPE N'~' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(COALESCE(ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT, pn.NhaCungCap COLLATE DATABASE_DEFAULT),N'') LIKE @Like ESCAPE N'~' OR ISNULL(nd.HoTen,N'') LIKE @Like ESCAPE N'~')
AND (@TuNgay IS NULL OR pn.NgayNhap>=@TuNgay) AND (@DenNgay IS NULL OR pn.NgayNhap<=@DenNgay) ";}
        private static string AcquisitionSummarySelect()
        {return @"SELECT COUNT(DISTINCT pn.Id) SoPhieuNhap,ISNULL(SUM(ct.SoLuong),0) TongSoBan,ISNULL(SUM(CONVERT(DECIMAL(18,2),ct.SoLuong*ct.DonGia)),0) TongGiaTriNhap,COUNT(DISTINCT ct.DauSachId) SoDauSach ";}
        private static SqlParameter[] AcquisitionParams(BoLocBaoCao f)
        {return new[]{Text("@Q",f.SearchText),Text("@Like",PhanTrangDAL.ContainsPattern(f.SearchText)),Date("@TuNgay",f.TuNgay),Date("@DenNgay",f.DenNgay)};}
        private static List<ChiSoBaoCao> AcquisitionMetrics(DataTable t)
        {return Metrics(t,new MetricSpec("SoPhieuNhap","Số phiếu nhập",false),new MetricSpec("TongSoBan","Tổng bản đã nhập",false),new MetricSpec("TongGiaTriNhap","Tổng giá trị nhập",true),new MetricSpec("SoDauSach","Số đầu sách",false));}

        private static DuLieuBaoCao Result(PagedDataTableResult page,List<ChiSoBaoCao> summary)
        {return new DuLieuBaoCao{Page=page,Summary=summary};}
        private static DuLieuXuatBaoCao ExportResult(DataTable items,List<ChiSoBaoCao> summary)
        {return new DuLieuXuatBaoCao{Items=items,Summary=summary};}

        private sealed class MetricSpec
        {public string Column;public string Label;public bool Money;public MetricSpec(string column,string label,bool money){Column=column;Label=label;Money=money;}}
        private static List<ChiSoBaoCao> Metrics(DataTable table,params MetricSpec[] specs)
        {
            var list=new List<ChiSoBaoCao>();
            DataRow row=table!=null&&table.Rows.Count>0?table.Rows[0]:null;
            foreach(var s in specs)
            {
                decimal value=0;
                if(row!=null&&table.Columns.Contains(s.Column)&&row[s.Column]!=DBNull.Value) value=Convert.ToDecimal(row[s.Column]);
                list.Add(new ChiSoBaoCao{Label=s.Label,Value=value,IsMoney=s.Money});
            }
            return list;
        }

        private static DataTable Table(string sql,params SqlParameter[] parameters)
        {
            var table=new DataTable();
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            using(var cmd=new SqlCommand(sql,cn))
            using(var da=new SqlDataAdapter(cmd))
            {
                AddClonedParameters(cmd,parameters);cn.Open();da.Fill(table);
            }
            return table;
        }
        private static void AddClonedParameters(SqlCommand cmd,SqlParameter[] parameters)
        {
            if(parameters==null)return;
            foreach(var source in parameters)
            {if(source==null)continue;var clone=(SqlParameter)((ICloneable)source).Clone();clone.Value=source.Value??DBNull.Value;cmd.Parameters.Add(clone);}
        }
        private static SqlParameter Text(string name,string value){return new SqlParameter(name,SqlDbType.NVarChar,500){Value=(object)(value??string.Empty)};}
        private static SqlParameter Int(string name,int value){return new SqlParameter(name,SqlDbType.Int){Value=value};}
        private static SqlParameter NullableInt(string name,int? value){return new SqlParameter(name,SqlDbType.Int){Value=value.HasValue?(object)value.Value:DBNull.Value};}
        private static SqlParameter Date(string name,DateTime? value){return new SqlParameter(name,SqlDbType.Date){Value=value.HasValue?(object)value.Value.Date:DBNull.Value};}
    }
}
