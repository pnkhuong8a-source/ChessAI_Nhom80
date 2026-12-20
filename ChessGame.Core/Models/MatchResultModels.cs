using System.Collections.Generic;

namespace ChessGame.Core.Models
{
    public enum MatchResultType
    {
        Victory,
        Defeat,
        Draw
    }

    public record MatchResultSummary(
        MatchResultType Outcome,
        string ModeTitle,
        string ReasonSubtitle,
        string PlayerName,
        string PlayerSideSubtitle,
        int PlayerMovesCount,
        string PlayerAccuracy,
        string OpponentName,
        string OpponentSideSubtitle,
        int OpponentMovesCount,
        string OpponentAccuracy,
        string HighlightMovesText,
        string RemainingTimeText,
        string EvalSummaryText,
        int TotalMoves,
        bool IsLocalPvP = false,
        IReadOnlyList<double>? EvalHistory = null
    )
    {
        public static MatchResultSummary CreateSample(MatchResultType type, string reason = "") => type switch
        {
            MatchResultType.Victory => new(
                MatchResultType.Victory,
                "ĐẤU GIẢI TRÍ  •  52 THẺ BÀI",
                string.IsNullOrWhiteSpace(reason) ? "Chiếu hết bằng quân Hậu tại nước thứ 38" : reason,
                "Người chơi 1", "Cầm quân Trắng", 19, "89.4%",
                "Bot Chiến Thuật", "Cầm quân Đen", 19, "76.2%",
                "38 nước • Hơn 12 điểm",
                "04:22",
                "+12.4 (Chiếu hết)",
                38,
                false
            ),
            MatchResultType.Defeat => new(
                MatchResultType.Defeat,
                "ĐẤU LUYỆN  •  CẤP ĐỘ TRUNG BÌNH",
                string.IsNullOrWhiteSpace(reason) ? "Ván đấu kết thúc trước áp lực thế trận" : reason,
                "Người chơi 1", "Cầm quân Trắng", 16, "74.8%",
                "Bot Luyện Tập", "Cầm quân Đen", 15, "91.2%",
                "31 nước • Kém 8 điểm",
                "02:52",
                "-8.6 (Ưu thế Đen)",
                31,
                false
            ),
            _ => new(
                MatchResultType.Draw,
                "ĐẤU THƯỜNG  •  1VS1 CÙNG MÁY",
                string.IsNullOrWhiteSpace(reason) ? "Hai kỳ thủ hòa cờ trong thế cân bằng" : reason,
                "Người chơi 1", "Cầm quân Trắng", 22, "84.5%",
                "Người chơi 2", "Cầm quân Đen", 22, "84.1%",
                "44 nước • Thế cân bằng",
                "03:15",
                "0.00 (Thế cân bằng)",
                44,
                true
            )
        };
    }
}