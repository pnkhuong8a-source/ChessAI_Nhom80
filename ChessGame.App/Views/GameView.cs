using ChessGame.Core.Helpers;
using ChessGame.Core.Models;
using ChessGame.App.Navigation;
using ChessGame.App.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ChessGame.App.Services;
using ChessGame.App.Views.Dialogs;
using ChessGame.Core.AI;
using ChessGame.Core.Arcade;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.App.Views
{
    public partial class GameView : UserControl
    {
        private sealed class BoardSquareButton : Button
        {
            public BoardSquareButton()
            {
                this.DoubleBuffered = true;
                this.UseVisualStyleBackColor = false;
                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.BackgroundImageLayout = ImageLayout.Zoom;
                this.Margin = new Padding(0);
                this.Padding = new Padding(0);
                this.TabStop = false;
                this.Cursor = Cursors.Hand;
            }
        }

        private sealed class MoveHistorySnapshot
        {
            public MoveCommand Command { get; init; } = null!;
            public PieceColor MoverColor { get; init; }
            public PieceType? CapturedType { get; init; }
            public string Notation { get; init; } = string.Empty;
        }

        private sealed class AnalysisPlySnapshot
        {
            public BoardState Board { get; init; } = null!;
            public MoveCommand? LastMove { get; init; }
            public List<PieceType> CapturedByWhite { get; init; } = new();
            public List<PieceType> CapturedByBlack { get; init; } = new();
            public string Description { get; init; } = string.Empty;
            public double EvalScore { get; init; }
        }

        public MatchResultSummary? LastCompletedMatchSummary { get; private set; }
        public event Action<MatchResultSummary>? MatchRecorded;

        private BoardState _board = new BoardState();
        private readonly AISolver _aiSolver = new AISolver();
        private readonly BoardSquareButton[,] _cells = new BoardSquareButton[8, 8];
        private readonly Dictionary<string, Image> _pieceImages = new();

        private readonly MatchConfig _config;
        private readonly bool _isLocalPvP;
        private readonly bool _isPracticeMode;
        private readonly bool _isEntertainmentMode;
        private readonly bool _autoFlipBoardInPvP;
        private readonly bool _enableAiHint;
        private readonly bool _enableBlunderWarning;

        private readonly PieceColor _humanColor;
        private readonly PieceColor _botColor;
        private readonly string _whiteDisplayName;
        private readonly string _blackDisplayName;
        private readonly string _timeControlText;
        private readonly string _roomHeaderTitle;
        private readonly bool _isUnlimitedTime;
        private readonly int _practiceLevel;
        private readonly BotPlaystylePersona _botPersona;
        private readonly DateTime _matchStartedAt = DateTime.Now;

        private Position? _selectedPos = null;
        private List<MoveCommand> _currentValidMoves = new();
        private MoveCommand? _hintMove = null;
        private MoveCommand? _lastMove = null;
        private Position? _checkedKingPos = null;
        private GameStatus _gameStatus = GameStatus.Playing;
        private bool _isAiThinking = false;
        private bool _isBoardFlipped = false;
        private bool _openingStarted = false;
        private bool _matchConcluded = false;
        private int _undoUsedCount = 0;

        // Bộ bài 52 lá & trạng thái thẻ theo từng phe
        private List<TacticalCard> _arcadeDeck = new();
        private int _totalPliesCount = 0;
        private int _lastMilestoneProcessed = 0;

        private TacticalCard? _whiteHeldCard = null;
        private TacticalCard? _blackHeldCard = null;
        private bool _whiteCardHidden = true;
        private bool _blackCardHidden = true;
        private bool _whiteExtraTurnActive = false;
        private bool _blackExtraTurnActive = false;
        private int _botCardHeldTurns = 0;
        private string? _pendingBotDrawNotice = null;

        private bool _isTargetingCard = false;
        private PieceColor _targetingCasterColor = PieceColor.White;
        private Position? _cardFirstTargetPos = null;
        private readonly List<Position> _cardHighlightSquares = new();

        // Thống kê quân đã ăn, lịch sử nước đi & dữ liệu phân tích thế cờ
        private readonly List<PieceType> _capturedByWhite = new();
        private readonly List<PieceType> _capturedByBlack = new();
        private int _whiteMovesCount = 0;
        private int _blackMovesCount = 0;
        private readonly List<string> _moveNotations = new();
        private readonly List<MoveHistorySnapshot> _moveSnapshots = new();
        private readonly List<double> _plyEvalHistory = new();
        private readonly List<AnalysisPlySnapshot> _analysisTimeline = new();
        private readonly List<int> _historyLineEndPly = new();
        private int _turnCounter = 0;

        // Chế độ phân tích sau trận
        private bool _isAnalysisMode = false;
        private int _analysisPlyIndex = 0;
        private bool _suppressHistorySelectionEvent = false;

        // Đồng hồ ván đấu
        private System.Windows.Forms.Timer? _clockTimer;
        private int _whiteSeconds = 600;
        private int _blackSeconds = 600;
        private int _incrementSeconds = 0;

        // Thành phần giao diện
        private Panel pnlTopBar = null!;
        private Button btnTopLeave = null!;
        private Label lblMatchTitle = null!;
        private Label lblMatchBadge = null!;

        private Panel pnlArena = null!;
        private Panel pnlTopPlayerCard = null!;
        private Label lblTopPlayerName = null!;
        private Label lblTopPlayerSub = null!;
        private Label? lblTopPlayerCardBadge;
        private Label lblTopPlayerClock = null!;

        private Panel pnlBoardFrame = null!;
        private Panel pnlBoardGrid = null!;

        private Panel? pnlCardBroadcast;
        private Label? lblBroadcastHeader;
        private Label? lblBroadcastCardTitle;
        private Label? lblBroadcastDetail;
        private System.Windows.Forms.Timer? _broadcastTimer;
        private Color _broadcastAccent = Color.FromArgb(58, 132, 86);

        private Panel pnlBottomPlayerCard = null!;
        private Label lblBottomPlayerName = null!;
        private Label lblBottomPlayerSub = null!;
        private Label lblBottomPlayerClock = null!;

        private Panel pnlSideCard = null!;
        private Panel pnlTurnBanner = null!;
        private Label lblTurnStatus = null!;
        private Label lblTurnSub = null!;
        private Panel pnlHistoryBox = null!;
        private ListBox lstMoveHistory = null!;

        private Panel? pnlAnalysisBox;
        private Label? lblAnalysisInfo;
        private Button? btnAnaFirst;
        private Button? btnAnaPrev;
        private Button? btnAnaNext;
        private Button? btnAnaLast;
        private Button? btnAnaBestMove;

        private Panel? pnlHeldCardBox;
        private Label? lblHeldCardTier;
        private Button? btnToggleCardPrivacy;
        private Label? lblHeldCardName;
        private Button? btnUseHeldCard;

        private Button btnHint = null!;
        private Button? btnUndoMove;
        private Button btnFlipBoard = null!;
        private Button btnSound = null!;
        private Button btnResign = null!;
        private Button btnBackLobby = null!;

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;

        public GameView() : this(new MatchConfig())
        {
        }

        public GameView(MatchConfig config)
        {
            _config = config ?? new MatchConfig();
            AudioManager.PreloadAll();

            _isLocalPvP = _config.Mode is GameMode.StandardLocalPvP or GameMode.ArcadeLocalRoom;
            _isPracticeMode = _config.Mode == GameMode.PracticeVsBot;
            _isEntertainmentMode = _config.Mode is GameMode.ArcadeQuickBot or GameMode.ArcadeLocalRoom;
            _autoFlipBoardInPvP = _isLocalPvP && _config.AutoFlipBoardInPvP;
            _enableAiHint = !_isPracticeMode || _config.EnableAiHint;
            _enableBlunderWarning = _isPracticeMode && _config.EnableBlunderWarning;

            _humanColor = _config.HumanColor;
            _botColor = _humanColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            _practiceLevel = _isPracticeMode ? Math.Clamp(_config.BotLevel, 1, 10) : 0;

            var currentUser = UserSession.CurrentAccount;
            string accountName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? currentUser.FullName.Trim()
                : (!string.IsNullOrWhiteSpace(currentUser?.Username) ? currentUser.Username.Trim() : "Người chơi 1");

            if (_isLocalPvP)
            {
                _whiteDisplayName = string.IsNullOrWhiteSpace(_config.WhitePlayerName) ? accountName : _config.WhitePlayerName.Trim();
                _blackDisplayName = string.IsNullOrWhiteSpace(_config.BlackPlayerName) ? "Người chơi 2" : _config.BlackPlayerName.Trim();
                _isBoardFlipped = false;
            }
            else
            {
                string botTitle = _isPracticeMode
                    ? $"AI Cấp {_practiceLevel:D2} • {BotMoveSelector.GetPracticeTierTitle(_practiceLevel)}"
                    : (_isEntertainmentMode ? "Bot Chiến Thuật 52 Thẻ" : "Bot Cờ Vua");

                if (_humanColor == PieceColor.White)
                {
                    _whiteDisplayName = accountName;
                    _blackDisplayName = botTitle;
                    _isBoardFlipped = false;
                }
                else
                {
                    _whiteDisplayName = botTitle;
                    _blackDisplayName = accountName;
                    _isBoardFlipped = true;
                }
            }

            _isUnlimitedTime = _config.InitialMinutes <= 0;
            _timeControlText = _isUnlimitedTime ? "Tự do" : $"{_config.InitialMinutes}+{_config.IncrementSeconds}";

            _whiteSeconds = _isUnlimitedTime ? 0 : _config.InitialMinutes * 60;
            _blackSeconds = _whiteSeconds;
            _incrementSeconds = Math.Max(0, _config.IncrementSeconds);

            _roomHeaderTitle = _config.Mode switch
            {
                GameMode.StandardLocalPvP => "ĐẤU THƯỜNG • 1VS1 CÙNG MÁY",
                GameMode.ArcadeLocalRoom => "ĐẤU GIẢI TRÍ 52 THẺ • PHÒNG 1VS1",
                GameMode.ArcadeQuickBot => "ĐẤU GIẢI TRÍ 52 THẺ • VS BOT",
                GameMode.PracticeVsBot => $"ĐẤU LUYỆN AI • CẤP {_practiceLevel:D2} - {BotMoveSelector.GetPracticeTierTitle(_practiceLevel).ToUpper()}",
                _ => "CỜ VUA TIÊU CHUẨN"
            };

            _botPersona = BotMoveSelector.PickRandomPersona();

            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = AssetLoader.LoadBackgroundImage();

            if (_isEntertainmentMode)
            {
                _arcadeDeck = TacticalCardCatalog.Build52CardDeck();
            }

            LoadPieceImages();
            SetupInitialBoard();
            ResetAnalysisTimeline();
            BuildMatchUI();
            StartMatchClock();
            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();

            this.Disposed += (s, e) =>
            {
                _clockTimer?.Stop();
                _clockTimer?.Dispose();
                _broadcastTimer?.Stop();
                _broadcastTimer?.Dispose();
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
                    CapNhatGiaoDienBanCo();
                    this.Invalidate();
                }
            };
        }

        private PieceColor ActiveControlColor => _isLocalPvP ? _board.CurrentTurn : _humanColor;
        private PieceColor BottomStripColor => _isLocalPvP ? PieceColor.White : _humanColor;
        private PieceColor TopStripColor => BottomStripColor == PieceColor.White ? PieceColor.Black : PieceColor.White;

        private string GetPlayerName(PieceColor color) =>
            color == PieceColor.White ? _whiteDisplayName : _blackDisplayName;

        private static string GetSideVietnamese(PieceColor color) =>
            color == PieceColor.White ? "Quân Trắng" : "Quân Đen";

        private TacticalCard? GetHeldCard(PieceColor color) =>
            color == PieceColor.White ? _whiteHeldCard : _blackHeldCard;

        private void SetHeldCard(PieceColor color, TacticalCard? card)
        {
            if (color == PieceColor.White) _whiteHeldCard = card;
            else _blackHeldCard = card;
        }

        private bool IsCardHidden(PieceColor color) =>
            color == PieceColor.White ? _whiteCardHidden : _blackCardHidden;

        private void SetCardHidden(PieceColor color, bool hidden)
        {
            if (color == PieceColor.White) _whiteCardHidden = hidden;
            else _blackCardHidden = hidden;
        }

        private static Color GetCardColor(TacticalCard card) =>
            ColorTranslator.FromHtml(card.AccentHex);

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (this.Parent != null && !this.IsDisposed)
                CapNhatGiaoDienBanCo();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (this.Visible && !this.IsDisposed)
                CapNhatGiaoDienBanCo();
        }

        protected override async void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LayoutMatchUI();
            CapNhatGiaoDienBanCo();

            this.BeginInvoke((System.Windows.Forms.MethodInvoker)(() =>
            {
                if (!this.IsDisposed)
                {
                    CapNhatGiaoDienBanCo();
                    UpdateTopCardBadgeUI();
                    pnlBoardGrid?.Refresh();
                }
            }));

            if (!_isLocalPvP && !_openingStarted && _humanColor == PieceColor.Black && _board.CurrentTurn == PieceColor.White)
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
            AssetLoader.DrawCoverBackground(g, new Rectangle(Point.Empty, _cachedBgSize), _bgImage);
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

        private async void OnCellClick(object? sender, EventArgs e)
        {
            if (_isAnalysisMode || _isAiThinking) return;
            if (!_isLocalPvP && _board.CurrentTurn != _humanColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (sender is not Button btn || btn.Tag is not Position clickedPos) return;

            PieceColor moverSide = ActiveControlColor;

            if (_isTargetingCard && GetHeldCard(_targetingCasterColor) != null)
            {
                HandleCardTargetSquareClick(clickedPos);
                if (!_isLocalPvP && _gameStatus is GameStatus.Playing or GameStatus.Check && _board.CurrentTurn == _botColor)
                {
                    await ChoDoiThuDi();
                }
                return;
            }

            var matchingMoves = _currentValidMoves.Where(m => m.To == clickedPos).ToList();
            if (matchingMoves.Count > 0)
            {
                MoveCommand chosenMove = matchingMoves[0];

                if (matchingMoves.Any(m => m.PromotionType != null))
                {
                    bool wasClockRunning = _clockTimer?.Enabled ?? false;
                    _clockTimer?.Stop();

                    PieceType? pickedType = GameModalDialogs.ShowPromotionChoiceDialog(this.FindForm(), moverSide, _pieceImages);

                    if (wasClockRunning && !_isUnlimitedTime && _gameStatus is GameStatus.Playing or GameStatus.Check)
                        _clockTimer?.Start();

                    if (pickedType == null || this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                        return;

                    chosenMove = matchingMoves.FirstOrDefault(m => m.PromotionType == pickedType.Value)
                                 ?? matchingMoves.First(m => m.PromotionType != null);
                }

                if (_enableBlunderWarning && BoardAnalyzer.ShouldWarnBlunderMove(_board, chosenMove, moverSide))
                {
                    bool proceed = GameModalDialogs.ShowGameDialog(
                        owner: this.FindForm(),
                        title: "⚠ Cảnh báo nước đi ẩu",
                        message: "Nước đi này đưa quân chủ lực vào ô bị đối phương kiểm soát trực tiếp và có thể mất quân miễn phí.\n\nBạn vẫn muốn thực hiện nước đi này chứ?",
                        isConfirm: true,
                        confirmText: "Vẫn đi nước này",
                        cancelText: "Chọn nước khác",
                        isDanger: true
                    );
                    if (!proceed) return;
                }

                _selectedPos = null;
                _currentValidMoves.Clear();
                _hintMove = null;
                _pendingBotDrawNotice = null;

                bool consumeExtraTurn = moverSide == PieceColor.White
                    ? _whiteExtraTurnActive
                    : _blackExtraTurnActive;
                if (moverSide == PieceColor.White) _whiteExtraTurnActive = false;
                else _blackExtraTurnActive = false;

                ThucHienNuocDi(chosenMove);
                TryTriggerTwentyTotalMovesDraft();

                if (consumeExtraTurn && _gameStatus is GameStatus.Playing or GameStatus.Check)
                {
                    BoardAnalyzer.SetBoardCurrentTurn(_board, moverSide);
                    RefreshTurnBannerAfterMove();
                    UpdateHeldCardUI();
                    UpdateTurnStatusPanel($"⏳ {GetPlayerName(moverSide).ToUpper()} — LƯỢT ĐI KÉP!", "Được đi thêm 1 nước liên tiếp!");
                    return;
                }

                if (_autoFlipBoardInPvP && _gameStatus is GameStatus.Playing or GameStatus.Check)
                {
                    _isBoardFlipped = (_board.CurrentTurn == PieceColor.Black);
                    LayoutMatchUI();
                    CapNhatGiaoDienBanCo();
                }

                UpdateHeldCardUI();
                UpdateTopCardBadgeUI();

                if (!_isLocalPvP && _gameStatus is GameStatus.Playing or GameStatus.Check && _board.CurrentTurn == _botColor)
                {
                    await ChoDoiThuDi();
                }
                return;
            }

            var piece = _board.GetPieceAt(clickedPos);
            if (piece != null && piece.Color == moverSide)
            {
                _selectedPos = clickedPos;
                _currentValidMoves = _board.GetAllValidMoves(moverSide)
                    .Where(m => m.From == clickedPos)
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
            if (_isAiThinking || _isLocalPvP) return;

            _isAiThinking = true;
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            string botName = GetPlayerName(_botColor);
            UpdateTurnStatusPanel($"⏳ {botName.ToUpper()} ĐANG SUY NGHĨ...", "Đang tính toán nước đi tiếp theo...");
            pnlBottomPlayerCard.Invalidate();
            pnlTopPlayerCard.Invalidate();
            lblBottomPlayerClock.Invalidate();
            lblTopPlayerClock.Invalidate();

            var botHeldCard = GetHeldCard(_botColor);
            if (_isEntertainmentMode && botHeldCard != null && _gameStatus == GameStatus.Playing)
            {
                _botCardHeldTurns++;
                var botCaps = _botColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;
                var humanCaps = _humanColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;
                int materialDiff = botCaps.Sum(BoardAnalyzer.GetPiecePoint) - humanCaps.Sum(BoardAnalyzer.GetPiecePoint);

                if (ArcadeCardEngine.TryActivateBotHeldCard(
                    _board, _botColor, botName, botHeldCard, _botCardHeldTurns, _totalPliesCount, materialDiff, out var cardResult))
                {
                    SetHeldCard(_botColor, null);
                    _botCardHeldTurns = 0;

                    if (cardResult.GrantsExtraTurn)
                    {
                        if (_botColor == PieceColor.White) _whiteExtraTurnActive = true;
                        else _blackExtraTurnActive = true;
                    }
                    if (cardResult.CapturedPiece != null)
                        botCaps.Add(cardResult.CapturedPiece.Value);

                    UpdateTopCardBadgeUI();
                    UpdateCapturedDisplays();

                    var humanStatusAfterCard = RuleEngine.EvaluateGameStatus(_board, _humanColor);
                    var botStatusAfterCard = RuleEngine.EvaluateGameStatus(_board, _botColor);

                    if (humanStatusAfterCard is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
                    {
                        _gameStatus = humanStatusAfterCard;
                        _checkedKingPos = humanStatusAfterCard == GameStatus.Checkmate ? BoardAnalyzer.FindKingPosition(_board, _humanColor) : null;
                    }
                    else if (botStatusAfterCard is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
                    {
                        _gameStatus = botStatusAfterCard;
                        _checkedKingPos = botStatusAfterCard == GameStatus.Checkmate ? BoardAnalyzer.FindKingPosition(_board, _botColor) : null;
                    }
                    else if (humanStatusAfterCard == GameStatus.Check)
                    {
                        _gameStatus = GameStatus.Playing;
                        _checkedKingPos = BoardAnalyzer.FindKingPosition(_board, _humanColor);
                    }
                    else if (botStatusAfterCard == GameStatus.Check)
                    {
                        _gameStatus = GameStatus.Check;
                        _checkedKingPos = BoardAnalyzer.FindKingPosition(_board, _botColor);
                    }
                    else
                    {
                        _gameStatus = GameStatus.Playing;
                        _checkedKingPos = null;
                    }

                    CapNhatGiaoDienBanCo();
                    pnlBoardGrid.Update();
                    AudioManager.PlayCapture();

                    RecordAnalysisPly($"{botName} dùng thẻ [{botHeldCard.Name}]");
                    ShowCardActivationBroadcast(botName, botHeldCard, cardResult.Description);
                    UpdateTurnStatusPanel($"📢 {botName.ToUpper()} DÙNG: {botHeldCard.Name.ToUpper()}", cardResult.Description);
                    AppendSystemLog($"[🃏 Bot dùng: {botHeldCard.Name} (C{botHeldCard.Tier})]");

                    if (_gameStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
                    {
                        _isAiThinking = false;
                        _clockTimer?.Stop();
                        AudioManager.PlayGameOver();
                        RefreshTurnBannerAfterMove();
                        if (_gameStatus == GameStatus.Checkmate)
                        {
                            PieceColor winnerSide = humanStatusAfterCard == GameStatus.Checkmate ? _botColor : _humanColor;
                            ConcludeMatch(winnerSide, $"Chiếu bí! {GetPlayerName(winnerSide)} đã giành chiến thắng.", isDraw: false);
                        }
                        else
                        {
                            ConcludeMatch(null, "Trận đấu kết thúc với tỷ số hòa!", isDraw: true);
                        }
                        return;
                    }

                    await Task.Delay(1200);
                    if (this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                    {
                        _isAiThinking = false;
                        return;
                    }
                }
            }

            await ExecuteSingleBotMoveAsync(isOpeningFirstMove);

            bool botExtra = _botColor == PieceColor.White ? _whiteExtraTurnActive : _blackExtraTurnActive;
            if (botExtra && !this.IsDisposed && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                if (_botColor == PieceColor.White) _whiteExtraTurnActive = false;
                else _blackExtraTurnActive = false;

                BoardAnalyzer.SetBoardCurrentTurn(_board, _botColor);
                UpdateTurnStatusPanel($"⏳ {botName.ToUpper()} — LƯỢT ĐI KÉP!", "Đối thủ được đi thêm 1 nước liên tiếp...");
                await Task.Delay(750);
                if (!this.IsDisposed && _gameStatus is GameStatus.Playing or GameStatus.Check)
                {
                    await ExecuteSingleBotMoveAsync(isOpeningFirstMove: false);
                }
            }

            _isAiThinking = false;
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();

            if (!this.IsDisposed && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                RefreshTurnBannerAfterMove();
                if (!string.IsNullOrEmpty(_pendingBotDrawNotice))
                {
                    lblTurnSub.Text = _pendingBotDrawNotice;
                }
            }
        }

        private async Task ExecuteSingleBotMoveAsync(bool isOpeningFirstMove)
        {
            int thinkDelayMs = ComputeBotThinkDelayMs(isOpeningFirstMove);
            int skillTier = GetEffectiveBotSkillTier();
            int botOwnMoves = _botColor == PieceColor.White ? _whiteMovesCount : _blackMovesCount;

            var thinkDelayTask = Task.Delay(thinkDelayMs);
            // Bot cấp cao nghĩ tới vài giây -> chạy ở luồng nền (Task.Run) để cửa sổ game không bị đứng
            var gameStatus = _gameStatus;
            int snapshotsCount = _moveSnapshots.Count;
            var nuocTrenBanNhap = await Task.Run(() => BotMoveSelector.SelectBotMove(
                BoardAnalyzer.CloneBoardForSimulation(_board),  // AI tính trên bản nháp
                _aiSolver,
                _botColor,
                skillTier,
                _botPersona,
                gameStatus,
                snapshotsCount,
                botOwnMoves));

            await thinkDelayTask;

            if (this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                return;

            // Tìm nước giống hệt trên bàn cờ thật (cùng ô đi, ô đến, quân phong cấp)
            var aiMove = nuocTrenBanNhap == null ? null : _board.GetAllValidMoves(_botColor)
                .FirstOrDefault(m => m.From == nuocTrenBanNhap.From
                                  && m.To == nuocTrenBanNhap.To
                                  && m.PromotionType == nuocTrenBanNhap.PromotionType);

            if (aiMove != null)
            {
                ThucHienNuocDi(aiMove);
                TryTriggerTwentyTotalMovesDraft();
            }
        }

        private int GetEffectiveBotSkillTier()
        {
            if (_isPracticeMode)
                return Math.Clamp(_practiceLevel, 1, 10);

            return _config.Difficulty switch
            {
                BotDifficulty.Easy => 3,
                BotDifficulty.Medium => 5,
                _ => 8
            };
        }

        private int ComputeBotThinkDelayMs(bool isOpeningFirstMove)
        {
            if (_isPracticeMode) return Random.Shared.Next(550, 950);
            if (isOpeningFirstMove) return Random.Shared.Next(800, 1300);
            if (_gameStatus == GameStatus.Check) return Random.Shared.Next(900, 1500);
            if (_moveNotations.Count <= 20) return Random.Shared.Next(900, 1700);
            return Random.Shared.Next(800, 1500);
        }

        private async void BtnHint_Click(object? sender, EventArgs e)
        {
            if (_isAnalysisMode || _isAiThinking) return;
            if (!_isLocalPvP && _board.CurrentTurn != _humanColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            PieceColor targetSide = ActiveControlColor;
            _isAiThinking = true;
            UpdateUndoButtonState();
            btnHint.Enabled = false;
            btnHint.Text = "⏳ Đang phân tích...";

            // Nghĩ ở luồng nền (cửa sổ không bị đứng), lâu hơn và không giới hạn độ sâu 6 nữa
            _hintMove = await Task.Run(() => _aiSolver.FindBestMoveTimed(BoardAnalyzer.CloneBoardForSimulation(_board),, targetSide, timeLimitMs: 5000, maxDepth: 30));

            _isAiThinking = false;
            UpdateUndoButtonState();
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
                capturedType = PieceType.Pawn;

            if (capturedType != null)
            {
                if (moverColor == PieceColor.White) _capturedByWhite.Add(capturedType.Value);
                else _capturedByBlack.Add(capturedType.Value);
            }

            string notation = BoardAnalyzer.BuildMoveNotation(movingPiece, move, capturedType != null);

            _board.ApplyMove(move);
            _totalPliesCount++;
            if (moverColor == PieceColor.White) _whiteMovesCount++;
            else _blackMovesCount++;

            if (!_isUnlimitedTime && _incrementSeconds > 0)
            {
                if (moverColor == PieceColor.White) _whiteSeconds += _incrementSeconds;
                else _blackSeconds += _incrementSeconds;
                UpdateClockLabels();
            }

            _lastMove = move;
            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);

            if (_gameStatus == GameStatus.Checkmate) notation += "#";
            else if (_gameStatus == GameStatus.Check) notation += "+";

            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? BoardAnalyzer.FindKingPosition(_board, _board.CurrentTurn)
                : null;

            CapNhatGiaoDienBanCo();
            pnlBoardGrid.Update();

            if (_gameStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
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

            _moveSnapshots.Add(new MoveHistorySnapshot
            {
                Command = move,
                MoverColor = moverColor,
                CapturedType = capturedType,
                Notation = notation
            });

            RecordAnalysisPly($"Sau nước {_totalPliesCount}: {notation}");
            AppendMoveNotation(moverColor, notation);
            UpdateCapturedDisplays();
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();
            RefreshTurnBannerAfterMove();

            if (_gameStatus == GameStatus.Checkmate)
            {
                PieceColor winnerSide = _board.CurrentTurn == PieceColor.White ? PieceColor.Black : PieceColor.White;
                string winnerName = GetPlayerName(winnerSide);
                ConcludeMatch(
                    winnerSide: winnerSide,
                    reason: $"Chiếu bí! {winnerName} ({GetSideVietnamese(winnerSide)}) giành chiến thắng.",
                    isDraw: false);
            }
            else if (_gameStatus is GameStatus.Stalemate or GameStatus.Draw)
            {
                ConcludeMatch(
                    winnerSide: null,
                    reason: "Trận đấu kết thúc với tỷ số hòa!",
                    isDraw: true);
            }
        }

        private void HandleResign()
        {
            if (_isAnalysisMode || _gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            PieceColor resigningSide = _isLocalPvP ? _board.CurrentTurn : _humanColor;
            PieceColor winnerSide = resigningSide == PieceColor.White ? PieceColor.Black : PieceColor.White;
            string resignerName = GetPlayerName(resigningSide);

            bool confirmed = GameModalDialogs.ShowGameDialog(
                owner: this.FindForm(),
                title: "Xác nhận đầu hàng",
                message: $"{resignerName} ({GetSideVietnamese(resigningSide)}) có chắc chắn muốn đầu hàng ván đấu này không?",
                isConfirm: true,
                confirmText: "Đầu hàng",
                cancelText: "Tiếp tục chơi",
                isDanger: true
            );
            if (!confirmed) return;

            _gameStatus = GameStatus.Checkmate;
            _clockTimer?.Stop();
            AudioManager.PlayGameOver();
            UpdateTurnStatusPanel($"⚑ {resignerName.ToUpper()} ĐÃ ĐẦU HÀNG", $"{GetPlayerName(winnerSide)} giành chiến thắng ván đấu.");
            pnlBottomPlayerCard.Invalidate();
            pnlTopPlayerCard.Invalidate();

            ConcludeMatch(
                winnerSide: winnerSide,
                reason: $"{resignerName} đã đầu hàng. {GetPlayerName(winnerSide)} giành chiến thắng.",
                isDraw: false);
        }

        private void ConfirmAndLeaveMatch()
        {
            if (!_isAnalysisMode && (_gameStatus is GameStatus.Playing or GameStatus.Check))
            {
                bool confirmed = GameModalDialogs.ShowGameDialog(
                    owner: this.FindForm(),
                    title: "Rời khỏi trận đấu",
                    message: "Ván đấu vẫn đang diễn ra. Bạn có chắc chắn muốn thoát khỏi bàn cờ không?",
                    isConfirm: true,
                    confirmText: "Rời trận",
                    cancelText: "Ở lại trận",
                    isDanger: false
                );

                if (!confirmed) return;
            }

            ExitRoomToPreviousView();
        }

        private void ConcludeMatch(PieceColor? winnerSide, string reason, bool isDraw)
        {
            if (_matchConcluded) return;
            _matchConcluded = true;

            _clockTimer?.Stop();

            var summary = MatchRecordService.BuildAndRecordMatch(new MatchCompletionInput
            {
                Config = _config,
                RoomHeaderTitle = _roomHeaderTitle,
                TimeControlText = _timeControlText,
                IsLocalPvP = _isLocalPvP,
                IsPracticeMode = _isPracticeMode,
                IsUnlimitedTime = _isUnlimitedTime,
                PracticeLevel = _practiceLevel,
                UndoUsedCount = _undoUsedCount,
                HumanColor = _humanColor,
                WinnerSide = winnerSide,
                Reason = reason,
                IsDraw = isDraw,
                WhiteDisplayName = _whiteDisplayName,
                BlackDisplayName = _blackDisplayName,
                WhiteMovesCount = _whiteMovesCount,
                BlackMovesCount = _blackMovesCount,
                WhiteSeconds = _whiteSeconds,
                BlackSeconds = _blackSeconds,
                CapturedByWhite = _capturedByWhite,
                CapturedByBlack = _capturedByBlack,
                PlyEvalHistory = _plyEvalHistory,
                MoveNotations = _moveNotations,
                TotalPliesCount = _totalPliesCount,
                TurnCounter = _turnCounter,
                MatchStartedAt = _matchStartedAt
            });

            LastCompletedMatchSummary = summary;
            MatchRecorded?.Invoke(summary);

            using var resultForm = new GameResultForm(summary);
            var owner = this.FindForm();
            if (owner != null)
                resultForm.ShowDialog(owner);
            else
                resultForm.ShowDialog();

            switch (resultForm.SelectedAction)
            {
                case PostMatchAction.Rematch:
                    _clockTimer?.Stop();
                    _broadcastTimer?.Stop();
                    if (this.FindForm() is INavigator nav)
                    {
                        nav.ShowGame(_config);
                    }
                    break;

                case PostMatchAction.AnalyzeMatch:
                    EnterPostMatchAnalysisMode();
                    break;

                default:
                    ExitRoomToPreviousView();
                    break;
            }
        }

        private void ExitRoomToPreviousView()
        {
            _clockTimer?.Stop();
            _broadcastTimer?.Stop();
            if (this.FindForm() is INavigator nav)
            {
                if (_config.Mode == GameMode.PracticeVsBot)
                    nav.ShowBotSelection();
                else if (_config.Mode is GameMode.ArcadeQuickBot or GameMode.ArcadeLocalRoom)
                    nav.ShowCasualRoom(isArcadeMode: true);
                else if (_config.Mode == GameMode.StandardLocalPvP)
                    nav.ShowCasualRoom(isArcadeMode: false);
                else
                    nav.ShowLobby();
            }
        }

        private void GameView_Load(object sender, EventArgs e)
        {
        }
    }
}