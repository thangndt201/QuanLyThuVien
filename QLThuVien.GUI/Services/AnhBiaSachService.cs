using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace QLThuVien.GUI.Services.QuanLySach
{
    public static class AnhBiaSachService
    {
        public const long MaxFileSizeBytes = 5L * 1024L * 1024L;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };
        private const string RelativeFolder = "Images/BookCovers";

        public static bool TryValidateSource(string sourcePath, out string message)
        {
            message = null;
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                message = "Không tìm thấy file ảnh đã chọn.";
                return false;
            }

            string ext = Path.GetExtension(sourcePath) ?? string.Empty;
            if (!AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            {
                message = "Chỉ hỗ trợ ảnh JPG, JPEG hoặc PNG.";
                return false;
            }

            try
            {
                var info = new FileInfo(sourcePath);
                if (info.Length > MaxFileSizeBytes)
                {
                    message = "Ảnh bìa không được lớn hơn 5 MB.";
                    return false;
                }

                using (var stream = File.OpenRead(sourcePath))
                {
                    var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                    if (!(decoder is JpegBitmapDecoder) && !(decoder is PngBitmapDecoder))
                    {
                        message = "Chỉ hỗ trợ ảnh JPG, JPEG hoặc PNG.";
                        return false;
                    }
                }

                var probe = LoadBitmapFromFile(sourcePath, 96);
                if (probe == null)
                {
                    message = "File ảnh không hợp lệ hoặc không thể đọc.";
                    return false;
                }
            }
            catch
            {
                message = "Không thể đọc file ảnh đã chọn.";
                return false;
            }
            return true;
        }

        public static BitmapImage LoadBitmap(string storedOrAbsolutePath)
        {
            return LoadBitmap(storedOrAbsolutePath, 0);
        }

        public static BitmapImage LoadBitmap(string storedOrAbsolutePath, int decodePixelWidth)
        {
            string fullPath = ResolveAbsolutePath(storedOrAbsolutePath);
            if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath)) return null;
            try { return LoadBitmapFromFile(fullPath, decodePixelWidth); }
            catch { return null; }
        }

        public static string ResolveAbsolutePath(string storedOrAbsolutePath)
        {
            if (string.IsNullOrWhiteSpace(storedOrAbsolutePath)) return null;
            try
            {
                if (Path.IsPathRooted(storedOrAbsolutePath))
                    return File.Exists(storedOrAbsolutePath) ? Path.GetFullPath(storedOrAbsolutePath) : null;

                string relative = storedOrAbsolutePath.Replace('/', Path.DirectorySeparatorChar)
                                                    .Replace('\\', Path.DirectorySeparatorChar)
                                                    .TrimStart(Path.DirectorySeparatorChar);
                foreach (string root in CandidateRoots())
                {
                    string candidate = Path.GetFullPath(Path.Combine(root, relative));
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch { }
            return null;
        }

        public static string SaveSelectedCover(string sourcePath, int? bookId, out string createdFile)
        {
            createdFile = null;
            string message;
            if (!TryValidateSource(sourcePath, out message)) throw new InvalidOperationException(message);

            string root = FindWritableProjectOrAppRoot();
            string folder = Path.Combine(root, "Images", "BookCovers");
            Directory.CreateDirectory(folder);

            string ext = (Path.GetExtension(sourcePath) ?? ".jpg").ToLowerInvariant();
            string prefix = bookId.HasValue ? "DS" + bookId.Value.ToString("D5") : "DSNEW";
            string fileName = prefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
            string destination = Path.Combine(folder, fileName);
            File.Copy(sourcePath, destination, false);
            createdFile = destination;
            return RelativeFolder + "/" + fileName;
        }

        public static void DeleteCreatedFile(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath)) return;
            try { if (File.Exists(fullPath)) File.Delete(fullPath); }
            catch { }
        }

        public static void DeleteManagedCover(string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath)) return;
            string normalized = storedPath.Replace('\\', '/');
            if (!normalized.StartsWith(RelativeFolder + "/", StringComparison.OrdinalIgnoreCase)) return;
            string full = ResolveAbsolutePath(storedPath);
            if (string.IsNullOrWhiteSpace(full)) return;
            try { if (File.Exists(full)) File.Delete(full); }
            catch { }
        }

        private static BitmapImage LoadBitmapFromFile(string fullPath, int decodePixelWidth)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            if (decodePixelWidth > 0) image.DecodePixelWidth = decodePixelWidth;
            image.UriSource = new Uri(Path.GetFullPath(fullPath), UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }

        private static IEnumerable<string> CandidateRoots()
        {
            var roots = new List<string>();
            string project = FindProjectRoot();
            if (!string.IsNullOrWhiteSpace(project)) roots.Add(project);
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!string.IsNullOrWhiteSpace(baseDir)) roots.Add(baseDir);
            return roots.Distinct(StringComparer.OrdinalIgnoreCase);
        }

        private static string FindWritableProjectOrAppRoot()
        {
            string project = FindProjectRoot();
            if (!string.IsNullOrWhiteSpace(project)) return project;
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        private static string FindProjectRoot()
        {
            try
            {
                var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
                for (int i = 0; dir != null && i < 8; i++, dir = dir.Parent)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "QLThuVien.GUI.csproj"))) return dir.FullName;
                    string nestedProject = Path.Combine(dir.FullName, "QLThuVien.GUI", "QLThuVien.GUI.csproj");
                    if (File.Exists(nestedProject)) return Path.Combine(dir.FullName, "QLThuVien.GUI");
                }
            }
            catch { }
            return null;
        }
    }
}
