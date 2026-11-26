using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using QLThuVien.ET.QuanLySach;
using QLThuVien.ET.QuanTriHeThong;

namespace QLThuVien.DAL.CoSoDuLieu
{
    /// <summary>
    /// Chuẩn bị database theo connection string cấu hình của ứng dụng.
    ///
    /// Quy tắc an toàn:
    /// - DB mới/trống: tạo trực tiếp schema mới nhất -> dữ liệu ban đầu -> validate.
    /// - DB đã tồn tại: chạy các migration còn thiếu -> dữ liệu ban đầu chỉ khi thật sự trống -> validate.
    /// - Không nạp lại dữ liệu ban đầu khi database đã có dữ liệu.
    /// - Không bao giờ chạy phần DROP DATABASE/CREATE DATABASE trong file schema gốc.
    /// </summary>
    public static class DatabaseBootstrapper
    {
        private const string SchemaResourceName = "QLThuVien.Database.Schema.sql";
        private const string DataResourceName = "QLThuVien.Database.Data.sql";

        private sealed class CandidateState
        {
            public string ConnectionString { get; set; }
            public bool DatabaseExists { get; set; }
        }

        public static string Resolve(string configuredConnection)
        {
            var preferred = new SqlConnectionStringBuilder(configuredConnection);
            if (string.IsNullOrWhiteSpace(preferred.InitialCatalog))
                throw new InvalidOperationException("Chưa xác định tên cơ sở dữ liệu thư viện.");

            LogMessage("=== BẮT ĐẦU CHUẨN BỊ DATABASE ===");
            LogMessage("Database: " + preferred.InitialCatalog + ". Instance ưu tiên: " + preferred.DataSource + ".");

            // Luôn thử đúng instance được cấu hình trước. Nếu instance này truy cập được thì
            // không được âm thầm nhảy sang một LocalDB/instance khác chỉ vì ở đó có DB cùng tên.
            bool preferredExists;
            if (TryCheckDatabaseExists(preferred.ConnectionString, preferred.InitialCatalog, out preferredExists))
            {
                LogMessage(
                    "Instance ưu tiên truy cập được. Database " +
                    (preferredExists ? "đã tồn tại." : "chưa tồn tại, sẽ tạo mới."));

                try
                {
                    EnsureDatabase(preferred.ConnectionString);
                    LogMessage("Đã chọn SQL Server instance: " + preferred.DataSource + ".");
                    return ForApplication(preferred.ConnectionString);
                }
                catch (SqlException ex) when (!preferredExists && (ex.Number == 262 || ex.Number == 15247))
                {
                    LogMessage(
                        "Instance ưu tiên không có quyền CREATE DATABASE; sẽ thử instance dự phòng. " + ex.Message);
                    Log(ex);
                }
            }
            else
            {
                LogMessage("Không truy cập được instance ưu tiên; sẽ thử instance dự phòng.");
            }

            var reachable = new List<CandidateState>();

            // Chỉ fallback khi instance ưu tiên không dùng được/không có quyền tạo DB.
            foreach (var candidate in Candidates(preferred))
            {
                var builder = new SqlConnectionStringBuilder(candidate);
                if (builder.DataSource.Equals(preferred.DataSource, StringComparison.OrdinalIgnoreCase))
                    continue;

                bool exists;
                if (!TryCheckDatabaseExists(candidate, preferred.InitialCatalog, out exists))
                    continue;

                reachable.Add(new CandidateState
                {
                    ConnectionString = candidate,
                    DatabaseExists = exists
                });
            }

            // Ở nhóm fallback vẫn ưu tiên DB đã có dữ liệu để bảo toàn dữ liệu người dùng.
            foreach (var item in reachable.Where(x => x.DatabaseExists && HasApplicationData(x.ConnectionString)))
            {
                var builder = new SqlConnectionStringBuilder(item.ConnectionString);
                LogMessage("Fallback sang instance có dữ liệu: " + builder.DataSource + ".");
                EnsureDatabase(item.ConnectionString);
                return ForApplication(item.ConnectionString);
            }

            foreach (var item in reachable.Where(x => x.DatabaseExists))
            {
                var builder = new SqlConnectionStringBuilder(item.ConnectionString);
                LogMessage("Fallback sang database đã tồn tại tại instance: " + builder.DataSource + ".");
                EnsureDatabase(item.ConnectionString);
                return ForApplication(item.ConnectionString);
            }

            foreach (var item in reachable
                .Where(x => !x.DatabaseExists)
                .OrderByDescending(x => new SqlConnectionStringBuilder(x.ConnectionString)
                    .DataSource.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    var builder = new SqlConnectionStringBuilder(item.ConnectionString);
                    LogMessage("Thử tạo database ở instance dự phòng: " + builder.DataSource + ".");
                    EnsureDatabase(item.ConnectionString);
                    return ForApplication(item.ConnectionString);
                }
                catch (SqlException ex) when (ex.Number == 262 || ex.Number == 15247)
                {
                    Log(ex);
                }
            }

            throw new InvalidOperationException(
                "Chưa kết nối được SQL Server hoặc LocalDB trên máy này.\n\n" +
                "Mở Visual Studio Installer → Modify → Individual components, cài SQL Server Express LocalDB, " +
                "sau đó mở lại ứng dụng. Nếu đã dùng SQL Server, hãy kiểm tra dịch vụ SQL Server đang chạy.\n\n" +
                "Bạn không cần sửa chuỗi kết nối hoặc chạy file SQL thủ công.");
        }

