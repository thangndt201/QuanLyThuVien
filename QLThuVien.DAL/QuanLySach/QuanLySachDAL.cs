using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;
using QLThuVien.ET.QuanTriHeThong;

namespace QLThuVien.DAL.QuanLySach
{
    /// <summary>
    /// Các truy vấn đọc/ghi phục vụ workflow Quản lý sách. GUI chỉ gọi BUS.
    /// </summary>
    public class QuanLySachDAL
    {
        private static void EnsureNoOpenCopyLoan(SqlConnection cn, SqlTransaction tx, int id)
        {
            using(var q=new SqlCommand(@"SELECT COUNT(*) FROM dbo.ChiTietPhieuMuon m WITH(HOLDLOCK)
WHERE m.BanSachId=@Id AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WITH(HOLDLOCK) WHERE t.ChiTietPhieuMuonId=m.Id)",cn,tx))
            {q.Parameters.AddWithValue("@Id",id);if(Convert.ToInt32(q.ExecuteScalar())>0)throw new InvalidOperationException("Bản sách còn lượt mượn chưa trả. Không thể thay đổi vị trí hoặc trạng thái kho.");}
        }
        private static void EnsureReceiptCounts(SqlConnection cn, SqlTransaction tx, int receiptId)
        {
            using(var q=new SqlCommand(@"SELECT COUNT(*) FROM dbo.ChiTietPhieuNhap ct WITH(HOLDLOCK)
WHERE ct.PhieuNhapSachId=@Id AND ct.SoLuong<>(SELECT COUNT(*) FROM dbo.BanSach b WITH(UPDLOCK,HOLDLOCK) WHERE b.ChiTietPhieuNhapId=ct.Id)",cn,tx))
            {q.Parameters.AddWithValue("@Id",receiptId);if(Convert.ToInt32(q.ExecuteScalar())>0)throw new InvalidOperationException("Số bản sách thực tế không khớp chi tiết phiếu nhập. Vui lòng kiểm tra dữ liệu; phiếu chưa được lưu.");}
        }

        private static object V(object value) { return value == null ? (object)DBNull.Value : value; }

        private static DataTable Table(string sql, params SqlParameter[] parameters)
        {
            var table = new DataTable();
            var sw = Stopwatch.StartNew();
            string caller = "Query";
            try
            {
                var frame = new StackTrace().GetFrame(1);
                if (frame != null && frame.GetMethod() != null) caller = frame.GetMethod().Name;
            }
            catch { }
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                da.Fill(table);
            }
            sw.Stop();
            Trace.WriteLine("[Perf] SQL QuanLySachDAL." + caller + ": " + sw.ElapsedMilliseconds + " ms, rows=" + table.Rows.Count);
            return table;
        }

        private static DataTable ChuanHoaHienThiViTri(DataTable table)
        {
            if (table != null && table.Columns.Contains("ViTri"))
                foreach (DataRow row in table.Rows)
                    if (row["ViTri"] != DBNull.Value)
                        row["ViTri"] = ViTriSachDisplay.ChuanHoaChuoiViTri(Convert.ToString(row["ViTri"]));
            return table;
        }

        public DataTable LayDauSachDanhSach(string search, int? theLoaiId, int? tacGiaId, int? status, int? nhaXuatBanId = null, int? tuKhoaId = null)
        {
            const string sql = @"
SELECT ds.Id AS DauSachId, N'DS' + RIGHT('00000' + CONVERT(varchar(10),ds.Id),5) AS MaDauSach,
       ds.AnhBia, ds.TieuDe, ds.ISBN, nxb.TenNhaXuatBan,
       ds.NamXuatBan, ds.MucDo, ds.TrangThai,
       ISNULL(STUFF((SELECT N', ' + tg.TenTacGia FROM dbo.DauSach_TacGia q JOIN dbo.TacGia tg ON tg.Id=q.TacGiaId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa cập nhật') AS TacGia,
       ISNULL(STUFF((SELECT N', ' + tl.TenTheLoai FROM dbo.DauSach_TheLoai q JOIN dbo.TheLoai tl ON tl.Id=q.TheLoaiId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa phân loại') AS TheLoai,
       COUNT(bs.Id) AS TongBan,
       SUM(CASE WHEN bs.TrangThai=1 THEN 1 ELSE 0 END) AS CoSan
FROM dbo.DauSach ds
LEFT JOIN dbo.NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId
LEFT JOIN dbo.BanSach bs ON bs.DauSachId=ds.Id
WHERE (@Search='' OR ds.TieuDe LIKE N'%'+@Search+'%' OR ISNULL(ds.ISBN,N'') LIKE N'%'+@Search+'%')
  AND (@TheLoaiId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TheLoai x WHERE x.DauSachId=ds.Id AND x.TheLoaiId=@TheLoaiId))
  AND (@TacGiaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia x WHERE x.DauSachId=ds.Id AND x.TacGiaId=@TacGiaId))
  AND (@NhaXuatBanId IS NULL OR ds.NhaXuatBanId=@NhaXuatBanId)
  AND (@TuKhoaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TuKhoa x WHERE x.DauSachId=ds.Id AND x.TuKhoaId=@TuKhoaId))
  AND (@Status IS NULL OR CONVERT(int,ds.TrangThai)=@Status)
GROUP BY ds.Id,ds.AnhBia,ds.TieuDe,ds.ISBN,nxb.TenNhaXuatBan,ds.NamXuatBan,ds.MucDo,ds.TrangThai
ORDER BY ds.TieuDe";
            return Table(sql,
                new SqlParameter("@Search", (search ?? "").Trim()),
                new SqlParameter("@TheLoaiId", (object)theLoaiId ?? DBNull.Value),
                new SqlParameter("@TacGiaId", (object)tacGiaId ?? DBNull.Value),
                new SqlParameter("@Status", (object)status ?? DBNull.Value),
                new SqlParameter("@NhaXuatBanId", (object)nhaXuatBanId ?? DBNull.Value),
                new SqlParameter("@TuKhoaId", (object)tuKhoaId ?? DBNull.Value));
        }


        public PagedDataTableResult LayDauSachDanhSachPage(string search, int? theLoaiId, int? tacGiaId, int? status, int? nhaXuatBanId, int? tuKhoaId, int pageNumber, int pageSize)
        {
            const string where = @"
FROM dbo.DauSach ds
WHERE (@Search='' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(ds.ISBN,N'') LIKE @Like ESCAPE N'~')
  AND (@TheLoaiId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TheLoai x WHERE x.DauSachId=ds.Id AND x.TheLoaiId=@TheLoaiId))
  AND (@TacGiaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia x WHERE x.DauSachId=ds.Id AND x.TacGiaId=@TacGiaId))
  AND (@NhaXuatBanId IS NULL OR ds.NhaXuatBanId=@NhaXuatBanId)
  AND (@TuKhoaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TuKhoa x WHERE x.DauSachId=ds.Id AND x.TuKhoaId=@TuKhoaId))
  AND (@Status IS NULL OR CONVERT(int,ds.TrangThai)=@Status)";
            const string countSql = "SELECT COUNT(*) " + where;
            const string dataSql = @"SELECT ds.Id AS DauSachId, N'DS' + RIGHT('00000' + CONVERT(varchar(10),ds.Id),5) AS MaDauSach,
       ds.AnhBia, ds.TieuDe, ds.ISBN, nxb.TenNhaXuatBan,
       ds.NamXuatBan, ds.MucDo, ds.TrangThai,
       ISNULL(STUFF((SELECT N', ' + tg.TenTacGia FROM dbo.DauSach_TacGia q JOIN dbo.TacGia tg ON tg.Id=q.TacGiaId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa cập nhật') AS TacGia,
       ISNULL(STUFF((SELECT N', ' + tl.TenTheLoai FROM dbo.DauSach_TheLoai q JOIN dbo.TheLoai tl ON tl.Id=q.TheLoaiId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa phân loại') AS TheLoai,
       (SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id) AS TongBan,
       (SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id AND bs.TrangThai=1) AS CoSan
FROM dbo.DauSach ds
LEFT JOIN dbo.NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId
WHERE (@Search='' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(ds.ISBN,N'') LIKE @Like ESCAPE N'~')
  AND (@TheLoaiId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TheLoai x WHERE x.DauSachId=ds.Id AND x.TheLoaiId=@TheLoaiId))
  AND (@TacGiaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia x WHERE x.DauSachId=ds.Id AND x.TacGiaId=@TacGiaId))
  AND (@NhaXuatBanId IS NULL OR ds.NhaXuatBanId=@NhaXuatBanId)
  AND (@TuKhoaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TuKhoa x WHERE x.DauSachId=ds.Id AND x.TuKhoaId=@TuKhoaId))
  AND (@Status IS NULL OR CONVERT(int,ds.TrangThai)=@Status)
ORDER BY ds.TieuDe,ds.Id
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql, dataSql, pageNumber, pageSize,
                new SqlParameter("@Search", (search ?? "").Trim()),
                new SqlParameter("@Like", PhanTrangDAL.ContainsPattern(search)),
                new SqlParameter("@TheLoaiId", (object)theLoaiId ?? DBNull.Value),
                new SqlParameter("@TacGiaId", (object)tacGiaId ?? DBNull.Value),
                new SqlParameter("@Status", (object)status ?? DBNull.Value),
                new SqlParameter("@NhaXuatBanId", (object)nhaXuatBanId ?? DBNull.Value),
                new SqlParameter("@TuKhoaId", (object)tuKhoaId ?? DBNull.Value));
        }

        public DataTable LayDauSachChiTiet(int id)
        {
            const string sql = @"
SELECT ds.Id AS DauSachId, N'DS' + RIGHT('00000' + CONVERT(varchar(10),ds.Id),5) AS MaDauSach,
       ds.AnhBia,ds.TieuDe,ds.ISBN,nxb.TenNhaXuatBan,ds.NamXuatBan,ds.LanXuatBan,ds.NgonNgu,ds.SoTrang,
       ds.MucDo,ds.DinhHuongNoiDung,ds.DoiTuongPhuHop,ds.MoTa,ds.TrangThai,
       ISNULL(STUFF((SELECT N', ' + tg.TenTacGia FROM dbo.DauSach_TacGia q JOIN dbo.TacGia tg ON tg.Id=q.TacGiaId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa cập nhật') AS TacGia,
       ISNULL(STUFF((SELECT N', ' + tl.TenTheLoai FROM dbo.DauSach_TheLoai q JOIN dbo.TheLoai tl ON tl.Id=q.TheLoaiId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa phân loại') AS TheLoai,
       ISNULL(STUFF((SELECT N', ' + tk.TenTuKhoa FROM dbo.DauSach_TuKhoa q JOIN dbo.TuKhoa tk ON tk.Id=q.TuKhoaId WHERE q.DauSachId=ds.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'Chưa có từ khóa') AS TuKhoa,
       COUNT(bs.Id) AS TongBan,
       SUM(CASE WHEN bs.TrangThai=1 THEN 1 ELSE 0 END) AS CoSan,
       SUM(CASE WHEN bs.TrangThai=2 THEN 1 ELSE 0 END) AS DangMuon,
       SUM(CASE WHEN bs.TrangThai IN (3,4,5) THEN 1 ELSE 0 END) AS Khac
FROM dbo.DauSach ds LEFT JOIN dbo.NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId LEFT JOIN dbo.BanSach bs ON bs.DauSachId=ds.Id
WHERE ds.Id=@Id
GROUP BY ds.Id,ds.AnhBia,ds.TieuDe,ds.ISBN,nxb.TenNhaXuatBan,ds.NamXuatBan,ds.LanXuatBan,ds.NgonNgu,ds.SoTrang,ds.MucDo,ds.DinhHuongNoiDung,ds.DoiTuongPhuHop,ds.MoTa,ds.TrangThai";
            return Table(sql, new SqlParameter("@Id", id));
        }

        public DataTable LayBanSachDanhSach(string search, int? dauSachId, int? status, int? viTriId, string tinhTrang, int? phieuNhapId)
        {
            const string sql = @"
SELECT bs.Id AS BanSachId,bs.DauSachId,bs.ChiTietPhieuNhapId,bs.MaBanSach,ds.TieuDe,bs.MaVach,bs.ViTriSachId,
       CASE WHEN vs.Id IS NULL THEN N'Chưa xếp vị trí'
            WHEN ISNULL(vs.DaChuanHoa,0)=1 THEN N'Tầng ' + CONVERT(nvarchar(10),vs.TangSo) + N' · ' + vs.KhuVuc + N' · Dãy ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.DayKe),2) + N' · Kệ ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.SoKe),2) + N' · Ngăn ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.SoNgan),2)
            ELSE N'Vị trí cũ: ' + COALESCE(NULLIF(vs.TenViTri,N''),vs.MaViTri) + COALESCE(N' - '+NULLIF(vs.Tang,N''),N'') + COALESCE(N' - '+NULLIF(vs.Ke,N''),N'') END AS ViTri,
       bs.NgayNhap,bs.GiaNhap,bs.TinhTrang,bs.GhiChu,bs.TrangThai
FROM dbo.BanSach bs JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN dbo.ViTriSach vs ON vs.Id=bs.ViTriSachId
LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.Id=bs.ChiTietPhieuNhapId
WHERE (@Search='' OR bs.MaBanSach LIKE N'%'+@Search+'%' OR ISNULL(bs.MaVach,N'') LIKE N'%'+@Search+'%' OR ds.TieuDe LIKE N'%'+@Search+'%' OR ISNULL(vs.MaViTri,N'') LIKE N'%'+@Search+'%' OR ISNULL(vs.KhuVuc,N'') LIKE N'%'+@Search+'%' OR (@AreaAlias<>N'' AND vs.KhuVuc=@AreaAlias))
  AND (@DauSachId IS NULL OR bs.DauSachId=@DauSachId)
  AND (@Status IS NULL OR CONVERT(int,bs.TrangThai)=@Status)
  AND (@ViTriId IS NULL OR (@ViTriId=-1 AND bs.ViTriSachId IS NULL) OR (@ViTriId=-2 AND bs.ViTriSachId IS NOT NULL) OR (@ViTriId>0 AND bs.ViTriSachId=@ViTriId))
  AND (@PhieuNhapId IS NULL OR ct.PhieuNhapSachId=@PhieuNhapId)
ORDER BY bs.Id DESC";
            return ChuanHoaHienThiViTri(Table(sql, new SqlParameter("@Search", (search ?? "").Trim()), new SqlParameter("@DauSachId", (object)dauSachId ?? DBNull.Value), new SqlParameter("@Status", (object)status ?? DBNull.Value), new SqlParameter("@ViTriId", (object)viTriId ?? DBNull.Value), new SqlParameter("@PhieuNhapId", (object)phieuNhapId ?? DBNull.Value), new SqlParameter("@AreaAlias",ViTriSachDisplay.TimMaKhuVucTheoTen(search)??"")));
        }


        public PagedDataTableResult LayBanSachDanhSachPage(string search, int? dauSachId, int? status, int? viTriId,
            string tinhTrang, int? phieuNhapId, int pageNumber, int pageSize, bool excludeCancelled = false)
        {
            const string fromAndFilters = @"
FROM dbo.BanSach bs JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN dbo.ViTriSach vs ON vs.Id=bs.ViTriSachId
LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.Id=bs.ChiTietPhieuNhapId
WHERE (@Search='' OR bs.MaBanSach LIKE @Like ESCAPE N'~' OR ISNULL(bs.MaVach,N'') LIKE @Like ESCAPE N'~' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(vs.MaViTri,N'') LIKE @Like ESCAPE N'~' OR ISNULL(vs.KhuVuc,N'') LIKE @Like ESCAPE N'~' OR (@AreaAlias<>N'' AND vs.KhuVuc=@AreaAlias) OR CONVERT(nvarchar(10),vs.TangSo) LIKE @Like ESCAPE N'~' OR CONVERT(nvarchar(10),vs.DayKe) LIKE @Like ESCAPE N'~' OR CONVERT(nvarchar(10),vs.SoKe) LIKE @Like ESCAPE N'~' OR CONVERT(nvarchar(10),vs.SoNgan) LIKE @Like ESCAPE N'~')
  AND (@DauSachId IS NULL OR bs.DauSachId=@DauSachId)
  AND (@Status IS NULL OR CONVERT(int,bs.TrangThai)=@Status)
  AND (@ExcludeCancelled=0 OR bs.TrangThai<>@CancelledStatus)
  AND (@ViTriId IS NULL OR (@ViTriId=-1 AND bs.ViTriSachId IS NULL) OR (@ViTriId=-2 AND bs.ViTriSachId IS NOT NULL) OR (@ViTriId>0 AND bs.ViTriSachId=@ViTriId))
  AND (@PhieuNhapId IS NULL OR ct.PhieuNhapSachId=@PhieuNhapId)";
            const string countSql = "SELECT COUNT(*)" + fromAndFilters;
            const string dataSql = @"SELECT bs.Id AS BanSachId,bs.DauSachId,bs.ChiTietPhieuNhapId,bs.MaBanSach,ds.TieuDe,bs.MaVach,bs.ViTriSachId,
       CASE WHEN vs.Id IS NULL THEN N'Chưa xếp vị trí'
            WHEN ISNULL(vs.DaChuanHoa,0)=1 THEN N'Tầng ' + CONVERT(nvarchar(10),vs.TangSo) + N' · ' + vs.KhuVuc + N' · Dãy ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.DayKe),2) + N' · Kệ ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.SoKe),2) + N' · Ngăn ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.SoNgan),2)
            ELSE N'Vị trí cũ: ' + COALESCE(NULLIF(vs.TenViTri,N''),vs.MaViTri) + COALESCE(N' - '+NULLIF(vs.Tang,N''),N'') + COALESCE(N' - '+NULLIF(vs.Ke,N''),N'') END AS ViTri,
       bs.NgayNhap,bs.GiaNhap,bs.TinhTrang,bs.GhiChu,bs.TrangThai" + fromAndFilters + @"
ORDER BY bs.Id DESC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            var page = PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,
                new SqlParameter("@Search",(search??"").Trim()),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(search)),new SqlParameter("@DauSachId",(object)dauSachId??DBNull.Value),
                new SqlParameter("@Status",(object)status??DBNull.Value),new SqlParameter("@ViTriId",(object)viTriId??DBNull.Value),
                new SqlParameter("@ExcludeCancelled", excludeCancelled), new SqlParameter("@CancelledStatus", (byte)BanSachTrangThai.Huy),
                new SqlParameter("@PhieuNhapId",(object)phieuNhapId??DBNull.Value), new SqlParameter("@AreaAlias",ViTriSachDisplay.TimMaKhuVucTheoTen(search)??""));
            ChuanHoaHienThiViTri(page.Items);
            return page;
        }

        public DataTable LayBanSachChiTiet(int id)
        {
            var snapshot=DauVetBanGhi.Read("BanSach",id);
            const string sql = @"SELECT TOP 1 bs.Id AS BanSachId,bs.DauSachId,bs.ChiTietPhieuNhapId,bs.MaBanSach,ds.TieuDe,ds.ISBN,bs.MaVach,bs.NgayNhap,bs.GiaNhap,bs.TinhTrang,bs.TrangThai,bs.GhiChu,CASE WHEN vs.Id IS NULL THEN N'Chưa xếp vị trí' WHEN ISNULL(vs.DaChuanHoa,0)=1 THEN N'Tầng ' + CONVERT(nvarchar(10),vs.TangSo) + N' · ' + vs.KhuVuc + N' · Dãy ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.DayKe),2) + N' · Kệ ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.SoKe),2) + N' · Ngăn ' + RIGHT(N'00'+CONVERT(nvarchar(3),vs.SoNgan),2) ELSE N'Vị trí cũ: ' + COALESCE(NULLIF(vs.TenViTri,N''),vs.MaViTri) + COALESCE(N' - '+NULLIF(vs.Tang,N''),N'') + COALESCE(N' - '+NULLIF(vs.Ke,N''),N'') END AS ViTri,bs.ViTriSachId,
       ls.LoaiThayDoi AS LichSuLoaiThayDoi,ls.GhiChu AS LichSuGhiChu,ls.NgayThayDoi AS LichSuNgayThayDoi,ISNULL(nd.HoTen,N'') AS LichSuNguoiThucHien
FROM dbo.BanSach bs JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId LEFT JOIN dbo.ViTriSach vs ON vs.Id=bs.ViTriSachId
OUTER APPLY (SELECT TOP 1 x.LoaiThayDoi,x.GhiChu,x.NgayThayDoi,x.NguoiThucHienId FROM dbo.LichSuTrangThaiBanSach x WHERE x.BanSachId=bs.Id ORDER BY x.NgayThayDoi DESC,x.Id DESC) ls
LEFT JOIN dbo.NguoiDung nd ON nd.Id=ls.NguoiThucHienId WHERE bs.Id=@Id";
            var result=ChuanHoaHienThiViTri(Table(sql,new SqlParameter("@Id",id)));
            if(snapshot!=DauVetBanGhi.Read("BanSach",id))throw new InvalidOperationException("Bản sách đang được cập nhật. Vui lòng tải lại.");
            result.Columns.Add("OriginalSnapshot",typeof(string));
            foreach(DataRow row in result.Rows)row["OriginalSnapshot"]=snapshot;
            return result;
        }

        public DataTable LayPhieuNhapDanhSach(string search, DateTime? from, DateTime? to)
        {
            const string sql = @"
SELECT pn.Id AS PhieuNhapId,pn.MaPhieuNhap,pn.NgayNhap,COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT) AS NhaCungCap,pn.TongTien,pn.GhiChu,
       CAST(CASE WHEN pn.ThoiDiemTao IS NOT NULL AND pn.HanChinhSuaDen IS NOT NULL
            AND SYSUTCDATETIME()<pn.HanChinhSuaDen THEN 1 ELSE 0 END AS bit) AS CoTheChinhSua,
       ISNULL(nd.HoTen,N'Chưa cập nhật') AS NguoiTao,COUNT(DISTINCT ct.DauSachId) AS SoDauSach,ISNULL(SUM(ct.SoLuong),0) AS TongSoLuong
FROM dbo.PhieuNhapSach pn LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.PhieuNhapSachId=pn.Id LEFT JOIN dbo.NguoiDung nd ON nd.Id=pn.NguoiTaoId
WHERE (@Search='' OR pn.MaPhieuNhap LIKE N'%'+@Search+'%' OR ISNULL(COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT),N'') LIKE N'%'+@Search+'%')
  AND (@From IS NULL OR pn.NgayNhap>=@From) AND (@To IS NULL OR pn.NgayNhap<=@To)
GROUP BY pn.Id,pn.MaPhieuNhap,pn.NgayNhap,pn.NhaCungCap,ncc.TenNhaCungCap,pn.TongTien,pn.GhiChu,pn.ThoiDiemTao,pn.HanChinhSuaDen,nd.HoTen ORDER BY pn.NgayNhap DESC,pn.Id DESC";
            return Table(sql, new SqlParameter("@Search", (search ?? "").Trim()), new SqlParameter("@From", (object)from ?? DBNull.Value), new SqlParameter("@To", (object)to ?? DBNull.Value));
        }


        public PagedDataTableResult LayPhieuNhapDanhSachPage(string search, DateTime? from, DateTime? to, int pageNumber, int pageSize)
        {
            const string countSql=@"SELECT COUNT(*) FROM dbo.PhieuNhapSach pn LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId
WHERE (@Search='' OR pn.MaPhieuNhap LIKE @Like ESCAPE N'~' OR ISNULL(COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT),N'') LIKE @Like ESCAPE N'~')
  AND (@From IS NULL OR pn.NgayNhap>=@From) AND (@To IS NULL OR pn.NgayNhap<DATEADD(DAY,1,@To))";
            const string dataSql=@"SELECT pn.Id AS PhieuNhapId,pn.MaPhieuNhap,pn.NgayNhap,COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT) AS NhaCungCap,pn.TongTien,pn.GhiChu,
       CAST(CASE WHEN pn.ThoiDiemTao IS NOT NULL AND pn.HanChinhSuaDen IS NOT NULL
            AND SYSUTCDATETIME()<pn.HanChinhSuaDen THEN 1 ELSE 0 END AS bit) AS CoTheChinhSua,
       ISNULL(nd.HoTen,N'Chưa cập nhật') AS NguoiTao,COUNT(DISTINCT ct.DauSachId) AS SoDauSach,ISNULL(SUM(ct.SoLuong),0) AS TongSoLuong
FROM dbo.PhieuNhapSach pn LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.PhieuNhapSachId=pn.Id LEFT JOIN dbo.NguoiDung nd ON nd.Id=pn.NguoiTaoId
WHERE (@Search='' OR pn.MaPhieuNhap LIKE @Like ESCAPE N'~' OR ISNULL(COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT),N'') LIKE @Like ESCAPE N'~')
  AND (@From IS NULL OR pn.NgayNhap>=@From) AND (@To IS NULL OR pn.NgayNhap<DATEADD(DAY,1,@To))
GROUP BY pn.Id,pn.MaPhieuNhap,pn.NgayNhap,pn.NhaCungCap,ncc.TenNhaCungCap,pn.TongTien,pn.GhiChu,pn.ThoiDiemTao,pn.HanChinhSuaDen,nd.HoTen
ORDER BY pn.NgayNhap DESC,pn.Id DESC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,new SqlParameter("@Search",(search??"").Trim()),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(search)),new SqlParameter("@From",(object)from??DBNull.Value),new SqlParameter("@To",(object)to??DBNull.Value));
        }

