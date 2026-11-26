using System;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using QLThuVien.DAL.CoSoDuLieu;

namespace QLThuVien.DAL.DungChung
{
    // Optimistic form snapshot; uses existing values, requires no database column.
    internal static class DauVetBanGhi
    {
        internal static string Read(string table, int id)
        {
            using(var cn=KetNoiCSDLHelper.TaoKetNoi()) { cn.Open(); return Read(cn,null,table,id); }
        }
        internal static string Read(SqlConnection cn, SqlTransaction tx, string table, int id)
        {
            string[] queries;
            switch(table)
            {
                case "BanSach": queries=new[]{"SELECT * FROM dbo.BanSach WHERE Id=@Id FOR XML RAW"}; break;
                case "DauSach": queries=new[]{
                    "SELECT * FROM dbo.DauSach WHERE Id=@Id FOR XML RAW,BINARY BASE64",
                    "SELECT * FROM dbo.DauSach_TheLoai WHERE DauSachId=@Id ORDER BY TheLoaiId FOR XML RAW",
                    "SELECT * FROM dbo.DauSach_TacGia WHERE DauSachId=@Id ORDER BY TacGiaId FOR XML RAW",
                    "SELECT * FROM dbo.DauSach_TuKhoa WHERE DauSachId=@Id ORDER BY TuKhoaId FOR XML RAW"}; break;
                case "ViTriSach": queries=new[]{"SELECT * FROM dbo.ViTriSach WHERE Id=@Id FOR XML RAW"}; break;
                case "PhieuNhapSach": queries=new[]{
                    "SELECT * FROM dbo.PhieuNhapSach WHERE Id=@Id FOR XML RAW",
                    "SELECT * FROM dbo.ChiTietPhieuNhap WHERE PhieuNhapSachId=@Id ORDER BY Id FOR XML RAW"}; break;
                case "PhieuMuon": queries=new[]{
                    "SELECT * FROM dbo.PhieuMuon WHERE Id=@Id FOR XML RAW",
                    "SELECT * FROM dbo.ChiTietPhieuMuon WHERE PhieuMuonId=@Id ORDER BY Id FOR XML RAW"}; break;
                default: throw new ArgumentException("Dữ liệu snapshot không hợp lệ.");
            }
            var content=new StringBuilder();
            foreach(string sql in queries)
                using(var q=new SqlCommand(sql,cn,tx))
                {
                    q.Parameters.Add("@Id",SqlDbType.Int).Value=id;
                    using(var rd=q.ExecuteReader())while(rd.Read())content.Append(Convert.ToString(rd[0]));
                    content.Append('\n');
                }
            using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(content.ToString())));
        }
        internal static void Check(SqlConnection cn, SqlTransaction tx, string table, int id, string expected)
        {
            if(string.IsNullOrEmpty(expected)||Read(cn,tx,table,id)!=expected)
                throw new InvalidOperationException("Dữ liệu đã thay đổi từ khi mở form. Vui lòng tải lại trước khi lưu để tránh ghi đè thay đổi của nhân viên khác.");
        }
    }
}
