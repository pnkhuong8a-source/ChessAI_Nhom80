using System;

namespace ChessGame.Core.Models
{
    public sealed class RecordedMatchItem
    {
        public string Username { get; set; } = string.Empty;
        public string ModeTitle { get; set; } = string.Empty;
        public string ModeSub { get; set; } = string.Empty;
        public string OpponentName { get; set; } = string.Empty;
        public string OpponentSub { get; set; } = string.Empty;
        /// <summary>"Win", "Loss", hoặc "Draw"</summary>
        public string Outcome { get; set; } = "Draw";
        public DateTime PlayedAtUtc { get; set; } = DateTime.UtcNow;
    }
}