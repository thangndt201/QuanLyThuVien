using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Collections.Generic;
using System.Data;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.ET.QuanTriHeThong;

namespace QLThuVien.DAL.QuanTriHeThong
{
    public static class QuyDinhDAL
    {
        public static List<QuyDinhThuVien> LayTatCa()
        {
            var items = new List<QuyDinhThuVien>();
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd = new SqlCommand("SELECT MaQuyDinh,GiaTri,NgayCapNhat FROM dbo.QuyDinhThuVien", cn))
            {
                cn.Open();
                using (var reader = cmd.ExecuteReader())
                    while (reader.Read())
                        items.Add(new QuyDinhThuVien { Ma = reader.GetString(0), GiaTri = reader.GetString(1), NgayCapNhat = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2) });
            }
            return items;
        }

        public static void Luu(IEnumerable<QuyDinhThuVien> items, int nguoiDungId)
        {
            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        foreach (var item in items)
                        {
                            using (var check = new SqlCommand("SELECT GiaTri FROM dbo.QuyDinhThuVien WITH (UPDLOCK,HOLDLOCK) WHERE MaQuyDinh=@ma", cn, tx))
                            {
                                check.Parameters.AddWithValue("@ma", item.Ma);
                                var value = check.ExecuteScalar();
                                if ((value != null) != item.DaTonTai || (item.DaTonTai && Convert.ToString(value) != item.GiaTriBanDau))
                                    throw new InvalidOperationException("Quy định đã được cập nhật ở nơi khác. Hãy tải lại trước khi lưu.");
                            }
                            using (var cmd = new SqlCommand(@"UPDATE dbo.QuyDinhThuVien SET GiaTri=@v,NguoiCapNhatId=@u,NgayCapNhat=GETDATE() WHERE MaQuyDinh=@ma;
IF @@ROWCOUNT=0 INSERT INTO dbo.QuyDinhThuVien(MaQuyDinh,GiaTri,MoTa,KieuDuLieu,NguoiCapNhatId) VALUES(@ma,@v,@m,@k,@u);", cn, tx))
                            {
                                cmd.Parameters.AddWithValue("@ma", item.Ma);
                                cmd.Parameters.AddWithValue("@v", item.GiaTri);
                                cmd.Parameters.AddWithValue("@u", nguoiDungId);
                                cmd.Parameters.AddWithValue("@m", item.MoTa);
                                cmd.Parameters.AddWithValue("@k", item.KieuDuLieu);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }
        public static string Lay(string ma, string macDinh)
        {
            try
            {
                using(var cn=KetNoiCSDLHelper.TaoKetNoi()) using(var cmd=new SqlCommand("SELECT TOP 1 GiaTri FROM QuyDinhThuVien WHERE MaQuyDinh=@m",cn))
                { cmd.Parameters.AddWithValue("@m",ma); cn.Open(); var x=cmd.ExecuteScalar(); return x==null?macDinh:Convert.ToString(x); }
            } catch { return macDinh; }
        }
        // Chỉ 4 mã mới được phép fallback khi chưa có dòng (DB cũ chưa bổ sung).
        // Giá trị đã tồn tại nhưng hỏng hoặc lỗi kết nối không được che bằng default.
        public static int LayIntMoi(string ma, int macDinh, int min, int max)
        {
            using (var cn=KetNoiCSDLHelper.TaoKetNoi())
            using (var cmd=new SqlCommand("SELECT GiaTri FROM dbo.QuyDinhThuVien WHERE MaQuyDinh=@m",cn))
            {
                cmd.Parameters.AddWithValue("@m",ma);
                cn.Open();
                var raw=cmd.ExecuteScalar();
                if(raw==null) return macDinh;
                int value;
                if(!int.TryParse(Convert.ToString(raw),NumberStyles.None,CultureInfo.InvariantCulture,out value) || value<min || value>max)
                    throw new InvalidOperationException("Giá trị quy định "+ma+" không hợp lệ. Vui lòng kiểm tra Quy định thư viện.");
                return value;
            }
        }

        public static int LayInt(string ma, int macDinh) { int x; return int.TryParse(Lay(ma,macDinh.ToString()),out x)?x:macDinh; }
        public static decimal LayDecimal(string ma, decimal macDinh) { decimal x; return decimal.TryParse(Lay(ma,macDinh.ToString(CultureInfo.InvariantCulture)),NumberStyles.Any,CultureInfo.InvariantCulture,out x)?x:macDinh; }
    }
}
