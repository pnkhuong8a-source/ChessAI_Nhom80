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

    public class FakeAccountRepository : IAccountRepository
    {
        public List<UserAccountRecord> Saved { get; } = new();

        public void UpdateAccount(UserAccountRecord updated) => Saved.Add(updated);

        // Các hàm dưới không dùng tới khi ghi kết quả ván đấu
        public (bool Success, string Message) Register(string fullName, string username, string password, string nationality) =>
            throw new NotSupportedException();
        public (AuthStatus Status, string Message, UserAccountRecord? Account) Authenticate(string username, string password) =>
            throw new NotSupportedException();
        public void SaveRemembered(string? username, string? password) => throw new NotSupportedException();
        public UserAccountRecord? LoadRemembered() => throw new NotSupportedException();
    }
}
