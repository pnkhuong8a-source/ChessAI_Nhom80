using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ChessGame.Core.Models;

namespace ChessGame.Data.Repositories
{
    public class JsonMatchHistoryRepository : IMatchHistoryRepository
    {
        private readonly string _historyFilePath;

        public JsonMatchHistoryRepository(string? filePath = null)
        {
            _historyFilePath = filePath ?? Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "Data",
                "match_history.json");
        }

        public List<RecordedMatchItem> LoadAll()
        {
            try
            {
                if (!File.Exists(_historyFilePath))
                    return new List<RecordedMatchItem>();

                string json = File.ReadAllText(_historyFilePath);
                return JsonSerializer.Deserialize<List<RecordedMatchItem>>(json) ?? new List<RecordedMatchItem>();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[MatchHistory] Không đọc được lịch sử trận: {ex.Message}");
                BackupBrokenFile(_historyFilePath);   // giữ lại dữ liệu cũ trước khi bị ghi đè
                return new List<RecordedMatchItem>();
            }
        }

        public void SaveAll(List<RecordedMatchItem> items)
        {
            try
            {
                string? dir = Path.GetDirectoryName(_historyFilePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_historyFilePath + ".tmp", json);                       // ghi ra file tạm trước
                File.Move(_historyFilePath + ".tmp", _historyFilePath, overwrite: true); // xong mới thay file thật
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[MatchHistory] Không ghi được lịch sử trận: {ex.Message}");
            }
        }

        // File đọc bị lỗi -> chép sang file .bak để không mất dữ liệu cũ
        private static void BackupBrokenFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Copy(path, $"{path}.loi_{DateTime.Now:yyyyMMdd_HHmmss}.bak", overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[MatchHistory] Không sao lưu được file lỗi: {ex.Message}");
            }
        }

        public List<RecordedMatchItem> RecordResult(
            string username,
            string modeTitle,
            string modeSub,
            string opponentName,
            string opponentSub,
            string outcome)
        {
            var allMatches = LoadAll();
            allMatches.Insert(0, new RecordedMatchItem
            {
                Username = username,
                ModeTitle = modeTitle,
                ModeSub = modeSub,
                OpponentName = opponentName,
                OpponentSub = opponentSub,
                Outcome = outcome,
                PlayedAtUtc = DateTime.UtcNow
            });

            if (allMatches.Count > 200)
            {
                allMatches = allMatches.Take(200).ToList();
            }

            SaveAll(allMatches);
            return allMatches;
        }
    }
}