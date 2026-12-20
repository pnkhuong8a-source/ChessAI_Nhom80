using ChessGame.App.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;

namespace ChessGame.App.Views
{
    public sealed class MatchOpponentProfile
    {
        public string DisplayName { get; init; } = "Ð?i th?";
        public string Handle { get; init; } = "@opponent";
        public string AvatarSymbol { get; init; } = "?";
        public Color AvatarAccent { get; init; } = Color.FromArgb(46, 118, 138);
    }

    public partial class CasualRoomView : UserControl
    {
        private readonly bool _isArcadeMode;

        private Panel pnlTopBar = null!;
        private Button btnBack = null!;
        private Label lblHeaderTitle = null!;
        private Label lblHeaderSubtitle = null!;

        private Panel pnlMainContainer = null!;
        private Panel pnlColBotQuick = null!;
        private Panel pnlColLocalRoom = null!;
        private Panel pnlTipBar = null!;

        // --- Ði?u khi?n cho c?t Vào nhanh (vs Bot - dùng trong Ð?u Gi?i Trí) ---
        private readonly List<Button> _botDiffButtons = new();
        private readonly List<Button> _botSideButtons = new();
        private readonly List<Button> _botTimeButtons = new();
        private BotDifficulty _selectedBotDiff = BotDifficulty.Medium;
        private string _selectedBotSide = "Tr?ng";
        private string _selectedBotTime = "10+0";

        // --- Ði?u khi?n cho c?t T?o phòng 1vs1 (Cùng máy - dùng cho c? Ð?u Thu?ng & Gi?i Trí) ---
        private TextBox txtWhitePlayer = null!;
        private TextBox txtBlackPlayer = null!;
        private readonly List<Button> _pvpTimeButtons = new();
        private CheckBox chkAutoFlipBoard = null!;
        private Label lblRoomSummary = null!;
        private string _selectedPvpTime = "10+0";

        private static readonly string[] DiffLabels = { "D?", "Trung bình", "Khó" };
        private static readonly BotDifficulty[] DiffValues = { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard };

        private static readonly string[] SideLabels = { "? Tr?ng", "? Ng?u nhiên", "? Ðen" };
        private static readonly string[] SideValues = { "Tr?ng", "Ng?u nhiên", "Ðen" };
        private static readonly string[] TimeValues = { "3+2", "5+0", "10+0", "T? do" };

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;

        public CasualRoomView() : this(isArcadeMode: false)
        {
        }

