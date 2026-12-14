using System;
using System.Drawing;
using System.Windows.Forms;
using ChessGame.App.Views;

namespace ChessGame.App
{
    public partial class Form1 : Form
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
            NavigateTo(new LoginView());
        }

        public void NavigateTo(UserControl nextView)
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