using ChessGame.Core.Arcade;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;

namespace ChessGame.App.Navigation
{
    public interface INavigator
    {
        void ShowLogin(string? prefillUsername = null);
        void LogIn(UserAccountRecord account);   // đăng nhập xong: nhớ người chơi rồi vào Sảnh
        void ShowRegister();
        void ShowLobby();
        void ShowProfile();
        void ShowBotSelection();
        void ShowCasualRoom(bool isArcadeMode = false);
        void ShowGame(MatchConfig config, GameSaveDto? save = null, string? savePath = null);
    }
}
