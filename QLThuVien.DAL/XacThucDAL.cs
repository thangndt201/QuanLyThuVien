using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.TaiKhoan;

namespace QLThuVien.DAL.TaiKhoan
{
    public class XacThucDAL
    {
        private TaiKhoanAuth MapTaiKhoan(SqlDataReader rd, TaiKhoanAuth current)
        {
            var tk = current;
            if (tk == null)
            {
                tk = new TaiKhoanAuth
                {
                    Id = Convert.ToInt32(rd["Id"]),
                    TenDangNhap = Convert.ToString(rd["TenDangNhap"]),
                    MatKhauHash = Convert.ToString(rd["MatKhauHash"]),
                    HoTen = Convert.ToString(rd["HoTen"]),
                    Email = rd["Email"] == DBNull.Value ? null : Convert.ToString(rd["Email"]),
                    SoDienThoai = rd["SoDienThoai"] == DBNull.Value ? null : Convert.ToString(rd["SoDienThoai"]),
                    TrangThai = Convert.ToBoolean(rd["TrangThai"])
                };
            }
            if (rd["TenVaiTro"] != DBNull.Value)
            {
                var role = Convert.ToString(rd["TenVaiTro"]);
                if (!string.IsNullOrWhiteSpace(role) && !tk.VaiTro.Contains(role)) tk.VaiTro.Add(role);
            }
            if (rd["MaQuyen"] != DBNull.Value)
            {
                var permission = Convert.ToString(rd["MaQuyen"]);
                if (!string.IsNullOrWhiteSpace(permission) && !tk.Quyen.Contains(permission)) tk.Quyen.Add(permission);
            }
            return tk;
        }

        public TaiKhoanAuth LayTaiKhoanTheoTenDangNhap(string tenDangNhap)
        {
            return LayTaiKhoan("nd.TenDangNhap = @Value", new SqlParameter("@Value", SqlDbType.NVarChar, 50) { Value = tenDangNhap });
        }

        public TaiKhoanAuth LayTaiKhoanTheoId(int id)
        {
            return LayTaiKhoan("nd.Id = @Value", new SqlParameter("@Value", SqlDbType.Int) { Value = id });
        }

        private TaiKhoanAuth LayTaiKhoan(string where, SqlParameter p)
        {
            var sql = @"SELECT nd.Id, nd.TenDangNhap, nd.MatKhauHash, nd.HoTen, nd.Email, nd.SoDienThoai, nd.TrangThai,
       vt.TenVaiTro,q.MaQuyen
FROM dbo.NguoiDung nd
LEFT JOIN dbo.NguoiDung_VaiTro ndvt ON ndvt.NguoiDungId = nd.Id
LEFT JOIN dbo.VaiTro vt ON vt.Id = ndvt.VaiTroId AND vt.TrangThai = 1
LEFT JOIN dbo.VaiTro_Quyen vtq ON vtq.VaiTroId=vt.Id
LEFT JOIN dbo.Quyen q ON q.Id=vtq.QuyenId
WHERE " + where + @"
ORDER BY vt.TenVaiTro,q.MaQuyen;";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add(p);
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    TaiKhoanAuth tk = null;
                    while (rd.Read()) tk = MapTaiKhoan(rd, tk);
                    return tk;
                }
            }
        }

        public int? XacMinhTaiKhoanQuenMatKhau(string tenDangNhap, string email)
        {
            const string sql = @"SELECT TOP 1 Id
FROM dbo.NguoiDung
WHERE TenDangNhap=@TenDangNhap
  AND Email=@Email
  AND TrangThai=1;";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@TenDangNhap", SqlDbType.NVarChar, 50).Value = tenDangNhap.Trim();
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email.Trim();
                cn.Open();
                var value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? (int?)null : Convert.ToInt32(value);
            }
        }

        public bool TenDangNhapTonTai(string tenDangNhap)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT COUNT(1)
