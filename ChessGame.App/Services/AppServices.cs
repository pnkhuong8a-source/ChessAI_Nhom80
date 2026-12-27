using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;
using ChessGame.Core.Services;
using ChessGame.Data;
using ChessGame.Data.Repositories;

namespace ChessGame.App.Services
{
    // Nơi DUY NHẤT tạo ra các lớp lưu dữ liệu thật (Composition Root).
    // Muốn đổi cách lưu (ví dụ JSON sang SQLite) thì chỉ sửa ở đây.
    // Program tạo 1 lần, Form1 lấy ra đưa cho từng màn hình qua constructor.
    public class AppServices
    {
        public IAccountRepository Accounts { get; } = new JsonAccountRepository();
        public IPracticeProgressRepository PracticeProgress { get; } = new JsonPracticeProgressRepository();
        public IMatchHistoryRepository MatchHistory { get; } = new JsonMatchHistoryRepository();
        public ISaveStorage Saves { get; } = new JsonSaveStorage();
        public MatchRecordService MatchRecords { get; }

        public AppServices()
        {
            MatchRecords = new MatchRecordService(Accounts, PracticeProgress, MatchHistory);
        }

        // Mỗi tài khoản có 1 file lưu ván dở riêng
        public string GetSavePath(UserAccountRecord? account) => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves",
            Uri.EscapeDataString(account?.Username ?? "guest") + ".json");
    }
}
