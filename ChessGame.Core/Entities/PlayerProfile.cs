namespace ChessGame.Core.Entities
{
    public class PlayerProfile
    {
        public string Username { get; set; } = "Guest";
        public string PasswordHash { get; set; } = "";
        public bool IsGuest { get; set; } = true;
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Draws { get; set; }
        public int ConsecutiveLosses { get; set; }

        public int TotalMatches => Wins + Losses + Draws;

        public double WinRate => TotalMatches == 0
            ? 0
            : Math.Round((double)Wins / TotalMatches * 100, 1);
    }
}