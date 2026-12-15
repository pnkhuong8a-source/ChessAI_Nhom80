using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class LoginView : UserControl
    {
        public static UserAccountRecord? CurrentAccount { get; private set; }

        private Panel pnlCard = null!;
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private Button btnTogglePwd = null!;
        private CheckBox chkRemember = null!;
        private Image? _logoImage;
        private Image? _bgImage;

        public LoginView() : this(null)
        {
        }

        public LoginView(string? prefillUsername)
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            _logoImage = LoadLogoImage();
            _bgImage = LoadBackgroundImage();
            BuildLoginUI();

            if (!string.IsNullOrWhiteSpace(prefillUsername))
            {
                txtUsername.Text = prefillUsername;
                txtPassword.Text = string.Empty;
            }
            else
            {
                LoadRememberedAccount();
            }

            this.ParentChanged += (s, e) =>
            {
                if (this.FindForm() is Form mainForm && mainForm.WindowState != FormWindowState.Maximized)
                {
                    mainForm.WindowState = FormWindowState.Maximized;
                }
            };

            this.Resize += (s, e) =>
            {
                UpdateLayout();
                this.Invalidate();
            };
            UpdateLayout();
        }

        internal static Image? LoadLogoImage()
        {
            return LoadAssetImage(new[] { "logo.png", "logo.jpg", "logo.jpeg" });
        }

        internal static Image? LoadBackgroundImage()
        {
            return LoadAssetImage(new[] { "bg_login.png", "bg_login.jpg", "bg_login.jpeg", "background.png", "background.jpg" });
        }

        private static Image? LoadAssetImage(string[] candidates)
        {
            string assetsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            foreach (string fileName in candidates)
            {
                string fullPath = Path.Combine(assetsDir, fileName);
                if (File.Exists(fullPath))
                {
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(fullPath);
                        using var ms = new MemoryStream(bytes);
                        return Image.FromStream(ms);
                    }
                    catch
                    {
                        return null;
                    }
                }
            }
            return null;
        }

        internal static void DrawCoverBackground(Graphics g, Rectangle bounds, Image bgImage)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;

            float scaleX = (float)bounds.Width / bgImage.Width;
            float scaleY = (float)bounds.Height / bgImage.Height;
            float scale = Math.Max(scaleX, scaleY);

            int drawWidth = (int)Math.Ceiling(bgImage.Width * scale);
            int drawHeight = (int)Math.Ceiling(bgImage.Height * scale);
            int offsetX = (bounds.Width - drawWidth) / 2;
            int offsetY = (bounds.Height - drawHeight) / 2;

            g.DrawImage(bgImage, new Rectangle(offsetX, offsetY, drawWidth, drawHeight));
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_bgImage != null)
            {
                DrawCoverBackground(e.Graphics, this.ClientRectangle, _bgImage);
            }
            else
            {
                base.OnPaintBackground(e);
            }
        }

        private void BuildLoginUI()
        {
            pnlCard = new Panel
            {
                Size = new Size(1060, 930),
                Tag = "card-high"
            };
            SetRoundedRegion(pnlCard, 32);
            this.Controls.Add(pnlCard);

            var pnlLogoCircle = new Panel
            {
                Size = new Size(196, 196),
                Location = new Point((pnlCard.Width - 196) / 2, 34),
                Tag = "card"
            };
            SetRoundedRegion(pnlLogoCircle, 98);
            pnlLogoCircle.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

                if (_logoImage != null)
                {
                    e.Graphics.DrawImage(_logoImage, new Rectangle(-4, -4, 204, 204));
                }
                else
                {
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var brush = new SolidBrush(ThemeManager.Primary);
                    using var font = new Font("Segoe UI Symbol", 66f, FontStyle.Bold);
                    e.Graphics.DrawString("♞", font, brush, new RectangleF(0, 0, 196, 196), sf);
                }
            };
            pnlCard.Controls.Add(pnlLogoCircle);

            var lblBrand = new Label
            {
                Text = "CHESS GO",
                Font = new Font("Segoe UI", 40f, FontStyle.Bold),
                Location = new Point(50, 240),
                Size = new Size(960, 92),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlCard.Controls.Add(lblBrand);

            var lblSlogan = new Label
            {
                Text = "Bản lĩnh kì thủ, làm chủ cuộc chơi",
                Font = new Font("Segoe UI", 15f),
                Location = new Point(50, 336),
                Size = new Size(960, 38),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblSlogan);

            var lblUser = new Label
            {
                Text = "TÊN TÀI KHOẢN",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Location = new Point(90, 404),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblUser);

            txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 18f),
                Location = new Point(90, 438),
                Size = new Size(880, 52),
                PlaceholderText = "Nhập tên tài khoản..."
            };
            pnlCard.Controls.Add(txtUsername);

            var lblPass = new Label
            {
                Text = "MẬT KHẨU",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Location = new Point(90, 514),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblPass);

            txtPassword = new TextBox
            {
                Font = new Font("Segoe UI", 18f),
                Location = new Point(90, 548),
                Size = new Size(752, 52),
                UseSystemPasswordChar = true,
                PlaceholderText = "••••••••••••"
            };
            pnlCard.Controls.Add(txtPassword);

            btnTogglePwd = new Button
            {
                Text = "Hiện",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(854, 548),
                Size = new Size(116, 50),
                Padding = new Padding(0),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnTogglePwd, 12);
            btnTogglePwd.Click += (s, e) =>
            {
                txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
                btnTogglePwd.Text = txtPassword.UseSystemPasswordChar ? "Hiện" : "Ẩn";
            };
            pnlCard.Controls.Add(btnTogglePwd);

            chkRemember = new CheckBox
            {
                Text = "Ghi nhớ đăng nhập",
                Checked = true,
                Font = new Font("Segoe UI", 13.5f),
                Location = new Point(90, 624),
                AutoSize = true
            };
            pnlCard.Controls.Add(chkRemember);

            var lnkForgot = new LinkLabel
            {
                Text = "Quên mật khẩu?",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Location = new Point(760, 626),
                AutoSize = true,
                LinkColor = ColorTranslator.FromHtml("#C59B27")
            };
            lnkForgot.LinkClicked += (s, e) =>
                ChessMessageBox.Show(this,
                    "Vui lòng liên hệ quản trị viên hoặc đăng ký tài khoản mới nếu quên mật khẩu.",
                    "Khôi phục mật khẩu",
                    ChessMsgType.Info);
            pnlCard.Controls.Add(lnkForgot);
            lnkForgot.Left = 970 - lnkForgot.PreferredWidth;

            var btnLogin = new Button
            {
                Text = "ĐĂNG NHẬP  ⚔",
                Font = new Font("Segoe UI", 16.5f, FontStyle.Bold),
                Location = new Point(90, 686),
                Size = new Size(880, 76),
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnLogin, 18);
            btnLogin.Click += BtnLogin_Click;
            pnlCard.Controls.Add(btnLogin);

            var btnRegister = new Button
            {
                Text = "ĐĂNG KÝ TÀI KHOẢN",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                Location = new Point(90, 784),
                Size = new Size(880, 66),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnRegister, 18);
            btnRegister.Click += (s, e) => GoToRegister();
            pnlCard.Controls.Add(btnRegister);
        }

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username))
            {
                ChessMessageBox.Show(this,
                    "Vui lòng nhập Tên tài khoản!",
                    "Thiếu thông tin",
                    ChessMsgType.Warning);
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ChessMessageBox.Show(this,
                    "Vui lòng nhập Mật khẩu!",
                    "Thiếu thông tin",
                    ChessMsgType.Warning);
                txtPassword.Focus();
                return;
            }

            var (status, message, account) = LocalAccountStorage.Authenticate(username, password);

            if (status == AuthStatus.AccountNotFound)
            {
                ChessMessageBox.Show(this,
                    message,
                    "Chưa có tài khoản",
                    ChessMsgType.Warning);
                return;
            }

            if (status == AuthStatus.WrongPassword)
            {
                ChessMessageBox.Show(this,
                    message,
                    "Sai mật khẩu",
                    ChessMsgType.Error);
                txtPassword.SelectAll();
                txtPassword.Focus();
                return;
            }

            CurrentAccount = account;
            LocalAccountStorage.SaveRemembered(chkRemember.Checked ? username : null, chkRemember.Checked ? password : null);
            GoToLobby();
        }

        private void LoadRememberedAccount()
        {
            var remembered = LocalAccountStorage.LoadRemembered();
            if (remembered != null)
            {
                txtUsername.Text = remembered.Username;
                txtPassword.Text = remembered.Password;
                chkRemember.Checked = true;
            }
        }

        private void GoToRegister()
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new RegisterView());
            }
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
            pnlCard.Location = new Point(
                Math.Max(0, (this.ClientSize.Width - pnlCard.Width) / 2),
                Math.Max(10, (this.ClientSize.Height - pnlCard.Height) / 2)
            );
        }

        private static void SetRoundedRegion(Control ctrl, int radius)
        {
            void UpdateRegion()
            {
                if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
                using var path = new GraphicsPath();
                int d = radius * 2;
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(ctrl.Width - d, 0, d, d, 270, 90);
                path.AddArc(ctrl.Width - d, ctrl.Height - d, d, d, 0, 90);
                path.AddArc(0, ctrl.Height - d, d, d, 90, 90);
                path.CloseFigure();
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }

            UpdateRegion();
            ctrl.Resize += (s, e) => UpdateRegion();
        }

        private void LoginView_Load(object sender, EventArgs e)
        {
        }
    }

    public enum AuthStatus
    {
        Success,
        AccountNotFound,
        WrongPassword
    }

    public class MatchHistoryRecord
    {
        public DateTime PlayedAt { get; set; } = DateTime.Now;
        public string ModeTitle { get; set; } = string.Empty;
        public string OpponentName { get; set; } = string.Empty;
        public string PlayerSide { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public int TotalMoves { get; set; } = 0;
        public int TotalPlies { get; set; } = 0;
        public int DurationSeconds { get; set; } = 0;
        public string Accuracy { get; set; } = string.Empty;
        public string MovesNotation { get; set; } = string.Empty;
    }

    public class UserAccountRecord
    {
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Nationality { get; set; } = "Việt Nam";
        public string AvatarId { get; set; } = "knight";
        public int Wins { get; set; } = 0;
        public int Losses { get; set; } = 0;
        public int Draws { get; set; } = 0;
        public List<MatchHistoryRecord> MatchHistory { get; set; } = new();
    }

    internal static class LocalAccountStorage
    {
        private static readonly string AccountsFile =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "accounts.json");

        private static readonly string RememberFile =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "remember_login.json");

        private static List<UserAccountRecord> LoadAll()
        {
            if (!File.Exists(AccountsFile))
                return new List<UserAccountRecord>();

            try
            {
                string json = File.ReadAllText(AccountsFile);
                var list = JsonSerializer.Deserialize<List<UserAccountRecord>>(json) ?? new List<UserAccountRecord>();
                foreach (var acc in list)
                {
                    acc.MatchHistory ??= new List<MatchHistoryRecord>();
                    if (string.IsNullOrWhiteSpace(acc.AvatarId))
                        acc.AvatarId = "knight";
                }
                return list;
            }
            catch
            {
                return new List<UserAccountRecord>();
            }
        }

        private static void SaveAll(List<UserAccountRecord> accounts)
        {
            string json = JsonSerializer.Serialize(accounts, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(AccountsFile, json);
        }

        public static void UpdateAccount(UserAccountRecord updated)
        {
            var accounts = LoadAll();
            var match = accounts.FirstOrDefault(a =>
                a.Username.Equals(updated.Username, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                match.FullName = updated.FullName;
                match.Nationality = updated.Nationality;
                match.AvatarId = string.IsNullOrWhiteSpace(updated.AvatarId) ? "knight" : updated.AvatarId;
                match.Wins = updated.Wins;
                match.Losses = updated.Losses;
                match.Draws = updated.Draws;
                match.MatchHistory = updated.MatchHistory ?? new List<MatchHistoryRecord>();
                SaveAll(accounts);
            }
        }

        public static (bool Success, string Message) Register(string fullName, string username, string password, string nationality)
        {
            var accounts = LoadAll();
            if (accounts.Any(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            {
                return (false, "Tên tài khoản này đã tồn tại! Vui lòng chọn tên tài khoản khác.");
            }

            accounts.Add(new UserAccountRecord
            {
                FullName = fullName,
                Username = username,
                Password = password,
                Nationality = nationality,
                AvatarId = "knight",
                MatchHistory = new List<MatchHistoryRecord>()
            });
            SaveAll(accounts);
            return (true, $"Chào mừng {fullName} ({nationality})!\nĐăng ký thành công, bạn có thể đăng nhập ngay bây giờ.");
        }

        public static (AuthStatus Status, string Message, UserAccountRecord? Account) Authenticate(string username, string password)
        {
            var accounts = LoadAll();
            var user = accounts.FirstOrDefault(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

            if (user == null)
            {
                return (AuthStatus.AccountNotFound,
                    "Tài khoản chưa tồn tại! Bạn chưa đăng ký, vui lòng bấm ĐĂNG KÝ TÀI KHOẢN trước.", null);
            }

            if (user.Password != password)
            {
                return (AuthStatus.WrongPassword,
                    "Nhập sai mật khẩu! Vui lòng kiểm tra lại.", null);
            }

            user.MatchHistory ??= new List<MatchHistoryRecord>();
            if (string.IsNullOrWhiteSpace(user.AvatarId))
                user.AvatarId = "knight";
            return (AuthStatus.Success, "Đăng nhập thành công!", user);
        }

        public static void SaveRemembered(string? username, string? password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                if (File.Exists(RememberFile)) File.Delete(RememberFile);
                return;
            }

            var data = new UserAccountRecord { Username = username, Password = password };
            File.WriteAllText(RememberFile, JsonSerializer.Serialize(data));
        }

        public static UserAccountRecord? LoadRemembered()
        {
            if (!File.Exists(RememberFile)) return null;
            try
            {
                return JsonSerializer.Deserialize<UserAccountRecord>(File.ReadAllText(RememberFile));
            }
            catch
            {
                return null;
            }
        }
    }
}