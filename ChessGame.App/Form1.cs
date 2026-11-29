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

            AddHeaderSettingsButton();
            NavigateTo(new LoginView());
        }

        private void AddHeaderSettingsButton()
        {
            var btnSettings = new Button
            {
                Text = "⚙ Cài đặt",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(105, 34),
                Location = new Point(btnToggleTheme.Left - 115, btnToggleTheme.Top),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnSettings.Click += (s, e) =>
            {
                var currentView = pnlMainContent.Controls.Count > 0
                    ? pnlMainContent.Controls[0] as UserControl
                    : null;
                if (currentView is SettingsView) return;
                NavigateTo(new SettingsView(currentView));
            };
            pnlHeader.Controls.Add(btnSettings);
        }

        private void OpenQuickSettings()
        {
            using var dlg = new Form
            {
                Text = "Cài đặt hệ thống - CHESS GO",
                Size = new Size(380, 260),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblTitle = new Label
            {
                Text = "TÙY CHỈNH HỆ THỐNG",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(24, 20),
                AutoSize = true,
                Tag = "primary"
            };
            dlg.Controls.Add(lblTitle);

            var chkSound = new CheckBox
            {
                Text = "Bật âm thanh nước đi & chiếu tướng",
                Checked = !AudioManager.IsMuted,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(24, 62),
                AutoSize = true
            };
            chkSound.CheckedChanged += (s, e) => AudioManager.IsMuted = !chkSound.Checked;
            dlg.Controls.Add(chkSound);

            var chkDark = new CheckBox
            {
                Text = "Giao diện Tối (Dark Mode - #121316)",
                Checked = ThemeManager.IsDarkMode,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(24, 98),
                AutoSize = true
            };
            chkDark.CheckedChanged += (s, e) =>
            {
                if (ThemeManager.IsDarkMode != chkDark.Checked)
                {
                    btnToggleTheme.PerformClick();
                    ThemeManager.ApplyTheme(dlg);
                }
            };
            dlg.Controls.Add(chkDark);

            var btnClose = new Button
            {
                Text = "Đóng",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(100, 34),
                Location = new Point(240, 165),
                Cursor = Cursors.Hand
            };
            btnClose.Click += (s, e) => dlg.Close();
            dlg.Controls.Add(btnClose);

            ThemeManager.ApplyTheme(dlg);
            dlg.ShowDialog(this);
        }

        public void NavigateTo(UserControl nextView)
        {
            pnlMainContent.SuspendLayout();
            pnlMainContent.Controls.Clear();

            nextView.Dock = DockStyle.Fill;
            pnlMainContent.Controls.Add(nextView);

            ThemeManager.ApplyTheme(this);
            pnlMainContent.ResumeLayout();
        }

        private void btnToggleTheme_Click(object sender, EventArgs e)
        {
            ThemeManager.IsDarkMode = !ThemeManager.IsDarkMode;
            btnToggleTheme.Text = ThemeManager.IsDarkMode ? "Chế độ Sáng" : "Chế độ Tối";
            ThemeManager.ApplyTheme(this);

            if (pnlMainContent.Controls.Count > 0 && pnlMainContent.Controls[0] is GameView gameView)
            {
                gameView.RefreshBoardTheme();
            }
        }

        private void pnlHeader_Paint(object sender, PaintEventArgs e) { }
    }
}