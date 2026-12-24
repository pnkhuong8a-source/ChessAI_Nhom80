using System;
using System.Drawing;
using System.Windows.Forms;
using ChessGame.App.Navigation;
using ChessGame.App.Views;
using ChessGame.Core.Arcade;
using ChessGame.Core.Interfaces;

namespace ChessGame.App
{
    public partial class Form1 : Form, INavigator
    {
        public Form1()
        {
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

        public void ShowLogin(string? prefillUsername = null) => NavigateTo(new LoginView(prefillUsername));
        public void ShowRegister() => NavigateTo(new RegisterView());
        public void ShowLobby() => NavigateTo(new LobbyView());
        public void ShowProfile() => NavigateTo(new ProfileView());
        public void ShowBotSelection() => NavigateTo(new BotSelectionView());
        public void ShowCasualRoom(bool isArcadeMode = false) => NavigateTo(new CasualRoomView(isArcadeMode));
        public void ShowGame(MatchConfig config, GameSaveDto? save = null) => NavigateTo(new GameView(config, save));

        // Bấm X giữa ván: tự lưu ván đang chơi
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (pnlMainContent.Controls.Count > 0 && pnlMainContent.Controls[0] is GameView game)
                game.SaveMatch();
            base.OnFormClosing(e);
        }

        private void NavigateTo(UserControl nextView)
        {
            if (nextView.IsDisposed)
            {
                nextView = new LobbyView();
            }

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