using System;
using System.Diagnostics;
using System.IO;

namespace ChessGame.Data.Repositories
{
    // File đọc bị lỗi -> chép sang file .bak để không mất dữ liệu cũ
    public static class BrokenFileBackup
    {
        public static void Save(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Copy(path, $"{path}.loi_{DateTime.Now:yyyyMMdd_HHmmss}.bak", overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Backup] Không sao lưu được file lỗi: {ex.Message}");
            }
        }
    }
}