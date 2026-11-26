using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using QLThuVien.ET.QuanLySach;

namespace QLThuVien.DAL.CoSoDuLieu
{
    /// <summary>
    /// Nâng cấp an toàn database đã tồn tại lên schema runtime hiện tại.
    /// Database mới không cần chạy lại chuỗi migration lịch sử: schema gốc đã là baseline mới nhất.
    /// </summary>
    internal static class DatabaseSchemaUpgrader
    {
        private const string HistoryTable = "dbo.__QLThuVienSchemaMigration";
        private const string UpgradeResourceName = "QLThuVien.Database.Upgrade.sql";
        private const string SupplierMigrationKey = "supplier_master_catalog";

        private sealed class MigrationSpec
        {
            public string Key { get; set; }
            public string Description { get; set; }
        }

        private static readonly MigrationSpec[] Migrations =
        {
            new MigrationSpec
            {
                Key = "phase2_reader_card_status",
                Description = "Phase 2 - Độc giả và Thẻ thư viện"
            },
            new MigrationSpec
            {
                Key = "phase4_circulation_copy_status",
                Description = "Phase 4 - Mượn/Trả và tình trạng Bản sách"
            },
            new MigrationSpec
            {
                Key = "phase5_penalties",
                Description = "Phase 5 - Khoản phạt và bồi thường"
            },
            new MigrationSpec
            {
                Key = "phase3_supplement_after_phase6_location",
                Description = "Phase 3 bổ sung - Kệ sách/Vị trí sách"
            },
            new MigrationSpec
            {
                Key = SupplierMigrationKey,
                Description = "Danh mục nhà cung cấp và liên kết phiếu nhập"
            },
            new MigrationSpec
            {
                Key = "policy_additions_2026",
                Description = "Bổ sung bốn cấu hình chính sách thư viện"
            },
            new MigrationSpec
            {
                Key = "receipt_edit_window_72h",
                Description = "Thời điểm tạo và hạn chỉnh sửa phiếu nhập (UTC)"
            },
            new MigrationSpec
            {
                Key = "keyword_soft_status_2026",
                Description = "Từ khóa: trạng thái ngừng sử dụng, bảo toàn liên kết đầu sách"
            },
            new MigrationSpec
            {
                Key = "profile_avatar_binary",
                Description = "Ảnh đại diện tài khoản"
            },
            new MigrationSpec
            {
                Key = "account_status_history",
                Description = "Lịch sử khóa và mở khóa tài khoản"
            }
        };

        private static readonly Lazy<Dictionary<string, string>> UpgradeScripts =
            new Lazy<Dictionary<string, string>>(() =>
                ParseUpgradeScript(DatabaseBootstrapper.ReadEmbeddedText(UpgradeResourceName)));

        private static Dictionary<string, string> ParseUpgradeScript(string script)
        {
            // Mỗi mục trong SQL phải khớp mã và thứ tự đã dùng từ trước trong lịch sử migration.
            var markers = Regex.Matches(script, @"^-- @migration ([a-z0-9_]+)[ \t]*\r?$", RegexOptions.Multiline);
            if (markers.Count != Migrations.Length)
                throw new InvalidOperationException("QuanLyThuVien_upgrade.sql phải chứa đúng " + Migrations.Length + " phần migration.");

            var scripts = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < Migrations.Length; i++)
            {
                var marker = markers[i];
                string key = marker.Groups[1].Value;
                if (key != Migrations[i].Key)
                    throw new InvalidOperationException("Sai thứ tự hoặc mã migration. Cần '" + Migrations[i].Key + "', tìm thấy '" + key + "'.");

                int start = marker.Index + marker.Length;
                int end = i + 1 < markers.Count ? markers[i + 1].Index : script.Length;
                string section = script.Substring(start, end - start);
                if (string.IsNullOrWhiteSpace(section))
                    throw new InvalidOperationException("Migration '" + key + "' không có nội dung.");
                scripts.Add(key, section);
            }

            return scripts;
        }

