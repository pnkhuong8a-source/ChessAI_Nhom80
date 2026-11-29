using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ChessGame.Core.AI;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.App.Views
{
    public partial class GameView : UserControl
    {
        private readonly BoardState _board = new BoardState();
        private readonly AISolver _aiSolver = new AISolver();
        private readonly Button[,] _cells = new Button[8, 8];
        private readonly Dictionary<string, Image> _pieceImages = new();

        private readonly MatchOpponentProfile _opponent;
        private readonly PieceColor _playerColor;
        private readonly PieceColor _opponentColor;
        private readonly string _timeControl;
        private readonly string _roomHeaderTitle;
        private readonly bool _returnToCasualRoom;
        private readonly bool _isUnlimitedTime;

        private Position? _selectedPos = null;
        private List<MoveCommand> _currentValidMoves = new();
        private MoveCommand? _hintMove = null;
        private MoveCommand? _lastMove = null;
        private Position? _checkedKingPos = null;
        private GameStatus _gameStatus = GameStatus.Playing;
        private bool _isAiThinking = false;
        private bool _isBoardFlipped = false;
        private bool _openingStarted = false;

        // Thống kê quân đã ăn & lịch sử nước đi
        private readonly List<PieceType> _capturedByPlayer = new();
        private readonly List<PieceType> _capturedByOpponent = new();
        private readonly List<string> _moveNotations = new();
        private int _turnCounter = 0;

        // Đồng hồ ván đấu
        private System.Windows.Forms.Timer? _clockTimer;
        private int _playerSeconds = 600;
        private int _opponentSeconds = 600;
        private int _incrementSeconds = 0;

        // Thành phần giao diện
        private Panel pnlTopBar = null!;
        private Button btnTopLeave = null!;
        private Label lblMatchTitle = null!;
        private Label lblMatchBadge = null!;

        private Panel pnlArena = null!;
        private Panel pnlOpponentCard = null!;
        private Label lblOpponentName = null!;
        private Label lblOpponentCaptured = null!;
        private Label lblOpponentClock = null!;

        private Panel pnlBoardFrame = null!;
        private Panel pnlBoardGrid = null!;

        private Panel pnlPlayerCard = null!;
        private Label lblPlayerName = null!;
        private Label lblPlayerCaptured = null!;
        private Label lblPlayerClock = null!;

        private Panel pnlSideCard = null!;
        private Panel pnlTurnBanner = null!;
        private Label lblTurnStatus = null!;
        private Label lblTurnSub = null!;
        private Panel pnlHistoryBox = null!;
        private ListBox lstMoveHistory = null!;

        private Button btnHint = null!;
        private Button btnFlipBoard = null!;
        private Button btnSound = null!;
        private Button btnResign = null!;
        private Button btnBackLobby = null!;

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;

        public GameView()
            : this(
                new MatchOpponentProfile
                {
                    DisplayName = "Hoàng Nam",
                    Handle = "@namhoang99",
                    Elo = 1180,
                    AvatarSymbol = "♜",
                    AvatarAccent = Color.FromArgb(62, 108, 84)
                },
                CasualRoomView.ResolvePlayerColor("Ngẫu nhiên"),
                "10+0",
                "ĐẤU THƯỜNG • TIÊU CHUẨN",
                returnToCasualRoom: true)
        {
        }

        public GameView(
            MatchOpponentProfile opponent,
            PieceColor playerColor,
            string timeControl,
            string roomHeaderTitle,
            bool returnToCasualRoom = true)
        {
            _opponent = opponent;
            _playerColor = playerColor;
            _opponentColor = playerColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            _isBoardFlipped = (_playerColor == PieceColor.Black);

            _timeControl = string.IsNullOrWhiteSpace(timeControl) ? "10+0" : timeControl;
            _roomHeaderTitle = string.IsNullOrWhiteSpace(roomHeaderTitle) ? "ĐẤU THƯỜNG • TIÊU CHUẨN" : roomHeaderTitle;
            _returnToCasualRoom = returnToCasualRoom;
            _isUnlimitedTime = string.Equals(_timeControl, "Tự do", StringComparison.OrdinalIgnoreCase);

            ParseTimeControl(_timeControl, out _playerSeconds, out _incrementSeconds);
            _opponentSeconds = _playerSeconds;

            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = LoginView.LoadBackgroundImage();

            LoadPieceImages();
            SetupInitialBoard();
            BuildMatchUI();
            StartMatchClock();
            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();

            this.Disposed += (s, e) =>
            {
                _clockTimer?.Stop();
                _clockTimer?.Dispose();
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
                foreach (var img in _pieceImages.Values)
                {
                    img.Dispose();
                }
                _pieceImages.Clear();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutMatchUI();
                    this.Invalidate();
                }
            };
        }

        private static void ParseTimeControl(string tc, out int baseSeconds, out int incSeconds)
        {
            baseSeconds = 600;
            incSeconds = 0;

            if (string.Equals(tc, "Tự do", StringComparison.OrdinalIgnoreCase))
            {
                baseSeconds = 0;
                incSeconds = 0;
                return;
            }

            var parts = tc.Split('+');
            if (parts.Length >= 1 && int.TryParse(parts[0], out int mins) && mins > 0)
            {
                baseSeconds = mins * 60;
            }
            if (parts.Length >= 2 && int.TryParse(parts[1], out int inc) && inc >= 0)
            {
                incSeconds = inc;
            }
        }

        protected override async void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (lblMatchBadge != null && !lblMatchBadge.IsDisposed)
            {
                lblMatchBadge.Text = $"✦ Uy tín: {CasualRoomView.GetEffectiveReputation()}/100   •   ● {_timeControl}";
            }
            LayoutMatchUI();

            // Nếu người chơi cầm quân Đen, đối thủ cầm quân Trắng sẽ khai cuộc trước
            if (!_openingStarted && _playerColor == PieceColor.Black && _board.CurrentTurn == PieceColor.White)
            {
                _openingStarted = true;
                await ChoDoiThuDi(isOpeningFirstMove: true);
            }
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

        public void RefreshBoardTheme() => CapNhatGiaoDienBanCo();

        private void LoadPieceImages()
        {
            string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Pieces");
            string[] names = {
                "w_king", "w_queen", "w_rook", "w_bishop", "w_knight", "w_pawn",
                "b_king", "b_queen", "b_rook", "b_bishop", "b_knight", "b_pawn"
            };

            foreach (var name in names)
            {
                string path = Path.Combine(folder, $"{name}.png");
                if (File.Exists(path))
                    _pieceImages[name] = Image.FromFile(path);
            }
        }

        private void SetupInitialBoard()
        {
            _board.SetPieceAt(new Position(0, 0), new Rook(PieceColor.Black, new Position(0, 0)));
            _board.SetPieceAt(new Position(0, 1), new Knight(PieceColor.Black, new Position(0, 1)));
            _board.SetPieceAt(new Position(0, 2), new Bishop(PieceColor.Black, new Position(0, 2)));
            _board.SetPieceAt(new Position(0, 3), new Queen(PieceColor.Black, new Position(0, 3)));
            _board.SetPieceAt(new Position(0, 4), new King(PieceColor.Black, new Position(0, 4)));
            _board.SetPieceAt(new Position(0, 5), new Bishop(PieceColor.Black, new Position(0, 5)));
            _board.SetPieceAt(new Position(0, 6), new Knight(PieceColor.Black, new Position(0, 6)));
            _board.SetPieceAt(new Position(0, 7), new Rook(PieceColor.Black, new Position(0, 7)));
            for (int c = 0; c < 8; c++)
                _board.SetPieceAt(new Position(1, c), new Pawn(PieceColor.Black, new Position(1, c)));

            for (int r = 2; r <= 5; r++)
                for (int c = 0; c < 8; c++)
                    _board.SetPieceAt(new Position(r, c), null!);

            for (int c = 0; c < 8; c++)
                _board.SetPieceAt(new Position(6, c), new Pawn(PieceColor.White, new Position(6, c)));
            _board.SetPieceAt(new Position(7, 0), new Rook(PieceColor.White, new Position(7, 0)));
            _board.SetPieceAt(new Position(7, 1), new Knight(PieceColor.White, new Position(7, 1)));
            _board.SetPieceAt(new Position(7, 2), new Bishop(PieceColor.White, new Position(7, 2)));
            _board.SetPieceAt(new Position(7, 3), new Queen(PieceColor.White, new Position(7, 3)));
            _board.SetPieceAt(new Position(7, 4), new King(PieceColor.White, new Position(7, 4)));
            _board.SetPieceAt(new Position(7, 5), new Bishop(PieceColor.White, new Position(7, 5)));
            _board.SetPieceAt(new Position(7, 6), new Knight(PieceColor.White, new Position(7, 6)));
            _board.SetPieceAt(new Position(7, 7), new Rook(PieceColor.White, new Position(7, 7)));
        }

        private string GetSideVietnamese(PieceColor color) =>
            color == PieceColor.White ? "Quân Trắng" : "Quân Đen";

        private void BuildMatchUI()
        {
            this.SuspendLayout();

            // 1. THANH TIÊU ĐỀ TRÊN CÙNG
            pnlTopBar = new Panel
            {
                Height = 38,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnTopLeave = new Button
            {
                Text = "← RỜI TRẬN",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(0, 2),
                Size = new Size(128, 34),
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
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Size = new Size(480, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblMatchTitle);

            int rep = CasualRoomView.GetEffectiveReputation();
            lblMatchBadge = new Label
            {
                Text = $"✦ Uy tín: {rep}/100   •   ● {_timeControl}",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Size = new Size(340, 34),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTopBar.Controls.Add(lblMatchBadge);

            // 2. KHUNG CHÍNH CHỨA BÀN CỜ & BẢNG ĐIỀU KHIỂN
            pnlArena = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlArena);

            // 2a. Thẻ thông tin đối thủ
            pnlOpponentCard = CreatePlayerStrip(
                avatarSymbol: _opponent.AvatarSymbol,
                avatarAccent: _opponent.AvatarAccent,
                defaultName: $"{_opponent.DisplayName} ({GetSideVietnamese(_opponentColor)})",
                subInfo: $"{_opponent.Handle} • {_opponent.Elo} Elo",
                isPlayerSelf: false,
                out lblOpponentName,
                out lblOpponentCaptured,
                out lblOpponentClock
            );
            pnlArena.Controls.Add(pnlOpponentCard);

            // 2b. Khung viền bàn cờ & lưới 64 ô
            pnlBoardFrame = new Panel
            {
                Tag = "card-high"
            };
            SetRoundedRegion(pnlBoardFrame, 16);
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
                    var btn = new Button
                    {
                        FlatStyle = FlatStyle.Flat,
                        BackgroundImageLayout = ImageLayout.Zoom,
                        Margin = new Padding(0),
                        Padding = new Padding(0),
                        TabStop = false,
                        Cursor = Cursors.Hand,
                        Tag = new Position(r, c)
                    };
                    btn.FlatAppearance.BorderSize = 0;
                    btn.Click += OnCellClick;
                    btn.Paint += (s, e) => PaintCellOverlays(btn, logicalR, logicalC, e.Graphics);

                    _cells[r, c] = btn;
                    pnlBoardGrid.Controls.Add(btn);
                }
            }

            // 2c. Thẻ thông tin người chơi
            var currentUser = LoginView.CurrentAccount;
            string mySideText = GetSideVietnamese(_playerColor);
            string myName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? $"{currentUser.FullName} ({mySideText})"
                : (currentUser != null ? $"{currentUser.Username} ({mySideText})" : $"Bạn ({mySideText})");
            int myElo = currentUser?.Elo ?? 1000;
            string myHandle = currentUser != null ? $"@{currentUser.Username} • {myElo} Elo" : $"{myElo} Elo";

            pnlPlayerCard = CreatePlayerStrip(
                avatarSymbol: "♟",
                avatarAccent: ThemeManager.Primary,
                defaultName: myName,
                subInfo: myHandle,
                isPlayerSelf: true,
                out lblPlayerName,
                out lblPlayerCaptured,
                out lblPlayerClock
            );
            pnlArena.Controls.Add(pnlPlayerCard);

            // 3. CỘT PHẢI: BẢNG TRẠNG THÁI, BIÊN BẢN NƯỚC ĐI & NÚT THAO TÁC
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
                Height = 72,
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
                Text = $"●  LƯỢT CỦA BẠN ({GetSideVietnamese(_playerColor).ToUpper()})",
                Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                Location = new Point(14, 10),
                Size = new Size(340, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTurnBanner.Controls.Add(lblTurnStatus);

            lblTurnSub = new Label
            {
                Text = $"Chọn quân cờ {GetSideVietnamese(_playerColor)} để bắt đầu nước đi",
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(14, 38),
                Size = new Size(340, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTurnBanner.Controls.Add(lblTurnSub);

            var lblHistoryTitle = new Label
            {
                Text = "BIÊN BẢN NƯỚC ĐI",
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Location = new Point(20, 102),
                Size = new Size(340, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlSideCard.Controls.Add(lblHistoryTitle);

            pnlHistoryBox = new Panel
            {
                Location = new Point(18, 128),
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
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                BackColor = Color.FromArgb(247, 242, 231),
                ForeColor = Color.FromArgb(58, 48, 36),
                IntegralHeight = false,
                SelectionMode = SelectionMode.None
            };
            pnlHistoryBox.Controls.Add(lstMoveHistory);

            btnHint = new Button
            {
                Text = "✦ Gợi ý nước đi AI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Height = 40,
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnHint, 12);
            btnHint.Click += BtnHint_Click;
            pnlSideCard.Controls.Add(btnHint);

            btnFlipBoard = new Button
            {
                Text = "⇅ Xoay bàn cờ",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 38,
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
                Text = AudioManager.IsMuted ? "✕ Âm thanh: TẮT" : "♪ Âm thanh: BẬT",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 38,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnSound, 12);
            btnSound.Click += (s, e) =>
            {
                AudioManager.IsMuted = !AudioManager.IsMuted;
                btnSound.Text = AudioManager.IsMuted ? "✕ Âm thanh: TẮT" : "♪ Âm thanh: BẬT";
            };
            pnlSideCard.Controls.Add(btnSound);

            btnResign = new Button
            {
                Text = "⚑ Đầu hàng",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Height = 38,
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
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Height = 42,
                UseCompatibleTextRendering = true,
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBackLobby, 12);
            btnBackLobby.Click += (s, e) => ConfirmAndLeaveMatch();
            pnlSideCard.Controls.Add(btnBackLobby);

            this.ResumeLayout(false);
        }

        private Panel CreatePlayerStrip(
            string avatarSymbol,
            Color avatarAccent,
            string defaultName,
            string subInfo,
            bool isPlayerSelf,
            out Label lblNameOut,
            out Label lblCapturedOut,
            out Label lblClockOut)
        {
            var strip = new Panel
            {
                Height = 54,
                Tag = "card-high"
            };
            SetRoundedRegion(strip, 14);
            strip.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool isTurnActive = (_gameStatus is GameStatus.Playing or GameStatus.Check) &&
                                    ((isPlayerSelf && _board.CurrentTurn == _playerColor) ||
                                     (!isPlayerSelf && _board.CurrentTurn == _opponentColor));
                Color borderColor = isTurnActive
                    ? ThemeManager.Primary
                    : Color.FromArgb(65, ThemeManager.Primary);
                float width = isTurnActive ? 2.2f : 1.2f;
                using var pen = new Pen(borderColor, width);
                e.Graphics.DrawRectangle(pen, 1, 1, strip.Width - 3, strip.Height - 3);
            };

            var pnlAvatar = new Panel
            {
                Size = new Size(40, 40),
                Location = new Point(12, 7),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlAvatar, 20);
            pnlAvatar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var bg = new SolidBrush(Color.FromArgb(30, avatarAccent));
                using var pen = new Pen(Color.FromArgb(145, avatarAccent), 1.6f);
                e.Graphics.FillEllipse(bg, 1, 1, 37, 37);
                e.Graphics.DrawEllipse(pen, 1, 1, 37, 37);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(avatarAccent);
                using var font = new Font("Segoe UI Symbol", 18f, FontStyle.Bold);
                e.Graphics.DrawString(avatarSymbol, font, brush, new RectangleF(0, 1, 40, 40), sf);
            };
            strip.Controls.Add(pnlAvatar);

            lblNameOut = new Label
            {
                Text = defaultName,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Location = new Point(62, 5),
                Size = new Size(340, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            strip.Controls.Add(lblNameOut);

            lblCapturedOut = new Label
            {
                Text = subInfo,
                Font = new Font("Segoe UI", 8.6f),
                Location = new Point(62, 27),
                Size = new Size(360, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            strip.Controls.Add(lblCapturedOut);

            string initialClockText = _isUnlimitedTime ? "∞" : FormatClock(_playerSeconds);
            var clockLabel = new Label
            {
                Text = initialClockText,
                Font = new Font("Consolas", 14f, FontStyle.Bold),
                Size = new Size(98, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = isPlayerSelf ? "primary" : "muted"
            };
            SetRoundedRegion(clockLabel, 10);
            clockLabel.Paint += (s, e) =>
            {
                bool isTurnActive = (_gameStatus is GameStatus.Playing or GameStatus.Check) &&
                                    ((isPlayerSelf && _board.CurrentTurn == _playerColor) ||
                                     (!isPlayerSelf && _board.CurrentTurn == _opponentColor));
                using var pen = new Pen(isTurnActive ? ThemeManager.Primary : Color.FromArgb(55, ThemeManager.Primary), isTurnActive ? 2f : 1f);
                e.Graphics.DrawRectangle(pen, 1, 1, clockLabel.Width - 3, clockLabel.Height - 3);
            };
            strip.Controls.Add(clockLabel);
            lblClockOut = clockLabel;

            return strip;
        }

        private void StartMatchClock()
        {
            if (_isUnlimitedTime) return;

            _clockTimer?.Stop();
            _clockTimer ??= new System.Windows.Forms.Timer { Interval = 1000 };
            _clockTimer.Tick -= OnMatchClockTick;
            _clockTimer.Tick += OnMatchClockTick;
            _clockTimer.Start();
        }

        private void OnMatchClockTick(object? sender, EventArgs e)
        {
            if (_isUnlimitedTime || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
            {
                _clockTimer?.Stop();
                return;
            }

            if (_board.CurrentTurn == _playerColor)
            {
                if (_playerSeconds > 0) _playerSeconds--;
                lblPlayerClock.Text = FormatClock(_playerSeconds);
                if (_playerSeconds == 0)
                {
                    _gameStatus = GameStatus.Checkmate;
                    _clockTimer?.Stop();
                    AudioManager.PlayGameOver();
                    UpdateTurnStatusPanel("⌛ HẾT GIỜ! ĐỐI THỦ THẮNG", "Bạn đã hết thời gian suy nghĩ.");
                    FinishMatchAndReturn($"Hết giờ! {_opponent.DisplayName} giành chiến thắng trận đấu.");
                }
            }
            else
            {
                if (_opponentSeconds > 0) _opponentSeconds--;
                lblOpponentClock.Text = FormatClock(_opponentSeconds);
                if (_opponentSeconds == 0)
                {
                    _gameStatus = GameStatus.Checkmate;
                    _clockTimer?.Stop();
                    AudioManager.PlayGameOver();
                    UpdateTurnStatusPanel("🏆 HẾT GIỜ! BẠN THẮNG", "Đối thủ đã hết thời gian suy nghĩ.");
                    FinishMatchAndReturn($"Hết giờ! Bạn đã giành chiến thắng trước {_opponent.DisplayName}.");
                }
            }
        }

        private static string FormatClock(int seconds)
        {
            int m = seconds / 60;
            int s = seconds % 60;
            return $"{m:D2}:{s:D2}";
        }

        private void PaintCellOverlays(Button btn, int logicalR, int logicalC, Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var pos = new Position(logicalR, logicalC);

            int visR = _isBoardFlipped ? 7 - logicalR : logicalR;
            int visC = _isBoardFlipped ? 7 - logicalC : logicalC;
            bool isLightSquare = (logicalR + logicalC) % 2 == 0;
            Color coordColor = isLightSquare ? ThemeManager.BoardDark : ThemeManager.BoardLight;

            float coordFontSize = Math.Max(8f, btn.Width * 0.13f);
            using var coordFont = new Font("Consolas", coordFontSize, FontStyle.Bold);
            using var coordBrush = new SolidBrush(coordColor);

            if (visC == 0)
            {
                string rankText = (8 - logicalR).ToString();
                g.DrawString(rankText, coordFont, coordBrush, 4, 3);
            }
            if (visR == 7)
            {
                string fileText = ((char)('a' + logicalC)).ToString();
                var textSize = g.MeasureString(fileText, coordFont);
                g.DrawString(fileText, coordFont, coordBrush, btn.Width - textSize.Width - 3, btn.Height - textSize.Height - 2);
            }

            if (_currentValidMoves.Any(m => m.To == pos))
            {
                var targetPiece = _board.GetPieceAt(pos);
                if (targetPiece == null)
                {
                    int dotSize = Math.Max(16, btn.Width / 4);
                    int dx = (btn.Width - dotSize) / 2;
                    int dy = (btn.Height - dotSize) / 2;
                    using var dotBrush = new SolidBrush(Color.FromArgb(115, 42, 42, 42));
                    g.FillEllipse(dotBrush, dx, dy, dotSize, dotSize);
                }
                else
                {
                    int ringInset = 5;
                    using var ringPen = new Pen(Color.FromArgb(155, 195, 55, 55), 3.4f);
                    g.DrawEllipse(ringPen, ringInset, ringInset, btn.Width - ringInset * 2, btn.Height - ringInset * 2);
                }
            }
        }

        private async void OnCellClick(object? sender, EventArgs e)
        {
            if (_isAiThinking || _board.CurrentTurn != _playerColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (sender is not Button btn || btn.Tag is not Position clickedPos) return;

            var chosenMove = _currentValidMoves.FirstOrDefault(m => m.To == clickedPos);
            if (chosenMove != null)
            {
                _selectedPos = null;
                _currentValidMoves.Clear();
                _hintMove = null;

                ThucHienNuocDi(chosenMove);

                if (_gameStatus is GameStatus.Playing or GameStatus.Check && _board.CurrentTurn == _opponentColor)
                {
                    await ChoDoiThuDi();
                }
                return;
            }

            var piece = _board.GetPieceAt(clickedPos);
            if (piece != null && piece.Color == _playerColor)
            {
                _selectedPos = clickedPos;
                _currentValidMoves = _board.GetAllValidMoves(_playerColor)
                    .Where(m => m.From == clickedPos && (m.PromotionType == null || m.PromotionType == PieceType.Queen))
                    .ToList();
            }
            else
            {
                _selectedPos = null;
                _currentValidMoves.Clear();
            }

            CapNhatGiaoDienBanCo();
        }

        private async Task ChoDoiThuDi(bool isOpeningFirstMove = false)
        {
            if (_isAiThinking) return;

            _isAiThinking = true;
            UpdateTurnStatusPanel($"⏳ {_opponent.DisplayName.ToUpper()} ĐANG SUY NGHĨ...", "Đang cân nhắc nước đi tiếp theo...");
            pnlPlayerCard.Invalidate();
            pnlOpponentCard.Invalidate();
            lblPlayerClock.Invalidate();
            lblOpponentClock.Invalidate();

            // Thời gian suy nghĩ tự nhiên như người thật (2.2s - 7.5s tùy thế cờ)
            int thinkDelayMs = ComputeRealisticThinkDelayMs(isOpeningFirstMove);
            var thinkDelayTask = Task.Delay(thinkDelayMs);
            var computeMoveTask = Task.Run(() => _aiSolver.FindBestMove(_board, _opponentColor, depth: 3));

            await Task.WhenAll(thinkDelayTask, computeMoveTask);
            var aiMove = computeMoveTask.Result;
            _isAiThinking = false;

            if (this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                return;

            if (aiMove != null)
            {
                ThucHienNuocDi(aiMove);
            }
        }

        private int ComputeRealisticThinkDelayMs(bool isOpeningFirstMove)
        {
            if (isOpeningFirstMove)
            {
                return Random.Shared.Next(1800, 3200);
            }

            int moveCount = _moveNotations.Count;
            if (_gameStatus == GameStatus.Check)
            {
                return Random.Shared.Next(3000, 5800);
            }
            if (moveCount <= 4)
            {
                return Random.Shared.Next(2200, 4200);
            }
            if (moveCount <= 22)
            {
                return Random.Shared.Next(3600, 7600);
            }
            return Random.Shared.Next(2800, 6200);
        }

        private async void BtnHint_Click(object? sender, EventArgs e)
        {
            if (_isAiThinking || _board.CurrentTurn != _playerColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            _isAiThinking = true;
            btnHint.Enabled = false;
            btnHint.Text = "⏳ Đang phân tích...";

            _hintMove = await Task.Run(() => _aiSolver.FindBestMove(_board, _playerColor, depth: 3));

            _isAiThinking = false;
            if (!btnHint.IsDisposed)
            {
                btnHint.Enabled = true;
                btnHint.Text = "✦ Gợi ý nước đi AI";
            }

            CapNhatGiaoDienBanCo();
        }

        private void ThucHienNuocDi(MoveCommand move)
        {
            PieceColor moverColor = _board.CurrentTurn;
            var movingPiece = _board.GetPieceAt(move.From);
            var targetPiece = _board.GetPieceAt(move.To);

            PieceType? capturedType = targetPiece?.Type ?? move.CapturedPiece?.Type;
            if (capturedType == null && move.IsEnPassant)
            {
                capturedType = PieceType.Pawn;
            }
            if (capturedType != null)
            {
                if (moverColor == _playerColor)
                    _capturedByPlayer.Add(capturedType.Value);
                else
                    _capturedByOpponent.Add(capturedType.Value);
            }

            string notation = BuildMoveNotation(movingPiece, move, capturedType != null);

            _board.ApplyMove(move);

            // Cộng thời gian thưởng mỗi nước đi (ví dụ 3+2)
            if (!_isUnlimitedTime && _incrementSeconds > 0)
            {
                if (moverColor == _playerColor)
                {
                    _playerSeconds += _incrementSeconds;
                    lblPlayerClock.Text = FormatClock(_playerSeconds);
                }
                else
                {
                    _opponentSeconds += _incrementSeconds;
                    lblOpponentClock.Text = FormatClock(_opponentSeconds);
                }
            }

            _lastMove = move;
            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);

            if (_gameStatus == GameStatus.Checkmate)
                notation += "#";
            else if (_gameStatus == GameStatus.Check)
                notation += "+";

            AppendMoveNotation(moverColor, notation);
            UpdateCapturedDisplays();

            if (_gameStatus == GameStatus.Checkmate || _gameStatus == GameStatus.Stalemate || _gameStatus == GameStatus.Draw)
            {
                _clockTimer?.Stop();
                AudioManager.PlayGameOver();
            }
            else if (_gameStatus == GameStatus.Check)
            {
                AudioManager.PlayCheck();
            }
            else if (capturedType != null || move.IsEnPassant)
            {
                AudioManager.PlayCapture();
            }
            else
            {
                AudioManager.PlayMove();
            }

            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? FindKingPosition(_board.CurrentTurn)
                : null;

            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();

            if (_gameStatus == GameStatus.Checkmate)
            {
                bool playerWon = _board.CurrentTurn == _opponentColor;
                string endMsg = playerWon
                    ? $"Chiếu bí! Bạn đã giành chiến thắng trước {_opponent.DisplayName}."
                    : $"Chiếu bí! {_opponent.DisplayName} đã giành chiến thắng.";
                FinishMatchAndReturn(endMsg);
            }
            else if (_gameStatus == GameStatus.Stalemate || _gameStatus == GameStatus.Draw)
            {
                FinishMatchAndReturn("Trận đấu kết thúc với tỷ số hòa!");
            }
        }

        private Position? FindKingPosition(PieceColor kingColor)
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var piece = _board.GetPieceAt(pos);
                    if (piece != null && piece.Color == kingColor && piece.Type == PieceType.King)
                        return pos;
                }
            }
            return null;
        }

        private static (int r, int c) ResolveCoords(Position targetPos)
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if (new Position(r, c) == targetPos)
                        return (r, c);
                }
            }
            return (0, 0);
        }

        private static string BuildMoveNotation(ChessPiece? piece, MoveCommand move, bool isCapture)
        {
            var (fromR, fromC) = ResolveCoords(move.From);
            var (toR, toC) = ResolveCoords(move.To);

            if (piece != null && piece.Type == PieceType.King && Math.Abs(toC - fromC) == 2)
            {
                return toC > fromC ? "O-O" : "O-O-O";
            }

            string piecePrefix = piece?.Type switch
            {
                PieceType.King => "K",
                PieceType.Queen => "Q",
                PieceType.Rook => "R",
                PieceType.Bishop => "B",
                PieceType.Knight => "N",
                _ => string.Empty
            };

            string fromSq = $"{(char)('a' + fromC)}{8 - fromR}";
            string toSq = $"{(char)('a' + toC)}{8 - toR}";
            string sep = isCapture ? "x" : "-";
            string promo = move.PromotionType != null ? "=Q" : string.Empty;

            return $"{piecePrefix}{fromSq}{sep}{toSq}{promo}";
        }

        private void AppendMoveNotation(PieceColor moverColor, string notation)
        {
            if (moverColor == PieceColor.White)
            {
                _turnCounter++;
                _moveNotations.Add($"{_turnCounter,2}. {notation,-9}");
            }
            else if (_moveNotations.Count > 0)
            {
                _moveNotations[^1] = $"{_moveNotations[^1]} {notation}";
            }
            else
            {
                _turnCounter++;
                _moveNotations.Add($"{_turnCounter,2}. ...       {notation}");
            }

            lstMoveHistory.BeginUpdate();
            lstMoveHistory.Items.Clear();
            foreach (var line in _moveNotations)
            {
                lstMoveHistory.Items.Add(line);
            }
            if (lstMoveHistory.Items.Count > 0)
            {
                lstMoveHistory.TopIndex = lstMoveHistory.Items.Count - 1;
            }
            lstMoveHistory.EndUpdate();
        }

        private void UpdateCapturedDisplays()
        {
            int playerScore = _capturedByPlayer.Sum(GetPiecePoint);
            int opponentScore = _capturedByOpponent.Sum(GetPiecePoint);

            string playerDiff = playerScore > opponentScore ? $"  (+{playerScore - opponentScore})" : string.Empty;
            string opponentDiff = opponentScore > playerScore ? $"  (+{opponentScore - playerScore})" : string.Empty;

            var currentUser = LoginView.CurrentAccount;
            int myElo = currentUser?.Elo ?? 1000;
            string basePlayerSub = currentUser != null ? $"@{currentUser.Username} • {myElo} Elo" : $"{myElo} Elo";
            string baseOpponentSub = $"{_opponent.Handle} • {_opponent.Elo} Elo";

            lblPlayerCaptured.Text = _capturedByPlayer.Count > 0
                ? $"Đã ăn: {FormatCapturedIcons(_capturedByPlayer, isBlackVictim: _opponentColor == PieceColor.Black)}{playerDiff}"
                : basePlayerSub;

            lblOpponentCaptured.Text = _capturedByOpponent.Count > 0
                ? $"Đã ăn: {FormatCapturedIcons(_capturedByOpponent, isBlackVictim: _playerColor == PieceColor.Black)}{opponentDiff}"
                : baseOpponentSub;
        }

        private static int GetPiecePoint(PieceType type) => type switch
        {
            PieceType.Queen => 9,
            PieceType.Rook => 5,
            PieceType.Bishop => 3,
            PieceType.Knight => 3,
            PieceType.Pawn => 1,
            _ => 0
        };

        private static string FormatCapturedIcons(List<PieceType> list, bool isBlackVictim)
        {
            var ordered = list.OrderByDescending(GetPiecePoint);
            return string.Concat(ordered.Select(t => (t, isBlackVictim) switch
            {
                (PieceType.Queen, true) => "♛",
                (PieceType.Rook, true) => "♜",
                (PieceType.Bishop, true) => "♝",
                (PieceType.Knight, true) => "♞",
                (PieceType.Pawn, true) => "♟",
                (PieceType.Queen, false) => "♕",
                (PieceType.Rook, false) => "♖",
                (PieceType.Bishop, false) => "♗",
                (PieceType.Knight, false) => "♘",
                _ => "♙"
            }));
        }

        private void RefreshTurnBannerAfterMove()
        {
            if (_gameStatus == GameStatus.Checkmate)
            {
                bool playerWon = _board.CurrentTurn == _opponentColor;
                UpdateTurnStatusPanel(
                    playerWon ? "🏆 CHIẾU BÍ! BẠN THẮNG" : "✖ CHIẾU BÍ! BẠN THUA",
                    playerWon ? "Chúc mừng chiến thắng của bạn!" : $"Vua {GetSideVietnamese(_playerColor)} không còn nước thoát."
                );
            }
            else if (_gameStatus == GameStatus.Stalemate || _gameStatus == GameStatus.Draw)
            {
                UpdateTurnStatusPanel("🤝 TRẬN ĐẤU HÒA", "Hai bên bất phân thắng bại.");
            }
            else if (_gameStatus == GameStatus.Check)
            {
                bool playerChecked = _board.CurrentTurn == _playerColor;
                UpdateTurnStatusPanel(
                    playerChecked ? "⚠ BẠN ĐANG BỊ CHIẾU!" : "⚡ CHIẾU TƯỚNG ĐỐI THỦ!",
                    playerChecked ? "Hãy bảo vệ Vua ngay lập tức." : "Đối thủ đang tìm nước thoát chiếu."
                );
            }
            else if (_board.CurrentTurn == _playerColor)
            {
                UpdateTurnStatusPanel($"●  LƯỢT CỦA BẠN ({GetSideVietnamese(_playerColor).ToUpper()})", "Chọn quân cờ để thực hiện nước đi");
            }
            else
            {
                UpdateTurnStatusPanel($"⏳ LƯỢT CỦA {_opponent.DisplayName.ToUpper()}", "Đang chờ đối thủ đi quân...");
            }

            pnlPlayerCard.Invalidate();
            pnlOpponentCard.Invalidate();
            lblPlayerClock.Invalidate();
            lblOpponentClock.Invalidate();
            pnlTurnBanner.Invalidate();
        }

        private void UpdateTurnStatusPanel(string title, string sub)
        {
            lblTurnStatus.Text = title;
            lblTurnSub.Text = sub;

            if (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
            {
                lblTurnStatus.ForeColor = Color.FromArgb(195, 50, 50);
            }
            else
            {
                lblTurnStatus.Tag = "primary";
                ThemeManager.ApplyTheme(lblTurnStatus);
            }
        }

        private void HandleResign()
        {
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            bool confirmed = ShowGameDialog(
                title: "Xác nhận đầu hàng",
                message: "Bạn có chắc chắn muốn đầu hàng ván đấu này không?",
                isConfirm: true,
                confirmText: "Đầu hàng",
                cancelText: "Tiếp tục chơi",
                isDanger: true
            );
            if (!confirmed) return;

            _gameStatus = GameStatus.Checkmate;
            _clockTimer?.Stop();
            AudioManager.PlayGameOver();
            UpdateTurnStatusPanel("⚑ BẠN ĐÃ ĐẦU HÀNG", $"{_opponent.DisplayName} giành chiến thắng ván đấu.");
            pnlPlayerCard.Invalidate();
            pnlOpponentCard.Invalidate();

            FinishMatchAndReturn($"Bạn đã đầu hàng. {_opponent.DisplayName} giành chiến thắng ván đấu.");
        }

        private void ConfirmAndLeaveMatch()
        {
            if (_gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                int currentRep = CasualRoomView.GetEffectiveReputation();
                int nextRep = Math.Max(0, currentRep - 5);

                bool confirmed = ShowGameDialog(
                    title: "Cảnh báo trừ điểm Uy tín",
                    message: $"Ván đấu vẫn đang diễn ra! Nếu rời trận ngay lúc này, bạn sẽ bị xử thua và trừ 5 điểm Uy tín ({currentRep} → {nextRep}/100).\n\nBạn có chắc chắn muốn rời trận không?",
                    isConfirm: true,
                    confirmText: "Rời trận (-5 Uy tín)",
                    cancelText: "Ở lại trận",
                    isDanger: true
                );

                if (!confirmed) return;

                CasualRoomView.DeductReputation(5);
                lblMatchBadge.Text = $"✦ Uy tín: {CasualRoomView.GetEffectiveReputation()}/100   •   ● {_timeControl}";
            }

            ExitRoomToPreviousView();
        }

        private void FinishMatchAndReturn(string resultMessage)
        {
            ShowGameDialog(
                title: "Kết thúc trận đấu",
                message: resultMessage,
                isConfirm: false,
                confirmText: "OK"
            );

            ExitRoomToPreviousView();
        }

        private void ExitRoomToPreviousView()
        {
            _clockTimer?.Stop();
            if (this.FindForm() is Form1 mainForm)
            {
                if (_returnToCasualRoom)
                    mainForm.NavigateTo(new CasualRoomView());
                else
                    mainForm.NavigateTo(new LobbyView());
            }
        }

        // ==================== HỘP THOẠI THÔNG BÁO ĐỒNG BỘ (TỰ CO GIÃN KHÔNG CẮT CHỮ) ====================
        private bool ShowGameDialog(
            string title,
            string message,
            bool isConfirm,
            string confirmText = "Xác nhận",
            string cancelText = "Hủy bỏ",
            bool isDanger = false)
        {
            Color accentColor = isDanger ? Color.FromArgb(195, 55, 55) : ThemeManager.Primary;
            Color cardBg = Color.FromArgb(251, 247, 239);
            Color headerBg = Color.FromArgb(244, 238, 224);
            Color textDark = Color.FromArgb(46, 38, 29);

            using var btnFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var msgFont = new Font("Segoe UI", 9.8f, FontStyle.Regular);

            int confirmTextW = TextRenderer.MeasureText(confirmText, btnFont, Size.Empty, TextFormatFlags.SingleLine).Width;
            int confirmW = Math.Max(136, confirmTextW + 42);

            int cancelW = 0;
            if (isConfirm)
            {
                int cancelTextW = TextRenderer.MeasureText(cancelText, btnFont, Size.Empty, TextFormatFlags.SingleLine).Width;
                cancelW = Math.Max(136, cancelTextW + 42);
            }

            int dialogWidth = Math.Max(490, confirmW + cancelW + 84);
            int msgAvailW = dialogWidth - 48;
            int measuredMsgH = TextRenderer.MeasureText(
                message,
                msgFont,
                new Size(msgAvailW, 0),
                TextFormatFlags.WordBreak
            ).Height;
            int msgBoxH = Math.Max(78, measuredMsgH + 18);
            int dialogHeight = 54 + 16 + msgBoxH + 18 + 44 + 20;

            using var dialog = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Size = new Size(dialogWidth, dialogHeight),
                BackColor = cardBg,
                KeyPreview = true
            };
            SetRoundedRegion(dialog, 18);

            dialog.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var headerBrush = new SolidBrush(headerBg);
                e.Graphics.FillRectangle(headerBrush, 0, 0, dialog.Width, 54);

                using var dividerPen = new Pen(Color.FromArgb(65, accentColor), 1.2f);
                e.Graphics.DrawLine(dividerPen, 0, 54, dialog.Width, 54);

                using var borderPen = new Pen(accentColor, 2.2f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.Width - 3, dialog.Height - 3);
            };

            string badgeSymbol = isDanger ? "⚠" : (isConfirm ? "?" : "♛");
            var lblIcon = new Label
            {
                Text = badgeSymbol,
                Font = new Font("Segoe UI Symbol", 13f, FontStyle.Bold),
                Location = new Point(18, 12),
                Size = new Size(32, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = accentColor,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblIcon);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(54, 12),
                Size = new Size(dialogWidth - 76, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent,
                ForeColor = accentColor,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblTitle);

            var lblMessage = new Label
            {
                Text = message,
                Font = msgFont,
                Location = new Point(24, 70),
                Size = new Size(msgAvailW, msgBoxH),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent,
                ForeColor = textDark,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblMessage);

            int btnY = dialogHeight - 64;
            var btnConfirm = new Button
            {
                Text = confirmText,
                Font = btnFont,
                Size = new Size(confirmW, 44),
                Location = new Point(dialogWidth - confirmW - 24, btnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = accentColor,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Yes
            };
            btnConfirm.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnConfirm, 12);
            dialog.Controls.Add(btnConfirm);
            dialog.AcceptButton = btnConfirm;

            if (isConfirm)
            {
                var btnCancel = new Button
                {
                    Text = cancelText,
                    Font = btnFont,
                    Size = new Size(cancelW, 44),
                    Location = new Point(btnConfirm.Left - cancelW - 14, btnY),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(238, 231, 216),
                    ForeColor = textDark,
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseVisualStyleBackColor = false,
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand,
                    DialogResult = DialogResult.No
                };
                btnCancel.FlatAppearance.BorderColor = Color.FromArgb(195, 182, 156);
                btnCancel.FlatAppearance.BorderSize = 1;
                SetRoundedRegion(btnCancel, 12);
                dialog.Controls.Add(btnCancel);
                dialog.CancelButton = btnCancel;
            }
            else
            {
                dialog.CancelButton = btnConfirm;
            }

            var owner = this.FindForm();
            var result = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            return result == DialogResult.Yes;
        }

        private void CapNhatGiaoDienBanCo()
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var btn = _cells[r, c];

                    bool isLightSquare = (r + c) % 2 == 0;
                    Color baseColor = isLightSquare ? ThemeManager.BoardLight : ThemeManager.BoardDark;

                    if (_checkedKingPos != null && _checkedKingPos == pos)
                        btn.BackColor = Color.FromArgb(232, 92, 92);
                    else if (_selectedPos == pos)
                        btn.BackColor = Color.FromArgb(246, 246, 105);
                    else if (_hintMove != null && (_hintMove.From == pos || _hintMove.To == pos))
                        btn.BackColor = Color.FromArgb(120, 190, 250);
                    else if (_lastMove != null && (_lastMove.From == pos || _lastMove.To == pos))
                        btn.BackColor = BlendColor(baseColor, Color.FromArgb(245, 224, 95), 0.45f);
                    else
                        btn.BackColor = baseColor;

                    var piece = _board.GetPieceAt(pos);
                    if (piece != null)
                    {
                        string prefix = piece.Color == PieceColor.White ? "w_" : "b_";
                        string key = prefix + piece.Type.ToString().ToLower();
                        btn.BackgroundImage = _pieceImages.GetValueOrDefault(key);
                    }
                    else
                    {
                        btn.BackgroundImage = null;
                    }

                    btn.Invalidate();
                }
            }
        }

        private static Color BlendColor(Color c1, Color c2, float ratio)
        {
            int r = (int)(c1.R * (1 - ratio) + c2.R * ratio);
            int g = (int)(c1.G * (1 - ratio) + c2.G * ratio);
            int b = (int)(c1.B * (1 - ratio) + c2.B * ratio);
            return Color.FromArgb(r, g, b);
        }

        // ==================== CĂN CHỈNH BỐ CỤC PHÓNG TO BÀN CỜ ====================
        private void LayoutMatchUI()
        {
            if (pnlTopBar == null || pnlArena == null || pnlBoardFrame == null || pnlSideCard == null) return;
            if (this.ClientSize.Width < 400 || this.ClientSize.Height < 400) return;

            this.SuspendLayout();

            int rawW = Math.Max(960, this.ClientSize.Width - 36);
            int shellW = Math.Min(rawW, 1680);
            int shellX = 18 + (rawW - shellW) / 2;

            pnlTopBar.Location = new Point(shellX, 8);
            pnlTopBar.Width = shellW;
            lblMatchTitle.Location = new Point((shellW - lblMatchTitle.Width) / 2, 2);
            lblMatchBadge.Location = new Point(shellW - lblMatchBadge.Width, 2);

            int arenaTop = pnlTopBar.Bottom + 6;
            int arenaH = Math.Max(540, this.ClientSize.Height - arenaTop - 12);
            pnlArena.Location = new Point(shellX, arenaTop);
            pnlArena.Size = new Size(shellW, arenaH);

            int sideCardW = Math.Clamp((int)(shellW * 0.28), 320, 400);
            int colGap = 24;
            int leftAreaW = shellW - sideCardW - colGap;

            int stripH = 54;
            int stripGap = 6;
            int framePad = 8;
            int maxBoardByHeight = arenaH - (stripH * 2 + stripGap * 2 + framePad * 2);
            int maxBoardByWidth = leftAreaW - framePad * 2;
            int rawBoardSide = Math.Clamp(Math.Min(maxBoardByHeight, maxBoardByWidth), 380, 960);
            int cellSize = rawBoardSide / 8;
            int boardSide = cellSize * 8;
            int frameSide = boardSide + framePad * 2;

            int totalLeftH = frameSide + stripH * 2 + stripGap * 2;
            int leftStartY = Math.Max(0, (arenaH - totalLeftH) / 2);
            int leftStartX = Math.Max(0, (leftAreaW - frameSide) / 2);

            // 1. Thẻ đối thủ trên cùng
            pnlOpponentCard.Bounds = new Rectangle(leftStartX, leftStartY, frameSide, stripH);
            lblOpponentClock.Location = new Point(frameSide - lblOpponentClock.Width - 12, (stripH - lblOpponentClock.Height) / 2);
            lblOpponentName.Width = lblOpponentClock.Left - 72;
            lblOpponentCaptured.Width = lblOpponentClock.Left - 72;

            // 2. Khung bàn cờ ở giữa
            pnlBoardFrame.Bounds = new Rectangle(leftStartX, pnlOpponentCard.Bottom + stripGap, frameSide, frameSide);
            pnlBoardGrid.Bounds = new Rectangle(framePad, framePad, boardSide, boardSide);

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    int visR = _isBoardFlipped ? 7 - r : r;
                    int visC = _isBoardFlipped ? 7 - c : c;
                    _cells[r, c].Bounds = new Rectangle(visC * cellSize, visR * cellSize, cellSize, cellSize);
                }
            }

            // 3. Thẻ người chơi dưới cùng
            pnlPlayerCard.Bounds = new Rectangle(leftStartX, pnlBoardFrame.Bottom + stripGap, frameSide, stripH);
            lblPlayerClock.Location = new Point(frameSide - lblPlayerClock.Width - 12, (stripH - lblPlayerClock.Height) / 2);
            lblPlayerName.Width = lblPlayerClock.Left - 72;
            lblPlayerCaptured.Width = lblPlayerClock.Left - 72;

            // 4. Bảng điều khiển bên phải
            int sideX = leftStartX + frameSide + colGap;
            pnlSideCard.Bounds = new Rectangle(sideX, leftStartY, sideCardW, totalLeftH);

            int sideInnerW = sideCardW - 36;
            pnlTurnBanner.Width = sideInnerW;
            lblTurnStatus.Width = sideInnerW - 24;
            lblTurnSub.Width = sideInnerW - 24;

            int bottomMargin = 18;
            int btnGap = 10;
            int leaveY = totalLeftH - bottomMargin - 42;
            int resignY = leaveY - btnGap - 38;
            int row1Y = resignY - btnGap - 38;
            int hintY = row1Y - btnGap - 40;

            btnBackLobby.Bounds = new Rectangle(18, leaveY, sideInnerW, 42);
            btnResign.Bounds = new Rectangle(18, resignY, sideInnerW, 38);

            int halfBtnW = (sideInnerW - btnGap) / 2;
            btnFlipBoard.Bounds = new Rectangle(18, row1Y, halfBtnW, 38);
            btnSound.Bounds = new Rectangle(18 + halfBtnW + btnGap, row1Y, sideInnerW - halfBtnW - btnGap, 38);

            btnHint.Bounds = new Rectangle(18, hintY, sideInnerW, 40);

            int historyTop = 128;
            int historyH = Math.Max(110, hintY - historyTop - 14);
            pnlHistoryBox.Bounds = new Rectangle(18, historyTop, sideInnerW, historyH);
            lstMoveHistory.Bounds = new Rectangle(12, 10, sideInnerW - 24, historyH - 20);

            this.ResumeLayout(true);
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

        private void GameView_Load(object sender, EventArgs e)
        {
        }
    }
}