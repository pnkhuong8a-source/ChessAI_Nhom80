using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class CasualRoomView : UserControl
    {
        private Panel pnlHeader = null!;
        private Panel pnlGrid = null!;
        private Panel pnlFooter = null!;

        private Label lblGeneratedCode = null!;
        private string _selectedSide = "White";
        private Button btnSideWhite = null!;
        private Button btnSideRandom = null!;
        private Button btnSideBlack = null!;

        private readonly Label[] _otpBoxes = new Label[6];
        private string _enteredCode = "";

        public CasualRoomView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildCasualRoomUI();

            this.Resize += (s, e) => LayoutUI();
            LayoutUI();
        }

        private void BuildCasualRoomUI()
        {
            // 1. HEADER BAR
            pnlHeader = new Panel
            {
                Height = 64,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlHeader);

            var btnBack = new Button
            {
                Text = "← QUAY LẠI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(125, 38),
                Location = new Point(0, 13),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnBack.Paint += (s, e) => ApplyRoundedCorners(btnBack, 12);
            btnBack.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            pnlHeader.Controls.Add(btnBack);

            var lblTitle = new Label
            {
                Text = "⚔  ĐẤU THƯỜNG  ⚔",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(340, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            lblTitle.Name = "lblTitle";
            pnlHeader.Controls.Add(lblTitle);

            var lblStatusBadges = new Label
            {
                Text = "🛡 Uy Tín: 95/100   •   🟢 Trong Sảnh: 1,842 Kỳ Thủ",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Tag = "muted"
            };
            lblStatusBadges.Name = "lblStatusBadges";
            pnlHeader.Controls.Add(lblStatusBadges);

            // 2. GRID 3 CỘT CHÍNH
            pnlGrid = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlGrid);

            // 3. FOOTER CẢNH BÁO UY TÍN
            pnlFooter = new Panel
            {
                Height = 56,
                Tag = "sidebar"
            };
            pnlFooter.Paint += (s, e) => ApplyRoundedCorners(pnlFooter, 14);
            this.Controls.Add(pnlFooter);

            var lblTipTitle = new Label
            {
                Text = "💡 MẸO HỆ THỐNG:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(18, 8),
                AutoSize = true,
                Tag = "primary"
            };
            pnlFooter.Controls.Add(lblTipTitle);

            var lblTipDesc = new Label
            {
                Text = "Thoát trận giữa chừng hoặc AFK liên tục sẽ bị trừ điểm Uy tín và tạm khóa ghép trận từ 15 - 60 phút.",
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(18, 28),
                AutoSize = true,
                Tag = "muted"
            };
            pnlFooter.Controls.Add(lblTipDesc);
        }

        private void LayoutUI()
        {
            if (pnlHeader == null || pnlGrid == null || pnlFooter == null) return;

            int marginX = 28;
            int contentW = Math.Max(900, this.ClientSize.Width - marginX * 2);

            pnlHeader.Location = new Point(marginX, 12);
            pnlHeader.Width = contentW;

            var lblTitle = pnlHeader.Controls["lblTitle"];
            if (lblTitle != null)
                lblTitle.Location = new Point((contentW - lblTitle.Width) / 2, 11);

            var lblBadges = pnlHeader.Controls["lblStatusBadges"];
            if (lblBadges != null)
                lblBadges.Location = new Point(contentW - lblBadges.Width, 22);

            pnlFooter.Location = new Point(marginX, Math.Max(560, this.ClientSize.Height - 72));
            pnlFooter.Width = contentW;

            int gridTop = pnlHeader.Bottom + 14;
            int gridH = Math.Max(430, pnlFooter.Top - gridTop - 16);
            pnlGrid.Location = new Point(marginX, gridTop);
            pnlGrid.Size = new Size(contentW, gridH);

            RebuildThreeColumns(contentW, gridH);
        }

        private void RebuildThreeColumns(int totalW, int cardH)
        {
            pnlGrid.Controls.Clear();
            int gap = 20;
            int colW = (totalW - gap * 2) / 3;

            pnlGrid.Controls.Add(BuildQuickMatchCard(0, colW, cardH));
            pnlGrid.Controls.Add(BuildCreateRoomCard(colW + gap, colW, cardH));
            pnlGrid.Controls.Add(BuildJoinRoomCard((colW + gap) * 2, colW, cardH));
        }

        // CỘT 1: GHÉP NGẪU NHIÊN
        private Panel BuildQuickMatchCard(int x, int w, int h)
        {
            var card = CreateBaseCard(x, w, h, "CHẾ ĐỘ NHANH", "GHÉP NGẪU NHIÊN");

            var pnlRadar = new Panel
            {
                Location = new Point(20, 92),
                Size = new Size(w - 40, Math.Max(160, h - 220)),
                Tag = "sidebar"
            };
            pnlRadar.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlRadar, 14);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                int cx = pnlRadar.Width / 2;
                int cy = pnlRadar.Height / 2 - 10;

                using var penOuter = new Pen(Color.FromArgb(70, ThemeManager.Primary), 1.5f);
                using var penInner = new Pen(Color.FromArgb(120, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawEllipse(penOuter, cx - 65, cy - 65, 130, 130);
                e.Graphics.DrawEllipse(penInner, cx - 40, cy - 40, 80, 80);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(ThemeManager.Primary);
                using var font = new Font("Segoe UI Symbol", 28f, FontStyle.Bold);
                e.Graphics.DrawString("♞", font, brush, new RectangleF(cx - 30, cy - 30, 60, 60), sf);
            };
            card.Controls.Add(pnlRadar);

            var lblSmartMatch = new Label
            {
                Text = "🟢 Thuật toán SmartMatch Sẵn Sàng",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Dock = DockStyle.Bottom,
                Height = 28,
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlRadar.Controls.Add(lblSmartMatch);

            var btnFind = new Button
            {
                Text = "⚡ TÌM TRẬN NGAY",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(20, h - 64),
                Size = new Size(w - 40, 44),
                Cursor = Cursors.Hand
            };
            btnFind.Paint += (s, e) => ApplyRoundedCorners(btnFind, 12);
            btnFind.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.CasualQuickMatch, new CasualRoomView()));
            };
            card.Controls.Add(btnFind);

            return card;
        }

        // CỘT 2: TẠO PHÒNG MỚI
        private Panel BuildCreateRoomCard(int x, int w, int h)
        {
            var card = CreateBaseCard(x, w, h, "TÙY BIẾN PHÒNG", "TẠO PHÒNG MỚI");

            var pnlCodeBox = new Panel
            {
                Location = new Point(20, 92),
                Size = new Size(w - 40, 124),
                Tag = "sidebar"
            };
            pnlCodeBox.Paint += (s, e) => ApplyRoundedCorners(pnlCodeBox, 14);
            card.Controls.Add(pnlCodeBox);

            var lblCodeLabel = new Label
            {
                Text = "MÃ PHÒNG",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(0, 10),
                Size = new Size(pnlCodeBox.Width, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlCodeBox.Controls.Add(lblCodeLabel);

            lblGeneratedCode = new Label
            {
                Text = GenerateRoomCode(),
                Font = new Font("Consolas", 24f, FontStyle.Bold),
                Location = new Point(0, 28),
                Size = new Size(pnlCodeBox.Width, 46),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlCodeBox.Controls.Add(lblGeneratedCode);

            var btnCopy = new Button
            {
                Text = "📋 Sao chép mã phòng",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(165, 28),
                Location = new Point((pnlCodeBox.Width - 165) / 2, 82),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnCopy.Click += (s, e) =>
            {
                Clipboard.SetText(lblGeneratedCode.Text.Replace(" ", ""));
                btnCopy.Text = "✔ Đã sao chép!";
            };
            pnlCodeBox.Controls.Add(btnCopy);

            var lblSideTitle = new Label
            {
                Text = "LỰA CHỌN PHE",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(20, 228),
                AutoSize = true,
                Tag = "muted"
            };
            card.Controls.Add(lblSideTitle);

            int btnW = (w - 40 - 12) / 3;
            btnSideWhite = CreateSideButton("☀ Trắng", 20, 252, btnW, () => SelectSide("White"));
            btnSideRandom = CreateSideButton("⇄ Ngẫu nhiên", 20 + btnW + 6, 252, btnW, () => SelectSide("Random"));
            btnSideBlack = CreateSideButton("☾ Đen", 20 + (btnW + 6) * 2, 252, btnW, () => SelectSide("Black"));

            card.Controls.Add(btnSideWhite);
            card.Controls.Add(btnSideRandom);
            card.Controls.Add(btnSideBlack);
            UpdateSideButtonsVisual();

            var btnCreate = new Button
            {
                Text = "🚪 TẠO PHÒNG & VÀO SÂN",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(20, h - 64),
                Size = new Size(w - 40, 44),
                Cursor = Cursors.Hand
            };
            btnCreate.Paint += (s, e) => ApplyRoundedCorners(btnCreate, 12);
            btnCreate.Click += (s, e) => StartCasualGame();
            card.Controls.Add(btnCreate);

            return card;
        }

        // CỘT 3: VÀO PHÒNG BẠN BÈ (OTP 6 SỐ & NUMPAD)
        private Panel BuildJoinRoomCard(int x, int w, int h)
        {
            var card = CreateBaseCard(x, w, h, "VÀO NHANH", "VÀO PHÒNG BẠN BÈ");

            var lblOtpHint = new Label
            {
                Text = "MÃ THAM GIA 6 SỐ",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(20, 92),
                AutoSize = true,
                Tag = "muted"
            };
            card.Controls.Add(lblOtpHint);

            int boxGap = 6;
            int boxW = (w - 40 - boxGap * 5) / 6;
            for (int i = 0; i < 6; i++)
            {
                var box = new Label
                {
                    Text = i < _enteredCode.Length ? _enteredCode[i].ToString() : "-",
                    Font = new Font("Consolas", 15f, FontStyle.Bold),
                    Location = new Point(20 + i * (boxW + boxGap), 116),
                    Size = new Size(boxW, 44),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = ThemeManager.SurfaceSidebar,
                    Tag = i < _enteredCode.Length ? "primary" : "muted"
                };
                box.Paint += (s, e) => ApplyRoundedCorners(box, 8);
                _otpBoxes[i] = box;
                card.Controls.Add(box);
            }

            // Numpad 3x4
            int padTop = 172;
            int padH = Math.Max(140, h - padTop - 78);
            int keyGap = 6;
            int keyW = (w - 40 - keyGap * 2) / 3;
            int keyH = (padH - keyGap * 3) / 4;

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", "Xóa" };
            for (int idx = 0; idx < keys.Length; idx++)
            {
                int r = idx / 3;
                int c = idx % 3;
                string keyVal = keys[idx];

                var btnKey = new Button
                {
                    Text = keyVal,
                    Font = new Font("Consolas", 11f, FontStyle.Bold),
                    Location = new Point(20 + c * (keyW + keyGap), padTop + r * (keyH + keyGap)),
                    Size = new Size(keyW, keyH),
                    Tag = keyVal == "⌫" ? "danger" : "nav",
                    Cursor = Cursors.Hand
                };
                btnKey.Paint += (s, e) => ApplyRoundedCorners(btnKey, 8);
                btnKey.Click += (s, e) => HandleNumpadInput(keyVal);
                card.Controls.Add(btnKey);
            }

            var btnJoin = new Button
            {
                Text = "🔑 THAM GIA PHÒNG",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(20, h - 64),
                Size = new Size(w - 40, 44),
                Cursor = Cursors.Hand
            };
            btnJoin.Paint += (s, e) => ApplyRoundedCorners(btnJoin, 12);
            btnJoin.Click += (s, e) =>
            {
                if (_enteredCode.Length < 6)
                {
                    MessageBox.Show("Vui lòng nhập đủ 6 chữ số mã phòng của bạn bè!", "CHESS GO");
                    return;
                }
                StartCasualGame();
            };
            card.Controls.Add(btnJoin);

            return card;
        }

        private Panel CreateBaseCard(int x, int w, int h, string badgeText, string titleText)
        {
            var card = new Panel
            {
                Location = new Point(x, 0),
                Size = new Size(w, h),
                Tag = "card"
            };
            card.Paint += (s, e) => ApplyRoundedCorners(card, 18);

            var lblBadge = new Label
            {
                Text = badgeText,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(20, 18),
                AutoSize = true,
                Tag = "primary"
            };
            card.Controls.Add(lblBadge);

            var lblTitle = new Label
            {
                Text = titleText,
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(20, 44),
                Size = new Size(w - 40, 32)
            };
            card.Controls.Add(lblTitle);

            return card;
        }

        private Button CreateSideButton(string text, int x, int y, int w, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(x, y),
                Size = new Size(w, 42),
                Cursor = Cursors.Hand
            };
            btn.Paint += (s, e) => ApplyRoundedCorners(btn, 10);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void SelectSide(string side)
        {
            _selectedSide = side;
            UpdateSideButtonsVisual();
        }

        private void UpdateSideButtonsVisual()
        {
            if (btnSideWhite == null) return;
            btnSideWhite.Tag = _selectedSide == "White" ? null : "nav";
            btnSideRandom.Tag = _selectedSide == "Random" ? null : "nav";
            btnSideBlack.Tag = _selectedSide == "Black" ? null : "nav";
            ThemeManager.ApplyTheme(this);
        }

        private void HandleNumpadInput(string key)
        {
            if (key == "⌫")
            {
                if (_enteredCode.Length > 0)
                    _enteredCode = _enteredCode[..^1];
            }
            else if (key == "Xóa")
            {
                _enteredCode = "";
            }
            else if (_enteredCode.Length < 6)
            {
                _enteredCode += key;
            }

            for (int i = 0; i < 6; i++)
            {
                if (i < _enteredCode.Length)
                {
                    _otpBoxes[i].Text = _enteredCode[i].ToString();
                    _otpBoxes[i].ForeColor = ThemeManager.Primary;
                }
                else
                {
                    _otpBoxes[i].Text = "-";
                    _otpBoxes[i].ForeColor = ThemeManager.TextMuted;
                }
            }
        }

        private static string GenerateRoomCode()
        {
            int num = Random.Shared.Next(100000, 999999);
            string s = num.ToString();
            return $"{s[..3]} {s[3..]}";
        }

        private void StartCasualGame()
        {
            if (this.FindForm() is Form1 mainForm)
                mainForm.NavigateTo(new GameView());
        }

        private static void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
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