        // Một truy vấn cho toàn bộ bản vật lý của phiếu; sử dụng cùng tiêu chí
        // vị trí hợp lệ như nghiệp vụ XepViTriBanSach (đang hoạt động + chuẩn hóa).
        public DataTable LayTienDoXepViTriPhieuNhap(int phieuNhapId)
        {
            const string sql = @"SELECT b.Id AS BanSachId, ct.Id AS ChiTietId, ct.DauSachId,
       CAST(CASE WHEN v.Id IS NOT NULL AND v.TrangThai=1 AND v.DaChuanHoa=1
            THEN 1 ELSE 0 END AS bit) AS DaXep
FROM dbo.ChiTietPhieuNhap ct
JOIN dbo.BanSach b ON b.ChiTietPhieuNhapId=ct.Id
LEFT JOIN dbo.ViTriSach v ON v.Id=b.ViTriSachId
WHERE ct.PhieuNhapSachId=@PhieuNhapId";
            return Table(sql, new SqlParameter("@PhieuNhapId", phieuNhapId));
        }

        public DataTable LayPhieuNhapChiTiet(int id)
        {
            const string sql = @"
SELECT pn.Id AS PhieuNhapId,pn.MaPhieuNhap,pn.NgayNhap,COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT) AS NhaCungCap,pn.TongTien,pn.GhiChu,pn.ThoiDiemTao,pn.HanChinhSuaDen,
       CAST(CASE WHEN pn.ThoiDiemTao IS NOT NULL AND pn.HanChinhSuaDen IS NOT NULL AND SYSUTCDATETIME()<pn.HanChinhSuaDen THEN 1 ELSE 0 END AS bit) AS CoTheChinhSua,
       ISNULL(nd.HoTen,N'Chưa cập nhật') AS NguoiTao,
       ct.Id AS ChiTietId,ct.DauSachId,ds.TieuDe,ds.ISBN,ct.SoLuong,ct.DonGia,ct.SoLuong*ct.DonGia AS ThanhTien
FROM dbo.PhieuNhapSach pn LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId LEFT JOIN dbo.NguoiDung nd ON nd.Id=pn.NguoiTaoId LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.PhieuNhapSachId=pn.Id LEFT JOIN dbo.DauSach ds ON ds.Id=ct.DauSachId WHERE pn.Id=@Id ORDER BY ct.Id";
            return Table(sql, new SqlParameter("@Id", id));
        }
        public DataTable LayViTriSachDanhSach(string search, int? tang, int? trangThai)
        {
            const string sql = @"SELECT v.Id AS ViTriSachId,v.MaViTri,v.KhuVuc,v.TangSo,v.DayKe,v.SoKe,v.SoNgan,v.MoTa,v.ChoMuonVe,v.TrangThai,v.DaChuanHoa,
       v.TenViTri,v.Tang AS TangLegacy,v.Ke AS KeLegacy,ISNULL(bc.SoBanSach,0) AS SoBanSach
FROM dbo.ViTriSach v
LEFT JOIN (SELECT ViTriSachId,COUNT(*) AS SoBanSach FROM dbo.BanSach GROUP BY ViTriSachId) bc ON bc.ViTriSachId=v.Id
WHERE (@Search='' OR v.MaViTri LIKE @Like ESCAPE N'~' OR ISNULL(v.KhuVuc,N'') LIKE @Like ESCAPE N'~' OR (@AreaAlias<>N'' AND v.KhuVuc=@AreaAlias) OR ISNULL(v.TenViTri,N'') LIKE @Like ESCAPE N'~')
  AND (@Tang IS NULL OR v.TangSo=@Tang)
  AND (@TrangThai IS NULL OR CONVERT(int,v.TrangThai)=@TrangThai)
ORDER BY CASE WHEN v.DaChuanHoa=1 THEN 0 ELSE 1 END,v.TangSo,v.KhuVuc,v.DayKe,v.SoKe,v.SoNgan,v.Id";
            return Table(sql,
                new SqlParameter("@Search",(search??"").Trim()),
                new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(search)),
                new SqlParameter("@AreaAlias",ViTriSachDisplay.TimMaKhuVucTheoTen(search)??""),
                new SqlParameter("@Tang",(object)tang??DBNull.Value),
                new SqlParameter("@TrangThai",(object)trangThai??DBNull.Value));
        }

        public ViTriSachEditModel LayViTriSach(int id)
        {
            var snapshot=DauVetBanGhi.Read("ViTriSach",id);
            const string sql = @"SELECT TOP 1 v.Id,v.MaViTri,v.KhuVuc,v.TangSo,v.DayKe,v.SoKe,v.SoNgan,v.MoTa,v.ChoMuonVe,v.TrangThai,v.DaChuanHoa,
       v.TenViTri,v.Tang AS TangLegacy,v.Ke AS KeLegacy,
       (SELECT COUNT(*) FROM dbo.BanSach b WHERE b.ViTriSachId=v.Id) AS SoBanSach
FROM dbo.ViTriSach v WHERE v.Id=@Id";
            var t=Table(sql,new SqlParameter("@Id",id));
            if(t.Rows.Count==0)return null;
            var r=t.Rows[0];
            if(snapshot!=DauVetBanGhi.Read("ViTriSach",id))throw new InvalidOperationException("Vị trí đang được cập nhật. Vui lòng tải lại.");
            return new ViTriSachEditModel
            {
                OriginalSnapshot=snapshot,
                Id=Convert.ToInt32(r["Id"]),MaViTri=Convert.ToString(r["MaViTri"]),KhuVuc=r["KhuVuc"]==DBNull.Value?null:Convert.ToString(r["KhuVuc"]),
                Tang=r["TangSo"]==DBNull.Value?(int?)null:Convert.ToInt32(r["TangSo"]),DayKe=r["DayKe"]==DBNull.Value?(int?)null:Convert.ToInt32(r["DayKe"]),
                SoKe=r["SoKe"]==DBNull.Value?(int?)null:Convert.ToInt32(r["SoKe"]),SoNgan=r["SoNgan"]==DBNull.Value?(int?)null:Convert.ToInt32(r["SoNgan"]),
                MoTa=r["MoTa"]==DBNull.Value?null:Convert.ToString(r["MoTa"]),ChoMuonVe=Convert.ToBoolean(r["ChoMuonVe"]),TrangThai=Convert.ToBoolean(r["TrangThai"]),
                DaChuanHoa=Convert.ToBoolean(r["DaChuanHoa"]),SoBanSach=Convert.ToInt32(r["SoBanSach"]),
                TenViTriLegacy=r["TenViTri"]==DBNull.Value?null:Convert.ToString(r["TenViTri"]),TangLegacy=r["TangLegacy"]==DBNull.Value?null:Convert.ToString(r["TangLegacy"]),KeLegacy=r["KeLegacy"]==DBNull.Value?null:Convert.ToString(r["KeLegacy"])
            };
        }

        public OperationResult LuuViTriSach(ViTriSachEditModel model)
        {
            try
            {
                using(var cn=KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        if(model.Id.HasValue)
                        {
                            using(var lockRow=new SqlCommand("SELECT Id FROM dbo.ViTriSach WITH(XLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx))
                            {lockRow.Parameters.AddWithValue("@Id",model.Id.Value);lockRow.ExecuteScalar();}
                            DauVetBanGhi.Check(cn,tx,"ViTriSach",model.Id.Value,model.OriginalSnapshot);
                            using(var q=new SqlCommand(@"SELECT v.DaChuanHoa,v.KhuVuc,v.TangSo,v.DayKe,v.SoKe,v.SoNgan,
(SELECT COUNT(*) FROM dbo.BanSach b WITH(HOLDLOCK) WHERE b.ViTriSachId=v.Id) FROM dbo.ViTriSach v WITH(UPDLOCK,HOLDLOCK) WHERE v.Id=@Id",cn,tx))
                            {
                                q.Parameters.AddWithValue("@Id",model.Id.Value);
                                using(var rd=q.ExecuteReader())
                                {
                                    if(!rd.Read())throw new InvalidOperationException("Không tìm thấy vị trí sách.");
                                    if(Convert.ToBoolean(rd[0])&&rd.GetInt32(6)>0&&
                                       (!string.Equals(Convert.ToString(rd[1]),model.KhuVuc,StringComparison.OrdinalIgnoreCase)||
                                        Convert.ToInt32(rd[2])!=model.Tang||Convert.ToInt32(rd[3])!=model.DayKe||Convert.ToInt32(rd[4])!=model.SoKe||Convert.ToInt32(rd[5])!=model.SoNgan))
                                        throw new InvalidOperationException("Vị trí đang chứa bản sách. Vui lòng chuyển hết bản sách trước khi đổi Khu vực, Tầng, Dãy, Kệ hoặc Ngăn. Bạn vẫn có thể sửa mô tả và quyền cho mượn về.");
                                }
                            }
                        }
                        const string duplicate=@"SELECT COUNT(*) FROM dbo.ViTriSach WITH(UPDLOCK,HOLDLOCK)
WHERE Id<>@Id AND (MaViTri=@MaViTri OR (DaChuanHoa=1 AND UPPER(LTRIM(RTRIM(KhuVuc)))=UPPER(@KhuVuc) AND TangSo=@TangSo AND DayKe=@DayKe AND SoKe=@SoKe AND SoNgan=@SoNgan))";
                        using(var check=new SqlCommand(duplicate,cn,tx))
                        {
                            check.Parameters.AddWithValue("@Id",model.Id??0);check.Parameters.AddWithValue("@MaViTri",model.MaViTri);check.Parameters.AddWithValue("@KhuVuc",model.KhuVuc);
                            check.Parameters.AddWithValue("@TangSo",model.Tang.Value);check.Parameters.AddWithValue("@DayKe",model.DayKe.Value);check.Parameters.AddWithValue("@SoKe",model.SoKe.Value);check.Parameters.AddWithValue("@SoNgan",model.SoNgan.Value);
                            if(Convert.ToInt32(check.ExecuteScalar())>0){tx.Rollback();return OperationResult.Fail("Vị trí này đã tồn tại.");}
                        }
                        string ten=NhomTenViTri(model);
                        string tangLegacy="Tầng "+model.Tang.Value;
                        string keLegacy="D"+model.DayKe.Value.ToString("00")+"-K"+model.SoKe.Value.ToString("00")+"-N"+model.SoNgan.Value.ToString("00");
                        int id;
                        if(model.Id.HasValue)
                        {
                            const string update=@"UPDATE dbo.ViTriSach SET MaViTri=@MaViTri,KhuVuc=@KhuVuc,TangSo=@TangSo,DayKe=@DayKe,SoKe=@SoKe,SoNgan=@SoNgan,
TenViTri=@TenViTri,Tang=@TangLegacy,Ke=@KeLegacy,MoTa=@MoTa,ChoMuonVe=@ChoMuonVe,DaChuanHoa=1 WHERE Id=@Id";
                            using(var cmd=new SqlCommand(update,cn,tx))
                            {
                                AddPositionParameters(cmd,model,ten,tangLegacy,keLegacy);cmd.Parameters.AddWithValue("@Id",model.Id.Value);
                                if(cmd.ExecuteNonQuery()==0){tx.Rollback();return OperationResult.Fail("Không tìm thấy vị trí sách.");}
                            }
                            id=model.Id.Value;
                        }
                        else
                        {
                            const string insert=@"INSERT dbo.ViTriSach(MaViTri,TenViTri,Tang,Ke,KhuVuc,TangSo,DayKe,SoKe,SoNgan,ChoMuonVe,MoTa,TrangThai,DaChuanHoa)
VALUES(@MaViTri,@TenViTri,@TangLegacy,@KeLegacy,@KhuVuc,@TangSo,@DayKe,@SoKe,@SoNgan,@ChoMuonVe,@MoTa,1,1);SELECT CAST(SCOPE_IDENTITY() AS int);";
                            using(var cmd=new SqlCommand(insert,cn,tx)){AddPositionParameters(cmd,model,ten,tangLegacy,keLegacy);id=Convert.ToInt32(cmd.ExecuteScalar());}
                        }
                        tx.Commit();
                        var result=OperationResult.Ok(model.Id.HasValue?"Cập nhật vị trí sách thành công.":"Thêm vị trí sách thành công.");result.Code=id.ToString();return result;
                    }
                }
            }
            catch(SqlException ex) when(ex.Number==2601||ex.Number==2627){return OperationResult.Fail("Vị trí này đã tồn tại.");}
            catch(Exception ex){return OperationResult.Fail("Không thể lưu vị trí sách: "+ex.Message);}
        }

        private static void AddPositionParameters(SqlCommand cmd,ViTriSachEditModel model,string ten,string tangLegacy,string keLegacy)
        {
            cmd.Parameters.AddWithValue("@MaViTri",model.MaViTri);cmd.Parameters.AddWithValue("@KhuVuc",model.KhuVuc);cmd.Parameters.AddWithValue("@TangSo",model.Tang.Value);
            cmd.Parameters.AddWithValue("@DayKe",model.DayKe.Value);cmd.Parameters.AddWithValue("@SoKe",model.SoKe.Value);cmd.Parameters.AddWithValue("@SoNgan",model.SoNgan.Value);
            cmd.Parameters.AddWithValue("@TenViTri",ten);cmd.Parameters.AddWithValue("@TangLegacy",tangLegacy);cmd.Parameters.AddWithValue("@KeLegacy",keLegacy);
            cmd.Parameters.AddWithValue("@ChoMuonVe",model.ChoMuonVe);cmd.Parameters.AddWithValue("@MoTa",string.IsNullOrWhiteSpace(model.MoTa)?(object)DBNull.Value:model.MoTa.Trim());
        }

        private static string NhomTenViTri(ViTriSachEditModel model)
        {
            return "Tầng "+model.Tang.Value+" · "+model.KhuVuc+" · Dãy "+model.DayKe.Value.ToString("00")+" · Kệ "+model.SoKe.Value.ToString("00")+" · Ngăn "+model.SoNgan.Value.ToString("00");
        }

        public OperationResult DoiTrangThaiViTriSach(int id,bool active)
        {
            try
            {
                using(var cn=KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        bool exists=false,standard=false;
                        using(var q=new SqlCommand("SELECT TOP 1 DaChuanHoa FROM dbo.ViTriSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx))
                        {
                            q.Parameters.AddWithValue("@Id",id);var value=q.ExecuteScalar();exists=value!=null&&value!=DBNull.Value;standard=exists&&Convert.ToBoolean(value);
                        }
                        if(!exists){tx.Rollback();return OperationResult.Fail("Không tìm thấy vị trí sách.");}
                        if(active&&!standard){tx.Rollback();return OperationResult.Fail("Vui lòng chuẩn hóa Tầng, Khu vực, Dãy, Kệ và Ngăn trước khi kích hoạt vị trí này.");}
                        if(!active)
                        {
                            int copies;using(var q=new SqlCommand("SELECT COUNT(*) FROM dbo.BanSach WITH(HOLDLOCK) WHERE ViTriSachId=@Id",cn,tx)){q.Parameters.AddWithValue("@Id",id);copies=Convert.ToInt32(q.ExecuteScalar());}
                            if(copies>0){tx.Rollback();return OperationResult.Fail("Vị trí này hiện còn "+copies+" bản sách. Vui lòng chuyển các bản sách sang vị trí khác trước khi ngừng sử dụng.");}
                        }
                        using(var cmd=new SqlCommand("UPDATE dbo.ViTriSach SET TrangThai=@Status WHERE Id=@Id",cn,tx)){cmd.Parameters.AddWithValue("@Status",active);cmd.Parameters.AddWithValue("@Id",id);cmd.ExecuteNonQuery();}
                        tx.Commit();return OperationResult.Ok(active?"Đã kích hoạt lại vị trí sách.":"Đã ngừng sử dụng vị trí sách.");
                    }
                }
            }
            catch(Exception ex){return OperationResult.Fail("Không thể cập nhật vị trí sách: "+ex.Message);}
        }

        public List<ViTriBanCoSanDto> LayViTriBanCoSanTheoDauSach(int dauSachId)
        {
            const string sql=@"SELECT v.Id,v.MaViTri,v.KhuVuc,v.TangSo,v.DayKe,v.SoKe,v.SoNgan,v.DaChuanHoa,v.TenViTri,v.Tang AS TangLegacy,v.Ke AS KeLegacy,COUNT(*) AS SoLuong
FROM dbo.BanSach b JOIN dbo.ViTriSach v ON v.Id=b.ViTriSachId
WHERE b.DauSachId=@DauSachId AND b.TrangThai=@CoSan AND v.TrangThai=1
GROUP BY v.Id,v.MaViTri,v.KhuVuc,v.TangSo,v.DayKe,v.SoKe,v.SoNgan,v.DaChuanHoa,v.TenViTri,v.Tang,v.Ke
ORDER BY CASE WHEN v.DaChuanHoa=1 THEN 0 ELSE 1 END,v.TangSo,v.KhuVuc,v.DayKe,v.SoKe,v.SoNgan,v.MaViTri";
            var t=Table(sql,new SqlParameter("@DauSachId",dauSachId),new SqlParameter("@CoSan",(byte)BanSachTrangThai.CoSan));
            var result=new List<ViTriBanCoSanDto>();
            foreach(DataRow r in t.Rows)
            {
                bool standard=Convert.ToBoolean(r["DaChuanHoa"]);
                int? tang=r["TangSo"]==DBNull.Value?(int?)null:Convert.ToInt32(r["TangSo"]);int? day=r["DayKe"]==DBNull.Value?(int?)null:Convert.ToInt32(r["DayKe"]);
                int? ke=r["SoKe"]==DBNull.Value?(int?)null:Convert.ToInt32(r["SoKe"]);int? ngan=r["SoNgan"]==DBNull.Value?(int?)null:Convert.ToInt32(r["SoNgan"]);
                string description=ViTriSachDisplay.DinhDang(standard,tang,Convert.ToString(r["KhuVuc"]),day,ke,ngan,
                    Convert.ToString(r["TenViTri"]),Convert.ToString(r["MaViTri"]),
                    r["TangLegacy"]==DBNull.Value?null:Convert.ToString(r["TangLegacy"]),
                    r["KeLegacy"]==DBNull.Value?null:Convert.ToString(r["KeLegacy"]));
                result.Add(new ViTriBanCoSanDto{ViTriSachId=Convert.ToInt32(r["Id"]),MaViTri=Convert.ToString(r["MaViTri"]),KhuVuc=r["KhuVuc"]==DBNull.Value?null:Convert.ToString(r["KhuVuc"]),Tang=tang,DayKe=day,SoKe=ke,SoNgan=ngan,DaChuanHoa=standard,SoLuongBanCoSan=Convert.ToInt32(r["SoLuong"]),MoTaViTri=description});
            }
            return result;
        }

        public List<string> LayKhuVucDaChuanHoa()
        {
            const string sql=@"SELECT MIN(LTRIM(RTRIM(KhuVuc))) KhuVuc
FROM dbo.ViTriSach
WHERE DaChuanHoa=1 AND NULLIF(LTRIM(RTRIM(KhuVuc)),N'') IS NOT NULL
GROUP BY UPPER(LTRIM(RTRIM(KhuVuc)))
ORDER BY MIN(LTRIM(RTRIM(KhuVuc)))";
            var table=Table(sql);var result=new List<string>();
            foreach(DataRow row in table.Rows) result.Add(Convert.ToString(row["KhuVuc"]));
            return result;
        }

        public List<LookupItem> LayTatCaViTriLookup()
        {
            var result=new List<LookupItem>();
            const string sql=@"SELECT Id,CASE WHEN DaChuanHoa=1 THEN N'Tầng '+CONVERT(nvarchar(10),TangSo)+N' · '+KhuVuc+N' · Dãy '+RIGHT(N'00'+CONVERT(nvarchar(3),DayKe),2)+N' · Kệ '+RIGHT(N'00'+CONVERT(nvarchar(3),SoKe),2)+N' · Ngăn '+RIGHT(N'00'+CONVERT(nvarchar(3),SoNgan),2) ELSE N'[Vị trí cũ] '+COALESCE(NULLIF(TenViTri,N''),MaViTri,N'Chưa chuẩn hóa') END FROM dbo.ViTriSach ORDER BY DaChuanHoa DESC,TangSo,KhuVuc,DayKe,SoKe,SoNgan,MaViTri";
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())using(var cmd=new SqlCommand(sql,cn)){cn.Open();using(var rd=cmd.ExecuteReader())while(rd.Read())result.Add(new LookupItem{Id=Convert.ToInt32(rd[0]),Text=ViTriSachDisplay.ChuanHoaChuoiViTri(Convert.ToString(rd[1]))});}
            return result;
        }

        // Only assignable (active and normalized) locations; loan permission does not limit shelving.
        public List<ViTriSachLookupItem> LayViTriChoXep()
        {
            var list = new List<ViTriSachLookupItem>();
            const string sql = @"SELECT Id,MaViTri,KhuVuc,TangSo,DayKe,SoKe,SoNgan,ChoMuonVe
FROM dbo.ViTriSach WHERE TrangThai=1 AND DaChuanHoa=1
ORDER BY TangSo,KhuVuc,DayKe,SoKe,SoNgan,Id";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                    {
                        int? floor = rd.IsDBNull(3) ? (int?)null : Convert.ToInt32(rd[3]);
                        int? row = rd.IsDBNull(4) ? (int?)null : Convert.ToInt32(rd[4]);
                        int? shelf = rd.IsDBNull(5) ? (int?)null : Convert.ToInt32(rd[5]);
                        int? slot = rd.IsDBNull(6) ? (int?)null : Convert.ToInt32(rd[6]);
                        string area = rd.IsDBNull(2) ? "" : Convert.ToString(rd[2]);
                        string title = "Tầng " + (floor.HasValue ? floor.Value.ToString() : "—") + " · Khu " + ViTriSachDisplay.TenKhuVuc(area);
                        string detail = "Dãy " + (row.HasValue ? row.Value.ToString("00") : "—") +
                            " · Kệ " + (shelf.HasValue ? shelf.Value.ToString("00") : "—") +
                            " · Ngăn " + (slot.HasValue ? slot.Value.ToString("00") : "—");
                        list.Add(new ViTriSachLookupItem { Id = rd.GetInt32(0), Text = title + " · " + detail,
                            DongDau = title, DongChiTiet = detail, ChoMuonVe = Convert.ToBoolean(rd[7]) });
                    }
            }
            return list;
        }

        public List<LookupItem> LayViTriHoatDong()
        {
            var result = new List<LookupItem>();
            const string sql=@"SELECT Id,N'Tầng ' + CONVERT(nvarchar(10),TangSo) + N' · ' + KhuVuc + N' · Dãy ' + RIGHT(N'00'+CONVERT(nvarchar(3),DayKe),2) + N' · Kệ ' + RIGHT(N'00'+CONVERT(nvarchar(3),SoKe),2) + N' · Ngăn ' + RIGHT(N'00'+CONVERT(nvarchar(3),SoNgan),2)
FROM dbo.ViTriSach WHERE TrangThai=1 AND DaChuanHoa=1 ORDER BY TangSo,KhuVuc,DayKe,SoKe,SoNgan";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi()) using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open(); using (var rd = cmd.ExecuteReader()) while (rd.Read()) result.Add(new LookupItem { Id = Convert.ToInt32(rd[0]), Text = ViTriSachDisplay.ChuanHoaChuoiViTri(Convert.ToString(rd[1])) });
            }
            return result;
        }

        public List<LookupItem> LayDauSachHoatDong()
        {
            var result = new List<LookupItem>();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi()) using (var cmd = new SqlCommand("SELECT Id,TieuDe FROM dbo.DauSach WHERE TrangThai=1 ORDER BY TieuDe", cn))
            {
                cn.Open(); using (var rd = cmd.ExecuteReader()) while (rd.Read()) result.Add(new LookupItem { Id = Convert.ToInt32(rd[0]), Text = Convert.ToString(rd[1]) });
            }
            return result;
        }

        public OperationResult DoiTrangThaiDauSach(int id)
        {
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi()) using (var cmd = new SqlCommand("UPDATE dbo.DauSach SET TrangThai=CASE WHEN TrangThai=1 THEN 0 ELSE 1 END WHERE Id=@Id", cn))
                { cmd.Parameters.AddWithValue("@Id", id); cn.Open(); return cmd.ExecuteNonQuery() == 0 ? OperationResult.Fail("Không tìm thấy đầu sách.") : OperationResult.Ok("Đã cập nhật trạng thái đầu sách."); }
            }
            catch (Exception ex) { return OperationResult.Fail("Không thể cập nhật trạng thái: " + ex.Message); }
        }

        public OperationResult XepViTriHangLoat(int phieuNhapId, IList<int> banSachIds, int viTriSachId)
        {
            if (banSachIds == null || banSachIds.Count == 0) return OperationResult.Fail("Chưa chọn bản sách để xếp vị trí.");
            if(banSachIds.Any(x=>x<=0)||banSachIds.Distinct().Count()!=banSachIds.Count)return OperationResult.Fail("Danh sách bản sách không hợp lệ hoặc bị trùng.");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var cmd = new SqlCommand(@"SELECT COUNT(1) FROM dbo.ViTriSach WITH(HOLDLOCK)
WHERE Id=@ViTri AND TrangThai=1 AND DaChuanHoa=1", cn, tx))
                        {
                            cmd.Parameters.Add("@ViTri", SqlDbType.Int).Value = viTriSachId;
                            if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                                throw new InvalidOperationException("Vị trí xếp không tồn tại, chưa được chuẩn hóa hoặc đã ngừng sử dụng.");
                        }
                        // Check every selected copy while holding write locks BEFORE updating anything.
                        // This also prohibits changing an already-assigned copy through batch placement.
                        foreach (int banId in banSachIds.OrderBy(x => x))
                        {
                            using (var cmd = new SqlCommand(@"SELECT b.ViTriSachId,b.TrangThai FROM dbo.BanSach b WITH(UPDLOCK,HOLDLOCK)
JOIN dbo.ChiTietPhieuNhap ct WITH(HOLDLOCK) ON ct.Id=b.ChiTietPhieuNhapId
WHERE b.Id=@Ban AND ct.PhieuNhapSachId=@Phieu", cn, tx))
                            {
                                cmd.Parameters.Add("@Ban", SqlDbType.Int).Value = banId;
                                cmd.Parameters.Add("@Phieu", SqlDbType.Int).Value = phieuNhapId;
                                using (var rd = cmd.ExecuteReader())
                                {
                                    if (!rd.Read()) throw new InvalidOperationException("Bản sách " + banId + " không thuộc phiếu nhập hiện tại.");
                                    if (!rd.IsDBNull(0)) throw new InvalidOperationException("Bản sách " + banId + " đã có vị trí. Hãy dùng chức năng Chuyển vị trí.");
                                    if (Convert.ToByte(rd[1]) != (byte)BanSachTrangThai.CoSan)
                                        throw new InvalidOperationException("Bản sách " + banId + " không còn ở trạng thái Có sẵn.");
                                }
                            }
                        }
                        foreach (int banId in banSachIds.OrderBy(x => x))
                        {
                            EnsureNoOpenCopyLoan(cn,tx,banId);
                            using (var cmd = new SqlCommand(@"UPDATE dbo.BanSach SET ViTriSachId=@ViTri
WHERE Id=@Ban AND ViTriSachId IS NULL AND TrangThai=@CoSan", cn, tx))
                            {
                                cmd.Parameters.Add("@ViTri", SqlDbType.Int).Value = viTriSachId;
                                cmd.Parameters.Add("@Ban", SqlDbType.Int).Value = banId;
                                cmd.Parameters.Add("@CoSan", SqlDbType.TinyInt).Value = (byte)BanSachTrangThai.CoSan;
                                if (cmd.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("Bản sách " + banId + " đã thay đổi trong lúc xếp vị trí.");
                            }
                        }
                        tx.Commit();
                        return OperationResult.Ok("Đã xếp vị trí thành công cho " + banSachIds.Count + " bản sách.");
                    }
                    catch (Exception ex)
                    {
                        try { tx.Rollback(); } catch { }
                        return OperationResult.Fail(ex.Message);
                    }
                }
            }
        }

        public OperationResult XepViTriBanSach(int banSachId, int viTriSachId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        int? current;
                        using (var copy = new SqlCommand("SELECT ViTriSachId,TrangThai FROM dbo.BanSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                        {
                            copy.Parameters.AddWithValue("@Id", banSachId);
                            using(var rd=copy.ExecuteReader())
                            {
                                if(!rd.Read())throw new InvalidOperationException("Không tìm thấy bản sách.");
                                if(Convert.ToByte(rd[1])!=(byte)BanSachTrangThai.CoSan)
                                    throw new InvalidOperationException("Chỉ bản sách Có sẵn mới được xếp hoặc chuyển vị trí.");
                                current=rd.IsDBNull(0)?(int?)null:Convert.ToInt32(rd[0]);
                            }
                            EnsureNoOpenCopyLoan(cn,tx,banSachId);
                        }
                        using (var position = new SqlCommand("SELECT COUNT(1) FROM dbo.ViTriSach WITH(HOLDLOCK) WHERE Id=@Id AND TrangThai=1 AND DaChuanHoa=1", cn, tx))
                        {
                            position.Parameters.AddWithValue("@Id", viTriSachId);
                            if (Convert.ToInt32(position.ExecuteScalar()) == 0)
                                throw new InvalidOperationException("Vị trí không tồn tại, chưa được chuẩn hóa hoặc đã ngừng sử dụng.");
                        }
                        if (current.HasValue && current.Value == viTriSachId)
                            throw new InvalidOperationException("Bản sách đang ở đúng vị trí này. Vui lòng chọn vị trí khác.");
                        using (var update = new SqlCommand("UPDATE dbo.BanSach SET ViTriSachId=@ViTriSachId WHERE Id=@Id", cn, tx))
                        {
                            update.Parameters.AddWithValue("@ViTriSachId", viTriSachId);
                            update.Parameters.AddWithValue("@Id", banSachId);
                            update.ExecuteNonQuery();
                        }
                        tx.Commit();
                        return OperationResult.Ok(current.HasValue ? "Chuyển vị trí bản sách thành công." : "Xếp vị trí bản sách thành công.");
                    }
                    catch (Exception ex)
                    {
                        try { tx.Rollback(); } catch { }
                        return OperationResult.Fail(ex.Message);
                    }
                }
            }
        }

        public OperationResult CapNhatBanSach(int id, string maVach, int? viTriId, string tinhTrang, string ghiChu)
        {
            try
            {
                return new HoSoSachDAL().Execute(tx=>
                {
                    var state=tx.Read("BanSach",id);
                    if(!state.Exists)return OperationResult.Fail("Không tìm thấy bản sách.");
                    if(state.Status!=(int)BanSachTrangThai.CoSan||state.OpenLoan)return OperationResult.Fail("Chỉ bản sách Có sẵn, không còn lượt mượn chưa trả mới được sửa thông tin.");
                    if(!viTriId.HasValue||!tx.CanAssignPosition(id,viTriId))return OperationResult.Fail("Vị trí không tồn tại, đã ngừng sử dụng hoặc chưa được chuẩn hóa.");
                    tx.UpdateCopy(id,maVach,viTriId,tinhTrang,ghiChu);
                    return OperationResult.Ok("Cập nhật bản sách thành công.");
                });
            }
            catch(Exception ex){return OperationResult.Fail("Không thể cập nhật bản sách: "+ex.Message);}
        }

        public OperationResult HuyBanSach(int id,string lyDo,int? nguoiThucHienId)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction())try{
                byte current;using(var q=new SqlCommand("SELECT TrangThai FROM dbo.BanSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx)){q.Parameters.AddWithValue("@Id",id);var value=q.ExecuteScalar();if(value==null)throw new InvalidOperationException("Không tìm thấy bản sách.");current=Convert.ToByte(value);}
                EnsureNoOpenCopyLoan(cn,tx,id);
                if(current==(byte)BanSachTrangThai.DangMuon)throw new InvalidOperationException("Bản sách đang được mượn. Không thể hủy.");
                if(current==(byte)BanSachTrangThai.Huy)throw new InvalidOperationException("Bản sách đã ở trạng thái Hủy.");
                if(current!=(byte)BanSachTrangThai.CoSan&&current!=(byte)BanSachTrangThai.HuHong&&current!=(byte)BanSachTrangThai.Mat)throw new InvalidOperationException("Trạng thái bản sách hiện tại không cho phép hủy.");
                using(var cmd=new SqlCommand("UPDATE dbo.BanSach SET TrangThai=@Huy WHERE Id=@Id; INSERT INTO dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId) VALUES(@Id,@Cu,@Huy,N'Hủy bản sách',@GhiChu,@UserId)",cn,tx))
                {cmd.Parameters.AddWithValue("@Id",id);cmd.Parameters.AddWithValue("@Cu",current);cmd.Parameters.AddWithValue("@Huy",(byte)BanSachTrangThai.Huy);cmd.Parameters.AddWithValue("@GhiChu",lyDo);cmd.Parameters.AddWithValue("@UserId",nguoiThucHienId.HasValue&&nguoiThucHienId.Value>0?(object)nguoiThucHienId.Value:DBNull.Value);cmd.ExecuteNonQuery();}
                tx.Commit();return OperationResult.Ok("Đã hủy bản sách. Lịch sử được giữ nguyên.");
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }

        /// <summary>Chỉ đưa bản hư hỏng về trạng thái Có sẵn khi đầu sách đang hoạt động và bản không còn lượt mượn mở.</summary>
        public OperationResult DuaVaoSuDungLai(int id,string ghiChu,int? nguoiThucHienId)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction())try{
                byte current;bool parentActive;using(var q=new SqlCommand("SELECT bs.TrangThai,ds.TrangThai FROM dbo.BanSach bs WITH(UPDLOCK,HOLDLOCK) JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId WHERE bs.Id=@Id",cn,tx)){q.Parameters.AddWithValue("@Id",id);using(var rd=q.ExecuteReader()){if(!rd.Read())throw new InvalidOperationException("Không tìm thấy bản sách.");current=rd.GetByte(0);parentActive=rd.GetBoolean(1);}}
                EnsureNoOpenCopyLoan(cn,tx,id);
                if(current!=(byte)BanSachTrangThai.HuHong)throw new InvalidOperationException("Chỉ bản sách đang Hư hỏng mới được đưa vào sử dụng lại.");
                if(!parentActive)throw new InvalidOperationException("Đầu sách đang ngừng sử dụng. Hãy kích hoạt đầu sách trước.");
                string note=string.IsNullOrWhiteSpace(ghiChu)?"Đã xử lý/sửa chữa và xác nhận đủ điều kiện lưu thông.":ghiChu.Trim();
                using(var cmd=new SqlCommand("UPDATE dbo.BanSach SET TrangThai=@CoSan,TinhTrang=N'Đã xử lý' WHERE Id=@Id; INSERT INTO dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId) VALUES(@Id,@Cu,@CoSan,N'Đưa vào sử dụng lại',@GhiChu,@UserId)",cn,tx))
                {cmd.Parameters.AddWithValue("@Id",id);cmd.Parameters.AddWithValue("@Cu",current);cmd.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan);cmd.Parameters.AddWithValue("@GhiChu",note);cmd.Parameters.AddWithValue("@UserId",nguoiThucHienId.HasValue&&nguoiThucHienId.Value>0?(object)nguoiThucHienId.Value:DBNull.Value);cmd.ExecuteNonQuery();}
                tx.Commit();return OperationResult.Ok("Đã đưa bản sách vào sử dụng lại.");
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }

        public string LayMaPhieuNhapTiepTheo(int year)
        {
            if (year < 2000 || year > 9999) year = DateTime.Today.Year;
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                int sequence = LayThuTuMaPhieuNhapTiepTheo(cn, null, year);
                return TaoMaPhieuNhap(year, sequence);
            }
        }

        private static int LayThuTuMaPhieuNhapTiepTheo(SqlConnection cn, SqlTransaction tx, int year)
        {
            string prefix = "PN" + year.ToString(CultureInfo.InvariantCulture) + "-";
            const string sql = @"SELECT ISNULL(MAX(TRY_CONVERT(INT,SUBSTRING(MaPhieuNhap,LEN(@Prefix)+1,20))),0)+1
FROM dbo.PhieuNhapSach WITH(UPDLOCK,HOLDLOCK)
WHERE MaPhieuNhap LIKE @Prefix + N'%'
  AND TRY_CONVERT(INT,SUBSTRING(MaPhieuNhap,LEN(@Prefix)+1,20)) IS NOT NULL";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.AddWithValue("@Prefix", prefix);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static string TaoMaPhieuNhap(int year, int sequence)
        {
            return "PN" + year.ToString(CultureInfo.InvariantCulture) + "-" + sequence.ToString("000", CultureInfo.InvariantCulture);
        }

        private static string TaoMaPhieuNhapTiepTheo(SqlConnection cn, SqlTransaction tx, int year)
        {
            int sequence = LayThuTuMaPhieuNhapTiepTheo(cn, tx, year);
            while (true)
            {
                string code = TaoMaPhieuNhap(year, sequence);
                using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.PhieuNhapSach WITH(UPDLOCK,HOLDLOCK) WHERE MaPhieuNhap=@Ma", cn, tx))
                {
                    check.Parameters.AddWithValue("@Ma", code);
                    if (Convert.ToInt32(check.ExecuteScalar()) == 0) return code;
                }
                sequence++;
            }
        }

        private static long LayThuTuMaBanSachTiepTheo(SqlConnection cn, SqlTransaction tx)
        {
            const string sql = @"SELECT ISNULL(MAX(TRY_CONVERT(BIGINT,SUBSTRING(MaBanSach,3,6))),0)+1
FROM dbo.BanSach WITH(UPDLOCK,HOLDLOCK)
WHERE LEN(MaBanSach)=8 AND MaBanSach LIKE N'BS%' AND TRY_CONVERT(BIGINT,SUBSTRING(MaBanSach,3,6)) IS NOT NULL";
            using (var cmd = new SqlCommand(sql, cn, tx)) return Convert.ToInt64(cmd.ExecuteScalar());
        }

        private static long LayThuTuMaVachTiepTheo(SqlConnection cn, SqlTransaction tx)
        {
            const string sql = @"SELECT ISNULL(MAX(TRY_CONVERT(BIGINT,SUBSTRING(MaVach,4,10))),0)+1
FROM dbo.BanSach WITH(UPDLOCK,HOLDLOCK)
WHERE LEN(MaVach)=13 AND MaVach LIKE N'893%' AND TRY_CONVERT(BIGINT,SUBSTRING(MaVach,4,10)) IS NOT NULL";
            using (var cmd = new SqlCommand(sql, cn, tx)) return Convert.ToInt64(cmd.ExecuteScalar());
        }

        private static string TaoMaBanSach(long sequence)
        {
            return "BS" + sequence.ToString("000000", CultureInfo.InvariantCulture);
        }

        private static string TaoMaVach(long sequence)
        {
            return "893" + sequence.ToString("0000000000", CultureInfo.InvariantCulture);
        }

        public DataTable LayTheLoaiDeKiemTraTrung()
        {
            return Table("SELECT Id,TenTheLoai,TrangThai FROM dbo.TheLoai ORDER BY Id");
        }

        // Existing supplier names are a text lookup; the schema has no NhaCungCap table.
        public List<string> LayNhaCungCapDaSuDung()
        {
            const string sql = @"SELECT DISTINCT LTRIM(RTRIM(NhaCungCap)) AS Ten
FROM dbo.PhieuNhapSach
WHERE NhaCungCap IS NOT NULL AND LTRIM(RTRIM(NhaCungCap)) <> N''
ORDER BY Ten";
            return Table(sql).Rows.Cast<DataRow>()
                .Select(r => Convert.ToString(r["Ten"]))
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => System.Text.RegularExpressions.Regex.Replace(name.Trim(), @"\s+", " "))
                .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First()).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        // Lưu UTC và snapshot hạn trong transaction tạo phiếu; các bản cũ NULL = chỉ xem.
        internal static int LaySoGioSuaPhieuNhap(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand(@"SELECT GiaTri FROM dbo.QuyDinhThuVien WITH(HOLDLOCK)
WHERE MaQuyDinh=N'SO_GIO_CHINH_SUA_PHIEU_NHAP'", cn, tx))
            {
                var raw = cmd.ExecuteScalar();
                if (raw == null) return 72; // Chỉ fallback cho database chưa có mã mới.
                int hours;
                if (!int.TryParse(Convert.ToString(raw), NumberStyles.None, CultureInfo.InvariantCulture, out hours) || hours < 1 || hours > 8760)
                    throw new InvalidOperationException("Quy định số giờ chỉnh sửa phiếu nhập không hợp lệ.");
                return hours;
            }
        }

        public bool CoTheChinhSuaPhieuNhap(int id)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT CASE WHEN ThoiDiemTao IS NOT NULL AND HanChinhSuaDen IS NOT NULL
AND SYSUTCDATETIME()<HanChinhSuaDen THEN 1 ELSE 0 END
FROM dbo.PhieuNhapSach WHERE Id=@Id", cn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cn.Open();
                var value = cmd.ExecuteScalar();
                return value != null && Convert.ToInt32(value) == 1;
            }
        }

        public PhieuNhapDraft LayPhieuNhapDraft(int id)
        {
            var snapshot=DauVetBanGhi.Read("PhieuNhapSach",id);
            const string h=@"SELECT pn.Id,pn.MaPhieuNhap,pn.NgayNhap,pn.NhaCungCapId,
COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''), ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT) AS NhaCungCap,pn.GhiChu,pn.NguoiTaoId
FROM dbo.PhieuNhapSach pn LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId WHERE pn.Id=@Id";
            var ht=Table(h,new SqlParameter("@Id",id));if(ht.Rows.Count==0)return null;var r=ht.Rows[0];
            var draft=new PhieuNhapDraft{Id=Convert.ToInt32(r["Id"]),MaPhieuNhap=Convert.ToString(r["MaPhieuNhap"]),NgayNhap=Convert.ToDateTime(r["NgayNhap"]),NhaCungCapId=r["NhaCungCapId"]==DBNull.Value?(int?)null:Convert.ToInt32(r["NhaCungCapId"]),NhaCungCap=r["NhaCungCap"]==DBNull.Value?null:Convert.ToString(r["NhaCungCap"]),GhiChu=r["GhiChu"]==DBNull.Value?null:Convert.ToString(r["GhiChu"]),NguoiTaoId=r["NguoiTaoId"]==DBNull.Value?(int?)null:Convert.ToInt32(r["NguoiTaoId"])};
            const string d=@"SELECT ct.Id ChiTietId,ct.DauSachId,ds.TieuDe,ds.ISBN,ct.SoLuong,ct.DonGia,
