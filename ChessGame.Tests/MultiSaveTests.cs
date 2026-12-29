using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Services;
using ChessGame.Data;

namespace ChessGame.Tests
{
    public class MultiSaveTests : IDisposable
    {
        private readonly string _tempDir = Directory.CreateTempSubdirectory().FullName;
        private readonly JsonSaveStorage _storage = new();

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        private GameSaveDto CreateValidSave(
            GameMode mode,
            List<string> moves,
            DateTime savedAt,
            int initialMinutes = 10,
            int botLevel = 0,
            BotDifficulty difficulty = BotDifficulty.Medium,
            string whiteName = "Người chơi 1",
            string blackName = "Người chơi 2")
        {
            var config = new MatchConfig
            {
                Mode = mode,
                InitialMinutes = initialMinutes,
                IncrementSeconds = 0,
                BotLevel = botLevel,
                Difficulty = difficulty,
                WhitePlayerName = whiteName,
                BlackPlayerName = blackName
            };
            return new GameSaveDto(config, moves, 600, 590, 0, savedAt);
        }

        [Fact]
        public void ListGames_WithThreeSavesForSameUser_ReturnsThreeSortedNewestFirst()
        {
            string userDir = AppDataPaths.GetUserSavesDirectory("player1", _tempDir);
            string slot1 = Path.Combine(userDir, "match_oldest.json");
            string slot2 = Path.Combine(userDir, "match_middle.json");
            string slot3 = Path.Combine(userDir, "match_newest.json");

            var t1 = new DateTime(2026, 12, 20, 10, 0, 0);
            var t2 = new DateTime(2026, 12, 21, 12, 0, 0);
            var t3 = new DateTime(2026, 12, 22, 15, 30, 0);

            _storage.SaveGame(slot1, CreateValidSave(GameMode.PracticeVsBot, new List<string> { "e2e4" }, t1, botLevel: 2));
            _storage.SaveGame(slot2, CreateValidSave(GameMode.StandardLocalPvP, new List<string> { "d2d4", "d7d5" }, t2, whiteName: "PNK", blackName: "hiu"));
            _storage.SaveGame(slot3, CreateValidSave(GameMode.ArcadeQuickBot, new List<string> { "c2c4", "e7e5", "b1c3" }, t3, initialMinutes: 5, difficulty: BotDifficulty.Hard));

            var list = _storage.ListGames(userDir);

            Assert.Equal(3, list.Count);
            Assert.Equal("match_newest", list[0].MatchId);
            Assert.Equal("match_middle", list[1].MatchId);
            Assert.Equal("match_oldest", list[2].MatchId);
            Assert.Equal(3, list[0].MovesCount);
            Assert.Equal("5+0", list[0].TimeControlText);
            Assert.Equal(BotDifficulty.Hard, list[0].Difficulty);
            Assert.Equal("PNK", list[1].WhitePlayerName);
            Assert.Equal("hiu", list[1].BlackPlayerName);
            Assert.Equal(2, list[2].BotLevel);
            Assert.All(list, item => Assert.False(item.IsCorrupted));
        }

        [Fact]
        public void ListGames_ArcadeSave_DoesNotCountCardEventsAsMoves()
        {
            string userDir = AppDataPaths.GetUserSavesDirectory("player1", _tempDir);
            var events = new List<string> { "e2e4", "e7e5", "log:Rút thẻ", "card:ban-co|An dùng thẻ", "turn:White", "g1f3" };

            _storage.SaveGame(Path.Combine(userDir, "match_card.json"), CreateValidSave(GameMode.ArcadeQuickBot, events, DateTime.Now));

            Assert.Equal(3, Assert.Single(_storage.ListGames(userDir)).MovesCount);
        }

