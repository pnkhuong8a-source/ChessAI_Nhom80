using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ChessGame.App.Views.Dialogs;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.App.Views
{
    public partial class GameView
    {
        private Label lblHistoryTitle = null!;
        private int _lastTopOfControlsY;
        private bool _isReflowingText;

        private void BuildMatchUI()
        {
            this.SuspendLayout();

            pnlTopBar = new Panel
            {
                Height = 40,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnTopLeave = new Button
            {
                Text = "← RỜI TRẬN",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(0, 3),
                Size = new Size(132, 34),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnTopLeave, 10);
            btnTopLeave.Click += (s, e) => ConfirmAndLeaveMatch();
            pnlTopBar.Controls.Add(btnTopLeave);

            lblMatchTitle = new Label
            {
                Text = $"⚔  {_roomHeaderTitle}",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                Size = new Size(680, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblMatchTitle);

            lblMatchBadge = new Label
            {
                Text = string.Empty,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(360, 34),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Visible = false,
                Tag = "muted"
            };
            pnlTopBar.Controls.Add(lblMatchBadge);

            pnlArena = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlArena);

            PieceColor topColor = TopStripColor;
            string topSymbol = topColor == PieceColor.White ? "♔" : "♚";
            Color topAccent = _isLocalPvP
                ? Color.FromArgb(56, 118, 138)
                : Color.FromArgb(146, 96, 48);

            pnlTopPlayerCard = CreatePlayerStrip(
                stripColorSide: topColor,
                avatarSymbol: topSymbol,
                avatarAccent: topAccent,
                defaultName: $"{GetPlayerName(topColor)} ({GetSideVietnamese(topColor)})",
                subInfo: GetSideVietnamese(topColor),
                isPrimaryAccent: false,
                out lblTopPlayerName,
                out lblTopPlayerSub,
                out lblTopPlayerClock
            );
            pnlArena.Controls.Add(pnlTopPlayerCard);

            if (_isEntertainmentMode)
            {
                lblTopPlayerCardBadge = new Label
                {
                    Text = "🎴 Chưa có thẻ",
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                    Size = new Size(140, 32),
                    TextAlign = ContentAlignment.MiddleCenter,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                SetRoundedRegion(lblTopPlayerCardBadge, 10);
                lblTopPlayerCardBadge.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    var topCard = GetHeldCard(TopStripColor);
                    Color borderCol = topCard != null
                        ? GetCardColor(topCard)
                        : Color.FromArgb(80, ThemeManager.Primary);
                    using var pen = new Pen(borderCol, topCard != null ? 1.8f : 1f);
                    e.Graphics.DrawRectangle(pen, 1, 1, lblTopPlayerCardBadge.Width - 3, lblTopPlayerCardBadge.Height - 3);
                };
                pnlTopPlayerCard.Controls.Add(lblTopPlayerCardBadge);
            }

            pnlBoardFrame = new Panel
            {
                Tag = "card-high"
            };
            SetRoundedRegion(pnlBoardFrame, 12);
            pnlBoardFrame.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var borderPen = new Pen(Color.FromArgb(115, ThemeManager.Primary), 2f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, pnlBoardFrame.Width - 3, pnlBoardFrame.Height - 3);
            };
            pnlArena.Controls.Add(pnlBoardFrame);

            pnlBoardGrid = new Panel
            {
                BackColor = Color.Transparent
            };
            pnlBoardFrame.Controls.Add(pnlBoardGrid);

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    int logicalR = r;
                    int logicalC = c;
                    bool isLight = (r + c) % 2 == 0;
                    var btn = new BoardSquareButton
                    {
                        BackColor = isLight ? ThemeManager.BoardLight : ThemeManager.BoardDark,
                        Tag = new Position(r, c)
                    };
                    btn.Click += OnCellClick;
                    btn.Paint += (s, e) => PaintCellOverlays(btn, logicalR, logicalC, e.Graphics);

                    _cells[r, c] = btn;
                    pnlBoardGrid.Controls.Add(btn);
                }
            }

            if (_isEntertainmentMode)
            {
                pnlCardBroadcast = new Panel
                {
                    Size = new Size(480, 82),
                    BackColor = Color.FromArgb(252, 248, 238),
                    Visible = false,
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(pnlCardBroadcast, 14);
                pnlCardBroadcast.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var stripe = new SolidBrush(_broadcastAccent);
                    e.Graphics.FillRectangle(stripe, 0, 0, 8, pnlCardBroadcast.Height);
                    using var pen = new Pen(_broadcastAccent, 2.2f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnlCardBroadcast.Width - 3, pnlCardBroadcast.Height - 3);
                };
                pnlCardBroadcast.Click += (s, e) => pnlCardBroadcast.Visible = false;

                lblBroadcastHeader = new Label
                {
                    Text = "📢 CÔNG KHAI KÍCH HOẠT THẺ BÀI",
                    Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                    Location = new Point(16, 8),
                    Size = new Size(450, 18),
                    TextAlign = ContentAlignment.MiddleLeft,
                    BackColor = Color.Transparent,
                    ForeColor = _broadcastAccent,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                lblBroadcastHeader.Click += (s, e) => pnlCardBroadcast.Visible = false;
                pnlCardBroadcast.Controls.Add(lblBroadcastHeader);

                lblBroadcastCardTitle = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                    Location = new Point(16, 26),
                    Size = new Size(450, 24),
                    TextAlign = ContentAlignment.TopLeft,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(38, 30, 22),
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                lblBroadcastCardTitle.TextChanged += (s, e) => ReflowBroadcastBanner();
                lblBroadcastCardTitle.Click += (s, e) => pnlCardBroadcast.Visible = false;
                pnlCardBroadcast.Controls.Add(lblBroadcastCardTitle);

                lblBroadcastDetail = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 9f),
                    Location = new Point(16, 50),
                    Size = new Size(450, 24),
                    TextAlign = ContentAlignment.TopLeft,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(74, 62, 48),
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                lblBroadcastDetail.TextChanged += (s, e) => ReflowBroadcastBanner();
                lblBroadcastDetail.Click += (s, e) => pnlCardBroadcast.Visible = false;
                pnlCardBroadcast.Controls.Add(lblBroadcastDetail);

                pnlBoardFrame.Controls.Add(pnlCardBroadcast);
                pnlCardBroadcast.BringToFront();
            }

            PieceColor bottomColor = BottomStripColor;
            string bottomSymbol = bottomColor == PieceColor.White ? "♔" : "♚";

            pnlBottomPlayerCard = CreatePlayerStrip(
                stripColorSide: bottomColor,
                avatarSymbol: bottomSymbol,
                avatarAccent: ThemeManager.Primary,
                defaultName: $"{GetPlayerName(bottomColor)} ({GetSideVietnamese(bottomColor)})",
                subInfo: GetSideVietnamese(bottomColor),
                isPrimaryAccent: true,
                out lblBottomPlayerName,
                out lblBottomPlayerSub,
                out lblBottomPlayerClock
            );
            pnlArena.Controls.Add(pnlBottomPlayerCard);

            pnlSideCard = new Panel
            {
                Tag = "card"
            };
            SetRoundedRegion(pnlSideCard, 18);
            pnlSideCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var borderPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, pnlSideCard.Width - 1, pnlSideCard.Height - 1);
            };
            pnlArena.Controls.Add(pnlSideCard);

            pnlTurnBanner = new Panel
            {
                Location = new Point(18, 18),
                Height = 78,
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlTurnBanner, 14);
            pnlTurnBanner.Paint += (s, e) =>
            {
                Color accent = _gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate
                    ? Color.FromArgb(195, 55, 55)
                    : ThemeManager.Primary;
                using var pen = new Pen(Color.FromArgb(120, accent), 1.6f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlTurnBanner.Width - 1, pnlTurnBanner.Height - 1);
            };
            pnlSideCard.Controls.Add(pnlTurnBanner);

            lblTurnStatus = new Label
            {
                Text = $"●  LƯỢT {GetPlayerName(PieceColor.White).ToUpper()}",
                Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                Location = new Point(14, 10),
                Size = new Size(380, 26),
                TextAlign = ContentAlignment.TopLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            lblTurnStatus.TextChanged += (s, e) => ReflowTurnBanner();
            pnlTurnBanner.Controls.Add(lblTurnStatus);

            lblTurnSub = new Label
            {
                Text = "Chọn quân cờ Trắng để bắt đầu nước đi",
                Font = new Font("Segoe UI", 9.4f),
                Location = new Point(14, 38),
                Size = new Size(380, 24),
                TextAlign = ContentAlignment.TopLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            lblTurnSub.TextChanged += (s, e) => ReflowTurnBanner();
            pnlTurnBanner.Controls.Add(lblTurnSub);

            lblHistoryTitle = new Label
            {
                Text = "BIÊN BẢN NƯỚC ĐI",
                Font = new Font("Consolas", 9.4f, FontStyle.Bold),
                Location = new Point(20, 106),
                Size = new Size(380, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlSideCard.Controls.Add(lblHistoryTitle);

            pnlHistoryBox = new Panel
            {
                Location = new Point(18, 134),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlHistoryBox, 14);
            pnlHistoryBox.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(55, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlHistoryBox.Width - 1, pnlHistoryBox.Height - 1);
            };
            pnlSideCard.Controls.Add(pnlHistoryBox);

            lstMoveHistory = new ListBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(247, 242, 231),
                ForeColor = Color.FromArgb(58, 48, 36),
                IntegralHeight = false,
                SelectionMode = SelectionMode.One,
                Cursor = Cursors.Hand
            };
            lstMoveHistory.SelectedIndexChanged += (s, e) =>
            {
                if (!_isAnalysisMode || _suppressHistorySelectionEvent) return;
                int idx = lstMoveHistory.SelectedIndex;
                if (idx >= 0 && idx < _historyLineEndPly.Count)
                {
                    JumpToAnalysisPly(_historyLineEndPly[idx], syncHistorySelection: false);
                }
            };
            pnlHistoryBox.Controls.Add(lstMoveHistory);

            bool allowBestMoveAnalysis = !_isEntertainmentMode;

            pnlAnalysisBox = new Panel
            {
                Height = allowBestMoveAnalysis ? 118 : 80,
                Visible = false,
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlAnalysisBox, 14);
            pnlAnalysisBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(ThemeManager.Primary, 1.6f);
                e.Graphics.DrawRectangle(pen, 1, 1, pnlAnalysisBox.Width - 3, pnlAnalysisBox.Height - 3);
            };
            pnlSideCard.Controls.Add(pnlAnalysisBox);

            lblAnalysisInfo = new Label
            {
                Text = "Nước 0/0 • Thế cân bằng (0.0)",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(12, 8),
                Size = new Size(380, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlAnalysisBox.Controls.Add(lblAnalysisInfo);

            btnAnaFirst = CreateAnalysisNavButton("|<", () => JumpToAnalysisPly(0));
            btnAnaPrev = CreateAnalysisNavButton("<", () => JumpToAnalysisPly(_analysisPlyIndex - 1));
            btnAnaNext = CreateAnalysisNavButton(">", () => JumpToAnalysisPly(_analysisPlyIndex + 1));
            btnAnaLast = CreateAnalysisNavButton(">|", () => JumpToAnalysisPly(_analysisTimeline.Count - 1));
            pnlAnalysisBox.Controls.AddRange(new Control[] { btnAnaFirst, btnAnaPrev, btnAnaNext, btnAnaLast });

            btnAnaBestMove = new Button
            {
                Text = "✦ Phân tích nước tốt nhất tại thế cờ này",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 36,
                Visible = allowBestMoveAnalysis,
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btnAnaBestMove.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnAnaBestMove, 10);
            btnAnaBestMove.Click += BtnAnaBestMove_Click;
            pnlAnalysisBox.Controls.Add(btnAnaBestMove);

            if (_isEntertainmentMode)
            {
                pnlHeldCardBox = new Panel
                {
                    Height = 112,
                    Tag = "sidebar"
                };
                SetRoundedRegion(pnlHeldCardBox, 14);
                pnlHeldCardBox.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    var activeCard = GetHeldCard(ActiveControlColor);
                    Color borderCol = activeCard != null ? GetCardColor(activeCard) : Color.FromArgb(70, ThemeManager.Primary);
                    using var pen = new Pen(borderCol, activeCard != null ? 2f : 1.2f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnlHeldCardBox.Width - 3, pnlHeldCardBox.Height - 3);
                };
                pnlSideCard.Controls.Add(pnlHeldCardBox);

                lblHeldCardTier = new Label
                {
                    Text = "THẺ BÀI (MỐC 20 NƯỚC • CẤP 1)",
                    Font = new Font("Consolas", 8.2f, FontStyle.Bold),
                    Location = new Point(12, 8),
                    Size = new Size(260, 22),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };
                pnlHeldCardBox.Controls.Add(lblHeldCardTier);

                btnToggleCardPrivacy = new Button
                {
                    Text = "👁 Hiện",
                    Font = new Font("Segoe UI", 8.4f, FontStyle.Bold),
                    Size = new Size(82, 26),
                    FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false,
                    BackColor = Color.FromArgb(236, 228, 212),
                    ForeColor = Color.FromArgb(52, 42, 32),
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand
                };
                btnToggleCardPrivacy.FlatAppearance.BorderColor = Color.FromArgb(185, 170, 145);
                btnToggleCardPrivacy.FlatAppearance.BorderSize = 1;
                SetRoundedRegion(btnToggleCardPrivacy, 8);
                btnToggleCardPrivacy.Click += (s, e) =>
                {
                    PieceColor side = ActiveControlColor;
                    if (GetHeldCard(side) == null) return;
                    SetCardHidden(side, !IsCardHidden(side));
                    UpdateHeldCardUI();
                };
                pnlHeldCardBox.Controls.Add(btnToggleCardPrivacy);

                lblHeldCardName = new Label
                {
                    Text = "Chưa có thẻ bài đang giữ",
                    Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                    Location = new Point(12, 34),
                    Size = new Size(380, 26),
                    TextAlign = ContentAlignment.TopLeft,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Tag = "primary"
                };
                lblHeldCardName.TextChanged += (s, e) =>
                {
                    if (!_isReflowingText) LayoutMatchUI();
                };
                pnlHeldCardBox.Controls.Add(lblHeldCardName);

                btnUseHeldCard = new Button
                {
                    Text = "Rút thẻ ở mốc 20 nước tổng",
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    Location = new Point(12, 68),
                    Size = new Size(380, 36),
                    FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false,
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand
                };
                btnUseHeldCard.FlatAppearance.BorderSize = 0;
                SetRoundedRegion(btnUseHeldCard, 10);
                btnUseHeldCard.Click += BtnUseHeldCard_Click;
                pnlHeldCardBox.Controls.Add(btnUseHeldCard);
            }

            btnHint = new Button
            {
                Text = "✦ Gợi ý nước đi AI",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Height = 42,
                Visible = _enableAiHint,
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnHint, 12);
            btnHint.Click += BtnHint_Click;
            pnlSideCard.Controls.Add(btnHint);

            if (_isPracticeMode)
            {
                btnUndoMove = new Button
                {
                    Text = "↩ Đi lại nước trước",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Height = 40,
                    UseCompatibleTextRendering = true,
                    Tag = "nav",
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(btnUndoMove, 12);
                btnUndoMove.Click += BtnUndoMove_Click;
                pnlSideCard.Controls.Add(btnUndoMove);
            }

            btnFlipBoard = new Button
            {
                Text = "⇅ Xoay bàn",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                Height = 40,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnFlipBoard, 12);
            btnFlipBoard.Click += (s, e) =>
            {
                _isBoardFlipped = !_isBoardFlipped;
                LayoutMatchUI();
                pnlBoardGrid.Invalidate(true);
            };
            pnlSideCard.Controls.Add(btnFlipBoard);

            btnSound = new Button
            {
                Text = AudioManager.IsMuted ? "✕ Tiếng: TẮT" : "♪ Tiếng: BẬT",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                Height = 40,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnSound, 12);
            btnSound.Click += (s, e) =>
            {
                AudioManager.ToggleSound();
                btnSound.Text = AudioManager.IsMuted ? "✕ Tiếng: TẮT" : "♪ Tiếng: BẬT";
            };
            pnlSideCard.Controls.Add(btnSound);

            btnMusic = new Button
            {
                Text = GetMusicButtonText(),
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                Height = 40,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnMusic, 12);
            btnMusic.Click += (s, e) =>
            {
                AudioManager.ChangeMusicVolume();
                btnMusic.Text = GetMusicButtonText();
            };
            pnlSideCard.Controls.Add(btnMusic);

            btnPause = new Button
            {
                Text = "Ⅱ Tạm dừng",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Height = 40,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnPause, 12);
            btnPause.Click += BtnPause_Click;
            pnlSideCard.Controls.Add(btnPause);

            btnResign = new Button
            {
                Text = "⚑ Đầu hàng",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Height = 40,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnResign, 12);
            btnResign.Click += (s, e) => HandleResign();
            pnlSideCard.Controls.Add(btnResign);

            btnBackLobby = new Button
            {
                Text = "Rời trận đấu",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Height = 44,
                UseCompatibleTextRendering = true,
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBackLobby, 12);
            btnBackLobby.Click += (s, e) => ConfirmAndLeaveMatch();
            pnlSideCard.Controls.Add(btnBackLobby);

            this.ResumeLayout(false);
        }

        private static string GetMusicButtonText() =>
            AudioManager.MusicVolume > 0 ? $"♫ Nhạc: {AudioManager.MusicVolume}%" : "✕ Nhạc: TẮT";

        private Panel CreatePlayerStrip(
            PieceColor stripColorSide,
            string avatarSymbol,
            Color avatarAccent,
            string defaultName,
            string subInfo,
            bool isPrimaryAccent,
            out Label lblNameOut,
            out Label lblSubOut,
            out Label lblClockOut)
        {
            var strip = new Panel
            {
                Height = 56,
                Tag = "card-high"
            };
            SetRoundedRegion(strip, 14);
            strip.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool isTurnActive = !_isAnalysisMode &&
                                    (_gameStatus is GameStatus.Playing or GameStatus.Check) &&
                                    _board.CurrentTurn == stripColorSide;
                Color borderColor = isTurnActive
                    ? ThemeManager.Primary
                    : Color.FromArgb(65, ThemeManager.Primary);
                float width = isTurnActive ? 2.2f : 1.2f;
                using var pen = new Pen(borderColor, width);
                e.Graphics.DrawRectangle(pen, 1, 1, strip.Width - 3, strip.Height - 3);
            };

            var pnlAvatar = new Panel
            {
                Size = new Size(42, 42),
                Location = new Point(12, 7),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlAvatar, 21);
            pnlAvatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var bg = new SolidBrush(Color.FromArgb(30, avatarAccent));
                using var pen = new Pen(Color.FromArgb(145, avatarAccent), 1.6f);
                e.Graphics.FillEllipse(bg, 1, 1, 39, 39);
                e.Graphics.DrawEllipse(pen, 1, 1, 39, 39);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(avatarAccent);
                using var font = new Font("Segoe UI Symbol", 18.5f, FontStyle.Bold);
                e.Graphics.DrawString(avatarSymbol, font, brush, new RectangleF(0, 1, 42, 42), sf);
            };
            strip.Controls.Add(pnlAvatar);

            lblNameOut = new Label
            {
                Text = defaultName,
                Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                Location = new Point(64, 5),
                Size = new Size(380, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseCompatibleTextRendering = true
            };
            strip.Controls.Add(lblNameOut);

            lblSubOut = new Label
            {
                Text = subInfo,
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(64, 29),
                Size = new Size(380, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            strip.Controls.Add(lblSubOut);

            int initSec = stripColorSide == PieceColor.White ? _whiteSeconds : _blackSeconds;
            string initialClockText = _isUnlimitedTime ? "∞" : FormatClock(initSec);
            var clockLabel = new Label
            {
                Text = initialClockText,
                Font = new Font("Consolas", 14.5f, FontStyle.Bold),
                Size = new Size(98, 38),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = isPrimaryAccent ? "primary" : "muted"
            };
            SetRoundedRegion(clockLabel, 10);
            clockLabel.Paint += (s, e) =>
            {
                bool isTurnActive = !_isAnalysisMode &&
                                    (_gameStatus is GameStatus.Playing or GameStatus.Check) &&
                                    _board.CurrentTurn == stripColorSide;
                using var pen = new Pen(isTurnActive ? ThemeManager.Primary : Color.FromArgb(55, ThemeManager.Primary), isTurnActive ? 2f : 1f);
                e.Graphics.DrawRectangle(pen, 1, 1, clockLabel.Width - 3, clockLabel.Height - 3);
            };
            strip.Controls.Add(clockLabel);
            lblClockOut = clockLabel;

            return strip;
        }

        private void UpdateTopBarBadge()
        {
            if (lblMatchBadge == null || lblMatchBadge.IsDisposed) return;
            lblMatchBadge.Visible = false;
        }

        private static int MeasureWrappedHeight(string? text, Font font, int width, int minHeight)
        {
            if (string.IsNullOrEmpty(text) || width <= 20)
                return minHeight;

            int safeWidth = Math.Max(40, width - 8);
            Size measured = TextRenderer.MeasureText(
                text,
                font,
                new Size(safeWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);

            return Math.Max(minHeight, measured.Height + 6);
        }

        private void ReflowTurnBanner()
        {
            if (_isReflowingText || pnlSideCard == null || pnlTurnBanner == null || lblTurnStatus == null || lblTurnSub == null)
                return;

            _isReflowingText = true;
            try
            {
                int sideInnerW = Math.Max(220, pnlSideCard.Width - 36);
                int textW = Math.Max(180, sideInnerW - 28);

                pnlTurnBanner.Width = sideInnerW;

                lblTurnStatus.Location = new Point(14, 10);
                lblTurnStatus.Width = textW;
                lblTurnStatus.Height = MeasureWrappedHeight(lblTurnStatus.Text, lblTurnStatus.Font, textW, 24);

                lblTurnSub.Location = new Point(14, lblTurnStatus.Bottom + 4);
                lblTurnSub.Width = textW;
                lblTurnSub.Height = MeasureWrappedHeight(lblTurnSub.Text, lblTurnSub.Font, textW, 22);

                pnlTurnBanner.Height = Math.Max(74, lblTurnSub.Bottom + 10);

                if (lblHistoryTitle != null)
                {
                    lblHistoryTitle.Location = new Point(20, pnlTurnBanner.Bottom + 10);
                    lblHistoryTitle.Width = sideInnerW - 4;
                }

                if (pnlHistoryBox != null && lstMoveHistory != null && _lastTopOfControlsY > 0)
                {
                    int historyTop = (lblHistoryTitle?.Bottom ?? (pnlTurnBanner.Bottom + 32)) + 6;
                    int historyH = Math.Max(84, _lastTopOfControlsY - historyTop - 14);
                    pnlHistoryBox.Bounds = new Rectangle(18, historyTop, sideInnerW, historyH);
                    lstMoveHistory.Bounds = new Rectangle(12, 10, sideInnerW - 24, Math.Max(40, historyH - 20));
                }
            }
            finally
            {
                _isReflowingText = false;
            }
        }

        private void ReflowBroadcastBanner()
        {
            if (pnlBoardFrame == null || pnlCardBroadcast == null || lblBroadcastHeader == null || lblBroadcastCardTitle == null || lblBroadcastDetail == null)
                return;

            int frameSide = pnlBoardFrame.Width;
            if (frameSide <= 0) return;

            int boxW = Math.Min(540, Math.Max(340, frameSide - 28));
            int innerW = boxW - 28;

            lblBroadcastHeader.Location = new Point(16, 8);
            lblBroadcastHeader.Width = innerW;

            lblBroadcastCardTitle.Location = new Point(16, 26);
            lblBroadcastCardTitle.Width = innerW;
            lblBroadcastCardTitle.Height = MeasureWrappedHeight(lblBroadcastCardTitle.Text, lblBroadcastCardTitle.Font, innerW, 24);

            lblBroadcastDetail.Location = new Point(16, lblBroadcastCardTitle.Bottom + 2);
            lblBroadcastDetail.Width = innerW;
            lblBroadcastDetail.Height = MeasureWrappedHeight(lblBroadcastDetail.Text, lblBroadcastDetail.Font, innerW, 22);

            int boxH = Math.Max(78, lblBroadcastDetail.Bottom + 10);
            pnlCardBroadcast.Bounds = new Rectangle((frameSide - boxW) / 2, 14, boxW, boxH);
        }

        private void LayoutMatchUI()
        {
            if (pnlTopBar == null || pnlArena == null || pnlBoardFrame == null || pnlSideCard == null) return;
            if (this.ClientSize.Width < 400 || this.ClientSize.Height < 400) return;

            this.SuspendLayout();

            int rawW = Math.Max(960, this.ClientSize.Width - 28);
            int shellW = Math.Min(rawW, 2400);
            int shellX = 14 + (rawW - shellW) / 2;

            pnlTopBar.Location = new Point(shellX, 8);
            pnlTopBar.Width = shellW;
            lblMatchTitle.Location = new Point((shellW - lblMatchTitle.Width) / 2, 3);
            lblMatchBadge.Location = new Point(shellW - lblMatchBadge.Width, 3);

            int arenaTop = pnlTopBar.Bottom + 6;
            int arenaH = Math.Max(540, this.ClientSize.Height - arenaTop - 10);
            pnlArena.Location = new Point(shellX, arenaTop);
            pnlArena.Size = new Size(shellW, arenaH);

            int sideCardW = Math.Clamp((int)(shellW * 0.27), 380, 560);
            int colGap = 22;
            int leftAreaW = shellW - sideCardW - colGap;

            int stripH = 56;
            int stripGap = 6;
            int framePad = 10;
            int maxBoardByHeight = arenaH - (stripH * 2 + stripGap * 2 + framePad * 2);
            int maxBoardByWidth = leftAreaW - framePad * 2;
            int rawBoardSide = Math.Clamp(Math.Min(maxBoardByHeight, maxBoardByWidth), 420, 1400);
            int cellSize = rawBoardSide / 8;
            int boardSide = cellSize * 8;
            int frameSide = boardSide + framePad * 2;

            int totalLeftH = frameSide + stripH * 2 + stripGap * 2;
            int leftStartY = Math.Max(0, (arenaH - totalLeftH) / 2);
            int leftStartX = Math.Max(0, (leftAreaW - frameSide) / 2);

            pnlTopPlayerCard.Bounds = new Rectangle(leftStartX, leftStartY, frameSide, stripH);
            lblTopPlayerClock.Location = new Point(frameSide - lblTopPlayerClock.Width - 12, (stripH - lblTopPlayerClock.Height) / 2);

            int rightEdgeForTopText = lblTopPlayerClock.Left;
            if (lblTopPlayerCardBadge != null)
            {
                lblTopPlayerCardBadge.Location = new Point(
                    lblTopPlayerClock.Left - lblTopPlayerCardBadge.Width - 8,
                    (stripH - lblTopPlayerCardBadge.Height) / 2);
                rightEdgeForTopText = lblTopPlayerCardBadge.Left;
            }
            lblTopPlayerName.Width = Math.Max(120, rightEdgeForTopText - 72);
            lblTopPlayerSub.Width = Math.Max(120, rightEdgeForTopText - 72);

            pnlBoardFrame.Bounds = new Rectangle(leftStartX, pnlTopPlayerCard.Bottom + stripGap, frameSide, frameSide);
            pnlBoardGrid.Bounds = new Rectangle(framePad, framePad, boardSide, boardSide);

            if (pnlCardBroadcast != null)
            {
                ReflowBroadcastBanner();
            }

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    int visR = _isBoardFlipped ? 7 - r : r;
                    int visC = _isBoardFlipped ? 7 - c : c;
                    _cells[r, c].Bounds = new Rectangle(visC * cellSize, visR * cellSize, cellSize, cellSize);
                }
            }

            pnlBottomPlayerCard.Bounds = new Rectangle(leftStartX, pnlBoardFrame.Bottom + stripGap, frameSide, stripH);
            lblBottomPlayerClock.Location = new Point(frameSide - lblBottomPlayerClock.Width - 12, (stripH - lblBottomPlayerClock.Height) / 2);
            lblBottomPlayerName.Width = lblBottomPlayerClock.Left - 74;
            lblBottomPlayerSub.Width = lblBottomPlayerClock.Left - 74;

            int sideX = leftStartX + frameSide + colGap;
            pnlSideCard.Bounds = new Rectangle(sideX, leftStartY, sideCardW, totalLeftH);

            int sideInnerW = sideCardW - 36;

            int bottomMargin = 18;
            int btnGap = 10;
            int leaveY = totalLeftH - bottomMargin - 44;
            int resignY = leaveY - btnGap - 40;
            int row1Y = resignY - btnGap - 40;

            btnBackLobby.Bounds = new Rectangle(18, leaveY, sideInnerW, 44);

            int halfBtnW = (sideInnerW - btnGap) / 2;
            btnPause.Bounds = new Rectangle(18, resignY, halfBtnW, 40);
            btnResign.Bounds = new Rectangle(18 + halfBtnW + btnGap, resignY, halfBtnW, 40);

            int thirdBtnW = (sideInnerW - btnGap * 2) / 3;
            btnFlipBoard.Bounds = new Rectangle(18, row1Y, thirdBtnW, 40);
            btnSound.Bounds = new Rectangle(18 + thirdBtnW + btnGap, row1Y, thirdBtnW, 40);
            btnMusic.Bounds = new Rectangle(18 + (thirdBtnW + btnGap) * 2, row1Y, thirdBtnW, 40);

            int topOfControlsY = row1Y;
            if (btnUndoMove != null && btnUndoMove.Visible)
            {
                int undoY = topOfControlsY - btnGap - 40;
                btnUndoMove.Bounds = new Rectangle(18, undoY, sideInnerW, 40);
                topOfControlsY = undoY;
            }

            if (btnHint.Visible)
            {
                int hintY = topOfControlsY - btnGap - 42;
                btnHint.Bounds = new Rectangle(18, hintY, sideInnerW, 42);
                topOfControlsY = hintY;
            }

            if (pnlAnalysisBox != null && pnlAnalysisBox.Visible)
            {
                bool showBestMoveBtn = btnAnaBestMove != null && !_isEntertainmentMode;
                int anaBoxH = showBestMoveBtn ? 118 : 80;
                int anaY = topOfControlsY - btnGap - anaBoxH;
                pnlAnalysisBox.Bounds = new Rectangle(18, anaY, sideInnerW, anaBoxH);
                if (lblAnalysisInfo != null)
                    lblAnalysisInfo.Width = sideInnerW - 24;

                int navGap = 8;
                int navW = (sideInnerW - 24 - navGap * 3) / 4;
                if (btnAnaFirst != null) btnAnaFirst.Bounds = new Rectangle(12, 36, navW, 32);
                if (btnAnaPrev != null) btnAnaPrev.Bounds = new Rectangle(12 + (navW + navGap), 36, navW, 32);
                if (btnAnaNext != null) btnAnaNext.Bounds = new Rectangle(12 + (navW + navGap) * 2, 36, navW, 32);
                if (btnAnaLast != null) btnAnaLast.Bounds = new Rectangle(12 + (navW + navGap) * 3, 36, sideInnerW - 24 - (navW + navGap) * 3, 32);
                if (btnAnaBestMove != null)
                {
                    btnAnaBestMove.Visible = showBestMoveBtn;
                    if (showBestMoveBtn)
                        btnAnaBestMove.Bounds = new Rectangle(12, 74, sideInnerW - 24, 36);
                }

                topOfControlsY = anaY;
            }

            if (pnlHeldCardBox != null && pnlHeldCardBox.Visible)
            {
                int cardNameW = sideInnerW - 24;
                int cardNameH = lblHeldCardName != null
                    ? MeasureWrappedHeight(lblHeldCardName.Text, lblHeldCardName.Font, cardNameW, 24)
                    : 24;
                int cardBoxH = 34 + cardNameH + 8 + 36 + 10;
                int cardBoxY = topOfControlsY - btnGap - cardBoxH;

                pnlHeldCardBox.Bounds = new Rectangle(18, cardBoxY, sideInnerW, cardBoxH);
                if (btnToggleCardPrivacy != null)
                    btnToggleCardPrivacy.Location = new Point(sideInnerW - 94, 6);
                if (lblHeldCardTier != null)
                    lblHeldCardTier.Width = sideInnerW - 110;
                if (lblHeldCardName != null)
                {
                    lblHeldCardName.Location = new Point(12, 34);
                    lblHeldCardName.Size = new Size(cardNameW, cardNameH);
                }
                if (btnUseHeldCard != null)
                {
                    btnUseHeldCard.Location = new Point(12, 34 + cardNameH + 8);
                    btnUseHeldCard.Size = new Size(cardNameW, 36);
                }
                topOfControlsY = cardBoxY;
            }


            _lastTopOfControlsY = topOfControlsY;
            ReflowTurnBanner();

            this.ResumeLayout(true);
        }

        private static void SetRoundedRegion(Control ctrl, int radius) =>
            GameModalDialogs.SetRoundedRegion(ctrl, radius);
    }
}   