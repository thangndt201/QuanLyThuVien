using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Forms.Integration;

namespace QLThuVien.GUI.Services.BaoCaoThongKe
{
    /// <summary>
    /// Xem và in báo cáo bằng SAP Crystal Reports (các file .rpt nằm trong thư mục Reports cạnh file chạy).
    /// Thư viện Crystal được nạp lúc chạy bằng reflection nên máy chưa cài Crystal vẫn biên dịch và chạy bình thường;
    /// khi đó hàm Xem trả về false để màn hình gọi chuyển sang bản xem trước của chương trình.
    /// </summary>
    public static class InBaoCaoCrystalService
    {
        // Phiên bản bộ Crystal Reports runtime cho .NET Framework 4 (13.0)
        private const string PhienBan = "Version=13.0.4000.0, Culture=neutral, PublicKeyToken=692fbea5521e1304";
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        private static string ThuMucBaoCao { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports"); } }

        private static Assembly Nap(string ten) { return Assembly.Load(ten + ", " + PhienBan); }

        // Chuyển một ô dữ liệu về chữ để đưa vào báo cáo (ngày dd/MM/yyyy, số có dấu phân cách hàng nghìn).
        private static string Chuoi(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            if (v is DateTime) { var d = (DateTime)v; return d.ToString("dd/MM/yyyy"); }
            if (v is decimal) return ((decimal)v).ToString("N0", Vi);
            if (v is double) return ((double)v).ToString("N0", Vi);
            return Convert.ToString(v, Vi) ?? "";
        }

        // Dữ liệu cho báo cáo: mọi cột là chữ; các cột chung (tiêu đề, bộ lọc, tổng quan...) lặp ở từng dòng.
        private static DataTable TaoBang(DataTable nguon, string tieuDe, IEnumerable<string> loc, IEnumerable<string> tongQuan, string nguoiLap)
        {
            var bang = new DataTable("BaoCao");
            string[] chung = { "STT", "TieuDe", "BoLoc", "TongQuan", "NgayIn", "NguoiLap", "TongDong" };
            foreach (var c in chung) bang.Columns.Add(c, typeof(string));
            foreach (DataColumn c in nguon.Columns) if (!bang.Columns.Contains(c.ColumnName)) bang.Columns.Add(c.ColumnName, typeof(string));

            string boLoc = string.Join("   |   ", loc ?? new string[0]);
            string tong = string.Join("      ", tongQuan ?? new string[0]);
            string ngayIn = "Ngày lập: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            string tongDong = "Tổng cộng: " + nguon.Rows.Count.ToString("N0", Vi) + " dòng.";
            int stt = 0;
            foreach (DataRow r in nguon.Rows)
            {
                stt++;
                var h = bang.NewRow();
                h["STT"] = stt.ToString(Vi); h["TieuDe"] = tieuDe.ToUpperInvariant(); h["BoLoc"] = boLoc; h["TongQuan"] = tong;
                h["NgayIn"] = ngayIn; h["NguoiLap"] = nguoiLap ?? ""; h["TongDong"] = tongDong;
                foreach (DataColumn c in nguon.Columns) h[c.ColumnName] = Chuoi(r[c]);
                bang.Rows.Add(h);
            }
            return bang;
        }

        /// <summary>Hiện báo cáo trong cửa sổ Crystal Reports (toàn màn hình, có nút In và xuất PDF/Excel/Word). Trả về false nếu máy chưa có Crystal hoặc thiếu file .rpt.</summary>
        public static bool Xem(Window cha, string tieuDe, string tenRpt, DataTable nguon, IEnumerable<string> loc, IEnumerable<string> tongQuan, string nguoiLap)
        {
            try
            {
                string duongDan = Path.Combine(ThuMucBaoCao, tenRpt);
                if (!File.Exists(duongDan)) throw new FileNotFoundException("Không tìm thấy file báo cáo " + tenRpt + " trong thư mục Reports.");
                var bang = TaoBang(nguon, tieuDe, loc, tongQuan, nguoiLap);

                dynamic baoCao = Activator.CreateInstance(Nap("CrystalDecisions.CrystalReports.Engine").GetType("CrystalDecisions.CrystalReports.Engine.ReportDocument"));
                baoCao.Load(duongDan);
                // Ép khổ A4 đứng bất kể máy in mặc định (nếu không Crystal lấy khổ giấy của máy in và cắt bớt cột).
                object tuyChon = baoCao.PrintOptions;
                var chung = Nap("CrystalDecisions.Shared");
                tuyChon.GetType().GetProperty("PaperSize").SetValue(tuyChon, Enum.Parse(chung.GetType("CrystalDecisions.Shared.PaperSize"), "PaperA4"), null);
                tuyChon.GetType().GetProperty("PaperOrientation").SetValue(tuyChon, Enum.Parse(chung.GetType("CrystalDecisions.Shared.PaperOrientation"), "Portrait"), null);
                baoCao.SetDataSource(bang);

                dynamic trinhXem = Activator.CreateInstance(Nap("CrystalDecisions.Windows.Forms").GetType("CrystalDecisions.Windows.Forms.CrystalReportViewer"));
                trinhXem.Dock = System.Windows.Forms.DockStyle.Fill;
                trinhXem.ShowGroupTreeButton = false;
                trinhXem.ShowParameterPanelButton = false;
                object doiTuong = trinhXem;   // ẩn cây nhóm bên trái (gán enum qua reflection vì dynamic dễ lỗi ép kiểu)
                doiTuong.GetType().GetProperty("ToolPanelView").SetValue(doiTuong,
                    Enum.ToObject(Nap("CrystalDecisions.Windows.Forms").GetType("CrystalDecisions.Windows.Forms.ToolPanelViewType"), 0), null);
                trinhXem.ReportSource = baoCao;
                trinhXem.Zoom(100);   // hiển thị 100% cho chữ vừa phải (người xem có thể phóng to / thu nhỏ ở thanh công cụ)

                var khung = new WindowsFormsHost { Child = (System.Windows.Forms.Control)trinhXem };
                var cuaSo = new Window
                {
                    Title = "Báo cáo - " + tieuDe,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    WindowState = WindowState.Maximized,   // bật lên là full màn hình
                    Content = khung
                };
                if (cha != null) cuaSo.Owner = cha;
                cuaSo.Closed += delegate
                {
                    try { baoCao.Close(); baoCao.Dispose(); } catch (Exception) { }
                };
                cuaSo.ShowDialog();
                return true;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Crystal Reports không dùng được: " + ex.Message);
                return false;
            }
        }
    }
}



