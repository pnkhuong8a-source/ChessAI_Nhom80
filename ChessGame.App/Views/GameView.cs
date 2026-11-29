using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace ChessGame.App.Views
{
    public partial class GameView : UserControl
    {
        private readonly string[,] _boardState = new string[8, 8];
        private readonly Button[,] _squares = new Button[8, 8];

        private bool _isWhiteTurn = true;
        private Point? _selectedCell;
        private readonly List<Point> _validTargets = new();
        private Point? _lastFrom;
        private Point? _lastTo;
        private Point? _aiHintFrom;
        private Point? _aiHintTo;
        private Point? _checkedKingPos;

        private bool _isMaxBoard = false;
        private int _whiteSeconds = 2 * 60 + 52;
        private int _blackSeconds = 8 * 60 + 45;
        private float _evalWhiteRatio = 0.56f;
        private readonly Timer _clockTimer;

        private readonly List<(int Turn, string WhiteMove, string BlackMove)> _pgnMoves = new();
        private int _moveCounter = 1;

        // UI Containers
        private Panel pnlTopRibbon = null!;
        private Panel pnlLeftArena = null!;
        private Panel pnlBoardFrame = null!;
        private Panel pnlEvalBar = null!;
        private Panel pnlBoardGrid = null!;
        private Panel pnlRightHub = null!;

        private Panel pnlOpponentCard = null!;
        private Panel pnlCenterPgn = null!;
        private Panel pnlPlayerCard = null!;

        private Label lblWhiteClock = null!;
        private Label lblBlackClock = null!;
        private Label lblTurnStatus = null!;
        private Label lblCaptured = null!;
        private FlowLayoutPanel flpPgnList = null!;
        private Button btnMaxBoard = null!;

        public GameView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;

            InitStandardBoard();
            BuildMatchUI();
            RenderBoard();

            _clockTimer = new Timer { Interval = 1000 };
            _clockTimer.Tick += ClockTimer_Tick;
            _clockTimer.Start();

            this.Disposed += (s, e) =>
            {
                _clockTimer.Stop();
                _clockTimer.Dispose();
            };

            this.Resize += (s, e) => LayoutMatchUI();
            LayoutMatchUI();
        }

        private void InitStandardBoard()
        {
            string[] blackBack = { "♜", "♞", "♝", "♛", "♚", "♝", "♞", "♜" };
            string[] whiteBack = { "♖", "♘", "♗", "♕", "♔", "♗", "♘", "♖" };

            for (int c = 0; c < 8; c++)
            {
                _boardState[0, c] = blackBack[c];
                _boardState[1, c] = "♟";
                for (int r = 2; r <= 5; r++) _boardState[r, c] = "";
                _boardState[6, c] = "♙";
                _boardState[7, c] = whiteBack[c];
            }
        }

        private static bool IsWhitePiece(string piece) => piece is "♔" or "♕" or "♖" or "♗" or "♘" or "♙";
        private static bool IsBlackPiece(string piece) => piece is "♚" or "♛" or "♜" or "♝" or "♞" or "♟";

        private void BuildMatchUI()
        {
            // 1. TOP ACTION & META RIBBON
            pnlTopRibbon = new Panel
            {
                Height = 48,
                Tag = "sidebar"
            };
            pnlTopRibbon.Paint += (s, e) => ApplyRoundedCorners(pnlTopRibbon, 22);
            this.Controls.Add(pnlTopRibbon);

            var lblMatchTitle = new Label
            {
                Text = "🏅  RANK  •  MÙA 12   |   ● Trực Tiếp",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(18, 13),
                AutoSize = true,
                Tag = "primary"
            };
            pnlTopRibbon.Controls.Add(lblMatchTitle);

            var btnCopyRoom = new Button
            {
                Text = "#482-910  📋",
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Size = new Size(112, 30),
                Location = new Point(290, 9),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnCopyRoom.Paint += (s, e) => ApplyRoundedCorners(btnCopyRoom, 14);
            btnCopyRoom.Click += (s, e) =>
            {
                Clipboard.SetText("482910");
                MessageBox.Show("Đã sao chép mã phòng #482-910!", "CHESS GO");
            };
            pnlTopRibbon.Controls.Add(btnCopyRoom);

            var lblRep = new Label
            {
                Name = "lblRep",
                Text = "🛡 Uy tín: 95",
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                AutoSize = true,
                Tag = "muted"
            };
            pnlTopRibbon.Controls.Add(lblRep);

            var btnLeave = new Button
            {
                Name = "btnLeave",
                Text = "↪ Thoát",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Size = new Size(96, 32),
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            btnLeave.Paint += (s, e) => ApplyRoundedCorners(btnLeave, 16);
            btnLeave.Click += (s, e) =>
            {
                if (MessageBox.Show("Rời trận đấu sẽ bị xử thua. Xác nhận thoát?", "CHESS GO",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    AudioManager.PlayGameOver();
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new LobbyView());
                }
            };
            pnlTopRibbon.Controls.Add(btnLeave);

            // 2. LEFT COLUMN: CHESSBOARD ARENA (65%)
            pnlLeftArena = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlLeftArena);

            pnlBoardFrame = new Panel
            {
                Tag = "card"
            };
            pnlBoardFrame.Paint += (s, e) => ApplyRoundedCorners(pnlBoardFrame, 24);
            pnlLeftArena.Controls.Add(pnlBoardFrame);

            var lblBoardStatus = new Label
            {
                Text = "● Phân tích bàn cờ thời gian thực",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(16, 10),
                AutoSize = true,
                Tag = "muted"
            };
            pnlBoardFrame.Controls.Add(lblBoardStatus);

            btnMaxBoard = new Button
            {
                Name = "btnMaxBoard",
                Text = "⛶ Cực đại",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(88, 26),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnMaxBoard.Paint += (s, e) => ApplyRoundedCorners(btnMaxBoard, 12);
            btnMaxBoard.Click += (s, e) =>
            {
                _isMaxBoard = !_isMaxBoard;
                btnMaxBoard.Text = _isMaxBoard ? "🗗 Thu gọn" : "⛶ Cực đại";
                LayoutMatchUI();
            };
            pnlBoardFrame.Controls.Add(btnMaxBoard);

            // Evaluation Bar dọc mép trái bàn cờ
            pnlEvalBar = new Panel
            {
                Width = 10,
                BackColor = Color.FromArgb(40, 40, 46)
            };
            pnlEvalBar.Paint += (s, e) =>
            {
                int whiteH = (int)(pnlEvalBar.Height * _evalWhiteRatio);
                int blackH = pnlEvalBar.Height - whiteH;
                using var blackBrush = new SolidBrush(Color.FromArgb(42, 44, 52));
                using var whiteBrush = new SolidBrush(ThemeManager.Primary);
                e.Graphics.FillRectangle(blackBrush, 0, 0, pnlEvalBar.Width, blackH);
                e.Graphics.FillRectangle(whiteBrush, 0, blackH, pnlEvalBar.Width, whiteH);
            };
            pnlBoardFrame.Controls.Add(pnlEvalBar);

            // Lưới 8x8 ô cờ
            pnlBoardGrid = new Panel
            {
                BackColor = Color.FromArgb(26, 23, 20)
            };
            pnlBoardFrame.Controls.Add(pnlBoardGrid);

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    int row = r;
                    int col = c;
                    var sqBtn = new Button
                    {
                        FlatStyle = FlatStyle.Flat,
                        Margin = Padding.Empty,
                        Padding = Padding.Empty,
                        Tag = new Point(col, row),
                        Cursor = Cursors.Hand
                    };
                    sqBtn.FlatAppearance.BorderSize = 0;
                    sqBtn.Paint += (s, e) => DrawSquareOverlay(sqBtn, row, col, e.Graphics);
                    sqBtn.Click += (s, e) => OnSquareClicked(row, col);

                    _squares[row, col] = sqBtn;
                    pnlBoardGrid.Controls.Add(sqBtn);
                }
            }

            // Thanh micro dưới đáy bàn cờ: Quân ăn được + Lượt đi
            lblCaptured = new Label
            {
                Text = "Ăn được: —",
                Font = new Font("Segoe UI Symbol", 9.5f, FontStyle.Bold),
                AutoSize = true,
                Tag = "muted"
            };
            pnlBoardFrame.Controls.Add(lblCaptured);

            lblTurnStatus = new Label
            {
                Name = "lblTurnStatus",
                Text = "● Lượt của bạn (Trắng)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlBoardFrame.Controls.Add(lblTurnStatus);

            // 3. RIGHT COLUMN: CONTROL HUB (35%)
            pnlRightHub = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlRightHub);

            BuildRightControlHub();
        }

        private void BuildRightControlHub()
        {
            // Card 1: Opponent Profile + Clock
            pnlOpponentCard = new Panel
            {
                Height = 76,
                Tag = "card"
            };
            pnlOpponentCard.Paint += (s, e) => ApplyRoundedCorners(pnlOpponentCard, 20);
            pnlRightHub.Controls.Add(pnlOpponentCard);

            var lblOppAvatar = new Label
            {
                Text = "🤖",
                Font = new Font("Segoe UI Emoji", 20f),
                Size = new Size(48, 48),
                Location = new Point(14, 14),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlOpponentCard.Controls.Add(lblOppAvatar);

            var lblOppName = new Label
            {
                Text = "Alexander 🇷🇺",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Location = new Point(68, 14),
                AutoSize = true
            };
            pnlOpponentCard.Controls.Add(lblOppName);

            var lblOppElo = new Label
            {
                Text = "1485 Elo  •  Quân Đen",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Location = new Point(68, 40),
                AutoSize = true,
                Tag = "muted"
            };
            pnlOpponentCard.Controls.Add(lblOppElo);

            lblBlackClock = new Label
            {
                Name = "lblBlackClock",
                Text = "08:45",
                Font = new Font("Consolas", 13.5f, FontStyle.Bold),
                Size = new Size(92, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "card-high"
            };
            lblBlackClock.Paint += (s, e) => ApplyRoundedCorners(lblBlackClock, 16);
            pnlOpponentCard.Controls.Add(lblBlackClock);

            // Card 2: Center PGN History + Tactical Buttons
            pnlCenterPgn = new Panel
            {
                Tag = "card"
            };
            pnlCenterPgn.Paint += (s, e) => ApplyRoundedCorners(pnlCenterPgn, 22);
            pnlRightHub.Controls.Add(pnlCenterPgn);

            var lblPgnHeader = new Label
            {
                Text = "📜  BIÊN BẢN VÁN ĐẤU",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(16, 14),
                AutoSize = true
            };
            pnlCenterPgn.Controls.Add(lblPgnHeader);

            var lblFideTag = new Label
            {
                Name = "lblFideTag",
                Text = "FIDE PGN",
                Font = new Font("Consolas", 8f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlCenterPgn.Controls.Add(lblFideTag);

            flpPgnList = new FlowLayoutPanel
            {
                Location = new Point(14, 44),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Tag = "sidebar"
            };
            flpPgnList.Paint += (s, e) => ApplyRoundedCorners(flpPgnList, 14);
            pnlCenterPgn.Controls.Add(flpPgnList);

            var btnAiHint = new Button
            {
                Name = "btnAiHint",
                Text = "💡  GỢI Ý AI",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Height = 40,
                Cursor = Cursors.Hand
            };
            btnAiHint.Paint += (s, e) => ApplyRoundedCorners(btnAiHint, 18);
            btnAiHint.Click += (s, e) => SuggestAiMove();
            pnlCenterPgn.Controls.Add(btnAiHint);

            var btnDraw = new Button
            {
                Name = "btnDraw",
                Text = "🤝 Xin Hòa",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 36,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnDraw.Paint += (s, e) => ApplyRoundedCorners(btnDraw, 16);
            btnDraw.Click += (s, e) =>
            {
                ShowMatchResult(MatchResultType.Draw, "Hai kỳ thủ đồng ý hòa cờ thế cân bằng");
            };
            pnlCenterPgn.Controls.Add(btnDraw);

            var btnResign = new Button
            {
                Name = "btnResign",
                Text = "🏳 Đầu Hàng",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 36,
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            btnResign.Paint += (s, e) => ApplyRoundedCorners(btnResign, 16);
            btnResign.Click += (s, e) =>
            {
                if (MessageBox.Show("Xác nhận đầu hàng ván đấu này (-12 Elo)?", "CHESS GO",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    ShowMatchResult(MatchResultType.Defeat, "Bạn đã chủ động đầu hàng ván đấu");
                }
            };
            pnlCenterPgn.Controls.Add(btnResign);

            // Card 3: Player Profile + Active Glow Clock
            pnlPlayerCard = new Panel
            {
                Height = 82,
                Tag = "card-high"
            };
            pnlPlayerCard.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlPlayerCard, 20);
                using var goldBrush = new SolidBrush(ThemeManager.Primary);
                e.Graphics.FillRectangle(goldBrush, 0, 0, 6, pnlPlayerCard.Height);
            };
            pnlRightHub.Controls.Add(pnlPlayerCard);

            var lblMyAvatar = new Label
            {
                Text = "♚",
                Font = new Font("Segoe UI Symbol", 22f, FontStyle.Bold),
                Size = new Size(48, 48),
                Location = new Point(16, 17),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlPlayerCard.Controls.Add(lblMyAvatar);

            var lblMyName = new Label
            {
                Text = "Grandmaster_VN 🇻🇳",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Location = new Point(70, 15),
                AutoSize = true,
                Tag = "primary"
            };
            pnlPlayerCard.Controls.Add(lblMyName);

            var lblMyElo = new Label
            {
                Text = "2410 Elo  •  Quân Trắng",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Location = new Point(70, 42),
                AutoSize = true,
                Tag = "muted"
            };
            pnlPlayerCard.Controls.Add(lblMyElo);

            lblWhiteClock = new Label
            {
                Name = "lblWhiteClock",
                Text = "02:52",
                Font = new Font("Consolas", 13.5f, FontStyle.Bold),
                Size = new Size(92, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlPlayerCard.Controls.Add(lblWhiteClock);
        }

        private void LayoutMatchUI()
        {
            if (pnlTopRibbon == null || pnlLeftArena == null || pnlRightHub == null) return;

            int marginX = 20;
            int contentW = Math.Max(960, this.ClientSize.Width - marginX * 2);

            pnlTopRibbon.Location = new Point(marginX, 10);
            pnlTopRibbon.Width = contentW;

            var btnLeave = pnlTopRibbon.Controls["btnLeave"];
            var lblRep = pnlTopRibbon.Controls["lblRep"];
            if (btnLeave != null) btnLeave.Location = new Point(contentW - btnLeave.Width - 14, 8);
            if (lblRep != null && btnLeave != null) lblRep.Location = new Point(btnLeave.Left - lblRep.Width - 16, 15);

            int bodyTop = pnlTopRibbon.Bottom + 12;
            int bodyH = Math.Max(520, this.ClientSize.Height - bodyTop - 16);
            int gap = 18;

            pnlRightHub.Visible = !_isMaxBoard;
            int leftW = _isMaxBoard ? contentW : (int)(contentW * 0.63);
            int rightW = contentW - leftW - gap;

            // Cột trái: Bàn cờ
            pnlLeftArena.Location = new Point(marginX, bodyTop);
            pnlLeftArena.Size = new Size(leftW, bodyH);

            int maxBoardSide = Math.Min(leftW - 44, bodyH - 76);
            int sqSize = Math.Max(46, maxBoardSide / 8);
            int gridSide = sqSize * 8;

            int frameW = gridSide + 38;
            int frameH = gridSide + 72;
            pnlBoardFrame.Size = new Size(frameW, frameH);
            pnlBoardFrame.Location = new Point((leftW - frameW) / 2, Math.Max(0, (bodyH - frameH) / 2));

            btnMaxBoard.Location = new Point(frameW - btnMaxBoard.Width - 14, 7);

            pnlEvalBar.Location = new Point(12, 38);
            pnlEvalBar.Height = gridSide;

            pnlBoardGrid.Location = new Point(26, 38);
            pnlBoardGrid.Size = new Size(gridSide, gridSide);

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    _squares[r, c].Location = new Point(c * sqSize, r * sqSize);
                    _squares[r, c].Size = new Size(sqSize, sqSize);
                    _squares[r, c].Font = new Font("Segoe UI Symbol", sqSize * 0.52f, FontStyle.Bold);
                }
            }

            lblCaptured.Location = new Point(14, pnlBoardGrid.Bottom + 8);
            lblTurnStatus.Location = new Point(frameW - lblTurnStatus.Width - 16, pnlBoardGrid.Bottom + 9);

            // Cột phải: Control Hub
            if (!_isMaxBoard)
            {
                pnlRightHub.Location = new Point(marginX + leftW + gap, bodyTop);
                pnlRightHub.Size = new Size(rightW, bodyH);

                pnlOpponentCard.Location = new Point(0, 0);
                pnlOpponentCard.Width = rightW;
                lblBlackClock.Location = new Point(rightW - lblBlackClock.Width - 14, 20);

                pnlPlayerCard.Location = new Point(0, bodyH - pnlPlayerCard.Height);
                pnlPlayerCard.Width = rightW;
                lblWhiteClock.Location = new Point(rightW - lblWhiteClock.Width - 14, 23);

                int centerTop = pnlOpponentCard.Bottom + 12;
                int centerH = Math.Max(260, pnlPlayerCard.Top - centerTop - 12);
                pnlCenterPgn.Location = new Point(0, centerTop);
                pnlCenterPgn.Size = new Size(rightW, centerH);

                var lblFide = pnlCenterPgn.Controls["lblFideTag"];
                if (lblFide != null) lblFide.Location = new Point(rightW - lblFide.Width - 16, 16);

                var btnAiHint = pnlCenterPgn.Controls["btnAiHint"];
                var btnDraw = pnlCenterPgn.Controls["btnDraw"];
                var btnResign = pnlCenterPgn.Controls["btnResign"];

                int splitW = (rightW - 36) / 2;
                if (btnDraw != null && btnResign != null)
                {
                    btnDraw.Location = new Point(14, centerH - 48);
                    btnDraw.Width = splitW;
                    btnResign.Location = new Point(btnDraw.Right + 8, centerH - 48);
                    btnResign.Width = splitW;
                }
                if (btnAiHint != null)
                {
                    btnAiHint.Location = new Point(14, centerH - 96);
                    btnAiHint.Width = rightW - 28;
                }

                flpPgnList.Size = new Size(rightW - 28, Math.Max(110, centerH - 150));
            }
        }

        private void OnSquareClicked(int row, int col)
        {
            string piece = _boardState[row, col];

            if (_selectedCell != null && _validTargets.Exists(p => p.Y == row && p.X == col))
            {
                ExecuteMove(_selectedCell.Value, new Point(col, row));
                return;
            }

            bool isFriendly = (_isWhiteTurn && IsWhitePiece(piece)) || (!_isWhiteTurn && IsBlackPiece(piece));
            if (isFriendly)
            {
                _selectedCell = new Point(col, row);
                ComputePseudoLegalTargets(row, col, piece);
            }
            else
            {
                _selectedCell = null;
                _validTargets.Clear();
            }

            RenderBoard();
        }

        private void ComputePseudoLegalTargets(int r, int c, string piece)
        {
            _validTargets.Clear();
            int dir = _isWhiteTurn ? -1 : 1;

            if (piece is "♙" or "♟")
            {
                int nr = r + dir;
                if (nr is >= 0 and < 8 && string.IsNullOrEmpty(_boardState[nr, c]))
                {
                    _validTargets.Add(new Point(c, nr));
                    int startRow = _isWhiteTurn ? 6 : 1;
                    int nr2 = r + dir * 2;
                    if (r == startRow && string.IsNullOrEmpty(_boardState[nr2, c]))
                        _validTargets.Add(new Point(c, nr2));
                }
                foreach (int dc in new[] { -1, 1 })
                {
                    int nc = c + dc;
                    if (nr is >= 0 and < 8 && nc is >= 0 and < 8 && IsEnemy(_boardState[nr, nc]))
                        _validTargets.Add(new Point(nc, nr));
                }
            }
            else if (piece is "♘" or "♞")
            {
                int[,] jumps = { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
                for (int i = 0; i < 8; i++)
                {
                    int nr = r + jumps[i, 0], nc = c + jumps[i, 1];
                    if (nr is >= 0 and < 8 && nc is >= 0 and < 8 && !IsFriendly(_boardState[nr, nc]))
                        _validTargets.Add(new Point(nc, nr));
                }
            }
            else if (piece is "♔" or "♚")
            {
                for (int dr = -1; dr <= 1; dr++)
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;
                        int nr = r + dr, nc = c + dc;
                        if (nr is >= 0 and < 8 && nc is >= 0 and < 8 && !IsFriendly(_boardState[nr, nc]))
                            _validTargets.Add(new Point(nc, nr));
                    }
            }
            else
            {
                int[][] dirs = piece switch
                {
                    "♖" or "♜" => new[] { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 } },
                    "♗" or "♝" => new[] { new[] { -1, -1 }, new[] { -1, 1 }, new[] { 1, -1 }, new[] { 1, 1 } },
                    _ => new[] { new[] { -1, 0 }, new[] { 1, 0 }, new[] { 0, -1 }, new[] { 0, 1 }, new[] { -1, -1 }, new[] { -1, 1 }, new[] { 1, -1 }, new[] { 1, 1 } }
                };
                foreach (var d in dirs)
                {
                    int nr = r + d[0], nc = c + d[1];
                    while (nr is >= 0 and < 8 && nc is >= 0 and < 8)
                    {
                        if (string.IsNullOrEmpty(_boardState[nr, nc]))
                            _validTargets.Add(new Point(nc, nr));
                        else
                        {
                            if (IsEnemy(_boardState[nr, nc])) _validTargets.Add(new Point(nc, nr));
                            break;
                        }
                        nr += d[0];
                        nc += d[1];
                    }
                }
            }
        }

        private bool IsFriendly(string p) => !string.IsNullOrEmpty(p) && (_isWhiteTurn ? IsWhitePiece(p) : IsBlackPiece(p));
        private bool IsEnemy(string p) => !string.IsNullOrEmpty(p) && (_isWhiteTurn ? IsBlackPiece(p) : IsWhitePiece(p));

        private void ExecuteMove(Point from, Point to)
        {
            string moving = _boardState[from.Y, from.X];
            string captured = _boardState[to.Y, to.X];
            if (string.IsNullOrEmpty(moving)) return;

            _boardState[to.Y, to.X] = moving;
            _boardState[from.Y, from.X] = "";

            _lastFrom = from;
            _lastTo = to;
            _aiHintFrom = null;
            _aiHintTo = null;
            _selectedCell = null;
            _validTargets.Clear();

            bool enemyIsWhite = !_isWhiteTurn;
            Point? enemyKingPos = FindKingPosition(enemyIsWhite);
            bool isCheck = enemyKingPos != null && IsKingInCheck(enemyIsWhite);
            _checkedKingPos = isCheck ? enemyKingPos : null;

            string notation = BuildAlgebraicNotation(moving, to, !string.IsNullOrEmpty(captured)) + (isCheck ? "+" : "");
            AppendPgnNotation(notation);

            if (isCheck)
            {
                AudioManager.PlayCheck();
            }
            else if (!string.IsNullOrEmpty(captured))
            {
                AudioManager.PlayCapture();
            }
            else
            {
                AudioManager.PlayMove();
            }

            if (!string.IsNullOrEmpty(captured))
            {
                lblCaptured.Text = lblCaptured.Text == "Ăn được: —"
                    ? $"Ăn được: {captured}"
                    : $"{lblCaptured.Text}{captured}";
            }

            _isWhiteTurn = !_isWhiteTurn;
            lblTurnStatus.Text = _isWhiteTurn
                ? (isCheck ? "⚠ CHIẾU TƯỚNG! Lượt Trắng" : "● Lượt của bạn (Trắng)")
                : (isCheck ? "⚠ CHIẾU TƯỚNG! Lượt Đen" : "● Lượt đối thủ (Đen)");

            _evalWhiteRatio = Math.Clamp(_evalWhiteRatio + (!_isWhiteTurn ? 0.03f : -0.02f), 0.15f, 0.85f);
            pnlEvalBar.Invalidate();

            RenderBoard();
        }

        private Point? FindKingPosition(bool whiteKing)
        {
            string targetKing = whiteKing ? "♔" : "♚";
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if (_boardState[r, c] == targetKing)
                        return new Point(c, r);
            return null;
        }

        private bool IsKingInCheck(bool whiteKing)
        {
            var kingPos = FindKingPosition(whiteKing);
            if (kingPos == null) return false;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    string p = _boardState[r, c];
                    if (string.IsNullOrEmpty(p)) continue;
                    bool attackerIsWhite = IsWhitePiece(p);
                    if (attackerIsWhite == whiteKing) continue;

                    if (CanPieceAttackSquare(r, c, p, attackerIsWhite, kingPos.Value.Y, kingPos.Value.X))
                        return true;
                }
            }
            return false;
        }

        private bool CanPieceAttackSquare(int r, int c, string piece, bool isWhite, int targetR, int targetC)
        {
            int dr = targetR - r;
            int dc = targetC - c;

            if (piece is "♙" or "♟")
            {
                int dir = isWhite ? -1 : 1;
                return dr == dir && Math.Abs(dc) == 1;
            }
            if (piece is "♘" or "♞")
            {
                return (Math.Abs(dr) == 2 && Math.Abs(dc) == 1) || (Math.Abs(dr) == 1 && Math.Abs(dc) == 2);
            }
            if (piece is "♔" or "♚")
            {
                return Math.Abs(dr) <= 1 && Math.Abs(dc) <= 1;
            }

            bool isStraight = dr == 0 || dc == 0;
            bool isDiag = Math.Abs(dr) == Math.Abs(dc);

            if (piece is "♖" or "♜" && !isStraight) return false;
            if (piece is "♗" or "♝" && !isDiag) return false;
            if (piece is "♕" or "♛" && !isStraight && !isDiag) return false;

            int stepR = Math.Sign(dr);
            int stepC = Math.Sign(dc);
            int curR = r + stepR;
            int curC = c + stepC;

            while (curR != targetR || curC != targetC)
            {
                if (!string.IsNullOrEmpty(_boardState[curR, curC]))
                    return false;
                curR += stepR;
                curC += stepC;
            }
            return true;
        }

        private void SuggestAiMove()
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    string p = _boardState[r, c];
                    if (IsFriendly(p))
                    {
                        ComputePseudoLegalTargets(r, c, p);
                        if (_validTargets.Count > 0)
                        {
                            _aiHintFrom = new Point(c, r);
                            _aiHintTo = _validTargets[0];
                            _validTargets.Clear();
                            RenderBoard();
                            return;
                        }
                    }
                }
            }
        }

        private void RenderBoard()
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var btn = _squares[r, c];
                    bool isLight = (r + c) % 2 == 0;
                    Color baseColor = isLight ? ThemeManager.BoardLight : ThemeManager.BoardDark;

                    if (_checkedKingPos?.Y == r && _checkedKingPos?.X == c)
                    {
                        baseColor = Color.FromArgb(220, 68, 68);
                    }
                    else if ((_selectedCell?.Y == r && _selectedCell?.X == c) ||
                             (_lastFrom?.Y == r && _lastFrom?.X == c) ||
                             (_lastTo?.Y == r && _lastTo?.X == c))
                    {
                        baseColor = ControlPaint.Light(ThemeManager.Primary, 0.35f);
                    }

                    btn.BackColor = baseColor;
                    string piece = _boardState[r, c];
                    btn.Text = piece;
                    btn.ForeColor = IsWhitePiece(piece)
                        ? Color.FromArgb(255, 250, 235)
                        : Color.FromArgb(28, 25, 23);
                    btn.Invalidate();
                }
            }
        }

        private void DrawSquareOverlay(Button btn, int row, int col, Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var coordFont = new Font("Consolas", 7.5f, FontStyle.Bold);
            Color coordColor = (row + col) % 2 == 0 ? ThemeManager.BoardDark : ThemeManager.BoardLight;
            using var coordBrush = new SolidBrush(coordColor);

            if (col == 0)
                g.DrawString((8 - row).ToString(), coordFont, coordBrush, 3, 2);
            if (row == 7)
                g.DrawString(((char)('a' + col)).ToString(), coordFont, coordBrush, btn.Width - 13, btn.Height - 15);

            if (_validTargets.Exists(p => p.Y == row && p.X == col))
            {
                int dot = btn.Width / 4;
                using var dotBrush = new SolidBrush(Color.FromArgb(145, 70, 70, 70));
                g.FillEllipse(dotBrush, (btn.Width - dot) / 2, (btn.Height - dot) / 2, dot, dot);
            }

            if ((_aiHintFrom?.Y == row && _aiHintFrom?.X == col) ||
                (_aiHintTo?.Y == row && _aiHintTo?.X == col))
            {
                int ring = btn.Width / 3;
                using var aiBrush = new SolidBrush(Color.FromArgb(210, ThemeManager.Primary));
                g.FillEllipse(aiBrush, (btn.Width - ring) / 2, (btn.Height - ring) / 2, ring, ring);
            }
        }

        private void AppendPgnNotation(string moveText)
        {
            if (_isWhiteTurn)
            {
                _pgnMoves.Add((_moveCounter, moveText, "..."));
            }
            else if (_pgnMoves.Count > 0)
            {
                var last = _pgnMoves[^1];
                _pgnMoves[^1] = (last.Turn, last.WhiteMove, moveText);
                _moveCounter++;
            }

            flpPgnList.Controls.Clear();
            foreach (var item in _pgnMoves)
            {
                var row = new Label
                {
                    Text = $"{item.Turn,2}.   {item.WhiteMove,-8}   {item.BlackMove,-8}",
                    Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                    Size = new Size(flpPgnList.Width - 22, 24),
                    ForeColor = ThemeManager.TextPrimary
                };
                flpPgnList.Controls.Add(row);
            }
            if (flpPgnList.Controls.Count > 0)
                flpPgnList.ScrollControlIntoView(flpPgnList.Controls[^1]);
        }

        private static string BuildAlgebraicNotation(string piece, Point to, bool isCapture)
        {
            string prefix = piece switch
            {
                "♘" or "♞" => "N",
                "♗" or "♝" => "B",
                "♖" or "♜" => "R",
                "♕" or "♛" => "Q",
                "♔" or "♚" => "K",
                _ => ""
            };
            char file = (char)('a' + to.X);
            int rank = 8 - to.Y;
            return $"{prefix}{(isCapture ? "x" : "")}{file}{rank}";
        }

        private void ClockTimer_Tick(object? sender, EventArgs e)
        {
            if (_isWhiteTurn)
            {
                if (_whiteSeconds > 0)
                {
                    _whiteSeconds--;
                    lblWhiteClock.Text = $"{_whiteSeconds / 60:00}:{_whiteSeconds % 60:00}";
                }
                if (_whiteSeconds == 0)
                {
                    ShowMatchResult(MatchResultType.Defeat, "Hết thời gian suy nghĩ (Quân Trắng rụng kim)");
                }
            }
            else
            {
                if (_blackSeconds > 0)
                {
                    _blackSeconds--;
                    lblBlackClock.Text = $"{_blackSeconds / 60:00}:{_blackSeconds % 60:00}";
                }
                if (_blackSeconds == 0)
                {
                    ShowMatchResult(MatchResultType.Victory, "Đối thủ hết thời gian suy nghĩ (Quân Đen rụng kim)");
                }
            }
        }


        public void RefreshBoardTheme()
        {
            RenderBoard();
            pnlEvalBar?.Invalidate();
        }

        private void ShowMatchResult(MatchResultType outcome, string reason)
        {
            _clockTimer.Stop();
            AudioManager.PlayGameOver();

            var summary = MatchResultSummary.CreateSample(outcome, reason);
            using var resultForm = new GameResultForm(summary);
            resultForm.ShowDialog(this);

            if (this.FindForm() is Form1 mainForm)
            {
                switch (resultForm.SelectedAction)
                {
                    case PostMatchAction.Rematch:
                        mainForm.NavigateTo(new GameView());
                        break;
                    case PostMatchAction.AnalyzeMatch:
                        MessageBox.Show("Đang mở chế độ phân tích biên bản Stockfish 16 trên bàn cờ hiện tại!", "CHESS GO");
                        break;
                    default:
                        mainForm.NavigateTo(new LobbyView());
                        break;
                }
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
    }
}