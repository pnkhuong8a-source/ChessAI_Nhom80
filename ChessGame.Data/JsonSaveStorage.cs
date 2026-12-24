using System.Text.Json;
using ChessGame.Core.Entities;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;

namespace ChessGame.Data
{
    public class JsonSaveStorage : ISaveStorage
    {
        private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

        public void SaveGame(string filePath, GameSaveDto saveData)
        {
            string? dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(saveData, _jsonOptions);
            File.WriteAllText(filePath, json);
        }

        public GameSaveDto LoadGame(string filePath)
        {
            if (!File.Exists(filePath))
                throw new SaveCorruptedException($"Không tìm thấy tệp lưu ván đấu: {filePath}");

            try
            {
                string json = File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<GameSaveDto>(json);
                if(data == null || data.Config == null || data.Moves == null)
                    throw new SaveCorruptedException("Dữ liệu ván đấu trong file JSON bị trống hoặc thiếu trường.");
                return data;
            }
            catch (JsonException ex)
            {
                throw new SaveCorruptedException("Định dạng tệp JSON lưu game bị hỏng.", ex);
            }
        }
    }
}
