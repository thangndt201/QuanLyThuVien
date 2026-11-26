using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.GUI.Services.Excel
{
    /// <summary>Đọc file .xlsx (không cần thư viện ngoài) và tạo file Excel mẫu để nhập đầu sách.</summary>
    public static class ExcelImportService
    {
        private sealed class SheetRow { public int Number; public string[] Cells; }

        private static readonly Dictionary<string, string> HeaderAliases = new Dictionary<string, string>
        {
            { "isbn", "ISBN" },
            { "tieude", "TieuDe" }, { "tensach", "TieuDe" }, { "tendausach", "TieuDe" }, { "tieudesach", "TieuDe" },
            { "tacgia", "TacGia" }, { "tentacgia", "TacGia" },
            { "theloai", "TheLoai" }, { "tentheloai", "TheLoai" },
            { "nhaxuatban", "NhaXuatBan" }, { "nxb", "NhaXuatBan" }, { "tennhaxuatban", "NhaXuatBan" },
            { "namxuatban", "NamXuatBan" }, { "namxb", "NamXuatBan" }, { "nam", "NamXuatBan" },
            { "lanxuatban", "LanXuatBan" }, { "lanxb", "LanXuatBan" }, { "taiban", "LanXuatBan" },
            { "ngonngu", "NgonNgu" },
            { "sotrang", "SoTrang" },
            { "mucdo", "MucDo" },
            { "dinhhuongnoidung", "DinhHuong" }, { "dinhhuong", "DinhHuong" },
            { "doituongphuhop", "DoiTuongPhuHop" }, { "doituong", "DoiTuongPhuHop" },
            { "tukhoa", "TuKhoa" },
            { "mota", "MoTa" }, { "tomtat", "MoTa" }
        };

        private static string Plain(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            value = Regex.Replace(value, @"\(.*?\)", "");
            var d = value.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        private static IEnumerable<XElement> Kids(XElement parent, string local)
        {
            return parent.Elements().Where(e => e.Name.LocalName == local);
        }

        private static int ColumnIndex(string cellRef)
        {
            int col = 0;
            foreach (char c in cellRef)
            {
                if (c >= 'A' && c <= 'Z') col = col * 26 + (c - 'A' + 1);
                else if (c >= 'a' && c <= 'z') col = col * 26 + (c - 'a' + 1);
                else break;
            }
            return col - 1;
        }

        private static string TextOf(XElement el)
        {
            return string.Concat(el.Descendants()
                .Where(e => e.Name.LocalName == "t" && !e.Ancestors().Any(a => a.Name.LocalName == "rPh"))
                .Select(e => e.Value));
        }

        private static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            var entry = zip.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;
            using (var s = entry.Open())
            {
                var doc = XDocument.Load(s);
                foreach (var si in doc.Root.Elements().Where(e => e.Name.LocalName == "si")) list.Add(TextOf(si));
            }
            return list;
        }

        private static string FirstSheetPath(ZipArchive zip)
        {
            try
            {
                var wbEntry = zip.GetEntry("xl/workbook.xml");
                var relEntry = zip.GetEntry("xl/_rels/workbook.xml.rels");
                if (wbEntry != null && relEntry != null)
                {
                    string rid = null;
                    using (var s = wbEntry.Open())
                    {
                        var wb = XDocument.Load(s);
                        var sheet = wb.Descendants().FirstOrDefault(e => e.Name.LocalName == "sheet");
                        if (sheet != null)
                        {
                            var a = sheet.Attributes().FirstOrDefault(x => x.Name.LocalName == "id");
                            if (a != null) rid = a.Value;
                        }
                    }
                    if (rid != null)
                        using (var s = relEntry.Open())
                        {
                            var rels = XDocument.Load(s);
                            var rel = rels.Descendants().FirstOrDefault(e => e.Name.LocalName == "Relationship" && (string)e.Attribute("Id") == rid);
                            if (rel != null)
                            {
                                var target = (string)rel.Attribute("Target");
                                if (!string.IsNullOrEmpty(target))
                                    return target.StartsWith("/") ? target.TrimStart('/') : "xl/" + target;
                            }
                        }
                }
            }
            catch { }
            return "xl/worksheets/sheet1.xml";
        }

        private static string CellValue(XElement c, List<string> shared)
        {
            string type = (string)c.Attribute("t");
            var vEl = Kids(c, "v").FirstOrDefault();
            string v = vEl == null ? null : vEl.Value;
            switch (type)
            {
                case "s":
                    int idx;
                    return v != null && int.TryParse(v, out idx) && idx >= 0 && idx < shared.Count ? shared[idx] : "";
                case "inlineStr":
                    var isEl = Kids(c, "is").FirstOrDefault();
                    return isEl == null ? "" : TextOf(isEl);
                case "b":
                    return v == "1" ? "TRUE" : "FALSE";
                case "str":
                case "e":
                    return v ?? "";
            }
            if (v == null) return "";
            if (v.IndexOfAny(new[] { 'E', 'e' }) >= 0)
            {
                decimal d;
                if (decimal.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && d == Math.Truncate(d))
                    return d.ToString("0", CultureInfo.InvariantCulture);
            }
            return v;
        }

        public const int MaxRows = 1000;
        private const long MaxFileBytes = 10L * 1024 * 1024;

        private static List<SheetRow> ReadFirstSheet(string path)
        {
            if (!string.Equals(Path.GetExtension(path), ".xlsx", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ hỗ trợ file Excel định dạng .xlsx.");
            if (new FileInfo(path).Length > MaxFileBytes)
                throw new InvalidOperationException("File quá lớn (tối đa 10 MB).");
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
                {
                    var shared = ReadSharedStrings(zip);
                    var entry = zip.GetEntry(FirstSheetPath(zip));
                    if (entry == null) throw new InvalidOperationException("Không tìm thấy trang tính trong file Excel.");
                    var rows = new List<SheetRow>();
                    using (var s = entry.Open())
                    {
                        var doc = XDocument.Load(s);
                        var sheetData = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "sheetData");
                        if (sheetData == null) return rows;
                        int seqRow = 0;
                        foreach (var r in Kids(sheetData, "row"))
                        {
                            seqRow++;
                            int rowNumber = seqRow;
                            var ra = r.Attribute("r");
                            int parsed;
                            if (ra != null && int.TryParse(ra.Value, out parsed)) { rowNumber = parsed; seqRow = parsed; }
                            var values = new Dictionary<int, string>();
                            int seqCol = -1, max = -1;
                            foreach (var c in Kids(r, "c"))
                            {
                                seqCol++;
                                var refAttr = (string)c.Attribute("r");
                                int col = string.IsNullOrEmpty(refAttr) ? seqCol : ColumnIndex(refAttr);
                                seqCol = col;
                                values[col] = CellValue(c, shared);
                                if (col > max) max = col;
                            }
                            var cells = new string[max + 1];
                            for (int i = 0; i <= max; i++) { string x; cells[i] = values.TryGetValue(i, out x) ? x : ""; }
                            rows.Add(new SheetRow { Number = rowNumber, Cells = cells });
                        }
                    }
                    return rows;
                }
            }
            catch (InvalidDataException)
            {
                throw new InvalidOperationException("File không phải định dạng Excel .xlsx hợp lệ. Nếu là file .xls cũ, hãy mở bằng Excel và lưu lại dạng .xlsx.");
            }
            catch (System.Xml.XmlException)
            {
                throw new InvalidOperationException("Nội dung file Excel bị lỗi, không đọc được.");
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException("Không thể mở file: " + ex.Message);
            }
        }

        private static readonly Dictionary<string, string> ReceiptAliases = new Dictionary<string, string>
        {
            { "isbn", "ISBN" },
            { "tieude", "TieuDe" }, { "tensach", "TieuDe" }, { "tendausach", "TieuDe" }, { "tieudesach", "TieuDe" }, { "dausach", "TieuDe" }, { "sach", "TieuDe" },
            { "nhacungcap", "NhaCungCap" }, { "ncc", "NhaCungCap" }, { "tennhacungcap", "NhaCungCap" },
            { "soluong", "SoLuong" }, { "sl", "SoLuong" }, { "soluongnhap", "SoLuong" },
            { "dongia", "DonGia" }, { "gia", "DonGia" }, { "gianhap", "DonGia" }, { "dongianhap", "DonGia" }
        };

        private static string DescribeHeader(List<SheetRow> rows)
        {
            foreach (var r in rows.Take(40))
            {
                var cells = r.Cells.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).ToList();
                if (cells.Count >= 2) return string.Join(", ", cells.Take(8));
            }
            return "";
        }

        private static bool LooksLikeBookList(List<SheetRow> rows)
        {
            foreach (var r in rows.Take(40))
                foreach (var c in r.Cells)
                {
                    string field;
                    if (HeaderAliases.TryGetValue(Plain(c), out field) && (field == "TacGia" || field == "TheLoai")) return true;
                }
            return false;
        }

        public static List<NhapSachImportRow> ReadNhapSach(string path)
        {
            var rows = ReadFirstSheet(path);
            Dictionary<int, string> map = null;
            int headerIndex = -1;
            for (int i = 0; i < rows.Count && i < 40; i++)
            {
                var m = new Dictionary<int, string>();
                for (int c = 0; c < rows[i].Cells.Length; c++)
                {
                    string field;
                    if (ReceiptAliases.TryGetValue(Plain(rows[i].Cells[c]), out field) && !m.ContainsValue(field)) m[c] = field;
                }
                if (m.ContainsValue("SoLuong") && (m.ContainsValue("ISBN") || m.ContainsValue("TieuDe"))) { map = m; headerIndex = i; break; }
            }
            if (map == null)
            {
                var message = "Không tìm thấy dòng tiêu đề hợp lệ. File cần có các cột: ISBN (hoặc Tiêu đề), Nhà cung cấp, Số lượng, Đơn giá.";
                var found = DescribeHeader(rows);
                if (found.Length > 0) message += " Các cột đọc được trong file: " + found + ".";
                if (LooksLikeBookList(rows)) message += " Có vẻ đây là file danh sách đầu sách, hãy dùng nút \"Nhập nhanh đầu sách\" ở màn Đầu sách.";
                throw new InvalidOperationException(message);
            }

            var result = new List<NhapSachImportRow>();
            for (int i = headerIndex + 1; i < rows.Count; i++)
            {
                var item = new NhapSachImportRow { RowNumber = rows[i].Number };
                bool any = false;
                foreach (var kv in map)
                {
                    string text = kv.Key < rows[i].Cells.Length ? (rows[i].Cells[kv.Key] ?? "").Trim() : "";
                    if (text.Length == 0) continue;
                    any = true;
                    switch (kv.Value)
                    {
                        case "ISBN": item.ISBN = text; break;
                        case "TieuDe": item.TieuDe = text; break;
                        case "NhaCungCap": item.NhaCungCap = text; break;
                        case "SoLuong": item.SoLuong = text; break;
                        case "DonGia": item.DonGia = text; break;
                    }
                }
                if (any) result.Add(item);
                if (result.Count > MaxRows)
                    throw new InvalidOperationException("File có quá nhiều dòng. Mỗi lần chỉ nhập tối đa " + MaxRows + " dòng, hãy chia nhỏ file.");
            }
            return result;
        }

        public static List<DauSachImportRow> ReadDauSach(string path)
        {
            var rows = ReadFirstSheet(path);
            Dictionary<int, string> map = null;
            int headerIndex = -1;
            for (int i = 0; i < rows.Count && i < 40; i++)
            {
                var m = new Dictionary<int, string>();
                for (int c = 0; c < rows[i].Cells.Length; c++)
                {
                    string field;
                    if (HeaderAliases.TryGetValue(Plain(rows[i].Cells[c]), out field) && !m.ContainsValue(field)) m[c] = field;
                }
                if (m.ContainsValue("TieuDe")) { map = m; headerIndex = i; break; }
            }
            if (map == null)
                throw new InvalidOperationException("Không tìm thấy cột \"Tiêu đề\" (hoặc \"Tên sách\") trong file. Dòng tiêu đề của file cần có ít nhất cột \"Tiêu đề\".");

            var result = new List<DauSachImportRow>();
            for (int i = headerIndex + 1; i < rows.Count; i++)
            {
                var item = new DauSachImportRow { RowNumber = rows[i].Number };
                bool any = false;
                foreach (var kv in map)
                {
                    string text = kv.Key < rows[i].Cells.Length ? (rows[i].Cells[kv.Key] ?? "").Trim() : "";
                    if (text.Length == 0) continue;
                    any = true;
                    switch (kv.Value)
                    {
                        case "ISBN": item.ISBN = text; break;
                        case "TieuDe": item.TieuDe = text; break;
                        case "TacGia": item.TacGia = text; break;
                        case "TheLoai": item.TheLoai = text; break;
                        case "NhaXuatBan": item.NhaXuatBan = text; break;
                        case "NamXuatBan": item.NamXuatBan = text; break;
                        case "LanXuatBan": item.LanXuatBan = text; break;
                        case "NgonNgu": item.NgonNgu = text; break;
                        case "SoTrang": item.SoTrang = text; break;
                        case "MucDo": item.MucDo = text; break;
                        case "DinhHuong": item.DinhHuong = text; break;
                        case "DoiTuongPhuHop": item.DoiTuongPhuHop = text; break;
                        case "TuKhoa": item.TuKhoa = text; break;
                        case "MoTa": item.MoTa = text; break;
                    }
                }
                if (any) result.Add(item);
                if (result.Count > MaxRows)
                    throw new InvalidOperationException("File có quá nhiều dòng. Mỗi lần chỉ nhập tối đa " + MaxRows + " đầu sách, hãy chia nhỏ file.");
            }
            return result;
        }
    }
}
