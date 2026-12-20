using ChessGame.App.Navigation;
using ChessGame.App.UI;
using ChessGame.App.Services;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public class RegisterView : UserControl
    {
        private Panel pnlCard = null!;
        private TextBox txtFullName = null!;
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private Button btnTogglePwd = null!;
        private Panel pnlNationalityBox = null!;
        private ComboBox cboNationality = null!;
        private Image? _logoImage;
        private Image? _bgImage;

        public RegisterView()
        {
            this.DoubleBuffered = true;
            _logoImage = AssetLoader.LoadLogoImage();
            _bgImage = AssetLoader.LoadBackgroundImage();
            BuildRegisterUI();

            this.Resize += (s, e) =>
            {
                UpdateLayout();
                this.Invalidate();
            };
            UpdateLayout();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_bgImage != null)
            {
                AssetLoader.DrawCoverBackground(e.Graphics, this.ClientRectangle, _bgImage);
            }
            else
            {
                base.OnPaintBackground(e);
            }
        }

        private void BuildRegisterUI()
        {
            // Th? modal dang k� trung t�m (1060x940 d?ng b? v?i LoginView)
            pnlCard = new Panel
            {
                Size = new Size(1060, 940),
                Tag = "card-high"
            };
            SetRoundedRegion(pnlCard, 32);
            this.Controls.Add(pnlCard);

            // Logo tr�n 172x172
            var pnlLogoCircle = new Panel
            {
                Size = new Size(172, 172),
                Location = new Point((pnlCard.Width - 172) / 2, 26),
                Tag = "card"
            };
            SetRoundedRegion(pnlLogoCircle, 86);
            pnlLogoCircle.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

                if (_logoImage != null)
                {
                    e.Graphics.DrawImage(_logoImage, new Rectangle(-4, -4, 180, 180));
                }
                else
                {
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var brush = new SolidBrush(ThemeManager.Primary);
                    using var font = new Font("Segoe UI Symbol", 58f, FontStyle.Bold);
                    e.Graphics.DrawString("?", font, brush, new RectangleF(0, 0, 172, 172), sf);
                }
            };
            pnlCard.Controls.Add(pnlLogoCircle);

            // Ti�u d? �ANG K� T�I KHO?N
            var lblBrand = new Label
            {
                Text = "�ANG K� T�I KHO?N",
                Font = new Font("Segoe UI", 33f, FontStyle.Bold),
                Location = new Point(50, 206),
                Size = new Size(960, 78),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlCard.Controls.Add(lblBrand);

            // 1. T�n k? th?
            var lblFullName = new Label
            {
                Text = "T�N K? TH? (H? V� T�N)",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(90, 298),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblFullName);

            txtFullName = new TextBox
            {
                Font = new Font("Segoe UI", 17.5f),
                Location = new Point(90, 330),
                Size = new Size(880, 50),
                PlaceholderText = "V� d?: Nguy?n Van A..."
            };
            pnlCard.Controls.Add(txtFullName);

            // 2. T�n t�i kho?n
            var lblUser = new Label
            {
                Text = "T�N T�I KHO?N",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(90, 398),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblUser);

            txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 17.5f),
                Location = new Point(90, 430),
                Size = new Size(880, 50),
                PlaceholderText = "T�n d�ng d? dang nh?p..."
            };
            pnlCard.Controls.Add(txtUsername);

            // 3. M?t kh?u + N�t Hi?n/?n
            var lblPass = new Label
            {
                Text = "M?T KH?U",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(90, 498),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblPass);

            txtPassword = new TextBox
            {
                Font = new Font("Segoe UI", 17.5f),
                Location = new Point(90, 530),
                Size = new Size(752, 50),
                UseSystemPasswordChar = true,
                PlaceholderText = "T?i thi?u 4 k� t?..."
            };
            pnlCard.Controls.Add(txtPassword);

            btnTogglePwd = new Button
            {
                Text = "Hi?n",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(854, 530),
                Size = new Size(116, 48),
                Padding = new Padding(0),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnTogglePwd, 12);
            btnTogglePwd.Click += (s, e) =>
            {
                txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
                btnTogglePwd.Text = txtPassword.UseSystemPasswordChar ? "Hi?n" : "?n";
            };
            pnlCard.Controls.Add(btnTogglePwd);

            // 4. Qu?c t?ch
            var lblNationality = new Label
            {
                Text = "QU?C T?CH",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(90, 598),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCard.Controls.Add(lblNationality);

            pnlNationalityBox = new Panel
            {
                Location = new Point(90, 630),
                Size = new Size(880, 54),
                Padding = new Padding(1)
            };
            pnlNationalityBox.Paint += (s, e) =>
            {
                using var borderPen = new Pen(Color.FromArgb(145, 138, 124), 1);
                e.Graphics.DrawRectangle(borderPen, 0, 0, pnlNationalityBox.Width - 1, pnlNationalityBox.Height - 1);
            };
            pnlCard.Controls.Add(pnlNationalityBox);

            cboNationality = new ComboBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 16f),
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 44,
                Cursor = Cursors.Hand
            };
            cboNationality.Items.AddRange(new object[]
            {
                "Vi?t Nam",
                "Nh?t B?n",
                "H�n Qu?c",
                "Hoa K?",
                "Anh",
                "Ph�p",
                "�?c",
                "Trung Qu?c",
                "?n �?",
                "Nga",
                "Singapore",
                "Th�i Lan",
                "Qu?c t? (Kh�c)"
            });
            cboNationality.SelectedIndex = 0;
            cboNationality.DrawItem += CboNationality_DrawItem;
            pnlNationalityBox.Controls.Add(cboNationality);

            pnlCard.BackColorChanged += (s, e) => SyncNationalityTheme();
            txtUsername.BackColorChanged += (s, e) => SyncNationalityTheme();
            txtUsername.ForeColorChanged += (s, e) => SyncNationalityTheme();
            SyncNationalityTheme();

            // N�t Ho�n t?t dang k�
            var btnSubmit = new Button
            {
                Text = "HO�N T?T �ANG K�  ?",
                Font = new Font("Segoe UI", 16.5f, FontStyle.Bold),
                Location = new Point(90, 712),
                Size = new Size(880, 74),
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnSubmit, 18);
            btnSubmit.Click += BtnSubmit_Click;
            pnlCard.Controls.Add(btnSubmit);

            // N�t Quay l?i �ang nh?p
            var btnBackLogin = new Button
            {
                Text = "�� c� t�i kho?n? Quay l?i �ANG NH?P",
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Location = new Point(90, 806),
                Size = new Size(880, 64),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBackLogin, 18);
            btnBackLogin.Click += (s, e) => GoToLogin();
            pnlCard.Controls.Add(btnBackLogin);
        }

        private void SyncNationalityTheme()
        {
            if (cboNationality == null || pnlNationalityBox == null) return;
            Color inputBg = txtUsername != null && txtUsername.BackColor != Color.White
                ? txtUsername.BackColor
                : pnlCard.BackColor;
            Color inputFg = txtUsername != null ? txtUsername.ForeColor : pnlCard.ForeColor;

            pnlNationalityBox.BackColor = inputBg;
            cboNationality.BackColor = inputBg;
            cboNationality.ForeColor = inputFg;
            cboNationality.Invalidate();
        }

        private void CboNationality_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color baseBg = cboNationality.BackColor;
            Color itemBg = isSelected
                ? BlendColor(baseBg, ThemeManager.Primary, 0.25f)
                : baseBg;

            using (var bgBrush = new SolidBrush(itemBg))
            {
                e.Graphics.FillRectangle(bgBrush, e.Bounds);
            }

            string text = cboNationality.Items[e.Index]?.ToString() ?? string.Empty;
            var textRect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 24, e.Bounds.Height);
            TextRenderer.DrawText(
                e.Graphics,
                text,
                cboNationality.Font,
                textRect,
                cboNationality.ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine
            );
        }

        private static Color BlendColor(Color baseColor, Color accentColor, float amount)
        {
            int r = (int)(baseColor.R * (1 - amount) + accentColor.R * amount);
            int g = (int)(baseColor.G * (1 - amount) + accentColor.G * amount);
            int b = (int)(baseColor.B * (1 - amount) + accentColor.B * amount);
            return Color.FromArgb(Math.Clamp(r, 0, 255), Math.Clamp(g, 0, 255), Math.Clamp(b, 0, 255));
        }

        private void BtnSubmit_Click(object? sender, EventArgs e)
        {
            string fullName = txtFullName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            string nationality = cboNationality.SelectedItem?.ToString() ?? "Vi?t Nam";

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ChessMessageBox.Show(this,
                    "Vui l�ng nh?p T�n (H? v� t�n) c?a b?n!",
                    "Thi?u th�ng tin",
                    ChessMsgType.Warning);
                txtFullName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(username))
            {
                ChessMessageBox.Show(this,
                    "Vui l�ng nh?p T�n t�i kho?n mu?n t?o!",
                    "Thi?u th�ng tin",
                    ChessMsgType.Warning);
                txtUsername.Focus();
                return;
            }

            if (username.Contains(' '))
            {
                ChessMessageBox.Show(this,
                    "T�n t�i kho?n kh�ng du?c ch?a d?u c�ch!",
                    "T�n t�i kho?n kh�ng h?p l?",
                    ChessMsgType.Warning);
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ChessMessageBox.Show(this,
                    "Vui l�ng nh?p M?t kh?u!",
                    "Thi?u th�ng tin",
                    ChessMsgType.Warning);
                txtPassword.Focus();
                return;
            }

            if (password.Length < 4)
            {
                ChessMessageBox.Show(this,
                    "M?t kh?u ph?i c� �t nh?t 4 k� t?!",
                    "M?t kh?u qu� ng?n",
                    ChessMsgType.Warning);
                txtPassword.Focus();
                return;
            }

            var (success, message) = AppServices.Accounts.Register(fullName, username, password, nationality);
            if (!success)
            {
                ChessMessageBox.Show(this, message, "Kh�ng th? dang k�", ChessMsgType.Warning);
                txtUsername.Focus();
                return;
            }

            ChessMessageBox.Show(this, message, "�ang k� th�nh c�ng", ChessMsgType.Success);
            GoToLogin(username);
        }

        private void GoToLogin(string? prefillUsername = null)
        {
            if (this.FindForm() is INavigator nav)
            {
                nav.ShowLogin(prefillUsername);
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
    }
}