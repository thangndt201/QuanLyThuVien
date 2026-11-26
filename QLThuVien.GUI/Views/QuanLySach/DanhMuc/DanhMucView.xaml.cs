using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.GUI.Views.QuanLySach
{
    public partial class DanhMucView : UserControl, ISachRefresh
    {
        private DanhMucTabView _theLoai;
        private DanhMucTabView _tacGia;
        private DanhMucTabView _nhaXuatBan;
        private DanhMucTabView _tuKhoa;
        private KeSachView _keSach;
        private NhaCungCapTabView _nhaCungCap;
        private Action<UserControl> _navigate;
        private object _originalContent;

        public DanhMucView(Action<UserControl> show = null)
        {
            InitializeComponent();

            _originalContent = Content;
            _navigate = show ?? (view => Content = ReferenceEquals(view, this) ? _originalContent : view);

            // Chỉ tạo tab đang active. Các tab còn lại được tạo khi người dùng mở lần đầu.
            TabContent.Content = GetTab(0);
        }

        public void RefreshData()
        {
            (TabContent.Content as ISachRefresh)?.RefreshData();
        }

        private UserControl GetTab(int index)
        {
            Stopwatch sw = Stopwatch.StartNew();
            UserControl tab;
            string name;

            switch (index)
            {
                case 1:
                    name = "TacGia";
                    if (_tacGia == null)
                    {
                        _tacGia = new DanhMucTabView("TacGia", "Tác giả", "Tên tác giả");
                        _tacGia.ConfigureNavigation(_navigate, this);
                    }
                    tab = _tacGia;
                    break;
                case 2:
                    name = "NhaXuatBan";
                    if (_nhaXuatBan == null)
                    {
                        _nhaXuatBan = new DanhMucTabView("NhaXuatBan", "Nhà xuất bản", "Tên nhà xuất bản");
                        _nhaXuatBan.ConfigureNavigation(_navigate, this);
                    }
                    tab = _nhaXuatBan;
                    break;
                case 3:
                    name = "TuKhoa";
                    if (_tuKhoa == null)
                    {
                        _tuKhoa = new DanhMucTabView("TuKhoa", "Từ khóa", "Từ khóa");
                        _tuKhoa.ConfigureNavigation(_navigate, this);
                    }
                    tab = _tuKhoa;
                    break;
                case 4:
                    name = "NhaCungCap";
                    if (_nhaCungCap == null) _nhaCungCap = new NhaCungCapTabView();
                    tab = _nhaCungCap;
                    break;
                case 5:
                    name = "KeSach";
                    if (_keSach == null) _keSach = new KeSachView(_navigate, this);
                    tab = _keSach;
                    break;
                default:
                    name = "TheLoai";
                    if (_theLoai == null)
                    {
                        _theLoai = new DanhMucTabView("TheLoai", "Thể loại", "Tên thể loại");
                        _theLoai.ConfigureNavigation(_navigate, this);
                    }
                    tab = _theLoai;
                    break;
            }

            sw.Stop();
            Trace.WriteLine("[Perf] DanhMuc tab " + name + ": " + sw.ElapsedMilliseconds + " ms");
            return tab;
        }

        private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.OriginalSource != Tabs || Tabs.SelectedIndex < 0 || _navigate == null) return;
            TabContent.Content = GetTab(Tabs.SelectedIndex);
        }
    }
}
