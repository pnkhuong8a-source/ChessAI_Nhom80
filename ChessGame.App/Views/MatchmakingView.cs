using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using ChessGame.Core.Enums;
using Timer = System.Windows.Forms.Timer;

namespace ChessGame.App.Views
{
    public record MatchModeConfig(
        string ModeTitle,
        string EloRangeText,
        string EstimatedWaitText,
        int AutoMatchSeconds = 5,
        string SimulatedOpponentName = "HanoiTactics_99",
        string SimulatedOpponentRank = "Vàng • 1215 Elo",
        string TimeControl = "10+0",
        int SimulatedOpponentElo = 1215,
        string SimulatedOpponentHandle = "@hanoitactics_99",
        string SimulatedOpponentSymbol = "♞",
        int SimulatedOpponentAccentArgb = 0
    )
    {
        private static readonly (string Name, string Handle, string Symbol)[] RealisticPlayers =
        {
            ("Minh Quân", "@minhquan_vn", "♞"),
            ("Tuấn Anh", "@tuananh_hn", "♝"),
            ("Hoàng Nam", "@hoangnam99", "♜"),
            ("Khánh Linh", "@khanhlinh_chess", "♞"),
            ("Đức Anh", "@ducanh_2k3", "♟"),
            ("Quang Huy", "@quanghuy_sg", "♝"),
            ("Thùy Dương", "@thuyduong_kt", "♞"),
            ("Bảo Long", "@baolong_chess", "♜"),
            ("Gia Huy", "@giahuy_dn", "♞"),
            ("Phương Thảo", "@phuongthao_04", "♝")
        };

        public static MatchModeConfig CreateRankedForPlayer(int playerElo)
        {
            int safePlayerElo = Math.Max(100, playerElo);
            int spread = 60;
            int minElo = Math.Max(100, safePlayerElo - spread);
            int maxElo = safePlayerElo + spread;

            // 1. Ưu tiên tìm người chơi thật có mức Elo sát với người chơi (±65 Elo)
            var matchedHuman = FindRealPlayerCloseInElo(safePlayerElo, maxDiff: 65);
            if (matchedHuman != null)
            {
                string humanName = string.IsNullOrWhiteSpace(matchedHuman.FullName)
                    ? matchedHuman.Username
                    : matchedHuman.FullName;
                string humanRank = $"{LobbyView.GetRankTitle(matchedHuman.Elo)} • {matchedHuman.Elo} Elo";

                return new MatchModeConfig(
                    ModeTitle: "ĐẤU RANK  •  BLITZ 3+2  •  MÙA 4",
                    EloRangeText: $"📡 {minElo} - {maxElo} Elo",
                    EstimatedWaitText: "Đang kết nối kỳ thủ cùng mức Elo...",
                    AutoMatchSeconds: Random.Shared.Next(3, 5),
                    SimulatedOpponentName: humanName,
                    SimulatedOpponentRank: humanRank,
                    TimeControl: "3+2",
                    SimulatedOpponentElo: matchedHuman.Elo,
                    SimulatedOpponentHandle: $"@{matchedHuman.Username.ToLowerInvariant()}",
                    SimulatedOpponentSymbol: "♞"
                );
            }

            // 2. Nếu không tìm thấy người thật phù hợp, thầm lặng ghép với bot có Elo tương đương (±30 Elo)
            int botElo = Math.Max(100, safePlayerElo + Random.Shared.Next(-28, 32));
            var profile = RealisticPlayers[Random.Shared.Next(RealisticPlayers.Length)];
            string botRankText = $"{LobbyView.GetRankTitle(botElo)} • {botElo} Elo";

            return new MatchModeConfig(
                ModeTitle: "ĐẤU RANK  •  BLITZ 3+2  •  MÙA 4",
                EloRangeText: $"📡 {minElo} - {maxElo} Elo",
                EstimatedWaitText: "Thời gian chờ ước tính: ~10 giây",
                AutoMatchSeconds: Random.Shared.Next(5, 7),
                SimulatedOpponentName: profile.Name,
                SimulatedOpponentRank: botRankText,
                TimeControl: "3+2",
                SimulatedOpponentElo: botElo,
                SimulatedOpponentHandle: profile.Handle,
                SimulatedOpponentSymbol: profile.Symbol
            );
        }

        public static MatchModeConfig CreateEntertainmentForPlayer(int playerElo)
        {
            int safePlayerElo = Math.Max(100, playerElo);
            int minElo = Math.Max(100, safePlayerElo - 80);
            int maxElo = safePlayerElo + 80;

            // 1. Ưu tiên tìm người chơi thật có trình độ tương đương (±85 Elo)
            var matchedHuman = FindRealPlayerCloseInElo(safePlayerElo, maxDiff: 85);
            if (matchedHuman != null)
            {
                string humanName = string.IsNullOrWhiteSpace(matchedHuman.FullName)
                    ? matchedHuman.Username
                    : matchedHuman.FullName;
                string humanRank = $"{LobbyView.GetRankTitle(matchedHuman.Elo)} • {matchedHuman.Elo} Elo";

                return new MatchModeConfig(
                    ModeTitle: "CHẾ ĐỘ GIẢI TRÍ  •  CỜ THẺ BÀI CHIẾN THUẬT  •  MÙA 4",
                    EloRangeText: $"🎲 {minElo} - {maxElo} Elo",
                    EstimatedWaitText: "Đang kết nối kỳ thủ cùng trình độ...",
                    AutoMatchSeconds: Random.Shared.Next(3, 5),
                    SimulatedOpponentName: humanName,
                    SimulatedOpponentRank: humanRank,
                    TimeControl: "Tự do",
                    SimulatedOpponentElo: matchedHuman.Elo,
                    SimulatedOpponentHandle: $"@{matchedHuman.Username.ToLowerInvariant()}",
                    SimulatedOpponentSymbol: "♞"
                );
            }

            // 2. Không tìm thấy người chơi thật -> âm thầm ghép với bot ẩn danh ngang trình độ (±55 Elo)
            var disguisedBot = GameView.CreateDisguisedEntertainmentOpponent(safePlayerElo);
            string rankDisplay = $"{LobbyView.GetRankTitle(disguisedBot.Elo)} • {disguisedBot.Elo} Elo";

            return new MatchModeConfig(
                ModeTitle: "CHẾ ĐỘ GIẢI TRÍ  •  CỜ THẺ BÀI CHIẾN THUẬT  •  MÙA 4",
                EloRangeText: $"🎲 {minElo} - {maxElo} Elo",
                EstimatedWaitText: "Thời gian chờ ước tính: ~10 giây",
                AutoMatchSeconds: Random.Shared.Next(4, 7),
                SimulatedOpponentName: disguisedBot.DisplayName,
                SimulatedOpponentRank: rankDisplay,
                TimeControl: "Tự do",
                SimulatedOpponentElo: disguisedBot.Elo,
                SimulatedOpponentHandle: disguisedBot.Handle,
                SimulatedOpponentSymbol: disguisedBot.AvatarSymbol,
                SimulatedOpponentAccentArgb: disguisedBot.AvatarAccent.ToArgb()
            );
        }

        private static UserAccountRecord? FindRealPlayerCloseInElo(int playerElo, int maxDiff)
        {
            try
            {
                string accountsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "accounts.json");
                if (!File.Exists(accountsPath)) return null;

                var accounts = JsonSerializer.Deserialize<List<UserAccountRecord>>(File.ReadAllText(accountsPath));
                if (accounts == null || accounts.Count == 0) return null;

                string currentUsername = LoginView.CurrentAccount?.Username ?? string.Empty;
                var candidates = accounts
                    .Where(a => !string.Equals(a.Username, currentUsername, StringComparison.OrdinalIgnoreCase))
                    .Where(a => Math.Abs(a.Elo - playerElo) <= maxDiff)
                    .OrderBy(a => Math.Abs(a.Elo - playerElo))
                    .ToList();

                if (candidates.Count == 0) return null;
                return candidates[Random.Shared.Next(Math.Min(3, candidates.Count))];
            }
            catch
            {
                return null;
            }
        }

