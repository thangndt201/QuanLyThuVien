using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using QLThuVien.GUI.DungChung;
using QLThuVien.GUI.Services.QuanLySach;
using QLThuVien.GUI.ViewModels.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public class DauSachDetailView : UserControl
    {
        private readonly int _id; private readonly Action<UserControl> _show; private readonly UserControl _back; private readonly QuanLySachViewModel _bus = new QuanLySachViewModel(); private readonly QuanLySachViewModel _bookBus = new QuanLySachViewModel(); private StackPanel _body;
        public DauSachDetailView(int id, Action<UserControl> show, UserControl back) { _id = id; _show = show; _back = back; Build(); LoadData(); }
        private void Build() { _body = new StackPanel(); Content = SachUi.DetailRoot(_body); }
        private void LoadData() { _body.Children.Clear(); try { var t = _bus.LayDauSachChiTiet(_id); if (t.Rows.Count == 0) { _body.Children.Add(new TextBlock { Text = "Không tìm thấy đầu sách.", Foreground = SachUi.Muted }); return; } var r = t.Rows[0]; var edit = SachUi.Button("Sửa thông tin",true);
                edit.Click += (s,e) => _show(new DauSachFormView(_bookBus.Lay(_id),_show,this,x => { LoadData(); _show(this); }));
                bool active = Convert.ToBoolean(r["TrangThai"]);
                var status = SachUi.Button(active ? "Ngừng sử dụng" : "Kích hoạt lại");
                status.Click += (s,e) => SachUi.ChangeState(this,_bus,"DauSach",_id,SachUi.Str(r,"TieuDe"),!active,LoadData);
                _body.Children.Add(SachUi.DetailHeader(SachUi.Str(r,"TieuDe"),"Đầu sách > "+SachUi.Str(r,"TieuDe"),"Hồ sơ thông tin và tình trạng lưu kho.",() => SachUi.ReturnTo(_back,_show),edit,status));

                PopulateSections(_body, r, _bus, _id,
                    () => _show(new BanSachListView(_show, _id, null, this))); } catch (Exception ex) { _body.Children.Add(new TextBlock { Text = "Không thể tải chi tiết: " + ex.Message, Foreground = Brushes.DarkRed }); } }
        // Shared with the Đầu sách slide-over; other navigation-based viewers keep their behavior.
        internal static void PopulateSections(StackPanel body, DataRow record, QuanLySachViewModel vm, int id, Action onCopies)
        {
            // The book name and status live in the slide-over header, not in a second hero heading.
            // Three cards: overview, classification, inventory and its locations.
            var overview = DetailUi.Section("TỔNG QUAN SÁCH");
            var bookInfo = new Grid();
            bookInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            bookInfo.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var cover = new Border
            {
                Width = 145, Height = 195, VerticalAlignment = VerticalAlignment.Top,
                Background = new SolidColorBrush(Color.FromRgb(235, 243, 255)),
                CornerRadius = new CornerRadius(10),
                Child = new TextBlock { Text = "ẢNH BÌA", HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, Foreground = SachUi.Blue }
            };
            var bitmap = AnhBiaSachService.LoadBitmap(SachUi.Str(record, "AnhBia"), 420);
            if (bitmap != null) cover.Child = new Image { Source = bitmap, Stretch = Stretch.Uniform };
            bookInfo.Children.Add(cover);
            var publication = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
            publication.Children.Add(Line("Tác giả", SachUi.Str(record, "TacGia")));
            publication.Children.Add(Line("ISBN", SachUi.Str(record, "ISBN")));
            publication.Children.Add(DetailUi.Pair("Nhà xuất bản", SachUi.Str(record, "TenNhaXuatBan"),
                "Năm xuất bản", SachUi.Str(record, "NamXuatBan")));
            publication.Children.Add(DetailUi.Pair("Lần xuất bản", SachUi.Str(record, "LanXuatBan"),
                "Ngôn ngữ", SachUi.Str(record, "NgonNgu")));
            publication.Children.Add(Line("Số trang", SachUi.Str(record, "SoTrang")));
            Grid.SetColumn(publication, 1);
            bookInfo.Children.Add(publication);
            overview.Children.Add(bookInfo);
            var description = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
            description.Children.Add(new TextBlock { Text = "Mô tả", Style = DetailUi.Style("DetailLabelStyle") });
            var descriptionText = DetailUi.SelectableValue(SachUi.Str(record, "MoTa"));
            descriptionText.TextWrapping = TextWrapping.Wrap;
            description.Children.Add(descriptionText);
            overview.Children.Add(description);
            body.Children.Add(DetailUi.Card(overview));

            var classification = DetailUi.Section("PHÂN LOẠI & NỘI DUNG");
            classification.Children.Add(DetailUi.Chips("Thể loại", SachUi.Str(record, "TheLoai")));
            classification.Children.Add(DetailUi.Chips("Từ khóa", SachUi.Str(record, "TuKhoa")));
            classification.Children.Add(DetailUi.Field("Mức độ", record["MucDo"] == DBNull.Value ? "—" :
                Convert.ToInt32(record["MucDo"]) == 1 ? "Cơ bản" : Convert.ToInt32(record["MucDo"]) == 2 ? "Trung bình" : "Nâng cao"));
            classification.Children.Add(DetailUi.Field("Định hướng", record["DinhHuongNoiDung"] == DBNull.Value ? "—" :
                Convert.ToInt32(record["DinhHuongNoiDung"]) == 1 ? "Lý thuyết" : Convert.ToInt32(record["DinhHuongNoiDung"]) == 2 ? "Thực hành" : "Cân bằng"));
            classification.Children.Add(DetailUi.Field("Đối tượng phù hợp", SachUi.Str(record, "DoiTuongPhuHop")));

            var stock = DetailUi.Section("KHO & VỊ TRÍ");
            string[] captions = { "Tổng số bản", "Có sẵn", "Đang mượn", "Khác" };
            string[] keys = { "TongBan", "CoSan", "DangMuon", "Khac" };
            for (int i = 0; i < keys.Length; i++)
            {
                var stat = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                stat.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                stat.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                stat.Children.Add(new TextBlock { Text = captions[i], Foreground = SachUi.Muted,
                    VerticalAlignment = VerticalAlignment.Center, FontSize = 13 });
                var count = DetailUi.Value(SachUi.Int(record, keys[i]).ToString());
                count.FontSize = 16;
                count.FontWeight = FontWeights.SemiBold;
                count.Foreground = SachUi.Blue;
                Grid.SetColumn(count, 1); stat.Children.Add(count);
                stock.Children.Add(stat);
            }
            stock.Children.Add(new Border { Background = SachUi.BorderBrush, Height = 1,
                Margin = new Thickness(0, 8, 0, 12) });
            stock.Children.Add(new TextBlock { Text = "Vị trí có sách", Foreground = SachUi.Navy,
                FontSize = 13.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8) });
            var locations = vm.LayViTriBanCoSanTheoDauSach(id);
            if (locations.Count == 0)
                stock.Children.Add(SachUi.MutedText("Hiện không có bản Có sẵn tại vị trí lưu trữ."));
            else
                foreach (var location in locations)
                {
                    var locationInfo = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
                    locationInfo.Children.Add(new TextBlock { Text = location.MoTaViTri,
                        TextWrapping = TextWrapping.Wrap, Foreground = SachUi.Navy, FontSize = 12.5 });
                    locationInfo.Children.Add(new TextBlock { Text = location.SoLuongBanCoSan + " bản có sẵn",
                        Foreground = SachUi.Muted, FontSize = 12, Margin = new Thickness(0, 3, 0, 0) });
                    stock.Children.Add(locationInfo);
                }
            stock.Children.Add(DetailUi.Link("Xem các bản sách →", onCopies));

            var classificationCard = DetailUi.Card(classification);
            var stockCard = DetailUi.Card(stock);
            // Existing responsive shared helper: ~62/38 on desktop, one column on narrow viewports.
            var lowerCards = DetailUi.Columns(classificationCard, stockCard, 1.6);
            body.Children.Add(lowerCards);
        }
        private static StackPanel Line(string title, string value) { var p = new StackPanel { Margin = new Thickness(0,7,0,0) }; p.Children.Add(new TextBlock { Text = title, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = SachUi.Muted }); var v = DetailUi.SelectableValue(value); v.FontSize = 13; p.Children.Add(v); return p; }
        private static StackPanel ChipSection(string title, string value) { var p = new StackPanel(); p.Children.Add(SachUi.Label(title, 14)); var wrap = new WrapPanel(); foreach (var x in (value ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) wrap.Children.Add(SachUi.Chip(x.Trim())); p.Children.Add(wrap); return p; }
    }
}
