using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class LeaderboardView : UserControl
    {
        private record RankEntry(
            int Rank,
            string PlayerName,
            string Subtitle,
            string TierTitle,
            int Elo,
            string EloDelta,
            double WinRate,
            int Reputation
        );

        private readonly List<RankEntry> _vietnamTop = new()
        {
            new(1, "Magnus_AI_VN", "Chuỗi 14 trận thắng liên tiếp", "THÁCH ĐẤU", 2480, "+28 tuần này", 78.5, 100),
            new(2, "Hikaru_Knight", "Đội tuyển Hà Nội Pro", "Đại Kiện Tướng", 2395, "+14 tuần này", 74.2, 99),
            new(3, "ChessWizard_99", "Hội Cờ TP. Hồ Chí Minh", "Kiện Tướng", 2310, "+8 tuần này", 71.0, 98),
            new(4, "DragonKnight_VN", "Kỳ thủ tự do", "Kiện Tướng FIDE", 2274, "+6 tuần này", 68.2, 98),
            new(5, "QueenGambit_Pro", "CLB Cờ Vua Đà Nẵng", "Kiện Tướng FIDE", 2240, "+5 tuần này", 66.5, 97),
            new(6, "SilentNinja_Chess", "Chiến thuật gia", "Bậc Kim Cương I", 2195, "+11 tuần này", 64.9, 100),
            new(7, "ThangLong_Warrior", "Hội Cờ Thăng Long", "Bậc Kim Cương I", 2160, "+4 tuần này", 63.1, 96),
            new(8, "BachKhoa_BotKiller", "Sinh viên Bách Khoa", "Bậc Kim Cương II", 2125, "+9 tuần này", 61.8, 99)
        };

        private readonly List<RankEntry> _globalTop = new()
        {
            new(1, "AlphaZero_Prime", "Chuỗi 22 trận thắng liên tiếp", "THÁCH ĐẤU", 2890, "+32 tuần này", 84.1, 100),
            new(2, "TokyoTactical_01", "Tokyo Grandmaster Club", "Đại Kiện Tướng", 2815, "+19 tuần này", 80.4, 100),
            new(3, "Magnus_AI_VN", "Đại diện Việt Nam", "Đại Kiện Tướng", 2480, "+28 tuần này", 78.5, 100),
            new(4, "Nordic_Gambit", "Oslo Chess Federation", "Kiện Tướng FIDE", 2445, "+10 tuần này", 73.6, 99),
            new(5, "BerlinWall_GM", "Berlin Tactical", "Kiện Tướng FIDE", 2410, "+7 tuần này", 71.2, 98),
            new(6, "Seoul_Blitzer", "Seoul Esports Chess", "Bậc Kim Cương I", 2380, "+12 tuần này", 69.5, 99),
            new(7, "Hikaru_Knight", "Đội tuyển Hà Nội Pro", "Bậc Kim Cương I", 2395, "+14 tuần này", 74.2, 99),
            new(8, "Paris_Endgame", "Paris Club", "Bậc Kim Cương II", 2340, "+3 tuần này", 67.0, 97)
        };

        private bool _isVietnamScope = true;

        private Panel pnlHeader = null!;
        private Panel pnlTableCard = null!;
        private Panel pnlRowsHost = null!;
        private Panel pnlStickyMyRank = null!;
        private Button btnGlobal = null!;
        private Button btnVietnam = null!;

        public LeaderboardView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildUI();

            this.Resize += (s, e) => LayoutUI();
            LayoutUI();
        }

        private void BuildUI()
        {
            // 1. TOP CONTROL BAR
            pnlHeader = new Panel
            {
                Height = 68,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlHeader);

            var btnBack = new Button
            {
                Text = "← QUAY LẠI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(125, 38),
                Location = new Point(0, 15),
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

            var lblArenaTag = new Label
            {
                Name = "lblArenaTag",
                Text = "🏅 ĐẤU TRƯỜNG HUYỀN THOẠI 🏅",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Size = new Size(460, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlHeader.Controls.Add(lblArenaTag);

            var lblMainTitle = new Label
            {
                Name = "lblMainTitle",
                Text = "BẢNG XẾP HẠNG CAO THỦ",
                Font = new Font("Segoe UI", 19f, FontStyle.Bold),
                Size = new Size(460, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlHeader.Controls.Add(lblMainTitle);

            // Bộ lọc Mùa 4 & Toàn cầu / Việt Nam
            var lblSeason = new Label
            {
                Name = "lblSeason",
                Text = "📅 Mùa 4 (2025)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(125, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "card"
            };
            lblSeason.Paint += (s, e) => ApplyRoundedCorners(lblSeason, 10);
            pnlHeader.Controls.Add(lblSeason);

            btnGlobal = new Button
            {
                Name = "btnGlobal",
                Text = "Toàn cầu",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(92, 36),
                Cursor = Cursors.Hand
            };
            btnGlobal.Paint += (s, e) => ApplyRoundedCorners(btnGlobal, 10);
            btnGlobal.Click += (s, e) => SwitchScope(false);
            pnlHeader.Controls.Add(btnGlobal);

            btnVietnam = new Button
            {
                Name = "btnVietnam",
                Text = "Việt Nam",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(102, 36),
                Cursor = Cursors.Hand
            };
            btnVietnam.Paint += (s, e) => ApplyRoundedCorners(btnVietnam, 10);
            btnVietnam.Click += (s, e) => SwitchScope(true);
            pnlHeader.Controls.Add(btnVietnam);

            // 2. MAIN LEADERBOARD DATA CARD
            pnlTableCard = new Panel
            {
                Tag = "card"
            };
            pnlTableCard.Paint += (s, e) => ApplyRoundedCorners(pnlTableCard, 16);
            this.Controls.Add(pnlTableCard);

            // Header của bảng
            var pnlColHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                Tag = "card-high"
            };
            pnlTableCard.Controls.Add(pnlColHeader);

            AddHeaderCol(pnlColHeader, "HẠNG", 16, 65, ContentAlignment.MiddleCenter);
            AddHeaderCol(pnlColHeader, "TÊN NGƯỜI CHƠI", 95, 320, ContentAlignment.MiddleLeft);
            AddHeaderCol(pnlColHeader, "BẬC RANK", 425, 190, ContentAlignment.MiddleLeft);
            AddHeaderCol(pnlColHeader, "ĐIỂM ELO", 625, 150, ContentAlignment.MiddleRight);
            AddHeaderCol(pnlColHeader, "TỶ LỆ THẮNG", 790, 140, ContentAlignment.MiddleRight);
            AddHeaderCol(pnlColHeader, "UY TÍN", 945, 100, ContentAlignment.MiddleCenter);

            pnlRowsHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent
            };
            pnlTableCard.Controls.Add(pnlRowsHost);
            pnlRowsHost.BringToFront();

            // 3. STICKY BOTTOM BAR: HẠNG CỦA BẠN (#142)
            pnlStickyMyRank = new Panel
            {
                Height = 68,
                Tag = "card-high"
            };
            pnlStickyMyRank.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlStickyMyRank, 14);
                using var goldBrush = new SolidBrush(ThemeManager.Primary);
                e.Graphics.FillRectangle(goldBrush, 0, 0, 6, pnlStickyMyRank.Height);
            };
            this.Controls.Add(pnlStickyMyRank);

            var lblMyRankTag = new Label
            {
                Text = "HẠNG CỦA BẠN:",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(22, 12),
                AutoSize = true,
                Tag = "muted"
            };
            pnlStickyMyRank.Controls.Add(lblMyRankTag);

            var lblMyRankNum = new Label
            {
                Text = "#142",
                Font = new Font("Consolas", 16f, FontStyle.Bold),
                Location = new Point(20, 30),
                AutoSize = true,
                Tag = "primary"
            };
            pnlStickyMyRank.Controls.Add(lblMyRankNum);

            var lblMyProfile = new Label
            {
                Text = "♚  Grandmaster_VN  [Bạn]   •   ⭐ Rank: Vàng II   •   1,450 Elo",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(140, 22),
                AutoSize = true
            };
            pnlStickyMyRank.Controls.Add(lblMyProfile);

            var lblMyStats = new Label
            {
                Name = "lblMyStats",
                Text = "Tỷ lệ thắng: 58.4%   •   🛡 Uy tín: 95/100",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = true,
                Tag = "muted"
            };
            pnlStickyMyRank.Controls.Add(lblMyStats);

            var btnPlayRank = new Button
            {
                Name = "btnPlayRank",
                Text = "⚔ ĐẤU XẾP HẠNG NGAY",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(210, 42),
                Cursor = Cursors.Hand
            };
            btnPlayRank.Paint += (s, e) => ApplyRoundedCorners(btnPlayRank, 12);
            btnPlayRank.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new MatchmakingView(MatchModeConfig.RankRapid10Plus0, new LeaderboardView()));
            };
            pnlStickyMyRank.Controls.Add(btnPlayRank);

            UpdateScopeButtonsVisual();
        }

        private void LayoutUI()
        {
            if (pnlHeader == null || pnlTableCard == null || pnlStickyMyRank == null) return;

            int marginX = 28;
            int contentW = Math.Max(960, this.ClientSize.Width - marginX * 2);

            pnlHeader.Location = new Point(marginX, 10);
            pnlHeader.Width = contentW;

            var lblArena = pnlHeader.Controls["lblArenaTag"];
            var lblTitle = pnlHeader.Controls["lblMainTitle"];
            if (lblArena != null) lblArena.Location = new Point((contentW - lblArena.Width) / 2, 4);
            if (lblTitle != null) lblTitle.Location = new Point((contentW - lblTitle.Width) / 2, 22);

            btnVietnam.Location = new Point(contentW - btnVietnam.Width, 16);
            btnGlobal.Location = new Point(btnVietnam.Left - btnGlobal.Width - 6, 16);
            var lblSeason = pnlHeader.Controls["lblSeason"];
            if (lblSeason != null)
                lblSeason.Location = new Point(btnGlobal.Left - lblSeason.Width - 10, 16);

            pnlStickyMyRank.Location = new Point(marginX, Math.Max(550, this.ClientSize.Height - 82));
            pnlStickyMyRank.Width = contentW;

            var btnPlayRank = pnlStickyMyRank.Controls["btnPlayRank"];
            var lblMyStats = pnlStickyMyRank.Controls["lblMyStats"];
            if (btnPlayRank != null)
                btnPlayRank.Location = new Point(contentW - btnPlayRank.Width - 16, 13);
            if (lblMyStats != null && btnPlayRank != null)
                lblMyStats.Location = new Point(btnPlayRank.Left - lblMyStats.Width - 24, 24);

            int tableTop = pnlHeader.Bottom + 10;
            int tableH = Math.Max(390, pnlStickyMyRank.Top - tableTop - 12);
            pnlTableCard.Location = new Point(marginX, tableTop);
            pnlTableCard.Size = new Size(contentW, tableH);

            PopulateRows(contentW);
        }

        private void PopulateRows(int totalW)
        {
            pnlRowsHost.Controls.Clear();
            var list = _isVietnamScope ? _vietnamTop : _globalTop;
            int y = 0;

            foreach (var item in list)
            {
                bool isTop1 = item.Rank == 1;
                bool isTop3 = item.Rank <= 3;
                int rowH = isTop3 ? 56 : 44;

                var row = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(totalW - 18, rowH),
                    Tag = isTop1 ? "card-high" : "card"
                };

                if (isTop1)
                {
                    row.Paint += (s, e) =>
                    {
                        using var goldBrush = new SolidBrush(ThemeManager.Primary);
                        e.Graphics.FillRectangle(goldBrush, 0, 0, 5, row.Height);
                    };
                }

                // Cột 1: Hạng
                string rankText = item.Rank switch
                {
                    1 => "👑 #01",
                    2 => "🥈 #02",
                    3 => "🥉 #03",
                    _ => $"#{item.Rank:00}"
                };
                var lblRank = new Label
                {
                    Text = rankText,
                    Font = new Font("Consolas", isTop3 ? 11f : 10f, FontStyle.Bold),
                    Location = new Point(12, 0),
                    Size = new Size(72, rowH),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Tag = isTop1 ? "primary" : (isTop3 ? null : "muted")
                };
                row.Controls.Add(lblRank);

                // Cột 2: Tên người chơi & mô tả
                var lblName = new Label
                {
                    Text = isTop1 ? $"{item.PlayerName}  ✔" : item.PlayerName,
                    Font = new Font("Segoe UI", isTop3 ? 10.5f : 9.5f, FontStyle.Bold),
                    Location = new Point(95, isTop3 ? 7 : 11),
                    Size = new Size(320, 22),
                    Tag = isTop1 ? "primary" : null
                };
                row.Controls.Add(lblName);

                if (isTop3)
                {
                    var lblSub = new Label
                    {
                        Text = item.Subtitle,
                        Font = new Font("Segoe UI", 8f),
                        Location = new Point(95, 30),
                        Size = new Size(320, 18),
                        Tag = "muted"
                    };
                    row.Controls.Add(lblSub);
                }

                // Cột 3: Bậc Rank
                var lblTier = new Label
                {
                    Text = isTop1 ? $"🛡 {item.TierTitle}" : item.TierTitle,
                    Font = new Font("Segoe UI", 9f, isTop1 ? FontStyle.Bold : FontStyle.Regular),
                    Location = new Point(425, 0),
                    Size = new Size(190, rowH),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Tag = isTop1 ? "primary" : "muted"
                };
                row.Controls.Add(lblTier);

                // Cột 4: Điểm Elo
                var lblElo = new Label
                {
                    Text = $"{item.Elo:N0} ({item.EloDelta})",
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                    Location = new Point(605, 0),
                    Size = new Size(175, rowH),
                    TextAlign = ContentAlignment.MiddleRight,
                    Tag = isTop1 ? "primary" : null
                };
                row.Controls.Add(lblElo);

                // Cột 5: Tỷ lệ thắng
                var lblWin = new Label
                {
                    Text = $"{item.WinRate:0.0}%",
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                    Location = new Point(790, 0),
                    Size = new Size(140, rowH),
                    TextAlign = ContentAlignment.MiddleRight
                };
                row.Controls.Add(lblWin);

                // Cột 6: Uy tín
                var lblRep = new Label
                {
                    Text = $"{item.Reputation}/100",
                    Font = new Font("Consolas", 9f, FontStyle.Bold),
                    Location = new Point(945, 0),
                    Size = new Size(100, rowH),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Tag = isTop1 ? "primary" : "muted"
                };
                row.Controls.Add(lblRep);

                pnlRowsHost.Controls.Add(row);
                y += rowH + 2;
            }
        }

        private void SwitchScope(bool isVietnam)
        {
            _isVietnamScope = isVietnam;
            UpdateScopeButtonsVisual();
            PopulateRows(pnlTableCard.Width);
            ThemeManager.ApplyTheme(this);
        }

        private void UpdateScopeButtonsVisual()
        {
            if (btnVietnam == null || btnGlobal == null) return;
            btnVietnam.Tag = _isVietnamScope ? null : "nav";
            btnGlobal.Tag = !_isVietnamScope ? null : "nav";
        }

        private static void AddHeaderCol(Panel parent, string text, int x, int w, ContentAlignment align)
        {
            var lbl = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(x, 0),
                Size = new Size(w, parent.Height),
                TextAlign = align,
                Tag = "muted"
            };
            parent.Controls.Add(lbl);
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