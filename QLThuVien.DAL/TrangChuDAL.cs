using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.ET.TrangChu;

namespace QLThuVien.DAL.TrangChu
{
    /// <summary>
    /// Cac truy van phuc vu man hinh Trang chu: 4 the thong ke, bieu do,
    /// phieu muon gan day, sach qua han, thong bao.
    /// </summary>
    public class TrangChuDAL
    {
        public ThongKeTongQuan LayThongKeTongQuan()
        {
            const string sql = @"
SELECT
    (SELECT COUNT(*) FROM DauSach WHERE TrangThai = 1),
    (SELECT COUNT(*) FROM DocGia WHERE TrangThai = 1),
    (SELECT COUNT(*) FROM PhieuMuon WHERE CAST(NgayMuon AS DATE) = CAST(GETDATE() AS DATE)),
    (SELECT COUNT(*) FROM ChiTietPhieuMuon ctpm
      LEFT JOIN ChiTietPhieuTra ctpt ON ctpt.ChiTietPhieuMuonId = ctpm.Id
      WHERE ctpt.Id IS NULL AND ctpm.HanTra < CAST(GETDATE() AS DATE))";

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    reader.Read();
                    return new ThongKeTongQuan
                    {
                        TongDauSach = reader.GetInt32(0),
                        DocGiaHoatDong = reader.GetInt32(1),
                        PhieuMuonHomNay = reader.GetInt32(2),
                        SoLuotQuaHan = reader.GetInt32(3)
                    };
                }
            }
        }

        public List<PhieuMuonGanDay> LayPhieuMuonGanDay(int soLuong = 5)
        {
            var ds = new List<PhieuMuonGanDay>();

            const string sql = @"
                SELECT TOP (@SoLuong)
                       pm.MaPhieuMuon,
                       ds.TieuDe        AS TenSach,
                       pm.NgayMuon,
                       ctpm.HanTra,
                       CASE WHEN EXISTS(SELECT 1 FROM ChiTietPhieuTra tr WHERE tr.ChiTietPhieuMuonId=ctpm.Id) THEN 1 ELSE 0 END AS DaTra
                FROM PhieuMuon pm
                JOIN ChiTietPhieuMuon ctpm ON ctpm.PhieuMuonId = pm.Id
                JOIN BanSach bs            ON bs.Id = ctpm.BanSachId
                JOIN DauSach ds             ON ds.Id = bs.DauSachId
                ORDER BY pm.NgayMuon DESC, pm.Id DESC";

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@SoLuong", soLuong);
                cn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var hanTra = (DateTime)reader["HanTra"];
                        bool quaHan = hanTra.Date < DateTime.Today;

                        ds.Add(new PhieuMuonGanDay
                        {
                            MaPhieuMuon = reader["MaPhieuMuon"].ToString(),
                            TenSach = reader["TenSach"].ToString(),
                            NgayMuon = (DateTime)reader["NgayMuon"],
                            HanTra = hanTra,
                            TrangThai = Convert.ToInt32(reader["DaTra"]) == 1 ? "Đã trả" : (quaHan ? "Quá hạn" : "Đang mượn")
                        });
                    }
                }
            }

            return ds;
        }

        public List<SachQuaHan> LaySachQuaHan(int soLuong = 5)
        {
            var ds = new List<SachQuaHan>();

            const string sql = @"
                SELECT TOP (@SoLuong)
                       dsach.TieuDe AS TenSach,
                       pm.MaPhieuMuon,
                       pm.NgayMuon,
                       ctpm.HanTra,
                       dg.HoTen AS TenDocGia,
                       DATEDIFF(DAY, ctpm.HanTra, CAST(GETDATE() AS DATE)) AS SoNgayQuaHan
                FROM ChiTietPhieuMuon ctpm
                JOIN PhieuMuon pm  ON pm.Id = ctpm.PhieuMuonId
                JOIN TheDocGia td  ON td.Id = pm.TheDocGiaId
                JOIN DocGia dg     ON dg.Id = td.DocGiaId
                JOIN BanSach bs    ON bs.Id = ctpm.BanSachId
                JOIN DauSach dsach ON dsach.Id = bs.DauSachId
                LEFT JOIN ChiTietPhieuTra ctpt ON ctpt.ChiTietPhieuMuonId = ctpm.Id
                WHERE ctpt.Id IS NULL
                  AND ctpm.HanTra < CAST(GETDATE() AS DATE)
                ORDER BY SoNgayQuaHan DESC";

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@SoLuong", soLuong);
                cn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ds.Add(new SachQuaHan
                        {
                            TenSach = reader["TenSach"].ToString(),
                            MaPhieuMuon = reader["MaPhieuMuon"].ToString(),
                            SoNgayQuaHan = (int)reader["SoNgayQuaHan"],
                            NgayMuon = Convert.ToDateTime(reader["NgayMuon"]),
                            HanTra = Convert.ToDateTime(reader["HanTra"]),
                            TenDocGia = reader["TenDocGia"].ToString()
                        });
                    }
                }
            }

            return ds;
        }

        public List<MucMuonTheoThang> LayMuonTheoThang(int soThang = 6)
        {
            var ketQua = new List<MucMuonTheoThang>();

            // Danh sach thang can hien thi, tinh tu thang hien tai lui ve truoc.
            var danhSachThang = new List<(int Nam, int Thang)>();
            var moc = DateTime.Today;
            for (int i = soThang - 1; i >= 0; i--)
            {
                var d = moc.AddMonths(-i);
                danhSachThang.Add((d.Year, d.Month));
            }

            var dem = new Dictionary<string, int>();

            const string sql = @"
                SELECT YEAR(NgayMuon) AS Nam, MONTH(NgayMuon) AS Thang, COUNT(*) AS SoLuong
                FROM PhieuMuon
                WHERE NgayMuon >= @TuNgay
                GROUP BY YEAR(NgayMuon), MONTH(NgayMuon)";

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@TuNgay", moc.AddMonths(-(soThang - 1)).AddDays(1 - moc.Day));
                cn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string key = reader["Nam"] + "-" + reader["Thang"];
                        dem[key] = (int)reader["SoLuong"];
                    }
                }
            }

            foreach (var (nam, thang) in danhSachThang)
            {
                string key = nam + "-" + thang;
                ketQua.Add(new MucMuonTheoThang
                {
                    NhanThang = "T" + thang,
                    SoLuotMuon = dem.ContainsKey(key) ? dem[key] : 0
                });
            }

            return ketQua;
        }

        public List<TyLeTheLoai> LayTyLeMuonTheoTheLoai(int soLuong = 5)
        {
            var ds = new List<TyLeTheLoai>();

            const string sql = @"
                SELECT TOP (@SoLuong) tl.TenTheLoai, COUNT(*) AS SoLuot
                FROM ChiTietPhieuMuon ctpm
                JOIN BanSach bs               ON bs.Id = ctpm.BanSachId
                JOIN DauSach_TheLoai dstl     ON dstl.DauSachId = bs.DauSachId
                JOIN TheLoai tl               ON tl.Id = dstl.TheLoaiId
                GROUP BY tl.TenTheLoai
                ORDER BY SoLuot DESC";

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.AddWithValue("@SoLuong", soLuong);
                cn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ds.Add(new TyLeTheLoai
                        {
                            TenTheLoai = reader["TenTheLoai"].ToString(),
                            SoLuot = (int)reader["SoLuot"]
                        });
                    }
                }
            }

            int tongCong = 0;
            foreach (var x in ds) tongCong += x.SoLuot;
            if (tongCong > 0)
            {
                foreach (var x in ds)
                    x.TyLePhanTram = Math.Round(x.SoLuot * 100.0 / tongCong, 1);
            }

            return ds;
        }

        private static object[] LayGiaTriThongBao(params string[] queries)
        {
            var values = new object[queries.Length];
            try
            {
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                using (var cmd = new SqlCommand("SELECT (" + string.Join("), (", queries) + ")", cn))
                {
                    cn.Open();
                    using (var reader = cmd.ExecuteReader())
                        if (reader.Read()) reader.GetValues(values);
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Thong bao Trang chu: " + ex.Message);
                // Preserve the available notifications when one aggregate fails.
                using (var cn = KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    for (int i = 0; i < queries.Length; i++)
                    {
                        try
                        {
                            using (var cmd = new SqlCommand(queries[i], cn))
                                values[i] = cmd.ExecuteScalar();
                        }
                        catch (SqlException error)
                        {
                            System.Diagnostics.Trace.TraceError("Thong bao Trang chu: " + error.Message);
                        }
                    }
                }
            }

            return values;
        }

        public List<ThongBaoHeThong> LayThongBaoGanDay()
        {
            var ds = new List<ThongBaoHeThong>();
            var homNay = DateTime.Today;
            var vn = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
            const string chuaTra = "FROM ChiTietPhieuMuon ctpm LEFT JOIN ChiTietPhieuTra ctpt ON ctpt.ChiTietPhieuMuonId = ctpm.Id WHERE ctpt.Id IS NULL ";
            const string hienNay = "CAST(GETDATE() AS DATE)";
            var values = LayGiaTriThongBao(
                "SELECT COUNT(*) " + chuaTra + "AND ctpm.HanTra < " + hienNay,
                "SELECT COUNT(*) FROM KhoanPhat WHERE TrangThai = 1 AND LaMienLegacy = 0",
                "SELECT ISNULL(SUM(SoTien), 0) FROM KhoanPhat WHERE TrangThai = 1 AND LaMienLegacy = 0",
                "SELECT COUNT(*) FROM TheDocGia WHERE TrangThai = 1 AND NgayHetHan < " + hienNay,
                "SELECT COUNT(*) FROM TheDocGia WHERE TrangThai = 1 AND NgayHetHan >= " + hienNay + " AND NgayHetHan <= DATEADD(DAY, 30, " + hienNay + ")",
                "SELECT COUNT(*) " + chuaTra + "AND ctpm.HanTra >= " + hienNay + " AND ctpm.HanTra <= DATEADD(DAY, 3, " + hienNay + ")",
                "SELECT COUNT(*) FROM BanSach WHERE TrangThai = 1 AND ViTriSachId IS NULL",
                "SELECT COUNT(*) FROM PhieuMuon WHERE CAST(NgayMuon AS DATE) = " + hienNay);

            // Cần xử lý ngay (Lưu ý)
            int quaHan = Convert.ToInt32(values[0]);
            if (quaHan > 0)
                ds.Add(new ThongBaoHeThong { TieuDe = "Có " + quaHan + " sách đang quá hạn, cần nhắc độc giả trả", Loai = "warning", ThoiGian = homNay });

            int phat = Convert.ToInt32(values[1]);
            if (phat > 0)
            {
                decimal soTien = Convert.ToDecimal(values[2]);
                ds.Add(new ThongBaoHeThong { TieuDe = "Có " + phat + " khoản phạt chưa thanh toán (tổng " + soTien.ToString("N0", vn) + " đ)", Loai = "warning", ThoiGian = homNay });
            }

            int theHetHan = Convert.ToInt32(values[3]);
            if (theHetHan > 0)
                ds.Add(new ThongBaoHeThong { TieuDe = theHetHan + " thẻ độc giả đã hết hạn nhưng vẫn đang hoạt động", Loai = "warning", ThoiGian = homNay });

            int theSapHet = Convert.ToInt32(values[4]);
            if (theSapHet > 0)
                ds.Add(new ThongBaoHeThong { TieuDe = theSapHet + " thẻ độc giả sắp hết hạn trong 30 ngày tới", Loai = "warning", ThoiGian = homNay });

            // Việc cần theo dõi (Thông tin)
            int sapDenHan = Convert.ToInt32(values[5]);
            if (sapDenHan > 0)
                ds.Add(new ThongBaoHeThong { TieuDe = sapDenHan + " sách đến hạn trả trong 3 ngày tới", Loai = "info", ThoiGian = homNay });

            int chuaXepViTri = Convert.ToInt32(values[6]);
            if (chuaXepViTri > 0)
                ds.Add(new ThongBaoHeThong { TieuDe = chuaXepViTri + " bản sách chưa được xếp vị trí lên kệ", Loai = "info", ThoiGian = homNay });

            int phieuHomNay = Convert.ToInt32(values[7]);
            if (phieuHomNay > 0)
                ds.Add(new ThongBaoHeThong { TieuDe = "Hôm nay có " + phieuHomNay + " phiếu mượn mới", Loai = "info", ThoiGian = homNay });

            if (ds.Count == 0)
                ds.Add(new ThongBaoHeThong { TieuDe = "Mọi thứ đều ổn, hiện không có việc cần xử lý", Loai = "success", ThoiGian = homNay });

            return ds;
        }
    }
}
