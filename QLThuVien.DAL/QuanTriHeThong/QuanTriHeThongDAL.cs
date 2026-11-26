using System;
using System.Collections.Generic;
using System.Linq;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.ET.DungChung;

namespace QLThuVien.DAL.QuanTriHeThong
{
    public class QuanTriHeThongDAL
    {
        private static DataTable Table(string sql, params SqlParameter[] parameters)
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

        public DataTable LayTaiKhoan(int userId)
        {
            return Table(@"SELECT nd.Id,nd.TenDangNhap,nd.HoTen,nd.Email,nd.SoDienThoai,nd.TrangThai,nd.NgayTao,nd.NgayCapNhat,
STUFF((SELECT N', '+v.TenVaiTro FROM dbo.NguoiDung_VaiTro nv2 JOIN dbo.VaiTro v ON v.Id=nv2.VaiTroId WHERE nv2.NguoiDungId=nd.Id ORDER BY v.TenVaiTro FOR XML PATH(''),TYPE).value('.','nvarchar(max)'),1,2,'') AS VaiTro
FROM dbo.NguoiDung nd WHERE nd.Id=@Id", new SqlParameter("@Id", SqlDbType.Int){Value=userId});
        }

        public List<LookupItem> LayVaiTroLuaChon()
        {
            var dt = Table("SELECT Id,TenVaiTro FROM dbo.VaiTro WHERE TrangThai=1 ORDER BY TenVaiTro");
            var result = new List<LookupItem>();
            foreach (DataRow row in dt.Rows) result.Add(new LookupItem { Id = Convert.ToInt32(row["Id"]), Text = Convert.ToString(row["TenVaiTro"]) });
            return result;
        }

        public List<int> LayVaiTroIdsCuaNguoiDung(int userId)
        {
            var dt = Table("SELECT VaiTroId FROM dbo.NguoiDung_VaiTro WHERE NguoiDungId=@Id", new SqlParameter("@Id", SqlDbType.Int){Value=userId});
            var result = new List<int>();
            foreach (DataRow row in dt.Rows) result.Add(Convert.ToInt32(row["VaiTroId"]));
            return result;
        }

        public bool LaTaiKhoanDocGiaThuan(int userId)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            using(var cmd=new SqlCommand(@"SELECT CASE WHEN
    EXISTS(SELECT 1 FROM dbo.DocGia dg WHERE dg.NguoiDungId=@Id)
    AND EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvd JOIN dbo.VaiTro vd ON vd.Id=nvd.VaiTroId WHERE nvd.NguoiDungId=@Id AND UPPER(LTRIM(RTRIM(vd.TenVaiTro)))=N'DOCGIA')
    AND NOT EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nv JOIN dbo.VaiTro v ON v.Id=nv.VaiTroId WHERE nv.NguoiDungId=@Id AND UPPER(LTRIM(RTRIM(v.TenVaiTro)))<>N'DOCGIA')
THEN 1 ELSE 0 END",cn))
            {
                cmd.Parameters.Add("@Id",SqlDbType.Int).Value=userId;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar())==1;
            }
        }

