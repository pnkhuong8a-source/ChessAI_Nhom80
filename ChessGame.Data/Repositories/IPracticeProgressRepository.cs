using System.Collections.Generic;
using ChessGame.Core.Models;

namespace ChessGame.Data.Repositories
{
    public interface IPracticeProgressRepository
    {
        Dictionary<int, LevelProgressRecord> LoadUserProgress(string? username);
        void RecordResult(string? username, int level, bool playerWon, int undoCount = 0);
    }
}