        [Fact]
        public void DeleteGame_RemovesOnlySelectedSlot()
        {
            string userDir = AppDataPaths.GetUserSavesDirectory("player2", _tempDir);
            string slotA = AppDataPaths.CreateNewSaveFilePath("player2", _tempDir);
            string slotB = AppDataPaths.CreateNewSaveFilePath("player2", _tempDir);

            _storage.SaveGame(slotA, CreateValidSave(GameMode.PracticeVsBot, new List<string> { "e2e4" }, DateTime.Now.AddMinutes(-5)));
            _storage.SaveGame(slotB, CreateValidSave(GameMode.StandardLocalPvP, new List<string> { "d2d4" }, DateTime.Now));

            _storage.DeleteGame(slotA);

            var remaining = _storage.ListGames(userDir);
            Assert.Single(remaining);
            Assert.Equal(slotB, remaining[0].FilePath);
            Assert.False(File.Exists(slotA));
            Assert.True(File.Exists(slotB));
        }

        [Fact]
        public void ListGames_WithOneCorruptedJsonAmongValidFiles_DoesNotCrashAndFlagsCorrupted()
        {
            string userDir = AppDataPaths.GetUserSavesDirectory("player3", _tempDir);
            Directory.CreateDirectory(userDir);

            string valid1 = Path.Combine(userDir, "match_v1.json");
            string valid2 = Path.Combine(userDir, "match_v2.json");
            string broken = Path.Combine(userDir, "match_broken.json");

            _storage.SaveGame(valid1, CreateValidSave(GameMode.PracticeVsBot, new List<string> { "e2e4" }, DateTime.Now.AddMinutes(-10)));
            _storage.SaveGame(valid2, CreateValidSave(GameMode.StandardLocalPvP, new List<string> { "d2d4" }, DateTime.Now));
            File.WriteAllText(broken, "{ not valid json !!!");

            var list = _storage.ListGames(userDir);

            Assert.Equal(3, list.Count);
            Assert.Equal(2, list.Count(x => !x.IsCorrupted));
            var corruptedItem = Assert.Single(list, x => x.IsCorrupted);
            Assert.Equal(broken, corruptedItem.FilePath);
            Assert.Equal("match_broken", corruptedItem.MatchId);
        }

        [Fact]
        public void GetUserSavesDirectory_MigratesLegacyFileOnce_KeepsOld_DoesNotOverwriteNew()
        {
            string savesRoot = Path.Combine(_tempDir, "saves");
            Directory.CreateDirectory(savesRoot);

            string legacyFile = Path.Combine(savesRoot, "alice.json");
            File.WriteAllText(legacyFile, "{\"legacy\":true}");

            // Lần 1: tự migrate sang saves/alice/legacy_latest.json và giữ nguyên file cũ
            string userDir = AppDataPaths.GetUserSavesDirectory("alice", _tempDir);
            string migratedFile = Path.Combine(userDir, "legacy_latest.json");

            Assert.True(File.Exists(migratedFile));
            Assert.True(File.Exists(legacyFile));
            Assert.Equal("{\"legacy\":true}", File.ReadAllText(migratedFile));

            // Lần 2: ghi đè nội dung mới vào legacy_latest.json, đảm bảo không bị file cũ ghi đè lại
            File.WriteAllText(migratedFile, "{\"updated\":true}");
            _ = AppDataPaths.GetUserSavesDirectory("alice", _tempDir);

            Assert.Equal("{\"updated\":true}", File.ReadAllText(migratedFile));
            Assert.Equal("{\"legacy\":true}", File.ReadAllText(legacyFile));
        }

        [Fact]
        public void Validate_BlocksSlotWithIllegalMove()
        {
            string userDir = AppDataPaths.GetUserSavesDirectory("player4", _tempDir);
            string badSlot = Path.Combine(userDir, "match_illegal.json");
            var badSave = CreateValidSave(GameMode.PracticeVsBot, new List<string> { "e2e5" }, DateTime.Now); // tốt Trắng không thể nhảy e2->e5
            _storage.SaveGame(badSlot, badSave);

            var loaded = _storage.LoadGame(badSlot);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(loaded));
        }
    }
}
