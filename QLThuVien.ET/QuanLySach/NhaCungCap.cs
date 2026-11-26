namespace QLThuVien.ET.QuanLySach
{
    public sealed class NhaCungCap
    {
        public int Id { get; set; }
        public string MaNhaCungCap { get; set; }
        public string TenNhaCungCap { get; set; }
        public string DiaChi { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public string GhiChu { get; set; }
        public bool TrangThai { get; set; } = true;
    }
}
