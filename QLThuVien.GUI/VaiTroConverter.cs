using System;
using System.Globalization;
using System.Windows.Data;
using QLThuVien.GUI.DungChung;

namespace QLThuVien.GUI.Converters
{
    public sealed class VaiTroConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) { return DisplayMetadata.Role(System.Convert.ToString(value)); }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) { throw new NotSupportedException(); }
    }
}
