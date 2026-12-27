using System.Diagnostics;
using System.Text.Json;

namespace ChessGame.Data
{
    // Cài đặt của người chơi. MusicVolume: 0 (tắt) đến 100
    public record GameSettings(bool SoundOn = true, int MusicVolume = 50);

    // Lưu cài đặt ra file settings.json để lần mở game sau vẫn còn
    public static class JsonSettings
    {
        public static GameSettings Load(string path)
        {
            if (!File.Exists(path)) return new GameSettings();
            try
            {
                return JsonSerializer.Deserialize<GameSettings>(File.ReadAllText(path)) ?? new GameSettings();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Settings] File lỗi, dùng mặc định: {ex.Message}");
                return new GameSettings();
            }
        }

        public static void Save(string path, GameSettings settings)
        {
            try
            {
                AtomicFileWriter.WriteAllText(path, JsonSerializer.Serialize(settings));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[Settings] Không lưu được cài đặt: {ex.Message}");
            }
        }
    }
}
