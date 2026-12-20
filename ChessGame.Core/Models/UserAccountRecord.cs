using System.Collections.Generic;

namespace ChessGame.Core.Models
{
    public class UserAccountRecord
    {
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Nationality { get; set; } = "Việt Nam";
        public string AvatarId { get; set; } = "knight";
        public int Wins { get; set; } = 0;
        public int Losses { get; set; } = 0;
        public int Draws { get; set; } = 0;
        public List<MatchHistoryRecord> MatchHistory { get; set; } = new();
    }
}