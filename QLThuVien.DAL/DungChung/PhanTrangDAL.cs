using System;
using System.Data;
using System.Data.SqlClient;
using QLThuVien.DAL.CoSoDuLieu;
using QLThuVien.ET.DungChung;

namespace QLThuVien.DAL.DungChung
{
    internal static class PhanTrangDAL
    {
        public static PagedDataTableResult Query(string countSql, string dataSql, int pageNumber, int pageSize, params SqlParameter[] parameters)
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize <= 0) pageSize = 20;

            using (var cn = KetNoiCSDLHelper.TaoKetNoi())
            {
                cn.Open();
                int total;
                using (var count = new SqlCommand(countSql, cn))
                {
                    AddClonedParameters(count, parameters);
                    total = Convert.ToInt32(count.ExecuteScalar());
                }

                int totalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
                int effectivePage = totalPages == 0 ? 1 : Math.Min(pageNumber, totalPages);
                int offset = (effectivePage - 1) * pageSize;

                var table = new DataTable();
                using (var data = new SqlCommand(dataSql, cn))
                using (var da = new SqlDataAdapter(data))
                {
                    AddClonedParameters(data, parameters);
                    data.Parameters.Add("@Offset", SqlDbType.Int).Value = offset;
                    data.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
                    da.Fill(table);
                }

                return new PagedDataTableResult
                {
                    Items = table,
                    TotalItems = total,
                    PageNumber = total == 0 ? 0 : effectivePage,
                    PageSize = pageSize,
                    TotalPages = totalPages
                };
            }
        }

        public static string ContainsPattern(string value)
        {
            string text = (value ?? string.Empty).Replace("~", "~~").Replace("%", "~%").Replace("_", "~_").Replace("[", "~[");
            return "%" + text + "%";
        }

        private static void AddClonedParameters(SqlCommand command, SqlParameter[] parameters)
        {
            if (parameters == null) return;
            foreach (var source in parameters)
            {
                if (source == null) continue;
                var clone = (SqlParameter)((ICloneable)source).Clone();
                clone.Value = source.Value ?? DBNull.Value;
                command.Parameters.Add(clone);
            }
        }
    }
}
