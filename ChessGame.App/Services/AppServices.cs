using ChessGame.Data.Repositories;

namespace ChessGame.App.Services
{
    public static class AppServices
    {
        public static IAccountRepository Accounts { get; } = new JsonAccountRepository();
        public static IPracticeProgressRepository PracticeProgress { get; } = new JsonPracticeProgressRepository();
        public static IMatchHistoryRepository MatchHistory { get; } = new JsonMatchHistoryRepository();
    }
}