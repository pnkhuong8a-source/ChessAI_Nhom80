using System;
using System.Collections.Generic;
using System.Linq;
using ChessGame.Core.Models;

namespace ChessGame.Core.Services
{
    public sealed record ProfileStatsSummary(int Wins, int Losses, int Draws, int TotalMatches, double WinRatePercent);

    public sealed record RankTitleInfo(string Title, string Detail, string Symbol);

    /// <summary>
    /// Tính toán thống kê hồ sơ người chơi, danh hiệu phong độ và chuyển đổi dự phòng lịch sử trận đấu cũ.
    /// Tách khỏi ProfileView (WinForms) để dễ bảo trì và kiểm thử tự động độc lập.
    /// </summary>
    public static class ProfileStatsCalculator
    {
        public const int MinMatchesForRanking = 3;

        public static ProfileStatsSummary ComputeSummary(UserAccountRecord? user, IReadOnlyCollection<RecordedMatchItem> userMatches)
        {
            int wins = user?.Wins ?? userMatches.Count(m => string.Equals(m.Outcome, "Win", StringComparison.OrdinalIgnoreCase));
            int losses = user?.Losses ?? userMatches.Count(m => string.Equals(m.Outcome, "Loss", StringComparison.OrdinalIgnoreCase));
            int draws = user?.Draws ?? userMatches.Count(m => string.Equals(m.Outcome, "Draw", StringComparison.OrdinalIgnoreCase));
            int total = wins + losses + draws;
            double winRate = total > 0 ? Math.Round(wins * 100.0 / total, 1) : 0.0;
            return new ProfileStatsSummary(wins, losses, draws, total, winRate);
        }

        public static RankTitleInfo ComputeRankTitle(int totalMatches, int wins, double winRatePercent)
        {
            if (totalMatches <= 0)
            {
                return new RankTitleInfo(
                    Title: "Tân Kỳ Thủ",
                    Detail: "Chưa có trận đấu nào được ghi nhận",
                    Symbol: "♟");
            }

            if (totalMatches < MinMatchesForRanking)
            {
                int remaining = MinMatchesForRanking - totalMatches;
                return new RankTitleInfo(
                    Title: "Tân Kỳ Thủ",
                    Detail: $"Chơi thêm {remaining} ván để xếp hạng phong độ",
                    Symbol: "♟");
            }

            if (winRatePercent >= 70.0 && wins >= 5)
            {
                return new RankTitleInfo(
                    Title: "Đại Kiện Tướng",
                    Detail: $"Tỷ lệ thắng ấn tượng {winRatePercent:0.0}% ({wins} thắng)",
                    Symbol: "♛");
            }

            if (winRatePercent >= 50.0)
            {
                return new RankTitleInfo(
                    Title: "Chiến Thuật Gia",
                    Detail: $"Phong độ ổn định • Tỷ lệ thắng {winRatePercent:0.0}%",
                    Symbol: "♞");
            }

            return new RankTitleInfo(
                Title: "Kỳ Thủ Triển Vọng",
                Detail: $"Đã hoàn thành {totalMatches} ván • {winRatePercent:0.0}% thắng",
                Symbol: "♜");
        }

        public static RecordedMatchItem MapLegacyRecord(string username, MatchHistoryRecord record)
        {
            string outcomeCode = record.Result switch
            {
                "Thắng" => "Win",
                "Thua" => "Loss",
                _ => "Draw"
            };

            return new RecordedMatchItem
            {
                Username = username,
                ModeTitle = record.ModeTitle,
                ModeSub = $"{record.PlayerSide} • {record.TotalMoves} nước",
                OpponentName = record.OpponentName,
                OpponentSub = record.Reason,
                Outcome = outcomeCode,
                PlayedAtUtc = record.PlayedAt.Kind == DateTimeKind.Utc
                    ? record.PlayedAt
                    : record.PlayedAt.ToUniversalTime()
            };
        }
    }
}
