using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;
namespace ChessGame.Core.Interfaces
{
    public record GameSaveDto(MatchConfig Config, List<string> Moves, int WhiteSeconds, int BlackSeconds, int UndoUsedCount, DateTime SavedAt, ArcadeSaveDto? Arcade = null);

    // Phần chỉ có ở ván giải trí: bộ bài, thẻ đang giữ, quân đã ăn
    public record ArcadeSaveDto(
        List<TacticalCard> Deck, TacticalCard? WhiteCard, TacticalCard? BlackCard,
        bool WhiteExtraTurn, bool BlackExtraTurn, int BotCardHeldTurns, int LastMilestone,
        List<PieceType> CapturedByWhite, List<PieceType> CapturedByBlack);

    public interface ISaveStorage
    {
        void SaveGame(string filePath, GameSaveDto saveData);
        GameSaveDto LoadGame(string filePath);
    }
}