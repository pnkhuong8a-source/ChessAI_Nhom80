using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class LoginView : UserControl
    {
        private Panel pnlCard = null!;
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private Button btnTogglePwd = null!;
        private CheckBox chkRemember = null!;
        private Panel pnlFooterBar = null!;

        public LoginView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildLoginUI();

            this.Resize += (s, e) => UpdateLayout();
            UpdateLayout();
        }

        private void BuildLoginUI()
        {
            // 1. Thẻ modal đăng nhập trung tâm (max-w-[440px] rounded-xl)
            pnlCard = new Panel
            {
                Size = new Size(440, 520),
                Tag = "card-high"
            };
            pnlCard.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlCard, 18);
                // Thanh điểm nhấn vàng mỏng trên đỉnh thẻ
                using var goldPen = new Pen(ThemeManager.Primary, 2);
                e.Graphics.DrawLine(goldPen, 160, 14, 280, 14);
            };
            this.Controls.Add(pnlCard);

            // Vòng tròn biểu tượng Quân Mã / Logo CHESS GO
            var pnlLogoCircle = new Panel
            {
                Size = new Size(84, 84),
                Location = new Point(178, 28),
                Tag = "card"
            };
            pnlLogoCircle.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlLogoCircle, 42);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(ThemeManager.Primary);
                using var font = new Font("Segoe UI Symbol", 34f, FontStyle.Bold);
                e.Graphics.DrawString("♞", font, brush, new RectangleF(0, 0, 84, 84), sf);
            };
            pnlCard.Controls.Add(pnlLogoCircle);

            // Tiêu đề CHESS GO & Khẩu hiệu từ Stitch
            var lblBrand = new Label
            {
                Text = "CHESS GO",
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                Location = new Point(32, 120),
                Size = new Size(376, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlCard.Controls.Add(lblBrand);

            var lblSlogan = new Label
            {
                Text = "Bản lĩnh kì thủ, làm chủ cuộc chơi",
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(32, 160),
                Size = new Size(376, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblSlogan);

            // Trường Tên đăng nhập
            var lblUser = new Label
            {
                Text = "TÊN ĐĂNG NHẬP",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(36, 198),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblUser);

            txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 10.5f),
                Location = new Point(36, 220),
                Size = new Size(368, 32),
                PlaceholderText = "Kỳ thủ / Email ID..."
            };
            pnlCard.Controls.Add(txtUsername);

            // Trường Mật khẩu + nút ẩn/hiện mật khẩu
            var lblPass = new Label
            {
                Text = "MẬT KHẨU",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(36, 264),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblPass);

            txtPassword = new TextBox
            {
                Font = new Font("Segoe UI", 10.5f),
                Location = new Point(36, 286),
                Size = new Size(302, 32),
                UseSystemPasswordChar = true,
                PlaceholderText = "••••••••••••"
            };
            pnlCard.Controls.Add(txtPassword);

            btnTogglePwd = new Button
            {
                Text = "Hiện",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(344, 285),
                Size = new Size(60, 32),
                Padding = new Padding(0),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnTogglePwd.Click += (s, e) =>
            {
                txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
                btnTogglePwd.Text = txtPassword.UseSystemPasswordChar ? "Hiện" : "Ẩn";
            };
            pnlCard.Controls.Add(btnTogglePwd);

            // Ghi nhớ đăng nhập & Quên mật khẩu
            chkRemember = new CheckBox
            {
                Text = "Ghi nhớ đăng nhập",
                Checked = true,
                Font = new Font("Segoe UI", 9f),
                Location = new Point(36, 328),
                AutoSize = true
            };
            pnlCard.Controls.Add(chkRemember);

            var lnkForgot = new LinkLabel
            {
                Text = "Quên mật khẩu?",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(296, 330),
                AutoSize = true,
                LinkColor = ColorTranslator.FromHtml("#C59B27")
            };
            lnkForgot.LinkClicked += (s, e) =>
                MessageBox.Show("Tính năng khôi phục mật khẩu qua email sẽ được cập nhật ở phiên bản trực tuyến.", "CHESS GO");
            pnlCard.Controls.Add(lnkForgot);

            // Nút ĐĂNG NHẬP chính (màu #C59B27 từ Stitch)
            var btnLogin = new Button
            {
                Text = "ĐĂNG NHẬP  ⚔",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(36, 368),
                Size = new Size(368, 44),
                Cursor = Cursors.Hand
            };
            btnLogin.Paint += (s, e) => ApplyRoundedCorners(btnLogin, 10);
            btnLogin.Click += BtnLogin_Click;
            pnlCard.Controls.Add(btnLogin);

            // Nút phụ ĐĂNG KÝ TÀI KHOẢN / Chơi nhanh
            var btnRegister = new Button
            {
                Text = "ĐĂNG KÝ TÀI KHOẢN",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(36, 422),
                Size = new Size(368, 36),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnRegister.Click += (s, e) =>
                MessageBox.Show("Giao diện Đăng ký tài khoản mới sẽ lưu hồ sơ vào JsonSaveStorage.", "CHESS GO");
            pnlCard.Controls.Add(btnRegister);

            var btnGuest = new Button
            {
                Text = "Vào thẳng Sảnh chính (Chơi Khách)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Underline),
                Location = new Point(36, 464),
                Size = new Size(368, 28),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnGuest.Click += (s, e) => GoToLobby();
            pnlCard.Controls.Add(btnGuest);

            // 2. Thanh chân trang Desktop Edition (1280x720 Footer)
            pnlFooterBar = new Panel
            {
                Height = 32,
                Dock = DockStyle.Bottom,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlFooterBar);

            var lblServerLeft = new Label
            {
                Text = "SERVER: TOKYO TACTICAL #04   •   ELO RATED MATCHMAKING",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Location = new Point(28, 6),
                AutoSize = true,
                Tag = "muted"
            };
            pnlFooterBar.Controls.Add(lblServerLeft);

            var lblVersionRight = new Label
            {
                Text = "● v1.0.4 Desktop Edition",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(1060, 6),
                AutoSize = true,
                Tag = "primary"
            };
            pnlFooterBar.Controls.Add(lblVersionRight);
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Vui lòng nhập Tên đăng nhập hoặc chọn Vào thẳng Sảnh chính.", "CHESS GO");
                txtUsername.Focus();
                return;
            }
            GoToLobby();
        }

        private void GoToLobby()
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new LobbyView());
            }
        }

        private void UpdateLayout()
        {
            if (pnlCard == null) return;
            int availableHeight = this.ClientSize.Height - (pnlFooterBar?.Height ?? 32);
            pnlCard.Location = new Point(
                Math.Max(0, (this.ClientSize.Width - pnlCard.Width) / 2),
                Math.Max(10, (availableHeight - pnlCard.Height) / 2)
            );
        }

        private static void ApplyRoundedCorners(Control ctrl, int radius)
        {
            using var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(ctrl.Width - d, 0, d, d, 270, 90);
            path.AddArc(ctrl.Width - d, ctrl.Height - d, d, d, 0, 90);
            path.AddArc(0, ctrl.Height - d, d, d, 90, 90);
            path.CloseFigure();
            ctrl.Region = new Region(path);
        }
    }
}