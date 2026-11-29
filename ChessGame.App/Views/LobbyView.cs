using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class LobbyView : UserControl
    {
        private Panel pnlSidebar = null!;
        private Panel pnlContentArea = null!;
        private Panel pnlPlayerBanner = null!;
        private Panel pnlCardsGrid = null!;
        private Panel pnlStatusBar = null!;

        public LobbyView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildDashboardUI();

            this.Resize += (s, e) => LayoutDashboard();
            LayoutDashboard();
        }

        private void BuildDashboardUI()
        {
            // 1. THANH BÊN TRÁI (Sidebar 240px - Tag = "sidebar" khớp SurfaceSidebar)
            pnlSidebar = new Panel
            {
                Width = 240,
                Dock = DockStyle.Left,
                Tag = "sidebar",
                Padding = new Padding(14, 18, 14, 16)
            };
            this.Controls.Add(pnlSidebar);

            var lblSideBrand = new Label
            {
                Text = "♞ CHESS GO",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(16, 18),
                AutoSize = true,
                Tag = "primary"
            };
            pnlSidebar.Controls.Add(lblSideBrand);

            var lblSideSub = new Label
            {
                Text = "Bình tĩnh, bản lĩnh",
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(18, 46),
                AutoSize = true,
                Tag = "muted"
            };
            pnlSidebar.Controls.Add(lblSideSub);

            // Menu điều hướng bên trái
            AddNavButton(pnlSidebar, "⊞  Sảnh Chính", 88, isActive: true, () => { });
            AddNavButton(pnlSidebar, "⚔  Đấu Thường", 136, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new CasualRoomView());
            });
            AddNavButton(pnlSidebar, "🤖  Luyện Tập Bot", 184, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new BotSelectionView());
            });
            AddNavButton(pnlSidebar, "🏅  Trận Đấu Rank", 232, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.RankBlitz3Plus2, new LobbyView()));
            });
            AddNavButton(pnlSidebar, "📊  Bảng Xếp Hạng", 280, isActive: false, () =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LeaderboardView());
            });

            // Thẻ trạng thái máy chủ dưới đáy Sidebar
            var pnlServerCard = new Panel
            {
                Size = new Size(212, 42),
                Location = new Point(14, 560),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Tag = "card"
            };
            pnlServerCard.Paint += (s, e) => ApplyRoundedCorners(pnlServerCard, 12);
            pnlSidebar.Controls.Add(pnlServerCard);

            var lblServerPing = new Label
            {
                Text = "✔ Máy chủ: Hà Nội      18ms",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(12, 12),
                AutoSize = true,
                Tag = "muted"
            };
            pnlServerCard.Controls.Add(lblServerPing);

            var lblClientVer = new Label
            {
                Text = "Client v3.4                    60 FPS",
                Font = new Font("Consolas", 8f),
                Location = new Point(18, 610),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                AutoSize = true,
                Tag = "muted"
            };
            pnlSidebar.Controls.Add(lblClientVer);

            // 2. VÙNG NỘI DUNG CHÍNH BÊN PHẢI
            pnlContentArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(24, 18, 24, 18)
            };
            this.Controls.Add(pnlContentArea);
            pnlContentArea.BringToFront();

            // 2a. Banner thông tin người chơi phía trên
            pnlPlayerBanner = new Panel
            {
                Height = 84,
                Tag = "card-high"
            };
            pnlPlayerBanner.Paint += (s, e) => ApplyRoundedCorners(pnlPlayerBanner, 20);
            pnlContentArea.Controls.Add(pnlPlayerBanner);

            
            var pnlAvatar = new Panel
            {
                Size = new Size(52, 52),
                Location = new Point(18, 16),
                Tag = "card",
                Cursor = Cursors.Hand
            };
            pnlAvatar.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlAvatar, 26);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(ThemeManager.Primary);
                using var font = new Font("Segoe UI Symbol", 22f, FontStyle.Bold);
                e.Graphics.DrawString("♚", font, brush, new RectangleF(0, 0, 52, 52), sf);
            };
            pnlAvatar.Click += (s, e) => OpenProfile();
            pnlPlayerBanner.Controls.Add(pnlAvatar);

            var lblPlayerName = new Label
            {
                Text = "Grandmaster_VN   [PRO]",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                Location = new Point(82, 16),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            lblPlayerName.Click += (s, e) => OpenProfile();
            pnlPlayerBanner.Controls.Add(lblPlayerName);

            var btnProfile = new Button
            {
                Text = "👤 Hồ Sơ",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(110, 36),
                Location = new Point(pnlPlayerBanner.Width - 128, 24),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnProfile.Paint += (s, e) => ApplyRoundedCorners(btnProfile, 12);
            btnProfile.Click += (s, e) => OpenProfile();
            pnlPlayerBanner.Controls.Add(btnProfile);

            var lblBadges = new Label
            {
                Text = "🏆 Vàng II (1450)    •    🛡 Uy tín: 95/100    •    🪙 24,850 Vàng",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(82, 44),
                AutoSize = true,
                Tag = "primary"
            };
            pnlPlayerBanner.Controls.Add(lblBadges);

            // Các nút tiện ích góc phải Banner
            var btnLeaderboard = new Button
            {
                Text = "🏆 Bảng xếp hạng",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Size = new Size(145, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(740, 24),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnLeaderboard.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LeaderboardView());
            };
            pnlPlayerBanner.Controls.Add(btnLeaderboard);

            var btnLogout = new Button
            {
                Text = "Đăng xuất",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Size = new Size(92, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(895, 24),
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            btnLogout.Paint += (s, e) => ApplyRoundedCorners(btnLogout, 14);
            btnLogout.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LoginView());
            };
            pnlPlayerBanner.Controls.Add(btnLogout);

            // 2b. Lưới 4 Thẻ Chế Độ Chơi (4 Columns)
            pnlCardsGrid = new Panel
            {
                Height = 390,
                BackColor = Color.Transparent
            };
            pnlContentArea.Controls.Add(pnlCardsGrid);

            // 2c. Thanh trạng thái chân trang (Bottom Status Bar)
            pnlStatusBar = new Panel
            {
                Height = 42,
                Tag = "sidebar"
            };
            pnlStatusBar.Paint += (s, e) => ApplyRoundedCorners(pnlStatusBar, 14);
            pnlContentArea.Controls.Add(pnlStatusBar);

            var lblServerVn = new Label
            {
                Text = "●  Máy chủ Việt Nam   [ 24ms ]",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(18, 11),
                AutoSize = true
            };
            pnlStatusBar.Controls.Add(lblServerVn);

            var lblOnline = new Label
            {
                Text = "👥 Trực tuyến: 12,450",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(820, 11),
                AutoSize = true,
                Tag = "primary"
            };
            pnlStatusBar.Controls.Add(lblOnline);
        }

        private void LayoutDashboard()
        {
            if (pnlContentArea == null || pnlCardsGrid == null) return;

            int contentW = Math.Max(800, pnlContentArea.ClientSize.Width - 48);
            pnlPlayerBanner.Location = new Point(24, 16);
            pnlPlayerBanner.Width = contentW;

            pnlStatusBar.Location = new Point(24, Math.Max(520, pnlContentArea.ClientSize.Height - 58));
            pnlStatusBar.Width = contentW;

            int gridTop = pnlPlayerBanner.Bottom + 22;
            int gridHeight = Math.Max(340, pnlStatusBar.Top - gridTop - 22);
            pnlCardsGrid.Location = new Point(24, gridTop);
            pnlCardsGrid.Size = new Size(contentW, gridHeight);

            RebuildModeCards(contentW, gridHeight);
        }

        private void RebuildModeCards(int totalWidth, int cardHeight)
        {
            pnlCardsGrid.Controls.Clear();
            int gap = 18;
            int cardW = (totalWidth - gap * 3) / 4;

            // Thẻ 1: ĐẤU THƯỜNG
            pnlCardsGrid.Controls.Add(CreateModeCard(
                x: 0, width: cardW, height: cardHeight,
                tagBadge: "TỰ DO", iconSymbol: "⚔", title: "ĐẤU THƯỜNG",
                subtitle: "Tạo phòng mã 6 số hoặc ghép nhanh",
                btnText: "Vào Phòng →", isHighlighted: false, isLocked: false,
               onClick: () =>
               {
                   if (this.FindForm() is Form1 mainForm)
                       mainForm.NavigateTo(new CasualRoomView());
               }
            ));

            // Thẻ 2: ĐẤU RANK (Hero Spotlight Card - Đề Xuất)
            pnlCardsGrid.Controls.Add(CreateModeCard(
                x: cardW + gap, width: cardW, height: cardHeight,
                tagBadge: "★ ĐỀ XUẤT • BLITZ 3+2", iconSymbol: "♛", title: "ĐẤU RANK",
                subtitle: "Thi đấu tính điểm Elo chuẩn FIDE",
                btnText: "⚡ Tìm Trận Rank", isHighlighted: true, isLocked: false,
                onClick: () =>
                {
                     if (this.FindForm() is Form1 mainForm)
                         mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.RankBlitz3Plus2, new LobbyView()));
                }

            ));

            // Thẻ 3: ĐẤU VỚI BOT
            pnlCardsGrid.Controls.Add(CreateModeCard(
                x: (cardW + gap) * 2, width: cardW, height: cardHeight,
                tagBadge: "AI LV.10", iconSymbol: "🤖", title: "ĐẤU VỚI BOT",
                subtitle: "10 cấp độ từ 400 đến 2600 Elo",
                btnText: "Luyện Tập", isHighlighted: false, isLocked: false,
                onClick: () =>
                {
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new BotSelectionView());
                }
            ));

            // Thẻ 4: GIẢI TRÍ
            pnlCardsGrid.Controls.Add(CreateModeCard(
                x: (cardW + gap) * 3, width: cardW, height: cardHeight,
                tagBadge: "MÙA 4 • TỰ DO", iconSymbol: "🧩", title: "GIẢI TRÍ",
                subtitle: "Đấu cờ thẻ bài chiến thuật",
                btnText: "Tìm Trận Giải Trí", isHighlighted: false, isLocked: false,
                onClick: () =>
                {
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.EntertainmentMode, new LobbyView()));
                }
            ));
        }

        private Panel CreateModeCard(
            int x, int width, int height,
            string tagBadge, string iconSymbol, string title, string subtitle,
            string btnText, bool isHighlighted, bool isLocked, Action onClick)
        {
            var card = new Panel
            {
                Location = new Point(x, isHighlighted ? 0 : 8),
                Size = new Size(width, isHighlighted ? height : height - 8),
                Tag = isHighlighted ? "card-high" : "card"
            };
            card.Paint += (s, e) =>
            {
                ApplyRoundedCorners(card, 22);
                if (isHighlighted)
                {
                    using var borderPen = new Pen(ThemeManager.Primary, 3);
                    e.Graphics.DrawRectangle(borderPen, 1, 1, card.Width - 3, card.Height - 3);
                }
            };

            var lblBadge = new Label
            {
                Text = tagBadge,
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Location = new Point(16, 16),
                Size = new Size(width - 32, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = isHighlighted ? "primary" : "muted"
            };
            card.Controls.Add(lblBadge);

            // Khung biểu tượng trung tâm
            int iconBoxH = Math.Max(110, height - 210);
            var pnlIconBox = new Panel
            {
                Location = new Point(18, 46),
                Size = new Size(width - 36, iconBoxH),
                Tag = "sidebar"
            };
            pnlIconBox.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlIconBox, 16);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(isLocked ? ThemeManager.TextMuted : ThemeManager.Primary);
                using var font = new Font("Segoe UI Symbol", 36f, FontStyle.Bold);
                e.Graphics.DrawString(iconSymbol, font, brush, new RectangleF(0, 0, pnlIconBox.Width, pnlIconBox.Height), sf);
            };
            card.Controls.Add(pnlIconBox);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Location = new Point(12, pnlIconBox.Bottom + 14),
                Size = new Size(width - 24, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = isHighlighted ? "primary" : (isLocked ? "muted" : null)
            };
            card.Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(14, lblTitle.Bottom + 4),
                Size = new Size(width - 28, 32),
                TextAlign = ContentAlignment.TopCenter,
                Tag = "muted"
            };
            card.Controls.Add(lblSub);

            var btnAction = new Button
            {
                Text = btnText,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(18, height - (isHighlighted ? 58 : 66)),
                Size = new Size(width - 36, 40),
                Enabled = !isLocked,
                Tag = isLocked ? "nav" : null,
                Cursor = isLocked ? Cursors.Default : Cursors.Hand
            };
            btnAction.Paint += (s, e) => ApplyRoundedCorners(btnAction, 16);
            btnAction.Click += (s, e) => onClick();
            card.Controls.Add(btnAction);

            return card;
        }

        private void AddNavButton(Panel parent, string text, int top, bool isActive, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9.5f, isActive ? FontStyle.Bold : FontStyle.Regular),
                Location = new Point(14, top),
                Size = new Size(212, 38),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Tag = isActive ? null : "nav",
                Cursor = Cursors.Hand
            };
            btn.Paint += (s, e) => ApplyRoundedCorners(btn, 16);
            btn.Click += (s, e) => onClick();
            parent.Controls.Add(btn);
        }

        private void StartGame()
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView());
            }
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

        private void OpenProfile()
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new ProfileView());
            }
        }
    }
}