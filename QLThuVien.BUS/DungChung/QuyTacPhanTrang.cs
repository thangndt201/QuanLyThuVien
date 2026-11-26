namespace QLThuVien.BUS.DungChung
{
    internal static class QuyTacPhanTrang
    {
        public static int NormalizePageNumber(int pageNumber)
        {
            return pageNumber < 1 ? 1 : pageNumber;
        }

        public static int NormalizePageSize(int pageSize)
        {
            return pageSize == 20 || pageSize == 50 || pageSize == 100 ? pageSize : 20;
        }
    }
}
