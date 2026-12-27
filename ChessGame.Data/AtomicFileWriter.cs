using System.IO;

namespace ChessGame.Data
{
    /// <summary>
    /// Ghi file an toàn theo cơ chế nguyên tử (ghi file tạm .tmp trước rồi mới thay thế file thật),
    /// hạn chế rủi ro hỏng dữ liệu khi mất điện hoặc ứng dụng dừng đột ngột.
    /// </summary>
    public static class AtomicFileWriter
    {
        public static void WriteAllText(string filePath, string content)
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string tempPath = filePath + ".tmp";
            File.WriteAllText(tempPath, content);
            File.Move(tempPath, filePath, overwrite: true);
        }
    }
}
