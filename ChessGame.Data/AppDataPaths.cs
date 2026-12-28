using System;
using System.Diagnostics;
using System.IO;

namespace ChessGame.Data
{
    /// <summary>
    /// Quản lý tập trung toàn bộ đường dẫn dữ liệu người dùng dưới %LocalAppData%\ChessGameApp\.
    /// Hỗ trợ di chuyển tự động (an toàn, không xóa bản gốc) từ các đường dẫn phiên bản cũ trong BaseDirectory.
    /// </summary>
    public static class AppDataPaths
    {
        public const string AppFolderName = "ChessGameApp";

        public static string DefaultRootDirectory =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName);

        public static string AccountsFile =>
            GetMigratedPath(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "accounts.json"),
                Path.Combine(DefaultRootDirectory, "accounts.json"));

        // Không chép file cũ sang: bỏ chọn "Ghi nhớ" là xóa file này, chép lại thì tên cũ sẽ hiện ra lần nữa
        public static string RememberLoginFile =>
            Path.Combine(DefaultRootDirectory, "remember_login.json");

        public static string PracticeProgressFile =>
            Path.Combine(DefaultRootDirectory, "practice_progress.json");

        public static string MatchHistoryFile =>
            GetMigratedPath(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "match_history.json"),
                Path.Combine(DefaultRootDirectory, "history", "match_history.json"));

        public static string SettingsFile =>
            GetMigratedPath(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json"),
                Path.Combine(DefaultRootDirectory, "settings.json"));

        private static string EscapeUsername(string? username) =>
            Uri.EscapeDataString(string.IsNullOrWhiteSpace(username) ? "guest" : username.Trim());

        public static string GetSaveFilePath(string? username, string? rootDirectory = null)
        {
            string safeUser = EscapeUsername(username);
            string fileName = safeUser + ".json";
            string targetRoot = rootDirectory ?? DefaultRootDirectory;
            string targetPath = Path.Combine(targetRoot, "saves", fileName);

            // Chỉ tự động sao chép dữ liệu cũ khi chạy ở đường dẫn mặc định (không chạy trong unit test có rootDirectory riêng)
            if (rootDirectory == null)
            {
                string legacyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves", fileName);
                EnsureMigrated(legacyPath, targetPath);
            }

            return targetPath;
        }

        public static string GetUserSavesDirectory(string? username, string? rootDirectory = null)
        {
            string safeUser = EscapeUsername(username);
            string targetRoot = rootDirectory ?? DefaultRootDirectory;
            string userSavesDir = Path.Combine(targetRoot, "saves", safeUser);

            // Đã có thư mục riêng tức là đã chép ván cũ rồi. Chép lần nữa thì ván đã xóa sẽ hiện lại.
            if (Directory.Exists(userSavesDir)) return userSavesDir;

            // Migration an toàn (1 lần, không xóa file cũ, không ghi đè file mới)
            string legacyFlatFile = Path.Combine(targetRoot, "saves", safeUser + ".json");
            string migratedTarget = Path.Combine(userSavesDir, "legacy_latest.json");
            EnsureMigrated(legacyFlatFile, migratedTarget);

            if (rootDirectory == null)
            {
                string baseLegacyFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves", safeUser + ".json");
                EnsureMigrated(baseLegacyFile, migratedTarget);
            }

            return userSavesDir;
        }

        public static string CreateNewSaveFilePath(string? username, string? rootDirectory = null)
        {
            string userSavesDir = GetUserSavesDirectory(username, rootDirectory);
            string shortGuid = Guid.NewGuid().ToString("N")[..8];
            string fileName = $"match_{DateTime.Now:yyyyMMdd_HHmmss}_{shortGuid}.json";
            return Path.Combine(userSavesDir, fileName);
        }

        private static string GetMigratedPath(string legacyPath, string targetPath)
        {
            EnsureMigrated(legacyPath, targetPath);
            return targetPath;
        }

        /// <summary>
        /// Sao chép một lần từ đường dẫn cũ sang đường dẫn mới nếu tệp mới chưa tồn tại.
        /// Giữ nguyên tệp cũ làm bản dự phòng, không bao giờ ghi đè tệp mới đã có.
        /// </summary>
        public static bool EnsureMigrated(string legacyPath, string targetPath)
        {
            try
            {
                if (File.Exists(targetPath) || !File.Exists(legacyPath))
                    return false;

                string? targetDir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDir))
                    Directory.CreateDirectory(targetDir);

                File.Copy(legacyPath, targetPath, overwrite: false);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[AppDataPaths] Không thể di chuyển dữ liệu cũ '{legacyPath}' -> '{targetPath}': {ex.Message}");
                return false;
            }
        }
    }
}
