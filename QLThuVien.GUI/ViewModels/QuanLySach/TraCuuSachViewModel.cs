using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Threading.Tasks;
using QLThuVien.BUS.DungChung;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.GUI.ViewModels.QuanLySach
{
    // Presentation facade for the existing code-built Views. Business policies stay in BUS.
    public class TraCuuSachViewModel
    {
        private readonly LibraryBUS _library = new LibraryBUS();
        private readonly DauSachBUS _books = new DauSachBUS();

        public DataTable LayCatalog() { return _library.TraCuuSachDungChung(string.Empty); }
        public Task<DataTable> LayCatalogAsync() { return RunDbAsync("TraCuuSach catalog", LayCatalog); }
        public PagedDataTableResult LayCatalogPage(string search,int? genre,int? author,int availability,int pageNumber,int pageSize) { return _library.TraCuuSachDungChungPage(search,genre,author,availability,pageNumber,pageSize); }
        public Task<PagedDataTableResult> LayCatalogPageAsync(string search,int? genre,int? author,int availability,int pageNumber,int pageSize) { return RunDbAsync("TraCuuSach page",()=>LayCatalogPage(search,genre,author,availability,pageNumber,pageSize)); }
        public List<LookupItem> LayTheLoai() { return SachLookupCache.Get("TheLoai", _books.LayTheLoai); }
        public List<LookupItem> LayTacGia() { return SachLookupCache.Get("TacGia", _books.LayTacGia); }
        public Task<List<LookupItem>> LayTheLoaiAsync() { return RunDbAsync("Lookup TheLoai", LayTheLoai); }
        public Task<List<LookupItem>> LayTacGiaAsync() { return RunDbAsync("Lookup TacGia", LayTacGia); }
        public DauSachEditModel LayDauSach(int id) { return _books.Lay(id); }
        public DataTable LayChiTietCongKhai(int id) { return _library.LayChiTietSachCongKhai(id); }
        public DataTable LayViTriCongKhai(int id) { return _library.LayViTriSachCongKhai(id); }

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