        public bool LaTaiKhoanNhanVien(int userId)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            using(var cmd=new SqlCommand(@"SELECT CASE WHEN
    NOT EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nva JOIN dbo.VaiTro va ON va.Id=nva.VaiTroId WHERE nva.NguoiDungId=@Id AND UPPER(LTRIM(RTRIM(va.TenVaiTro)))=N'ADMIN')
    AND EXISTS(SELECT 1 FROM dbo.NguoiDung_VaiTro nvs JOIN dbo.VaiTro vs ON vs.Id=nvs.VaiTroId WHERE nvs.NguoiDungId=@Id AND UPPER(LTRIM(RTRIM(vs.TenVaiTro))) NOT IN (N'ADMIN',N'DOCGIA'))
THEN 1 ELSE 0 END",cn))
            {
                cmd.Parameters.Add("@Id",SqlDbType.Int).Value=userId;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar())==1;
            }
        }

        public bool DanhSachVaiTroNhanVienHopLe(IEnumerable<int> roleIds)
        {
            var ids=roleIds==null?new List<int>():new List<int>(roleIds);
            ids=ids.Where(x=>x>0).Distinct().ToList();
            if(ids.Count==0)return false;
            var names=new List<string>();
            for(int i=0;i<ids.Count;i++)names.Add("@R"+i);
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            using(var cmd=new SqlCommand(@"SELECT COUNT(*) FROM dbo.VaiTro
WHERE Id IN ("+string.Join(",",names)+@") AND TrangThai=1
AND UPPER(LTRIM(RTRIM(TenVaiTro))) NOT IN (N'ADMIN',N'DOCGIA')",cn))
            {
                for(int i=0;i<ids.Count;i++)cmd.Parameters.Add(names[i],SqlDbType.Int).Value=ids[i];
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar())==ids.Count;
            }
        }

        public bool DanhSachVaiTroCoTen(IEnumerable<int> roleIds, string roleName)
        {
            var ids = roleIds == null ? new List<int>() : new List<int>(roleIds);
            if (ids.Count == 0) return false;
            var names = new List<string>();
            for (int i = 0; i < ids.Count; i++) names.Add("@p" + i);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.VaiTro WHERE Id IN (" + string.Join(",", names) + ") AND TenVaiTro=@Name AND TrangThai=1", cn))
            {
                for (int i = 0; i < ids.Count; i++) cmd.Parameters.Add(names[i], SqlDbType.Int).Value = ids[i];
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = roleName;
                cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public void CapNhatVaiTroNguoiDung(int userId, IEnumerable<int> roleIds)
        {
            var ids = roleIds == null ? new List<int>() : new List<int>(roleIds);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    using (var del = new SqlCommand("DELETE FROM dbo.NguoiDung_VaiTro WHERE NguoiDungId=@Id", cn, tx))
                    { del.Parameters.Add("@Id", SqlDbType.Int).Value = userId; del.ExecuteNonQuery(); }
                    foreach (var roleId in ids)
                    {
                        using (var ins = new SqlCommand("INSERT INTO dbo.NguoiDung_VaiTro(NguoiDungId,VaiTroId) VALUES(@U,@R)", cn, tx))
                        { ins.Parameters.Add("@U", SqlDbType.Int).Value=userId; ins.Parameters.Add("@R", SqlDbType.Int).Value=roleId; ins.ExecuteNonQuery(); }
                    }
                    tx.Commit();
                }
            }
        }

        public DataTable LayDanhSachVaiTro()
        {
            return Table(@"SELECT v.Id,v.TenVaiTro,v.MoTa,v.TrangThai,
(SELECT COUNT(*) FROM dbo.NguoiDung_VaiTro nv WHERE nv.VaiTroId=v.Id) AS SoTaiKhoan,
(SELECT COUNT(*) FROM dbo.VaiTro_Quyen vq WHERE vq.VaiTroId=v.Id) AS SoQuyen
FROM dbo.VaiTro v ORDER BY v.TenVaiTro");
        }

        public DataTable LayVaiTro(int roleId)
        {
            return Table(@"SELECT v.Id,v.TenVaiTro,v.MoTa,v.TrangThai,
(SELECT COUNT(*) FROM dbo.NguoiDung_VaiTro nv WHERE nv.VaiTroId=v.Id) AS SoTaiKhoan,
(SELECT COUNT(*) FROM dbo.VaiTro_Quyen vq WHERE vq.VaiTroId=v.Id) AS SoQuyen
FROM dbo.VaiTro v WHERE v.Id=@Id", new SqlParameter("@Id", SqlDbType.Int){Value=roleId});
        }

        public DataTable LayTatCaQuyen(int? roleId = null)
        {
            if (!roleId.HasValue)
                return Table("SELECT Id,MaQuyen,TenQuyen,MoTa,Module,CAST(0 AS bit) AS DuocCap FROM dbo.Quyen ORDER BY ISNULL(Module,''),TenQuyen");
            return Table(@"SELECT q.Id,q.MaQuyen,q.TenQuyen,q.MoTa,q.Module,
CAST(CASE WHEN vq.QuyenId IS NULL THEN 0 ELSE 1 END AS bit) AS DuocCap
FROM dbo.Quyen q LEFT JOIN dbo.VaiTro_Quyen vq ON vq.QuyenId=q.Id AND vq.VaiTroId=@RoleId
ORDER BY ISNULL(q.Module,''),q.TenQuyen", new SqlParameter("@RoleId", SqlDbType.Int){Value=roleId.Value});
        }

        public DataTable LayQuyenNguoiDung(int userId)
        {
            return Table(@"SELECT p.Module,p.MaQuyen,p.TenQuyen,p.MoTa
FROM
(
    SELECT DISTINCT q.Module,q.MaQuyen,q.TenQuyen,q.MoTa
    FROM dbo.NguoiDung_VaiTro nv
    JOIN dbo.VaiTro v ON v.Id=nv.VaiTroId AND v.TrangThai=1
    JOIN dbo.VaiTro_Quyen vq ON vq.VaiTroId=v.Id
    JOIN dbo.Quyen q ON q.Id=vq.QuyenId
    WHERE nv.NguoiDungId=@Id
) p
ORDER BY ISNULL(p.Module,''),p.TenQuyen", new SqlParameter("@Id", SqlDbType.Int){Value=userId});
        }

        public bool TenVaiTroTonTai(string name, int? excludeRoleId = null)
        {
            const string baseSql = @"SELECT COUNT(1) FROM dbo.VaiTro
WHERE UPPER(LTRIM(RTRIM(TenVaiTro))) = UPPER(LTRIM(RTRIM(@Name)))";
            string sql = baseSql + (excludeRoleId.HasValue ? " AND Id<>@Id" : string.Empty);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name ?? string.Empty;
                if (excludeRoleId.HasValue) cmd.Parameters.Add("@Id", SqlDbType.Int).Value = excludeRoleId.Value;
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public int ThemVaiTroVaQuyen(string name, string description, IEnumerable<int> permissionIds)
        {
            var ids = permissionIds == null ? new List<int>() : new List<int>(permissionIds);
            ids = ids.FindAll(x => x > 0);
            var distinctIds = new List<int>();
            foreach (var id in ids) if (!distinctIds.Contains(id)) distinctIds.Add(id);
            ids = distinctIds;
            if (ids.Count == 0) throw new InvalidOperationException("PERMISSION_REQUIRED");

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var check = new SqlCommand(@"SELECT COUNT(1) FROM dbo.VaiTro WITH (UPDLOCK,HOLDLOCK)
WHERE UPPER(LTRIM(RTRIM(TenVaiTro)))=UPPER(LTRIM(RTRIM(@Name)))", cn, tx))
                        {
                            check.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
                            if (Convert.ToInt32(check.ExecuteScalar()) > 0) throw new InvalidOperationException("ROLE_NAME_EXISTS");
                        }

                        using (var permissionCheck = new SqlCommand("SELECT COUNT(1) FROM dbo.Quyen WHERE Id IN (" + string.Join(",", ids) + ")", cn, tx))
                        {
                            if (Convert.ToInt32(permissionCheck.ExecuteScalar()) != ids.Count) throw new InvalidOperationException("PERMISSION_INVALID");
                        }

                        int roleId;
                        using (var cmd = new SqlCommand(@"INSERT INTO dbo.VaiTro(TenVaiTro,MoTa,TrangThai)
VALUES(@N,@M,1); SELECT CAST(SCOPE_IDENTITY() AS int);", cn, tx))
                        {
                            cmd.Parameters.Add("@N", SqlDbType.NVarChar, 100).Value = name;
                            cmd.Parameters.Add("@M", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description;
                            roleId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        foreach (var id in ids)
                        {
                            using (var ins = new SqlCommand("INSERT INTO dbo.VaiTro_Quyen(VaiTroId,QuyenId) VALUES(@R,@Q)", cn, tx))
                            {
                                ins.Parameters.Add("@R", SqlDbType.Int).Value = roleId;
                                ins.Parameters.Add("@Q", SqlDbType.Int).Value = id;
                                ins.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                        return roleId;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void CapNhatVaiTroVaQuyen(int roleId, string name, string description, bool enabled, IEnumerable<int> permissionIds)
        {
            var ids = permissionIds == null ? new List<int>() : new List<int>(permissionIds);
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        using (var check = new SqlCommand(@"SELECT COUNT(1) FROM dbo.VaiTro WITH (UPDLOCK,HOLDLOCK)
WHERE UPPER(LTRIM(RTRIM(TenVaiTro)))=UPPER(LTRIM(RTRIM(@Name))) AND Id<>@Id", cn, tx))
                        {
                            check.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name;
                            check.Parameters.Add("@Id", SqlDbType.Int).Value = roleId;
                            if (Convert.ToInt32(check.ExecuteScalar()) > 0) throw new InvalidOperationException("ROLE_NAME_EXISTS");
                        }

                        using (var cmd = new SqlCommand("UPDATE dbo.VaiTro SET TenVaiTro=@N,MoTa=@M,TrangThai=@T WHERE Id=@Id", cn, tx))
                        {
                            cmd.Parameters.Add("@N", SqlDbType.NVarChar, 100).Value = name;
                            cmd.Parameters.Add("@M", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description;
                            cmd.Parameters.Add("@T", SqlDbType.Bit).Value = enabled;
                            cmd.Parameters.Add("@Id", SqlDbType.Int).Value = roleId;
                            if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("ROLE_NOT_FOUND");
                        }

                        using (var del = new SqlCommand("DELETE FROM dbo.VaiTro_Quyen WHERE VaiTroId=@Id", cn, tx))
                        {
                            del.Parameters.Add("@Id", SqlDbType.Int).Value = roleId;
                            del.ExecuteNonQuery();
                        }

                        foreach (var id in ids)
                        {
                            using (var ins = new SqlCommand("INSERT INTO dbo.VaiTro_Quyen(VaiTroId,QuyenId) VALUES(@R,@Q)", cn, tx))
                            {
                                ins.Parameters.Add("@R", SqlDbType.Int).Value = roleId;
                                ins.Parameters.Add("@Q", SqlDbType.Int).Value = id;
                                ins.ExecuteNonQuery();
                            }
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

        public int ThemVaiTro(string name, string description)
        {
            using (var cn=KetNoiCSDLHelper.TaoKetNoi()) using (var cmd=new SqlCommand(@"INSERT INTO dbo.VaiTro(TenVaiTro,MoTa,TrangThai) VALUES(@N,@M,1); SELECT CAST(SCOPE_IDENTITY() AS int);",cn))
            {
                cmd.Parameters.Add("@N",SqlDbType.NVarChar,100).Value=name;
                cmd.Parameters.Add("@M",SqlDbType.NVarChar,500).Value=string.IsNullOrWhiteSpace(description)?(object)DBNull.Value:description;
                cn.Open(); return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public void CapNhatVaiTro(int roleId, string name, string description, bool enabled)
        {
            using (var cn=KetNoiCSDLHelper.TaoKetNoi()) using (var cmd=new SqlCommand("UPDATE dbo.VaiTro SET TenVaiTro=@N,MoTa=@M,TrangThai=@T WHERE Id=@Id",cn))
            {
                cmd.Parameters.Add("@N",SqlDbType.NVarChar,100).Value=name;
                cmd.Parameters.Add("@M",SqlDbType.NVarChar,500).Value=string.IsNullOrWhiteSpace(description)?(object)DBNull.Value:description;
                cmd.Parameters.Add("@T",SqlDbType.Bit).Value=enabled;
                cmd.Parameters.Add("@Id",SqlDbType.Int).Value=roleId;
                cn.Open(); cmd.ExecuteNonQuery();
            }
        }

        public void CapNhatQuyenVaiTro(int roleId, IEnumerable<int> permissionIds)
        {
            var ids = permissionIds == null ? new List<int>() : new List<int>(permissionIds);
            using (var cn=KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open(); using (var tx=cn.BeginTransaction())
                {
                    using (var del=new SqlCommand("DELETE FROM dbo.VaiTro_Quyen WHERE VaiTroId=@Id",cn,tx))
                    {del.Parameters.Add("@Id",SqlDbType.Int).Value=roleId;del.ExecuteNonQuery();}
                    foreach(var id in ids)
                    {
                        using(var ins=new SqlCommand("INSERT INTO dbo.VaiTro_Quyen(VaiTroId,QuyenId) VALUES(@R,@Q)",cn,tx))
                        {ins.Parameters.Add("@R",SqlDbType.Int).Value=roleId;ins.Parameters.Add("@Q",SqlDbType.Int).Value=id;ins.ExecuteNonQuery();}
                    }
                    tx.Commit();
                }
            }
        }
    }
}
