using ChessGame.Core.Models;

namespace ChessGame.Data.Repositories
{
    public interface IAccountRepository
    {
        void UpdateAccount(UserAccountRecord updated);
        (bool Success, string Message) Register(string fullName, string username, string password, string nationality);
        (AuthStatus Status, string Message, UserAccountRecord? Account) Authenticate(string username, string password);
        void SaveRemembered(string? username, string? password);
        UserAccountRecord? LoadRemembered();
    }
}