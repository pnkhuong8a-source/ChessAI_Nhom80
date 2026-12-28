using System;
using System.Collections.Generic;
using System.IO;
using ChessGame.Core.Models;
using ChessGame.Core.Services;
using ChessGame.Data;

namespace ChessGame.Tests
{
    public class DataPathsAndStatsTests : IDisposable
    {
        private readonly string _tempDir = Directory.CreateTempSubdirectory().FullName;

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Fact]
        public void EnsureMigrated_CopiesLegacyFileWhenTargetMissing_AndKeepsLegacy()
        {
            string legacy = Path.Combine(_tempDir, "legacy", "accounts.json");
            string target = Path.Combine(_tempDir, "new", "accounts.json");
            Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
            File.WriteAllText(legacy, "[{\"Username\":\"demo\"}]");

            bool migrated = AppDataPaths.EnsureMigrated(legacy, target);

            Assert.True(migrated);
            Assert.True(File.Exists(target));
            Assert.True(File.Exists(legacy)); // không xóa bản cũ
            Assert.Equal("[{\"Username\":\"demo\"}]", File.ReadAllText(target));
        }

        [Fact]
        public void EnsureMigrated_DoesNotOverwriteExistingTarget()
        {
            string legacy = Path.Combine(_tempDir, "legacy.json");
            string target = Path.Combine(_tempDir, "target.json");
            File.WriteAllText(legacy, "OLD");
            File.WriteAllText(target, "NEW");

            bool migrated = AppDataPaths.EnsureMigrated(legacy, target);

            Assert.False(migrated);
            Assert.Equal("NEW", File.ReadAllText(target));
        }

        [Fact]
        public void GetSaveFilePath_NormalizesGuestAndEscapesUsername()
        {
            string guestPath = AppDataPaths.GetSaveFilePath(null, _tempDir);
            string userPath = AppDataPaths.GetSaveFilePath("a/b c", _tempDir);

            Assert.EndsWith(Path.Combine("saves", "guest.json"), guestPath);
            Assert.EndsWith(Path.Combine("saves", "a%2Fb%20c.json"), userPath);
        }

        [Fact]
        public void ProfileStatsCalculator_ComputeSummary_UsesAccountCountersAndComputesWinRate()
        {
            var user = new UserAccountRecord { Wins = 3, Losses = 1, Draws = 2 };
            var summary = ProfileStatsCalculator.ComputeSummary(user, Array.Empty<RecordedMatchItem>());

            Assert.Equal(6, summary.TotalMatches);
            Assert.Equal(50.0, summary.WinRatePercent);
        }

        [Fact]
        public void ProfileStatsCalculator_ComputeSummary_GuestCountsFromHistory()
        {
            var matches = new List<RecordedMatchItem>
            {
                new() { Outcome = "Win" },
                new() { Outcome = "Loss" },
                new() { Outcome = "Draw" }
            };

            var summary = ProfileStatsCalculator.ComputeSummary(null, matches);

            Assert.Equal(1, summary.Wins);
            Assert.Equal(1, summary.Losses);
            Assert.Equal(1, summary.Draws);
            Assert.Equal(3, summary.TotalMatches);
            Assert.Equal(33.3, summary.WinRatePercent);
        }

        [Theory]
        [InlineData("Thắng", "Win")]
        [InlineData("Thua", "Loss")]
        [InlineData("Hòa", "Draw")]
        public void ProfileStatsCalculator_MapLegacyRecord_MapsOutcomeAndMetadata(string vnResult, string expectedCode)
        {
            var rec = new MatchHistoryRecord
            {
                ModeTitle = "Đấu Luyện AI",
                OpponentName = "Bot Cấp 03",
                PlayerSide = "Quân Trắng",
                TotalMoves = 28,
                Result = vnResult,
                Reason = "Chiếu hết",
                PlayedAt = new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc)
            };

            var item = ProfileStatsCalculator.MapLegacyRecord("student", rec);

            Assert.Equal("student", item.Username);
            Assert.Equal(expectedCode, item.Outcome);
            Assert.Equal("Bot Cấp 03", item.OpponentName);
            Assert.Equal("Quân Trắng • 28 nước", item.ModeSub);
        }

        [Fact]
        public void ProfileStatsCalculator_ComputeRankTitle_RequiresMinimumMatchesBeforeRanking()
        {
            var zero = ProfileStatsCalculator.ComputeRankTitle(0, 0, 0.0);
            var oneWin = ProfileStatsCalculator.ComputeRankTitle(1, 1, 100.0);
            var twoWins = ProfileStatsCalculator.ComputeRankTitle(2, 2, 100.0);
            var strategist = ProfileStatsCalculator.ComputeRankTitle(3, 2, 66.7);
            var grandmaster = ProfileStatsCalculator.ComputeRankTitle(6, 5, 83.3);
            var rising = ProfileStatsCalculator.ComputeRankTitle(4, 1, 25.0);

            Assert.Equal("Tân Kỳ Thủ", zero.Title);
            Assert.Equal("Tân Kỳ Thủ", oneWin.Title);
            Assert.Contains("2 ván", oneWin.Detail);
            Assert.Equal("Tân Kỳ Thủ", twoWins.Title);
            Assert.Contains("1 ván", twoWins.Detail);
            Assert.Equal("Chiến Thuật Gia", strategist.Title);
            Assert.Equal("Đại Kiện Tướng", grandmaster.Title);
            Assert.Equal("Kỳ Thủ Triển Vọng", rising.Title);
        }
    }
}
