using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace QLThuVien.GUI.DungChung
{
    internal static class AnhDaiDienHelper
    {
        public static ImageBrush ToImageBrush(byte[] data)
        {
            if (data == null || data.Length == 0) return null;
            try
            {
                using (var ms = new MemoryStream(data))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = ms;
                    image.EndInit();
                    image.Freeze();
                    var brush = new ImageBrush(image) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Center };
                    brush.Freeze();
                    return brush;
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("[Avatar] " + ex.Message);
                return null;
            }
        }

        public static byte[] Normalize(string path)
        {
            var file = new FileInfo(path);
            if (!file.Exists) throw new InvalidOperationException("Không tìm thấy file ảnh đã chọn.");
            if (file.Length > 2L * 1024L * 1024L) throw new InvalidOperationException("Ảnh đại diện không được vượt quá 2 MB.");
            var ext = (file.Extension ?? string.Empty).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg" && ext != ".jpeg") throw new InvalidOperationException("Chỉ hỗ trợ ảnh PNG, JPG hoặc JPEG.");
            BitmapFrame frame;
            using (var fs = File.OpenRead(path))
            {
                BitmapDecoder decoder;
                try { decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); }
                catch { throw new InvalidOperationException("File đã chọn không phải ảnh hợp lệ."); }
                if (decoder.Frames.Count == 0) throw new InvalidOperationException("File đã chọn không phải ảnh hợp lệ.");
                frame = decoder.Frames[0];
            }
            double max = Math.Max(frame.PixelWidth, frame.PixelHeight);
            BitmapSource source = frame;
            if (max > 512)
            {
                double scale = 512.0 / max;
                var transformed = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
                transformed.Freeze();
                source = transformed;
            }
            var encoder = new JpegBitmapEncoder { QualityLevel = 88 };
            encoder.Frames.Add(BitmapFrame.Create(source));
            using (var ms = new MemoryStream())
            {
                encoder.Save(ms);
                var result = ms.ToArray();
                if (result.Length > 1024 * 1024) throw new InvalidOperationException("Ảnh sau xử lý vẫn quá lớn. Vui lòng chọn ảnh khác.");
                return result;
            }
        }
    }
}
