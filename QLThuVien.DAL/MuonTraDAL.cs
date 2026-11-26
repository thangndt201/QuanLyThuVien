using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;
using QLThuVien.ET.QuanTriHeThong;

namespace QLThuVien.DAL.MuonTra
{
    public class MuonTraDAL
    {
        public QuyDinhMuonTra LayQuyDinh()
        { using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();return ReadPolicy(cn,null);} }
        private static QuyDinhMuonTra ReadPolicy(SqlConnection cn, SqlTransaction tx)
        {
            var values=new Dictionary<string,string>();
            using(var q=new SqlCommand("SELECT MaQuyDinh,GiaTri FROM dbo.QuyDinhThuVien WITH(READCOMMITTEDLOCK)",cn,tx))
            using(var rd=q.ExecuteReader())while(rd.Read())values.Add(rd.GetString(0),rd.GetString(1));
            Func<string,int,int,int> number=(key,min,max)=> {
                string text; int value;
                if(!values.TryGetValue(key,out text) || !int.TryParse(text,out value) || value<min || value>max)
                    throw new InvalidOperationException("Quy định "+key+" chưa được cấu hình hợp lệ. Vui lòng kiểm tra Quy định thư viện.");
                return value;
            };
            // Mã mới: DB cũ chưa có bản ghi thì dùng mặc định tương thích;
            // có bản ghi sai giá trị phải báo lỗi, không âm thầm thay bằng mặc định.
            Func<string,int,int,int,int> newNumber=(key,fallback,min,max)=> {
                string text;
                if (!values.TryGetValue(key,out text)) return fallback;
                int value;
                if (!int.TryParse(text,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out value)
                    || value<min || value>max)
                    throw new InvalidOperationException("Quy định " + key + " có giá trị không hợp lệ. Vui lòng kiểm tra Quy định thư viện.");
                return value;
            };
            return new QuyDinhMuonTra {
                MaxBooks=number("SO_SACH_MUON_TOI_DA",1,100),
                BorrowDays=number("SO_NGAY_MUON_MAC_DINH",1,365),
                RenewalDays=number("SO_NGAY_GIA_HAN_MAC_DINH",1,90),
                MaxRenewals=number("SO_LAN_GIA_HAN_TOI_DA",0,20),
                DailyFine=number("TIEN_PHAT_QUA_HAN_MOI_NGAY",0,1000000),
                LightDamageFine=number("MUC_PHAT_HU_HONG_NHE",0,100000000),
                EditLoanHours=newNumber("SO_GIO_CHINH_SUA_PHIEU_MUON",24,1,168),
                DueSoonDays=newNumber("SO_NGAY_CANH_BAO_SAP_DEN_HAN",3,0,30),
                HeavyDamagePercent=newNumber("TY_LE_BOI_THUONG_HU_HONG_NANG",100,1,100),
                LostBookPercent=newNumber("TY_LE_BOI_THUONG_MAT_SACH",100,1,100)
            };
        }

        private static DateTime LayGioMayChu(SqlConnection cn, SqlTransaction tx)
        { using(var q=new SqlCommand("SELECT GETDATE()",cn,tx)) return Convert.ToDateTime(q.ExecuteScalar()); }

