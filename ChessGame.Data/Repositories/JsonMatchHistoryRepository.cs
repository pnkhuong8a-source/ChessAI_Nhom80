using System;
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
            catch
            {
                return new List<RecordedMatchItem>();
            }
        }

        public void SaveAll(List<RecordedMatchItem> items)
        {
            string? dir = Path.GetDirectoryName(_historyFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_historyFilePath, json);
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