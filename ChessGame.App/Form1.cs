using System;
using System.Drawing;
using System.Windows.Forms;
using ChessGame.App.Navigation;
using ChessGame.App.Services;
using ChessGame.App.Views;
using ChessGame.Core.Arcade;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;

namespace ChessGame.App
{
    public partial class Form1 : Form, INavigator
    {
        private readonly AppServices _services;
        private UserAccountRecord? _account;   // người đang đăng nhập, null nếu chưa đăng nhập

        public Form1(AppServices services)
        {
            _services = services;
            InitializeComponent();
            this.DoubleBuffered = true;
            this.Text = "CHESS GO";
            this.ClientSize = new Size(1280, 720);
            this.StartPosition = FormStartPosition.CenterScreen;

            ThemeManager.IsDarkMode = false;

            // Ẩn thanh header phía trên để ảnh nền phủ kín toàn bộ màn hình
            pnlHeader.Visible = false;
            btnToggleTheme.Visible = false;

            this.WindowState = FormWindowState.Maximized;
            ShowLogin();
        }

        // Về màn đăng nhập cũng là đăng xuất
        public void ShowLogin(string? prefillUsername = null)
        {
            _account = null;
            NavigateTo(new LoginView(_services.Accounts, prefillUsername));
        }

        public void LogIn(UserAccountRecord account)
        {
            _account = account;
            ShowLobby();
        }

        public void ShowRegister() => NavigateTo(new RegisterView(_services.Accounts));
        public void ShowLobby() => NavigateTo(new LobbyView(_account, _services.Saves, _services.GetSavePath(_account)));
        public void ShowProfile() => NavigateTo(new ProfileView(_account, _services.MatchHistory, _services.Accounts));
        public void ShowBotSelection() => NavigateTo(new BotSelectionView(_account, _services.PracticeProgress));
        public void ShowCasualRoom(bool isArcadeMode = false) => NavigateTo(new CasualRoomView(_account, isArcadeMode));
        public void ShowGame(MatchConfig config, GameSaveDto? save = null) =>
            NavigateTo(new GameView(config, _account, _services.MatchRecords, _services.Saves, _services.GetSavePath(_account), save));

        // Bấm X giữa ván: tự lưu ván đang chơi
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (pnlMainContent.Controls.Count > 0 && pnlMainContent.Controls[0] is GameView game)
                game.SaveMatch();
            base.OnFormClosing(e);
        }

        private void NavigateTo(UserControl nextView)
        {
            pnlMainContent.SuspendLayout();

            nextView.Dock = DockStyle.Fill;
            nextView.Visible = true;
            ThemeManager.ApplyTheme(nextView);

            Control? oldView = pnlMainContent.Controls.Count > 0 ? pnlMainContent.Controls[0] : null;
            pnlMainContent.Controls.Clear();
            pnlMainContent.Controls.Add(nextView);

            pnlMainContent.ResumeLayout(true);
            pnlMainContent.PerformLayout();
            nextView.Invalidate(true);
            nextView.Update();

            // Giải phóng màn hình cũ khi chuyển sang màn hình mới
            if (oldView != null && !ReferenceEquals(oldView, nextView))
            {
                oldView.Dispose();
            }
        }

        private void btnToggleTheme_Click(object sender, EventArgs e)
        {
        }

        private void pnlHeader_Paint(object sender, PaintEventArgs e)
        {
        }

        private void pnlMainContent_Paint(object sender, PaintEventArgs e)
        {
        }
    }
}