        public static MatchModeConfig RankBlitz3Plus2 =>
            CreateRankedForPlayer(LoginView.CurrentAccount?.Elo ?? 1000);

        public static MatchModeConfig RankRapid10Plus0 => new(
            "ĐẤU RANK  •  RAPID 10+0  •  MÙA 4",
            "📡 950 - 1070 Elo",
            "Thời gian chờ ước tính: ~15 giây",
            AutoMatchSeconds: 5,
            SimulatedOpponentName: "Hoàng Nam",
            SimulatedOpponentRank: "Bạc • 1020 Elo",
            TimeControl: "10+0",
            SimulatedOpponentElo: 1020,
            SimulatedOpponentHandle: "@hoangnam99"
        );

        public static MatchModeConfig CasualQuickMatch => new(
            "ĐẤU THƯỜNG  •  GHÉP NGẪU NHIÊN  •  KHÔNG TÍNH ELO",
            "📡 Mọi trình độ (Tự do)",
            "Thời gian chờ ước tính: ~10 giây",
            AutoMatchSeconds: 3,
            SimulatedOpponentName: "Minh Quân",
            SimulatedOpponentRank: "Kỳ thủ Tự do • Uy tín 98/100",
            TimeControl: "10+0",
            SimulatedOpponentElo: 1120,
            SimulatedOpponentHandle: "@minhquan_vn"
        );

