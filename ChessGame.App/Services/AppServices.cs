using ChessGame.Data.Repositories;

namespace ChessGame.App.Services
{
    public static class AppServices
    {
        public static IAccountRepository Accounts { get; } = new JsonAccountRepository();
    }
}