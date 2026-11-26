using System.Data;

namespace QLThuVien.ET.DungChung
{
    /// <summary>
    /// Kết quả phân trang dùng cho các màn danh sách DataTable hiện hữu.
    /// PageNumber bắt đầu từ 1; khi không có dữ liệu PageNumber = 0, TotalPages = 0.
    /// </summary>
    public class PagedDataTableResult
    {
        public DataTable Items { get; set; }
        public int TotalItems { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages { get; set; }

        public PagedDataTableResult()
        {
            Items = new DataTable();
            PageSize = 20;
        }
    }
}
