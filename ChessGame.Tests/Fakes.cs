using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;

namespace ChessGame.Tests
{
    // Các lớp GIẢ: không ghi file, chỉ nhớ lại trong RAM xem đã được gọi thế nào.
    // Nhờ vậy test chạy nhanh và không đụng tới dữ liệu thật của người chơi.

    public class FakePracticeProgressRepository : IPracticeProgressRepository
    {
        public List<(int Level, bool PlayerWon, int UndoCount)> Results { get; } = new();

        public void RecordResult(string? username, int level, bool playerWon, int undoCount = 0) =>
            Results.Add((level, playerWon, undoCount));

        public Dictionary<int, LevelProgressRecord> LoadUserProgress(string? username) => new();
    }

    public class FakeMatchHistoryRepository : IMatchHistoryRepository
    {
        public List<(string Username, string Outcome)> Results { get; } = new();

        public List<RecordedMatchItem> RecordResult(string username, string modeTitle, string modeSub,
            string opponentName, string opponentSub, string outcome)
        {
            Results.Add((username, outcome));
            return new();
        }

        public List<RecordedMatchItem> LoadAll() => new();
        public void SaveAll(List<RecordedMatchItem> items) { }
    }

    // Giả vờ ổ đĩa bị lỗi
    public class BrokenMatchHistoryRepository : IMatchHistoryRepository
    {
        public List<RecordedMatchItem> RecordResult(string username, string modeTitle, string modeSub,
            string opponentName, string opponentSub, string outcome) => throw new IOException("Ổ đĩa đầy");

        public List<RecordedMatchItem> LoadAll() => throw new IOException("Ổ đĩa đầy");
        public void SaveAll(List<RecordedMatchItem> items) => throw new IOException("Ổ đĩa đầy");
    }

    // Sau khi tách IAccountWriter (ISP), Fake chỉ cần cài đúng 1 method thực sự dùng tới.
    public class FakeAccountRepository : IAccountWriter
    {
        public List<UserAccountRecord> Saved { get; } = new();

        public void UpdateAccount(UserAccountRecord updated) => Saved.Add(updated);
    }
}
