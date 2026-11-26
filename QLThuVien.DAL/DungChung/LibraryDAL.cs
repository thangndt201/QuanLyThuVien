using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.MuonTra;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.DAL.QuanTriHeThong;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.MuonTra;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.DungChung
{
    public class LibraryDAL
    {
        private DataTable Table(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                da.Fill(dt);
            }
            return dt;
        }

        public List<LookupItem> LayDocGiaHoatDong()
        {
            var list = new List<LookupItem>();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT Id,MaDocGia+' - '+HoTen FROM DocGia WHERE TrangThai=1 ORDER BY HoTen", cn))
            {
                cn.Open();
                using (var rd = cmd.ExecuteReader()) while (rd.Read()) list.Add(new LookupItem { Id = rd.GetInt32(0), Text = rd.GetString(1) });
            }
            return list;
        }

        public List<LookupItem> LayDauSachHoatDong()
        {
            var list = new List<LookupItem>();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT Id,TieuDe FROM DauSach WHERE TrangThai=1 ORDER BY TieuDe", cn))
            {
                cn.Open();
                using (var rd = cmd.ExecuteReader()) while (rd.Read()) list.Add(new LookupItem { Id = rd.GetInt32(0), Text = rd.GetString(1) });
            }
            return list;
        }

        public DataTable LaySachDangMuon()
        {
            return Table(@"SELECT TOP 200 ct.Id AS ChiTietPhieuMuonId,pm.MaPhieuMuon,dg.MaDocGia,dg.HoTen,td.SoThe,bs.MaBanSach,ds.TieuDe,pm.NgayMuon,ct.HanTra,ct.SoLanGiaHan
FROM PhieuMuon pm JOIN TheDocGia td ON td.Id=pm.TheDocGiaId JOIN DocGia dg ON dg.Id=td.DocGiaId
JOIN ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id JOIN BanSach bs ON bs.Id=ct.BanSachId JOIN DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN ChiTietPhieuTra ctr ON ctr.ChiTietPhieuMuonId=ct.Id WHERE ctr.Id IS NULL ORDER BY pm.NgayMuon DESC");
        }

        public OperationResult MuonSach(string soThe, string maBanSach, DateTime hanTra, string ghiChu)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        int theId; byte trangThaiThe; DateTime ngayHetHan; byte trangThaiDocGia;
                        using (var cmd = new SqlCommand(@"SELECT TOP 1 td.Id,td.TrangThai,td.NgayHetHan,dg.TrangThai FROM TheDocGia td JOIN DocGia dg ON dg.Id=td.DocGiaId WHERE td.SoThe=@SoThe", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@SoThe", soThe);
                            using (var rd=cmd.ExecuteReader())
                            {
                                if(!rd.Read()) throw new Exception("Không tìm thấy thẻ thư viện.");
                                theId=rd.GetInt32(0); trangThaiThe=rd.GetByte(1); ngayHetHan=rd.GetDateTime(2); trangThaiDocGia=rd.GetByte(3);
                            }
                        }
                        if(trangThaiDocGia!=1) throw new Exception("Độc giả đã ngừng hoạt động.");
                        if(trangThaiThe!=1) throw new Exception("Thẻ thư viện đã bị khóa.");
                        if(ngayHetHan.Date<DateTime.Today) throw new Exception("Thẻ thư viện đã hết hạn.");

                        int maxSach = QuyDinhDAL.LayInt("SO_SACH_MUON_TOI_DA", 5);
                        using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE pm.TheDocGiaId=@The AND tr.Id IS NULL", cn, tx))
                        { cmd.Parameters.AddWithValue("@The", theId); if(Convert.ToInt32(cmd.ExecuteScalar())>=maxSach) throw new Exception("Độc giả đã đạt số sách mượn tối đa: "+maxSach); }

                        using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM KhoanPhat kp JOIN TheDocGia td ON td.DocGiaId=kp.DocGiaId WHERE td.Id=@The AND kp.TrangThai=1", cn, tx))
                        { cmd.Parameters.AddWithValue("@The", theId); if(Convert.ToInt32(cmd.ExecuteScalar())>0) throw new Exception("Độc giả đang có khoản phạt chưa thanh toán."); }

                        int banId;
                        using (var cmd = new SqlCommand("SELECT TOP 1 b.Id FROM BanSach b WITH (UPDLOCK,HOLDLOCK) JOIN DauSach d WITH (HOLDLOCK) ON d.Id=b.DauSachId JOIN ViTriSach v WITH (HOLDLOCK) ON v.Id=b.ViTriSachId WHERE (b.MaVach=@Ma OR b.MaBanSach=@Ma) AND b.TrangThai=@CoSan AND d.TrangThai=1 AND v.TrangThai=1 AND v.DaChuanHoa=1 AND v.ChoMuonVe=1 ORDER BY CASE WHEN b.MaVach=@Ma THEN 0 ELSE 1 END", cn, tx))
                        { cmd.Parameters.AddWithValue("@Ma", maBanSach); cmd.Parameters.AddWithValue("@CoSan", (byte)BanSachTrangThai.CoSan); var x=cmd.ExecuteScalar(); if(x==null) throw new Exception("Bản sách không tồn tại hoặc hiện không sẵn sàng để mượn."); banId=Convert.ToInt32(x); }

                        string ma="PM"+DateTime.Now.ToString("yyyyMMddHHmmssfff"); int pmId;
                        using (var cmd = new SqlCommand("INSERT INTO PhieuMuon(MaPhieuMuon,TheDocGiaId,NgayMuon,TrangThai,GhiChu) OUTPUT INSERTED.Id VALUES(@Ma,@The,GETDATE(),1,@GhiChu)", cn, tx))
                        { cmd.Parameters.AddWithValue("@Ma",ma); cmd.Parameters.AddWithValue("@The",theId); cmd.Parameters.AddWithValue("@GhiChu",string.IsNullOrWhiteSpace(ghiChu)?(object)DBNull.Value:ghiChu); pmId=Convert.ToInt32(cmd.ExecuteScalar()); }
                        using (var cmd = new SqlCommand("INSERT INTO ChiTietPhieuMuon(PhieuMuonId,BanSachId,HanTra) VALUES(@PM,@Ban,@HanTra); UPDATE BanSach SET TrangThai=@DangMuon WHERE Id=@Ban; INSERT INTO LichSuTrangThaiBanSach(BanSachId,TrangThaiCu,TrangThaiMoi,LoaiThayDoi,GhiChu) VALUES(@Ban,@CoSan,@DangMuon,N'Mượn sách',@History)", cn, tx))
                        { cmd.Parameters.AddWithValue("@PM",pmId); cmd.Parameters.AddWithValue("@Ban",banId); cmd.Parameters.AddWithValue("@HanTra",hanTra.Date); cmd.Parameters.AddWithValue("@CoSan",(byte)BanSachTrangThai.CoSan); cmd.Parameters.AddWithValue("@DangMuon",(byte)BanSachTrangThai.DangMuon); cmd.Parameters.AddWithValue("@History","Phiếu mượn "+ma); cmd.ExecuteNonQuery(); }
                        tx.Commit(); return OperationResult.Ok("Lập phiếu mượn thành công: "+ma);
                    }
                    catch(Exception ex){ try{tx.Rollback();}catch{} return OperationResult.Fail(ex.Message); }
                }
            }
        }

        public DataTable LayDanhSachTraSach()
        {
            return Table(@"SELECT pm.MaPhieuMuon,bs.MaBanSach,ds.TieuDe,dg.MaDocGia,dg.HoTen,ct.HanTra,CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN DATEDIFF(DAY,ct.HanTra,CAST(GETDATE() AS DATE)) ELSE 0 END SoNgayTre
FROM ChiTietPhieuMuon ct JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId JOIN BanSach bs ON bs.Id=ct.BanSachId JOIN DauSach ds ON ds.Id=bs.DauSachId JOIN TheDocGia td ON td.Id=pm.TheDocGiaId JOIN DocGia dg ON dg.Id=td.DocGiaId LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE tr.Id IS NULL ORDER BY ct.HanTra");
        }

        public OperationResult TraSach(string maPhieuMuon, string maBanSach, byte tinhTrangKhiTra, string tinhTrang, string ghiChu)
        {
            decimal mucQuaHan=QuyDinhDAL.LayDecimal("TIEN_PHAT_QUA_HAN_MOI_NGAY",-1);
            decimal mucHuHongNhe=QuyDinhDAL.LayDecimal("MUC_PHAT_HU_HONG_NHE",-1);
            if(mucQuaHan<0 || mucHuHongNhe<0) return OperationResult.Fail("Quy định khoản phạt chưa được cấu hình hợp lệ.");

            var circulation=new MuonTraDAL();
            var pending=circulation.LaySachChuaTra(mucQuaHan);
            DongTraSach selected=null;
            string ma=(maBanSach??string.Empty).Trim();
            string phieu=(maPhieuMuon??string.Empty).Trim();
            foreach(var x in pending)
            {
                if(string.Equals(x.MaPhieuMuon,phieu,StringComparison.OrdinalIgnoreCase) &&
                   (string.Equals(x.MaVach,ma,StringComparison.OrdinalIgnoreCase) || string.Equals(x.MaBanSach,ma,StringComparison.OrdinalIgnoreCase)))
                { selected=x; break; }
            }
            if(selected==null) return OperationResult.Fail("Không tìm thấy lượt mượn chưa trả của bản sách này.");

            var condition=(TinhTrangKhiTraSach)tinhTrangKhiTra;
            if(condition<TinhTrangKhiTraSach.BinhThuong || condition>TinhTrangKhiTraSach.Mat) return OperationResult.Fail("Tình trạng khi trả không hợp lệ.");
            string note=(ghiChu??string.Empty).Trim();
            if(condition!=TinhTrangKhiTraSach.BinhThuong && note.Length==0) return OperationResult.Fail("Vui lòng nhập ghi chú tình trạng khi sách hư hỏng hoặc mất.");

            selected.Chon=true;
            selected.TinhTrangKhiTra=condition;
            selected.TrangThaiTra=condition==TinhTrangKhiTraSach.BinhThuong?1:condition==TinhTrangKhiTraSach.Mat?3:2;
            selected.TinhTrangTra=condition==TinhTrangKhiTraSach.BinhThuong?"Bình thường":condition==TinhTrangKhiTraSach.HuHongNhe?"Hư hỏng nhẹ":condition==TinhTrangKhiTraSach.HuHongNang?"Hư hỏng nặng":"Mất";
            selected.GhiChu=note;
            return circulation.TraNhieuSach(new YeuCauTraSach{PhieuMuonId=selected.PhieuMuonId,Items=new List<DongTraSach>{selected}},
                new QuyDinhMuonTra{DailyFine=mucQuaHan,LightDamageFine=mucHuHongNhe,
                    HeavyDamagePercent=QuyDinhDAL.LayIntMoi("TY_LE_BOI_THUONG_HU_HONG_NANG",100,1,100),
                    LostBookPercent=QuyDinhDAL.LayIntMoi("TY_LE_BOI_THUONG_MAT_SACH",100,1,100)},null);
        }

        public DataTable LayDanhSachGiaHan(){ return LaySachDangMuon(); }
        public OperationResult GiaHan(int chiTietPhieuMuonId, int soNgay)
        {
            int maxLan=QuyDinhDAL.LayInt("SO_LAN_GIA_HAN_TOI_DA",2);
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using(var tx=cn.BeginTransaction())
                {
                    try
                    {
                        int soLan; DateTime hanTra, hanThe; byte trangThaiDocGia, trangThaiThe;
                        using(var q=new SqlCommand(@"SELECT ct.SoLanGiaHan,ct.HanTra,dg.TrangThai,td.TrangThai,td.NgayHetHan
FROM ChiTietPhieuMuon ct WITH(UPDLOCK,HOLDLOCK)
JOIN PhieuMuon pm ON pm.Id=ct.PhieuMuonId
JOIN TheDocGia td ON td.Id=pm.TheDocGiaId
JOIN DocGia dg ON dg.Id=td.DocGiaId
LEFT JOIN ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id
WHERE ct.Id=@Id AND tr.Id IS NULL",cn,tx))
                        {
                            q.Parameters.AddWithValue("@Id",chiTietPhieuMuonId);
                            using(var rd=q.ExecuteReader())
                            {
                                if(!rd.Read()) throw new Exception("Sách không còn ở trạng thái đang mượn.");
                                soLan=rd.GetInt32(0); hanTra=rd.GetDateTime(1); trangThaiDocGia=rd.GetByte(2); trangThaiThe=rd.GetByte(3); hanThe=rd.GetDateTime(4);
                            }
                        }
                        if(trangThaiDocGia!=1) throw new Exception("Độc giả đã ngừng hoạt động.");
                        if(trangThaiThe!=1) throw new Exception("Thẻ thư viện đã bị khóa.");
                        if(hanThe.Date<DateTime.Today) throw new Exception("Thẻ thư viện đã hết hạn.");
                        if(hanTra.Date<DateTime.Today) throw new Exception("Sách đã quá hạn nên không thể gia hạn.");
                        if(soLan>=maxLan) throw new Exception("Đã đạt số lần gia hạn tối đa: "+maxLan+".");
                        using(var cmd=new SqlCommand("UPDATE ChiTietPhieuMuon SET HanTra=DATEADD(DAY,@Ngay,HanTra),SoLanGiaHan=SoLanGiaHan+1,NgayGiaHanCuoi=GETDATE() WHERE Id=@Id",cn,tx))
                        { cmd.Parameters.AddWithValue("@Ngay",soNgay);cmd.Parameters.AddWithValue("@Id",chiTietPhieuMuonId);cmd.ExecuteNonQuery(); }
                        tx.Commit();
                        return OperationResult.Ok("Gia hạn thành công.");
                    }
                    catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}
                }
            }
        }

        public DataTable LayTheDocGia(){return Table("SELECT td.Id,td.SoThe,dg.MaDocGia,dg.HoTen,td.NgayCap,td.NgayHetHan,td.TrangThai,td.GhiChu FROM TheDocGia td JOIN DocGia dg ON dg.Id=td.DocGiaId ORDER BY td.Id DESC");}
        public OperationResult CapThe(int docGiaId, DateTime ngayHetHan)
        {try{using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction()){int theId;using(var cmd=new SqlCommand("INSERT INTO TheDocGia(DocGiaId,SoThe,NgayCap,NgayHetHan,TrangThai) OUTPUT INSERTED.Id VALUES(@d,@s,CAST(GETDATE() AS DATE),@h,1)",cn,tx)){cmd.Parameters.AddWithValue("@d",docGiaId);cmd.Parameters.AddWithValue("@s","THE"+DateTime.Now.ToString("yyMMddHHmmss"));cmd.Parameters.AddWithValue("@h",ngayHetHan.Date);theId=Convert.ToInt32(cmd.ExecuteScalar());}using(var log=new SqlCommand("INSERT INTO LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanMoi,TrangThaiMoi,LyDo) VALUES(@id,1,@h,1,N'Cấp thẻ mới')",cn,tx)){log.Parameters.AddWithValue("@id",theId);log.Parameters.AddWithValue("@h",ngayHetHan.Date);log.ExecuteNonQuery();}tx.Commit();}}return OperationResult.Ok("Cấp thẻ thành công.");}catch(Exception ex){return OperationResult.Fail(ex.Message);}}
        public OperationResult GiaHanThe(int id)
        {
            try
            {
                using(var cn=KetNoiCSDLHelper.TaoKetNoi())
                {
                    cn.Open();
                    using(var tx=cn.BeginTransaction())
                    {
                        DateTime old; byte status;
                        using(var q=new SqlCommand("SELECT NgayHetHan,TrangThai FROM TheDocGia WHERE Id=@id",cn,tx))
                        {
                            q.Parameters.AddWithValue("@id",id);
                            using(var r=q.ExecuteReader()){if(!r.Read())throw new Exception("Không tìm thấy thẻ.");old=r.GetDateTime(0);status=r.GetByte(1);}
                        }
                        var neu=(old>DateTime.Today?old:DateTime.Today).AddMonths(QuyDinhDAL.LayInt("THOI_HAN_THE_THANG",12));
                        using(var cmd=new SqlCommand("UPDATE TheDocGia SET NgayHetHan=@n WHERE Id=@id; INSERT INTO LichSuTheDocGia(TheDocGiaId,HanhDong,NgayHetHanCu,NgayHetHanMoi,TrangThaiCu,TrangThaiMoi,LyDo) VALUES(@id,2,@c,@n,@tc,@tc,N'Gia hạn thẻ')",cn,tx))
                        {cmd.Parameters.AddWithValue("@id",id);cmd.Parameters.AddWithValue("@c",old);cmd.Parameters.AddWithValue("@n",neu);cmd.Parameters.AddWithValue("@tc",status);cmd.ExecuteNonQuery();}
                        tx.Commit();
                    }
                }
                return OperationResult.Ok("Gia hạn thẻ thành công.");
            }
            catch(Exception ex){return OperationResult.Fail(ex.Message);}
        }

        public DataTable LayPhieuNhap(){return Table("SELECT TOP 100 pn.MaPhieuNhap,pn.NgayNhap,COALESCE(ncc.TenNhaCungCap COLLATE DATABASE_DEFAULT, pn.NhaCungCap COLLATE DATABASE_DEFAULT) AS NhaCungCap,ds.TieuDe,ct.SoLuong,ct.DonGia,pn.TongTien FROM PhieuNhapSach pn LEFT JOIN NhaCungCap ncc ON ncc.Id=pn.NhaCungCapId JOIN ChiTietPhieuNhap ct ON ct.PhieuNhapSachId=pn.Id JOIN DauSach ds ON ds.Id=ct.DauSachId ORDER BY pn.Id DESC");}
        public OperationResult NhapSach(string ma,int dauSachId,int soLuong,decimal donGia,string nhaCungCap,string ghiChu)
        {using(var cn=KetNoiCSDLHelper.TaoKetNoi()){cn.Open();using(var tx=cn.BeginTransaction())try{int pn,ct;
                // Compatibility path: legacy entry point must also resolve an ACTIVE supplier FK.
                int supplierId;
                using(var lookup=new SqlCommand(@"SELECT TOP 1 Id FROM dbo.NhaCungCap WITH(UPDLOCK,HOLDLOCK)
WHERE TrangThai=1 AND TenNhaCungCap=@Name COLLATE Latin1_General_100_CI_AS",cn,tx))
                {lookup.Parameters.AddWithValue("@Name",(nhaCungCap??"").Trim());
                    var match=lookup.ExecuteScalar();
                    if(match==null)throw new InvalidOperationException("Vui lòng chọn nhà cung cấp hợp lệ trong Danh mục.");
                    supplierId=Convert.ToInt32(match);}
                DateTime ngayNhapVietNam;
                using(var cmd=new SqlCommand(@"DECLARE @TaoUtc DATETIME2(7)=SYSUTCDATETIME();
INSERT INTO PhieuNhapSach(MaPhieuNhap,NgayNhap,ThoiDiemTao,HanChinhSuaDen,NhaCungCapId,NhaCungCap,TongTien,GhiChu)
OUTPUT INSERTED.Id,INSERTED.NgayNhap
VALUES(@m,CONVERT(date,DATEADD(HOUR,7,@TaoUtc)),@TaoUtc,DATEADD(HOUR,@SoGio,@TaoUtc),@supplierId,@n,@t,@g)",cn,tx))
                {
                    cmd.Parameters.AddWithValue("@SoGio",QuanLySachDAL.LaySoGioSuaPhieuNhap(cn,tx));
                    cmd.Parameters.AddWithValue("@m",ma);cmd.Parameters.AddWithValue("@supplierId",supplierId);
                    cmd.Parameters.AddWithValue("@n",nhaCungCap.Trim());cmd.Parameters.AddWithValue("@t",soLuong*donGia);
                    cmd.Parameters.AddWithValue("@g",string.IsNullOrWhiteSpace(ghiChu)?(object)DBNull.Value:ghiChu);
                    using(var rd=cmd.ExecuteReader()){rd.Read();pn=rd.GetInt32(0);ngayNhapVietNam=rd.GetDateTime(1);}
                }using(var cmd=new SqlCommand("INSERT INTO ChiTietPhieuNhap(PhieuNhapSachId,DauSachId,SoLuong,DonGia) OUTPUT INSERTED.Id VALUES(@p,@d,@s,@g)",cn,tx)){cmd.Parameters.AddWithValue("@p",pn);cmd.Parameters.AddWithValue("@d",dauSachId);cmd.Parameters.AddWithValue("@s",soLuong);cmd.Parameters.AddWithValue("@g",donGia);ct=Convert.ToInt32(cmd.ExecuteScalar());}for(int i=1;i<=soLuong;i++){string maBs="BS"+DateTime.Now.ToString("yyMMddHHmmss")+i.ToString("000");using(var cmd=new SqlCommand("INSERT INTO BanSach(DauSachId,ChiTietPhieuNhapId,MaBanSach,TrangThai,NgayNhap,GiaNhap) VALUES(@d,@ct,@m,1,@Ngay,@g)",cn,tx)){cmd.Parameters.AddWithValue("@d",dauSachId);cmd.Parameters.AddWithValue("@ct",ct);cmd.Parameters.AddWithValue("@m",maBs);cmd.Parameters.AddWithValue("@Ngay",ngayNhapVietNam);cmd.Parameters.AddWithValue("@g",donGia);cmd.ExecuteNonQuery();}}tx.Commit();return OperationResult.Ok("Nhập sách thành công.");}catch(Exception ex){try{tx.Rollback();}catch{}return OperationResult.Fail(ex.Message);}}}

        public DataTable LayKhoanPhat(){return Table(@"SELECT kp.Id,kp.MaKhoanPhat,dg.MaDocGia,dg.HoTen,ISNULL(kp.LoaiPhat,0) LoaiPhat,kp.SoTien,kp.LyDo,kp.TrangThai,kp.NgayTao,kp.LaMienLegacy,
ISNULL(bs.MaBanSach,N'') MaBanSach,ISNULL(ds.TieuDe,N'') TieuDe,tt.MaThanhToan,tt.NgayThanhToan
FROM KhoanPhat kp JOIN DocGia dg ON dg.Id=kp.DocGiaId
LEFT JOIN ChiTietPhieuTra ctr ON ctr.Id=kp.ChiTietPhieuTraId
LEFT JOIN ChiTietPhieuMuon ctm ON ctm.Id=COALESCE(kp.ChiTietPhieuMuonId,ctr.ChiTietPhieuMuonId)
LEFT JOIN BanSach bs ON bs.Id=COALESCE(kp.BanSachId,ctm.BanSachId) LEFT JOIN DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN ThanhToanPhat tt ON tt.KhoanPhatId=kp.Id ORDER BY kp.Id DESC");}

        public string TaoNguCanhSachCongKhai(string tuKhoa, bool chiDocTaiCho, bool chiMuonVe, bool chiCoSan)
        {
            var stop = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ở", "đâu", "tôi", "mình", "tìm", "sách", "nằm", "kệ", "nào", "cho", "hỏi",
                "có", "thể", "muốn", "mượn", "thì", "được", "không", "vị", "trí", "còn", "về",
                "đang", "sẵn", "chỉ", "đọc", "tại", "chỗ", "thư", "viện", "là", "gì"
            };
            var terms = System.Text.RegularExpressions.Regex.Split(tuKhoa ?? "", @"[\s?,!;:""()]+")
                .Select(x => x.Trim('.')).Where(x => x.Length > 1 && !stop.Contains(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList();
            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@OnSite", chiDocTaiCho), new SqlParameter("@TakeHome", chiMuonVe),
                new SqlParameter("@Available", chiCoSan)
            };
            var filters = new List<string>();
            for (int i = 0; i < terms.Count; i++)
            {
                string name = "@Term" + i;
                parameters.Add(new SqlParameter(name, PhanTrangDAL.ContainsPattern(terms[i])));
                filters.Add("(ds.TieuDe LIKE " + name + " ESCAPE N'~' OR ds.ISBN LIKE " + name + " ESCAPE N'~'"
                    + " OR ISNULL(ds.MoTa,N'') LIKE " + name + " ESCAPE N'~'"
                    + " OR EXISTS(SELECT 1 FROM DauSach_TacGia x JOIN TacGia tg ON tg.Id=x.TacGiaId WHERE x.DauSachId=ds.Id AND tg.TenTacGia LIKE " + name + " ESCAPE N'~')"
                    + " OR EXISTS(SELECT 1 FROM DauSach_TheLoai x JOIN TheLoai tl ON tl.Id=x.TheLoaiId WHERE x.DauSachId=ds.Id AND tl.TenTheLoai LIKE " + name + " ESCAPE N'~')"
                    + " OR EXISTS(SELECT 1 FROM DauSach_TuKhoa x JOIN TuKhoa tk ON tk.Id=x.TuKhoaId WHERE x.DauSachId=ds.Id AND tk.TenTuKhoa LIKE " + name + " ESCAPE N'~'))");
            }
            string filter = filters.Count == 0 ? "" : " AND (" + string.Join(" OR ", filters) + ")";
            const string viTriCongKhai = "bs.TrangThai=1 AND vt.TrangThai=1 AND vt.DaChuanHoa=1 AND vt.KhuVuc<>N'XULY'";
            var books = Table(@"SELECT TOP 12 ds.Id,ds.TieuDe,ds.NamXuatBan,ISNULL(nxb.TenNhaXuatBan,N'') NhaXuatBan,
 ISNULL(STUFF((SELECT N', '+tg.TenTacGia FROM DauSach_TacGia x JOIN TacGia tg ON tg.Id=x.TacGiaId
   WHERE x.DauSachId=ds.Id ORDER BY tg.TenTacGia FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,N''),N'') TacGia,
 ISNULL(stock.MuonVe,0) MuonVe,ISNULL(stock.TaiCho,0) TaiCho
 FROM DauSach ds LEFT JOIN NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId
 OUTER APPLY (SELECT SUM(CASE WHEN vt.ChoMuonVe=1 THEN 1 ELSE 0 END) MuonVe,
   SUM(CASE WHEN vt.ChoMuonVe=0 THEN 1 ELSE 0 END) TaiCho
   FROM BanSach bs JOIN ViTriSach vt ON vt.Id=bs.ViTriSachId
   WHERE bs.DauSachId=ds.Id AND " + viTriCongKhai + @") stock
 WHERE ds.TrangThai=1 AND (@OnSite=0 OR stock.TaiCho>0) AND (@TakeHome=0 OR stock.MuonVe>0)
   AND (@Available=0 OR stock.MuonVe+stock.TaiCho>0)" + filter + @"
 ORDER BY ISNULL(stock.MuonVe,0)+ISNULL(stock.TaiCho,0) DESC,ds.TieuDe,ds.Id", parameters.ToArray());
            if (books.Rows.Count == 0) return string.Empty;

            var locationParameters = books.Rows.Cast<DataRow>()
                .Select((book, i) => new SqlParameter("@Book" + i, book["Id"])).ToArray();
            string bookIds = string.Join(",", locationParameters.Select(p => p.ParameterName));
            locationParameters = locationParameters.Concat(new[]
            {
                new SqlParameter("@OnSite", chiDocTaiCho), new SqlParameter("@TakeHome", chiMuonVe)
            }).ToArray();
            var locations = Table(@"WITH ViTriTheoSach AS
(
 SELECT bs.DauSachId,vt.KhuVuc,vt.TangSo,vt.DayKe,vt.SoKe,vt.SoNgan,vt.ChoMuonVe,COUNT(*) AS SoLuong,
        ROW_NUMBER() OVER(PARTITION BY bs.DauSachId ORDER BY vt.TangSo,vt.KhuVuc,vt.DayKe,vt.SoKe,vt.SoNgan,vt.Id) AS ThuTu
 FROM BanSach bs JOIN ViTriSach vt ON vt.Id=bs.ViTriSachId
 WHERE bs.DauSachId IN (" + bookIds + ") AND " + viTriCongKhai + @"
   AND (@OnSite=0 OR vt.ChoMuonVe=0) AND (@TakeHome=0 OR vt.ChoMuonVe=1)
 GROUP BY bs.DauSachId,vt.Id,vt.KhuVuc,vt.TangSo,vt.DayKe,vt.SoKe,vt.SoNgan,vt.ChoMuonVe
)
SELECT DauSachId,KhuVuc,TangSo,DayKe,SoKe,SoNgan,ChoMuonVe,SoLuong
FROM ViTriTheoSach WHERE ThuTu<=4 ORDER BY DauSachId,ThuTu", locationParameters)
                .Rows.Cast<DataRow>().ToLookup(row => Convert.ToInt32(row["DauSachId"]));
            var result = new System.Text.StringBuilder();
            foreach (DataRow book in books.Rows)
            {
                result.AppendLine($"- {book["TieuDe"]} | Tác giả: {book["TacGia"]} | NXB: {book["NhaXuatBan"]} ({book["NamXuatBan"]})"
                    + $" | Bản có thể mượn về: {book["MuonVe"]} | Bản chỉ đọc tại chỗ: {book["TaiCho"]}");
                foreach (DataRow row in locations[Convert.ToInt32(book["Id"])])
                {
                    var viTri = ViTriSachDisplay.DinhDang(true, NullableInt(row, "TangSo"), Convert.ToString(row["KhuVuc"]),
                        NullableInt(row, "DayKe"), NullableInt(row, "SoKe"), NullableInt(row, "SoNgan"), null, null, null, null);
                    result.AppendLine($"  - {viTri} | {row["SoLuong"]} bản "
                        + (Convert.ToBoolean(row["ChoMuonVe"]) ? "có thể mượn về" : "chỉ đọc tại chỗ"));
                }
            }
            return result.ToString().TrimEnd();
        }

        public DataTable LayChiTietSachCongKhai(int dauSachId)
        {
            return Table(@"SELECT TOP 1 ds.Id,ds.TieuDe,ds.ISBN,ds.NamXuatBan,ds.NgonNgu,ds.SoTrang,ds.AnhBia,ISNULL(ds.MoTa,N'') AS MoTa,
ISNULL(nxb.TenNhaXuatBan,N'') AS NhaXuatBan,
ISNULL((SELECT STUFF((SELECT N', '+tg.TenTacGia FROM dbo.DauSach_TacGia x JOIN dbo.TacGia tg ON tg.Id=x.TacGiaId WHERE x.DauSachId=ds.Id ORDER BY tg.TenTacGia FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TacGia,
ISNULL((SELECT STUFF((SELECT N', '+tl.TenTheLoai FROM dbo.DauSach_TheLoai x JOIN dbo.TheLoai tl ON tl.Id=x.TheLoaiId WHERE x.DauSachId=ds.Id ORDER BY tl.TenTheLoai FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TheLoai,
ISNULL((SELECT STUFF((SELECT N', '+tk.TenTuKhoa FROM dbo.DauSach_TuKhoa x JOIN dbo.TuKhoa tk ON tk.Id=x.TuKhoaId WHERE x.DauSachId=ds.Id ORDER BY tk.TenTuKhoa FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TuKhoa,
(SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id AND bs.TrangThai=1) AS SoBanSanSang
FROM dbo.DauSach ds LEFT JOIN dbo.NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId
WHERE ds.Id=@Id AND ds.TrangThai=1;", new SqlParameter("@Id",dauSachId));
        }

        public DataTable LayViTriSachCongKhai(int dauSachId)
        {
            var source=Table(@"SELECT vt.MaViTri,vt.KhuVuc,vt.TangSo,vt.DayKe,vt.SoKe,vt.SoNgan,vt.DaChuanHoa,vt.TenViTri,vt.Tang AS TangLegacy,vt.Ke AS KeLegacy,COUNT(*) AS SoLuong
FROM dbo.BanSach bs JOIN dbo.ViTriSach vt ON vt.Id=bs.ViTriSachId
WHERE bs.DauSachId=@Id AND bs.TrangThai=1
GROUP BY vt.Id,vt.MaViTri,vt.KhuVuc,vt.TangSo,vt.DayKe,vt.SoKe,vt.SoNgan,vt.DaChuanHoa,vt.TenViTri,vt.Tang,vt.Ke
ORDER BY vt.TangSo,vt.KhuVuc,vt.DayKe,vt.SoKe,vt.SoNgan,vt.MaViTri;", new SqlParameter("@Id",dauSachId));
            var result=new DataTable();result.Columns.Add("ViTri",typeof(string));result.Columns.Add("SoLuong",typeof(int));
            foreach(DataRow r in source.Rows)
            {
                string viTri=ViTriSachDisplay.DinhDang(Convert.ToBoolean(r["DaChuanHoa"]),NullableInt(r,"TangSo"),Convert.ToString(r["KhuVuc"]),NullableInt(r,"DayKe"),NullableInt(r,"SoKe"),NullableInt(r,"SoNgan"),Convert.ToString(r["TenViTri"]),Convert.ToString(r["MaViTri"]),NullableString(r,"TangLegacy"),NullableString(r,"KeLegacy"));
                result.Rows.Add(viTri,Convert.ToInt32(r["SoLuong"]));
            }
            return result;
        }

        private static int? NullableInt(DataRow row,string column)
        {return row==null||!row.Table.Columns.Contains(column)||row[column]==DBNull.Value?(int?)null:Convert.ToInt32(row[column]);}
        private static string NullableString(DataRow row,string column)
        {return row==null||!row.Table.Columns.Contains(column)||row[column]==DBNull.Value?null:Convert.ToString(row[column]);}

        public bool LaDocGiaHoatDongTheoNguoiDung(int nguoiDungId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT COUNT(1) FROM dbo.DocGia WHERE NguoiDungId=@UserId AND TrangThai=1", cn))
            {
                cmd.Parameters.AddWithValue("@UserId", nguoiDungId);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        public DataTable LayThongTinDocGiaTheoNguoiDung(int nguoiDungId)
        {
            return Table(@"SELECT dg.Id AS DocGiaId,dg.MaDocGia,dg.HoTen,dg.NgaySinh,dg.GioiTinh,dg.SoDienThoai,dg.Email,dg.DiaChi,dg.TrangThai,
 td.Id AS TheDocGiaId,td.SoThe,td.NgayCap,td.NgayHetHan,td.TrangThai AS TrangThaiThe,td.GhiChu AS GhiChuThe
FROM dbo.DocGia dg LEFT JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id WHERE dg.NguoiDungId=@UserId",
                new SqlParameter("@UserId", nguoiDungId));
        }

        public DataTable LayTongQuanDocGiaTheoNguoiDung(int nguoiDungId)
        {
            // Dùng chung ngưỡng cảnh báo với màn Mượn - Trả.
            // Phần tiền phạt được aggregate qua bảng dẫn xuất để tránh SQL Server lỗi
            // "Cannot perform an aggregate function on an expression containing a subquery".
            return Table(@"SELECT TOP 1 @WarningDays AS SoNgayCanhBao,dg.Id AS DocGiaId,dg.MaDocGia,dg.HoTen,dg.TrangThai AS TrangThaiDocGia,
 td.SoThe,td.NgayHetHan,td.TrangThai AS TrangThaiThe,td.GhiChu AS GhiChuThe,
 (SELECT COUNT(*) FROM dbo.PhieuMuon pm JOIN dbo.TheDocGia t2 ON t2.Id=pm.TheDocGiaId JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE t2.DocGiaId=dg.Id AND tr.Id IS NULL) AS SoSachDangMuon,
 (SELECT COUNT(*) FROM dbo.PhieuMuon pm JOIN dbo.TheDocGia t2 ON t2.Id=pm.TheDocGiaId JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE t2.DocGiaId=dg.Id AND tr.Id IS NULL AND ct.HanTra>=CAST(GETDATE() AS DATE) AND ct.HanTra<=DATEADD(DAY,@WarningDays,CAST(GETDATE() AS DATE))) AS SoSachSapDenHan,
 (SELECT COUNT(*) FROM dbo.PhieuMuon pm JOIN dbo.TheDocGia t2 ON t2.Id=pm.TheDocGiaId JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id WHERE t2.DocGiaId=dg.Id AND tr.Id IS NULL AND ct.HanTra<CAST(GETDATE() AS DATE)) AS SoSachQuaHan,
 ISNULL(p.SoKhoanPhatChuaThanhToan,0) AS SoKhoanPhatChuaThanhToan,
 ISNULL(p.TongPhatConLai,0) AS TongPhatConLai
FROM dbo.DocGia dg
LEFT JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id
OUTER APPLY
(
    SELECT COUNT(*) AS SoKhoanPhatChuaThanhToan,
           ISNULL(SUM(CASE WHEN x.ConLai>0 THEN x.ConLai ELSE 0 END),0) AS TongPhatConLai
    FROM
    (
        SELECT CASE WHEN kp.LaMienLegacy=1 THEN CONVERT(decimal(18,2),0)
                    ELSE kp.SoTien-ISNULL(pay.DaThanhToan,0) END AS ConLai
        FROM dbo.KhoanPhat kp
        LEFT JOIN
        (
            SELECT KhoanPhatId,SUM(SoTien) AS DaThanhToan
            FROM dbo.ThanhToanPhat
            GROUP BY KhoanPhatId
        ) pay ON pay.KhoanPhatId=kp.Id
        WHERE kp.DocGiaId=dg.Id AND kp.TrangThai=1
    ) x
) p
WHERE dg.NguoiDungId=@UserId", new SqlParameter("@UserId", nguoiDungId),
                new SqlParameter("@WarningDays",QuyDinhDAL.LayIntMoi("SO_NGAY_CANH_BAO_SAP_DEN_HAN",3,0,30)));
        }

        public DataTable LaySachDangMuonTheoNguoiDung(int nguoiDungId, int? gioiHan = null)
        {
            int maxRenewals = QuyDinhDAL.LayInt("SO_LAN_GIA_HAN_TOI_DA", 2);
            return Table("SELECT " + (gioiHan.HasValue ? "TOP (@Limit) " : "") + @"pm.MaPhieuMuon,ds.TieuDe,pm.NgayMuon,ct.HanTra,ct.SoLanGiaHan,
CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN DATEDIFF(DAY,ct.HanTra,CAST(GETDATE() AS DATE)) ELSE 0 END AS SoNgayQuaHan,
CASE WHEN ct.HanTra<CAST(GETDATE() AS DATE) THEN N'Quá hạn' ELSE N'Đang mượn' END AS TrangThai,
CASE WHEN dg.TrangThai=1 AND td.TrangThai=1 AND td.NgayHetHan>=CAST(GETDATE() AS DATE) AND ct.HanTra>=CAST(GETDATE() AS DATE) AND ct.SoLanGiaHan<@MaxRenewals THEN N'Có thể gia hạn' ELSE N'Không thể gia hạn' END AS KhaNangGiaHan
FROM dbo.DocGia dg JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id JOIN dbo.PhieuMuon pm ON pm.TheDocGiaId=td.Id
JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
LEFT JOIN dbo.ChiTietPhieuTra tr ON tr.ChiTietPhieuMuonId=ct.Id
WHERE dg.NguoiDungId=@UserId AND tr.Id IS NULL ORDER BY ct.HanTra,pm.NgayMuon DESC",
                new SqlParameter("@UserId", nguoiDungId), new SqlParameter("@MaxRenewals", maxRenewals),
                new SqlParameter("@Limit", gioiHan.GetValueOrDefault()));
        }

        public DataTable LayLichSuMuonTraTheoNguoiDung(int nguoiDungId, int gioiHan = 300)
        {
            return Table(@"SELECT TOP (@Limit) pm.MaPhieuMuon,ds.TieuDe,pm.NgayMuon,ct.HanTra,pt.NgayTra,
CASE ctr.TinhTrangKhiTra WHEN 1 THEN N'Bình thường' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất' ELSE COALESCE(NULLIF(ctr.TinhTrang,N''),N'—') END AS TinhTrangKhiTra,
N'Đã trả' AS TrangThai
FROM dbo.DocGia dg JOIN dbo.TheDocGia td ON td.DocGiaId=dg.Id JOIN dbo.PhieuMuon pm ON pm.TheDocGiaId=td.Id
JOIN dbo.ChiTietPhieuMuon ct ON ct.PhieuMuonId=pm.Id JOIN dbo.BanSach bs ON bs.Id=ct.BanSachId JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
JOIN dbo.ChiTietPhieuTra ctr ON ctr.ChiTietPhieuMuonId=ct.Id JOIN dbo.PhieuTra pt ON pt.Id=ctr.PhieuTraId
WHERE dg.NguoiDungId=@UserId ORDER BY pt.NgayTra DESC,pm.NgayMuon DESC",
                new SqlParameter("@UserId", nguoiDungId), new SqlParameter("@Limit", gioiHan));
        }

        public DataTable LayKhoanPhatTheoNguoiDung(int nguoiDungId)
        {
            return Table(@"SELECT kp.MaKhoanPhat,ISNULL(ds.TieuDe,N'—') AS TieuDe,
CASE kp.LoaiPhat WHEN 1 THEN N'Quá hạn' WHEN 2 THEN N'Hư hỏng nhẹ' WHEN 3 THEN N'Hư hỏng nặng' WHEN 4 THEN N'Mất sách' ELSE N'Không xác định' END AS LoaiViPham,
kp.LyDo,kp.SoTien,
ISNULL((SELECT SUM(tt.SoTien) FROM dbo.ThanhToanPhat tt WHERE tt.KhoanPhatId=kp.Id),0) AS DaThanhToan,
CASE WHEN kp.LaMienLegacy=1 THEN 0 ELSE kp.SoTien-ISNULL((SELECT SUM(tt.SoTien) FROM dbo.ThanhToanPhat tt WHERE tt.KhoanPhatId=kp.Id),0) END AS ConLai,
kp.NgayTao,
CASE kp.TrangThai WHEN 2 THEN N'Đã thanh toán' ELSE N'Chưa thanh toán' END AS TrangThaiHienThi
FROM dbo.KhoanPhat kp JOIN dbo.DocGia dg ON dg.Id=kp.DocGiaId
LEFT JOIN dbo.ChiTietPhieuTra ctr ON ctr.Id=kp.ChiTietPhieuTraId
LEFT JOIN dbo.ChiTietPhieuMuon ctm ON ctm.Id=COALESCE(kp.ChiTietPhieuMuonId,ctr.ChiTietPhieuMuonId)
LEFT JOIN dbo.BanSach bs ON bs.Id=COALESCE(kp.BanSachId,ctm.BanSachId) LEFT JOIN dbo.DauSach ds ON ds.Id=bs.DauSachId
WHERE dg.NguoiDungId=@UserId ORDER BY kp.NgayTao DESC",
                new SqlParameter("@UserId", nguoiDungId));
        }

        public DataTable TraCuuSachDungChung(string tuKhoa)
        {
            tuKhoa=(tuKhoa??string.Empty).Trim();
            return Table(@"SELECT ds.Id AS DauSachId,N'DS'+RIGHT(N'00000'+CONVERT(NVARCHAR(10),ds.Id),5) AS MaDauSach,ds.TieuDe,ds.ISBN,ds.NamXuatBan,ds.AnhBia,ISNULL(nxb.TenNhaXuatBan,N'') AS NhaXuatBan,
ISNULL((SELECT STUFF((SELECT N', '+tg.TenTacGia FROM dbo.DauSach_TacGia x JOIN dbo.TacGia tg ON tg.Id=x.TacGiaId WHERE x.DauSachId=ds.Id ORDER BY tg.TenTacGia FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TacGia,
ISNULL((SELECT STUFF((SELECT N', '+tl.TenTheLoai FROM dbo.DauSach_TheLoai x JOIN dbo.TheLoai tl ON tl.Id=x.TheLoaiId WHERE x.DauSachId=ds.Id ORDER BY tl.TenTheLoai FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TheLoai,
ISNULL((SELECT STUFF((SELECT N', '+tk.TenTuKhoa FROM dbo.DauSach_TuKhoa x JOIN dbo.TuKhoa tk ON tk.Id=x.TuKhoaId WHERE x.DauSachId=ds.Id ORDER BY tk.TenTuKhoa FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TuKhoa,
(SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id) AS TongBan,
(SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id AND bs.TrangThai=1) AS SanSang,
ds.MoTa
FROM dbo.DauSach ds LEFT JOIN dbo.NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId
WHERE ds.TrangThai=1 AND (@Q=N'' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(ds.ISBN,N'') LIKE @Like ESCAPE N'~' OR ISNULL(ds.MoTa,N'') LIKE @Like ESCAPE N'~'
 OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia d JOIN dbo.TacGia tg ON tg.Id=d.TacGiaId WHERE d.DauSachId=ds.Id AND tg.TenTacGia LIKE @Like ESCAPE N'~')
 OR EXISTS(SELECT 1 FROM dbo.DauSach_TuKhoa d JOIN dbo.TuKhoa tk ON tk.Id=d.TuKhoaId WHERE d.DauSachId=ds.Id AND tk.TenTuKhoa LIKE @Like ESCAPE N'~'))
ORDER BY ds.TieuDe",new SqlParameter("@Q",tuKhoa),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(tuKhoa)));
        }


        public PagedDataTableResult TraCuuSachDungChungPage(string tuKhoa,int? theLoaiId,int? tacGiaId,int availability,int pageNumber,int pageSize)
        {
            tuKhoa=(tuKhoa??string.Empty).Trim();
            const string where=@" FROM dbo.DauSach ds
WHERE ds.TrangThai=1 AND (@Q=N'' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(ds.ISBN,N'') LIKE @Like ESCAPE N'~' OR ISNULL(ds.MoTa,N'') LIKE @Like ESCAPE N'~'
 OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia d JOIN dbo.TacGia tg ON tg.Id=d.TacGiaId WHERE d.DauSachId=ds.Id AND tg.TenTacGia LIKE @Like ESCAPE N'~')
 OR EXISTS(SELECT 1 FROM dbo.DauSach_TuKhoa d JOIN dbo.TuKhoa tk ON tk.Id=d.TuKhoaId WHERE d.DauSachId=ds.Id AND tk.TenTuKhoa LIKE @Like ESCAPE N'~'))
AND (@TheLoaiId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TheLoai x WHERE x.DauSachId=ds.Id AND x.TheLoaiId=@TheLoaiId))
AND (@TacGiaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia x WHERE x.DauSachId=ds.Id AND x.TacGiaId=@TacGiaId))
AND (@Availability=0 OR (@Availability=1 AND EXISTS(SELECT 1 FROM dbo.BanSach b WHERE b.DauSachId=ds.Id AND b.TrangThai=1)) OR (@Availability=2 AND NOT EXISTS(SELECT 1 FROM dbo.BanSach b WHERE b.DauSachId=ds.Id AND b.TrangThai=1)))";
            const string countSql="SELECT COUNT(*)"+where;
            const string dataSql=@"SELECT ds.Id AS DauSachId,N'DS'+RIGHT(N'00000'+CONVERT(NVARCHAR(10),ds.Id),5) AS MaDauSach,ds.TieuDe,ds.ISBN,ds.NamXuatBan,ds.AnhBia,ISNULL(nxb.TenNhaXuatBan,N'') AS NhaXuatBan,
ISNULL((SELECT STUFF((SELECT N', '+tg.TenTacGia FROM dbo.DauSach_TacGia x JOIN dbo.TacGia tg ON tg.Id=x.TacGiaId WHERE x.DauSachId=ds.Id ORDER BY tg.TenTacGia FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TacGia,
ISNULL((SELECT STUFF((SELECT N', '+tl.TenTheLoai FROM dbo.DauSach_TheLoai x JOIN dbo.TheLoai tl ON tl.Id=x.TheLoaiId WHERE x.DauSachId=ds.Id ORDER BY tl.TenTheLoai FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TheLoai,
ISNULL((SELECT STUFF((SELECT N', '+tk.TenTuKhoa FROM dbo.DauSach_TuKhoa x JOIN dbo.TuKhoa tk ON tk.Id=x.TuKhoaId WHERE x.DauSachId=ds.Id ORDER BY tk.TenTuKhoa FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'')),N'') AS TuKhoa,
(SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id) AS TongBan,
(SELECT COUNT(*) FROM dbo.BanSach bs WHERE bs.DauSachId=ds.Id AND bs.TrangThai=1) AS SanSang,ds.MoTa
FROM dbo.DauSach ds LEFT JOIN dbo.NhaXuatBan nxb ON nxb.Id=ds.NhaXuatBanId
WHERE ds.TrangThai=1 AND (@Q=N'' OR ds.TieuDe LIKE @Like ESCAPE N'~' OR ISNULL(ds.ISBN,N'') LIKE @Like ESCAPE N'~' OR ISNULL(ds.MoTa,N'') LIKE @Like ESCAPE N'~'
 OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia d JOIN dbo.TacGia tg ON tg.Id=d.TacGiaId WHERE d.DauSachId=ds.Id AND tg.TenTacGia LIKE @Like ESCAPE N'~')
 OR EXISTS(SELECT 1 FROM dbo.DauSach_TuKhoa d JOIN dbo.TuKhoa tk ON tk.Id=d.TuKhoaId WHERE d.DauSachId=ds.Id AND tk.TenTuKhoa LIKE @Like ESCAPE N'~'))
AND (@TheLoaiId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TheLoai x WHERE x.DauSachId=ds.Id AND x.TheLoaiId=@TheLoaiId))
AND (@TacGiaId IS NULL OR EXISTS(SELECT 1 FROM dbo.DauSach_TacGia x WHERE x.DauSachId=ds.Id AND x.TacGiaId=@TacGiaId))
AND (@Availability=0 OR (@Availability=1 AND EXISTS(SELECT 1 FROM dbo.BanSach b WHERE b.DauSachId=ds.Id AND b.TrangThai=1)) OR (@Availability=2 AND NOT EXISTS(SELECT 1 FROM dbo.BanSach b WHERE b.DauSachId=ds.Id AND b.TrangThai=1)))
ORDER BY ds.TieuDe,ds.Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,new SqlParameter("@Q",tuKhoa),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(tuKhoa)),new SqlParameter("@TheLoaiId",(object)theLoaiId??DBNull.Value),new SqlParameter("@TacGiaId",(object)tacGiaId??DBNull.Value),new SqlParameter("@Availability",availability));
        }

        public DataTable LayLichSuTheDocGia(){return Table(@"SELECT ls.Id,td.SoThe,dg.MaDocGia,dg.HoTen,ls.HanhDong,ls.NgayHetHanCu,ls.NgayHetHanMoi,ls.TrangThaiCu,ls.TrangThaiMoi,ls.LyDo,ls.ThoiGianThucHien FROM dbo.LichSuTheDocGia ls JOIN dbo.TheDocGia td ON td.Id=ls.TheDocGiaId JOIN dbo.DocGia dg ON dg.Id=td.DocGiaId ORDER BY ls.ThoiGianThucHien DESC");}

    }
}
