namespace ChessGame.Core.Enums
{
    public enum PieceColor
    {
        White,
        Black
    }

    public enum PieceType
    {
        King,
        Queen,
        Rook,
        Bishop,
        Knight,
        Pawn
    }

    public enum GameStatus
    {
        Playing,
        Check,
        Checkmate,
        Stalemate,
        Draw
    }

    public enum GameMode
    {
        PracticeVsBot,      // Đấu luyện với Bot
        StandardLocalPvP,   // Đấu thường 1vs1 trên cùng 1 máy
        ArcadeQuickBot,     // Đấu giải trí - Vào nhanh (vs Bot)
        ArcadeLocalRoom     // Đấu giải trí - Tạo phòng 1vs1 (cùng máy)
    }

    public enum BotDifficulty
    {
        Easy = 1,
        Medium = 2,
        Hard = 3
    }
}