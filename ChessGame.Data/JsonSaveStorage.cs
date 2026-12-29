using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;

namespace ChessGame.Data
{
    public class JsonSaveStorage : ISaveStorage, ISaveLibrary
    {
        private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

        public void SaveGame(string filePath, GameSaveDto saveData)
        {
            string json = JsonSerializer.Serialize(saveData, _jsonOptions);
            AtomicFileWriter.WriteAllText(filePath, json);
        }

        public GameSaveDto LoadGame(string filePath)
        {
            if (!File.Exists(filePath))
                throw new SaveCorruptedException($"Không tìm thấy tệp lưu ván đấu: {filePath}");

            try
            {
                string json = File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<GameSaveDto>(json);
                if (data == null || data.Config == null || data.Moves == null)
                    throw new SaveCorruptedException("Dữ liệu ván đấu trong file JSON bị trống hoặc thiếu trường.");
                return data;
            }
            catch (JsonException ex)
            {
                throw new SaveCorruptedException("Định dạng tệp JSON lưu game bị hỏng.", ex);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new SaveCorruptedException("Không đọc được tệp lưu ván đấu (lỗi quyền hoặc ổ đĩa).", ex);
            }
        }

        public IReadOnlyList<SavedMatchSummary> ListGames(string userSavesDirectory)
        {
            if (string.IsNullOrWhiteSpace(userSavesDirectory) || !Directory.Exists(userSavesDirectory))
                return Array.Empty<SavedMatchSummary>();

            var summaries = new List<SavedMatchSummary>();
            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(userSavesDirectory, "*.json");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[JsonSaveStorage] Không thể quét thư mục lưu '{userSavesDirectory}': {ex.Message}");
                return Array.Empty<SavedMatchSummary>();
            }

            foreach (string file in files)
            {
                string matchId = Path.GetFileNameWithoutExtension(file);
                try
                {
                    var data = LoadGame(file);
                    summaries.Add(new SavedMatchSummary(
                        FilePath: file,
                        MatchId: matchId,
                        Mode: data.Config.Mode,
                        TimeControlText: data.Config.TimeControlText,
                        MovesCount: data.Moves.Count(m => m != null && !m.Contains(':')),   // không đếm dòng dùng thẻ, rút thẻ, đi kép
                        SavedAt: data.SavedAt,
                        IsCorrupted: false,
                        BotLevel: data.Config.BotLevel,
                        Difficulty: data.Config.Difficulty,
                        WhitePlayerName: data.Config.WhitePlayerName ?? string.Empty,
                        BlackPlayerName: data.Config.BlackPlayerName ?? string.Empty,
                        HumanColor: data.Config.HumanColor));
                }
                catch (SaveCorruptedException ex)
                {
                    Debug.WriteLine($"[JsonSaveStorage] Phát hiện file lưu hỏng '{file}': {ex.Message}");
                    DateTime fallbackTime = DateTime.MinValue;
                    try
                    {
                        fallbackTime = File.GetLastWriteTime(file);
                    }
                    catch (Exception ioEx) when (ioEx is IOException or UnauthorizedAccessException)
                    {
                        Debug.WriteLine($"[JsonSaveStorage] Không đọc được thời gian file '{file}': {ioEx.Message}");
                    }

                    summaries.Add(new SavedMatchSummary(
                        FilePath: file,
                        MatchId: matchId,
                        Mode: default,
                        TimeControlText: string.Empty,
                        MovesCount: 0,
                        SavedAt: fallbackTime,
                        IsCorrupted: true));
                }
            }

            return summaries.OrderByDescending(s => s.SavedAt).ToList();
        }

        public void DeleteGame(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return;

            try
            {
                File.Delete(filePath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[JsonSaveStorage] Không thể xóa tệp lưu '{filePath}': {ex.Message}");
            }
        }
    }
}
