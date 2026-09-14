using QLThuVien.GUI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLThuVien.GUI.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private string _title = "Hệ thống Quản lý Thư viện";

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }
    }
}
