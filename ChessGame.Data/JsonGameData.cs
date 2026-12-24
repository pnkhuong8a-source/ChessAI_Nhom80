using System.Text.Json;
using System.Text.Json.Serialization;
using ChessGame.Core.AI;
using ChessGame.Core.Arcade;
using ChessGame.Core.Exceptions;

namespace ChessGame.Data
{
    // Đọc dữ liệu game (thẻ bài, cấp độ bot) từ file JSON. Sửa file JSON là game đổi theo, không cần build lại.
    public static class JsonGameData
    {
        // Cho phép ghi tên hiệu ứng bằng chữ trong JSON, ví dụ "PawnSprint"
        private static readonly JsonSerializerOptions _options = new() { Converters = { new JsonStringEnumConverter() } };

        public static void LoadAll(string folder)
        {
            TacticalCardCatalog.UseCards(ReadList<TacticalCard>(Path.Combine(folder, "cards.json")));
            BotMoveSelector.UseLevels(ReadList<BotLevel>(Path.Combine(folder, "bot_levels.json")));
        }

        private static List<T> ReadList<T>(string path)
        {
            try
            {
                return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path), _options)
                       ?? throw new SaveCorruptedException($"File {Path.GetFileName(path)} bị trống.");
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                throw new SaveCorruptedException($"Không đọc được file {Path.GetFileName(path)}.", ex);
            }
        }
    }
}
