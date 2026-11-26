using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;

namespace QLThuVien.DAL.CoSoDuLieu
{
    public static class KetNoiCSDLHelper
    {
        private static readonly object _sync = new object();
        private static string _connectionStringDaTim;
        private static string _serverDaTim;

        public static string ConnectionString
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(_connectionStringDaTim))
                    return _connectionStringDaTim;

                lock (_sync)
                {
                    if (!string.IsNullOrWhiteSpace(_connectionStringDaTim))
                        return _connectionStringDaTim;

                    _connectionStringDaTim = TaoConnectionStringTuDong();
                    return _connectionStringDaTim;
                }
            }
        }

        public static string ServerDangDung
        {
            get
            {
                // Kích hoạt quá trình tự dò nếu chưa có.
                var _ = ConnectionString;
                return _serverDaTim;
            }
        }

        public static SqlConnection TaoKetNoi()
        {
            return new SqlConnection(ConnectionString);
        }

        public static bool KiemTraKetNoi(out string thongBao)
        {
            try
            {
                using (var cn = TaoKetNoi())
                {
                    cn.Open();
                    thongBao = "Đã kết nối CSDL " + cn.Database + " trên " + cn.DataSource + ".";
                    DatabaseBootstrapper.LogMessage(
                        "Kết nối ứng dụng thành công: database='" + cn.Database + "', instance='" + cn.DataSource + "'.");
                    return true;
                }
            }
            catch (Exception ex)
            {
                DatabaseBootstrapper.Log(ex);
                thongBao = ex is InvalidOperationException ? ex.Message :
                    "Không thể chuẩn bị cơ sở dữ liệu. Kiểm tra SQL Server/LocalDB và quyền truy cập Windows. " +
                    "Dữ liệu cũ được giữ nguyên. Chi tiết tại %LOCALAPPDATA%\\QLThuVien\\database-startup.log.";
                return false;
            }
        }

        /// <summary>
        /// Cho phép app thử dò lại server nếu SQL Server vừa được bật/cài đặt
        /// trong lúc ứng dụng đang chạy.
        /// </summary>
        public static void DatLaiKetNoiTuDong()
        {
            lock (_sync)
            {
                _connectionStringDaTim = null;
                _serverDaTim = null;
            }
        }

        private static string TaoConnectionStringTuDong()
        {
            // Dùng connection string chính thức trong App.config.
            // Không cần PowerShell hoặc biến môi trường trước khi F5.
            var item = ConfigurationManager.ConnectionStrings["QLThuVienDB"];
            var configured = item == null ? null : item.ConnectionString;
            if (!string.IsNullOrWhiteSpace(configured) &&
                !string.Equals(configured.Trim(), "AUTO", StringComparison.OrdinalIgnoreCase))
            {
                KiemTraConnectionString(configured);
                DatabaseBootstrapper.LogMessage("Sử dụng connection string cấu hình trực tiếp từ App.config.");
                DatabaseBootstrapper.EnsureDatabase(configured);
                _serverDaTim = LayDataSource(configured);
                return configured;
            }

            var databaseName = ConfigurationManager.AppSettings["DatabaseName"];
            if (string.IsNullOrWhiteSpace(databaseName))
                databaseName = "QuanLyThuVien_DB";

            // Ưu tiên SQL Express đang quản lý dữ liệu chính trước LocalDB của bản cũ.
            // Dùng tên instance cục bộ để không phụ thuộc tên máy khi chuyển project.
            var preferredServer = ConfigurationManager.AppSettings["DatabasePreferredServer"];
            if (string.IsNullOrWhiteSpace(preferredServer))
                preferredServer = @".\SQLEXPRESS";

            var preferred = new SqlConnectionStringBuilder
            {
                DataSource = preferredServer.Trim(), InitialCatalog = databaseName,
                IntegratedSecurity = true, Encrypt = false, TrustServerCertificate = true,
                ConnectTimeout = preferredServer.Trim().StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase) ? 30 : 3,
                ApplicationName = "QuanLyThuVien"
            };
            var resolved = DatabaseBootstrapper.Resolve(preferred.ConnectionString);
            _serverDaTim = LayDataSource(resolved);
            return resolved;
        }
        private static void KiemTraConnectionString(string connectionString)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                if (string.IsNullOrWhiteSpace(builder.DataSource))
                    throw new InvalidOperationException("Connection string chưa có Data Source.");
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException("Connection string QLThuVienDB không hợp lệ.", ex);
            }
        }

        private static string LayDataSource(string connectionString)
        {
            try
            {
                return new SqlConnectionStringBuilder(connectionString).DataSource;
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