(SELECT COUNT(*) FROM dbo.BanSach b WHERE b.ChiTietPhieuNhapId=ct.Id AND (b.TrangThai<>@CoSan OR b.ViTriSachId IS NOT NULL
    OR EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon m WHERE m.BanSachId=b.Id)
    OR EXISTS(SELECT 1 FROM dbo.LichSuTrangThaiBanSach h WHERE h.BanSachId=b.Id)
    OR EXISTS(SELECT 1 FROM dbo.KhoanPhat k WHERE k.BanSachId=b.Id))) AS SoBanDaPhatSinhSuDung
FROM dbo.ChiTietPhieuNhap ct JOIN dbo.DauSach ds ON ds.Id=ct.DauSachId WHERE ct.PhieuNhapSachId=@Id ORDER BY ct.Id";
            var dt=Table(d,new SqlParameter("@Id",id),new SqlParameter("@CoSan",(byte)BanSachTrangThai.CoSan));
            foreach(DataRow x in dt.Rows)draft.ChiTiet.Add(new NhapSachItem{ChiTietId=Convert.ToInt32(x["ChiTietId"]),DauSachId=Convert.ToInt32(x["DauSachId"]),TieuDe=Convert.ToString(x["TieuDe"]),ISBN=Convert.ToString(x["ISBN"]),SoLuong=Convert.ToInt32(x["SoLuong"]),DonGia=Convert.ToDecimal(x["DonGia"]),SoBanDaPhatSinhSuDung=Convert.ToInt32(x["SoBanDaPhatSinhSuDung"])});
            if(snapshot!=DauVetBanGhi.Read("PhieuNhapSach",id))throw new InvalidOperationException("Phiếu nhập đang được cập nhật. Vui lòng tải lại.");
            draft.OriginalSnapshot=snapshot;
            return draft;
        }

        public DateTime LayNgayNhapHienTai()
        {
            // Cùng đồng hồ SQL Server với thời điểm tạo; lịch Việt Nam luôn UTC+07.
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT CONVERT(date, DATEADD(HOUR,7,SYSUTCDATETIME()))", cn))
            {
                cn.Open();
                return Convert.ToDateTime(cmd.ExecuteScalar()).Date;
            }
        }

        public bool NgayNhapPhieuNhapKhongThayDoi(int id, DateTime ngayNhap)
        {
            if (id <= 0) return false;
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT NgayNhap FROM dbo.PhieuNhapSach WHERE Id=@Id", cn))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cn.Open();
                var value = cmd.ExecuteScalar();
                return value != null && value != DBNull.Value && Convert.ToDateTime(value).Date == ngayNhap.Date;
            }
        }

        /// <summary>
        /// Kiểm tra hạn sửa theo giờ UTC của SQL Server và dấu vết lúc mở phiếu trước khi ghi.
        /// Dòng đã có bản sử dụng chỉ cho sửa thông tin chung của phiếu, như nhà cung cấp và ghi chú.
        /// </summary>
        public OperationResult CapNhatPhieuNhap(PhieuNhapDraft draft)
        {
            if(draft==null||!draft.Id.HasValue)return OperationResult.Fail("Phiếu nhập không hợp lệ.");
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))try{
                DateTime oldDate;string code;
                using(var q=new SqlCommand("SELECT MaPhieuNhap,NgayNhap,ThoiDiemTao,HanChinhSuaDen,SYSUTCDATETIME() FROM dbo.PhieuNhapSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx)){q.Parameters.AddWithValue("@Id",draft.Id.Value);using(var rd=q.ExecuteReader()){if(!rd.Read())throw new InvalidOperationException("Không tìm thấy phiếu nhập.");code=rd.GetString(0);oldDate=rd.GetDateTime(1);
                        if(rd.IsDBNull(2) || rd.IsDBNull(3) || rd.GetDateTime(4)>=rd.GetDateTime(3))
                            throw new InvalidOperationException("Phiếu nhập đã hết hạn chỉnh sửa hoặc là phiếu cũ chưa có giờ tạo chính xác. Chỉ được xem chi tiết.");
                    }}
                DauVetBanGhi.Check(cn,tx,"PhieuNhapSach",draft.Id.Value,draft.OriginalSnapshot);
                var existing=new Dictionary<int,Tuple<int,int,decimal,int>>();
                using(var q=new SqlCommand(@"SELECT ct.Id,ct.DauSachId,ct.SoLuong,ct.DonGia,
(SELECT COUNT(*) FROM dbo.BanSach b WHERE b.ChiTietPhieuNhapId=ct.Id AND (b.TrangThai<>@CoSan OR b.ViTriSachId IS NOT NULL
    OR EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon m WHERE m.BanSachId=b.Id)
    OR EXISTS(SELECT 1 FROM dbo.LichSuTrangThaiBanSach h WHERE h.BanSachId=b.Id)
    OR EXISTS(SELECT 1 FROM dbo.KhoanPhat k WHERE k.BanSachId=b.Id))) UsedCount
FROM dbo.ChiTietPhieuNhap ct WITH(UPDLOCK,HOLDLOCK) WHERE ct.PhieuNhapSachId=@Id",cn,tx))
                {q.Parameters.AddWithValue("@Id",draft.Id.Value);q.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan);using(var rd=q.ExecuteReader())while(rd.Read())existing[rd.GetInt32(0)]=Tuple.Create(rd.GetInt32(1),rd.GetInt32(2),rd.GetDecimal(3),rd.GetInt32(4));}
                var desired=(draft.ChiTiet??new List<NhapSachItem>()).ToList();
                if(desired.Any(x=>x==null||x.DauSachId<=0))throw new InvalidOperationException("Đầu sách trong phiếu không hợp lệ.");
                if(desired.Where(x=>x.ChiTietId.HasValue).GroupBy(x=>x.ChiTietId.Value).Any(x=>x.Count()>1))throw new InvalidOperationException("Mã chi tiết phiếu nhập bị trùng. Vui lòng tải lại.");
                if(desired.Any(x=>x.ChiTietId.HasValue&&!existing.ContainsKey(x.ChiTietId.Value)))throw new InvalidOperationException("Dòng đầu sách không thuộc phiếu nhập này.");
                EnsureReceiptCounts(cn,tx,draft.Id.Value);
                if(desired.Count==0)throw new InvalidOperationException("Phiếu nhập phải có ít nhất một đầu sách.");
                if(desired.Select(x=>x.DauSachId).Distinct().Count()!=desired.Count)throw new InvalidOperationException("Một đầu sách chỉ được xuất hiện một lần trong phiếu.");
                var desiredIds=new HashSet<int>(desired.Where(x=>x.ChiTietId.HasValue).Select(x=>x.ChiTietId.Value));
                foreach(var pair in existing)
                {
                    bool kept=desiredIds.Contains(pair.Key);
                    var item=desired.FirstOrDefault(x=>x.ChiTietId==pair.Key);
                    if(pair.Value.Item4>0)
                    {
                        if(!kept)throw new InvalidOperationException("Không thể xóa đầu sách đã có bản phát sinh mượn/trả hoặc trạng thái kho khác Có sẵn.");
                        if(item.DauSachId!=pair.Value.Item1||item.SoLuong!=pair.Value.Item2||item.DonGia!=pair.Value.Item3)throw new InvalidOperationException("Không thể đổi đầu sách, số lượng hoặc đơn giá: bản sách đã được xếp vị trí, phát sinh mượn/trả, khoản phạt, lịch sử trạng thái hoặc không còn Có sẵn. Bạn vẫn có thể sửa Nhà cung cấp/Ghi chú.");
                    }
                }
                if(draft.NgayNhap.Date!=oldDate.Date)
                    throw new InvalidOperationException("Ngày nhập của phiếu đã tạo không được chỉnh sửa.");

                foreach(var pair in existing.Where(x=>!desiredIds.Contains(x.Key)).ToList())
                {using(var delBooks=new SqlCommand("DELETE dbo.BanSach WHERE ChiTietPhieuNhapId=@Ct",cn,tx)){delBooks.Parameters.AddWithValue("@Ct",pair.Key);delBooks.ExecuteNonQuery();}using(var del=new SqlCommand("DELETE dbo.ChiTietPhieuNhap WHERE Id=@Ct",cn,tx)){del.Parameters.AddWithValue("@Ct",pair.Key);del.ExecuteNonQuery();}}

                long maBanSachSequence=LayThuTuMaBanSachTiepTheo(cn,tx);
                long maVachSequence=LayThuTuMaVachTiepTheo(cn,tx);
                foreach(var item in desired)
                {
                    if(item.SoLuong<=0)throw new InvalidOperationException("Số lượng phải lớn hơn 0.");if(item.DonGia<0)throw new InvalidOperationException("Đơn giá không được âm.");
                    if(!item.ChiTietId.HasValue||existing[item.ChiTietId.Value].Item1!=item.DauSachId)
                        using(var check=new SqlCommand("SELECT COUNT(*) FROM dbo.DauSach WITH(HOLDLOCK) WHERE Id=@D AND TrangThai=1",cn,tx))
                        {check.Parameters.AddWithValue("@D",item.DauSachId);if(Convert.ToInt32(check.ExecuteScalar())==0)throw new InvalidOperationException("Đầu sách đã ngừng sử dụng hoặc không tồn tại.");}
                    int detailId;int oldQty=0;int used=0;
                    if(item.ChiTietId.HasValue)
                    {
                        Tuple<int,int,decimal,int> old;
                        if(!existing.TryGetValue(item.ChiTietId.Value,out old))
                            throw new InvalidOperationException("Dòng đầu sách không thuộc phiếu nhập này.");
                        detailId=item.ChiTietId.Value;oldQty=old.Item2;used=old.Item4;
                        if(used==0)
                        {
                            using(var u=new SqlCommand("UPDATE dbo.ChiTietPhieuNhap SET DauSachId=@D,SoLuong=@S,DonGia=@G WHERE Id=@Ct",cn,tx)){u.Parameters.AddWithValue("@D",item.DauSachId);u.Parameters.AddWithValue("@S",item.SoLuong);u.Parameters.AddWithValue("@G",item.DonGia);u.Parameters.AddWithValue("@Ct",detailId);u.ExecuteNonQuery();}
                            using(var u=new SqlCommand("UPDATE dbo.BanSach SET DauSachId=@D,GiaNhap=@G WHERE ChiTietPhieuNhapId=@Ct",cn,tx)){u.Parameters.AddWithValue("@D",item.DauSachId);u.Parameters.AddWithValue("@G",item.DonGia);u.Parameters.AddWithValue("@Ct",detailId);u.ExecuteNonQuery();}
                            if(item.SoLuong<oldQty){int remove=oldQty-item.SoLuong;using(var d=new SqlCommand(@"DELETE FROM dbo.BanSach WHERE Id IN (SELECT TOP (@N) Id FROM dbo.BanSach WHERE ChiTietPhieuNhapId=@Ct ORDER BY Id DESC)",cn,tx)){d.Parameters.AddWithValue("@N",remove);d.Parameters.AddWithValue("@Ct",detailId);d.ExecuteNonQuery();}}
                        }
                    }
                    else
                    {
                        using(var check=new SqlCommand("SELECT COUNT(*) FROM dbo.DauSach WITH(HOLDLOCK) WHERE Id=@D AND TrangThai=1",cn,tx)){check.Parameters.AddWithValue("@D",item.DauSachId);if(Convert.ToInt32(check.ExecuteScalar())==0)throw new InvalidOperationException("Đầu sách đã ngừng sử dụng hoặc không tồn tại.");}
                        using(var ins=new SqlCommand("INSERT dbo.ChiTietPhieuNhap(PhieuNhapSachId,DauSachId,SoLuong,DonGia) OUTPUT INSERTED.Id VALUES(@P,@D,@S,@G)",cn,tx)){ins.Parameters.AddWithValue("@P",draft.Id.Value);ins.Parameters.AddWithValue("@D",item.DauSachId);ins.Parameters.AddWithValue("@S",item.SoLuong);ins.Parameters.AddWithValue("@G",item.DonGia);detailId=Convert.ToInt32(ins.ExecuteScalar());}
                        oldQty=0;
                    }
                    int addCount=item.SoLuong-oldQty;if(used>0)addCount=0;
                    for(int i=0;i<addCount;i++)
                    {
                        string ma=TaoMaBanSach(maBanSachSequence++);
                        string maVach=TaoMaVach(maVachSequence++);
                        using(var ins=new SqlCommand("INSERT dbo.BanSach(DauSachId,ChiTietPhieuNhapId,MaBanSach,MaVach,ViTriSachId,TrangThai,NgayNhap,GiaNhap) VALUES(@D,@Ct,@Ma,@MaVach,NULL,@CoSan,@Ngay,@Gia)",cn,tx))
                        {
                            ins.Parameters.AddWithValue("@D",item.DauSachId);ins.Parameters.AddWithValue("@Ct",detailId);ins.Parameters.AddWithValue("@Ma",ma);ins.Parameters.AddWithValue("@MaVach",maVach);ins.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan);ins.Parameters.AddWithValue("@Ngay",oldDate.Date);ins.Parameters.AddWithValue("@Gia",item.DonGia);ins.ExecuteNonQuery();
                        }
                    }
                }
                string supplierName=NhaCungCapDAL.ValidateReceiptSupplier(cn,tx,draft.NhaCungCapId.Value,draft.Id);
                EnsureReceiptCounts(cn,tx,draft.Id.Value);
                decimal total=desired.Sum(x=>x.ThanhTien);using(var u=new SqlCommand("UPDATE dbo.PhieuNhapSach SET NhaCungCapId=@NccId,NhaCungCap=@Ncc,TongTien=@Tong,GhiChu=@GhiChu WHERE Id=@Id AND ThoiDiemTao IS NOT NULL AND HanChinhSuaDen IS NOT NULL AND SYSUTCDATETIME()<HanChinhSuaDen",cn,tx)){u.Parameters.AddWithValue("@NccId",draft.NhaCungCapId.Value);u.Parameters.AddWithValue("@Ncc",supplierName);u.Parameters.AddWithValue("@Tong",total);u.Parameters.AddWithValue("@GhiChu",V(string.IsNullOrWhiteSpace(draft.GhiChu)?null:draft.GhiChu.Trim()));u.Parameters.AddWithValue("@Id",draft.Id.Value);if(u.ExecuteNonQuery()!=1) throw new InvalidOperationException("Đã hết hạn chỉnh sửa phiếu nhập. Thay đổi không được lưu.");}
                using (var finalCheck = new SqlCommand(@"SELECT CASE WHEN ThoiDiemTao IS NOT NULL
AND HanChinhSuaDen IS NOT NULL AND SYSUTCDATETIME()<HanChinhSuaDen THEN 1 ELSE 0 END
FROM dbo.PhieuNhapSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                {
                    finalCheck.Parameters.AddWithValue("@Id", draft.Id.Value);
                    if (Convert.ToInt32(finalCheck.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("Phiếu nhập đã hết thời hạn chỉnh sửa. Tất cả thay đổi được hoàn tác.");
                }
                tx.Commit();return new OperationResult{Success=true,Code=draft.Id.Value.ToString(),Message="Cập nhật phiếu nhập "+code+" thành công."};
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }

        public OperationResult TaoPhieuNhap(PhieuNhapDraft draft)
        {
            if (draft == null || draft.ChiTiet == null || draft.ChiTiet.Count == 0) return OperationResult.Fail("Phiếu nhập phải có ít nhất một đầu sách.");
            if(draft.ChiTiet.Any(x=>x==null||x.DauSachId<=0||x.SoLuong<=0||x.DonGia<0)||draft.ChiTiet.Select(x=>x.DauSachId).Distinct().Count()!=draft.ChiTiet.Count)
                return OperationResult.Fail("Chi tiết phiếu nhập không hợp lệ hoặc đầu sách bị trùng.");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open(); using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        decimal total = draft.ChiTiet.Sum(x => x.ThanhTien);
                        // Chốt DUY NHẤT thời gian trên SQL Server trong transaction; Việt Nam UTC+07, không DST.
                        DateTime thoiDiemTaoUtc, ngayNhapVietNam;
                        using (var now = new SqlCommand(@"DECLARE @Utc DATETIME2(7)=SYSUTCDATETIME();
SELECT @Utc, CONVERT(date,DATEADD(HOUR,7,@Utc));", cn, tx))
                        using (var reader = now.ExecuteReader())
                        {
                            reader.Read();
                            thoiDiemTaoUtc = reader.GetDateTime(0);
                            ngayNhapVietNam = reader.GetDateTime(1);
                        }
                        // Mã phiếu nhập luôn do DAL sinh trong cùng transaction. UI chỉ hiển thị preview readonly.
                        // Serializable + UPDLOCK/HOLDLOCK + UNIQUE(MaPhieuNhap) bảo vệ khi nhiều máy tạo phiếu đồng thời.
                        var code = TaoMaPhieuNhapTiepTheo(cn, tx, ngayNhapVietNam.Year);
                        string supplierName = NhaCungCapDAL.ValidateReceiptSupplier(cn, tx, draft.NhaCungCapId.Value, null);
                        int phieuId;
                        using (var cmd = new SqlCommand(@"INSERT dbo.PhieuNhapSach(MaPhieuNhap,NgayNhap,ThoiDiemTao,HanChinhSuaDen,NhaCungCapId,NhaCungCap,TongTien,NguoiTaoId,GhiChu)
OUTPUT INSERTED.Id VALUES(@Ma,@Ngay,@TaoUtc,DATEADD(HOUR,@SoGio,@TaoUtc),@NccId,@Ncc,@Tong,@NguoiTao,@GhiChu)", cn, tx))
                        { cmd.Parameters.AddWithValue("@SoGio",LaySoGioSuaPhieuNhap(cn,tx));
                                    cmd.Parameters.AddWithValue("@Ma", code); cmd.Parameters.Add("@TaoUtc", SqlDbType.DateTime2).Value = thoiDiemTaoUtc; cmd.Parameters.Add("@Ngay", SqlDbType.Date).Value = ngayNhapVietNam; cmd.Parameters.AddWithValue("@NccId", draft.NhaCungCapId.Value); cmd.Parameters.AddWithValue("@Ncc", supplierName); cmd.Parameters.AddWithValue("@Tong", total); cmd.Parameters.AddWithValue("@NguoiTao", V(draft.NguoiTaoId)); cmd.Parameters.AddWithValue("@GhiChu", V(string.IsNullOrWhiteSpace(draft.GhiChu) ? null : draft.GhiChu.Trim())); phieuId = Convert.ToInt32(cmd.ExecuteScalar()); }
                        long maBanSachSequence = LayThuTuMaBanSachTiepTheo(cn, tx);
                        long maVachSequence = LayThuTuMaVachTiepTheo(cn, tx);
                        int created = 0;
                        foreach (var item in draft.ChiTiet)
                        {
                            using (var check = new SqlCommand("SELECT COUNT(*) FROM dbo.DauSach WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id AND TrangThai=1", cn, tx))
                            { check.Parameters.AddWithValue("@Id", item.DauSachId); if (Convert.ToInt32(check.ExecuteScalar()) == 0) throw new InvalidOperationException("Đầu sách đã ngừng sử dụng hoặc không còn tồn tại."); }
                            int detailId;
                            using (var cmd = new SqlCommand("INSERT dbo.ChiTietPhieuNhap(PhieuNhapSachId,DauSachId,SoLuong,DonGia) OUTPUT INSERTED.Id VALUES(@Phieu,@DauSach,@SoLuong,@DonGia)", cn, tx))
                            { cmd.Parameters.AddWithValue("@Phieu", phieuId); cmd.Parameters.AddWithValue("@DauSach", item.DauSachId); cmd.Parameters.AddWithValue("@SoLuong", item.SoLuong); cmd.Parameters.AddWithValue("@DonGia", item.DonGia); detailId = Convert.ToInt32(cmd.ExecuteScalar()); }
                            for (int i = 1; i <= item.SoLuong; i++)
                            {
                                string ma = TaoMaBanSach(maBanSachSequence++);
                                string maVach = TaoMaVach(maVachSequence++);
                                using (var cmd = new SqlCommand("INSERT dbo.BanSach(DauSachId,ChiTietPhieuNhapId,MaBanSach,MaVach,ViTriSachId,TrangThai,NgayNhap,GiaNhap) VALUES(@DauSach,@ChiTiet,@Ma,@MaVach,NULL,@CoSan,@Ngay,@Gia)", cn, tx))
                                {
                                    cmd.Parameters.AddWithValue("@DauSach", item.DauSachId);
                                    cmd.Parameters.AddWithValue("@ChiTiet", detailId);
                                    cmd.Parameters.AddWithValue("@Ma", ma);
                                    cmd.Parameters.AddWithValue("@MaVach", maVach);
                                    cmd.Parameters.AddWithValue("@CoSan", (byte)BanSachTrangThai.CoSan);
                                    cmd.Parameters.AddWithValue("@Ngay", ngayNhapVietNam);
                                    cmd.Parameters.AddWithValue("@Gia", item.DonGia);
                                    cmd.ExecuteNonQuery();
                                }
                                created++;
                            }
                        }
                        EnsureReceiptCounts(cn,tx,phieuId);
                        tx.Commit(); return new OperationResult { Success = true, Code = phieuId.ToString(), Message = "Tạo phiếu nhập thành công. Đã tạo " + created + " bản sách và barcode nội bộ." };
                    }
                    catch (Exception ex) { try { tx.Rollback(); } catch { } return OperationResult.Fail("Không thể tạo phiếu nhập: " + ex.Message); }
                }
            }
        }
    }
}