        private static bool TryCheckDatabaseExists(string candidate, string databaseName, out bool exists)
        {
            exists = false;
            var master = new SqlConnectionStringBuilder(candidate) { InitialCatalog = "master" };

            try
            {
                using (var cn = new SqlConnection(master.ConnectionString))
                {
                    cn.Open();
                    using (var cmd = cn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM sys.databases WHERE name=@name";
                        cmd.Parameters.AddWithValue("@name", databaseName);
                        exists = Convert.ToInt32(cmd.ExecuteScalar()) != 0;
                    }
                }
                return true;
            }
            catch (SqlException ex)
            {
                Log(ex);
                return false;
            }
        }

        private static bool HasApplicationData(string connection)
        {
            try
            {
                using (var cn = new SqlConnection(connection))
                {
                    cn.Open();

                    using (var cmd = cn.CreateCommand())
                    {
                        cmd.CommandText = @"
SELECT COUNT(*)
FROM sys.tables
WHERE schema_id = SCHEMA_ID('dbo')
  AND name IN ('NguoiDung','DocGia','DauSach','PhieuMuon');";

                        if (Convert.ToInt32(cmd.ExecuteScalar()) < 4)
                            return false;
                    }

                    using (var cmd = cn.CreateCommand())
                    {
                        cmd.CommandText = @"
IF EXISTS (SELECT TOP (1) 1 FROM dbo.NguoiDung)
   OR EXISTS (SELECT TOP (1) 1 FROM dbo.DocGia)
   OR EXISTS (SELECT TOP (1) 1 FROM dbo.DauSach)
   OR EXISTS (SELECT TOP (1) 1 FROM dbo.PhieuMuon)
    SELECT CAST(1 AS bit);
ELSE
    SELECT CAST(0 AS bit);";
                        return Convert.ToBoolean(cmd.ExecuteScalar());
                    }
                }
            }
            catch (SqlException ex)
            {
                Log(ex);
                return false;
            }
        }

        private static IEnumerable<string> Candidates(SqlConnectionStringBuilder preferred)
        {
            yield return preferred.ConnectionString;

            var servers = new List<string>
            {
                @"(localdb)\MSSQLLocalDB",
                @".\SQLEXPRESS",
                "."
            };

            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                using (var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                using (var key = machine.OpenSubKey(@"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL"))
                {
                    if (key == null) continue;

                    foreach (var name in key.GetValueNames())
                    {
                        servers.Add(name.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase)
                            ? "."
                            : @".\" + name);
                    }
                }
            }

            foreach (var server in servers.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (server.Equals(preferred.DataSource, StringComparison.OrdinalIgnoreCase))
                    continue;

                yield return new SqlConnectionStringBuilder
                {
                    DataSource = server,
                    InitialCatalog = preferred.InitialCatalog,
                    IntegratedSecurity = true,
                    Encrypt = false,
                    TrustServerCertificate = true,
                    ConnectTimeout = server.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase) ? 30 : 3,
                    ApplicationName = "QLThuVien - Auto setup",
                    Pooling = false
                }.ConnectionString;
            }
        }

