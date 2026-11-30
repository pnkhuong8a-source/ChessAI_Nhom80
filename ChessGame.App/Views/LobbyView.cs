using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class LobbyView : UserControl
    {
        private sealed class ModeCardVisual
        {
            public int Index { get; init; }
            public Panel Card { get; set; } = null!;
            public Panel IconBox { get; set; } = null!;
            public Label Badge { get; set; } = null!;
            public Label Title { get; set; } = null!;
            public Label Subtitle { get; set; } = null!;
            public Button ActionButton { get; set; } = null!;
            public int BaseX { get; init; }
            public int CardWidth { get; init; }
            public int FullHeight { get; init; }
            public bool IsHovered { get; set; }
            public bool IsDimmed { get; set; }
        }

        private Panel pnlSidebar = null!;
        private Panel pnlContentArea = null!;
        private Panel pnlPlayerBanner = null!;
        private Panel pnlCardsGrid = null!;
        private Panel pnlStatusBar = null!;

        private Label lblBadges = null!;
        private Label lblClientVerLeft = null!;
        private Label lblClientFpsRight = null!;

        private Button btnLogout = null!;
        private Label lblOnline = null!;

        private Image? _logoImage;
        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;
        private Size _lastCardsGridSize = Size.Empty;

        private readonly List<ModeCardVisual> _modeCards = new();
        private int _hoveredCardIndex = -1;

        public LobbyView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            _logoImage = LoginView.LoadLogoImage();
            _bgImage = LoginView.LoadBackgroundImage();
            BuildDashboardUI();

            this.Disposed += (s, e) =>
            {
                _cachedBgBitmap?.Dispose();
                _logoImage?.Dispose();
                _bgImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutDashboard();
                    this.Invalidate();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshPlayerBannerBadges();
            LayoutDashboard();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_bgImage != null && this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
            {
                EnsureCachedBackground();
                if (_cachedBgBitmap != null)
                {
                    e.Graphics.DrawImageUnscaled(_cachedBgBitmap, 0, 0);
                    return;
                }
            }
            base.OnPaintBackground(e);
        }

        private void EnsureCachedBackground()
        {
            if (_bgImage == null) return;
            if (_cachedBgBitmap != null && _cachedBgSize == this.ClientSize) return;

            _cachedBgBitmap?.Dispose();
            _cachedBgSize = this.ClientSize;
            _cachedBgBitmap = new Bitmap(_cachedBgSize.Width, _cachedBgSize.Height);

            using var g = Graphics.FromImage(_cachedBgBitmap);
            LoginView.DrawCoverBackground(g, new Rectangle(Point.Empty, _cachedBgSize), _bgImage);
            using var veilBrush = new SolidBrush(Color.FromArgb(165, 248, 244, 236));
            g.FillRectangle(veilBrush, new Rectangle(Point.Empty, _cachedBgSize));
        }

        private void BuildDashboardUI()
        {
            this.SuspendLayout();

            // 1. THANH BÊN TRÁI (Sidebar 250px)
            pnlSidebar = new Panel
            {
                Width = 250,
                Dock = DockStyle.Left,
                Tag = "sidebar",
                Padding = new Padding(14, 18, 14, 16)
            };
            this.Controls.Add(pnlSidebar);

            var pnlSideLogo = new Panel
            {
                Size = new Size(46, 46),
                Location = new Point(16, 16),
                Tag = "card"
            };
            SetRoundedRegion(pnlSideLogo, 23);
            pnlSideLogo.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

                if (_logoImage != null)
                {
                    e.Graphics.DrawImage(_logoImage, new Rectangle(-2, -2, 50, 50));
                }
                else
                {
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var brush = new SolidBrush(ThemeManager.Primary);
                    using var font = new Font("Segoe UI Symbol", 20f, FontStyle.Bold);
                    e.Graphics.DrawString("♞", font, brush, new RectangleF(0, 0, 46, 46), sf);
                }
            };
            pnlSidebar.Controls.Add(pnlSideLogo);

            var lblSideBrand = new Label
            {
                Text = "CHESS GO",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(70, 12),
                Size = new Size(166, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlSidebar.Controls.Add(lblSideBrand);

            var lblSideSub = new Label
            {
                Text = "Bản lĩnh kỳ thủ",
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(71, 43),
                Size = new Size(165, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlSidebar.Controls.Add(lblSideSub);

            // Menu điều hướng bên trái
            AddNavButton(pnlSidebar, "⊞  Sảnh Chính", 90, isActive: true, () => { });
            AddNavButton(pnlSidebar, "⚔  Đấu Thường", 140, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new CasualRoomView());
            });
            AddNavButton(pnlSidebar, "♜  Đấu Luyện", 190, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new BotSelectionView());
            });
            AddNavButton(pnlSidebar, "♛  Trận Đấu Rank", 240, isActive: false, TryStartRankedMatch);
            AddNavButton(pnlSidebar, "★  Bảng Xếp Hạng", 290, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LeaderboardView());
            });
            AddNavButton(pnlSidebar, "⚙  Cài Đặt", 340, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new SettingsView(this));
            });

            lblClientVerLeft = new Label
            {
                Text = "Client v3.4",
                Font = new Font("Consolas", 8.5f),
                Size = new Size(110, 24),
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlSidebar.Controls.Add(lblClientVerLeft);

            lblClientFpsRight = new Label
            {
                Text = "60 FPS",
                Font = new Font("Consolas", 8.5f),
                Size = new Size(90, 24),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlSidebar.Controls.Add(lblClientFpsRight);

            // 2. VÙNG NỘI DUNG CHÍNH BÊN PHẢI
            pnlContentArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(28, 20, 28, 20)
            };
            this.Controls.Add(pnlContentArea);
            pnlContentArea.BringToFront();

            // 2a. Banner thông tin người chơi phía trên
            var currentUser = LoginView.CurrentAccount;
            string fullName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? currentUser.FullName
                : (currentUser?.Username ?? "Kỳ thủ CHESS GO");
            string handleText = currentUser != null ? $"@{currentUser.Username}" : "@guest_player";
            int elo = currentUser?.Elo ?? 1000;
            int reputation = CasualRoomView.GetEffectiveReputation();
            string nationality = currentUser?.Nationality ?? "Việt Nam";
            string rankName = GetRankTitle(elo);

            pnlPlayerBanner = new Panel
            {
                Height = 106,
                Tag = "card-high"
            };
            SetRoundedRegion(pnlPlayerBanner, 20);
            pnlPlayerBanner.Paint += (s, e) =>
            {
                using var borderPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, pnlPlayerBanner.Width - 1, pnlPlayerBanner.Height - 1);
            };
            pnlContentArea.Controls.Add(pnlPlayerBanner);

            var pnlAvatar = new Panel
            {
                Size = new Size(64, 64),
                Location = new Point(22, 21),
                Tag = "card"
            };
            SetRoundedRegion(pnlAvatar, 32);
            pnlAvatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using var bgBrush = new SolidBrush(Color.FromArgb(26, ThemeManager.Primary));
                using var ringPen = new Pen(Color.FromArgb(120, ThemeManager.Primary), 2f);
                e.Graphics.FillEllipse(bgBrush, 1, 1, 61, 61);
                e.Graphics.DrawEllipse(ringPen, 1, 1, 61, 61);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(ThemeManager.Primary);
                using var font = new Font("Segoe UI Symbol", 27f, FontStyle.Bold);
                e.Graphics.DrawString("♟", font, brush, new RectangleF(0, 1, 64, 64), sf);
            };
            pnlPlayerBanner.Controls.Add(pnlAvatar);

            var lblPlayerName = new Label
            {
                Text = fullName,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Location = new Point(100, 10),
                Size = new Size(640, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlPlayerBanner.Controls.Add(lblPlayerName);

            var lblUsernameHandle = new Label
            {
                Text = handleText,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Location = new Point(101, 42),
                Size = new Size(640, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlPlayerBanner.Controls.Add(lblUsernameHandle);

            lblBadges = new Label
            {
                Text = $"♛ {rankName} ({elo} Elo)    •    ✦ Uy tín: {reputation}/100    •    ◈ {nationality}",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(100, 68),
                Size = new Size(680, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlPlayerBanner.Controls.Add(lblBadges);

            btnLogout = new Button
            {
                Text = "Đăng xuất",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(130, 44),
                UseCompatibleTextRendering = true,
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnLogout, 12);
            btnLogout.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LoginView());
            };
            pnlPlayerBanner.Controls.Add(btnLogout);

            // 2b. Lưới 4 Thẻ Chế Độ Chơi
            pnlCardsGrid = new Panel
            {
                Height = 520,
                BackColor = Color.Transparent
            };
            pnlContentArea.Controls.Add(pnlCardsGrid);

            // 2c. Thanh trạng thái chân trang
            pnlStatusBar = new Panel
            {
                Height = 46,
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlStatusBar, 14);
            pnlContentArea.Controls.Add(pnlStatusBar);

            var lblServerVn = new Label
            {
                Text = "●  Máy chủ Việt Nam   [ 24ms ]",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(20, 10),
                Size = new Size(340, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlStatusBar.Controls.Add(lblServerVn);

            lblOnline = new Label
            {
                Text = "●  Trực tuyến: 12,450",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(240, 26),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlStatusBar.Controls.Add(lblOnline);

            this.ResumeLayout(false);
        }

        private void RefreshPlayerBannerBadges()
        {
            if (lblBadges == null || lblBadges.IsDisposed) return;

            var currentUser = LoginView.CurrentAccount;
            int elo = currentUser?.Elo ?? 1000;
            int reputation = CasualRoomView.GetEffectiveReputation();
            string nationality = currentUser?.Nationality ?? "Việt Nam";
            string rankName = GetRankTitle(elo);

            lblBadges.Text = $"♛ {rankName} ({elo} Elo)    •    ✦ Uy tín: {reputation}/100    •    ◈ {nationality}";
        }

        private void TryStartRankedMatch()
        {
            int currentRep = CasualRoomView.GetEffectiveReputation();
            if (currentRep <= 80)
            {
                ChessMessageBox.Show(
                    this,
                    $"Điểm Uy tín hiện tại của bạn là {currentRep}/100 (cần đạt trên 80 điểm để tham gia Đấu Rank).\n\n" +
                    "Bạn cần tham gia Đấu thường, Đấu giải trí hoặc Đấu luyện để tăng điểm Uy tín!",
                    "Không đủ điểm Uy tín",
                    ChessMsgType.Warning
                );
                return;
            }

            int myElo = LoginView.CurrentAccount?.Elo ?? 1000;
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.CreateRankedForPlayer(myElo), new LobbyView()));
            }
        }

        public static string GetRankTitle(int elo)
        {
            if (elo >= 1900) return "Đại Kiện Tướng";
            if (elo >= 1600) return "Kim Cương";
            if (elo >= 1400) return "Bạch Kim";
            if (elo >= 1200) return "Vàng";
            if (elo >= 1000) return "Bạc";
            return "Đồng";
        }

        private void LayoutDashboard()
        {
            if (pnlContentArea == null || pnlCardsGrid == null) return;
            if (this.ClientSize.Width < 300 || this.ClientSize.Height < 300) return;

            this.SuspendLayout();

            if (pnlSidebar != null && lblClientVerLeft != null && lblClientFpsRight != null)
            {
                int sideH = pnlSidebar.ClientSize.Height;
                lblClientVerLeft.Location = new Point(18, Math.Max(400, sideH - 32));
                lblClientFpsRight.Location = new Point(142, Math.Max(400, sideH - 32));
            }

            int rawW = Math.Max(880, pnlContentArea.ClientSize.Width - 56);
            int shellW = Math.Min(rawW, 1460);
            int shellX = 28 + (rawW - shellW) / 2;

            pnlPlayerBanner.Location = new Point(shellX, 18);
            pnlPlayerBanner.Width = shellW;

            if (btnLogout != null)
            {
                btnLogout.Location = new Point(pnlPlayerBanner.Width - btnLogout.Width - 22, 31);
            }

            pnlStatusBar.Location = new Point(shellX, Math.Max(560, pnlContentArea.ClientSize.Height - 64));
            pnlStatusBar.Width = shellW;

            if (lblOnline != null)
            {
                lblOnline.Location = new Point(pnlStatusBar.Width - lblOnline.Width - 22, 10);
            }

            int spaceBetween = Math.Max(440, pnlStatusBar.Top - pnlPlayerBanner.Bottom - 28);
            int gridH = Math.Clamp((int)(spaceBetween * 0.92), 450, 600);
            int gridY = pnlPlayerBanner.Bottom + (pnlStatusBar.Top - pnlPlayerBanner.Bottom - gridH) / 2;

            pnlCardsGrid.Location = new Point(shellX, gridY);
            pnlCardsGrid.Size = new Size(shellW, gridH);

            var targetSize = new Size(shellW, gridH);
            if (_lastCardsGridSize != targetSize)
            {
                _lastCardsGridSize = targetSize;
                RebuildModeCards(shellW, gridH);
                ThemeManager.ApplyTheme(pnlCardsGrid);
            }

            this.ResumeLayout(true);
        }

        private void RebuildModeCards(int totalWidth, int cardHeight)
        {
            pnlCardsGrid.SuspendLayout();
            pnlCardsGrid.Controls.Clear();
            _modeCards.Clear();
            _hoveredCardIndex = -1;

            int gap = 24;
            int cardW = (totalWidth - gap * 3) / 4;

            var card0 = CreateModeCard(
                index: 0, x: 0, width: cardW, height: cardHeight,
                tagBadge: "TỰ DO", iconSymbol: "⚔", title: "ĐẤU THƯỜNG",
                subtitle: "Không sợ mất điểm\nThỏa sức thể hiện!",
                btnText: "Vào Phòng →",
                onClick: () =>
                {
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new CasualRoomView());
                }
            );

            var card1 = CreateModeCard(
                index: 1, x: cardW + gap, width: cardW, height: cardHeight,
                tagBadge: "★ ĐỀ XUẤT • BLITZ 3+2", iconSymbol: "♛", title: "ĐẤU RANK",
                subtitle: "Đẳng cấp lên tiếng\nBảng vàng xướng tên",
                btnText: "⚡ Tìm Trận Rank",
                onClick: TryStartRankedMatch
            );

            var card2 = CreateModeCard(
                index: 2, x: (cardW + gap) * 2, width: cardW, height: cardHeight,
                tagBadge: "AI LV.10", iconSymbol: "♜", title: "ĐẤU LUYỆN",
                subtitle: "Luyện tập đỉnh cao\nTự tin thực chiến",
                btnText: "Đấu Luyện",
                onClick: () =>
                {
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new BotSelectionView());
                }
            );

            var card3 = CreateModeCard(
                index: 3, x: (cardW + gap) * 3, width: cardW, height: cardHeight,
                tagBadge: "MÙA 4 • TỰ DO", iconSymbol: "♠", title: "GIẢI TRÍ",
                subtitle: "Biến hóa khôn lường\nVui không tưởng tượng",
                btnText: "Tìm Trận Giải Trí",
                onClick: () =>
                {
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.EntertainmentMode, new LobbyView()));
                }
            );

            _modeCards.AddRange(new[] { card0, card1, card2, card3 });
            foreach (var item in _modeCards)
            {
                pnlCardsGrid.Controls.Add(item.Card);
            }

            pnlCardsGrid.ResumeLayout(true);
        }

        private ModeCardVisual CreateModeCard(
            int index, int x, int width, int height,
            string tagBadge, string iconSymbol, string title, string subtitle,
            string btnText, Action onClick)
        {
            const int restingOffset = 14;
            int restingHeight = height - restingOffset;

            var visual = new ModeCardVisual
            {
                Index = index,
                BaseX = x,
                CardWidth = width,
                FullHeight = height,
                IsHovered = false,
                IsDimmed = false
            };

            var card = new Panel
            {
                Location = new Point(x, restingOffset),
                Size = new Size(width, restingHeight),
                Tag = "card",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(card, 20);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (visual.IsHovered)
                {
                    using var borderPen = new Pen(ThemeManager.Primary, 3f);
                    e.Graphics.DrawRectangle(borderPen, 1, 1, card.Width - 3, card.Height - 3);
                }
                else
                {
                    int alpha = visual.IsDimmed ? 35 : 65;
                    using var subtlePen = new Pen(Color.FromArgb(alpha, ThemeManager.Primary), 1.5f);
                    e.Graphics.DrawRectangle(subtlePen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            var lblBadge = new Label
            {
                Text = tagBadge,
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Location = new Point(14, 18),
                Size = new Size(width - 28, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted",
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblBadge);

            int btnHeight = 46;
            int btnTop = restingHeight - btnHeight - 20;

            int subHeight = 62;
            int subTop = btnTop - subHeight - 12;

            int titleHeight = 36;
            int titleTop = subTop - titleHeight - 4;

            int iconBoxTop = 52;
            int iconBoxH = Math.Max(150, titleTop - iconBoxTop - 16);

            var pnlIconBox = new Panel
            {
                Location = new Point(22, iconBoxTop),
                Size = new Size(width - 44, iconBoxH),
                Tag = "sidebar",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(pnlIconBox, 16);
            pnlIconBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                int baseCircle = Math.Min(128, Math.Min(pnlIconBox.Width, pnlIconBox.Height) - 28);
                int circleSize = visual.IsHovered ? baseCircle + 10 : baseCircle;
                int cx = (pnlIconBox.Width - circleSize) / 2;
                int cy = (pnlIconBox.Height - circleSize) / 2;

                int fillAlpha = visual.IsHovered ? 44 : (visual.IsDimmed ? 14 : 24);
                int ringAlpha = visual.IsHovered ? 180 : (visual.IsDimmed ? 45 : 75);
                float ringWidth = visual.IsHovered ? 2.2f : 1.5f;

                using var circleBrush = new SolidBrush(Color.FromArgb(fillAlpha, ThemeManager.Primary));
                using var circlePen = new Pen(Color.FromArgb(ringAlpha, ThemeManager.Primary), ringWidth);
                e.Graphics.FillEllipse(circleBrush, cx, cy, circleSize, circleSize);
                e.Graphics.DrawEllipse(circlePen, cx, cy, circleSize, circleSize);

                float fontSize = Math.Clamp(circleSize * 0.42f, 34f, 54f);
                Color iconColor = visual.IsDimmed ? ThemeManager.TextMuted : ThemeManager.Primary;
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(iconColor);
                using var font = new Font("Segoe UI Symbol", fontSize, FontStyle.Bold);
                e.Graphics.DrawString(iconSymbol, font, brush, new RectangleF(0, 0, pnlIconBox.Width, pnlIconBox.Height), sf);
            };
            card.Controls.Add(pnlIconBox);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(12, titleTop),
                Size = new Size(width - 24, titleHeight),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(14, subTop),
                Size = new Size(width - 28, subHeight),
                TextAlign = ContentAlignment.TopCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted",
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblSub);

            var btnAction = new Button
            {
                Text = btnText,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(22, btnTop),
                Size = new Size(width - 44, btnHeight),
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnAction, 14);
            btnAction.Click += (s, e) => onClick();
            card.Controls.Add(btnAction);

            visual.Card = card;
            visual.IconBox = pnlIconBox;
            visual.Badge = lblBadge;
            visual.Title = lblTitle;
            visual.Subtitle = lblSub;
            visual.ActionButton = btnAction;

            AttachHoverHandlers(card, index, onClick);
            return visual;
        }

        private void AttachHoverHandlers(Control root, int cardIndex, Action onClick)
        {
            void AttachRecursive(Control ctrl)
            {
                ctrl.MouseEnter += (s, e) => SetHoveredCard(cardIndex);
                ctrl.MouseLeave += (s, e) =>
                {
                    if (_hoveredCardIndex == cardIndex && !IsCursorInsideCard(cardIndex))
                    {
                        SetHoveredCard(-1);
                    }
                };

                if (ctrl is not Button)
                {
                    ctrl.Click += (s, e) => onClick();
                }

                foreach (Control child in ctrl.Controls)
                {
                    AttachRecursive(child);
                }
            }

            AttachRecursive(root);
        }

        private bool IsCursorInsideCard(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= _modeCards.Count) return false;
            var card = _modeCards[cardIndex].Card;
            if (!card.IsHandleCreated) return false;
            Point localPos = card.PointToClient(Cursor.Position);
            return card.ClientRectangle.Contains(localPos);
        }

        private void SetHoveredCard(int hoveredIndex)
        {
            if (_hoveredCardIndex == hoveredIndex) return;
            _hoveredCardIndex = hoveredIndex;

            const int restingOffset = 14;
            bool anyHovered = hoveredIndex >= 0;

            pnlCardsGrid.SuspendLayout();

            foreach (var item in _modeCards)
            {
                bool isHovered = item.Index == hoveredIndex;
                bool isDimmed = anyHovered && !isHovered;

                if (item.IsHovered == isHovered && item.IsDimmed == isDimmed)
                    continue;

                item.IsHovered = isHovered;
                item.IsDimmed = isDimmed;

                int targetTop = isHovered ? 0 : restingOffset;
                int targetHeight = isHovered ? item.FullHeight : item.FullHeight - restingOffset;

                item.Card.Bounds = new Rectangle(item.BaseX, targetTop, item.CardWidth, targetHeight);
                item.Card.Tag = isHovered ? "card-high" : "card";
                item.Badge.Tag = isHovered ? "primary" : "muted";
                item.Title.Tag = isHovered ? "primary" : (isDimmed ? "muted" : null);

                int btnHeight = 46;
                int btnTop = targetHeight - btnHeight - 20;
                int subHeight = 62;
                int subTop = btnTop - subHeight - 12;
                int titleHeight = 36;
                int titleTop = subTop - titleHeight - 4;

                item.Title.Top = titleTop;
                item.Subtitle.Top = subTop;
                item.ActionButton.Top = btnTop;

                ThemeManager.ApplyTheme(item.Card);
                item.Card.Invalidate();
                item.IconBox.Invalidate();
            }

            pnlCardsGrid.ResumeLayout(true);
        }

        private void AddNavButton(Panel parent, string text, int top, bool isActive, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9.5f, isActive ? FontStyle.Bold : FontStyle.Regular),
                Location = new Point(14, top),
                Size = new Size(222, 42),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                UseCompatibleTextRendering = true,
                Tag = isActive ? null : "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btn, 16);
            btn.Click += (s, e) => onClick();
            parent.Controls.Add(btn);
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

        private void LobbyView_Load(object sender, EventArgs e)
        {
        }
    }
}