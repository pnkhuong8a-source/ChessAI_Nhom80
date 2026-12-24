using ChessGame.Core.Arcade;
using ChessGame.Core.Interfaces;

namespace ChessGame.App.Navigation
{
    public interface INavigator
    {
        void ShowLogin(string? prefillUsername = null);
        void ShowRegister();
        void ShowLobby();
        void ShowProfile();
        void ShowBotSelection();
        void ShowCasualRoom(bool isArcadeMode = false);
        void ShowGame(MatchConfig config, GameSaveDto? save = null);
    }
}