        private static string ForApplication(string connection)
        {
            return new SqlConnectionStringBuilder(connection)
            {
                ConnectTimeout = 15,
                Pooling = true,
                ApplicationName = "QLThuVien"
            }.ConnectionString;
        }

        /// <summary>
        /// Chuẩn bị database trên đúng instance được truyền vào.
        /// Không dò server tại đây.
        /// </summary>
        public static void EnsureDatabase(string connection)
        {
            var target = new SqlConnectionStringBuilder(connection);
            var name = target.InitialCatalog;

            if (string.IsNullOrWhiteSpace(name) || name.Length > 128 ||
                new[] { "master", "model", "msdb", "tempdb" }
                    .Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Tên cơ sở dữ liệu thư viện không hợp lệ.");
            }

            var schema = ReadSchema();
            var data = ReadData();
            var master = new SqlConnectionStringBuilder(connection) { InitialCatalog = "master" };

            LogMessage("Chuẩn bị database '" + name + "' trên instance '" + target.DataSource + "'.");

            using (var masterConnection = new SqlConnection(master.ConnectionString))
            {
                masterConnection.Open();

                // Tránh hai cửa sổ app cùng khởi tạo DB một lúc.
                using (var cmd = masterConnection.CreateCommand())
                {
                    cmd.CommandTimeout = 180;
                    cmd.CommandText = @"
DECLARE @r int;
EXEC @r = sys.sp_getapplock
    @Resource=@resource,
    @LockMode='Exclusive',
    @LockOwner='Session',
    @LockTimeout=120000;
SELECT @r;";
                    cmd.Parameters.AddWithValue("@resource", "QLThuVien.Initialize." + name);

                    if (Convert.ToInt32(cmd.ExecuteScalar()) < 0)
                        throw new InvalidOperationException(
                            "Cơ sở dữ liệu đang được chuẩn bị bởi một cửa sổ khác. Hãy thử lại sau.");
                }

                try
                {
                    bool existedBefore;
                    using (var cmd = masterConnection.CreateCommand())
                    {
                        cmd.CommandText = "SELECT CASE WHEN DB_ID(@name) IS NULL THEN 0 ELSE 1 END";
                        cmd.Parameters.AddWithValue("@name", name);
                        existedBefore = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                    }

                    if (!existedBefore)
                    {
                        using (var cmd = masterConnection.CreateCommand())
                        {
                            cmd.CommandText = "EXEC('CREATE DATABASE ' + @quoted)";
                            cmd.Parameters.AddWithValue("@quoted", "[" + name.Replace("]", "]]" ) + "]");
                            cmd.CommandTimeout = 120;
                            cmd.ExecuteNonQuery();
                        }
                        LogMessage("Database chưa tồn tại: đã CREATE DATABASE thành công.");
                    }
                    else
                    {
                        LogMessage("Database đã tồn tại: không DROP, sẽ kiểm tra/nâng cấp an toàn.");
                    }

                    using (var db = new SqlConnection(connection))
                    {
                        db.Open();
                        var tableCount = GetUserTableCount(db);
                        var createdLatestSchema = false;

                        if (tableCount == 0)
                        {
                            LogMessage("Database chưa có bảng nghiệp vụ: bắt đầu tạo schema mới nhất.");
                            try
                            {
                                using (var tx = db.BeginTransaction())
                                {
                                    ExecuteBatches(db, tx, schema, 180);
                                    DatabaseSchemaUpgrader.MarkLatestBaseline(db, tx);
                                    tx.Commit();
                                }

                                createdLatestSchema = true;
                                LogMessage("Tạo schema mới nhất và đánh dấu baseline migration thành công.");
                            }
                            catch (Exception ex)
                            {
                                LogMessage("Tạo schema Ver7 THẤT BẠI: " + ex.Message);
                                throw;
                            }
                        }
                        else
                        {
                            LogMessage(
                                "Database có " + tableCount +
                                " bảng người dùng: bắt đầu chạy các migration còn thiếu trước khi validate.");
                            DatabaseSchemaUpgrader.UpgradeExistingDatabase(db);
                        }

                        // Dữ liệu ban đầu chỉ nạp sau khi schema/migration đã hoàn chỉnh.
                        if (ShouldLoadInitialData(db))
                        {
                            LogMessage("Database chưa có dữ liệu nghiệp vụ: bắt đầu nạp dữ liệu ban đầu.");
                            try
                            {
                                // Bao toàn bộ file dữ liệu trong một transaction ngoài cùng.
                                // Các transaction bên trong script trở thành nested transaction;
                                // nếu bất kỳ batch nào lỗi, Dispose sẽ rollback toàn bộ dữ liệu khởi tạo.
                                using (var dataTransaction = db.BeginTransaction())
                                {
                                    ExecuteBatches(db, dataTransaction, data, 600);
                                    dataTransaction.Commit();
                                }

                                if (!HasRequiredInitialData(db))
                                    throw new InvalidOperationException(
                                        "Đã nạp dữ liệu ban đầu nhưng không tìm thấy các dữ liệu bắt buộc.");

                                LogMessage("Nạp dữ liệu ban đầu thành công.");
                            }
                            catch (Exception ex)
                            {
                                LogMessage("Nạp dữ liệu ban đầu THẤT BẠI: " + ex.Message);
                                throw;
                            }
                        }
                        else
                        {
                            LogMessage("Database đã có dữ liệu nghiệp vụ: bỏ qua dữ liệu ban đầu để tránh duplicate.");
                        }

                        // The data script still contains legacy supplier names; after seeding (or
                        // interrupted older upgrades) finish any missing FK mappings safely.
                        DatabaseSchemaUpgrader.CompletePendingSupplierBackfill(db);

                        // Validate LUÔN là bước cuối sau schema/migration và dữ liệu ban đầu.

                        LogMessage("Bắt đầu ValidateSchema (bước cuối).");
                        try
                        {
                            ValidateSchema(db, schema);
                            LogMessage("ValidateSchema thành công.");
                        }
                        catch (Exception ex)
                        {
                            LogMessage("ValidateSchema THẤT BẠI: " + ex.Message);
                            throw;
                        }
                        LogMessage(
                            "Chuẩn bị database hoàn tất. Loại database: " +
                            (createdLatestSchema || !existedBefore ? "mới" : "đã tồn tại") + ".");
                    }
                }
                finally
                {
                    using (var cmd = masterConnection.CreateCommand())
                    {
                        cmd.CommandText =
                            "EXEC sys.sp_releaseapplock @Resource=@resource, @LockOwner='Session'";
                        cmd.Parameters.AddWithValue("@resource", "QLThuVien.Initialize." + name);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private static int GetUserTableCount(SqlConnection db)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0";
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static bool ShouldLoadInitialData(SqlConnection db)
        {
            // File dữ liệu ban đầu cũng tự kiểm tra database trống trước khi insert.
            // Check tại C# giúp tránh thực thi script không cần thiết ở mọi lần F5.
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = @"
IF EXISTS (SELECT TOP (1) 1 FROM dbo.NguoiDung)
   OR EXISTS (SELECT TOP (1) 1 FROM dbo.DocGia)
   OR EXISTS (SELECT TOP (1) 1 FROM dbo.DauSach)
   OR EXISTS (SELECT TOP (1) 1 FROM dbo.PhieuMuon)
    SELECT CAST(0 AS bit);
ELSE
    SELECT CAST(1 AS bit);";
                return Convert.ToBoolean(cmd.ExecuteScalar());
            }
        }

        private static bool HasRequiredInitialData(SqlConnection db)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = @"
IF EXISTS (SELECT TOP (1) 1 FROM dbo.NguoiDung)
   AND EXISTS (SELECT TOP (1) 1 FROM dbo.DauSach)
   AND EXISTS (SELECT TOP (1) 1 FROM dbo.DocGia)
   AND EXISTS (SELECT TOP (1) 1 FROM dbo.QuyDinhThuVien)
    SELECT CAST(1 AS bit);
ELSE
    SELECT CAST(0 AS bit);";
                return Convert.ToBoolean(cmd.ExecuteScalar());
            }
        }

        private static void ValidateSchema(SqlConnection db, string schema)
        {
            // Các object/cột dưới đây là dependency runtime quan trọng của source Ver7.
            // Kiểm tra rõ ràng trước để log báo đúng object thiếu thay vì chỉ ném lỗi SQL mơ hồ.
            var missing = new List<string>();

            RequireTable(db, "dbo.LichSuTrangThaiDocGia", missing);
            RequireTable(db, "dbo.LichSuTrangThaiTaiKhoan", missing);
            RequireTable(db, "dbo.LichSuTrangThaiBanSach", missing);
            RequireTable(db, "dbo.ChiTietPhieuTra", missing);
            RequireTable(db, "dbo.KhoanPhat", missing);
            RequireTable(db, "dbo.ThanhToanPhat", missing);
            RequireTable(db, "dbo.NhaCungCap", missing);
            RequireColumn(db, "dbo.PhieuNhapSach", "NhaCungCapId", missing);
            RequireColumn(db, "dbo.PhieuNhapSach", "ThoiDiemTao", missing);
            RequireColumn(db, "dbo.PhieuNhapSach", "HanChinhSuaDen", missing);

            RequireColumn(db, "dbo.ViTriSach", "KhuVuc", missing);
            RequireColumn(db, "dbo.ViTriSach", "TangSo", missing);
            RequireColumn(db, "dbo.ViTriSach", "DayKe", missing);
            RequireColumn(db, "dbo.ViTriSach", "SoKe", missing);
            RequireColumn(db, "dbo.ViTriSach", "SoNgan", missing);
            RequireColumn(db, "dbo.ViTriSach", "DaChuanHoa", missing);

            RequireColumn(db, "dbo.NguoiDung", "AnhDaiDien", missing);

            RequireColumn(db, "dbo.ChiTietPhieuTra", "TinhTrangKhiTra", missing);

            RequireColumn(db, "dbo.KhoanPhat", "ChiTietPhieuMuonId", missing);
            RequireColumn(db, "dbo.KhoanPhat", "BanSachId", missing);
            RequireColumn(db, "dbo.KhoanPhat", "GiaTriBanSachSnapshot", missing);
            RequireColumn(db, "dbo.KhoanPhat", "SoNgayQuaHan", missing);
            RequireColumn(db, "dbo.KhoanPhat", "MucPhatSnapshot", missing);
            RequireColumn(db, "dbo.KhoanPhat", "LoaiPhatLegacy", missing);
            RequireColumn(db, "dbo.KhoanPhat", "LaMienLegacy", missing);
            RequireColumn(db, "dbo.KhoanPhat", "NguonTuDong", missing);
            RequireColumn(db, "dbo.KhoanPhat", "NguoiTaoId", missing);

            // Ngày thanh toán theo schema/source thực tế nằm ở ThanhToanPhat, không nằm trong KhoanPhat.
            RequireColumn(db, "dbo.ThanhToanPhat", "NgayThanhToan", missing);

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "Schema database chưa tương thích source Ver7. Thiếu: " +
                    string.Join(", ", missing) + ".");
            }

