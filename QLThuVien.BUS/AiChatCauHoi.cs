using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace QLThuVien.BUS.TroLyAI
{
    internal enum AiChuDe
    {
        Khac, BiMat, ThaoTac, SachCongKhai, QuyDinh, QuyDinhNoiBo, TaiKhoanCuaToi,
        HoSoCuaToi, TheCuaToi, DangMuonCuaToi, LichSuCuaToi, PhatCuaToi,
        DauSach, BanSach, NhapSach, NhaCungCap, DocGia, The, Muon, Tra, GiaHan,
        LichSu, Phat, BaoCao, TaiKhoan
    }

    internal sealed class AiChatCauHoi
    {
        private static readonly Regex Ma = new Regex(@"\b(?:PN[\- ]?\d[\d\-]*|(?:PM|PT|DG|THE|KP|DS|BS|NCC)[\- ]?\d[\d\-]*|T\d{2}-[A-Z0-9-]+)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex Ngay = new Regex(@"\b\d{1,2}/\d{1,2}/\d{4}\b");
        private readonly string _text;
        private readonly string _folded;
        private readonly string _words;

        internal AiChatCauHoi(string text)
        {
            _text = text.Trim();
            _folded = BoDau(_text);
            _words = " " + Regex.Replace(_folded, @"[^\p{L}\p{N}]+", " ") + " ";
            ChuDe = NhanDien();
        }

        internal AiChuDe ChuDe { get; }

        internal bool Co(params string[] phrases)
        {
            return phrases.Any(phrase => _words.IndexOf(" " + phrase + " ", StringComparison.Ordinal) >= 0);
        }

        internal string TimMa(string prefix)
        {
            return Ma.Matches(_text).Cast<Match>().Select(m => m.Value)
                .FirstOrDefault(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        }

        internal string TuKhoa
        {
            get
            {
                var match = Ma.Match(_text);
                if (match.Success) return match.Value.Replace(" ", string.Empty);
                int colon = _text.IndexOf(':');
                return colon < 0 ? string.Empty : _text.Substring(colon + 1).Trim(' ', '"', '\'', '?', '.');
            }
        }

        internal string TuKhoaSach
        {
            get
            {
                if (TuKhoa.Length > 0) return TuKhoa;
                if (Co("sach nao dang co san", "sach chi doc tai cho", "sach nao chi doc tai cho", "sach nao co the muon ve", "goi y sach cho toi"))
                    return string.Empty;
                return Regex.Replace(_text,
                    @"(?i)^\s*(?:tìm|tra cứu|gợi ý|cho (?:tôi|mình) (?:tìm|xem))\s+(?:sách\s*(?:về\s+|chủ đề\s+)?)?",
                    "").Trim(' ', '?', '.');
            }
        }

        internal bool ThuLayKhoangNgay(out DateTime? tu, out DateTime? den)
        {
            tu = den = null;
            var matches = Ngay.Matches(_text);
            var homNay = DateTime.Today;
            if (matches.Count > 0)
            {
                DateTime first, last;
                if (matches.Count != 2
                    || !DateTime.TryParseExact(matches[0].Value, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out first)
                    || !DateTime.TryParseExact(matches[1].Value, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out last)
                    || last < first || first.Year < 1753 || last.Year >= 9999)
                    return false;
                tu = first;
                den = last;
            }
            else if (Co("hom nay")) tu = den = homNay;
            else if (Co("thang nay")) { tu = new DateTime(homNay.Year, homNay.Month, 1); den = homNay; }
            else if (Co("nam nay")) { tu = new DateTime(homNay.Year, 1, 1); den = homNay; }
            return true;
        }

        private AiChuDe NhanDien()
        {
            if (Co("mat khau", "ma bam", "hash", "token", "api key", "khoa api", "connection string",
                   "chuoi ket noi", "xac thuc db", "thong tin xac thuc", "secret", "password"))
                return AiChuDe.BiMat;

            if (Regex.IsMatch(_folded, @"^(?:(?:hay|vui long|giup toi|cho toi)\s+)?(?:lap|tao|xoa|sua|cap nhat|khoa|mo khoa|thu|xac nhan)\s+(?:phieu|tai khoan|the|quy dinh|phat|khoan phat)\b")
                || Co("gia han giup", "thanh toan giup", "gia han cho toi", "thu phat giup"))
                return AiChuDe.ThaoTac;

            if (Co("bao cao", "thong ke", "tong hop")) return AiChuDe.BaoCao;
            if (Co("quy dinh noi bo", "sua phieu nhap", "sua phieu muon", "chinh sua phieu nhap", "chinh sua phieu muon", "ngay canh bao"))
                return AiChuDe.QuyDinhNoiBo;

            bool cuaToi = Co("cua toi", "cua minh")
                || Regex.IsMatch(_folded, @"^(?:toi|minh)\s+(?:dang|da|con|phai)\b")
                || Regex.IsMatch(_folded, @"^(?:toi|minh)\s+co\s+(?:khoan phat|no phat|bi phat)\b");
            if (cuaToi)
            {
                if (Co("tien phat", "khoan phat", "no phat", "phat")) return AiChuDe.PhatCuaToi;
                if (Co("the", "han the", "so the")) return AiChuDe.TheCuaToi;
                if (Co("lich su", "da tra", "da muon")) return AiChuDe.LichSuCuaToi;
                if (Co("dang muon", "han tra", "phai tra sach", "gia han sach")) return AiChuDe.DangMuonCuaToi;
                if (Co("ho so", "thong tin doc gia", "ma doc gia")) return AiChuDe.HoSoCuaToi;
                if (Co("tai khoan", "ten dang nhap", "vai tro", "email", "so dien thoai")) return AiChuDe.TaiKhoanCuaToi;
            }

            if (Co("boi thuong", "quy dinh", "muc phat", "lam mat sach", "mat sach thi", "muon toi da",
                   "muon duoc bao nhieu", "muon duoc bao lau", "gia han bao nhieu", "tra tre bi phat",
                   "tra qua han bi phat"))
                return AiChuDe.QuyDinh;

            if (Co("khoan phat", "tien phat", "no phat", "con phai tra", "chua thanh toan") || TimMa("KP").Length > 0)
                return AiChuDe.Phat;
            if (Co("nha cung cap") && !Co("phieu nhap", "gia nhap")) return AiChuDe.NhaCungCap;
            if (Co("phieu nhap", "gia nhap", "don gia nhap", "nhap sach") || TimMa("PN").Length > 0)
                return AiChuDe.NhapSach;
            if (Co("tai khoan", "ten dang nhap", "vai tro")) return AiChuDe.TaiKhoan;
            if (Co("lich su muon", "lich su tra", "lich su muon tra"))
                return AiChuDe.LichSu;
            if (Co("gia han") && !Co("the")) return AiChuDe.GiaHan;
            if (Co("phieu tra", "cho tra", "can tra", "chua tra", "da tra", "nghiep vu tra") || TimMa("PT").Length > 0)
                return AiChuDe.Tra;
            if (Co("phieu muon", "nghiep vu muon") || TimMa("PM").Length > 0)
                return AiChuDe.Muon;
            if (Co("the thu vien", "the doc gia", "so the", "han the", "the het han", "the cua")
                || Regex.IsMatch(_folded, @"^(?:(?:tra cuu|kiem tra) )?the\b") || TimMa("THE").Length > 0)
                return AiChuDe.The;
            if (Co("doc gia", "ho so", "email", "so dien thoai", "dia chi") || TimMa("DG").Length > 0)
            {
                if (Co("dang muon", "muon qua han")) return AiChuDe.Muon;
                return AiChuDe.DocGia;
            }
            if (Co("ban sach", "trang thai trong kho", "vi tri kho", "ma vach") || TimMa("BS").Length > 0
                || Regex.IsMatch(TimMa("T"), @"(?i)^T\d{2}-"))
                return AiChuDe.BanSach;
            if (Co("dau sach") || TimMa("DS").Length > 0) return AiChuDe.DauSach;
            if (Co("muon qua han", "dang muon", "qua han")) return AiChuDe.Muon;
            if (Co("sach", "tac gia", "the loai", "isbn", "doc tai cho")) return AiChuDe.SachCongKhai;
            return AiChuDe.Khac;
        }

        private static string BoDau(string value)
        {
            var result = new StringBuilder();
            foreach (char c in value.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) result.Append(c);
            return result.ToString();
        }
    }
}
