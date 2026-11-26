using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.BUS.DungChung;
using QLThuVien.DAL.DungChung;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.ET.DungChung;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.BUS.QuanLySach
{
    public class DauSachBUS
    {
        private readonly DauSachDAL _dal = new DauSachDAL();

        public List<LookupItem> LayTheLoai() { return _dal.LayLookup("TheLoai", "TenTheLoai"); }
        public List<LookupItem> LayTacGia() { return _dal.LayLookup("TacGia", "TenTacGia"); }
        public List<LookupItem> LayNhaXuatBan() { return _dal.LayLookup("NhaXuatBan", "TenNhaXuatBan"); }
        public List<LookupItem> LayTuKhoa() { return _dal.LayTuKhoa(); }
        public DauSachEditModel Lay(int id) { return _dal.Lay(id); }

        // Rules shared by the Add/Edit panel and the BUS save boundary.
        public IDictionary<string, string> ValidateFields(DauSachEditModel model)
        {
            return ValidateFields(model, true);
        }

        private IDictionary<string, string> ValidateFields(DauSachEditModel model, bool checkRequiredLinks)
        {
            var errors = new Dictionary<string, string>();
            if (model == null) { errors["TieuDe"] = "Dữ liệu đầu sách không hợp lệ."; return errors; }
            var title = (model.TieuDe ?? "").Trim();
            if (title.Length == 0 || !HasMeaningfulCharacter(title))
                errors["TieuDe"] = "Vui lòng nhập tiêu đề sách.";
            else if (title.Length > 300) errors["TieuDe"] = "Tiêu đề không được vượt quá 300 ký tự.";

            var isbn = NormalizeIsbn(model.ISBN);
            if (isbn != null)
            {
                if (!IsValidIsbn(isbn)) errors["ISBN"] = "ISBN không hợp lệ. Vui lòng nhập ISBN-10 hoặc ISBN-13 hợp lệ.";
                else if (_dal.TonTaiISBN(isbn, model.Id)) errors["ISBN"] = "ISBN này đã tồn tại trong hệ thống.";
            }
            if (model.NamXuatBan.HasValue)
            {
                if (model.NamXuatBan.Value > DateTime.Today.Year) errors["NamXuatBan"] = "Năm xuất bản không được lớn hơn năm hiện tại.";
                else if (model.NamXuatBan.Value < 1000) errors["NamXuatBan"] = "Năm xuất bản không hợp lệ.";
            }
            if (model.SoTrang.HasValue && (model.SoTrang.Value <= 0 || model.SoTrang.Value > 100000))
                errors["SoTrang"] = "Số trang phải là số nguyên từ 1 đến 100000.";
            if (model.LanXuatBan != null && NormalizeName(model.LanXuatBan).Length > 50)
                errors["LanXuatBan"] = "Lần xuất bản không được vượt quá 50 ký tự.";
            if (model.NgonNgu != null)
            {
                var value = NormalizeName(model.NgonNgu);
                if (value.Length > 50 || (value.Length > 0 && !ContainsLetter(value)))
                    errors["NgonNgu"] = "Ngôn ngữ phải có tên hợp lệ, tối đa 50 ký tự.";
            }
            if (model.DoiTuongPhuHop != null && NormalizeName(model.DoiTuongPhuHop).Length > 500)
                errors["DoiTuongPhuHop"] = "Đối tượng phù hợp không được vượt quá 500 ký tự.";
            if (model.MoTa != null && model.MoTa.Trim().Length > 2000)
                errors["MoTa"] = "Mô tả không được vượt quá 2000 ký tự.";
            if (model.MucDo.HasValue && (model.MucDo.Value < 1 || model.MucDo.Value > 3))
                errors["MucDo"] = "Mức độ không hợp lệ.";
            if (model.DinhHuongNoiDung.HasValue && (model.DinhHuongNoiDung.Value < 1 || model.DinhHuongNoiDung.Value > 3))
                errors["DinhHuongNoiDung"] = "Định hướng nội dung không hợp lệ.";
            if (model.NhaXuatBanId.HasValue && model.NhaXuatBanId.Value <= 0)
                errors["NhaXuatBanId"] = "Nhà xuất bản không hợp lệ.";
            ValidateIds(model.TheLoaiIds, "TheLoaiIds", "thể loại", errors);
            ValidateIds(model.TacGiaIds, "TacGiaIds", "tác giả", errors);
            ValidateIds(model.TuKhoaIds, "TuKhoaIds", "từ khóa", errors);
            if (checkRequiredLinks)
            {
                bool missingAuthors = model.TacGiaIds == null || model.TacGiaIds.Count == 0;
                bool missingGenres = model.TheLoaiIds == null || model.TheLoaiIds.Count == 0;
                var original = model.Id.HasValue && (missingAuthors || missingGenres) ? _dal.Lay(model.Id.Value) : null;
                if (missingAuthors && (!model.Id.HasValue || (original != null && original.TacGiaIds.Count > 0)))
                    errors["TacGiaIds"] = "Vui lòng chọn ít nhất một tác giả.";
                if (missingGenres && (!model.Id.HasValue || (original != null && original.TheLoaiIds.Count > 0)))
                    errors["TheLoaiIds"] = "Vui lòng chọn ít nhất một thể loại.";
            }
            return errors;
        }

        private static void ValidateIds(IEnumerable<int> ids, string field, string label,
            IDictionary<string, string> errors)
        {
            if (ids == null) return;
            var list = ids.ToList();
            if (list.Any(id => id <= 0))
                errors[field] = "Danh mục " + label + " chứa mã không hợp lệ.";
            else if (list.Distinct().Count() != list.Count)
                errors[field] = "Không được chọn trùng " + label + ".";
        }

        public OperationResult Luu(DauSachEditModel model)
        {
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) return access;
            if (model == null) return OperationResult.Fail("Dữ liệu đầu sách không hợp lệ.");
            try
            {
                var errors = ValidateFields(model);
                if (errors.Count > 0)
                    foreach (var error in errors) return OperationResult.Fail(error.Value, error.Key);
                NormalizeBook(model);
                var id = _dal.Luu(model);
                return new OperationResult { Success = true, Code = id.ToString(), Message = model.Id.HasValue ? "Cập nhật đầu sách thành công." : "Thêm đầu sách thành công." };
            }
            catch (InvalidOperationException ex)
            {
                return OperationResult.Fail(ex.Message);
            }
            catch (Exception ex)
            {
                Trace.TraceError("Không thể lưu đầu sách: " + ex);
                return OperationResult.Fail("Không thể lưu đầu sách. Vui lòng kiểm tra dữ liệu và thử lại.");
            }
        }


        private static void NormalizeBook(DauSachEditModel model)
        {
            model.TieuDe = model.TieuDe.Trim();
            model.ISBN = NormalizeIsbn(model.ISBN);
            model.LanXuatBan = NormalizeOptional(model.LanXuatBan);
            model.NgonNgu = NormalizeOptional(model.NgonNgu);
            model.DoiTuongPhuHop = NormalizeOptional(model.DoiTuongPhuHop);
            model.MoTa = string.IsNullOrWhiteSpace(model.MoTa) ? null : model.MoTa.Trim();
            model.TheLoaiIds = Distinct(model.TheLoaiIds);
            model.TacGiaIds = Distinct(model.TacGiaIds);
            model.TuKhoaIds = Distinct(model.TuKhoaIds);
        }

        // ================= Nhập đầu sách từ Excel =================
        private const int MaxImportRows = 1000;
        private const int MaxItemsPerCell = 20;
        private static readonly char[] ListSeparators = { ';', '|', '\n', '\r' };

        internal static string Plain(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            var d = value.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in d)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        private static List<string> SplitNames(string value, string label)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(value)) return list;
            foreach (var part in value.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                var name = NormalizeName(part);
                if (name.Length == 0) continue;
                if (list.Exists(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("Không được chọn trùng " + label + ".");
                list.Add(name);
            }
            return list;
        }

        private static int? ParseInt(string raw, string label)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            decimal d;
            if (!decimal.TryParse(raw.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out d) || d != Math.Truncate(d) || d < int.MinValue || d > int.MaxValue)
                throw new InvalidOperationException(label + " \"" + raw.Trim() + "\" không hợp lệ.");
            return (int)d;
        }

        private static int? ParseLevel(string raw, string label, string[] names)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var key = Plain(raw);
            for (int i = 0; i < names.Length; i++)
                if (key == (i + 1).ToString() || key == names[i]) return i + 1;
            throw new InvalidOperationException(label + " \"" + raw.Trim() + "\" không hợp lệ.");
        }

        internal static string FixIsbn(string raw)
        {
            var isbn = NormalizeIsbn(raw);
            // Excel làm mất số 0 đầu của ISBN-10 khi ô là số.
            if (isbn != null && isbn.Length == 9 && IsValidIsbn("0" + isbn)) return "0" + isbn;
            return isbn;
        }

        private void ValidateImportedCatalog(string table, string name, string label,
            Dictionary<string, HashSet<string>> inactiveByTable)
        {
            CrudBUS.ValidateCatalogFields(table, new Dictionary<string, string> { { "Ten" + table, name } });
            if (inactiveByTable == null) return;
            if (!inactiveByTable.TryGetValue(table, out var inactive))
                inactiveByTable[table] = inactive = _dal.LayTenDanhMucDaNgung(table);
            if (inactive.Contains(name))
                throw new InvalidOperationException(label + " \"" + name + "\" đã ngừng sử dụng. Hãy kích hoạt lại trong Danh mục.");
        }

        // Kiểm tra một dòng Excel theo đúng các ràng buộc của form thêm đầu sách (không ghi CSDL).
        // Trả về null nếu hợp lệ; ngược lại trả về lý do. skipped = true khi dòng chỉ bị bỏ qua vì trùng.
        private string KiemTraDong(DauSachImportRow row, Dictionary<string, int> seen, Dictionary<string, HashSet<string>> inactiveByTable, out bool skipped,
            out DauSachEditModel model, out List<string> theLoai, out List<string> tacGia, out List<string> tuKhoa, out string dupKey)
        {
            skipped = false; model = null; theLoai = null; tacGia = null; tuKhoa = null; dupKey = null;
            var title = (row.TieuDe ?? "").Trim();
            try
            {
                model = new DauSachEditModel
                {
                    TieuDe = title,
                    ISBN = FixIsbn(row.ISBN),
                    NamXuatBan = ParseInt(row.NamXuatBan, "Năm xuất bản"),
                    SoTrang = ParseInt(row.SoTrang, "Số trang"),
                    LanXuatBan = row.LanXuatBan,
                    NgonNgu = row.NgonNgu,
                    DoiTuongPhuHop = row.DoiTuongPhuHop,
                    MoTa = row.MoTa,
                    MucDo = ParseLevel(row.MucDo, "Mức độ", new[] { "coban", "trungbinh", "nangcao" }),
                    DinhHuongNoiDung = ParseLevel(row.DinhHuong, "Định hướng nội dung", new[] { "lythuyet", "thuchanh", "canbang" }),
                    TrangThai = true
                };
                if (title.Length == 0) return "Thiếu tiêu đề sách.";
                theLoai = SplitNames(row.TheLoai, "thể loại");
                tacGia = SplitNames(row.TacGia, "tác giả");
                tuKhoa = SplitNames(row.TuKhoa, "từ khóa");
                if (tacGia.Count == 0) return "Thiếu tác giả (bắt buộc).";
                if (theLoai.Count == 0) return "Thiếu thể loại (bắt buộc).";
                if (theLoai.Count > MaxItemsPerCell || tacGia.Count > MaxItemsPerCell || tuKhoa.Count > MaxItemsPerCell)
                    return "Mỗi ô Tác giả/Thể loại/Từ khóa tối đa " + MaxItemsPerCell + " giá trị (ngăn cách bằng dấu ;).";
                var publisher = NormalizeName(row.NhaXuatBan);
                if (publisher.Length > 0) ValidateImportedCatalog("NhaXuatBan", publisher, "Nhà xuất bản", inactiveByTable);
                foreach (var n in theLoai) ValidateImportedCatalog("TheLoai", n, "Thể loại", inactiveByTable);
                foreach (var n in tacGia) ValidateImportedCatalog("TacGia", n, "Tác giả", inactiveByTable);
                foreach (var n in tuKhoa) ValidateImportedCatalog("TuKhoa", n, "Từ khóa", inactiveByTable);

                dupKey = model.ISBN != null ? "I|" + model.ISBN : "T|" + Plain(title) + "|" + (model.NamXuatBan.HasValue ? model.NamXuatBan.Value.ToString() : "");
                int firstRow;
                if (seen.TryGetValue(dupKey, out firstRow)) { skipped = true; return "Trùng với dòng " + firstRow + " trong file, bỏ qua."; }
                var errors = ValidateFields(model, false);
                if (errors.ContainsKey("ISBN") && errors["ISBN"].Contains("đã tồn tại")) { skipped = true; return "ISBN đã tồn tại trong hệ thống, bỏ qua."; }
                foreach (var error in errors) return error.Value;
                if (model.ISBN == null && _dal.TonTaiTieuDe(title, model.NamXuatBan)) { skipped = true; return "Đầu sách (cùng tiêu đề, năm XB) đã tồn tại, bỏ qua."; }
                return null;
            }
            catch (InvalidOperationException ex) { return ex.Message; }
        }

        /// <summary>Xem trước: kiểm tra toàn bộ dòng Excel nhưng chưa lưu gì vào cơ sở dữ liệu.</summary>
        public List<DauSachImportCheck> KiemTraExcel(IList<DauSachImportRow> rows)
        {
            var list = new List<DauSachImportCheck>();
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) throw new InvalidOperationException(access.Message);
            if (rows == null) return list;
            if (rows.Count > MaxImportRows) throw new InvalidOperationException("Mỗi lần chỉ nhập tối đa " + MaxImportRows + " đầu sách. Hãy chia nhỏ file.");
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var inactiveByTable = new Dictionary<string, HashSet<string>>();
            foreach (var row in rows)
            {
                bool skipped; DauSachEditModel model; List<string> theLoai, tacGia, tuKhoa;
                string problem;
                string dupKey = null;
                try { problem = KiemTraDong(row, seen, inactiveByTable, out skipped, out model, out theLoai, out tacGia, out tuKhoa, out dupKey); }
                catch (Exception ex) { Trace.TraceError("Kiểm tra dòng " + row.RowNumber + ": " + ex); problem = "Lỗi hệ thống khi kiểm tra dòng này."; skipped = false; }
                if (problem == null) seen[dupKey] = row.RowNumber;
                list.Add(new DauSachImportCheck
                {
                    Stt = list.Count + 1,
                    RowNumber = row.RowNumber,
                    TieuDe = (row.TieuDe ?? "").Trim(),
                    TacGia = row.TacGia,
                    TheLoai = row.TheLoai,
                    NhaXuatBan = row.NhaXuatBan,
                    NamXuatBan = row.NamXuatBan,
                    TrangThai = problem == null ? "Hợp lệ" : (skipped ? "Bỏ qua" : "Lỗi"),
                    GhiChu = problem ?? "",
                    Dong = row
                });
            }
            return list;
        }

        public DauSachImportResult NhapTuExcel(IList<DauSachImportRow> rows)
        {
            var result = new DauSachImportResult();
            var access = XacThucBUS.CheckBusinessPermission("SACH_QUANLY");
            if (!access.Success) { result.Message = access.Message; return result; }
            if (rows == null || rows.Count == 0) { result.Message = "File không có dòng dữ liệu nào để nhập."; return result; }
            if (rows.Count > MaxImportRows) { result.Message = "Mỗi lần chỉ nhập tối đa " + MaxImportRows + " đầu sách. Hãy chia nhỏ file."; return result; }
            result.Total = rows.Count;
            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in rows)
            {
                var title = (row.TieuDe ?? "").Trim();
                try
                {
                    bool skipped; DauSachEditModel model; List<string> theLoai, tacGia, tuKhoa;
                    var problem = KiemTraDong(row, seen, null, out skipped, out model, out theLoai, out tacGia, out tuKhoa, out var dupKey);
                    if (problem != null)
                    {
                        result.Issues.Add(new DauSachImportError { RowNumber = row.RowNumber, TieuDe = title, Skipped = skipped, Message = problem });
                        continue;
                    }
                    NormalizeBook(model);
                    var id = _dal.LuuDongExcel(model, NormalizeName(row.NhaXuatBan), theLoai, tacGia, tuKhoa);
                    seen[dupKey] = row.RowNumber;
                    result.Added++;
                    result.AddedIds.Add(id);
                }
                catch (InvalidOperationException ex)
                {
                    result.Issues.Add(new DauSachImportError { RowNumber = row.RowNumber, TieuDe = title, Message = ex.Message });
                }
                catch (Exception ex)
                {
                    Trace.TraceError("Nhập đầu sách dòng " + row.RowNumber + ": " + ex);
                    result.Issues.Add(new DauSachImportError { RowNumber = row.RowNumber, TieuDe = title, Message = "Lỗi hệ thống khi lưu dòng này." });
                }
            }
            return result;
        }

        private static string NormalizeOptional(string value)
        { return string.IsNullOrWhiteSpace(value) ? null : NormalizeName(value); }

        private static bool HasMeaningfulCharacter(string value)
        {
            foreach (char c in value) if (char.IsLetterOrDigit(c)) return true;
            return false;
        }
        private static bool ContainsLetter(string value)
        {
            foreach (char c in value) if (char.IsLetter(c)) return true;
            return false;
        }

        public static string NormalizeIsbn(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return Regex.Replace(value, @"[\s-]", "").ToUpperInvariant();
        }

        public static bool IsValidIsbn(string isbn)
        {
            if (isbn == null) return true;
            if (isbn.Length == 10)
            {
                int sum = 0;
                for (int i = 0; i < 10; ++i)
                {
                    char c = isbn[i];
                    int digit;
                    if (i == 9 && c == 'X') digit = 10;
                    else if (c >= '0' && c <= '9') digit = c - '0';
                    else return false;
                    sum += digit * (10 - i);
                }
                return sum % 11 == 0;
            }
            if (isbn.Length == 13)
            {
                int sum = 0;
                for (int i = 0; i < 13; ++i)
                {
                    if (isbn[i] < '0' || isbn[i] > '9') return false;
                    sum += (isbn[i] - '0') * (i % 2 == 0 ? 1 : 3);
                }
                return sum % 10 == 0;
            }
            return false;
        }

        public bool TonTaiTuKhoa(string ten, int excludeId = 0)
        {
            ten = NormalizeName(ten);
            return ten.Length > 0 && _dal.TonTaiTuKhoa(ten, excludeId);
        }
        public int ThemTuKhoa(string ten)
        {
            return new CrudBUS().ThemDanhMuc("TuKhoa", new Dictionary<string,string> {{"TenTuKhoa", ten}});
        }

        public int ThemTacGia(string ten, string tieuSu)
        {
            return new CrudBUS().ThemDanhMuc("TacGia", new Dictionary<string,string> {{"TenTacGia", ten}, {"TieuSu", tieuSu}});
        }

        public int ThemNhaXuatBan(string ten, string diaChi, string dienThoai, string email)
        {
            return new CrudBUS().ThemDanhMuc("NhaXuatBan", new Dictionary<string,string>
            {
                {"TenNhaXuatBan", ten}, {"DiaChi", diaChi}, {"SoDienThoai", dienThoai}, {"Email", email}
            });
        }

        private static string NormalizeName(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : Regex.Replace(value.Trim(), @"\s+", " ");
        }

        private static List<int> Distinct(IEnumerable<int> values)
        {
            var result = new List<int>();
            if (values == null) return result;
            foreach (var value in values) if (value > 0 && !result.Contains(value)) result.Add(value);
            return result;
        }
    }
}
