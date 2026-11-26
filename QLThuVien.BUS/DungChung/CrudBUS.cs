using System;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Data;
using System.Net.Mail;
using QLThuVien.BUS.QuanLySach;
using QLThuVien.BUS.TaiKhoan;
using QLThuVien.DAL.DungChung;
using QLThuVien.DAL.QuanLySach;
using QLThuVien.ET.DungChung;

namespace QLThuVien.BUS.DungChung
{
    public class CrudBUS
    {
        private readonly CrudDAL _dal = new CrudDAL();
        public List<ColumnInfo> LayCot(string tableName) { return _dal.LayCot(tableName); }
        public Dictionary<string, List<LookupItem>> LayLuaChon(string tableName) { return _dal.LayLuaChon(tableName); }
        public DataTable LayDuLieu(string tableName, string search=null) { return _dal.LayDuLieu(tableName, search); }
        public sealed class CatalogFieldException : InvalidOperationException
        {
            public string Field { get; }
            internal CatalogFieldException(string field, string message) : base(message) { Field = field; }
        }

        public void Them(string tableName, Dictionary<string,string> values)
        {
            SaveCatalogValues(tableName, values, () => _dal.Them(tableName, values), true);
        }

        public int ThemDanhMuc(string tableName, Dictionary<string,string> values)
        {
            int id = 0;
            SaveCatalogValues(tableName, values, () => id = _dal.ThemDanhMuc(tableName, values), true);
            return id;
        }

        public void Sua(string tableName, DataRowView row, Dictionary<string,string> values)
        {
            SaveCatalogValues(tableName, values, () => _dal.Sua(tableName, row, values), false);
        }

        private static void SaveCatalogValues(string table, Dictionary<string, string> values, Action save, bool adding)
        {
            RequireCatalogPermission(table);
            ValidateCatalogFields(table, values, adding);
            try { save(); }
            catch (CrudDAL.CatalogNameConflictException ex)
            {
                throw new CatalogFieldException("Ten" + table, ex.Message);
            }
        }

        internal static void ValidateCatalogFields(string table, Dictionary<string, string> values, bool adding = true)
        {
            string label;
            int maxName;
            switch (table)
            {
                case "TheLoai": label = "thể loại"; maxName = 100; break;
                case "TacGia": label = "tác giả"; maxName = 150; break;
                case "TuKhoa": label = "từ khóa"; maxName = 100; break;
                case "NhaXuatBan": label = "nhà xuất bản"; maxName = 200; break;
                case "NhaCungCap": label = "nhà cung cấp"; maxName = 200; break;
                default: return;
            }
            string key = "Ten" + table;
            if (adding || values.ContainsKey(key))
            {
                string value;
                values.TryGetValue(key, out value);
                string name = CrudDAL.NormalizeCatalogName(value);
                if (name.Length == 0) throw new CatalogFieldException(key, "Vui lòng nhập tên " + label + ".");
                if (name.Length > maxName) throw new CatalogFieldException(key, "Tên " + label + " không được quá " + maxName + " ký tự.");
                values[key] = name;
            }
            if (table == "TheLoai") ValidateLength(values, "MoTa", "Mô tả", 500);
            if (table == "TacGia") TrimField(values, "TieuSu");
            if (table != "NhaXuatBan" && table != "NhaCungCap") return;
            ValidateLength(values, "DiaChi", "Địa chỉ", 300);
            if (table == "NhaCungCap") ValidateLength(values, "GhiChu", "Ghi chú", 500);
            string phone = TrimField(values, "SoDienThoai");
            if (phone != null && !Regex.IsMatch(phone, @"^\+?[0-9]{9,15}$"))
                throw new CatalogFieldException("SoDienThoai", "Số điện thoại không hợp lệ (9–15 chữ số, có thể bắt đầu bằng +).");
            ValidateLength(values, "Email", "Email", table == "NhaXuatBan" ? 100 : 200);
            string email = TrimField(values, "Email");
            if (email != null && !IsContactEmail(email))
                throw new CatalogFieldException("Email", "Email không hợp lệ.");
        }

        private static bool IsContactEmail(string email)
        {
            if (!Regex.IsMatch(email, @"^[^\s@]+@[\p{L}\p{N}]+(?:-+[\p{L}\p{N}]+)*(?:\.[\p{L}\p{N}]+(?:-+[\p{L}\p{N}]+)*)+$"))
                return false;
            try
            {
                var address = new MailAddress(email);
                return string.Equals(address.Address, email, StringComparison.Ordinal) &&
                    !address.User.StartsWith(".") && !address.User.EndsWith(".") && !address.User.Contains("..");
            }
            catch (FormatException) { return false; }
        }

        private static void ValidateLength(Dictionary<string, string> values, string field, string label, int limit)
        {
            string value = TrimField(values, field);
            if (value != null && value.Length > limit)
                throw new CatalogFieldException(field, label + " không được quá " + limit + " ký tự.");
        }

        private static string TrimField(Dictionary<string, string> values, string field)
        {
            string value;
            if (!values.TryGetValue(field, out value)) return null;
            return values[field] = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        public void Xoa(string tableName, DataRowView row)
        {
            RequireCatalogPermission(tableName);
            if(HoSoSachDAL.IsSupported(tableName))
            {var result=new HoSoSachBUS().Delete(tableName,System.Convert.ToInt32(row["Id"]));if(!result.Success)throw new System.InvalidOperationException(result.Message);return;}
            _dal.Xoa(tableName,row);
        }
        private static void RequireCatalogPermission(string table)
        {
            if(!HoSoSachDAL.IsSupported(table)&&!CrudDAL.IsBusinessTable(table))return;
            var check=XacThucBUS.CheckBusinessPermission(table=="PhieuNhapSach"||table=="ChiTietPhieuNhap"?"NHAPSACH_QUANLY":"SACH_QUANLY");
            if(!check.Success)throw new System.UnauthorizedAccessException(check.Message);
        }
    }
}
