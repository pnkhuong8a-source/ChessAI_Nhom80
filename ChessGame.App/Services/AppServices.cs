using ChessGame.Core.Interfaces;
using ChessGame.Core.Services;
using ChessGame.Data;
using ChessGame.Data.Repositories;

namespace ChessGame.App.Services
{
    public static class AppServices
    {
        public static IAccountRepository Accounts { get; } = new JsonAccountRepository();
        public static IPracticeProgressRepository PracticeProgress { get; } = new JsonPracticeProgressRepository();
        public static IMatchHistoryRepository MatchHistory { get; } = new JsonMatchHistoryRepository();
        public static MatchRecordService MatchRecords { get; } = new(Accounts, PracticeProgress, MatchHistory);
        public static ISaveStorage Saves { get; } = new JsonSaveStorage();

        // Mỗi tài khoản có 1 file lưu ván dở riêng
        public static string SavePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "saves",
            Uri.EscapeDataString(UserSession.CurrentAccount?.Username ?? "guest") + ".json");
    }
}