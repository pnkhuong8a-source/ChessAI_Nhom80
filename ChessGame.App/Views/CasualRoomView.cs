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
        public string DisplayName { get; init; } = "Đối thủ";
        public string Handle { get; init; } = "@opponent";
        public string AvatarSymbol { get; init; } = "♞";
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

        // --- Điều khiển cho cột Vào nhanh (vs Bot - dùng trong Đấu Giải Trí) ---
        private readonly List<Button> _botDiffButtons = new();
        private readonly List<Button> _botSideButtons = new();
        private readonly List<Button> _botTimeButtons = new();
        private BotDifficulty _selectedBotDiff = BotDifficulty.Medium;
        private string _selectedBotSide = "Trắng";
        private string _selectedBotTime = "10+0";

        // --- Điều khiển cho cột Tạo phòng 1vs1 (Cùng máy - dùng cho cả Đấu Thường & Giải Trí) ---
        private TextBox txtWhitePlayer = null!;
        private TextBox txtBlackPlayer = null!;
        private readonly List<Button> _pvpTimeButtons = new();
        private CheckBox chkAutoFlipBoard = null!;
        private Label lblRoomSummary = null!;
        private string _selectedPvpTime = "10+0";

        private static readonly string[] DiffLabels = { "Dễ", "Trung bình", "Khó" };
        private static readonly BotDifficulty[] DiffValues = { BotDifficulty.Easy, BotDifficulty.Medium, BotDifficulty.Hard };

        private static readonly string[] SideLabels = { "♔ Trắng", "⇄ Ngẫu nhiên", "♚ Đen" };
        private static readonly string[] SideValues = { "Trắng", "Ngẫu nhiên", "Đen" };
        private static readonly string[] TimeValues = { "3+2", "5+0", "10+0", "Tự do" };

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

            // 1. THANH TIÊU ĐỀ PHÍA TRÊN
            pnlTopBar = new Panel
            {
                Height = 48,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnBack = new Button
            {
                Text = "← QUAY LẠI",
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
                Text = _isArcadeMode ? "♠  ĐẤU GIẢI TRÍ (52 THẺ BÀI)" : "⚔  ĐẤU THƯỜNG",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Size = new Size(520, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblHeaderTitle);

            lblHeaderSubtitle = new Label
            {
                Text = _isArcadeMode ? "Vào nhanh hoặc Tạo phòng 1vs1" : "Cờ vua tiêu chuẩn • 2 Người chơi",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(340, 38),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTopBar.Controls.Add(lblHeaderSubtitle);

            // 2. KHUNG CHỨA NỘI DUNG CHÍNH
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

            // 3. THANH HƯỚNG DẪN DƯỚI ĐÁY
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
                Text = _isArcadeMode ? "♠  LUẬT ĐẤU GIẢI TRÍ 52 THẺ:" : "⚔  LUẬT ĐẤU THƯỜNG 1VS1:",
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
                    ? "Mỗi 20 nước tổng trên bàn cờ, hai bên chọn 1 trong 3 thẻ chiến thuật (Cấp 1 → 4). Ở phòng 1vs1, dùng nút Ẩn/Hiện bộ thẻ trên bàn cờ để tránh lộ thẻ."
                    : "Hai người chơi lần lượt điều khiển quân Trắng và quân Đen trên cùng một máy tính theo luật cờ vua tiêu chuẩn.",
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

        // ==================== CỘT 1 (GIẢI TRÍ): VÀO NHANH VS BOT ====================
        private void BuildBotQuickColumn()
        {
            var lblTitle = new Label
            {
                Name = "lblBotTitle",
                Text = "⚡  VÀO NHANH",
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
                e.Graphics.DrawString("♞", iconFont, iconBrush, new RectangleF(14, 14, 68, 68), sf);

                using var titleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                using var textBrush = new SolidBrush(Color.FromArgb(44, 36, 26));
                e.Graphics.DrawString("Bot Chiến Thuật 52 Thẻ", titleFont, textBrush, new PointF(92, 20));

                using var subFont = new Font("Segoe UI", 9f);
                using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);
                e.Graphics.DrawString("AI tự động bốc thẻ và kích hoạt hiệu ứng theo thế cờ", subFont, mutedBrush, new PointF(92, 48));
            };
            pnlColBotQuick.Controls.Add(pnlBanner);

            var lblDiffCap = new Label
            {
                Name = "lblBotDiffCap",
                Text = "ĐỘ KHÓ CỦA BOT",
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
                Text = "BẠN CẦM QUÂN",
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
                Text = "THỜI GIAN VÁN ĐẤU",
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
                Text = "⚡ VÀO TRẬN NHANH",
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

        // ==================== CỘT 2: TẠO PHÒNG 1VS1 TRÊN CÙNG 1 MÁY ====================
        private void BuildLocalRoomColumn(bool isArcade)
        {
            var currentUser = LoginView.CurrentAccount;
            string defaultPlayer1 = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? currentUser.FullName
                : (currentUser?.Username ?? "Người chơi 1");

            var lblTitle = new Label
            {
                Name = "lblRoomTitle",
                Text = isArcade ? "🏠  TẠO PHÒNG 1VS1" : "⚔  THIẾT LẬP TRẬN ĐẤU 1VS1",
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
                Text = "♔ PHE TRẮNG:",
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
                Text = "♚ PHE ĐEN:",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Location = new Point(20, 68),
                Size = new Size(225, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            txtBlackPlayer = new TextBox
            {
                Text = "Người chơi 2",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(252, 68),
                Width = 360
            };
            txtBlackPlayer.TextChanged += (_, _) => UpdateRoomSummary();

            pnlPlayersBox.Controls.AddRange(new Control[] { lblP1, txtWhitePlayer, lblP2, txtBlackPlayer });

            var lblTimeCap = new Label
            {
                Name = "lblPvpTimeCap",
                Text = "THỜI GIAN MỖI BÊN",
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
                Text = "Tự động xoay chiều bàn cờ mỗi khi đổi lượt",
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
                    ? "• Tới mốc 20, 40, 60, 80 nước: Trắng chọn thẻ trước, Đen chọn sau.\n• Sử dụng nút Ẩn/Hiện bộ thẻ trên bàn cờ để không lộ chiến thuật."
                    : "• Hai người chơi thao tác trực tiếp trên cùng một màn hình.\n• Không tính điểm xếp hạng, thoải mái giao hữu.",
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
                Text = isArcade ? "▶ TẠO PHÒNG & VÀO TRẬN 1VS1" : "▶ BẮT ĐẦU TRẬN ĐẤU 1VS1",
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
            string p1 = string.IsNullOrWhiteSpace(txtWhitePlayer?.Text) ? "Người chơi 1" : txtWhitePlayer.Text.Trim();
            string p2 = string.IsNullOrWhiteSpace(txtBlackPlayer?.Text) ? "Người chơi 2" : txtBlackPlayer.Text.Trim();
            string modeLabel = _isArcadeMode ? "52 Thẻ Bài" : "Cờ Tiêu Chuẩn";
            lblRoomSummary.Text = $"{p1} (Trắng) vs {p2} (Đen) • {_selectedPvpTime} • {modeLabel}";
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
            string p1 = string.IsNullOrWhiteSpace(txtWhitePlayer.Text) ? "Người chơi 1" : txtWhitePlayer.Text.Trim();
            string p2 = string.IsNullOrWhiteSpace(txtBlackPlayer.Text) ? "Người chơi 2" : txtBlackPlayer.Text.Trim();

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
            if (string.Equals(sideChoice, "Trắng", StringComparison.OrdinalIgnoreCase))
                return PieceColor.White;
            if (string.Equals(sideChoice, "Đen", StringComparison.OrdinalIgnoreCase))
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