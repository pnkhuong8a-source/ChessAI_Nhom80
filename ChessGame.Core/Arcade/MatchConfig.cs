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

        public bool IsArcadeMode => Mode is GameMode.ArcadeQuickBot or GameMode.ArcadeLocalRoom;
        public bool IsLocalPvP => Mode is GameMode.StandardLocalPvP or GameMode.ArcadeLocalRoom;
        public bool IsVsBot => !IsLocalPvP;

        public string TimeControlText => InitialMinutes <= 0
            ? "Tự do"
            : $"{InitialMinutes}+{IncrementSeconds}";

        public string GetModeDisplayName() => Mode switch
        {
            GameMode.PracticeVsBot => "Đấu Luyện (vs Bot)",
            GameMode.StandardLocalPvP => "Đấu Thường 1vs1",
            GameMode.ArcadeQuickBot => "Đấu Giải Trí • Vào Nhanh (vs Bot)",
            GameMode.ArcadeLocalRoom => "Đấu Giải Trí • Phòng 1vs1",
            _ => "Cờ Vua"
        };
    }
}