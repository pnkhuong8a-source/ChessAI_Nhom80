using ChessGame.Core.Models;

namespace ChessGame.App.Services
{
    public static class UserSession
    {
        public static UserAccountRecord? CurrentAccount { get; set; }
        public static void Clear() => CurrentAccount = null;
    }
}