using System;

namespace ChessGame.Core.Models
{
    public class MatchHistoryRecord
    {
        public DateTime PlayedAt { get; set; } = DateTime.Now;
        public string ModeTitle { get; set; } = string.Empty;
        public string OpponentName { get; set; } = string.Empty;
        public string PlayerSide { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public int TotalMoves { get; set; } = 0;
        public int TotalPlies { get; set; } = 0;
        public int DurationSeconds { get; set; } = 0;
        public string Accuracy { get; set; } = string.Empty;
        public string MovesNotation { get; set; } = string.Empty;
    }
}