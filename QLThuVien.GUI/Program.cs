using System;
using System.Windows;

namespace QLThuVien.GUI
{
    internal static class Program
    {
        [STAThread]
        public static void Main()
        {
            var app = new App();
            app.InitializeComponent();
            app.Run();
        }
    }
}
