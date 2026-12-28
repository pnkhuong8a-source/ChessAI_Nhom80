using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;

namespace ChessGame.Data.Repositories
{
    public class JsonPracticeProgressRepository : IPracticeProgressRepository
    {
        private readonly object _lock = new();
        private readonly string _progressFilePath;

        public JsonPracticeProgressRepository(string? filePath = null)
        {
            _progressFilePath = filePath ?? AppDataPaths.PracticeProgressFile;
        }

        private static string NormalizeKey(string? username)
        {
            return string.IsNullOrWhiteSpace(username) ? "guest" : username.Trim().ToLowerInvariant();
        }

        private Dictionary<string, Dictionary<int, LevelProgressRecord>> LoadAllStore()
        {
            try
            {
                if (!File.Exists(_progressFilePath))
                    return new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);

                string json = File.ReadAllText(_progressFilePath);
                return JsonSerializer.Deserialize<Dictionary<string, Dictionary<int, LevelProgressRecord>>>(json)
                       ?? new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);
            }
            catch (JsonException ex)
            {
                Debug.WriteLine($"[PracticeProgress] File JSON bị hỏng: {ex.Message}");
                BrokenFileBackup.Save(_progressFilePath);
                return new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);
            }
            catch (IOException ex)
            {
                Debug.WriteLine($"[PracticeProgress] Lỗi đọc file: {ex.Message}");
                return new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.WriteLine($"[PracticeProgress] Không có quyền đọc file: {ex.Message}");
                return new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private void SaveAllStore(Dictionary<string, Dictionary<int, LevelProgressRecord>> store)
        {
            try
            {
                string json = JsonSerializer.Serialize(store, new JsonSerializerOptions { WriteIndented = true });
                AtomicFileWriter.WriteAllText(_progressFilePath, json);
            }
            catch (IOException ex)
            {
                Debug.WriteLine($"[PracticeProgress] Lỗi ghi file: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.WriteLine($"[PracticeProgress] Không có quyền ghi file: {ex.Message}");
            }
        }

        public Dictionary<int, LevelProgressRecord> LoadUserProgress(string? username)
        {
            lock (_lock)
            {
                var store = LoadAllStore();
                string key = NormalizeKey(username);
                return store.TryGetValue(key, out var progress)
                    ? progress
                    : new Dictionary<int, LevelProgressRecord>();
            }
        }

        public void RecordResult(string? username, int level, bool playerWon, int undoCount = 0)
        {
            if (level < 1 || level > 10) return;

            lock (_lock)
            {
                var store = LoadAllStore();
                string key = NormalizeKey(username);
                if (!store.TryGetValue(key, out var userMap))
                {
                    userMap = new Dictionary<int, LevelProgressRecord>();
                    store[key] = userMap;
                }

                if (!userMap.TryGetValue(level, out var record))
                {
                    record = new LevelProgressRecord();
                    userMap[level] = record;
                }

                record.TotalMatches++;
                if (playerWon)
                {
                    record.Wins++;
                    int earnedStars = undoCount <= 0 ? 3 : (undoCount <= 2 ? 2 : 1);
                    if (earnedStars > record.BestStars)
                        record.BestStars = earnedStars;
                }

                SaveAllStore(store);
            }
        }
        public void ResetUserProgress(string? username)
        {
            lock (_lock)
            {
                var store = LoadAllStore();
                string key = NormalizeKey(username);
                if (store.Remove(key))
                    SaveAllStore(store);
            }
        }
    }
}
