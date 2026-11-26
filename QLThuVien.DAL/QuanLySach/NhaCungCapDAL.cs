using System;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.DAL.DungChung;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.QuanLySach
{
    public sealed class NhaCungCapDAL
    {
        public DataTable TimKiem(string search, bool onlyActive = false)
        {
            var table = new DataTable();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand(@"SELECT Id,MaNhaCungCap,TenNhaCungCap,DiaChi,SoDienThoai,Email,GhiChu,TrangThai,NgayTao,NgayCapNhat
FROM dbo.NhaCungCap
WHERE (@Active=0 OR TrangThai=1)
  AND (@Q=N'' OR TenNhaCungCap LIKE @Like OR MaNhaCungCap LIKE @Like
       OR ISNULL(SoDienThoai,N'') LIKE @Like OR ISNULL(Email,N'') LIKE @Like)
ORDER BY TrangThai DESC, TenNhaCungCap",cn))
            {
                cmd.Parameters.AddWithValue("@Active",onlyActive ? 1 : 0);
                cmd.Parameters.AddWithValue("@Q", (search ?? "").Trim());
                cmd.Parameters.AddWithValue("@Like", "%"+(search ?? "").Trim().Replace("[","[[]").Replace("%","[%]").Replace("_","[_]")+"%");
                using (var da = new SqlDataAdapter(cmd)) da.Fill(table);
            }
            return table;
        }

        public NhaCungCap LayTheoId(int id)
        {
            var table = TimKiem("");
            foreach(DataRow r in table.Rows) if(Convert.ToInt32(r["Id"])==id) return Map(r);
            return null;
        }
        private static NhaCungCap Map(DataRow r)
        {
            Func<string,string> val = key => r[key] == DBNull.Value ? null : Convert.ToString(r[key]);
            return new NhaCungCap { Id=Convert.ToInt32(r["Id"]),MaNhaCungCap=val("MaNhaCungCap"),TenNhaCungCap=val("TenNhaCungCap"),
                DiaChi=val("DiaChi"),SoDienThoai=val("SoDienThoai"),Email=val("Email"),GhiChu=val("GhiChu"),TrangThai=Convert.ToBoolean(r["TrangThai"]) };
        }
        public OperationResult Luu(NhaCungCap value)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            { cn.Open(); using(var tx=cn.BeginTransaction(IsolationLevel.Serializable))
                try
                {
                    int id = value.Id;
                    bool active;
                    if (CrudDAL.FindCatalogName(cn, tx, "NhaCungCap", value.TenNhaCungCap, id, out active).HasValue)
                        return OperationResult.Fail(active ? "Tên nhà cung cấp đã tồn tại." :
                            "Tên nhà cung cấp đã tồn tại và đang ngừng sử dụng. Vui lòng kiểm tra hoặc kích hoạt lại mục cũ.", "TenNhaCungCap");
                    if(id>0)
                    {
                        using(var cmd=new SqlCommand(@"UPDATE dbo.NhaCungCap SET TenNhaCungCap=@Ten,DiaChi=@DiaChi,
SoDienThoai=@Phone,Email=@Email,GhiChu=@Note,NgayCapNhat=SYSDATETIME() WHERE Id=@Id",cn,tx))
                        {Add(cmd,value);cmd.Parameters.AddWithValue("@Id",id);if(cmd.ExecuteNonQuery()==0)throw new InvalidOperationException("Không tìm thấy nhà cung cấp.");}
                        // No update to historic receipt snapshot is needed: reads use the FK name.
                    }
                    else
                    {
                        using(var cmd=new SqlCommand(@"SELECT ISNULL(MAX(TRY_CONVERT(BIGINT,SUBSTRING(MaNhaCungCap,4,27))),0)
FROM dbo.NhaCungCap WITH(UPDLOCK,HOLDLOCK) WHERE MaNhaCungCap LIKE N'NCC[0-9]%'",cn,tx))
                        { long next=Convert.ToInt64(cmd.ExecuteScalar())+1;
                          if(next>999999)throw new InvalidOperationException("Dải mã NCC đã hết.");
                          value.MaNhaCungCap="NCC"+next.ToString("000000"); }
                        using(var cmd=new SqlCommand(@"INSERT dbo.NhaCungCap(MaNhaCungCap,TenNhaCungCap,DiaChi,SoDienThoai,Email,GhiChu)
OUTPUT INSERTED.Id VALUES(@Code,@Ten,@DiaChi,@Phone,@Email,@Note)",cn,tx))
                        {Add(cmd,value);cmd.Parameters.AddWithValue("@Code",value.MaNhaCungCap);id=Convert.ToInt32(cmd.ExecuteScalar());}
                    }
                    tx.Commit();return new OperationResult {Success=true,Code=id.ToString(),Message=value.Id>0?"Đã cập nhật nhà cung cấp.":"Đã thêm nhà cung cấp."};
                }
                catch(SqlException ex) when(ex.Number==2601||ex.Number==2627)
                {tx.Rollback();return OperationResult.Fail("Mã hoặc tên nhà cung cấp đã tồn tại.", "TenNhaCungCap");}
                catch(Exception ex){tx.Rollback();return OperationResult.Fail("Không thể lưu nhà cung cấp: "+ex.Message);}
            }
        }
        public OperationResult DoiTrangThai(int id, bool active)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            using(var cmd=new SqlCommand("UPDATE dbo.NhaCungCap SET TrangThai=@Active,NgayCapNhat=SYSDATETIME() WHERE Id=@Id",cn))
            {cmd.Parameters.AddWithValue("@Id",id);cmd.Parameters.AddWithValue("@Active",active);cn.Open();
                return cmd.ExecuteNonQuery()==0?OperationResult.Fail("Không tìm thấy nhà cung cấp."):
                    OperationResult.Ok(active?"Đã kích hoạt nhà cung cấp.":"Đã ngừng sử dụng nhà cung cấp. Phiếu nhập cũ vẫn được bảo toàn.");}
        }
        public bool DaDuocSuDung(int id)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi())
            using(var cmd=new SqlCommand("SELECT COUNT(*) FROM dbo.PhieuNhapSach WHERE NhaCungCapId=@Id",cn))
            {cmd.Parameters.AddWithValue("@Id",id);cn.Open();return Convert.ToInt32(cmd.ExecuteScalar())>0;}
        }
        private static void Add(SqlCommand cmd,NhaCungCap n)
        {
            Func<string,object> value = text => string.IsNullOrWhiteSpace(text)?(object)DBNull.Value:text;
            cmd.Parameters.AddWithValue("@Ten",n.TenNhaCungCap);
            cmd.Parameters.AddWithValue("@DiaChi",value(n.DiaChi));cmd.Parameters.AddWithValue("@Phone",value(n.SoDienThoai));
            cmd.Parameters.AddWithValue("@Email",value(n.Email));cmd.Parameters.AddWithValue("@Note",value(n.GhiChu));
        }

        // Called from the existing receipt transaction. Locks the row and rejects an inactive supplier
        // for new receipts or when changing to a different supplier.
        public static string ValidateReceiptSupplier(SqlConnection cn, SqlTransaction tx, int supplierId, int? receiptId)
        {
            using(var cmd=new SqlCommand(@"SELECT TenNhaCungCap,TrangThai FROM dbo.NhaCungCap WITH(UPDLOCK,HOLDLOCK) WHERE Id=@Id",cn,tx))
            {cmd.Parameters.AddWithValue("@Id",supplierId);using(var rd=cmd.ExecuteReader())
                {if(!rd.Read())throw new InvalidOperationException("Vui lòng chọn nhà cung cấp hợp lệ.");
                 string name=rd.GetString(0);bool active=rd.GetBoolean(1);
                 rd.Close();
                 if(!active)
                 {
                     if(!receiptId.HasValue)throw new InvalidOperationException("Nhà cung cấp đã ngừng sử dụng.");
                     using(var check=new SqlCommand("SELECT COUNT(*) FROM dbo.PhieuNhapSach WHERE Id=@Receipt AND NhaCungCapId=@Id",cn,tx))
                     {check.Parameters.AddWithValue("@Receipt",receiptId.Value);check.Parameters.AddWithValue("@Id",supplierId);
                         if(Convert.ToInt32(check.ExecuteScalar())==0)throw new InvalidOperationException("Chỉ được giữ nhà cung cấp đã ngừng sử dụng trên phiếu cũ, không được chọn mới.");}
                 }
                 if(receiptId.HasValue)
                     using(var snapshot=new SqlCommand("SELECT NhaCungCap FROM dbo.PhieuNhapSach WHERE Id=@Receipt AND NhaCungCapId=@Id",cn,tx))
                     {snapshot.Parameters.AddWithValue("@Receipt",receiptId.Value);snapshot.Parameters.AddWithValue("@Id",supplierId);
                      var old=snapshot.ExecuteScalar();if(old!=null&&old!=DBNull.Value&&!string.IsNullOrWhiteSpace(Convert.ToString(old)))return Convert.ToString(old);}
                 return name;
                }}
        }
    }
}