        public CasualRoomView(bool isArcadeMode)
        {
            _isArcadeMode = isArcadeMode;
            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = LoginView.LoadBackgroundImage();

            BuildUI();

            this.Disposed += (s, e) =>
            {
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutUI();
                    this.Invalidate();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LayoutUI();
            RefreshAllOptionGroups();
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

        private void BuildUI()
        {
            this.SuspendLayout();

            // 1. THANH TIÊU Ð? PHÍA TRÊN
            pnlTopBar = new Panel
            {
                Height = 48,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnBack = new Button
            {
                Text = "? QUAY L?I",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(0, 5),
                Size = new Size(148, 38),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBack, 12);
            btnBack.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            pnlTopBar.Controls.Add(btnBack);

            lblHeaderTitle = new Label
            {
                Text = _isArcadeMode ? "?  Ð?U GI?I TRÍ (52 TH? BÀI)" : "?  Ð?U THU?NG",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Size = new Size(520, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblHeaderTitle);

            lblHeaderSubtitle = new Label
            {
                Text = _isArcadeMode ? "Vào nhanh ho?c T?o phòng 1vs1" : "C? vua tiêu chu?n • 2 Ngu?i choi",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(340, 38),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTopBar.Controls.Add(lblHeaderSubtitle);

            // 2. KHUNG CH?A N?I DUNG CHÍNH
            pnlMainContainer = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlMainContainer);

            if (_isArcadeMode)
            {
                pnlColBotQuick = CreateColumnCard();
                pnlColLocalRoom = CreateColumnCard();
                pnlMainContainer.Controls.Add(pnlColBotQuick);
                pnlMainContainer.Controls.Add(pnlColLocalRoom);

                BuildBotQuickColumn();
                BuildLocalRoomColumn(isArcade: true);
            }
            else
            {
                pnlColLocalRoom = CreateColumnCard();
                pnlMainContainer.Controls.Add(pnlColLocalRoom);

                BuildLocalRoomColumn(isArcade: false);
            }

            // 3. THANH HU?NG D?N DU?I ÐÁY
            pnlTipBar = new Panel
            {
                Height = 56,
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlTipBar, 14);
            pnlTipBar.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlTipBar.Width - 1, pnlTipBar.Height - 1);
            };
            this.Controls.Add(pnlTipBar);

            var lblTipTitle = new Label
            {
                Text = _isArcadeMode ? "?  LU?T Ð?U GI?I TRÍ 52 TH?:" : "?  LU?T Ð?U THU?NG 1VS1:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(20, 7),
                Size = new Size(340, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTipBar.Controls.Add(lblTipTitle);

            var lblTipBody = new Label
            {
                Text = _isArcadeMode
                    ? "M?i 20 nu?c t?ng trên bàn c?, hai bên ch?n 1 trong 3 th? chi?n thu?t (C?p 1 ? 4). ? phòng 1vs1, dùng nút ?n/Hi?n b? th? trên bàn c? d? tránh l? th?."
                    : "Hai ngu?i choi l?n lu?t di?u khi?n quân Tr?ng và quân Ðen trên cùng m?t máy tính theo lu?t c? vua tiêu chu?n.",
                Font = new Font("Segoe UI", 9f),
                Location = new Point(20, 27),
                Size = new Size(1280, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTipBar.Controls.Add(lblTipBody);

            this.ResumeLayout(false);
        }

        // ==================== C?T 1 (GI?I TRÍ): VÀO NHANH VS BOT ====================
        private void BuildBotQuickColumn()
        {
            var lblTitle = new Label
            {
                Name = "lblBotTitle",
                Text = "?  VÀO NHANH",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(32, 24),
                Size = new Size(440, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlColBotQuick.Controls.Add(lblTitle);

            var pnlBanner = new Panel
            {
                Name = "pnlBotBanner",
                Location = new Point(32, 70),
                Size = new Size(440, 96),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlBanner, 14);
            pnlBanner.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var iconBrush = new SolidBrush(ThemeManager.Primary);
                using var iconFont = new Font("Segoe UI Symbol", 28f, FontStyle.Bold);
                e.Graphics.DrawString("?", iconFont, iconBrush, new RectangleF(14, 14, 68, 68), sf);

                using var titleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                using var textBrush = new SolidBrush(Color.FromArgb(44, 36, 26));
                e.Graphics.DrawString("Bot Chi?n Thu?t 52 Th?", titleFont, textBrush, new PointF(92, 20));

                using var subFont = new Font("Segoe UI", 9f);
                using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);
                e.Graphics.DrawString("AI t? d?ng b?c th? và kích ho?t hi?u ?ng theo th? c?", subFont, mutedBrush, new PointF(92, 48));
            };
            pnlColBotQuick.Controls.Add(pnlBanner);

            var lblDiffCap = new Label
            {
                Name = "lblBotDiffCap",
                Text = "Ð? KHÓ C?A BOT",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(32, 184),
                Size = new Size(340, 22),
                Tag = "muted"
            };
            pnlColBotQuick.Controls.Add(lblDiffCap);

            _botDiffButtons.Clear();
            for (int i = 0; i < DiffLabels.Length; i++)
            {
                var diff = DiffValues[i];
                var btn = CreateOptionButton(DiffLabels[i], 9.2f);
                btn.Click += (s, e) =>
                {
                    _selectedBotDiff = diff;
                    RefreshAllOptionGroups();
                };
                _botDiffButtons.Add(btn);
                pnlColBotQuick.Controls.Add(btn);
            }

            var lblSideCap = new Label
            {
                Name = "lblBotSideCap",
                Text = "B?N C?M QUÂN",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(32, 268),
                Size = new Size(340, 22),
                Tag = "muted"
            };
            pnlColBotQuick.Controls.Add(lblSideCap);

            _botSideButtons.Clear();
            for (int i = 0; i < SideLabels.Length; i++)
            {
                string val = SideValues[i];
                var btn = CreateOptionButton(SideLabels[i], 9f);
                btn.Click += (s, e) =>
                {
                    _selectedBotSide = val;
                    RefreshAllOptionGroups();
                };
                _botSideButtons.Add(btn);
                pnlColBotQuick.Controls.Add(btn);
            }

            var lblTimeCap = new Label
            {
                Name = "lblBotTimeCap",
                Text = "TH?I GIAN VÁN Ð?U",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(32, 352),
                Size = new Size(340, 22),
                Tag = "muted"
            };
            pnlColBotQuick.Controls.Add(lblTimeCap);

            _botTimeButtons.Clear();
            for (int i = 0; i < TimeValues.Length; i++)
            {
                string val = TimeValues[i];
                var btn = CreateOptionButton(val, 9.2f);
                btn.Click += (s, e) =>
                {
                    _selectedBotTime = val;
                    RefreshAllOptionGroups();
                };
                _botTimeButtons.Add(btn);
                pnlColBotQuick.Controls.Add(btn);
            }

            var btnStartQuickBot = new Button
            {
                Name = "btnStartQuickBot",
                Text = "? VÀO TR?N NHANH",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Height = 48,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btnStartQuickBot.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnStartQuickBot, 14);
            btnStartQuickBot.Click += (s, e) => StartArcadeQuickBotMatch();
            pnlColBotQuick.Controls.Add(btnStartQuickBot);
        }

        // ==================== C?T 2: T?O PHÒNG 1VS1 TRÊN CÙNG 1 MÁY ====================
        private void BuildLocalRoomColumn(bool isArcade)
        {
            var currentUser = UserSession.CurrentAccount;
            string defaultPlayer1 = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? currentUser.FullName
                : (currentUser?.Username ?? "Ngu?i choi 1");

            var lblTitle = new Label
            {
                Name = "lblRoomTitle",
                Text = isArcade ? "??  T?O PHÒNG 1VS1" : "?  THI?T L?P TR?N Ð?U 1VS1",
                Font = new Font("Segoe UI", 15.5f, FontStyle.Bold),
                Location = new Point(32, 24),
                Size = new Size(640, 36),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlColLocalRoom.Controls.Add(lblTitle);

            var pnlPlayersBox = new Panel
            {
                Name = "pnlPlayersBox",
                Location = new Point(32, 72),
                Size = new Size(640, 122),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlPlayersBox, 14);
            pnlColLocalRoom.Controls.Add(pnlPlayersBox);

            var lblP1 = new Label
            {
                Name = "lblP1",
                Text = "? PHE TR?NG:",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Location = new Point(20, 18),
                Size = new Size(225, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            txtWhitePlayer = new TextBox
            {
                Text = defaultPlayer1,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(252, 18),
                Width = 360
            };
            txtWhitePlayer.TextChanged += (_, _) => UpdateRoomSummary();

            var lblP2 = new Label
            {
                Name = "lblP2",
                Text = "? PHE ÐEN:",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Location = new Point(20, 68),
                Size = new Size(225, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            txtBlackPlayer = new TextBox
            {
                Text = "Ngu?i choi 2",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(252, 68),
                Width = 360
            };
            txtBlackPlayer.TextChanged += (_, _) => UpdateRoomSummary();

            pnlPlayersBox.Controls.AddRange(new Control[] { lblP1, txtWhitePlayer, lblP2, txtBlackPlayer });

            var lblTimeCap = new Label
            {
                Name = "lblPvpTimeCap",
                Text = "TH?I GIAN M?I BÊN",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(32, 214),
                Size = new Size(340, 24),
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColLocalRoom.Controls.Add(lblTimeCap);

            _pvpTimeButtons.Clear();
            for (int i = 0; i < TimeValues.Length; i++)
            {
                string val = TimeValues[i];
                var btn = CreateOptionButton(val, 9.8f);
                btn.Click += (s, e) =>
                {
                    _selectedPvpTime = val;
                    RefreshAllOptionGroups();
                    UpdateRoomSummary();
                };
                _pvpTimeButtons.Add(btn);
                pnlColLocalRoom.Controls.Add(btn);
            }

            chkAutoFlipBoard = new CheckBox
            {
                Name = "chkAutoFlipBoard",
                Text = "T? d?ng xoay chi?u bàn c? m?i khi d?i lu?t",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(32, 306),
                AutoSize = true,
                UseCompatibleTextRendering = true,
                Checked = false,
                Cursor = Cursors.Hand
            };
            pnlColLocalRoom.Controls.Add(chkAutoFlipBoard);

            var lblPvpNote = new Label
            {
                Name = "lblPvpNote",
                Text = isArcade
                    ? "• T?i m?c 20, 40, 60, 80 nu?c: Tr?ng ch?n th? tru?c, Ðen ch?n sau.\n• S? d?ng nút ?n/Hi?n b? th? trên bàn c? d? không l? chi?n thu?t."
                    : "• Hai ngu?i choi thao tác tr?c ti?p trên cùng m?t màn hình.\n• Không tính di?m x?p h?ng, tho?i mái giao h?u.",
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(32, 344),
                Size = new Size(640, 52),
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColLocalRoom.Controls.Add(lblPvpNote);

            lblRoomSummary = new Label
            {
                Name = "lblRoomSummary",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                Size = new Size(640, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColLocalRoom.Controls.Add(lblRoomSummary);
            UpdateRoomSummary();

            var btnStartLocalRoom = new Button
            {
                Name = "btnStartLocalRoom",
                Text = isArcade ? "? T?O PHÒNG & VÀO TR?N 1VS1" : "? B?T Ð?U TR?N Ð?U 1VS1",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Height = 54,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btnStartLocalRoom.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnStartLocalRoom, 14);
            btnStartLocalRoom.Click += (s, e) => StartLocalPvPMatch();
            pnlColLocalRoom.Controls.Add(btnStartLocalRoom);
        }

        private void UpdateRoomSummary()
        {
            if (lblRoomSummary == null) return;
            string p1 = string.IsNullOrWhiteSpace(txtWhitePlayer?.Text) ? "Ngu?i choi 1" : txtWhitePlayer.Text.Trim();
            string p2 = string.IsNullOrWhiteSpace(txtBlackPlayer?.Text) ? "Ngu?i choi 2" : txtBlackPlayer.Text.Trim();
            string modeLabel = _isArcadeMode ? "52 Th? Bài" : "C? Tiêu Chu?n";
            lblRoomSummary.Text = $"{p1} (Tr?ng) vs {p2} (Ðen) • {_selectedPvpTime} • {modeLabel}";
        }

        private void StartArcadeQuickBotMatch()
        {
            var (mins, inc) = ParseTimeControl(_selectedBotTime);
            PieceColor humanColor = ResolvePlayerColor(_selectedBotSide);

            var config = new MatchConfig
            {
                Mode = GameMode.ArcadeQuickBot,
                HumanColor = humanColor,
                Difficulty = _selectedBotDiff,
                BotLevel = _selectedBotDiff switch
                {
                    BotDifficulty.Easy => 2,
                    BotDifficulty.Medium => 5,
                    _ => 8
                },
                InitialMinutes = mins,
                IncrementSeconds = inc,
                AutoFlipBoardInPvP = false
            };

            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView(config));
            }
        }

        private void StartLocalPvPMatch()
        {
            var (mins, inc) = ParseTimeControl(_selectedPvpTime);
            string p1 = string.IsNullOrWhiteSpace(txtWhitePlayer.Text) ? "Ngu?i choi 1" : txtWhitePlayer.Text.Trim();
            string p2 = string.IsNullOrWhiteSpace(txtBlackPlayer.Text) ? "Ngu?i choi 2" : txtBlackPlayer.Text.Trim();

            var config = new MatchConfig
            {
                Mode = _isArcadeMode ? GameMode.ArcadeLocalRoom : GameMode.StandardLocalPvP,
                HumanColor = PieceColor.White,
                WhitePlayerName = p1,
                BlackPlayerName = p2,
                InitialMinutes = mins,
                IncrementSeconds = inc,
                AutoFlipBoardInPvP = chkAutoFlipBoard.Checked
            };

            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView(config));
            }
        }

        private static (int Minutes, int Increment) ParseTimeControl(string tc) => tc switch
        {
            "3+2" => (3, 2),
            "5+0" => (5, 0),
            "10+0" => (10, 0),
            _ => (0, 0)
        };

        internal static PieceColor ResolvePlayerColor(string sideChoice)
        {
            if (string.Equals(sideChoice, "Tr?ng", StringComparison.OrdinalIgnoreCase))
                return PieceColor.White;
            if (string.Equals(sideChoice, "Ðen", StringComparison.OrdinalIgnoreCase))
                return PieceColor.Black;

            return Random.Shared.Next(2) == 0 ? PieceColor.White : PieceColor.Black;
        }

        private static Button CreateOptionButton(string text, float fontSize)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
                Height = 44,
                Padding = new Padding(0),
                Margin = new Padding(0),
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Tag = "option",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btn, 10);
            return btn;
        }

        private void RefreshAllOptionGroups()
        {
            if (_isArcadeMode)
            {
                ApplyOptionGroupStyle(_botDiffButtons, DiffValues, _selectedBotDiff);
                ApplyOptionGroupStyle(_botSideButtons, SideValues, _selectedBotSide);
                ApplyOptionGroupStyle(_botTimeButtons, TimeValues, _selectedBotTime);
            }
            ApplyOptionGroupStyle(_pvpTimeButtons, TimeValues, _selectedPvpTime);
        }

        private static void ApplyOptionGroupStyle<T>(List<Button> buttons, T[] values, T activeValue) where T : notnull
        {
            Color activeBg = ThemeManager.Primary;
            Color activeFg = Color.White;
            Color inactiveBg = Color.FromArgb(252, 250, 246);
            Color inactiveFg = Color.FromArgb(52, 44, 34);
            Color inactiveBorder = Color.FromArgb(205, 193, 168);

            for (int i = 0; i < buttons.Count && i < values.Length; i++)
            {
                bool isSelected = EqualityComparer<T>.Default.Equals(values[i], activeValue);
                var btn = buttons[i];
                btn.FlatStyle = FlatStyle.Flat;
                btn.UseVisualStyleBackColor = false;

                if (isSelected)
                {
                    btn.BackColor = activeBg;
                    btn.ForeColor = activeFg;
                    btn.FlatAppearance.BorderColor = activeBg;
                    btn.FlatAppearance.BorderSize = 2;
                    btn.FlatAppearance.MouseOverBackColor = activeBg;
                    btn.FlatAppearance.MouseDownBackColor = activeBg;
                }
                else
                {
                    btn.BackColor = inactiveBg;
                    btn.ForeColor = inactiveFg;
                    btn.FlatAppearance.BorderColor = inactiveBorder;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(242, 236, 222);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(234, 226, 208);
                }
            }
        }

        private void LayoutUI()
        {
            if (pnlTopBar == null || pnlMainContainer == null || pnlTipBar == null) return;
            if (this.ClientSize.Width < 300 || this.ClientSize.Height < 300) return;

            this.SuspendLayout();

            int rawW = Math.Max(900, this.ClientSize.Width - 56);
            int shellW = Math.Min(rawW, 1440);
            int shellX = 28 + (rawW - shellW) / 2;

            pnlTopBar.Location = new Point(shellX, 16);
            pnlTopBar.Width = shellW;
            lblHeaderTitle.Location = new Point((shellW - lblHeaderTitle.Width) / 2, 4);
            lblHeaderSubtitle.Location = new Point(shellW - lblHeaderSubtitle.Width, 5);

            pnlTipBar.Location = new Point(shellX, Math.Max(620, this.ClientSize.Height - pnlTipBar.Height - 18));
            pnlTipBar.Width = shellW;

            int availableH = Math.Max(520, pnlTipBar.Top - pnlTopBar.Bottom - 22);
            int cardH = Math.Clamp((int)(availableH * 0.96), 540, 660);
            int cardY = pnlTopBar.Bottom + (pnlTipBar.Top - pnlTopBar.Bottom - cardH) / 2;

            pnlMainContainer.Location = new Point(shellX, cardY);
            pnlMainContainer.Size = new Size(shellW, cardH);

            if (_isArcadeMode)
            {
                int gap = 28;
                int colW = (shellW - gap) / 2;
                pnlColBotQuick.Bounds = new Rectangle(0, 0, colW, cardH);
                pnlColLocalRoom.Bounds = new Rectangle(colW + gap, 0, colW, cardH);

                LayoutBotQuickColumn(colW, cardH);
                LayoutLocalRoomColumn(colW, cardH);
            }
            else
            {
                int singleW = Math.Clamp((int)(shellW * 0.72), 680, 920);
                int singleX = (shellW - singleW) / 2;
                pnlColLocalRoom.Bounds = new Rectangle(singleX, 0, singleW, cardH);
                LayoutLocalRoomColumn(singleW, cardH);
            }

            RefreshAllOptionGroups();
            this.ResumeLayout(true);
        }

        private void LayoutBotQuickColumn(int colW, int colH)
        {
            int innerW = colW - 64;
            int btnTop = colH - 48 - 24;

            if (pnlColBotQuick.Controls["pnlBotBanner"] is Panel banner)
                banner.Width = innerW;

            int gap = 10;
            int w3 = (innerW - gap * 2) / 3;
            for (int i = 0; i < _botDiffButtons.Count; i++)
                _botDiffButtons[i].Bounds = new Rectangle(32 + i * (w3 + gap), 210, w3, 40);

            for (int i = 0; i < _botSideButtons.Count; i++)
                _botSideButtons[i].Bounds = new Rectangle(32 + i * (w3 + gap), 294, w3, 40);

            int w4 = (innerW - gap * 3) / 4;
            for (int i = 0; i < _botTimeButtons.Count; i++)
                _botTimeButtons[i].Bounds = new Rectangle(32 + i * (w4 + gap), 378, w4, 40);

            if (pnlColBotQuick.Controls["btnStartQuickBot"] is Button btnStart)
                btnStart.Bounds = new Rectangle(32, btnTop, innerW, 48);
        }

        private void LayoutLocalRoomColumn(int colW, int colH)
        {
            int innerW = colW - 64;
            int btnH = 54;
            int btnTop = colH - btnH - 26;

            if (pnlColLocalRoom.Controls["lblRoomTitle"] is Label lblTitle)
                lblTitle.Bounds = new Rectangle(32, 24, innerW, 36);

            if (pnlColLocalRoom.Controls["pnlPlayersBox"] is Panel pBox)
            {
                pBox.Bounds = new Rectangle(32, 72, innerW, 122);
                int labelW = 225;
                int inputX = 20 + labelW + 8;
                int inputW = Math.Max(180, innerW - inputX - 20);

                if (pBox.Controls["lblP1"] is Label l1) l1.Bounds = new Rectangle(20, 18, labelW, 32);
                txtWhitePlayer.Bounds = new Rectangle(inputX, 18, inputW, 32);

                if (pBox.Controls["lblP2"] is Label l2) l2.Bounds = new Rectangle(20, 68, labelW, 32);
                txtBlackPlayer.Bounds = new Rectangle(inputX, 68, inputW, 32);
            }

            if (pnlColLocalRoom.Controls["lblPvpTimeCap"] is Label lblTimeCap)
                lblTimeCap.Bounds = new Rectangle(32, 214, innerW, 24);

            int gap = 12;
            int w4 = (innerW - gap * 3) / 4;
            for (int i = 0; i < _pvpTimeButtons.Count; i++)
                _pvpTimeButtons[i].Bounds = new Rectangle(32 + i * (w4 + gap), 244, w4, 44);

            if (chkAutoFlipBoard != null)
                chkAutoFlipBoard.Location = new Point(32, 308);

            if (pnlColLocalRoom.Controls["lblPvpNote"] is Label lblNote)
                lblNote.Bounds = new Rectangle(32, 346, innerW, 54);

            if (lblRoomSummary != null)
                lblRoomSummary.Bounds = new Rectangle(32, btnTop - 36, innerW, 26);

            if (pnlColLocalRoom.Controls["btnStartLocalRoom"] is Button btnStart)
                btnStart.Bounds = new Rectangle(32, btnTop, innerW, btnH);
        }

        internal static Panel CreateColumnCard()
        {
            bool isHovered = false;
            var card = new Panel
            {
                Tag = "card"
            };
            SetRoundedRegion(card, 20);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (isHovered)
                {
                    using var activePen = new Pen(ThemeManager.Primary, 2.5f);
                    e.Graphics.DrawRectangle(activePen, 1, 1, card.Width - 3, card.Height - 3);
                }
                else
                {
                    using var borderPen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.5f);
                    e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            void BindHover(Control ctrl)
            {
                ctrl.MouseEnter += (s, e) =>
                {
                    if (!isHovered)
                    {
                        isHovered = true;
                        card.Invalidate();
                    }
                };
                ctrl.MouseLeave += (s, e) =>
                {
                    if (!card.IsHandleCreated) return;
                    Point pt = card.PointToClient(Cursor.Position);
                    if (!card.ClientRectangle.Contains(pt) && isHovered)
                    {
                        isHovered = false;
                        card.Invalidate();
                    }
                };
                ctrl.ControlAdded += (s, e) =>
                {
                    if (e.Control != null) BindHover(e.Control);
                };
            }

            BindHover(card);
            return card;
        }

        internal static void SetRoundedRegion(Control ctrl, int radius)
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

        private void CasualRoomView_Load(object sender, EventArgs e)
        {
        }
    }
}