using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading.Tasks;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.BUS.QuanTriHeThong;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.ViewModels.QuanLySach
{
    public class QuanLySachViewModel
    {
        public static void ClearSharedCaches() { SachLookupCache.Clear(); }

        private readonly QuanLySachBUS _flow = new QuanLySachBUS();
        private readonly DauSachBUS _books = new DauSachBUS();
        private readonly HoSoSachBUS _records = new HoSoSachBUS();
        private readonly CrudBUS _catalog = new CrudBUS();

        public DataTable LayDauSachDanhSach(string search, int? genre, int? author, int? status, int? publisher = null, int? keyword = null) { return _flow.LayDauSachDanhSach(search, genre, author, status, publisher, keyword); }
        public Task<DataTable> LayDauSachDanhSachAsync(string search, int? genre, int? author, int? status, int? publisher = null, int? keyword = null) { return RunDbAsync("DauSach list", () => LayDauSachDanhSach(search, genre, author, status, publisher, keyword)); }
        public PagedDataTableResult LayDauSachDanhSachPage(string search,int? genre,int? author,int? status,int? publisher,int? keyword,int pageNumber,int pageSize) { return _flow.LayDauSachDanhSachPage(search,genre,author,status,publisher,keyword,pageNumber,pageSize); }
        public Task<PagedDataTableResult> LayDauSachDanhSachPageAsync(string search,int? genre,int? author,int? status,int? publisher,int? keyword,int pageNumber,int pageSize) { return RunDbAsync("DauSach page",()=>LayDauSachDanhSachPage(search,genre,author,status,publisher,keyword,pageNumber,pageSize)); }
        public DataTable LayDauSachChiTiet(int id) { return _flow.LayDauSachChiTiet(id); }

        public DataTable LayBanSachDanhSach(string search, int? book, int? status, int? position, string condition, int? receipt) { return _flow.LayBanSachDanhSach(search, book, status, position, condition, receipt); }
        public Task<DataTable> LayBanSachDanhSachAsync(string search, int? book, int? status, int? position, string condition, int? receipt) { return RunDbAsync("BanSach list", () => LayBanSachDanhSach(search, book, status, position, condition, receipt)); }
        public PagedDataTableResult LayBanSachDanhSachPage(string search, int? book, int? status, int? position,
            string condition, int? receipt, int pageNumber, int pageSize, bool excludeCancelled = false)
        {
            return _flow.LayBanSachDanhSachPage(search, book, status, position, condition, receipt, pageNumber, pageSize, excludeCancelled);
        }

        public Task<PagedDataTableResult> LayBanSachDanhSachPageAsync(string search, int? book, int? status, int? position,
            string condition, int? receipt, int pageNumber, int pageSize, bool excludeCancelled = false)
        {
            return RunDbAsync("BanSach page", () =>
                LayBanSachDanhSachPage(search, book, status, position, condition, receipt, pageNumber, pageSize, excludeCancelled));
        }
        public DataTable LayBanSachChiTiet(int id) { return _flow.LayBanSachChiTiet(id); }

        public DataTable LayPhieuNhapDanhSach(string search, DateTime? from, DateTime? to) { return _flow.LayPhieuNhapDanhSach(search, from, to); }
        public Task<DataTable> LayPhieuNhapDanhSachAsync(string search, DateTime? from, DateTime? to) { return RunDbAsync("NhapSach list", () => LayPhieuNhapDanhSach(search, from, to)); }
        public PagedDataTableResult LayPhieuNhapDanhSachPage(string search,DateTime? from,DateTime? to,int pageNumber,int pageSize) { return _flow.LayPhieuNhapDanhSachPage(search,from,to,pageNumber,pageSize); }
        public Task<PagedDataTableResult> LayPhieuNhapDanhSachPageAsync(string search,DateTime? from,DateTime? to,int pageNumber,int pageSize) { return RunDbAsync("NhapSach page",()=>LayPhieuNhapDanhSachPage(search,from,to,pageNumber,pageSize)); }
        public DataTable LayTienDoXepViTriPhieuNhap(int id) { return _flow.LayTienDoXepViTriPhieuNhap(id); }
        public DataTable LayPhieuNhapChiTiet(int id) { return _flow.LayPhieuNhapChiTiet(id); }
        public List<string> LayKhuVucDaChuanHoa() { return _flow.LayKhuVucDaChuanHoa(); }
        public static string ChuanHoaKhuVuc(string value) { return QuanLySachBUS.ChuanHoaKhuVuc(value); }

        public OperationResult CapNhatBanSach(int id, string barcode, int? position, string condition, string note)
        {
            var result = _flow.CapNhatBanSach(id, barcode, position, condition, note);
            if (result.Success) ModuleCacheState.Invalidate("BanSach", "DauSach", "TraCuuSach");
            return result;
        }
        public OperationResult CapNhatBanSach(int id, string barcode, int? position, string condition, string note, string expectedSnapshot)
        {
            var result = _flow.CapNhatBanSach(id, barcode, position, condition, note, expectedSnapshot);
            if (result.Success) ModuleCacheState.Invalidate("BanSach", "DauSach", "TraCuuSach");
            return result;
        }
        public List<ViTriSachLookupItem> LayViTriChoXep() { return _flow.LayViTriChoXep(); }
        public OperationResult CapNhatGhiChuBanDangMuon(int id, string ghiChu, string expectedSnapshot)
        { return new HoSoSachBUS().UpdateBorrowedCopyNote(id, ghiChu, expectedSnapshot); }
        public OperationResult XepViTriHangLoat(int phieuNhapId, IList<int> banSachIds, int viTriSachId)
        {
            var result = _flow.XepViTriHangLoat(phieuNhapId, banSachIds, viTriSachId);
            if (result.Success) ModuleCacheState.Invalidate("BanSach", "DauSach", "TraCuuSach", "KeSach", "NhapSach");
            return result;
        }
        public OperationResult XepViTriBanSach(int banSachId, int viTriSachId)
        {
            var result = _flow.XepViTriBanSach(banSachId, viTriSachId);
            if (result.Success) ModuleCacheState.Invalidate("BanSach", "DauSach", "TraCuuSach", "KeSach");
            return result;
        }

        public OperationResult HuyBanSach(int id,string lyDo,int? nguoiThucHienId)
        {
            var result=_flow.HuyBanSach(id,lyDo,nguoiThucHienId);
            if(result.Success)ModuleCacheState.Invalidate("BanSach","DauSach","TraCuuSach");
            return result;
        }
        public OperationResult DuaVaoSuDungLai(int id,string ghiChu,int? nguoiThucHienId)
        {
            var result=_flow.DuaVaoSuDungLai(id,ghiChu,nguoiThucHienId);
            if(result.Success)ModuleCacheState.Invalidate("BanSach","DauSach","TraCuuSach");
            return result;
        }

        public DateTime LayNgayNhapHienTai() { return _flow.LayNgayNhapHienTai(); }
        public string LayMaPhieuNhapTiepTheo(int year) { return _flow.LayMaPhieuNhapTiepTheo(year); }

        public OperationResult TaoPhieuNhap(PhieuNhapDraft draft)
        {
            var result = _flow.TaoPhieuNhap(draft);
            if (result.Success) ModuleCacheState.Invalidate("NhapSach", "BanSach", "DauSach", "TraCuuSach");
            return result;
        }
        private readonly NhaCungCapBUS _supplierCatalog=new NhaCungCapBUS();
        public DataTable LayNhaCungCap(string search="", bool activeOnly=false) { return _supplierCatalog.TimKiem(search,activeOnly); }
        public Task<DataTable> LayNhaCungCapAsync(string search="",bool activeOnly=false) { return RunDbAsync("Supplier master",()=>LayNhaCungCap(search,activeOnly)); }
        public OperationResult LuuNhaCungCap(NhaCungCap model) { return _supplierCatalog.Luu(model); }
        public OperationResult DoiTrangThaiNhaCungCap(int id,bool active) { return _supplierCatalog.DoiTrangThai(id,active); }
        public List<string> LayNhaCungCapDaSuDung() { return _flow.LayNhaCungCapDaSuDung(); }
        public Task<List<string>> LayNhaCungCapDaSuDungAsync() { return RunDbAsync("Supplier suggestions",LayNhaCungCapDaSuDung); }
        public bool CoTheChinhSuaPhieuNhap(int id) { return _flow.CoTheChinhSuaPhieuNhap(id); }
        public PhieuNhapDraft LayPhieuNhapDraft(int id) { return _flow.LayPhieuNhapDraft(id); }
        public OperationResult CapNhatPhieuNhap(PhieuNhapDraft draft)
        {
            var result=_flow.CapNhatPhieuNhap(draft);
            if(result.Success)ModuleCacheState.Invalidate("NhapSach","BanSach","DauSach","TraCuuSach");
            return result;
        }
        public DataTable LayViTriSachDanhSach(string search,int? tang,int? trangThai) { return _flow.LayViTriSachDanhSach(search,tang,trangThai); }
        public Task<DataTable> LayViTriSachDanhSachAsync(string search,int? tang,int? trangThai) { return RunDbAsync("ViTriSach list",()=>LayViTriSachDanhSach(search,tang,trangThai)); }
        public ViTriSachEditModel LayViTriSach(int id) { return _flow.LayViTriSach(id); }
        public OperationResult LuuViTriSach(ViTriSachEditModel model)
        {
            var result=_flow.LuuViTriSach(model);
            if(result.Success){SachLookupCache.Invalidate("ViTriSach");ModuleCacheState.Invalidate("KeSach","BanSach","DauSach","TraCuuSach");}
            return result;
        }
        public OperationResult DoiTrangThaiViTriSach(int id,bool active)
        {
            var result=_flow.DoiTrangThaiViTriSach(id,active);
            if(result.Success){SachLookupCache.Invalidate("ViTriSach");ModuleCacheState.Invalidate("KeSach","BanSach","DauSach","TraCuuSach");}
            return result;
        }
        public List<LookupItem> LayTatCaViTriLookup() { return _flow.LayTatCaViTriLookup(); }
        public Task<List<LookupItem>> LayTatCaViTriLookupAsync() { return RunDbAsync("Lookup all ViTriSach", LayTatCaViTriLookup); }
        public List<ViTriBanCoSanDto> LayViTriBanCoSanTheoDauSach(int dauSachId) { return _flow.LayViTriBanCoSanTheoDauSach(dauSachId); }
        public static string TaoMaViTriPreview(string khuVuc,int? tang,int? dayKe,int? soKe,int? soNgan) { return QuanLySachBUS.TaoMaViTriPreview(khuVuc,tang,dayKe,soKe,soNgan); }

        public List<LookupItem> LayViTriHoatDong() { return SachLookupCache.Get("ViTriSach", _flow.LayViTriHoatDong); }
        public List<LookupItem> LayDauSachHoatDong() { return SachLookupCache.Get("DauSach", _flow.LayDauSachHoatDong); }
        public Task<List<LookupItem>> LayViTriHoatDongAsync() { return RunDbAsync("Lookup ViTriSach", LayViTriHoatDong); }
        public Task<List<LookupItem>> LayDauSachHoatDongAsync() { return RunDbAsync("Lookup DauSach", LayDauSachHoatDong); }

        public List<LookupItem> LayTheLoai() { return SachLookupCache.Get("TheLoai", _books.LayTheLoai); }
        public List<LookupItem> LayTacGia() { return SachLookupCache.Get("TacGia", _books.LayTacGia); }
        public List<LookupItem> LayNhaXuatBan() { return SachLookupCache.Get("NhaXuatBan", _books.LayNhaXuatBan); }
        public List<LookupItem> LayTuKhoa() { return SachLookupCache.Get("TuKhoa", _books.LayTuKhoa); }
        public Task<List<LookupItem>> LayTheLoaiAsync() { return RunDbAsync("Lookup TheLoai", LayTheLoai); }
        public Task<List<LookupItem>> LayTacGiaAsync() { return RunDbAsync("Lookup TacGia", LayTacGia); }
        public Task<List<LookupItem>> LayNhaXuatBanAsync() { return RunDbAsync("Lookup NhaXuatBan", LayNhaXuatBan); }
        public Task<List<LookupItem>> LayTuKhoaAsync() { return RunDbAsync("Lookup TuKhoa", LayTuKhoa); }

        public DauSachEditModel Lay(int id) { return _books.Lay(id); }
        public IDictionary<string, string> ValidateDauSach(DauSachEditModel model) { return _books.ValidateFields(model); }
        public int SoGioChinhSuaPhieuNhap { get { return new QuyDinhBUS().SoGioChinhSuaPhieuNhap; } }
        public OperationResult Luu(DauSachEditModel model)
        {
            var result = _books.Luu(model);
            if (result.Success)
            {
                SachLookupCache.Invalidate("DauSach");
                ModuleCacheState.Invalidate("DauSach", "BanSach", "TraCuuSach");
            }
            return result;
        }

        public Task<List<DauSachImportCheck>> KiemTraDauSachTuExcelAsync(IList<DauSachImportRow> rows)
        {
            return RunDbAsync("DauSach import check", () => _books.KiemTraExcel(rows));
        }

        public Task<DauSachImportResult> NhapDauSachTuExcelAsync(IList<DauSachImportRow> rows)
        {
            return RunDbAsync("DauSach import", () =>
            {
                var result = _books.NhapTuExcel(rows);
                SachLookupCache.Invalidate("DauSach", "TheLoai", "TacGia", "NhaXuatBan", "TuKhoa");
                ModuleCacheState.Invalidate("DanhMuc", "DauSach", "BanSach", "TraCuuSach");
                return result;
            });
        }

        private readonly NhapSachExcelBUS _nhapExcel = new NhapSachExcelBUS();

        public Task<List<NhapSachImportCheck>> KiemTraNhapSachTuExcelAsync(IList<NhapSachImportRow> rows)
        {
            return RunDbAsync("NhapSach excel check", () => _nhapExcel.KiemTra(rows));
        }

        public Task<NhapSachImportResult> NhapSachTuExcelAsync(IList<NhapSachImportRow> rows)
        {
            return RunDbAsync("NhapSach excel save", () =>
            {
                var result = _nhapExcel.Luu(rows);
                ModuleCacheState.Invalidate("NhapSach", "BanSach", "DauSach", "TraCuuSach");
                return result;
            });
        }

        public int ThemTacGia(string name, string bio)
        {
            int id = _books.ThemTacGia(name, bio);
            SachLookupCache.Invalidate("TacGia");
            ModuleCacheState.Invalidate("DanhMuc", "DauSach", "TraCuuSach");
            return id;
        }
        public int ThemNhaXuatBan(string name, string address, string phone, string email)
        {
            int id = _books.ThemNhaXuatBan(name, address, phone, email);
            SachLookupCache.Invalidate("NhaXuatBan");
            ModuleCacheState.Invalidate("DanhMuc", "DauSach", "TraCuuSach");
            return id;
        }
        public int ThemTheLoai(string name, string moTa)
        {
            int id=_flow.ThemTheLoai(name,moTa);
            SachLookupCache.Invalidate("TheLoai");
            ModuleCacheState.Invalidate("DanhMuc","DauSach","TraCuuSach");
            return id;
        }

        public int ThemTuKhoa(string name)
        {
            int id = _books.ThemTuKhoa(name);
            SachLookupCache.Invalidate("TuKhoa");
            ModuleCacheState.Invalidate("DanhMuc", "DauSach", "TraCuuSach");
            return id;
        }
        public bool TonTaiTuKhoa(string name, int except = 0) { return _books.TonTaiTuKhoa(name, except); }


        public List<LookupItem> IncludeSelected(List<LookupItem> active, string table, string nameColumn, IEnumerable<int> selected)
        {
            var wanted = new HashSet<int>(selected ?? new int[0]);
            if (table == "TheLoai" || table == "TacGia" || table == "NhaXuatBan" || table == "TuKhoa")
            {
                // Mục cũ phải hiện theo ID, kể cả khi nằm ngoài danh sách 500 mục gần nhất.
                wanted.Remove(0);
                foreach (var item in active) wanted.Remove(item.Id);
                foreach (int id in wanted)
                    foreach (DataRow item in _records.Detail(table, id).Rows)
                        active.Add(new LookupItem
                        {
                            Id = id, Text = Convert.ToString(item[nameColumn]) +
                                (Convert.ToBoolean(item["TrangThai"]) ? "" : " (ngừng sử dụng)")
                        });
                return active;
            }
            foreach (DataRow row in _catalog.LayDuLieu(table).Rows)
            {
                int id = Convert.ToInt32(row["Id"]);
                if (wanted.Contains(id) && !active.Exists(x => x.Id == id))
                {
                    string text;
                    if (string.Equals(table, "ViTriSach", StringComparison.OrdinalIgnoreCase))
                    {
                        bool standard = row.Table.Columns.Contains("DaChuanHoa") && row["DaChuanHoa"] != DBNull.Value && Convert.ToBoolean(row["DaChuanHoa"]);
                        text = standard
                            ? Convert.ToString(row["MaViTri"]) + " - " + Convert.ToString(row["TenViTri"]) + (row.Table.Columns.Contains("TrangThai") && !Convert.ToBoolean(row["TrangThai"]) ? " (ngừng sử dụng)" : "")
                            : "[Vị trí cũ] " + Convert.ToString(row["MaViTri"]) + " - " + Convert.ToString(row["TenViTri"]);
                    }
                    else text = Convert.ToString(row[nameColumn]) + " (ngừng sử dụng)";
                    active.Add(new LookupItem { Id = id, Text = text });
                }
            }
            return active;
        }

        public OperationResult CanDelete(string table, int id) { return _records.CanDelete(table, id); }
        public OperationResult Delete(string table, int id)
        {
            var result = _records.Delete(table, id);
            if (result.Success) InvalidateCatalog(table);
            return result;
        }
        public OperationResult CanSetActive(string table, int id, bool active) { return _records.CanSetActive(table, id, active); }
        public OperationResult SetActive(string table, int id, bool active)
        {
            var result = _records.SetActive(table, id, active);
            if (result.Success) InvalidateCatalog(table);
            return result;
        }
        public DataTable Detail(string table, int id) { return _records.Detail(table, id); }
        public int RelatedCount(string table, int id) { return _records.RelatedCount(table, id); }
        public DataTable LayDuLieu(string table, string search = "") { return _catalog.LayDuLieu(table, search); }
        public Task<DataTable> LayDuLieuAsync(string table, string search = "") { return RunDbAsync("DanhMuc " + table, () => LayDuLieu(table, search)); }
        public List<ColumnInfo> LayCot(string table) { return _catalog.LayCot(table); }
        public Dictionary<string, List<LookupItem>> LayLuaChon(string table) { return _catalog.LayLuaChon(table); }
        public void Them(string table, Dictionary<string, string> values)
        {
            _records.SaveCatalog(table, null, values);
            InvalidateCatalog(table);
        }
        public void Sua(string table, DataRowView row, Dictionary<string, string> values)
        {
            _records.SaveCatalog(table, row, values);
            InvalidateCatalog(table);
        }

        private static void InvalidateCatalog(string table)
        {
            if (!string.IsNullOrWhiteSpace(table)) SachLookupCache.Invalidate(table);
            if (string.Equals(table, "DauSach", StringComparison.OrdinalIgnoreCase)) SachLookupCache.Invalidate("DauSach");
            ModuleCacheState.Invalidate("DanhMuc", "DauSach", "BanSach", "TraCuuSach");
        }

        private static Task<T> RunDbAsync<T>(string name, Func<T> work)
        {
            return Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                var result = work();
                sw.Stop();
                Trace.WriteLine("[Perf] " + name + ": " + sw.ElapsedMilliseconds + " ms");
                return result;
            });
        }
    }
}
