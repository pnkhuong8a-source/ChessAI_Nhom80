using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace ChessGame.App.Views
{
    public record MatchModeConfig(
        string ModeTitle,
        string EloRangeText,
        string EstimatedWaitText,
        int AutoMatchSeconds = 5,
        string SimulatedOpponentName = "HanoiTactics_99",
        string SimulatedOpponentRank = "Đại Kiện Tướng • 2385 Elo"
    )
    {
        public static MatchModeConfig RankBlitz3Plus2 => new(
            "ĐẤU RANK  •  BLITZ 3+2  •  MÙA 4",
            "📡 2350 - 2480 Elo",
            "Thời gian chờ ước tính: ~15 giây",
            AutoMatchSeconds: 4,
            SimulatedOpponentName: "SaigonBlitz_VN",
            SimulatedOpponentRank: "Đại Kiện Tướng • 2425 Elo"
        );

        public static MatchModeConfig RankRapid10Plus0 => new(
            "ĐẤU RANK  •  RAPID 10+0  •  MÙA 4",
            "📡 1400 - 1500 Elo",
            "Thời gian chờ ước tính: ~25 giây",
            AutoMatchSeconds: 5,
            SimulatedOpponentName: "HanoiTactics_99",
            SimulatedOpponentRank: "Vàng I • 1465 Elo"
        );

        public static MatchModeConfig CasualQuickMatch => new(
            "ĐẤU THƯỜNG  •  GHÉP NGẪU NHIÊN  •  KHÔNG TÍNH ELO",
            "📡 Mọi trình độ (Tự do)",
            "Thời gian chờ ước tính: ~10 giây",
            AutoMatchSeconds: 3,
            SimulatedOpponentName: "PhongLuu_Chess",
            SimulatedOpponentRank: "Kỳ thủ Tự do • Uy tín 98/100"
        );
        public static MatchModeConfig EntertainmentMode => new(
            "CHẾ ĐỘ GIẢI TRÍ  •  CỜ THẺ BÀI CHIẾN THUẬT  •  MÙA 4",
            "🎲 Ghép ngẫu nhiên (Tự do)",
            "Thời gian chờ ước tính: ~12 giây",
            AutoMatchSeconds: 4,
            SimulatedOpponentName: "JokerCard_VN",
            SimulatedOpponentRank: "Bậc Thầy Thẻ Bài • Uy tín 99/100"
        );
    }

    public partial class MatchmakingView : UserControl
    {
        private readonly MatchModeConfig _config;
        private readonly UserControl _returnView;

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
        private Label lblOpponentName = null!;
        private Label lblOpponentSub = null!;
        private Label lblOpponentAvatar = null!;
        private Button btnCancel = null!;
        private Label lblEstimate = null!;

        public MatchmakingView(MatchModeConfig? config = null, UserControl? returnView = null)
        {
            _config = config ?? MatchModeConfig.RankBlitz3Plus2;
            _returnView = returnView ?? new LobbyView();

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
                Location = new Point(18, 13),
                AutoSize = true
            };
            pnlTopBadge.Controls.Add(lblModeInfo);

            var lblEloRange = new Label
            {
                Name = "lblEloRange",
                Text = _config.EloRangeText,
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                AutoSize = true,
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

            // Vòng radar xoay GDI+
            pnlRadar = new Panel
            {
                Size = new Size(156, 156),
                BackColor = Color.Transparent
            };
            pnlRadar.Paint += PnlRadar_Paint;
            pnlArenaCard.Controls.Add(pnlRadar);

            lblStatusTitle = new Label
            {
                Text = "ĐANG TÌM ĐỐI THỦ...",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                Size = new Size(520, 34),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlArenaCard.Controls.Add(lblStatusTitle);

            lblTimer = new Label
            {
                Text = "⏱  00:00",
                Font = new Font("Consolas", 14f, FontStyle.Bold),
                Size = new Size(150, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlArenaCard.Controls.Add(lblTimer);

            // Thẻ kỳ thủ BẠN (Bên trái)
            pnlMyCard = new Panel
            {
                Size = new Size(370, 86),
                Tag = "card-high"
            };
            pnlMyCard.Paint += (s, e) => ApplyRoundedCorners(pnlMyCard, 16);
            pnlArenaCard.Controls.Add(pnlMyCard);

            var lblMyAvatar = new Label
            {
                Text = "♚",
                Font = new Font("Segoe UI Symbol", 22f, FontStyle.Bold),
                Size = new Size(54, 54),
                Location = new Point(16, 16),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlMyCard.Controls.Add(lblMyAvatar);

            var lblMyName = new Label
            {
                Text = "Grandmaster Đăng Khoa  [BẠN]",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(78, 18),
                Size = new Size(280, 22)
            };
            pnlMyCard.Controls.Add(lblMyName);

            var lblMySub = new Label
            {
                Text = "2410 Elo   •   Uy tín 95/100",
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Location = new Point(78, 44),
                Size = new Size(280, 20),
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
                Tag = "primary"
            };
            pnlArenaCard.Controls.Add(lblVs);

            // Thẻ ĐỐI THỦ (Bên phải)
            pnlOpponentCard = new Panel
            {
                Size = new Size(370, 86),
                Tag = "sidebar"
            };
            pnlOpponentCard.Paint += (s, e) => ApplyRoundedCorners(pnlOpponentCard, 16);
            pnlArenaCard.Controls.Add(pnlOpponentCard);

            lblOpponentAvatar = new Label
            {
                Text = "?",
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                Size = new Size(54, 54),
                Location = new Point(16, 16),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOpponentAvatar);

            lblOpponentName = new Label
            {
                Text = "Đang tìm kiếm...",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(78, 18),
                Size = new Size(280, 22),
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOpponentName);

            lblOpponentSub = new Label
            {
                Text = "● Đang quét kỳ thủ cùng trình độ",
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(78, 44),
                Size = new Size(280, 20),
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOpponentSub);

            // Nút HỦY GHÉP TRẬN
            btnCancel = new Button
            {
                Text = "✕   HỦY GHÉP TRẬN",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Size = new Size(235, 44),
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            btnCancel.Paint += (s, e) => ApplyRoundedCorners(btnCancel, 22);
            btnCancel.Click += (s, e) => CancelMatchmaking();
            pnlArenaCard.Controls.Add(btnCancel);

            lblEstimate = new Label
            {
                Text = _config.EstimatedWaitText,
                Font = new Font("Segoe UI", 8.5f),
                Size = new Size(340, 20),
                TextAlign = ContentAlignment.MiddleCenter,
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
            e.Graphics.DrawString(_matchFound ? "⚔" : "♚", iconFont, iconBrush, new RectangleF(0, 0, w, h), sf);
        }

        private void SearchTimer_Tick(object? sender, EventArgs e)
        {
            _elapsedSeconds++;
            int mins = _elapsedSeconds / 60;
            int secs = _elapsedSeconds % 60;
            lblTimer.Text = $"⏱  {mins:00}:{secs:00}";

            // Tự động khớp đối thủ sau số giây cấu hình
            if (!_matchFound && _elapsedSeconds >= _config.AutoMatchSeconds)
            {
                _matchFound = true;
                lblStatusTitle.Text = "ĐÃ TÌM THẤY ĐỐI THỦ!";
                lblStatusTitle.Tag = "primary";
                lblStatusTitle.ForeColor = ThemeManager.Primary;

                pnlOpponentCard.Tag = "card-high";
                lblOpponentAvatar.Text = "♞";
                lblOpponentAvatar.Tag = "primary";
                lblOpponentName.Text = _config.SimulatedOpponentName;
                lblOpponentName.Tag = null;
                lblOpponentSub.Text = _config.SimulatedOpponentRank;
                lblOpponentSub.Tag = "primary";

                btnCancel.Enabled = false;
                btnCancel.Text = "ĐANG VÀO BÀN CỜ...";
                lblEstimate.Text = "Chuẩn bị khai cuộc trong 2 giây...";

                ThemeManager.ApplyTheme(this);
            }
            else if (_matchFound && _elapsedSeconds >= _config.AutoMatchSeconds + 2)
            {
                _searchTimer.Stop();
                _animTimer.Stop();
                if (this.FindForm() is Form1 mainForm)
                {
                    mainForm.NavigateTo(new GameView());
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

            int contentW = Math.Min(980, Math.Max(820, this.ClientSize.Width - 160));
            int leftX = (this.ClientSize.Width - contentW) / 2;

            pnlTopBadge.Location = new Point(leftX, 24);
            pnlTopBadge.Width = contentW;
            var lblElo = pnlTopBadge.Controls["lblEloRange"];
            if (lblElo != null)
                lblElo.Location = new Point(contentW - lblElo.Width - 20, 14);

            int arenaTop = pnlTopBadge.Bottom + 18;
            int arenaH = Math.Max(470, this.ClientSize.Height - arenaTop - 28);
            pnlArenaCard.Location = new Point(leftX, arenaTop);
            pnlArenaCard.Size = new Size(contentW, arenaH);

            int centerX = contentW / 2;
            pnlRadar.Location = new Point(centerX - pnlRadar.Width / 2, 24);
            lblStatusTitle.Location = new Point(centerX - lblStatusTitle.Width / 2, pnlRadar.Bottom + 10);
            lblTimer.Location = new Point(centerX - lblTimer.Width / 2, lblStatusTitle.Bottom + 4);

            int cardsY = lblTimer.Bottom + 24;
            var lblVs = pnlArenaCard.Controls["lblVs"];
            if (lblVs != null)
                lblVs.Location = new Point(centerX - lblVs.Width / 2, cardsY + 19);

            int cardW = Math.Min(380, (contentW - 110) / 2);
            pnlMyCard.Size = new Size(cardW, 86);
            pnlOpponentCard.Size = new Size(cardW, 86);

            pnlMyCard.Location = new Point(centerX - 36 - cardW, cardsY);
            pnlOpponentCard.Location = new Point(centerX + 36, cardsY);

            btnCancel.Location = new Point(centerX - btnCancel.Width / 2, cardsY + 114);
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
    }
}