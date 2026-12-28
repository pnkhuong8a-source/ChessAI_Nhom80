using System;
using System.Collections.Generic;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Interfaces
{
    public record SavedMatchSummary(
        string FilePath,
        string MatchId,
        GameMode Mode,
        string TimeControlText,
        int MovesCount,
        DateTime SavedAt,
        bool IsCorrupted,
        int BotLevel = 0,
        BotDifficulty Difficulty = BotDifficulty.Medium,
        string WhitePlayerName = "",
        string BlackPlayerName = "",
        PieceColor HumanColor = PieceColor.White);

    public interface ISaveLibrary
    {
        IReadOnlyList<SavedMatchSummary> ListGames(string userSavesDirectory);
        void DeleteGame(string filePath);
    }
}
