using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade
{
    public class MatchConfig
    {
        public bool EnableAiHint { get; set; } = true;
        public bool EnableBlunderWarning { get; set; } = true;
        public GameMode Mode { get; set; } = GameMode.PracticeVsBot;
        public PieceColor HumanColor { get; set; } = PieceColor.White;
        public BotDifficulty Difficulty { get; set; } = BotDifficulty.Medium;
        public int BotLevel { get; set; } = 0;

        public string WhitePlayerName { get; set; } = "Người chơi 1";
        public string BlackPlayerName { get; set; } = "Người chơi 2";

        public int InitialMinutes { get; set; } = 10;
        public int IncrementSeconds { get; set; } = 0;
        public bool AutoFlipBoardInPvP { get; set; } = false;

        public bool IsLocalPvP => Mode is GameMode.StandardLocalPvP or GameMode.ArcadeLocalRoom;

        public string TimeControlText => InitialMinutes <= 0
            ? "Tự do"
            : $"{InitialMinutes}+{IncrementSeconds}";
    }
}