        public static MatchModeConfig EntertainmentMode =>
            CreateEntertainmentForPlayer(LoginView.CurrentAccount?.Elo ?? 1000);
    }

    public partial class MatchmakingView : UserControl
    {
        private readonly MatchModeConfig _config;
        private readonly UserControl _returnView;
        private readonly bool _isRankedMatch;

        private readonly Timer _searchTimer;
        private readonly Timer _animTimer;
        private int _elapsedSeconds = 0;
        private float _radarAngle = 0f;
        private bool _matchFound = false;

        private Panel pnlTopBadge = null!;
        private Panel pnlArenaCard = null!;
        private Panel pnlRadar = null!;
        private Label lblStatusTitle = null!;
        private Label lblTimer = null!;
        private Panel pnlMyCard = null!;
        private Panel pnlOpponentCard = null!;
        private Label lblMyName = null!;
        private Label lblMySub = null!;
        private Label lblOpponentName = null!;
        private Label lblOpponentSub = null!;
        private Label lblOpponentAvatar = null!;
        private Button btnCancel = null!;
        private Label lblEstimate = null!;

        public MatchmakingView(MatchModeConfig? config = null, UserControl? returnView = null)
        {
            var resolvedConfig = config ?? MatchModeConfig.RankBlitz3Plus2;
            if (resolvedConfig.ModeTitle.Contains("GIẢI TRÍ", StringComparison.OrdinalIgnoreCase) &&
                resolvedConfig.SimulatedOpponentHandle == "@jokercard_vn")
            {
                resolvedConfig = MatchModeConfig.CreateEntertainmentForPlayer(LoginView.CurrentAccount?.Elo ?? 1000);
            }

            _config = resolvedConfig;
            _returnView = returnView ?? new LobbyView();
            _isRankedMatch = _config.ModeTitle.Contains("RANK", StringComparison.OrdinalIgnoreCase);

            InitializeComponent();
            this.DoubleBuffered = true;

            BuildUI();

            _searchTimer = new Timer { Interval = 1000 };
            _searchTimer.Tick += SearchTimer_Tick;
            _searchTimer.Start();

            _animTimer = new Timer { Interval = 30 };
            _animTimer.Tick += (s, e) =>
            {
                _radarAngle = (_radarAngle + 5f) % 360f;
                pnlRadar?.Invalidate();
            };
            _animTimer.Start();

            this.Disposed += (s, e) =>
            {
                _searchTimer.Stop();
                _searchTimer.Dispose();
                _animTimer.Stop();
                _animTimer.Dispose();
            };

            this.Resize += (s, e) => LayoutUI();
            LayoutUI();
        }

        private void BuildUI()
        {
            // 1. THANH THÔNG TIN CHẾ ĐỘ PHÍA TRÊN
            pnlTopBadge = new Panel
            {
                Height = 48,
                Tag = "card"
            };
            pnlTopBadge.Paint += (s, e) => ApplyRoundedCorners(pnlTopBadge, 14);
            this.Controls.Add(pnlTopBadge);

            var lblModeInfo = new Label
            {
                Text = $"●   {_config.ModeTitle}",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(18, 12),
                AutoSize = true,
                UseCompatibleTextRendering = true
            };
            pnlTopBadge.Controls.Add(lblModeInfo);

            var lblEloRange = new Label
            {
                Name = "lblEloRange",
                Text = _config.EloRangeText,
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                AutoSize = true,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBadge.Controls.Add(lblEloRange);

            // 2. KHUNG ARENA TRUNG TÂM
            pnlArenaCard = new Panel
            {
                Tag = "card"
            };
            pnlArenaCard.Paint += (s, e) => ApplyRoundedCorners(pnlArenaCard, 20);
            this.Controls.Add(pnlArenaCard);

            pnlRadar = new Panel
            {
                Size = new Size(156, 156),
                BackColor = Color.Transparent
            };
            pnlRadar.Paint += PnlRadar_Paint;
            pnlArenaCard.Controls.Add(pnlRadar);

            lblStatusTitle = new Label
            {
                Text = _isRankedMatch ? "ĐANG TÌM ĐỐI THỦ ĐẤU RANK..." : "ĐANG TÌM ĐỐI THỦ...",
                Font = new Font("Segoe UI", 17.5f, FontStyle.Bold),
                Size = new Size(680, 42),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            pnlArenaCard.Controls.Add(lblStatusTitle);

            lblTimer = new Label
            {
                Text = "⏱  00:00",
                Font = new Font("Consolas", 14f, FontStyle.Bold),
                Size = new Size(180, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlArenaCard.Controls.Add(lblTimer);

            // Thẻ kỳ thủ BẠN (Bên trái)
            pnlMyCard = new Panel
            {
                Size = new Size(400, 94),
                Tag = "card-high"
            };
            pnlMyCard.Paint += (s, e) => ApplyRoundedCorners(pnlMyCard, 16);
            pnlArenaCard.Controls.Add(pnlMyCard);

            var lblMyAvatar = new Label
            {
                Text = "♚",
                Font = new Font("Segoe UI Symbol", 22f, FontStyle.Bold),
                Size = new Size(54, 54),
                Location = new Point(14, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlMyCard.Controls.Add(lblMyAvatar);

            var currentUser = LoginView.CurrentAccount;
            string myDisplayName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? $"{currentUser.FullName} [BẠN]"
                : (currentUser != null ? $"{currentUser.Username} [BẠN]" : "Kỳ thủ CHESS GO [BẠN]");
            int myElo = currentUser?.Elo ?? 1000;
            int myRep = CasualRoomView.GetEffectiveReputation();

            lblMyName = new Label
            {
                Text = myDisplayName,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(74, 15),
                Size = new Size(314, 30),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            pnlMyCard.Controls.Add(lblMyName);

            lblMySub = new Label
            {
                Text = $"{myElo} Elo  •  Uy tín {myRep}/100",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(74, 48),
                Size = new Size(314, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlMyCard.Controls.Add(lblMySub);

            // Huy hiệu VS ở giữa
            var lblVs = new Label
            {
                Name = "lblVs",
                Text = "VS",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Size = new Size(48, 48),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlArenaCard.Controls.Add(lblVs);

            // Thẻ ĐỐI THỦ (Bên phải)
            pnlOpponentCard = new Panel
            {
                Size = new Size(400, 94),
                Tag = "sidebar"
            };
            pnlOpponentCard.Paint += (s, e) => ApplyRoundedCorners(pnlOpponentCard, 16);
            pnlArenaCard.Controls.Add(pnlOpponentCard);

            lblOpponentAvatar = new Label
            {
                Text = "?",
                Font = new Font("Segoe UI Symbol", 20f, FontStyle.Bold),
                Size = new Size(54, 54),
                Location = new Point(14, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOpponentAvatar);

            lblOpponentName = new Label
            {
                Text = "Đang tìm kiếm...",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(74, 15),
                Size = new Size(314, 30),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOpponentName);

            lblOpponentSub = new Label
            {
                Text = "● Đang quét kỳ thủ cùng trình độ",
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(74, 48),
                Size = new Size(314, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOpponentSub);

            // Nút HỦY GHÉP TRẬN
            btnCancel = new Button
            {
                Text = "✕   HỦY GHÉP TRẬN",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Size = new Size(256, 44),
                UseCompatibleTextRendering = true,
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            btnCancel.Paint += (s, e) => ApplyRoundedCorners(btnCancel, 22);
            btnCancel.Click += (s, e) => CancelMatchmaking();
            pnlArenaCard.Controls.Add(btnCancel);

            lblEstimate = new Label
            {
                Text = _config.EstimatedWaitText,
                Font = new Font("Segoe UI", 8.8f),
                Size = new Size(460, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlArenaCard.Controls.Add(lblEstimate);
        }

        private void PnlRadar_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int w = pnlRadar.Width;
            int h = pnlRadar.Height;

            using var outerPen = new Pen(Color.FromArgb(110, ThemeManager.Primary), 2f)
            {
                DashPattern = new[] { 6f, 4f }
            };
            e.Graphics.DrawArc(outerPen, 8, 8, w - 16, h - 16, _radarAngle, 300f);

            using var innerPen = new Pen(ThemeManager.Primary, 3f);
            e.Graphics.DrawArc(innerPen, 22, 22, w - 44, h - 44, -_radarAngle * 1.4f, 140f);

            using var coreBrush = new SolidBrush(ThemeManager.SurfaceCardHigh);
            e.Graphics.FillEllipse(coreBrush, 38, 38, w - 76, h - 76);

            using var iconFont = new Font("Segoe UI Symbol", 28f, FontStyle.Bold);
            using var iconBrush = new SolidBrush(ThemeManager.Primary);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString(_matchFound ? "⚔" : (_isRankedMatch ? "♛" : "♚"), iconFont, iconBrush, new RectangleF(0, 0, w, h), sf);
        }

        private void SearchTimer_Tick(object? sender, EventArgs e)
        {
            _elapsedSeconds++;
            int mins = _elapsedSeconds / 60;
            int secs = _elapsedSeconds % 60;
            lblTimer.Text = $"⏱  {mins:00}:{secs:00}";

            if (!_matchFound && _elapsedSeconds >= _config.AutoMatchSeconds)
            {
                _matchFound = true;
                lblStatusTitle.Text = _isRankedMatch
                    ? "ĐÃ TÌM THẤY ĐỐI THỦ ĐẤU RANK!"
                    : "ĐÃ TÌM THẤY ĐỐI THỦ!";
                lblStatusTitle.Tag = "primary";
                lblStatusTitle.ForeColor = ThemeManager.Primary;

                pnlOpponentCard.Tag = "card-high";
                lblOpponentAvatar.Text = string.IsNullOrWhiteSpace(_config.SimulatedOpponentSymbol)
                    ? "♞"
                    : _config.SimulatedOpponentSymbol;
                lblOpponentAvatar.Tag = "primary";
                lblOpponentName.Text = _config.SimulatedOpponentName;
                lblOpponentName.Tag = null;
                lblOpponentSub.Text = _config.SimulatedOpponentRank;
                lblOpponentSub.Tag = "primary";

                btnCancel.Enabled = false;
                btnCancel.Text = _isRankedMatch ? "ĐANG VÀO TRẬN ĐẤU RANK..." : "ĐANG VÀO BÀN CỜ...";
                lblEstimate.Text = "Chuẩn bị khai cuộc trong 2 giây...";

                ThemeManager.ApplyTheme(this);
            }
            else if (_matchFound && _elapsedSeconds >= _config.AutoMatchSeconds + 2)
            {
                _searchTimer.Stop();
                _animTimer.Stop();

                Color opponentAccent = _config.SimulatedOpponentAccentArgb != 0
                    ? Color.FromArgb(_config.SimulatedOpponentAccentArgb)
                    : Color.FromArgb(62, 108, 84);

                var opponent = new MatchOpponentProfile
                {
                    DisplayName = _config.SimulatedOpponentName,
                    Handle = _config.SimulatedOpponentHandle,
                    Elo = _config.SimulatedOpponentElo,
                    AvatarSymbol = string.IsNullOrWhiteSpace(_config.SimulatedOpponentSymbol) ? "♞" : _config.SimulatedOpponentSymbol,
                    AvatarAccent = opponentAccent
                };
                PieceColor assignedColor = CasualRoomView.ResolvePlayerColor("Ngẫu nhiên");

                if (this.FindForm() is Form1 mainForm)
                {
                    mainForm.NavigateTo(new GameView(
                        opponent: opponent,
                        playerColor: assignedColor,
                        timeControl: _config.TimeControl,
                        roomHeaderTitle: _config.ModeTitle,
                        returnToCasualRoom: false
                    ));
                }
            }
        }

        private void CancelMatchmaking()
        {
            _searchTimer.Stop();
            _animTimer.Stop();
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(_returnView);
            }
        }

        private void LayoutUI()
        {
            if (pnlTopBadge == null || pnlArenaCard == null) return;

            int contentW = Math.Min(1040, Math.Max(860, this.ClientSize.Width - 140));
            int leftX = (this.ClientSize.Width - contentW) / 2;

            pnlTopBadge.Location = new Point(leftX, 24);
            pnlTopBadge.Width = contentW;
            var lblElo = pnlTopBadge.Controls["lblEloRange"];
            if (lblElo != null)
                lblElo.Location = new Point(contentW - lblElo.Width - 20, 14);

            int arenaTop = pnlTopBadge.Bottom + 18;
            int arenaH = Math.Max(480, this.ClientSize.Height - arenaTop - 28);
            pnlArenaCard.Location = new Point(leftX, arenaTop);
            pnlArenaCard.Size = new Size(contentW, arenaH);

            int centerX = contentW / 2;
            pnlRadar.Location = new Point(centerX - pnlRadar.Width / 2, 24);
            lblStatusTitle.Location = new Point(centerX - lblStatusTitle.Width / 2, pnlRadar.Bottom + 10);
            lblTimer.Location = new Point(centerX - lblTimer.Width / 2, lblStatusTitle.Bottom + 4);

            int cardsY = lblTimer.Bottom + 24;
            var lblVs = pnlArenaCard.Controls["lblVs"];
            if (lblVs != null)
                lblVs.Location = new Point(centerX - lblVs.Width / 2, cardsY + 23);

            int cardW = Math.Min(410, (contentW - 104) / 2);
            pnlMyCard.Size = new Size(cardW, 94);
            pnlOpponentCard.Size = new Size(cardW, 94);

            lblMyName.Width = cardW - 84;
            lblMySub.Width = cardW - 84;
            lblOpponentName.Width = cardW - 84;
            lblOpponentSub.Width = cardW - 84;

            pnlMyCard.Location = new Point(centerX - 34 - cardW, cardsY);
            pnlOpponentCard.Location = new Point(centerX + 34, cardsY);

            btnCancel.Location = new Point(centerX - btnCancel.Width / 2, cardsY + 122);
            lblEstimate.Location = new Point(centerX - lblEstimate.Width / 2, btnCancel.Bottom + 8);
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

        private void MatchmakingView_Load(object sender, EventArgs e)
        {
        }
    }
}