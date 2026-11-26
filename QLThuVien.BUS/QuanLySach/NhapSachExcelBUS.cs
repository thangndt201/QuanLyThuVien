using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.BUS.QuanLySach
{
    /// <summary>Nhập sách nhanh từ Excel: mỗi nhà cung cấp trong file tạo thành một phiếu nhập.</summary>
    public sealed class NhapSachExcelBUS
    {
        public const int MaxRows = 1000;
        public const int MaxQuantity = 1000;
        public const decimal MaxPrice = 1000000000m;

        private readonly DauSachDAL _books = new DauSachDAL();
        private readonly NhaCungCapDAL _suppliers = new NhaCungCapDAL();
        private readonly QuanLySachBUS _flow = new QuanLySachBUS();

        private sealed class BookRef { public int Id; public string Isbn; public string Title; public bool Active; }
        private sealed class SupplierRef { public int Id; public string Name; public bool Active; }
        private sealed class Lookups
        {
            public readonly Dictionary<string, BookRef> ByIsbn = new Dictionary<string, BookRef>(StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, List<BookRef>> ByTitle = new Dictionary<string, List<BookRef>>();
            public readonly Dictionary<string, SupplierRef> Suppliers = new Dictionary<string, SupplierRef>();
        }

        private static string Clean(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : Regex.Replace(value.Trim(), @"\s+", " ");
        }

        private Lookups LoadLookups()
        {
            var lk = new Lookups();
            foreach (DataRow r in _books.LayDauSachChoNhapExcel().Rows)
            {
                var book = new BookRef
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Isbn = r["ISBN"] == DBNull.Value ? null : DauSachBUS.NormalizeIsbn(Convert.ToString(r["ISBN"])),
                    Title = Convert.ToString(r["TieuDe"]),
                    Active = Convert.ToBoolean(r["TrangThai"])
                };
                if (!string.IsNullOrEmpty(book.Isbn) && !lk.ByIsbn.ContainsKey(book.Isbn)) lk.ByIsbn[book.Isbn] = book;
                var key = DauSachBUS.Plain(book.Title);
                List<BookRef> list;
                if (!lk.ByTitle.TryGetValue(key, out list)) { list = new List<BookRef>(); lk.ByTitle[key] = list; }
                list.Add(book);
            }
            foreach (DataRow r in _suppliers.TimKiem("", false).Rows)
            {
                var s = new SupplierRef { Id = Convert.ToInt32(r["Id"]), Name = Convert.ToString(r["TenNhaCungCap"]), Active = Convert.ToBoolean(r["TrangThai"]) };
                var byName = DauSachBUS.Plain(s.Name);
                if (byName.Length > 0 && !lk.Suppliers.ContainsKey(byName)) lk.Suppliers[byName] = s;
                var byCode = DauSachBUS.Plain(Convert.ToString(r["MaNhaCungCap"]));
                if (byCode.Length > 0 && !lk.Suppliers.ContainsKey(byCode)) lk.Suppliers[byCode] = s;
            }
            return lk;
        }

        private static bool TryParseMoney(string raw, out decimal value)
        {
            value = 0;
            var s = Regex.Replace(raw.ToLowerInvariant(), @"(vnđ|vnd|đ|₫|\s)", "");
            if (Regex.IsMatch(s, @"^\d{1,3}([.,]\d{3})+$")) s = s.Replace(".", "").Replace(",", "");
            else s = s.Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
        }

        private string KiemTraDong(NhapSachImportRow row, Lookups lk, Dictionary<string, int> seen, NhapSachImportCheck check, out bool skipped)
        {
            skipped = false;
            string isbnRaw = (row.ISBN ?? "").Trim();
            string title = Clean(row.TieuDe);
            if (isbnRaw.Length == 0 && title.Length == 0) return "Thiếu ISBN hoặc Tiêu đề để xác định đầu sách.";

            BookRef book;
            if (isbnRaw.Length > 0)
            {
                var isbn = DauSachBUS.FixIsbn(isbnRaw);
                if (isbn == null || !lk.ByIsbn.TryGetValue(isbn, out book))
                    return "Không tìm thấy đầu sách có ISBN " + (isbn ?? isbnRaw) + ". Hãy nhập đầu sách trước.";
            }
            else
            {
                List<BookRef> found;
                if (!lk.ByTitle.TryGetValue(DauSachBUS.Plain(title), out found))
                    return "Không tìm thấy đầu sách \"" + title + "\". Hãy nhập đầu sách trước hoặc ghi ISBN.";
                if (found.Count > 1) return "Có " + found.Count + " đầu sách trùng tên \"" + title + "\", hãy ghi ISBN.";
                book = found[0];
            }
            check.TieuDe = book.Title;
            check.ISBN = book.Isbn ?? "";
            check.DauSachId = book.Id;
            if (!book.Active) return "Đầu sách đã ngừng sử dụng.";

            string supplierText = Clean(row.NhaCungCap);
            if (supplierText.Length == 0) return "Thiếu nhà cung cấp.";
            SupplierRef supplier;
            if (!lk.Suppliers.TryGetValue(DauSachBUS.Plain(supplierText), out supplier))
                return "Nhà cung cấp \"" + supplierText + "\" chưa có trong Danh mục.";
            check.NhaCungCap = supplier.Name;
            check.NhaCungCapId = supplier.Id;
            if (!supplier.Active) return "Nhà cung cấp \"" + supplier.Name + "\" đã ngừng sử dụng.";

            string q = (row.SoLuong ?? "").Trim();
            if (q.Length == 0) return "Thiếu số lượng.";
            decimal qty;
            if (!decimal.TryParse(q, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out qty) || qty != Math.Truncate(qty) || qty <= 0)
                return "Số lượng \"" + q + "\" không hợp lệ (phải là số nguyên lớn hơn 0).";
            if (qty > MaxQuantity) return "Số lượng tối đa " + MaxQuantity + " cho mỗi dòng.";
            check.SoLuongSo = (int)qty;
            check.SoLuong = check.SoLuongSo.ToString(CultureInfo.InvariantCulture);

            decimal price = 0;
            string p = (row.DonGia ?? "").Trim();
            if (p.Length > 0)
            {
                if (!TryParseMoney(p, out price)) return "Đơn giá \"" + p + "\" không hợp lệ.";
                if (price < 0) return "Đơn giá không được âm.";
                if (price > MaxPrice) return "Đơn giá quá lớn (tối đa 1.000.000.000 đ).";
                price = Math.Round(price, 2);
            }
            else check.GhiChu = "Đơn giá để trống, tính 0 đ.";
            check.DonGiaSo = price;
            check.DonGia = price.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " đ";

            var key = supplier.Id + "|" + book.Id;
            int firstRow;
            if (seen.TryGetValue(key, out firstRow))
            {
                skipped = true;
                return "Trùng với dòng " + firstRow + " (cùng đầu sách, cùng nhà cung cấp), bỏ qua.";
            }
            seen[key] = row.RowNumber;
            return null;
        }

        /// <summary>Xem trước: kiểm tra toàn bộ dòng Excel nhưng chưa ghi gì vào cơ sở dữ liệu.</summary>
        public List<NhapSachImportCheck> KiemTra(IList<NhapSachImportRow> rows)
        {
            var access = XacThucBUS.CheckBusinessPermission("NHAPSACH_QUANLY");
            if (!access.Success) throw new InvalidOperationException(access.Message);
            var list = new List<NhapSachImportCheck>();
            if (rows == null || rows.Count == 0) return list;
            if (rows.Count > MaxRows) throw new InvalidOperationException("Mỗi lần chỉ nhập tối đa " + MaxRows + " dòng. Hãy chia nhỏ file.");
            var lookups = LoadLookups();
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                var check = new NhapSachImportCheck
                {
                    Stt = list.Count + 1,
                    RowNumber = row.RowNumber,
                    ISBN = (row.ISBN ?? "").Trim(),
                    TieuDe = Clean(row.TieuDe),
                    NhaCungCap = Clean(row.NhaCungCap),
                    SoLuong = (row.SoLuong ?? "").Trim(),
                    DonGia = (row.DonGia ?? "").Trim(),
                    Dong = row
                };
                bool skipped; string problem;
                try { problem = KiemTraDong(row, lookups, seen, check, out skipped); }
                catch (Exception ex) { Trace.TraceError("Kiểm tra dòng nhập sách " + row.RowNumber + ": " + ex); problem = "Lỗi hệ thống khi kiểm tra dòng này."; skipped = false; }
                check.TrangThai = problem == null ? "Hợp lệ" : (skipped ? "Bỏ qua" : "Lỗi");
                check.GhiChu = problem ?? check.GhiChu ?? "";
                list.Add(check);
            }
            return list;
        }

        /// <summary>Kiểm tra lại phía máy chủ rồi tạo phiếu nhập (mỗi nhà cung cấp một phiếu).</summary>
        public NhapSachImportResult Luu(IList<NhapSachImportRow> rows)
        {
            var result = new NhapSachImportResult();
            var access = XacThucBUS.CheckBusinessPermission("NHAPSACH_QUANLY");
            if (!access.Success) { result.Message = access.Message; return result; }
            if (rows == null || rows.Count == 0) { result.Message = "Không có dòng hợp lệ để lưu."; return result; }
            List<NhapSachImportCheck> checks;
            try { checks = KiemTra(rows); }
            catch (InvalidOperationException ex) { result.Message = ex.Message; return result; }
            result.Total = checks.Count;
            foreach (var c in checks.Where(x => !x.HopLe))
                result.Issues.Add(new DauSachImportError { RowNumber = c.RowNumber, TieuDe = c.TieuDe, Skipped = c.TrangThai == "Bỏ qua", Message = c.GhiChu });

            foreach (var group in checks.Where(x => x.HopLe).GroupBy(x => x.NhaCungCapId))
            {
                var items = group.ToList();
                var draft = new PhieuNhapDraft { NhaCungCapId = group.Key, GhiChu = "Nhập nhanh từ file Excel." };
                foreach (var c in items) draft.ChiTiet.Add(new NhapSachItem { DauSachId = c.DauSachId, SoLuong = c.SoLuongSo, DonGia = c.DonGiaSo });
                OperationResult saved;
                try { saved = _flow.TaoPhieuNhap(draft); }
                catch (Exception ex) { Trace.TraceError("Tạo phiếu nhập từ Excel: " + ex); saved = OperationResult.Fail("Lỗi hệ thống khi tạo phiếu nhập."); }
                if (saved.Success)
                {
                    string code = saved.Code; int id;
                    if (int.TryParse(saved.Code, out id))
                    {
                        result.PhieuIds.Add(id);
                        var created = _flow.LayPhieuNhapDraft(id);
                        if (created != null && !string.IsNullOrEmpty(created.MaPhieuNhap)) code = created.MaPhieuNhap;
                    }
                    result.PhieuCodes.Add(code);
                    foreach (var c in items) { result.SavedRows++; result.PhieuTheoDong[c.RowNumber] = code; }
                }
                else
                {
                    foreach (var c in items)
                        result.Issues.Add(new DauSachImportError { RowNumber = c.RowNumber, TieuDe = c.TieuDe, Message = saved.Message });
                }
            }
            return result;
        }
    }
}