FROM dbo.NguoiDung
WHERE UPPER(LTRIM(RTRIM(TenDangNhap))) = UPPER(LTRIM(RTRIM(@TenDangNhap)))", cn))
            {
                cmd.Parameters.Add("@TenDangNhap", SqlDbType.NVarChar, 50).Value = tenDangNhap ?? string.Empty;
                cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public bool EmailTonTai(string email, int? boQuaNguoiDungId = null)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            var sql = "SELECT COUNT(1) FROM dbo.NguoiDung WHERE Email=@Email" + (boQuaNguoiDungId.HasValue ? " AND Id<>@Id" : "");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email.Trim();
                if (boQuaNguoiDungId.HasValue) cmd.Parameters.Add("@Id", SqlDbType.Int).Value = boQuaNguoiDungId.Value;
                cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public int CapTaiKhoanChoDocGia(int docGiaId, string tenDangNhap, string matKhauHash)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string hoTen;
                        string email;
                        string phone;
                        using (var reader = new SqlCommand(@"SELECT HoTen,Email,SoDienThoai,NguoiDungId
FROM dbo.DocGia WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                        {
                            reader.Parameters.Add("@Id", SqlDbType.Int).Value = docGiaId;
                            using (var rd = reader.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("DOCGIA_NOT_FOUND");
                                if (!rd.IsDBNull(3)) throw new InvalidOperationException("DOCGIA_ALREADY_LINKED");
                                hoTen = Convert.ToString(rd["HoTen"]);
                                email = rd["Email"] == DBNull.Value ? string.Empty : Convert.ToString(rd["Email"]);
                                phone = rd["SoDienThoai"] == DBNull.Value ? string.Empty : Convert.ToString(rd["SoDienThoai"]);
                            }
                        }

                        using (var usernameCheck = new SqlCommand("SELECT COUNT(1) FROM dbo.NguoiDung WITH(UPDLOCK,HOLDLOCK) WHERE TenDangNhap=@U", cn, tx))
                        {
                            usernameCheck.Parameters.Add("@U", SqlDbType.NVarChar, 50).Value = tenDangNhap;
                            if (Convert.ToInt32(usernameCheck.ExecuteScalar()) > 0) throw new InvalidOperationException("USERNAME_EXISTS");
                        }

                        if (!string.IsNullOrWhiteSpace(email))
                        {
                            using (var emailCheck = new SqlCommand(@"SELECT COUNT(1) FROM dbo.NguoiDung WITH(UPDLOCK,HOLDLOCK)
WHERE LOWER(LTRIM(RTRIM(ISNULL(Email,N''))))=LOWER(@Email)", cn, tx))
                            {
                                emailCheck.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email.Trim();
                                if (Convert.ToInt32(emailCheck.ExecuteScalar()) > 0) throw new InvalidOperationException("EMAIL_EXISTS");
                            }
                        }

                        int roleId;
                        using (var role = new SqlCommand("SELECT TOP 1 Id FROM dbo.VaiTro WITH(UPDLOCK,HOLDLOCK) WHERE TenVaiTro=N'DOCGIA' AND TrangThai=1", cn, tx))
                        {
                            var value = role.ExecuteScalar();
                            if (value == null || value == DBNull.Value) throw new InvalidOperationException("DOCGIA_ROLE_MISSING");
                            roleId = Convert.ToInt32(value);
                        }

                        int userId;
                        using (var insert = new SqlCommand(@"INSERT INTO dbo.NguoiDung(TenDangNhap,MatKhauHash,HoTen,Email,SoDienThoai,TrangThai,NgayTao)
VALUES(@U,@H,@N,@E,@P,1,GETDATE()); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            insert.Parameters.Add("@U", SqlDbType.NVarChar, 50).Value = tenDangNhap;
                            insert.Parameters.Add("@H", SqlDbType.NVarChar, 255).Value = matKhauHash;
                            insert.Parameters.Add("@N", SqlDbType.NVarChar, 150).Value = hoTen;
                            insert.Parameters.Add("@E", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email.Trim();
                            insert.Parameters.Add("@P", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone.Trim();
                            userId = Convert.ToInt32(insert.ExecuteScalar());
                        }

                        using (var assign = new SqlCommand("INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId,VaiTroId) VALUES(@U,@R)", cn, tx))
                        {
                            assign.Parameters.Add("@U", SqlDbType.Int).Value = userId;
                            assign.Parameters.Add("@R", SqlDbType.Int).Value = roleId;
                            assign.ExecuteNonQuery();
                        }

                        using (var link = new SqlCommand("UPDATE dbo.DocGia SET NguoiDungId=@U WHERE Id=@D AND NguoiDungId IS NULL", cn, tx))
                        {
                            link.Parameters.Add("@U", SqlDbType.Int).Value = userId;
                            link.Parameters.Add("@D", SqlDbType.Int).Value = docGiaId;
                            if (link.ExecuteNonQuery() != 1) throw new InvalidOperationException("DOCGIA_ALREADY_LINKED");
                        }

                        tx.Commit();
                        return userId;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void CapNhatMatKhauHash(int userId, string matKhauHash)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("UPDATE dbo.NguoiDung SET MatKhauHash=@Hash, NgayCapNhat=GETDATE() WHERE Id=@Id", cn))
            {
                cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 255).Value = matKhauHash;
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cn.Open(); cmd.ExecuteNonQuery();
            }
        }

        public void CapNhatThongTin(int userId, string hoTen, string email, string soDienThoai)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open(); using (var tx = cn.BeginTransaction())
                {
                    using (var cmd = new SqlCommand(@"UPDATE dbo.NguoiDung SET HoTen=@HoTen,Email=@Email,SoDienThoai=@SDT,NgayCapNhat=GETDATE() WHERE Id=@Id;
UPDATE dbo.DocGia SET HoTen=@HoTen,Email=@Email,SoDienThoai=@SDT WHERE NguoiDungId=@Id;", cn, tx))
                    {
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                        cmd.Parameters.Add("@HoTen", SqlDbType.NVarChar, 150).Value = hoTen;
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email;
                        cmd.Parameters.Add("@SDT", SqlDbType.NVarChar, 20).Value = string.IsNullOrWhiteSpace(soDienThoai) ? (object)DBNull.Value : soDienThoai;
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        public byte[] LayAnhDaiDien(int userId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT AnhDaiDien FROM dbo.NguoiDung WHERE Id=@Id", cn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cn.Open();
                var value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? null : (byte[])value;
            }
        }

        public void CapNhatAnhDaiDien(int userId, byte[] imageBytes)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("UPDATE dbo.NguoiDung SET AnhDaiDien=@Anh,NgayCapNhat=GETDATE() WHERE Id=@Id", cn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                var p = cmd.Parameters.Add("@Anh", SqlDbType.VarBinary, -1);
                p.Value = imageBytes == null || imageBytes.Length == 0 ? (object)DBNull.Value : imageBytes;
                cn.Open();
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("ACCOUNT_NOT_FOUND");
            }
        }

        public bool LaAdmin(int userId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.NguoiDung_VaiTro nv JOIN dbo.VaiTro v ON v.Id=nv.VaiTroId WHERE nv.NguoiDungId=@Id AND v.TenVaiTro=N'ADMIN' AND v.TrangThai=1", cn))
            { cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId; cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()) > 0; }
        }

        public bool CoQuyen(int userId, string maQuyen)
        {
            if (userId <= 0 || string.IsNullOrWhiteSpace(maQuyen)) return false;
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT COUNT(*)
FROM dbo.NguoiDung_VaiTro nv
JOIN dbo.VaiTro v ON v.Id=nv.VaiTroId AND v.TrangThai=1
JOIN dbo.VaiTro_Quyen vq ON vq.VaiTroId=v.Id
JOIN dbo.Quyen q ON q.Id=vq.QuyenId
WHERE nv.NguoiDungId=@Id AND q.MaQuyen=@MaQuyen", cn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
                cmd.Parameters.Add("@MaQuyen", SqlDbType.NVarChar, 100).Value = maQuyen.Trim();
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public DataTable LayDanhSachTaiKhoan()
        {
            var dt = new DataTable();
            const string sql = @"SELECT nd.Id,nd.TenDangNhap,nd.HoTen,nd.Email,nd.SoDienThoai,nd.TrangThai,nd.NgayTao,
STUFF((SELECT N', '+v.TenVaiTro FROM dbo.NguoiDung_VaiTro nv2 JOIN dbo.VaiTro v ON v.Id=nv2.VaiTroId WHERE nv2.NguoiDungId=nd.Id FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'') AS VaiTro
FROM dbo.NguoiDung nd ORDER BY nd.Id DESC";
            using (var cn = KetNoiCSDLHelper.TaoKetNoi()) using (var da = new SqlDataAdapter(sql, cn)) da.Fill(dt);
            return dt;
        }


        public PagedDataTableResult LayDanhSachTaiKhoanPage(string search,string role,int status,string accountGroup,int pageNumber,int pageSize)
        {
            search=(search??string.Empty).Trim();role=(role??string.Empty).Trim();accountGroup=(accountGroup??string.Empty).Trim().ToUpperInvariant();
            if(accountGroup!="DOCGIA"&&accountGroup!="NHANVIEN") accountGroup="DOCGIA";
            const string groupWhere=@"
AND NOT EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nva JOIN dbo.VaiTro va ON va.Id=nva.VaiTroId WHERE nva.NguoiDungId=nd.Id AND UPPER(LTRIM(RTRIM(va.TenVaiTro)))=N'ADMIN')
AND (
    (@Group=N'DOCGIA'
        AND EXISTS(SELECT 1 FROM dbo.DocGia dg WHERE dg.NguoiDungId=nd.Id)
        AND EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvd JOIN dbo.VaiTro vd ON vd.Id=nvd.VaiTroId WHERE nvd.NguoiDungId=nd.Id AND UPPER(LTRIM(RTRIM(vd.TenVaiTro)))=N'DOCGIA')
        AND NOT EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvs JOIN dbo.VaiTro vs ON vs.Id=nvs.VaiTroId WHERE nvs.NguoiDungId=nd.Id AND UPPER(LTRIM(RTRIM(vs.TenVaiTro))) NOT IN (N'DOCGIA',N'ADMIN'))
    )
    OR
    (@Group=N'NHANVIEN'
        AND EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvs JOIN dbo.VaiTro vs ON vs.Id=nvs.VaiTroId WHERE nvs.NguoiDungId=nd.Id AND UPPER(LTRIM(RTRIM(vs.TenVaiTro))) NOT IN (N'DOCGIA',N'ADMIN'))
    )
)";
            string countSql=@"SELECT COUNT(*) FROM dbo.NguoiDung nd
WHERE (@Q=N'' OR nd.TenDangNhap LIKE @Like ESCAPE N'~' OR nd.HoTen LIKE @Like ESCAPE N'~' OR ISNULL(nd.Email,N'') LIKE @Like ESCAPE N'~' OR ISNULL(nd.SoDienThoai,N'') LIKE @Like ESCAPE N'~')
AND (@Status=-1 OR nd.TrangThai=@Status)
AND (@Role=N'' OR EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvr JOIN dbo.VaiTro vr ON vr.Id=nvr.VaiTroId WHERE nvr.NguoiDungId=nd.Id AND vr.TenVaiTro=@Role))"+groupWhere;
            string dataSql=@"SELECT nd.Id,nd.TenDangNhap,nd.HoTen,nd.Email,nd.SoDienThoai,nd.TrangThai,nd.NgayTao,
STUFF((SELECT N', '+v.TenVaiTro FROM dbo.NguoiDung_VaiTro nv2 JOIN dbo.VaiTro v ON v.Id=nv2.VaiTroId WHERE nv2.NguoiDungId=nd.Id ORDER BY v.TenVaiTro FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'') AS VaiTro
FROM dbo.NguoiDung nd
WHERE (@Q=N'' OR nd.TenDangNhap LIKE @Like ESCAPE N'~' OR nd.HoTen LIKE @Like ESCAPE N'~' OR ISNULL(nd.Email,N'') LIKE @Like ESCAPE N'~' OR ISNULL(nd.SoDienThoai,N'') LIKE @Like ESCAPE N'~')
AND (@Status=-1 OR nd.TrangThai=@Status)
AND (@Role=N'' OR EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvr JOIN dbo.VaiTro vr ON vr.Id=nvr.VaiTroId WHERE nvr.NguoiDungId=nd.Id AND vr.TenVaiTro=@Role))"+groupWhere+@"
ORDER BY nd.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            return PhanTrangDAL.Query(countSql,dataSql,pageNumber,pageSize,
                new SqlParameter("@Q",search),new SqlParameter("@Like",PhanTrangDAL.ContainsPattern(search)),new SqlParameter("@Role",role),
                new SqlParameter("@Status",status),new SqlParameter("@Group",accountGroup));
        }

        public int TaoTaiKhoanNhanVien(string hoTen,string tenDangNhap,string email,string soDienThoai,string matKhauHash,IEnumerable<int> roleIds)
        {
            var ids=(roleIds??new List<int>()).Where(x=>x>0).Distinct().ToList();
            if(ids.Count==0) throw new InvalidOperationException("STAFF_ROLE_REQUIRED");
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using(var usernameCheck=new SqlCommand("SELECT COUNT(1) FROM dbo.NguoiDung WITH(UPDLOCK,HOLDLOCK) WHERE UPPER(LTRIM(RTRIM(TenDangNhap)))=UPPER(@U)",cn,tx))
                        {
                            usernameCheck.Parameters.Add("@U",SqlDbType.NVarChar,50).Value=tenDangNhap;
                            if(Convert.ToInt32(usernameCheck.ExecuteScalar())>0) throw new InvalidOperationException("USERNAME_EXISTS");
                        }
                        using(var emailCheck=new SqlCommand("SELECT COUNT(1) FROM dbo.NguoiDung WITH(UPDLOCK,HOLDLOCK) WHERE LOWER(LTRIM(RTRIM(ISNULL(Email,N''))))=LOWER(@E)",cn,tx))
                        {
                            emailCheck.Parameters.Add("@E",SqlDbType.NVarChar,100).Value=email;
                            if(Convert.ToInt32(emailCheck.ExecuteScalar())>0) throw new InvalidOperationException("EMAIL_EXISTS");
                        }

                        var roleParams=new List<string>();
                        for(int i=0;i<ids.Count;i++) roleParams.Add("@R"+i);
                        using(var roleCheck=new SqlCommand(@"SELECT COUNT(*) FROM dbo.VaiTro WITH(UPDLOCK,HOLDLOCK)
WHERE Id IN ("+string.Join(",",roleParams)+@") AND TrangThai=1
AND UPPER(LTRIM(RTRIM(TenVaiTro))) NOT IN (N'ADMIN',N'DOCGIA')",cn,tx))
                        {
                            for(int i=0;i<ids.Count;i++) roleCheck.Parameters.Add(roleParams[i],SqlDbType.Int).Value=ids[i];
                            if(Convert.ToInt32(roleCheck.ExecuteScalar())!=ids.Count) throw new InvalidOperationException("STAFF_ROLE_INVALID");
                        }

                        int userId;
                        using(var insert=new SqlCommand(@"INSERT INTO dbo.NguoiDung(TenDangNhap,MatKhauHash,HoTen,Email,SoDienThoai,TrangThai,NgayTao)
VALUES(@U,@H,@N,@E,@P,1,GETDATE()); SELECT CAST(SCOPE_IDENTITY() AS INT);",cn,tx))
                        {
                            insert.Parameters.Add("@U",SqlDbType.NVarChar,50).Value=tenDangNhap;
                            insert.Parameters.Add("@H",SqlDbType.NVarChar,255).Value=matKhauHash;
                            insert.Parameters.Add("@N",SqlDbType.NVarChar,150).Value=hoTen;
                            insert.Parameters.Add("@E",SqlDbType.NVarChar,100).Value=email;
                            insert.Parameters.Add("@P",SqlDbType.NVarChar,20).Value=soDienThoai;
                            userId=Convert.ToInt32(insert.ExecuteScalar());
                        }
                        foreach(var roleId in ids)
                        {
                            using(var assign=new SqlCommand("INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId,VaiTroId) VALUES(@U,@R)",cn,tx))
                            {
                                assign.Parameters.Add("@U",SqlDbType.Int).Value=userId;
                                assign.Parameters.Add("@R",SqlDbType.Int).Value=roleId;
                                assign.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        return userId;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable LayLichSuTrangThaiTaiKhoan(int targetUserId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT TOP (20) h.Id,h.TrangThaiCu,h.TrangThaiMoi,h.LyDo,
 h.ThoiGianThucHien,nd.TenDangNhap AS NguoiThucHien
FROM dbo.LichSuTrangThaiTaiKhoan h
JOIN dbo.NguoiDung nd ON nd.Id=h.NguoiThucHienId
WHERE h.NguoiDungId=@Id ORDER BY h.Id DESC", cn))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = targetUserId;
                var result = new DataTable();
                adapter.Fill(result);
                return result;
            }
        }

        public void DoiTrangThaiTaiKhoan(int targetUserId, bool enabled, int nguoiThucHienId, string lyDo)
        {
            lyDo = (lyDo ?? string.Empty).Trim();
            if (!enabled && string.IsNullOrWhiteSpace(lyDo)) throw new ArgumentException("LOCK_REASON_REQUIRED");
            if (!enabled && lyDo.Length > 500) throw new ArgumentException("LOCK_REASON_TOO_LONG");
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        bool currentStatus;
                        using (var get = new SqlCommand("SELECT TrangThai FROM dbo.NguoiDung WITH (UPDLOCK,HOLDLOCK) WHERE Id=@Id", cn, tx))
                        {
                            get.Parameters.Add("@Id", SqlDbType.Int).Value = targetUserId;
                            var value = get.ExecuteScalar();
                            if (value == null || value == DBNull.Value) throw new InvalidOperationException("ACCOUNT_NOT_FOUND");
                            currentStatus = Convert.ToBoolean(value);
                        }

                        if (currentStatus == enabled)
                        {
                            tx.Commit();
                            return;
                        }

                        if (!enabled)
                        {
                            bool isAdmin;
                            using (var checkAdmin = new SqlCommand(@"SELECT COUNT(*)
FROM dbo.NguoiDung_VaiTro nv WITH (UPDLOCK,HOLDLOCK)
JOIN dbo.VaiTro v WITH (UPDLOCK,HOLDLOCK) ON v.Id=nv.VaiTroId
WHERE nv.NguoiDungId=@Id AND v.TenVaiTro=N'ADMIN' AND v.TrangThai=1", cn, tx))
                            {
                                checkAdmin.Parameters.Add("@Id", SqlDbType.Int).Value = targetUserId;
                                isAdmin = Convert.ToInt32(checkAdmin.ExecuteScalar()) > 0;
                            }

                            if (isAdmin)
                            {
                                int activeAdmins;
                                using (var countAdmins = new SqlCommand(@"SELECT COUNT(DISTINCT nd.Id)
FROM dbo.NguoiDung nd WITH (UPDLOCK,HOLDLOCK)
JOIN dbo.NguoiDung_VaiTro nv WITH (UPDLOCK,HOLDLOCK) ON nv.NguoiDungId=nd.Id
JOIN dbo.VaiTro v WITH (UPDLOCK,HOLDLOCK) ON v.Id=nv.VaiTroId
WHERE nd.TrangThai=1 AND v.TrangThai=1 AND v.TenVaiTro=N'ADMIN'", cn, tx))
                                {
                                    activeAdmins = Convert.ToInt32(countAdmins.ExecuteScalar());
                                }
                                if (activeAdmins <= 1) throw new InvalidOperationException("LAST_ACTIVE_ADMIN");
                            }
                        }

                        using (var cmd = new SqlCommand(@"
DECLARE @At datetime2=SYSDATETIME();
UPDATE dbo.NguoiDung SET TrangThai=@T,NgayCapNhat=@At WHERE Id=@Id;
IF @@ROWCOUNT<>1 THROW 50201,N'ACCOUNT_NOT_FOUND',1;
INSERT dbo.LichSuTrangThaiTaiKhoan(NguoiDungId,TrangThaiCu,TrangThaiMoi,LyDo,NguoiThucHienId,ThoiGianThucHien)
VALUES(@Id,@Cu,@T,@LyDo,@Actor,@At);", cn, tx))
                        {
                            cmd.Parameters.Add("@T", SqlDbType.Bit).Value = enabled;
                            cmd.Parameters.Add("@Cu", SqlDbType.Bit).Value = currentStatus;
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = targetUserId;
                            cmd.Parameters.Add("@Actor", SqlDbType.Int).Value = nguoiThucHienId;
                            cmd.Parameters.Add("@LyDo", SqlDbType.NVarChar, 500).Value = enabled ? (object)DBNull.Value : lyDo;
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