        // Same lock for create/edit/return/renew. Scope: ONE card, released by commit/rollback.
        // Khóa theo thẻ trong phạm vi giao dịch để các thao tác cùng thẻ xử lý tuần tự.
        private static void KhoaTheDocGia(SqlConnection cn, SqlTransaction tx, int cardId)
        {
            using(var q=new SqlCommand(@"DECLARE @result int;
EXEC @result=sys.sp_getapplock @Resource=@Resource,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=10000;
SELECT @result;",cn,tx))
            {
                q.Parameters.AddWithValue("@Resource","QLThuVien.Card."+cardId);
                if(Convert.ToInt32(q.ExecuteScalar())<0)
                    throw new InvalidOperationException("Thẻ đang được xử lý bởi nhân viên khác. Vui lòng thử lại.");
            }
        }
        private static int KhoaTheTheoPhieuMuon(SqlConnection cn, SqlTransaction tx, int loanId, bool detail = false)
        {
            int cardId;
            string sql=detail
                ? "SELECT pm.TheDocGiaId FROM dbo.ChiTietPhieuMuon ct WITH(READCOMMITTEDLOCK) JOIN dbo.PhieuMuon pm WITH(READCOMMITTEDLOCK) ON pm.Id=ct.PhieuMuonId WHERE ct.Id=@Id"
                : "SELECT TheDocGiaId FROM dbo.PhieuMuon WITH(READCOMMITTEDLOCK) WHERE Id=@Id";
            using(var q=new SqlCommand(sql,cn,tx))
            {q.Parameters.AddWithValue("@Id",loanId);var v=q.ExecuteScalar();if(v==null)throw new InvalidOperationException("Không tìm thấy phiếu mượn.");cardId=Convert.ToInt32(v);}
            KhoaTheDocGia(cn,tx,cardId);
            return cardId;
        }

        private static void EnsureNoOpenLoan(SqlConnection cn, SqlTransaction tx, int copyId)
        {
            using(var q=new SqlCommand(@"SELECT COUNT(*) FROM dbo.ChiTietPhieuMuon ct WITH(HOLDLOCK)
WHERE ct.BanSachId=@Id AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra tr WITH(HOLDLOCK) WHERE tr.ChiTietPhieuMuonId=ct.Id)",cn,tx))
            {q.Parameters.AddWithValue("@Id",copyId);if(Convert.ToInt32(q.ExecuteScalar())>0)throw new InvalidOperationException("Bản sách còn lượt mượn chưa trả. Vui lòng kiểm tra lại dữ liệu.");}
        }

        private DataTable Table(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (parameters != null && parameters.Length > 0) cmd.Parameters.AddRange(parameters);
                da.Fill(dt);
            }
            return dt;
        }

        public List<TongQuanLichSuMuonTra> LayLichSuMuonTra()
        {
            var list = new List<TongQuanLichSuMuonTra>();
            const string sql = @"SELECT pm.Id, pm.MaPhieuMuon, dg.MaDocGia, dg.HoTen, td.SoThe, pm.NgayMuon,
 COALESCE(MIN(CASE WHEN returned.Id IS NULL THEN ct.HanTra END),MAX(ct.HanTra)) HanTra, MAX(returned.NgayTra) NgayTra,
 COUNT(ct.Id) SoSach,
 SUM(CASE WHEN returned.Id IS NULL THEN 0 ELSE 1 END) SoSachDaTra,
 SUM(CASE WHEN returned.Id IS NULL AND ct.HanTra < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) SoSachQuaHan,
 MAX(ct.NgayGiaHanCuoi) NgayGiaHanCuoi
 FROM PhieuMuon pm JOIN TheDocGia td ON td.Id=pm.TheDocGiaId JOIN DocGia dg ON dg.Id=td.DocGiaId
 JOIN ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id
 OUTER APPLY (SELECT TOP (1) ctr.Id, pt.NgayTra
      FROM ChiTietPhieuTra ctr JOIN PhieuTra pt ON pt.Id=ctr.PhieuTraId
      WHERE ctr.ChiTietPhieuMuonId=ct.Id
      ORDER BY pt.NgayTra DESC,ctr.Id DESC) returned
 GROUP BY pm.Id,pm.MaPhieuMuon,dg.MaDocGia,dg.HoTen,td.SoThe,pm.NgayMuon
 ORDER BY pm.NgayMuon DESC,pm.Id DESC";
            using (var cn=KetNoiCSDLHelper.TaoKetNoi()) using (var cmd=new SqlCommand(sql,cn))
            {
                cn.Open();using(var rd=cmd.ExecuteReader()) while(rd.Read())
                {
                    int count=rd.GetInt32(8), returned=rd.GetInt32(9), overdue=rd.GetInt32(10);
                    list.Add(new TongQuanLichSuMuonTra {
                        PhieuMuonId=rd.GetInt32(0), MaPhieuMuon=rd.GetString(1), MaDocGia=rd.GetString(2),
                        HoTen=rd.GetString(3), SoThe=rd.GetString(4), NgayMuon=rd.GetDateTime(5),
                        HanTra=rd.GetDateTime(6), NgayTra=rd.IsDBNull(7)?(DateTime?)null:rd.GetDateTime(7),
                        SoSach=count, SoSachDaTra=returned,
                        LanGiaHanGanNhat=rd.IsDBNull(11)?(DateTime?)null:rd.GetDateTime(11),
                        TrangThai=returned==count?"Đã trả":overdue>0?"Quá hạn":returned>0?"Trả một phần":"Đang mượn"
                    });
                }
            }
            return list.OrderByDescending(x => x.SuKienGanNhat)
                .ThenByDescending(x => x.PhieuMuonId).ToList();
        }

        public List<DongLichSuMuonTra> LayChiTietLichSuMuonTra(int phieuMuonId)
        {
            var list=new List<DongLichSuMuonTra>();
            const string sql=@"SELECT ct.Id,bs.MaBanSach,ISNULL(bs.MaVach,N''),ds.TieuDe,ct.HanTra,returned.NgayTra,ct.SoLanGiaHan,
 returned.TinhTrangKhiTra,ISNULL(returned.GhiChu,N''),
 CASE WHEN returned.NgayTra IS NOT NULL AND CAST(returned.NgayTra AS DATE)>ct.HanTra
 THEN DATEDIFF(DAY,ct.HanTra,CAST(returned.NgayTra AS DATE))
 WHEN returned.NgayTra IS NULL AND CAST(GETDATE() AS DATE)>ct.HanTra
 THEN DATEDIFF(DAY,ct.HanTra,CAST(GETDATE() AS DATE)) ELSE 0 END SoNgayQuaHan,
 ISNULL((SELECT SUM(kp.SoTien) FROM KhoanPhat kp WHERE kp.ChiTietPhieuMuonId=ct.Id),0) TongPhat
 FROM ChiTietPhieuMuon ct JOIN BanSach bs ON bs.Id=ct.BanSachId JOIN DauSach ds ON ds.Id=bs.DauSachId
 OUTER APPLY (SELECT TOP (1) ctr.TinhTrangKhiTra, ctr.GhiChu, pt.NgayTra
      FROM ChiTietPhieuTra ctr JOIN PhieuTra pt ON pt.Id=ctr.PhieuTraId
      WHERE ctr.ChiTietPhieuMuonId=ct.Id
      ORDER BY pt.NgayTra DESC,ctr.Id DESC) returned
 WHERE ct.PhieuMuonId=@LoanId ORDER BY ct.Id";
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())using(var cmd=new SqlCommand(sql,cn))
            {
                cmd.Parameters.Add("@LoanId",SqlDbType.Int).Value=phieuMuonId;cn.Open();
                using(var rd=cmd.ExecuteReader())while(rd.Read())
                {
                    byte? condition=rd.IsDBNull(7)?(byte?)null:rd.GetByte(7);
                    string conditionText=!condition.HasValue?"Chưa trả":condition.Value==1?"Bình thường":condition.Value==2?"Hư hỏng nhẹ":condition.Value==3?"Hư hỏng nặng":condition.Value==4?"Mất":"Không xác định";
                    list.Add(new DongLichSuMuonTra{
                        ChiTietPhieuMuonId=rd.GetInt32(0),MaBanSach=rd.GetString(1),MaVach=rd.GetString(2),TieuDe=rd.GetString(3),
                        HanTra=rd.GetDateTime(4),NgayTra=rd.IsDBNull(5)?(DateTime?)null:rd.GetDateTime(5),
                        SoLanGiaHan=rd.GetInt32(6),TinhTrangTra=conditionText,GhiChu=rd.GetString(8),
                        SoNgayQuaHan=rd.GetInt32(9),TongPhat=rd.GetDecimal(10)
                    });
                }
            }
            return list;
        }

        public List<ThongTinMuonCuaDocGia> LayDocGiaMuonLookup()
        {
            var list = new List<ThongTinMuonCuaDocGia>();
            string sql = @"SELECT td.Id TheDocGiaId,dg.Id DocGiaId,td.SoThe,dg.MaDocGia,dg.HoTen,ISNULL(dg.SoDienThoai,N'') SoDienThoai,
 td.NgayHetHan,dg.TrangThai TrangThaiDocGia,td.TrangThai TrangThaiThe,
 (SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE pm.TheDocGiaId=td.Id AND tr.Id IS NULL) DangMuon,
 ISNULL((SELECT SUM(kp.SoTien) FROM KhoanPhat kp WHERE kp.DocGiaId=dg.Id AND kp.TrangThai=1),0) PhatChuaXuLy
 FROM TheDocGia td JOIN DocGia dg ON dg.Id=td.DocGiaId
 ORDER BY dg.HoTen,td.SoThe";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        list.Add(new ThongTinMuonCuaDocGia
                        {
                            TheDocGiaId = rd.GetInt32(0), DocGiaId = rd.GetInt32(1), SoThe = rd.GetString(2), MaDocGia = rd.GetString(3), HoTen = rd.GetString(4),
                            SoDienThoai = rd.GetString(5), NgayHetHan = rd.GetDateTime(6), TrangThaiDocGia = rd.GetByte(7), TrangThaiThe = rd.GetByte(8),
                            DangMuon = rd.GetInt32(9), PhatChuaXuLy = rd.GetDecimal(10)
                        });
                    }
                }
            }
            return list;
        }

        private static string LyDoKhongTheMuonTrongGiaoDich(SqlConnection cn, SqlTransaction tx, int banSachId)
        {
            const string sql = @"SELECT TOP 1 bs.MaBanSach,bs.TrangThai,bs.TinhTrang,ds.TrangThai,
 vt.Id,vt.TrangThai,vt.DaChuanHoa,vt.ChoMuonVe,
 CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon m WITH(HOLDLOCK) WHERE m.BanSachId=bs.Id
 AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WITH(HOLDLOCK) WHERE t.ChiTietPhieuMuonId=m.Id)) THEN 1 ELSE 0 END AS bit)
 FROM dbo.BanSach bs WITH(UPDLOCK,HOLDLOCK)
 JOIN dbo.DauSach ds WITH(HOLDLOCK) ON ds.Id=bs.DauSachId
 LEFT JOIN dbo.ViTriSach vt WITH(HOLDLOCK) ON vt.Id=bs.ViTriSachId
 WHERE bs.Id=@Id";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = banSachId;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return "Không tìm thấy bản sách có ID " + banSachId + ".";
                    bool hasLocation = !rd.IsDBNull(4);
                    var book = new BanSachTraCuu
                    {
                        MaBanSach = rd.GetString(0), TrangThai = (BanSachTrangThai)rd.GetByte(1),
                        TinhTrang = rd.IsDBNull(2) ? null : rd.GetString(2),
                        DauSachDangSuDung = rd.GetBoolean(3), CoViTri = hasLocation,
                        ViTriDangSuDung = hasLocation && !rd.IsDBNull(5) && rd.GetBoolean(5),
                        ViTriDaChuanHoa = hasLocation && !rd.IsDBNull(6) && rd.GetBoolean(6),
                        ChoMuonVe = hasLocation && !rd.IsDBNull(7) && rd.GetBoolean(7), CoLuotMuonChuaTra = rd.GetBoolean(8)
                    };
                    return book.LyDoKhongMuon;
                }
            }
        }

        public List<BanSachTraCuu> LayBanSachLookup()
        {
            var list = new List<BanSachTraCuu>();
            const string sql = @"SELECT bs.Id,bs.DauSachId,bs.MaBanSach,ISNULL(bs.MaVach,N''),ds.TieuDe,bs.TrangThai,
 CAST(CASE WHEN vt.Id IS NOT NULL AND vt.TrangThai=1 AND vt.DaChuanHoa=1 AND vt.ChoMuonVe=1 THEN 1 ELSE 0 END AS bit),bs.GiaNhap,vt.Id,ISNULL(vt.DaChuanHoa,0),vt.TangSo,vt.KhuVuc,vt.DayKe,vt.SoKe,vt.SoNgan,vt.TenViTri,vt.MaViTri,vt.Tang,vt.Ke,ds.ISBN,vt.TrangThai,bs.TinhTrang,CAST(ds.TrangThai AS bit),CAST(CASE WHEN EXISTS(
     SELECT 1 FROM dbo.ChiTietPhieuMuon m WHERE m.BanSachId=bs.Id
     AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WHERE t.ChiTietPhieuMuonId=m.Id)) THEN 1 ELSE 0 END AS bit)
 FROM BanSach bs JOIN DauSach ds ON ds.Id=bs.DauSachId JOIN ViTriSach vt ON vt.Id=bs.ViTriSachId
 WHERE ds.TrangThai=1 AND bs.TrangThai=@CoSan AND vt.ChoMuonVe=1 AND vt.TrangThai=1 AND vt.DaChuanHoa=1
 ORDER BY ds.TieuDe,bs.MaBanSach";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@CoSan", SqlDbType.TinyInt).Value = (byte)BanSachTrangThai.CoSan;
                cn.Open(); using (var rd = cmd.ExecuteReader()) while (rd.Read())
                {
                    list.Add(MapBookCopyLookup(rd));
                }
            }
            return list.Where(x => string.IsNullOrEmpty(x.LyDoKhongMuon)).ToList();
        }

        private static BanSachTraCuu MapBookCopyLookup(SqlDataReader rd)
        {
            bool hasLocation = !rd.IsDBNull(8);
            bool standard = hasLocation && Convert.ToBoolean(rd[9]);
            string location = ViTriSachDisplay.DinhDang(
                standard,
                rd.IsDBNull(10) ? (int?)null : Convert.ToInt32(rd[10]),
                rd.IsDBNull(11) ? null : Convert.ToString(rd[11]),
                rd.IsDBNull(12) ? (int?)null : Convert.ToInt32(rd[12]),
                rd.IsDBNull(13) ? (int?)null : Convert.ToInt32(rd[13]),
                rd.IsDBNull(14) ? (int?)null : Convert.ToInt32(rd[14]),
                rd.IsDBNull(15) ? null : Convert.ToString(rd[15]),
                rd.IsDBNull(16) ? null : Convert.ToString(rd[16]),
                rd.IsDBNull(17) ? null : Convert.ToString(rd[17]),
                rd.IsDBNull(18) ? null : Convert.ToString(rd[18]));
            return new BanSachTraCuu
            {
                BanSachId = rd.GetInt32(0), DauSachId = rd.GetInt32(1), MaBanSach = rd.GetString(2), MaVach = rd.GetString(3), TieuDe = rd.GetString(4),
                TrangThai = (BanSachTrangThai)rd.GetByte(5), ChoMuonVe = rd.GetBoolean(6),
                CoViTri = hasLocation, ViTriDangSuDung = hasLocation && !rd.IsDBNull(20) && Convert.ToBoolean(rd[20]), ViTriDaChuanHoa = standard, GiaNhap = rd.IsDBNull(7) ? (decimal?)null : rd.GetDecimal(7),
                ISBN = rd.IsDBNull(19) ? null : rd.GetString(19),
                TinhTrang = rd.IsDBNull(21)?null:rd.GetString(21),
                DauSachDangSuDung = !rd.IsDBNull(22) && rd.GetBoolean(22),
                CoLuotMuonChuaTra = !rd.IsDBNull(23) && rd.GetBoolean(23),
                ViTri = hasLocation ? location : "Chưa xếp vị trí"
            };
        }

        public BanSachTraCuu TimBanSachTheoMa(string ma)
        {
            ma=(ma??string.Empty).Trim();
            if(ma.Length==0)return null;
            const string sql=@"SELECT TOP 1 bs.Id,bs.DauSachId,bs.MaBanSach,ISNULL(bs.MaVach,N''),ds.TieuDe,bs.TrangThai,
 CAST(CASE WHEN vt.Id IS NOT NULL AND vt.TrangThai=1 AND vt.DaChuanHoa=1 AND vt.ChoMuonVe=1 THEN 1 ELSE 0 END AS bit),bs.GiaNhap,vt.Id,ISNULL(vt.DaChuanHoa,0),vt.TangSo,vt.KhuVuc,vt.DayKe,vt.SoKe,vt.SoNgan,vt.TenViTri,vt.MaViTri,vt.Tang,vt.Ke,ds.ISBN,vt.TrangThai,bs.TinhTrang,CAST(ds.TrangThai AS bit),CAST(CASE WHEN EXISTS(
     SELECT 1 FROM dbo.ChiTietPhieuMuon m WHERE m.BanSachId=bs.Id
     AND NOT EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra t WHERE t.ChiTietPhieuMuonId=m.Id)) THEN 1 ELSE 0 END AS bit)
 FROM BanSach bs JOIN DauSach ds ON ds.Id=bs.DauSachId LEFT JOIN ViTriSach vt ON vt.Id=bs.ViTriSachId
 WHERE (bs.MaVach=@Ma OR bs.MaBanSach=@Ma)
 ORDER BY CASE WHEN bs.MaVach=@Ma THEN 0 ELSE 1 END,bs.Id";
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())using(var cmd=new SqlCommand(sql,cn))
            {
                cmd.Parameters.Add("@Ma",SqlDbType.NVarChar,100).Value=ma;cn.Open();using(var rd=cmd.ExecuteReader())
                {
                    return rd.Read()?MapBookCopyLookup(rd):null;
                }
            }
        }

        public DataTable LaySachDangMuon(int soNgayCanhBao)
        {
            return Table(@"SELECT ct.Id ChiTietPhieuMuonId,pm.Id PhieuMuonId,pm.MaPhieuMuon,dg.Id DocGiaId,dg.MaDocGia,dg.HoTen,td.SoThe,
 bs.Id BanSachId,bs.MaBanSach,ISNULL(bs.MaVach,N'') MaVach,ds.TieuDe,pm.NgayMuon,ct.HanTra,ct.SoLanGiaHan,
 CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN DATEDIFF(DAY,ct.HanTra,CAST(GETDATE() AS DATE)) ELSE 0 END SoNgayTre,
 CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN N'Quá hạn' WHEN ct.HanTra<=DATEADD(DAY,@WarningDays,CAST(GETDATE() AS DATE)) THEN N'Sắp đến hạn' ELSE N'Còn hạn' END TrangThaiHan
 FROM PhieuMuon pm JOIN TheDocGia td ON td.Id=pm.TheDocGiaId JOIN DocGia dg ON dg.Id=td.DocGiaId
 JOIN ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id JOIN BanSach bs ON bs.Id=ct.BanSachId JOIN DauSach ds ON ds.Id=bs.DauSachId
 LEFT JOIN ChiTietPhieuTra ctr ON ctr.ChiTietPhieuMuonId=ct.Id WHERE ctr.Id IS NULL ORDER BY ct.HanTra,pm.NgayMuon DESC",new SqlParameter("@WarningDays",soNgayCanhBao));
        }


        // Danh sách Đang mượn tổng hợp đúng cấp phiếu, không phân trang theo bản sách.
        // Tách tập dòng trả DISTINCT trước khi đếm để không nhân bản do JOIN phiếu trả.
        public PagedDataTableResult LaySachDangMuonPage(string search,string dueFilter,int pageNumber,int pageSize,int soNgayCanhBao)
        {
            search=(search??string.Empty).Trim();dueFilter=(dueFilter??string.Empty).Trim();
            const string fromSql= @" FROM PhieuMuon pm
 JOIN TheDocGia td ON td.Id=pm.TheDocGiaId
 JOIN DocGia dg ON dg.Id=td.DocGiaId
 CROSS APPLY (
     SELECT COUNT(*) TongSoBan,
         SUM(CASE WHEN returned.ChiTietPhieuMuonId IS NULL THEN 1 ELSE 0 END) SoBanConMuon,
         MIN(CASE WHEN returned.ChiTietPhieuMuonId IS NULL THEN ct.HanTra END) HanTraGanNhat
     FROM ChiTietPhieuMuon ct
     LEFT JOIN (SELECT DISTINCT ChiTietPhieuMuonId FROM ChiTietPhieuTra) returned
         ON returned.ChiTietPhieuMuonId=ct.Id
     WHERE ct.PhieuMuonId=pm.Id
 ) summary
 WHERE summary.SoBanConMuon>0
 AND (@Q=N'' OR pm.MaPhieuMuon LIKE @Like ESCAPE N'~'
     OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR dg.HoTen LIKE @Like ESCAPE N'~'
     OR td.SoThe LIKE @Like ESCAPE N'~'
     OR EXISTS (SELECT 1 FROM ChiTietPhieuMuon line
         JOIN BanSach bs ON bs.Id=line.BanSachId
         JOIN DauSach ds ON ds.Id=bs.DauSachId
         WHERE line.PhieuMuonId=pm.Id
         AND (bs.MaBanSach LIKE @Like ESCAPE N'~'
             OR ISNULL(bs.MaVach,N'') LIKE @Like ESCAPE N'~'
             OR ds.TieuDe LIKE @Like ESCAPE N'~')))
 AND (@Due=N''
      OR (@Due=N'Còn hạn' AND summary.HanTraGanNhat>DATEADD(DAY,@WarningDays,CAST(GETDATE() AS DATE)))
      OR (@Due=N'Sắp đến hạn' AND summary.HanTraGanNhat>=CAST(GETDATE() AS DATE)
          AND summary.HanTraGanNhat<=DATEADD(DAY,@WarningDays,CAST(GETDATE() AS DATE)))
      OR (@Due=N'Quá hạn' AND summary.HanTraGanNhat<CAST(GETDATE() AS DATE)))";
            const string countSql="SELECT COUNT(*)"+fromSql;
            const string dataSql=@"SELECT pm.Id PhieuMuonId,pm.MaPhieuMuon,dg.Id DocGiaId,
 dg.MaDocGia,dg.HoTen,td.SoThe,pm.NgayMuon,ISNULL(pm.GhiChu,N'') GhiChu,
 summary.TongSoBan,summary.TongSoBan-summary.SoBanConMuon SoBanDaTra,
 summary.SoBanConMuon,CONCAT(summary.SoBanConMuon,N'/',summary.TongSoBan,N' cuốn') SoSachHienThi,
 summary.HanTraGanNhat HanTra,
 CASE WHEN summary.HanTraGanNhat<CAST(GETDATE() AS DATE) THEN N'Quá hạn'
      WHEN summary.HanTraGanNhat<=DATEADD(DAY,@WarningDays,CAST(GETDATE() AS DATE)) THEN N'Sắp đến hạn'
      ELSE N'Còn hạn' END TrangThaiHan"+fromSql+@"
 ORDER BY (SELECT MAX(activity.AtTime) FROM (VALUES
     (pm.NgayMuon),
     ((SELECT MAX(renew.NgayGiaHanCuoi) FROM ChiTietPhieuMuon renew WHERE renew.PhieuMuonId=pm.Id)),
     ((SELECT MAX(ret.NgayTra) FROM PhieuTra ret WHERE ret.PhieuMuonId=pm.Id))
 ) AS activity(AtTime)) DESC,pm.Id DESC
 OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,
                new SqlParameter("@Q",search),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(search)),
                new SqlParameter("@Due",dueFilter),new SqlParameter("@WarningDays",soNgayCanhBao));
        }

        public OperationResult MuonNhieuSach(int theDocGiaId, IList<int> banSachIds, string ghiChu, QuyDinhMuonTra policy, int? nguoiThucHienId)
        {
            if (banSachIds == null || banSachIds.Count == 0) return OperationResult.Fail("Chưa có bản sách nào để mượn.");
            if(banSachIds.Any(x=>x<=0)||banSachIds.Distinct().Count()!=banSachIds.Count)return OperationResult.Fail("Danh sách bản sách không hợp lệ hoặc bị trùng.");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open(); using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        KhoaTheDocGia(cn,tx,theDocGiaId);
                        DateTime now=LayGioMayChu(cn,tx);
                        policy=ReadPolicy(cn,tx);
                        int docGiaId; byte ttDocGia; byte ttThe; DateTime hetHan;
                        using (var q = new SqlCommand(@"SELECT td.DocGiaId,dg.TrangThai,td.TrangThai,td.NgayHetHan FROM TheDocGia td WITH(UPDLOCK,HOLDLOCK) JOIN DocGia dg WITH(HOLDLOCK) ON dg.Id=td.DocGiaId WHERE td.Id=@id", cn, tx))
                        { q.Parameters.AddWithValue("@id", theDocGiaId); using (var rd=q.ExecuteReader()){ if(!rd.Read()) throw new Exception("Không tìm thấy thẻ độc giả."); docGiaId=rd.GetInt32(0);ttDocGia=rd.GetByte(1);ttThe=rd.GetByte(2);hetHan=rd.GetDateTime(3);} }
                        if (ttDocGia != 1) throw new Exception("Độc giả đã ngừng hoạt động.");
                        if (ttThe != 1) throw new Exception("Thẻ thư viện đã bị khóa.");
                        if (hetHan.Date < now.Date) throw new Exception("Thẻ thư viện đã hết hạn.");
                        int maxSach = policy.MaxBooks;
                        int dangMuon;
                        using (var q = new SqlCommand(@"SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE pm.TheDocGiaId=@t AND tr.Id IS NULL", cn, tx))
                        { q.Parameters.AddWithValue("@t", theDocGiaId); dangMuon=Convert.ToInt32(q.ExecuteScalar()); }
                        if (dangMuon + banSachIds.Distinct().Count() > maxSach) throw new Exception("Vượt số sách mượn tối đa. Độc giả đang mượn " + dangMuon + "/" + maxSach + " cuốn.");
                        using (var q = new SqlCommand("SELECT COUNT(*) FROM KhoanPhat WHERE DocGiaId=@d AND TrangThai=1",cn,tx))
                        { q.Parameters.AddWithValue("@d", docGiaId); if(Convert.ToInt32(q.ExecuteScalar())>0) throw new Exception("Độc giả đang có khoản phạt chưa thanh toán."); }

                        int soNgay = policy.BorrowDays;
                        DateTime hanTra = now.Date.AddDays(soNgay);
                        string ma = "PM" + DateTime.Now.ToString("yyyyMMddHHmmssfff"); int pmId;
                        using (var cmd = new SqlCommand("INSERT INTO PhieuMuon(MaPhieuMuon,TheDocGiaId,NgayMuon,TrangThai,NguoiTaoId,GhiChu) OUTPUT INSERTED.Id VALUES(@m,@t,GETDATE(),1,@u,@g)",cn,tx))
                        { cmd.Parameters.AddWithValue("@m",ma);cmd.Parameters.AddWithValue("@t",theDocGiaId);cmd.Parameters.AddWithValue("@u",nguoiThucHienId.HasValue&&nguoiThucHienId.Value>0?(object)nguoiThucHienId.Value:DBNull.Value);cmd.Parameters.AddWithValue("@g",string.IsNullOrWhiteSpace(ghiChu)?(object)DBNull.Value:ghiChu.Trim());pmId=Convert.ToInt32(cmd.ExecuteScalar()); }

                        foreach (int banId in banSachIds.OrderBy(x=>x))
                        {
                            string reason = LyDoKhongTheMuonTrongGiaoDich(cn, tx, banId);
                            if (!string.IsNullOrEmpty(reason)) throw new InvalidOperationException(reason);
                            EnsureNoOpenLoan(cn, tx, banId);

                            using (var cmd = new SqlCommand("INSERT INTO ChiTietPhieuMuon(PhieuMuonId,BanSachId,HanTra) VALUES(@p,@b,@h); UPDATE BanSach SET TrangThai=@DangMuon WHERE Id=@b; INSERT INTO LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId) VALUES(@b,@CoSan,@DangMuon,N'Mượn sách',@gc,@u)",cn,tx))
                            {
                                cmd.Parameters.AddWithValue("@p",pmId);cmd.Parameters.AddWithValue("@b",banId);cmd.Parameters.AddWithValue("@h",hanTra);
                                cmd.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan);cmd.Parameters.AddWithValue("@DangMuon",(byte)BanSachTrangThai.DangMuon);
                                cmd.Parameters.AddWithValue("@gc","Phiếu mượn "+ma);cmd.Parameters.AddWithValue("@u",nguoiThucHienId.HasValue&&nguoiThucHienId.Value>0?(object)nguoiThucHienId.Value:DBNull.Value);cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return OperationResult.Ok("Lập phiếu mượn thành công. Mã phiếu: " + ma + " • " + banSachIds.Distinct().Count() + " cuốn • Hạn trả " + hanTra.ToString("dd/MM/yyyy") + ".");
                    }
                    catch(Exception ex){try{tx.Rollback();}catch{} return OperationResult.Fail(ex.Message);}
                }
            }
        }

        // Read-only UX preflight. Save rechecks under the existing Serializable transaction.
        public OperationResult KiemTraChinhSuaPhieuMuon(int phieuMuonId,int editHours)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                return KiemTraChinhSuaPhieuMuon(cn, null, phieuMuonId, false, editHours);
            }
        }

        private static OperationResult KiemTraChinhSuaPhieuMuon(SqlConnection cn, SqlTransaction tx, int phieuMuonId, bool lockRows, int editHours)
        {
            // NgayMuon is DATETIME2, populated by GETDATE() on INSERT. Use SQL Server time consistently.
            string sql = @"SELECT pm.TrangThai, pm.NgayMuon, SYSDATETIME() AS HienTai,
                CASE WHEN EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon ct
                    JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id
                    WHERE ct.PhieuMuonId=pm.Id) THEN 1 ELSE 0 END DaTra,
                CASE WHEN EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon ct
                    WHERE ct.PhieuMuonId=pm.Id AND (ct.SoLanGiaHan>0 OR ct.NgayGiaHanCuoi IS NOT NULL)) THEN 1 ELSE 0 END DaGiaHan,
                CASE WHEN EXISTS(SELECT 1 FROM dbo.KhoanPhat kp
                    WHERE kp.PhieuMuonId=pm.Id OR kp.ChiTietPhieuMuonId IN
                      (SELECT ct.Id FROM dbo.ChiTietPhieuMuon ct WHERE ct.PhieuMuonId=pm.Id)) THEN 1 ELSE 0 END CoPhat,
                CASE WHEN EXISTS(SELECT 1 FROM dbo.ChiTietPhieuMuon ct
                    WHERE ct.PhieuMuonId=pm.Id AND ct.HanTra<CAST(GETDATE() AS DATE)) THEN 1 ELSE 0 END QuaHan
                FROM dbo.PhieuMuon pm " + (lockRows ? "WITH(UPDLOCK,HOLDLOCK) " : "") + "WHERE pm.Id=@Id";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.AddWithValue("@Id", phieuMuonId);
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return OperationResult.Fail("Không tìm thấy phiếu mượn.");
                    var status = Convert.ToByte(rd[0]);
                    var created = rd.GetDateTime(1);
                    var now = rd.GetDateTime(2);
                    bool returned = Convert.ToInt32(rd[3]) != 0;
                    bool renewed = Convert.ToInt32(rd[4]) != 0;
                    bool fined = Convert.ToInt32(rd[5]) != 0;
                    bool overdue = Convert.ToInt32(rd[6]) != 0;
                    if (status != 1) return OperationResult.Fail("Chỉ phiếu mượn đang hoạt động mới được chỉnh sửa.");
                    if (created > now || (now - created) >= TimeSpan.FromHours(editHours))
                        return OperationResult.Fail("Phiếu mượn không thể chỉnh sửa vì đã vượt quá " + editHours + " giờ kể từ khi được lập hoặc thời điểm lập không hợp lệ.");
                    if (overdue) return OperationResult.Fail("Không thể chỉnh sửa phiếu đã quá hạn.");
                    if (returned) return OperationResult.Fail("Không thể chỉnh sửa phiếu đã phát sinh giao dịch trả sách.");
                    if (renewed) return OperationResult.Fail("Không thể chỉnh sửa phiếu đã phát sinh gia hạn.");
                    if (fined) return OperationResult.Fail("Không thể chỉnh sửa phiếu đã phát sinh khoản phạt.");
                }
            }
            return OperationResult.Ok("Phiếu còn trong thời hạn và đủ điều kiện chỉnh sửa.");
        }

        public PhieuMuonChinhSua LayPhieuMuonChinhSua(int phieuMuonId)
        {
            var snapshot=DauVetBanGhi.Read("PhieuMuon",phieuMuonId);
            const string headerSql = @"SELECT pm.Id,pm.MaPhieuMuon,pm.TheDocGiaId,dg.Id DocGiaId,dg.HoTen,td.SoThe,pm.NgayMuon,pm.TrangThai,pm.GhiChu
FROM dbo.PhieuMuon pm JOIN dbo.TheDocGia td ON td.Id=pm.TheDocGiaId JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId
WHERE pm.Id=@Id";
            var header=Table(headerSql,new SqlParameter("@Id",phieuMuonId));
            if(header.Rows.Count==0)return null;
            var r=header.Rows[0];
            var model=new PhieuMuonChinhSua{
                PhieuMuonId=Convert.ToInt32(r["Id"]),MaPhieuMuon=Convert.ToString(r["MaPhieuMuon"]),TheDocGiaId=Convert.ToInt32(r["TheDocGiaId"]),
                DocGiaId=Convert.ToInt32(r["DocGiaId"]),HoTen=Convert.ToString(r["HoTen"]),SoThe=Convert.ToString(r["SoThe"]),
                NgayMuon=Convert.ToDateTime(r["NgayMuon"]),TrangThai=Convert.ToByte(r["TrangThai"]),GhiChu=r["GhiChu"]==DBNull.Value?null:Convert.ToString(r["GhiChu"])
            };
            const string detailSql=@"SELECT ct.Id ChiTietPhieuMuonId,ct.BanSachId,bs.DauSachId,bs.MaBanSach,ISNULL(bs.MaVach,N'') MaVach,ds.TieuDe,ct.HanTra,
CASE WHEN EXISTS(SELECT 1 FROM dbo.ChiTietPhieuTra tr WHERE tr.ChiTietPhieuMuonId=ct.Id) THEN 1 ELSE 0 END DaTra,
CASE WHEN vt.Id IS NULL THEN N'Chưa xếp vị trí' WHEN ISNULL(vt.DaChuanHoa,0)=1 THEN N'Tầng '+CONVERT(nvarchar(10),vt.TangSo)+N' · '+vt.KhuVuc+N' · Dãy '+RIGHT(N'00'+CONVERT(nvarchar(3),vt.DayKe),2)+N' · Kệ '+RIGHT(N'00'+CONVERT(nvarchar(3),vt.SoKe),2)+N' · Ngăn '+RIGHT(N'00'+CONVERT(nvarchar(3),vt.SoNgan),2) ELSE N'Vị trí cũ: '+COALESCE(NULLIF(vt.TenViTri,N''),vt.MaViTri) END ViTri
FROM dbo.ChiTietPhieuMuon ct JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId LEFT JOIN dbo.ViTriSach vt ON vt.Id=bs.ViTriSachId
WHERE ct.PhieuMuonId=@Id ORDER BY ct.Id";
            var details=Table(detailSql,new SqlParameter("@Id",phieuMuonId));
            foreach(DataRow x in details.Rows)model.Items.Add(new DongChinhSuaPhieuMuon{
                ChiTietPhieuMuonId=Convert.ToInt32(x["ChiTietPhieuMuonId"]),BanSachId=Convert.ToInt32(x["BanSachId"]),DauSachId=Convert.ToInt32(x["DauSachId"]),
                MaBanSach=Convert.ToString(x["MaBanSach"]),MaVach=Convert.ToString(x["MaVach"]),TieuDe=Convert.ToString(x["TieuDe"]),ViTri=ViTriSachDisplay.ChuanHoaChuoiViTri(Convert.ToString(x["ViTri"])),
                HanTra=Convert.ToDateTime(x["HanTra"]),DaTra=Convert.ToInt32(x["DaTra"])==1,LaDongGoc=true});
            if(snapshot!=DauVetBanGhi.Read("PhieuMuon",phieuMuonId))throw new InvalidOperationException("Phiếu mượn đang được cập nhật. Vui lòng tải lại.");
            model.OriginalSnapshot=snapshot;
            return model;
        }

        public OperationResult CapNhatPhieuMuon(PhieuMuonChinhSua model,QuyDinhMuonTra policy,int? nguoiThucHienId)
        {
            if(model==null||model.PhieuMuonId<=0)return OperationResult.Fail("Phiếu mượn không hợp lệ.");
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))try{
                int lockedCard=KhoaTheTheoPhieuMuon(cn,tx,model.PhieuMuonId);
                DateTime now=LayGioMayChu(cn,tx);
                policy=ReadPolicy(cn,tx);
                int theId;byte phieuStatus;byte docStatus;byte cardStatus;DateTime cardExpiry;DateTime borrowedAt;
                using(var q=new SqlCommand(@"SELECT pm.TheDocGiaId,pm.TrangThai,dg.TrangThai,td.TrangThai,td.NgayHetHan,pm.NgayMuon
FROM dbo.PhieuMuon pm WITH(UPDLOCK,HOLDLOCK) JOIN dbo.TheDocGia td WITH(UPDLOCK,HOLDLOCK) ON td.Id=pm.TheDocGiaId JOIN dbo.DocGia dg WITH(HOLDLOCK) ON dg.Id=td.DocGiaId WHERE pm.Id=@Id",cn,tx))
                {q.Parameters.AddWithValue("@Id",model.PhieuMuonId);using(var rd=q.ExecuteReader()){if(!rd.Read())throw new InvalidOperationException("Không tìm thấy phiếu mượn.");theId=rd.GetInt32(0);phieuStatus=rd.GetByte(1);docStatus=rd.GetByte(2);cardStatus=rd.GetByte(3);cardExpiry=rd.GetDateTime(4);borrowedAt=rd.GetDateTime(5);}}
                DauVetBanGhi.Check(cn,tx,"PhieuMuon",model.PhieuMuonId,model.OriginalSnapshot);
                if(theId!=lockedCard)throw new InvalidOperationException("Phiếu mượn đã thay đổi. Vui lòng tải lại.");
                if(phieuStatus!=1)throw new InvalidOperationException("Chỉ phiếu mượn đang hoạt động mới được chỉnh sửa.");
                var safeToEdit = KiemTraChinhSuaPhieuMuon(cn, tx, model.PhieuMuonId, true, policy.EditLoanHours);
                if (!safeToEdit.Success) throw new InvalidOperationException(safeToEdit.Message);
                if (theId != model.TheDocGiaId) throw new InvalidOperationException("Không thể đổi độc giả/thẻ sở hữu phiếu.");


                var existing=new Dictionary<int,Tuple<int,bool,DateTime>>();
                using(var q=new SqlCommand(@"SELECT ct.Id,ct.BanSachId,CASE WHEN tr.Id IS NULL THEN 0 ELSE 1 END DaTra,ct.HanTra
FROM dbo.ChiTietPhieuMuon ct WITH(UPDLOCK,HOLDLOCK) LEFT JOIN dbo.ChiTietPhieuTra tr WITH(HOLDLOCK) ON tr.ChiTietPhieuMuonId=ct.Id WHERE ct.PhieuMuonId=@Id",cn,tx))
                {q.Parameters.AddWithValue("@Id",model.PhieuMuonId);using(var rd=q.ExecuteReader())while(rd.Read())existing[rd.GetInt32(0)]=Tuple.Create(rd.GetInt32(1),rd.GetInt32(2)==1,rd.GetDateTime(3));}

                if(model.Items==null||model.Items.Any(x=>x==null||x.BanSachId<=0))throw new InvalidOperationException("Chi tiết phiếu mượn không hợp lệ.");
                if(model.Items.Where(x=>x.ChiTietPhieuMuonId.HasValue).GroupBy(x=>x.ChiTietPhieuMuonId.Value).Any(x=>x.Count()>1))throw new InvalidOperationException("Mã chi tiết phiếu mượn bị trùng.");
                foreach(var line in model.Items)
                {
                    if(!line.ChiTietPhieuMuonId.HasValue)
                    {if(line.DaTra)throw new InvalidOperationException("Dòng mới không được đánh dấu đã trả.");continue;}
                    Tuple<int,bool,DateTime> original;
                    if(!existing.TryGetValue(line.ChiTietPhieuMuonId.Value,out original)||original.Item1!=line.BanSachId||original.Item2!=line.DaTra)
                        throw new InvalidOperationException("Chi tiết không thuộc phiếu hoặc dữ liệu đã thay đổi. Vui lòng tải lại.");
                    if(line.HanTra.Date!=original.Item3.Date)throw new InvalidOperationException("Không được sửa hạn trả của dòng cũ. Hãy dùng nghiệp vụ Gia hạn.");
                }
                var returnedIds=new HashSet<int>(existing.Where(x=>x.Value.Item2).Select(x=>x.Key));
                var desiredExisting=new HashSet<int>((model.Items??new List<DongChinhSuaPhieuMuon>()).Where(x=>x.ChiTietPhieuMuonId.HasValue).Select(x=>x.ChiTietPhieuMuonId.Value));
                if(returnedIds.Any(id=>!desiredExisting.Contains(id)))throw new InvalidOperationException("Các bản sách đã trả là lịch sử và không thể xóa khỏi phiếu.");
                var desiredOpen=(model.Items??new List<DongChinhSuaPhieuMuon>()).Where(x=>!x.DaTra).ToList();
                if(desiredOpen.Count==0)throw new InvalidOperationException("Phiếu đang hoạt động phải còn ít nhất một bản sách chưa trả. Hãy xử lý trả sách thay vì xóa toàn bộ dòng đang mượn.");
                if(desiredOpen.Select(x=>x.BanSachId).Distinct().Count()!=desiredOpen.Count)throw new InvalidOperationException("Danh sách phiếu có bản sách bị trùng.");

                int otherOpen;
                using(var q=new SqlCommand(@"SELECT COUNT(*) FROM dbo.ChiTietPhieuMuon ct JOIN dbo.PhieuMuon pm ON pm.Id=ct.PhieuMuonId LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE pm.TheDocGiaId=@The AND pm.Id<>@Phieu AND tr.Id IS NULL",cn,tx))
                {q.Parameters.AddWithValue("@The",theId);q.Parameters.AddWithValue("@Phieu",model.PhieuMuonId);otherOpen=Convert.ToInt32(q.ExecuteScalar());}
                if(otherOpen+desiredOpen.Count>policy.MaxBooks)throw new InvalidOperationException("Sau chỉnh sửa, độc giả sẽ vượt số sách mượn tối đa "+policy.MaxBooks+" cuốn.");

                var desiredExistingIds=new HashSet<int>(desiredOpen.Where(x=>x.ChiTietPhieuMuonId.HasValue).Select(x=>x.ChiTietPhieuMuonId.Value));
                foreach(var pair in existing.Where(x=>!x.Value.Item2 && !desiredExistingIds.Contains(x.Key)).ToList())
                {
                    int dep;
                    using(var q=new SqlCommand("SELECT (SELECT COUNT(*) FROM dbo.KhoanPhat WHERE ChiTietPhieuMuonId=@Ct)+(SELECT COUNT(*) FROM dbo.ChiTietPhieuTra WHERE ChiTietPhieuMuonId=@Ct)",cn,tx)){q.Parameters.AddWithValue("@Ct",pair.Key);dep=Convert.ToInt32(q.ExecuteScalar());}
                    if(dep>0)throw new InvalidOperationException("Không thể bỏ bản sách đã phát sinh lịch sử trả/phạt khỏi phiếu.");
                    using(var q=new SqlCommand("SELECT TrangThai FROM dbo.BanSach WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx))
                    {q.Parameters.AddWithValue("@Id",pair.Value.Item1);if(Convert.ToInt32(q.ExecuteScalar())!=(int)BanSachTrangThai.DangMuon)throw new InvalidOperationException("Trạng thái bản sách đã thay đổi. Vui lòng tải lại.");}
                    using(var cmd=new SqlCommand(@"DELETE dbo.ChiTietPhieuMuon WHERE Id=@Ct; UPDATE dbo.BanSach SET TrangThai=@CoSan WHERE Id=@Ban AND TrangThai=@DangMuon; INSERT dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId) VALUES(@Ban,@DangMuon,@CoSan,N'Chỉnh sửa phiếu mượn',N'Bỏ khỏi phiếu '+@Ma,@User)",cn,tx))
                    {cmd.Parameters.AddWithValue("@Ct",pair.Key);cmd.Parameters.AddWithValue("@Ban",pair.Value.Item1);cmd.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan);cmd.Parameters.AddWithValue("@DangMuon",(byte)BanSachTrangThai.DangMuon);cmd.Parameters.AddWithValue("@Ma",model.MaPhieuMuon??"");cmd.Parameters.AddWithValue("@User",nguoiThucHienId.HasValue?(object)nguoiThucHienId.Value:DBNull.Value);cmd.ExecuteNonQuery();}
                }

                bool hasNew=desiredOpen.Any(x=>!x.ChiTietPhieuMuonId.HasValue);
                if(hasNew && (docStatus!=1||cardStatus!=1||cardExpiry.Date<now.Date))throw new InvalidOperationException(docStatus!=1?"Độc giả đã ngừng hoạt động.":cardStatus!=1?"Thẻ thư viện đã bị khóa.":"Thẻ thư viện đã hết hạn.");
                if(hasNew)
                {
                    using(var q=new SqlCommand(@"SELECT COUNT(*) FROM dbo.KhoanPhat k WITH(HOLDLOCK) JOIN dbo.TheDocGia td ON td.DocGiaId=k.DocGiaId WHERE td.Id=@The AND k.TrangThai=1",cn,tx))
                    {q.Parameters.AddWithValue("@The",theId);if(Convert.ToInt32(q.ExecuteScalar())>0)throw new InvalidOperationException("Độc giả đang có khoản phạt chưa thanh toán.");}
                }
                foreach(var item in desiredOpen.Where(x=>!x.ChiTietPhieuMuonId.HasValue).OrderBy(x=>x.BanSachId))
                {
                    string reason = LyDoKhongTheMuonTrongGiaoDich(cn, tx, item.BanSachId);
                    if (!string.IsNullOrEmpty(reason)) throw new InvalidOperationException(reason);
                    EnsureNoOpenLoan(cn, tx, item.BanSachId);
                    DateTime due=borrowedAt.Date.AddDays(policy.BorrowDays);
                    // Recompute from the current library policy. Never accept an arbitrary GUI due date.
                    using(var cmd=new SqlCommand(@"INSERT dbo.ChiTietPhieuMuon(PhieuMuonId,BanSachId,HanTra) VALUES(@Phieu,@Ban,@Han); UPDATE dbo.BanSach SET TrangThai=@DangMuon WHERE Id=@Ban; INSERT dbo.LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId) VALUES(@Ban,@CoSan,@DangMuon,N'Chỉnh sửa phiếu mượn',N'Thêm vào phiếu '+@Ma,@User)",cn,tx))
                    {cmd.Parameters.AddWithValue("@Phieu",model.PhieuMuonId);cmd.Parameters.AddWithValue("@Ban",item.BanSachId);cmd.Parameters.AddWithValue("@Han",due);cmd.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan);cmd.Parameters.AddWithValue("@DangMuon",(byte)BanSachTrangThai.DangMuon);cmd.Parameters.AddWithValue("@Ma",model.MaPhieuMuon??"");cmd.Parameters.AddWithValue("@User",nguoiThucHienId.HasValue?(object)nguoiThucHienId.Value:DBNull.Value);cmd.ExecuteNonQuery();}
                }
                string note=string.IsNullOrWhiteSpace(model.GhiChu)?null:model.GhiChu.Trim();
                using(var cmd=new SqlCommand("UPDATE dbo.PhieuMuon SET GhiChu=@GhiChu WHERE Id=@Id",cn,tx)){cmd.Parameters.AddWithValue("@GhiChu",(object)note??DBNull.Value);cmd.Parameters.AddWithValue("@Id",model.PhieuMuonId);cmd.ExecuteNonQuery();}
                tx.Commit();return OperationResult.Ok("Đã cập nhật phiếu mượn "+model.MaPhieuMuon+".");
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }

        public List<DongTraSach> LaySachChuaTra(decimal muc)
        {
            var list=new List<DongTraSach>();
            string sql=@"SELECT pm.Id,ct.Id,bs.Id,dg.Id,pm.MaPhieuMuon,td.SoThe,dg.MaDocGia,dg.HoTen,bs.MaBanSach,ISNULL(bs.MaVach,N''),ds.TieuDe,pm.NgayMuon,ct.HanTra,
 CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN DATEDIFF(DAY,ct.HanTra,CAST(GETDATE() AS DATE)) ELSE 0 END SoNgayTre,
 bs.GiaNhap,CASE WHEN vt.Id IS NULL THEN N'Chưa xếp vị trí'
 WHEN ISNULL(vt.DaChuanHoa,0)=1 THEN vt.MaViTri+N' · Tầng '+CONVERT(NVARCHAR(10),vt.TangSo)+N' · '+vt.KhuVuc+N' · Dãy '+RIGHT(N'00'+CONVERT(NVARCHAR(10),vt.DayKe),2)+N' · Kệ '+RIGHT(N'00'+CONVERT(NVARCHAR(10),vt.SoKe),2)+N' · Ngăn '+RIGHT(N'00'+CONVERT(NVARCHAR(10),vt.SoNgan),2)
 ELSE N'Vị trí cũ: '+COALESCE(NULLIF(vt.TenViTri,N''),NULLIF(vt.MaViTri,N''),N'Chưa rõ')+COALESCE(N' · '+NULLIF(vt.Tang,N''),N'')+COALESCE(N' · '+NULLIF(vt.Ke,N''),N'') END ViTri,ct.SoLanGiaHan
 FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId JOIN BanSach bs ON bs.Id=ct.BanSachId JOIN DauSach ds ON ds.Id=bs.DauSachId
 JOIN TheDocGia td ON td.Id=pm.TheDocGiaId JOIN DocGia dg ON dg.Id=td.DocGiaId LEFT JOIN ViTriSach vt ON vt.Id=bs.ViTriSachId
 LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE tr.Id IS NULL ORDER BY dg.HoTen,pm.NgayMuon,ct.HanTra";
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())using(var cmd=new SqlCommand(sql,cn)){cn.Open();using(var rd=cmd.ExecuteReader())while(rd.Read()){
                int tre=rd.GetInt32(13);list.Add(new DongTraSach{PhieuMuonId=rd.GetInt32(0),ChiTietPhieuMuonId=rd.GetInt32(1),BanSachId=rd.GetInt32(2),DocGiaId=rd.GetInt32(3),MaPhieuMuon=rd.GetString(4),SoThe=rd.GetString(5),MaDocGia=rd.GetString(6),HoTen=rd.GetString(7),MaBanSach=rd.GetString(8),MaVach=rd.GetString(9),TieuDe=rd.GetString(10),NgayMuon=rd.GetDateTime(11),HanTra=rd.GetDateTime(12),SoNgayTre=tre,PhatQuaHanDuKien=tre*muc,GiaTriBanSach=rd.IsDBNull(14)?(decimal?)null:rd.GetDecimal(14),ViTriTruocKhiMuon=rd.IsDBNull(15)?string.Empty:ViTriSachDisplay.ChuanHoaChuoiViTri(rd.GetString(15)),SoLanGiaHan=rd.GetInt32(16),TinhTrangKhiTra=TinhTrangKhiTraSach.ChuaKiemTra,TrangThaiTra=0,TinhTrangTra="Chưa kiểm tra"});
            }}return list;
        }

        private static int TaoKhoanPhatTuDong(SqlConnection cn, SqlTransaction tx, int docGiaId, int phieuMuonId,
            int chiTietPhieuMuonId, int banSachId, int chiTietPhieuTraId, LoaiKhoanPhat loaiPhat,
            decimal soTien, string lyDo, decimal? giaTriBanSachSnapshot, int? soNgayQuaHan,
            decimal? mucPhatSnapshot, int? nguoiTaoId)
        {
            if (soTien <= 0) return 0;
            using (var check = new SqlCommand(@"SELECT TOP 1 Id FROM KhoanPhat WITH(UPDLOCK,HOLDLOCK)
WHERE ChiTietPhieuMuonId=@ct AND LoaiPhat=@loai", cn, tx))
            {
                check.Parameters.AddWithValue("@ct", chiTietPhieuMuonId);
                check.Parameters.AddWithValue("@loai", (byte)loaiPhat);
                if (check.ExecuteScalar() != null) return 0;
            }

            string ma = "KP" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + chiTietPhieuMuonId.ToString() + ((byte)loaiPhat).ToString();
            using (var cmd = new SqlCommand(@"INSERT INTO KhoanPhat
(MaKhoanPhat,DocGiaId,PhieuMuonId,ChiTietPhieuMuonId,BanSachId,ChiTietPhieuTraId,LoaiPhat,SoTien,LyDo,TrangThai,NgayTao,
 GiaTriBanSachSnapshot,SoNgayQuaHan,MucPhatSnapshot,NguonTuDong,NguoiTaoId)
VALUES(@m,@d,@p,@ct,@b,@ctr,@loai,@tien,@lydo,@tt,GETDATE(),@gia,@ngay,@muc,1,@u)", cn, tx))
            {
                cmd.Parameters.AddWithValue("@m", ma);
                cmd.Parameters.AddWithValue("@d", docGiaId);
                cmd.Parameters.AddWithValue("@p", phieuMuonId);
                cmd.Parameters.AddWithValue("@ct", chiTietPhieuMuonId);
                cmd.Parameters.AddWithValue("@b", banSachId);
                cmd.Parameters.AddWithValue("@ctr", chiTietPhieuTraId);
                cmd.Parameters.AddWithValue("@loai", (byte)loaiPhat);
                cmd.Parameters.AddWithValue("@tien", soTien);
                cmd.Parameters.AddWithValue("@lydo", lyDo);
                cmd.Parameters.AddWithValue("@tt", (byte)TrangThaiKhoanPhat.ChuaThanhToan);
                cmd.Parameters.AddWithValue("@gia", giaTriBanSachSnapshot.HasValue ? (object)giaTriBanSachSnapshot.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@ngay", soNgayQuaHan.HasValue ? (object)soNgayQuaHan.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@muc", mucPhatSnapshot.HasValue ? (object)mucPhatSnapshot.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@u", nguoiTaoId.HasValue && nguoiTaoId.Value > 0 ? (object)nguoiTaoId.Value : DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            return 1;
        }

        /// <summary>
        /// Ghi các bản đã chọn, trạng thái kho, lịch sử và khoản phạt trong cùng giao dịch.
        /// Phiếu mượn chỉ đóng khi không còn bản nào chưa trả.
        /// </summary>
        public OperationResult TraNhieuSach(YeuCauTraSach request, QuyDinhMuonTra policy, int? nguoiThucHienId)
        {
            if(request==null||request.Items==null||request.Items.Count==0)return OperationResult.Fail("Chưa chọn sách cần trả.");
            var items=request.Items.Where(x=>x!=null&&x.Chon).OrderBy(x=>x.ChiTietPhieuMuonId).ToList(); if(items.Count==0)return OperationResult.Fail("Chưa chọn sách cần trả.");
            if(items.Select(x=>x.ChiTietPhieuMuonId).Distinct().Count()!=items.Count)return OperationResult.Fail("Danh sách trả có bản sách bị trùng.");
            if(items.Any(x=>x.PhieuMuonId!=request.PhieuMuonId))return OperationResult.Fail("Một phiếu trả chỉ nhận các sách thuộc cùng một phiếu mượn.");
            if(policy==null || policy.DailyFine<0 || policy.LightDamageFine<0 || policy.HeavyDamagePercent<1 || policy.HeavyDamagePercent>100 || policy.LostBookPercent<1 || policy.LostBookPercent>100)return OperationResult.Fail("Quy định khoản phạt chưa hợp lệ.");

            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction())try{
                KhoaTheTheoPhieuMuon(cn,tx,request.PhieuMuonId);
                using(var q=new SqlCommand("SELECT Id FROM dbo.PhieuMuon WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx))
                {q.Parameters.AddWithValue("@Id",request.PhieuMuonId);if(q.ExecuteScalar()==null)throw new InvalidOperationException("Không tìm thấy phiếu mượn.");}
                DateTime returnAt=LayGioMayChu(cn,tx);
                policy=ReadPolicy(cn,tx);
                string maTra="PT"+DateTime.Now.ToString("yyyyMMddHHmmssfff"); int ptId;
                using(var cmd=new SqlCommand("INSERT INTO PhieuTra(MaPhieuTra,PhieuMuonId,NgayTra,NguoiNhanId,GhiChu) OUTPUT INSERTED.Id VALUES(@m,@p,@ReturnAt,@u,@g)",cn,tx))
                {cmd.Parameters.AddWithValue("@ReturnAt",returnAt);cmd.Parameters.AddWithValue("@m",maTra);cmd.Parameters.AddWithValue("@p",request.PhieuMuonId);cmd.Parameters.AddWithValue("@u",nguoiThucHienId.HasValue&&nguoiThucHienId.Value>0?(object)nguoiThucHienId.Value:DBNull.Value);cmd.Parameters.AddWithValue("@g",string.IsNullOrWhiteSpace(request.GhiChu)?(object)DBNull.Value:request.GhiChu.Trim());ptId=Convert.ToInt32(cmd.ExecuteScalar());}
                decimal tongPhat=0; int soKhoanPhat=0;

                foreach(var item in items){
                    int banId,docGiaId;DateTime hanTra;byte trangThaiCu;decimal? giaTriBanSach;
                    using(var q=new SqlCommand(@"SELECT bs.Id,td.DocGiaId,ct.HanTra,bs.TrangThai,bs.GiaNhap
FROM ChiTietPhieuMuon ct WITH(UPDLOCK,HOLDLOCK)
JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId
JOIN TheDocGia td ON td.Id=pm.TheDocGiaId
JOIN BanSach bs WITH(UPDLOCK,HOLDLOCK) ON bs.Id=ct.BanSachId
LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id
WHERE ct.Id=@ct AND pm.Id=@pm AND tr.Id IS NULL",cn,tx))
                    {q.Parameters.AddWithValue("@ct",item.ChiTietPhieuMuonId);q.Parameters.AddWithValue("@pm",request.PhieuMuonId);using(var rd=q.ExecuteReader()){if(!rd.Read())throw new Exception("Có sách đã được trả hoặc xử lý bởi thao tác khác. Vui lòng tải lại.");banId=rd.GetInt32(0);docGiaId=rd.GetInt32(1);hanTra=rd.GetDateTime(2);trangThaiCu=rd.GetByte(3);giaTriBanSach=rd.IsDBNull(4)?(decimal?)null:rd.GetDecimal(4);}}
                    if(trangThaiCu!=(byte)BanSachTrangThai.DangMuon)throw new Exception("Bản sách "+item.MaBanSach+" không còn ở trạng thái Đang mượn. Vui lòng tải lại.");
                    byte condition=(byte)item.TinhTrangKhiTra;if(condition<1||condition>4)throw new Exception("Vui lòng kiểm tra tình trạng của "+item.MaBanSach+" trước khi xác nhận trả.");
                    if(item.TinhTrangKhiTra!=TinhTrangKhiTraSach.BinhThuong&&string.IsNullOrWhiteSpace(item.GhiChu))throw new Exception("Vui lòng nhập ghi chú tình trạng cho "+item.MaBanSach+".");
                    if(!string.IsNullOrWhiteSpace(item.GhiChu) && item.GhiChu.Trim().Length>500)throw new Exception("Ghi chú tình trạng của "+item.MaBanSach+" không được vượt quá 500 ký tự.");
                    if((item.TinhTrangKhiTra==TinhTrangKhiTraSach.HuHongNang || item.TinhTrangKhiTra==TinhTrangKhiTraSach.Mat) && (!giaTriBanSach.HasValue || giaTriBanSach.Value<=0))
                        throw new Exception("Chưa có giá trị bản sách. Vui lòng cập nhật giá trước khi xử lý bồi thường.");

                    item.TrangThaiTra=condition==1?1:condition==4?3:2;
                    item.TinhTrangTra=condition==1?"Bình thường":condition==2?"Hư hỏng nhẹ":condition==3?"Hư hỏng nặng":"Mất";
                    int ctTraId;using(var cmd=new SqlCommand("INSERT INTO ChiTietPhieuTra(PhieuTraId,ChiTietPhieuMuonId,TrangThaiTra,TinhTrangKhiTra,TinhTrang,GhiChu) OUTPUT INSERTED.Id VALUES(@pt,@ct,@tt,@tkt,@tinh,@g)",cn,tx))
                    {cmd.Parameters.AddWithValue("@pt",ptId);cmd.Parameters.AddWithValue("@ct",item.ChiTietPhieuMuonId);cmd.Parameters.AddWithValue("@tt",item.TrangThaiTra);cmd.Parameters.AddWithValue("@tkt",condition);cmd.Parameters.AddWithValue("@tinh",item.TinhTrangTra);cmd.Parameters.AddWithValue("@g",string.IsNullOrWhiteSpace(item.GhiChu)?(object)DBNull.Value:item.GhiChu.Trim());ctTraId=Convert.ToInt32(cmd.ExecuteScalar());}

                    BanSachTrangThai trangThaiMoi=item.TinhTrangKhiTra==TinhTrangKhiTraSach.BinhThuong?BanSachTrangThai.CoSan:item.TinhTrangKhiTra==TinhTrangKhiTraSach.Mat?BanSachTrangThai.Mat:BanSachTrangThai.HuHong;
                    string historyNote=item.TinhTrangKhiTra==TinhTrangKhiTraSach.BinhThuong?"Trả sách - tình trạng bình thường.":item.TinhTrangTra+": "+item.GhiChu.Trim();
                    using(var cmd=new SqlCommand("UPDATE BanSach SET TrangThai=@tt,TinhTrang=@tinh WHERE Id=@id; INSERT INTO LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu,NguoiThucHienId) VALUES(@id,@cu,@tt,@loai,@gc,@u)",cn,tx))
                    {cmd.Parameters.AddWithValue("@tt",(byte)trangThaiMoi);cmd.Parameters.AddWithValue("@tinh",item.TinhTrangTra);cmd.Parameters.AddWithValue("@id",banId);cmd.Parameters.AddWithValue("@cu",trangThaiCu);cmd.Parameters.AddWithValue("@loai",item.TinhTrangKhiTra==TinhTrangKhiTraSach.Mat?"Báo mất khi mượn":"Trả sách");cmd.Parameters.AddWithValue("@gc",historyNote);cmd.Parameters.AddWithValue("@u",nguoiThucHienId.HasValue&&nguoiThucHienId.Value>0?(object)nguoiThucHienId.Value:DBNull.Value);cmd.ExecuteNonQuery();}

                    // Đếm số ngày theo ngày trả ghi trong phiếu, lấy một mốc giờ SQL Server cho cả giao dịch.
                    int tre=Math.Max(0,(returnAt.Date-hanTra.Date).Days);
                    if(tre>0 && policy.DailyFine>0){
                        decimal tien=tre*policy.DailyFine;
                        int created=TaoKhoanPhatTuDong(cn,tx,docGiaId,request.PhieuMuonId,item.ChiTietPhieuMuonId,banId,ctTraId,LoaiKhoanPhat.QuaHan,tien,
                            "Trả "+item.MaBanSach+" quá hạn "+tre+" ngày",giaTriBanSach,tre,policy.DailyFine,nguoiThucHienId);
                        if(created>0){tongPhat+=tien;soKhoanPhat+=created;}
                    }

                    if(item.TinhTrangKhiTra==TinhTrangKhiTraSach.HuHongNhe && policy.LightDamageFine>0){
                        decimal tien=policy.LightDamageFine;
                        int created=TaoKhoanPhatTuDong(cn,tx,docGiaId,request.PhieuMuonId,item.ChiTietPhieuMuonId,banId,ctTraId,LoaiKhoanPhat.HuHongNhe,tien,
                            "Hư hỏng nhẹ: "+item.GhiChu.Trim(),giaTriBanSach,null,policy.LightDamageFine,nguoiThucHienId);
                        if(created>0){tongPhat+=tien;soKhoanPhat+=created;}
                    }
                    else if(item.TinhTrangKhiTra==TinhTrangKhiTraSach.HuHongNang){
                        decimal tien=Math.Round(giaTriBanSach.Value*policy.HeavyDamagePercent/100m,2,MidpointRounding.AwayFromZero);
                        int created=TaoKhoanPhatTuDong(cn,tx,docGiaId,request.PhieuMuonId,item.ChiTietPhieuMuonId,banId,ctTraId,LoaiKhoanPhat.HuHongNang,tien,
                            "Hư hỏng nặng (bồi thường "+policy.HeavyDamagePercent+"%): "+item.GhiChu.Trim(),giaTriBanSach,null,null,nguoiThucHienId);
                        if(created>0){tongPhat+=tien;soKhoanPhat+=created;}
                    }
                    else if(item.TinhTrangKhiTra==TinhTrangKhiTraSach.Mat){
                        decimal tien=Math.Round(giaTriBanSach.Value*policy.LostBookPercent/100m,2,MidpointRounding.AwayFromZero);
                        int created=TaoKhoanPhatTuDong(cn,tx,docGiaId,request.PhieuMuonId,item.ChiTietPhieuMuonId,banId,ctTraId,LoaiKhoanPhat.MatSach,tien,
                            "Mất sách (bồi thường "+policy.LostBookPercent+"%): "+item.GhiChu.Trim(),giaTriBanSach,null,null,nguoiThucHienId);
                        if(created>0){tongPhat+=tien;soKhoanPhat+=created;}
                    }
                }
                using(var cmd=new SqlCommand(@"IF NOT EXISTS(SELECT 1 FROM ChiTietPhieuMuon ct LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE ct.PhieuMuonId=@p AND tr.Id IS NULL) UPDATE PhieuMuon SET TrangThai=2 WHERE Id=@p",cn,tx)){cmd.Parameters.AddWithValue("@p",request.PhieuMuonId);cmd.ExecuteNonQuery();}
                tx.Commit();return OperationResult.Ok("Trả "+items.Count+" cuốn thành công. Mã phiếu: "+maTra+(soKhoanPhat>0?" • Phát sinh "+soKhoanPhat+" khoản phạt: "+tongPhat.ToString("N0")+" đ.":"."));
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }

        public List<ThongTinGiaHan> LayDanhSachGiaHan()
        {
            var list=new List<ThongTinGiaHan>();
            string sql=@"SELECT ct.Id,dg.Id,pm.MaPhieuMuon,dg.MaDocGia,dg.HoTen,td.SoThe,bs.MaBanSach,ds.TieuDe,pm.NgayMuon,ct.HanTra,ct.SoLanGiaHan,dg.TrangThai,td.TrangThai,td.NgayHetHan
 FROM ChiTietPhieuMuon ct WITH(UPDLOCK,HOLDLOCK) JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId JOIN TheDocGia td ON td.Id=pm.TheDocGiaId JOIN DocGia dg ON dg.Id=td.DocGiaId JOIN BanSach bs ON bs.Id=ct.BanSachId JOIN DauSach ds ON ds.Id=bs.DauSachId LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE tr.Id IS NULL ORDER BY dg.HoTen,ct.HanTra";
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())using(var cmd=new SqlCommand(sql,cn)){cn.Open();using(var rd=cmd.ExecuteReader())while(rd.Read()){
                var x=new ThongTinGiaHan{ChiTietPhieuMuonId=rd.GetInt32(0),DocGiaId=rd.GetInt32(1),MaPhieuMuon=rd.GetString(2),MaDocGia=rd.GetString(3),HoTen=rd.GetString(4),SoThe=rd.GetString(5),MaBanSach=rd.GetString(6),TieuDe=rd.GetString(7),NgayMuon=rd.GetDateTime(8),HanTra=rd.GetDateTime(9),SoLanGiaHan=rd.GetInt32(10),TrangThaiDocGia=rd.GetByte(11),TrangThaiThe=rd.GetByte(12),HanThe=rd.GetDateTime(13)};
                list.Add(x);
            }}return list;
        }

        public OperationResult GiaHan(int chiTietId, QuyDinhMuonTra policy, DateTime? expectedDue = null, int? expectedRenewals = null)
        {

            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction())try{
                KhoaTheTheoPhieuMuon(cn,tx,chiTietId,true);
                DateTime now=LayGioMayChu(cn,tx);
                policy=ReadPolicy(cn,tx);
                int max=policy.MaxRenewals,days=policy.RenewalDays;
                int soLan;DateTime han;byte dgState,theState;DateTime theHan;
                using(var q=new SqlCommand(@"SELECT ct.SoLanGiaHan,ct.HanTra,dg.TrangThai,td.TrangThai,td.NgayHetHan,pm.TrangThai FROM ChiTietPhieuMuon ct WITH(UPDLOCK,HOLDLOCK) JOIN PhieuMuon pm WITH(UPDLOCK,HOLDLOCK) ON pm.Id=ct.PhieuMuonId JOIN TheDocGia td WITH(HOLDLOCK) ON td.Id=pm.TheDocGiaId JOIN DocGia dg WITH(HOLDLOCK) ON dg.Id=td.DocGiaId LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE ct.Id=@id AND tr.Id IS NULL",cn,tx)){q.Parameters.AddWithValue("@id",chiTietId);using(var rd=q.ExecuteReader()){if(!rd.Read())throw new Exception("Sách không còn ở trạng thái đang mượn.");soLan=rd.GetInt32(0);han=rd.GetDateTime(1);dgState=rd.GetByte(2);theState=rd.GetByte(3);theHan=rd.GetDateTime(4);if(rd.GetByte(5)!=1)throw new InvalidOperationException("Trạng thái phiếu mượn không cho phép gia hạn. Vui lòng kiểm tra lại phiếu.");}}
                if((expectedDue.HasValue&&expectedDue.Value.Date!=han.Date)||(expectedRenewals.HasValue&&expectedRenewals.Value!=soLan))
                    throw new InvalidOperationException("Lượt mượn đã được gia hạn hoặc thay đổi bởi thao tác khác. Vui lòng tải lại.");
                if(dgState!=1)throw new Exception("Độc giả đã ngừng hoạt động.");if(theState!=1)throw new Exception("Thẻ thư viện đã bị khóa.");if(theHan.Date<now.Date)throw new Exception("Thẻ thư viện đã hết hạn.");if(han.Date<now.Date)throw new Exception("Sách đã quá hạn nên không thể gia hạn.");if(soLan>=max)throw new Exception("Đã đạt số lần gia hạn tối đa: "+max+".");
                using(var cmd=new SqlCommand("UPDATE ChiTietPhieuMuon SET HanTra=DATEADD(DAY,@days,HanTra),SoLanGiaHan=SoLanGiaHan+1,NgayGiaHanCuoi=GETDATE() WHERE Id=@id",cn,tx)){cmd.Parameters.AddWithValue("@days",days);cmd.Parameters.AddWithValue("@id",chiTietId);cmd.ExecuteNonQuery();}tx.Commit();return OperationResult.Ok("Gia hạn thành công đến "+han.AddDays(days).ToString("dd/MM/yyyy")+".");
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }

        public DataTable LayKhoanPhat()
        {
            return Table(@"SELECT kp.Id,kp.MaKhoanPhat,dg.Id DocGiaId,dg.MaDocGia,dg.HoTen,ISNULL(td.SoThe,N'') SoThe,
 ISNULL(kp.LoaiPhat,0) LoaiPhat,CASE ISNULL(kp.LoaiPhat,0) WHEN 1 THEN N'Quá hạn' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất sách' ELSE ISNULL(kp.LoaiPhatLegacy,N'Dữ liệu cũ') END LoaiPhatText,
 kp.SoTien,kp.LyDo,kp.TrangThai,kp.NgayTao,kp.LaMienLegacy,kp.NguonTuDong,kp.GiaTriBanSachSnapshot,kp.SoNgayQuaHan,kp.MucPhatSnapshot,
 ISNULL(pm.MaPhieuMuon,N'') MaPhieuMuon,pm.NgayMuon,ctm.HanTra,pt.NgayTra,
 ISNULL(bs.MaBanSach,N'') MaBanSach,ISNULL(bs.MaVach,N'') MaVach,ISNULL(ds.TieuDe,N'') TieuDe,
 COALESCE(kp.GiaTriBanSachSnapshot,bs.GiaNhap) GiaTriBanSach,
 CASE WHEN bs.Id IS NOT NULL THEN ds.TieuDe+N' - '+bs.MaBanSach WHEN pm.Id IS NOT NULL THEN pm.MaPhieuMuon ELSE N'Dữ liệu khoản phạt cũ' END LienQuanDen,
 ctr.TinhTrangKhiTra,ctr.GhiChu GhiChuTinhTrang,
 tt.MaThanhToan,tt.NgayThanhToan,tt.PhuongThucThanhToan,tt.GhiChu GhiChuThanhToan,tt.NguoiThuId
 FROM KhoanPhat kp
 JOIN DocGia dg ON dg.Id=kp.DocGiaId
 LEFT JOIN PhieuMuon pm ON pm.Id=kp.PhieuMuonId
 LEFT JOIN TheDocGia td ON td.Id=pm.TheDocGiaId
 LEFT JOIN ChiTietPhieuTra ctr ON ctr.Id=kp.ChiTietPhieuTraId
 LEFT JOIN PhieuTra pt ON pt.Id=ctr.PhieuTraId
 LEFT JOIN ChiTietPhieuMuon ctm ON ctm.Id=COALESCE(kp.ChiTietPhieuMuonId,ctr.ChiTietPhieuMuonId)
 LEFT JOIN BanSach bs ON bs.Id=COALESCE(kp.BanSachId,ctm.BanSachId)
 LEFT JOIN DauSach ds ON ds.Id=bs.DauSachId
 LEFT JOIN ThanhToanPhat tt ON tt.KhoanPhatId=kp.Id
 ORDER BY kp.NgayTao DESC,kp.Id DESC");
        }


        public PagedDataTableResult LayKhoanPhatPage(string search,int status,int? loaiPhat,int pageNumber,int pageSize)
        {
            search=(search??string.Empty).Trim();
                        const string kpGroup=@"kp.MaKhoanPhat LIKE @Like ESCAPE N'~' OR dg.MaDocGia LIKE @Like ESCAPE N'~' OR REPLACE(REPLACE(dg.HoTen,N'đ',N'd'),N'Đ',N'D') COLLATE Latin1_General_100_CI_AI LIKE @LikeFold ESCAPE N'~' OR ISNULL(pm.MaPhieuMuon,N'') LIKE @Like ESCAPE N'~' OR ISNULL(bs.MaBanSach,N'') LIKE @Like ESCAPE N'~' OR REPLACE(REPLACE(ISNULL(ds.TieuDe,N''),N'đ',N'd'),N'Đ',N'D') COLLATE Latin1_General_100_CI_AI LIKE @LikeFold ESCAPE N'~'
 OR ISNULL(bs.MaVach,N'') LIKE @Like ESCAPE N'~'
 OR EXISTS (SELECT 1 FROM TheDocGia tdSearch WHERE tdSearch.DocGiaId=kp.DocGiaId AND tdSearch.SoThe LIKE @Like ESCAPE N'~')
 OR (CASE ISNULL(kp.LoaiPhat,0) WHEN 1 THEN N'Quá hạn' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất sách' ELSE ISNULL(kp.LoaiPhatLegacy,N'Dữ liệu cũ') END) LIKE @Like ESCAPE N'~'";
const string joinsFrom=@" FROM KhoanPhat kp
 JOIN DocGia dg ON dg.Id=kp.DocGiaId
 LEFT JOIN PhieuMuon pm ON pm.Id=kp.PhieuMuonId
 LEFT JOIN TheDocGia td ON td.Id=pm.TheDocGiaId
 LEFT JOIN ChiTietPhieuTra ctr ON ctr.Id=kp.ChiTietPhieuTraId
 LEFT JOIN PhieuTra pt ON pt.Id=ctr.PhieuTraId
 LEFT JOIN ChiTietPhieuMuon ctm ON ctm.Id=COALESCE(kp.ChiTietPhieuMuonId,ctr.ChiTietPhieuMuonId)
 LEFT JOIN BanSach bs ON bs.Id=COALESCE(kp.BanSachId,ctm.BanSachId)
 LEFT JOIN DauSach ds ON ds.Id=bs.DauSachId
 LEFT JOIN ThanhToanPhat tt ON tt.KhoanPhatId=kp.Id
";
            var tokens=search.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
            var prm=new List<SqlParameter>();
            var wh=new System.Text.StringBuilder(" WHERE ");
            if(tokens.Length==0) wh.Append("1=1");
            for(int ti=0;ti<tokens.Length;ti++)
            {
                if(ti>0) wh.Append(" AND ");
                string tg=tokens[ti].Replace('đ','d').Replace('Đ','D');
                wh.Append("("+kpGroup.Replace("@LikeFold","@LikeFold"+ti).Replace("@Like ","@Like"+ti+" ")+")");
                prm.Add(new SqlParameter("@Like"+ti,PhanTrangDAL.ContainsPattern(tokens[ti])));
                prm.Add(new SqlParameter("@LikeFold"+ti,PhanTrangDAL.ContainsPattern(tg)));
            }
            string cond=@"
 AND (@Status=0 OR (@Status=1 AND kp.TrangThai=1 AND kp.LaMienLegacy=0) OR (@Status=2 AND kp.TrangThai=2 AND kp.LaMienLegacy=0))
 AND (@Loai IS NULL OR kp.LoaiPhat=@Loai)";
            string joins=joinsFrom+wh+cond;

            string countSql="SELECT COUNT(*)"+joins;
            string dataSql=@"SELECT kp.Id,kp.MaKhoanPhat,dg.Id DocGiaId,dg.MaDocGia,dg.HoTen,ISNULL(td.SoThe,ISNULL((SELECT TOP(1) SoThe FROM TheDocGia tdCard WHERE tdCard.DocGiaId=kp.DocGiaId ORDER BY tdCard.Id DESC),N'')) SoThe,
 ISNULL(kp.LoaiPhat,0) LoaiPhat,CASE ISNULL(kp.LoaiPhat,0) WHEN 1 THEN N'Quá hạn' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất sách' ELSE ISNULL(kp.LoaiPhatLegacy,N'Dữ liệu cũ') END LoaiPhatText,
 kp.SoTien,kp.LyDo,kp.TrangThai,kp.NgayTao,kp.LaMienLegacy,kp.NguonTuDong,kp.GiaTriBanSachSnapshot,kp.SoNgayQuaHan,kp.MucPhatSnapshot,
 ISNULL(pm.MaPhieuMuon,N'') MaPhieuMuon,pm.NgayMuon,ctm.HanTra,pt.NgayTra,
 ISNULL(bs.MaBanSach,N'') MaBanSach,ISNULL(bs.MaVach,N'') MaVach,ISNULL(ds.TieuDe,N'') TieuDe,
 COALESCE(kp.GiaTriBanSachSnapshot,bs.GiaNhap) GiaTriBanSach,
 CASE WHEN bs.Id IS NOT NULL THEN ds.TieuDe+N' - '+bs.MaBanSach WHEN pm.Id IS NOT NULL THEN pm.MaPhieuMuon ELSE N'Dữ liệu khoản phạt cũ' END LienQuanDen,
 ctr.TinhTrangKhiTra,ctr.GhiChu GhiChuTinhTrang,tt.MaThanhToan,tt.NgayThanhToan,tt.PhuongThucThanhToan,tt.GhiChu GhiChuThanhToan,tt.NguoiThuId"+joins+@"
 ORDER BY kp.NgayTao DESC,kp.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            prm.Add(new SqlParameter("@Status",status));prm.Add(new SqlParameter("@Loai",(object)loaiPhat??DBNull.Value));
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,prm.ToArray());
        }

        public OperationResult ThanhToanPhat(int id,byte phuongThuc,string ghiChu,int? nguoiThuId)
        {
            if(phuongThuc!=1)return OperationResult.Fail("Hệ thống chỉ hỗ trợ thanh toán tiền mặt.");
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction())try{
                decimal tien;byte state;bool legacyWaived;
                using(var q=new SqlCommand("SELECT SoTien,TrangThai,LaMienLegacy FROM KhoanPhat WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id",cn,tx))
                {q.Parameters.AddWithValue("@id",id);using(var rd=q.ExecuteReader()){if(!rd.Read())throw new Exception("Không tìm thấy khoản phạt.");tien=rd.GetDecimal(0);state=rd.GetByte(1);legacyWaived=rd.GetBoolean(2);}}
                if(tien<=0)throw new InvalidOperationException("Số tiền khoản phạt không hợp lệ để thanh toán.");
                if(legacyWaived)throw new Exception("Khoản phạt này là dữ liệu miễn phạt cũ và không phải khoản phải thu.");
                if(state!=(byte)TrangThaiKhoanPhat.ChuaThanhToan)throw new Exception("Khoản phạt này đã thanh toán trước đó.");
                using(var exists=new SqlCommand("SELECT COUNT(*) FROM ThanhToanPhat WITH(UPDLOCK,HOLDLOCK) WHERE KhoanPhatId=@id",cn,tx))
                {exists.Parameters.AddWithValue("@id",id);if(Convert.ToInt32(exists.ExecuteScalar())>0)throw new Exception("Khoản phạt này đã có giao dịch thanh toán.");}
                string ma="TT"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
                using(var cmd=new SqlCommand("INSERT INTO ThanhToanPhat(KhoanPhatId,MaThanhToan,SoTien,PhuongThucThanhToan,NguoiThuId,GhiChu) VALUES(@k,@m,@s,@p,@u,@g); UPDATE KhoanPhat SET TrangThai=@done WHERE Id=@k",cn,tx))
                {cmd.Parameters.AddWithValue("@k",id);cmd.Parameters.AddWithValue("@m",ma);cmd.Parameters.AddWithValue("@s",tien);cmd.Parameters.AddWithValue("@p",phuongThuc);cmd.Parameters.AddWithValue("@u",nguoiThuId.HasValue&&nguoiThuId.Value>0?(object)nguoiThuId.Value:DBNull.Value);cmd.Parameters.AddWithValue("@g",string.IsNullOrWhiteSpace(ghiChu)?(object)DBNull.Value:ghiChu.Trim());cmd.Parameters.AddWithValue("@done",(byte)TrangThaiKhoanPhat.DaThanhToan);cmd.ExecuteNonQuery();}
                tx.Commit();return OperationResult.Ok("Thanh toán thành công: "+tien.ToString("N0")+" đ.");
            }catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}
        }
    }
}