            // Sau các dependency runtime quan trọng, tiếp tục đối chiếu toàn bộ CREATE TABLE
            // của baseline mới nhất để bắt các sai lệch schema khác.
            foreach (Match match in Regex.Matches(
                schema,
                @"CREATE TABLE\s+(?:dbo\.)?(\w+)\s*\((.*?)\r?\n\);",
                RegexOptions.Singleline | RegexOptions.IgnoreCase))
            {
                var table = match.Groups[1].Value;
                var columns = Regex.Matches(
                        match.Groups[2].Value,
                        @"^\s*(\w+)\s+(?:INT|BIT|TINYINT|SMALLINT|BIGINT|NVARCHAR|VARCHAR|DATE|DATETIME2|DECIMAL)\b",
                        RegexOptions.Multiline | RegexOptions.IgnoreCase)
                    .Cast<Match>()
                    .Select(x => "[" + x.Groups[1].Value + "]")
                    .ToArray();

                if (columns.Length == 0)
                    continue;

                using (var cmd = db.CreateCommand())
                {
                    cmd.CommandText =
                        "SELECT TOP (0) " + string.Join(",", columns) +
                        " FROM dbo.[" + table.Replace("]", "]]" ) + "]";
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void RequireTable(SqlConnection db, string objectName, IList<string> missing)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(@name, N'U') IS NULL THEN 0 ELSE 1 END";
                cmd.Parameters.AddWithValue("@name", objectName);
                if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                    missing.Add(objectName);
            }
        }