        public static void UpgradeExistingDatabase(SqlConnection db)
        {
            var scripts = UpgradeScripts.Value;
            EnsureHistoryTable(db, null);

            foreach (var migration in Migrations)
            {
                if (IsApplied(db, migration.Key))
                {
                    DatabaseBootstrapper.LogMessage(
                        "Migration đã hoàn tất trước đó, bỏ qua: " + migration.Description + ".");
                    continue;
                }

                DatabaseBootstrapper.LogMessage("Bắt đầu migration: " + migration.Description + ".");
                try
                {
                    // GO chỉ ngăn cách các lô lệnh. SQL và dòng lịch sử cùng được xác nhận khi giao dịch hoàn tất.
                    var isolation = migration.Key == SupplierMigrationKey
                        ? IsolationLevel.Serializable
                        : IsolationLevel.ReadCommitted;
                    using (var tx = db.BeginTransaction(isolation))
                    {
                        DatabaseBootstrapper.ExecuteBatches(db, tx, scripts[migration.Key], 300);
                        MarkApplied(db, tx, migration.Key, "Applied by DatabaseSchemaUpgrader");
                        tx.Commit();
                    }
                    DatabaseBootstrapper.LogMessage("Migration thành công: " + migration.Description + ".");
                }
                catch (Exception ex)
                {
                    DatabaseBootstrapper.LogMessage(
                        "Migration THẤT BẠI: " + migration.Description + " - " + ex.Message);
                    throw new InvalidOperationException(
                        "Không thể nâng cấp cơ sở dữ liệu tại bước '" + migration.Description + "'. " +
                        "Dữ liệu hiện có không bị xóa. Xem database-startup.log để biết chi tiết.", ex);
                }
            }
        }

        public static void CompletePendingSupplierBackfill(SqlConnection db)
        {
            using(var cmd=db.CreateCommand())
            {
                cmd.CommandText=@"SELECT COUNT(*) FROM dbo.PhieuNhapSach
WHERE NhaCungCapId IS NULL AND NULLIF(LTRIM(RTRIM(NhaCungCap)),N'') IS NOT NULL";
                if(Convert.ToInt32(cmd.ExecuteScalar())==0)return;
            }
            BackfillNewDatabaseAfterSeed(db);
        }

        // Newly created databases seed legacy PhieuNhapSach text after baseline creation.
        // Run the same idempotent backfill after seed; do not regenerate or delete receipts.
        public static void BackfillNewDatabaseAfterSeed(SqlConnection db)
        {
            var script = UpgradeScripts.Value[SupplierMigrationKey];
            using (var tx = db.BeginTransaction(IsolationLevel.Serializable))
            {
                DatabaseBootstrapper.ExecuteBatches(db, tx, script, 300);
                tx.Commit();
            }
        }

        /// <summary>
        /// Schema tạo mới đã bao gồm toàn bộ thay đổi của các phase trước.
        /// Chỉ ghi baseline để lần F5 sau không chạy migration lịch sử lên DB mới.
        /// </summary>
        public static void MarkLatestBaseline(SqlConnection db, SqlTransaction transaction)
        {
            EnsureHistoryTable(db, transaction);
            foreach (var migration in Migrations)
                MarkApplied(db, transaction, migration.Key, "Baseline - schema mới nhất được tạo trực tiếp");
        }

        private static void EnsureHistoryTable(SqlConnection db, SqlTransaction transaction)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = @"
IF OBJECT_ID(N'dbo.__QLThuVienSchemaMigration', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.__QLThuVienSchemaMigration
    (
        MigrationKey NVARCHAR(120) NOT NULL
            CONSTRAINT PK___QLThuVienSchemaMigration PRIMARY KEY,
        AppliedAt DATETIME2 NOT NULL
            CONSTRAINT DF___QLThuVienSchemaMigration_AppliedAt DEFAULT SYSDATETIME(),
        Note NVARCHAR(300) NULL
    );
END;";
                cmd.ExecuteNonQuery();
            }
        }

        private static bool IsApplied(SqlConnection db, string key)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.CommandText =
                    "SELECT COUNT(*) FROM " + HistoryTable + " WHERE MigrationKey=@key";
                cmd.Parameters.AddWithValue("@key", key);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static void MarkApplied(SqlConnection db, SqlTransaction transaction, string key, string note)
        {
            using (var cmd = db.CreateCommand())
            {
                cmd.Transaction = transaction;
                cmd.CommandText = @"
IF NOT EXISTS
(
    SELECT 1
    FROM dbo.__QLThuVienSchemaMigration
    WHERE MigrationKey=@key
)
BEGIN
    INSERT INTO dbo.__QLThuVienSchemaMigration(MigrationKey,AppliedAt,Note)
    VALUES(@key,SYSDATETIME(),@note);
END;";
                cmd.Parameters.AddWithValue("@key", key);
                cmd.Parameters.AddWithValue("@note", (object)note ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
