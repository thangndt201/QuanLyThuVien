using System;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;

namespace QLThuVien.DAL.TroLyAI
{
    public sealed class AiChatDAL
    {
        private const int MaxRows = 20;

        // Số dư dựa trên khoản đã ghi nhận và giao dịch thanh toán, cùng cách tính của Cổng độc giả.
        private const string KhoanPhat = @"
        FROM dbo.KhoanPhat kp
        JOIN dbo.DocGia dg ON dg.Id=kp.DocGiaId
        OUTER APPLY (SELECT SUM(tt.SoTien) AS DaTra FROM dbo.ThanhToanPhat tt WHERE tt.KhoanPhatId=kp.Id) pay
        CROSS APPLY (SELECT CASE WHEN kp.LaMienLegacy=0 AND kp.SoTien>ISNULL(pay.DaTra,0)
        THEN kp.SoTien-ISNULL(pay.DaTra,0) ELSE 0 END AS ConLai) balance";

        public DataTable LayDocGiaConPhat()
        {
            return Doc(@"SELECT TOP (@Limit) dg.MaDocGia,dg.HoTen,SUM(balance.ConLai) AS ConLai" + KhoanPhat + @"
            WHERE kp.TrangThai=1 AND balance.ConLai>0
            GROUP BY dg.Id,dg.MaDocGia,dg.HoTen
            ORDER BY ConLai DESC,dg.MaDocGia");
        }

        public DataTable LayKhoanPhat(string tuKhoa, int trangThai, int? nguoiDungId = null)
        {
            return Doc(@"SELECT TOP (@Limit) kp.MaKhoanPhat,dg.MaDocGia,dg.HoTen,
                 kp.SoTien,balance.ConLai,kp.NgayTao,
                 CASE WHEN kp.LaMienLegacy=1 THEN N'Được miễn' WHEN kp.TrangThai=2 OR balance.ConLai=0
                      THEN N'Đã thanh toán' ELSE N'Chưa thanh toán' END AS TrangThai,
                 SUM(CASE WHEN kp.TrangThai=1 THEN balance.ConLai ELSE 0 END) OVER () AS TongConLai" + KhoanPhat + @"
                WHERE (@UserId IS NULL OR dg.NguoiDungId=@UserId)
                  AND (@Status=0 OR (@Status=1 AND kp.TrangThai=1 AND balance.ConLai>0)
                                 OR (@Status=2 AND kp.LaMienLegacy=0 AND (kp.TrangThai=2 OR balance.ConLai=0)))
                  AND (@Search=N'' OR kp.MaKhoanPhat=@Search OR dg.MaDocGia=@Search OR dg.HoTen LIKE @Like ESCAPE N'~'
                       OR EXISTS(SELECT 1 FROM dbo.TheDocGia td WHERE td.DocGiaId=dg.Id AND td.SoThe=@Search))
                ORDER BY kp.NgayTao DESC,kp.Id DESC",
                Search(tuKhoa), Like(tuKhoa), new SqlParameter("@Status", trangThai),
                new SqlParameter("@UserId", SqlDbType.Int) { Value = (object)nguoiDungId ?? DBNull.Value });
        }

        public DataTable LayPhieuNhapTheoMa(string ma)
        {
            return Doc(@"SELECT TOP (@Limit) pn.MaPhieuNhap,pn.NgayNhap,
             COALESCE(NULLIF(pn.NhaCungCap COLLATE DATABASE_DEFAULT,N''),ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT) AS NhaCungCap,
             pn.TongTien,ds.TieuDe,ct.SoLuong,ct.DonGia
            FROM dbo.PhieuNhapSach pn
            LEFT JOIN dbo.NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId
            LEFT JOIN dbo.ChiTietPhieuNhap ct ON ct.PhieuNhapSachId=pn.Id
            LEFT JOIN dbo.DauSach ds ON ds.Id=ct.DauSachId
            WHERE pn.MaPhieuNhap=@Search
            ORDER BY pn.Id,ct.Id", Search(ma));
        }

        public DataTable LayNhaCungCap(string tuKhoa)
        {
            return Doc(@"SELECT TOP (@Limit) MaNhaCungCap,TenNhaCungCap,TrangThai
                        FROM dbo.NhaCungCap
                        WHERE @Search=N'' OR MaNhaCungCap=@Search OR TenNhaCungCap LIKE @Like ESCAPE N'~'
                        ORDER BY TenNhaCungCap,Id", Search(tuKhoa), Like(tuKhoa));
        }

        // Các cột dùng cho nghiệp vụ trả/gia hạn. Mỗi nhánh BUS chỉ hiển thị cột cần thiết.
        public DataTable LayDongChuaTra(string tuKhoa)
        {
            return Doc(@"SELECT TOP (@Limit) pm.MaPhieuMuon,dg.MaDocGia,dg.HoTen,td.SoThe,
                         bs.MaBanSach,ds.TieuDe,ct.HanTra,ct.SoLanGiaHan,
                         dg.TrangThai AS TrangThaiDocGia,td.TrangThai AS TrangThaiThe,td.NgayHetHan
                        FROM dbo.ChiTietPhieuMuon ct
                        JOIN dbo.PhieuMuon pm ON pm.Id=ct.PhieuMuonId
                        JOIN dbo.TheDocGia td ON td.Id=pm.TheDocGiaId
                        JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
                        JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId
                        JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
                        WHERE NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra tr WHERE tr.ChiTietPhieuMuonId=ct.Id)
                          AND (pm.MaPhieuMuon=@Search OR dg.MaDocGia=@Search OR td.SoThe=@Search
                               OR bs.MaBanSach=@Search OR bs.MaVach=@Search OR dg.HoTen LIKE @Like ESCAPE N'~')
                        ORDER BY ct.HanTra,ct.Id", Search(tuKhoa), Like(tuKhoa));
        }

        public DataTable LayDongDaTra(string tuKhoa)
        {
            return Doc(@"SELECT TOP (@Limit) pt.MaPhieuTra,pm.MaPhieuMuon,dg.MaDocGia,bs.MaBanSach,ds.TieuDe,pt.NgayTra,
                     CASE tr.TinhTrangKhiTra WHEN 1 THEN N'Bình thường' WHEN 2 THEN N'Hư hỏng nhẹ'
                          WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất' ELSE N'Chưa rõ' END AS TinhTrang
                    FROM dbo.ChiTietPhieuTra tr
                    JOIN dbo.PhieuTra pt ON pt.Id=tr.PhieuTraId
                    JOIN dbo.ChiTietPhieuMuon ct ON ct.Id=tr.ChiTietPhieuMuonId
                    JOIN dbo.PhieuMuon pm ON pm.Id=ct.PhieuMuonId
                    JOIN dbo.TheDocGia td ON td.Id=pm.TheDocGiaId
                    JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
                    JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId
                    JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
                    WHERE pt.MaPhieuTra=@Search OR pm.MaPhieuMuon=@Search OR dg.MaDocGia=@Search OR td.SoThe=@Search
                    ORDER BY pt.NgayTra DESC,tr.Id DESC", Search(tuKhoa));
        }

        private static SqlParameter Search(string value) => new SqlParameter("@Search", value ?? "");
        private static SqlParameter Like(string value) => new SqlParameter("@Like", PhanTrangDAL.ContainsPattern(value));

        private static DataTable Doc(string sql, params SqlParameter[] parameters)
        {
            using (var connection = KetNoiCSDLHelper.TaoKetNoi())
            using (var command = new SqlCommand(sql, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.Add("@Limit", SqlDbType.Int).Value = MaxRows + 1;
                command.Parameters.AddRange(parameters);
                var result = new DataTable();
                adapter.Fill(result);
                return result;
            }
        }
    }
}