        private static void RequireColumn(
            SqlConnection db,
            string objectName,
            string columnName,
            IList<string> missing)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText = "SELECT COL_LENGTH(@tableName,@columnName)";
                cmd.Parameters.AddWithValue("@tableName", objectName);
                cmd.Parameters.AddWithValue("@columnName", columnName);
                if (cmd.ExecuteScalar() == DBNull.Value)
                    missing.Add(objectName + "." + columnName);
            }
        }

        internal static void ExecuteBatches(
            SqlConnection connection,
            SqlTransaction transaction,
            string script,
            int timeoutSeconds)
        {
            foreach (var batch in Regex.Split(
                script,
                @"^\s*GO\s*;?\s*$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(batch))
                    continue;

                using (var cmd = new SqlCommand(batch, connection, transaction))
                {
                    cmd.CommandTimeout = timeoutSeconds;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static string ReadSchema()
        {
            var script = ReadEmbeddedText(SchemaResourceName);

            if (Regex.IsMatch(
                script,
                @"^\s*(?:USE\s+|(?:DROP|ALTER|CREATE)\s+DATABASE\b)",
                RegexOptions.IgnoreCase | RegexOptions.Multiline))
            {
                throw new InvalidOperationException(
                    "QuanLyThuVien_schema.sql chỉ được chứa cấu trúc bên trong database, không được quản trị database.");
            }

            return script;
        }

        private static string ReadData()
        {
            var script = ReadEmbeddedText(DataResourceName);

            if (Regex.IsMatch(
                script,
                @"^\s*(?:USE\s+|(?:DROP|ALTER|CREATE)\s+DATABASE\b)",
                RegexOptions.IgnoreCase | RegexOptions.Multiline))
            {
                throw new InvalidOperationException(
                    "QuanLyThuVien_data.sql không được chứa lệnh quản trị database.");
            }

            if (!Regex.IsMatch(script, @"\bBEGIN\s+TRANSACTION\b", RegexOptions.IgnoreCase) ||
                !Regex.IsMatch(script, @"\bROLLBACK\s+TRANSACTION\b", RegexOptions.IgnoreCase))
            {
                throw new InvalidOperationException(
                    "QuanLyThuVien_data.sql phải có transaction và rollback để bảo vệ dữ liệu khởi tạo.");
            }

            return script;
        }

        internal static string ReadEmbeddedText(string resourceName)
        {
            using (var stream = typeof(DatabaseBootstrapper).Assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    throw new InvalidOperationException(
                        "Bản chạy thiếu resource '" + resourceName + "'. Hãy Rebuild Solution.");
                }

                using (var reader = new StreamReader(stream))
                {
                    return reader.ReadToEnd().TrimStart('\uFEFF');
                }
            }
        }

        internal static void LogMessage(string message)
        {
            try
            {
                var folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "QLThuVien");

                Directory.CreateDirectory(folder);
                File.AppendAllText(
                    Path.Combine(folder, "database-startup.log"),
                    DateTime.Now.ToString("s") + " " + message + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        internal static void Log(Exception exception)
        {
            try
            {
                var folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "QLThuVien");

                Directory.CreateDirectory(folder);
                File.AppendAllText(
                    Path.Combine(folder, "database-startup.log"),
                    DateTime.Now.ToString("s") + " " + exception + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
