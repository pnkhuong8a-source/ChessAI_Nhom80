using ChessGame.Core.Models;

namespace ChessGame.Core.Interfaces
{
    /// <summary>
    /// Interface hẹp (ISP) chỉ dành cho nghiệp vụ cập nhật hồ sơ/thống kê tài khoản.
    /// </summary>
    public interface IAccountWriter
    {
        void UpdateAccount(UserAccountRecord updated);
    }

    public interface IAccountRepository : IAccountWriter
    {
        (bool Success, string Message) Register(string fullName, string username, string password, string nationality);
        (AuthStatus Status, string Message, UserAccountRecord? Account) Authenticate(string username, string password);
        void SaveRemembered(string? username);
        UserAccountRecord? LoadRemembered();
    }
}