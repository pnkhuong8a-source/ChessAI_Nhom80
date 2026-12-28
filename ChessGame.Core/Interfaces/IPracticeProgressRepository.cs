using System.Collections.Generic;
using ChessGame.Core.Models;

namespace ChessGame.Core.Interfaces
{
    public interface IPracticeProgressRepository
    {
        Dictionary<int, LevelProgressRecord> LoadUserProgress(string? username);
        void RecordResult(string? username, int level, bool playerWon, int undoCount = 0);
        void ResetUserProgress(string? username);   // tài khoản mới đăng ký thì bắt đầu lại từ đầu
    }
}