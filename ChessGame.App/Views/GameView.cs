using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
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

        private enum BotPlaystylePersona
        {
            ClassicBalanced,
            AggressiveAttacker,
            SolidPositional,
            FlankHypermodern
        }

        private enum TacticalCardEffect
        {
            // Cấp 1
            RevivePawn,
            PawnSprint,
            AllySwap,
            RetreatMinorPiece,

            // Cấp 2
            SmiteEnemyPawn,
            ReviveMinorPiece,
            KnightLeap,
            RoyalSwitch,

            // Cấp 3
            SnipeMajorMinor,
            PromoteToRook,
            SummonRook,
            AdjacentStrike,

            // Cấp 4
            InstantQueen,
            DoubleTurn,
            MeteorStrike,
            SummonQueen
        }

        private sealed class TacticalCard
        {
            public int CardId { get; init; }
            public int Tier { get; init; }
            public string TierName { get; init; } = string.Empty;
            public string Name { get; init; } = string.Empty;
            public string Symbol { get; init; } = "✦";
            public string Description { get; init; } = string.Empty;
            public Color AccentColor { get; init; }
            public TacticalCardEffect Effect { get; init; }
        }

        private static readonly TacticalCard[] CardTemplates =
        {
            // ==================== CẤP 1 • SƠ CẤP ====================
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Khiên Bảo Hộ", Symbol = "🛡",
                Description = "Dùng ngay: Triệu hồi lại 1 quân Tốt đồng minh vào ô trống trên hàng xuất phát.",
                AccentColor = Color.FromArgb(58, 132, 86), Effect = TacticalCardEffect.RevivePawn
            },
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Bước Nhảy Linh Hoạt", Symbol = "⏫",
                Description = "Chọn 1 quân Tốt của bạn có 2 ô trống phía trước để tiến thẳng 2 ô ngay lập tức.",
                AccentColor = Color.FromArgb(58, 132, 86), Effect = TacticalCardEffect.PawnSprint
            },
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Hoán Đổi Vị Trí", Symbol = "⇄",
                Description = "Chọn lần lượt 2 quân cờ đồng minh (trừ Vua) để hoán đổi vị trí cho nhau.",
                AccentColor = Color.FromArgb(58, 132, 86), Effect = TacticalCardEffect.AllySwap
            },
            new()
            {
                Tier = 1, TierName = "CẤP 1 • SƠ CẤP", Name = "Tái Triển Khai", Symbol = "↺",
                Description = "Chọn 1 Mã hoặc Tượng của bạn ở nửa sân đối phương để rút về hàng xuất phát.",
                AccentColor = Color.FromArgb(58, 132, 86), Effect = TacticalCardEffect.RetreatMinorPiece
            },

            // ==================== CẤP 2 • TRUNG CẤP ====================
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Tia Chớp Tiêu Diệt", Symbol = "⚡",
                Description = "Chọn 1 quân Tốt bất kỳ của đối thủ trên bàn cờ để loại bỏ ngay lập tức.",
                AccentColor = Color.FromArgb(44, 108, 174), Effect = TacticalCardEffect.SmiteEnemyPawn
            },
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Chiến Thuật Hồi Sinh", Symbol = "✚",
                Description = "Dùng ngay: Triệu hồi 1 quân Mã hoặc Tượng đồng minh vào ô trống hàng cuối.",
                AccentColor = Color.FromArgb(44, 108, 174), Effect = TacticalCardEffect.ReviveMinorPiece
            },
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Bước Nhảy Kỵ Sĩ", Symbol = "♞",
                Description = "Chọn 1 Xe hoặc Tượng của bạn, sau đó chọn ô nhảy hình chữ L như quân Mã.",
                AccentColor = Color.FromArgb(44, 108, 174), Effect = TacticalCardEffect.KnightLeap
            },
            new()
            {
                Tier = 2, TierName = "CẤP 2 • TRUNG CẤP", Name = "Dịch Chuyển Hoàng Gia", Symbol = "♔",
                Description = "Chọn 1 quân Xe đồng minh bất kỳ để hoán đổi vị trí trực tiếp với Vua của bạn.",
                AccentColor = Color.FromArgb(44, 108, 174), Effect = TacticalCardEffect.RoyalSwitch
            },

            // ==================== CẤP 3 • CAO CẤP ====================
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Ám Sát Tầm Xa", Symbol = "🎯",
                Description = "Chọn 1 quân Xe, Mã hoặc Tượng của đối thủ để tiêu diệt ngay lập tức.",
                AccentColor = Color.FromArgb(146, 78, 176), Effect = TacticalCardEffect.SnipeMajorMinor
            },
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Thăng Cấp Chiến Xa", Symbol = "♜",
                Description = "Chọn 1 quân Tốt của bạn trên bàn cờ để phong cấp thành quân Xe ngay lập tức.",
                AccentColor = Color.FromArgb(146, 78, 176), Effect = TacticalCardEffect.PromoteToRook
            },
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Triệu Hồi Chiến Xa", Symbol = "🏰",
                Description = "Dùng ngay: Triệu hồi 1 quân Xe đồng minh vào ô trống trên hàng xuất phát.",
                AccentColor = Color.FromArgb(146, 78, 176), Effect = TacticalCardEffect.SummonRook
            },
            new()
            {
                Tier = 3, TierName = "CẤP 3 • CAO CẤP", Name = "Xung Kích Cận Chiến", Symbol = "⚔",
                Description = "Chọn 1 Tốt đối thủ đang đứng kề cạnh Mã hoặc Tượng của bạn để tiêu diệt.",
                AccentColor = Color.FromArgb(146, 78, 176), Effect = TacticalCardEffect.AdjacentStrike
            },

            // ==================== CẤP 4 • TỐI THƯỢNG ====================
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Phong Hậu Tức Thì", Symbol = "♛",
                Description = "Chọn 1 quân Tốt bất kỳ của bạn trên bàn cờ để phong cấp thành Hậu ngay lập tức!",
                AccentColor = Color.FromArgb(182, 54, 54), Effect = TacticalCardEffect.InstantQueen
            },
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Lượt Đi Kép", Symbol = "⏳",
                Description = "Dùng ngay: Sau nước đi tiếp theo của bạn, bạn được đi thêm 1 nước liên tiếp!",
                AccentColor = Color.FromArgb(182, 54, 54), Effect = TacticalCardEffect.DoubleTurn
            },
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Thiên Thạch Hủy Diệt", Symbol = "☄",
                Description = "Chọn 1 quân cờ bất kỳ của đối thủ (trừ Vua và Hậu) để tiêu diệt ngay lập tức!",
                AccentColor = Color.FromArgb(182, 54, 54), Effect = TacticalCardEffect.MeteorStrike
            },
            new()
            {
                Tier = 4, TierName = "CẤP 4 • TỐI THƯỢNG", Name = "Hồi Sinh Nữ Hoàng", Symbol = "👑",
                Description = "Dùng ngay: Triệu hồi 1 quân Hậu đồng minh vào ô trống trên hàng xuất phát!",
                AccentColor = Color.FromArgb(182, 54, 54), Effect = TacticalCardEffect.SummonQueen
            }
        };

        private static readonly string[] PracticeTierTitles =
        {
            "",
            "Tập Sự",
            "Tập Sự Cao Cấp",
            "Người Chơi Mới",
            "Nghiệp Dư",
            "Bán Chuyên",
            "Kỳ Thủ CLB",
            "Kiện Tướng FIDE",
            "Kiện Tướng Quốc Tế",
            "Đại Kiện Tướng",
            "Siêu AI Vô Địch"
        };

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

        // Bộ bài 52 lá & trạng thái thẻ theo từng phe (Trắng / Đen)
        private readonly List<TacticalCard> _arcadeDeck = new();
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

        // Trạng thái chọn mục tiêu khi kích hoạt thẻ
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

        // Trạng thái chế độ Phân tích ván đấu sau trận
        private bool _isAnalysisMode = false;
        private int _analysisPlyIndex = 0;
        private bool _suppressHistorySelectionEvent = false;

        // Đồng hồ ván đấu theo phe Trắng / Đen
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

        // Bảng công khai thẻ bài khi kích hoạt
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

        // Khung công cụ Phân tích ván đấu sau trận
        private Panel? pnlAnalysisBox;
        private Label? lblAnalysisInfo;
        private Button? btnAnaFirst;
        private Button? btnAnaPrev;
        private Button? btnAnaNext;
        private Button? btnAnaLast;
        private Button? btnAnaBestMove;

        // Khung hiển thị Thẻ bài đang giữ (Chế độ Giải trí 52 thẻ)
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

            var currentUser = LoginView.CurrentAccount;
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
                    ? $"AI Cấp {_practiceLevel:D2} • {PracticeTierTitles[_practiceLevel]}"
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
            _timeControlText = _isUnlimitedTime
                ? "Tự do"
                : $"{_config.InitialMinutes}+{_config.IncrementSeconds}";

            _whiteSeconds = _isUnlimitedTime ? 0 : _config.InitialMinutes * 60;
            _blackSeconds = _whiteSeconds;
            _incrementSeconds = Math.Max(0, _config.IncrementSeconds);

            _roomHeaderTitle = _config.Mode switch
            {
                GameMode.StandardLocalPvP => "ĐẤU THƯỜNG • 1VS1 CÙNG MÁY",
                GameMode.ArcadeLocalRoom => "ĐẤU GIẢI TRÍ 52 THẺ • PHÒNG 1VS1",
                GameMode.ArcadeQuickBot => "ĐẤU GIẢI TRÍ 52 THẺ • VS BOT",
                GameMode.PracticeVsBot => $"ĐẤU LUYỆN AI • CẤP {_practiceLevel:D2} - {PracticeTierTitles[_practiceLevel].ToUpper()}",
                _ => "CỜ VUA TIÊU CHUẨN"
            };

            var personas = Enum.GetValues<BotPlaystylePersona>();
            _botPersona = personas[Random.Shared.Next(personas.Length)];

            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = LoginView.LoadBackgroundImage();

            if (_isEntertainmentMode)
            {
                Build52CardDeck();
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
        private PieceColor PassiveControlColor => ActiveControlColor == PieceColor.White ? PieceColor.Black : PieceColor.White;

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
            if (color == PieceColor.White)
                _whiteHeldCard = card;
            else
                _blackHeldCard = card;
        }

        private bool IsCardHidden(PieceColor color) =>
            color == PieceColor.White ? _whiteCardHidden : _blackCardHidden;

        private void SetCardHidden(PieceColor color, bool hidden)
        {
            if (color == PieceColor.White)
                _whiteCardHidden = hidden;
            else
                _blackCardHidden = hidden;
        }

        private void ResetAnalysisTimeline()
        {
            _plyEvalHistory.Clear();
            _analysisTimeline.Clear();
            _historyLineEndPly.Clear();

            double initEval = EvaluateBoardPositionScore(_board);
            _plyEvalHistory.Add(initEval);
            _analysisTimeline.Add(new AnalysisPlySnapshot
            {
                Board = CloneBoardForSimulation(_board),
                LastMove = null,
                CapturedByWhite = new List<PieceType>(),
                CapturedByBlack = new List<PieceType>(),
                Description = "Thế cờ xuất phát",
                EvalScore = initEval
            });
        }

        private void RecordAnalysisPly(string description)
        {
            double evalNow = EvaluateBoardPositionScore(_board);
            _plyEvalHistory.Add(evalNow);
            _analysisTimeline.Add(new AnalysisPlySnapshot
            {
                Board = CloneBoardForSimulation(_board),
                LastMove = _lastMove,
                CapturedByWhite = new List<PieceType>(_capturedByWhite),
                CapturedByBlack = new List<PieceType>(_capturedByBlack),
                Description = description,
                EvalScore = evalNow
            });
        }

        private void Build52CardDeck()
        {
            _arcadeDeck.Clear();
            int cardId = 1;
            for (int tier = 1; tier <= 4; tier++)
            {
                var templates = CardTemplates.Where(t => t.Tier == tier).ToArray();
                for (int i = 0; i < templates.Length; i++)
                {
                    int copies = (i == 0) ? 4 : 3;
                    for (int c = 0; c < copies; c++)
                    {
                        var tpl = templates[i];
                        _arcadeDeck.Add(new TacticalCard
                        {
                            CardId = cardId++,
                            Tier = tpl.Tier,
                            TierName = tpl.TierName,
                            Name = tpl.Name,
                            Symbol = tpl.Symbol,
                            Description = tpl.Description,
                            AccentColor = tpl.AccentColor,
                            Effect = tpl.Effect
                        });
                    }
                }
            }
        }

        private TacticalCard[] DrawThreeDistinctCardsForTier(int tier)
        {
            var availableInTier = _arcadeDeck.Where(c => c.Tier == tier).ToList();
            if (availableInTier.Select(c => c.Effect).Distinct().Count() < 3)
            {
                int nextId = _arcadeDeck.Count + 1;
                foreach (var tpl in CardTemplates.Where(t => t.Tier == tier))
                {
                    for (int c = 0; c < 3; c++)
                    {
                        _arcadeDeck.Add(new TacticalCard
                        {
                            CardId = nextId++,
                            Tier = tpl.Tier,
                            TierName = tpl.TierName,
                            Name = tpl.Name,
                            Symbol = tpl.Symbol,
                            Description = tpl.Description,
                            AccentColor = tpl.AccentColor,
                            Effect = tpl.Effect
                        });
                    }
                }
                availableInTier = _arcadeDeck.Where(c => c.Tier == tier).ToList();
            }

            var picked = availableInTier
                .OrderBy(_ => Random.Shared.Next())
                .GroupBy(c => c.Effect)
                .Select(g => g.First())
                .Take(3)
                .ToArray();

            foreach (var card in picked)
            {
                _arcadeDeck.Remove(card);
            }

            return picked;
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (this.Parent != null && !this.IsDisposed)
            {
                CapNhatGiaoDienBanCo();
            }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (this.Visible && !this.IsDisposed)
            {
                CapNhatGiaoDienBanCo();
            }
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
                Size = new Size(640, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblMatchTitle);

            string modeTag = _isEntertainmentMode
                ? $"♠ Bộ bài {_arcadeDeck.Count}/52"
                : (_isLocalPvP ? "👥 1vs1 Cùng máy" : "🤖 Đấu với AI");

            lblMatchBadge = new Label
            {
                Text = $"{modeTag}   •   ⏱ {_timeControlText}",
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

            // 2a. Thẻ thông tin người chơi phía trên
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
                    Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                    Size = new Size(134, 32),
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
                        ? topCard.AccentColor
                        : Color.FromArgb(80, ThemeManager.Primary);
                    using var pen = new Pen(borderCol, topCard != null ? 1.8f : 1f);
                    e.Graphics.DrawRectangle(pen, 1, 1, lblTopPlayerCardBadge.Width - 3, lblTopPlayerCardBadge.Height - 3);
                };
                pnlTopPlayerCard.Controls.Add(lblTopPlayerCardBadge);
            }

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

            // 2b-bis. Bảng công khai thẻ bài khi kích hoạt
            if (_isEntertainmentMode)
            {
                pnlCardBroadcast = new Panel
                {
                    Size = new Size(440, 74),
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
                    Font = new Font("Consolas", 8.2f, FontStyle.Bold),
                    Location = new Point(16, 6),
                    Size = new Size(412, 18),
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
                    Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                    Location = new Point(16, 24),
                    Size = new Size(412, 24),
                    TextAlign = ContentAlignment.MiddleLeft,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(38, 30, 22),
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                lblBroadcastCardTitle.Click += (s, e) => pnlCardBroadcast.Visible = false;
                pnlCardBroadcast.Controls.Add(lblBroadcastCardTitle);

                lblBroadcastDetail = new Label
                {
                    Text = "",
                    Font = new Font("Segoe UI", 8.6f),
                    Location = new Point(16, 48),
                    Size = new Size(412, 20),
                    TextAlign = ContentAlignment.MiddleLeft,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(74, 62, 48),
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                lblBroadcastDetail.Click += (s, e) => pnlCardBroadcast.Visible = false;
                pnlCardBroadcast.Controls.Add(lblBroadcastDetail);

                pnlBoardFrame.Controls.Add(pnlCardBroadcast);
                pnlCardBroadcast.BringToFront();
            }

            // 2c. Thẻ thông tin người chơi phía dưới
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

            // 3. CỘT PHẢI: BẢNG TRẠNG THÁI, BIÊN BẢN NƯỚC ĐI, THẺ BÀI & NÚT THAO TÁC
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
                Text = $"●  LƯỢT {GetPlayerName(PieceColor.White).ToUpper()}",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                Location = new Point(12, 10),
                Size = new Size(344, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTurnBanner.Controls.Add(lblTurnStatus);

            lblTurnSub = new Label
            {
                Text = "Chọn quân cờ Trắng để bắt đầu nước đi",
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(12, 38),
                Size = new Size(344, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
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

            // Khung công cụ Phân tích ván đấu sau trận (ẩn trong lúc đang đấu)
            pnlAnalysisBox = new Panel
            {
                Height = allowBestMoveAnalysis ? 114 : 76,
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
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Location = new Point(12, 8),
                Size = new Size(340, 22),
                TextAlign = ContentAlignment.MiddleCenter,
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
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Height = 34,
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

            // Khung THẺ BÀI ĐANG GIỮ (Chế độ Giải Trí 52 Thẻ)
            if (_isEntertainmentMode)
            {
                pnlHeldCardBox = new Panel
                {
                    Height = 104,
                    Tag = "sidebar"
                };
                SetRoundedRegion(pnlHeldCardBox, 14);
                pnlHeldCardBox.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    var activeCard = GetHeldCard(ActiveControlColor);
                    Color borderCol = activeCard != null ? activeCard.AccentColor : Color.FromArgb(70, ThemeManager.Primary);
                    using var pen = new Pen(borderCol, activeCard != null ? 2f : 1.2f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnlHeldCardBox.Width - 3, pnlHeldCardBox.Height - 3);
                };
                pnlSideCard.Controls.Add(pnlHeldCardBox);

                lblHeldCardTier = new Label
                {
                    Text = "THẺ BÀI (MỐC 20 NƯỚC • CẤP 1)",
                    Font = new Font("Consolas", 7.8f, FontStyle.Bold),
                    Location = new Point(12, 8),
                    Size = new Size(240, 20),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };
                pnlHeldCardBox.Controls.Add(lblHeldCardTier);

                btnToggleCardPrivacy = new Button
                {
                    Text = "👁 Hiện",
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    Size = new Size(78, 24),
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
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    Location = new Point(12, 32),
                    Size = new Size(340, 24),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Tag = "primary"
                };
                pnlHeldCardBox.Controls.Add(lblHeldCardName);

                btnUseHeldCard = new Button
                {
                    Text = "Rút thẻ ở mốc 20 nước tổng",
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                    Location = new Point(12, 62),
                    Size = new Size(340, 34),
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
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Height = 40,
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
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    Height = 38,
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
                Height = 54,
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

            lblSubOut = new Label
            {
                Text = subInfo,
                Font = new Font("Segoe UI", 8.6f),
                Location = new Point(62, 27),
                Size = new Size(360, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            strip.Controls.Add(lblSubOut);

            int initSec = stripColorSide == PieceColor.White ? _whiteSeconds : _blackSeconds;
            string initialClockText = _isUnlimitedTime ? "∞" : FormatClock(initSec);
            var clockLabel = new Label
            {
                Text = initialClockText,
                Font = new Font("Consolas", 14f, FontStyle.Bold),
                Size = new Size(94, 36),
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

        private void ShowCardActivationBroadcast(string actorTitle, TacticalCard card, string detailMessage)
        {
            if (pnlCardBroadcast == null || lblBroadcastHeader == null || lblBroadcastCardTitle == null || lblBroadcastDetail == null)
                return;

            _broadcastAccent = card.AccentColor;
            lblBroadcastHeader.Text = $"📢 CÔNG KHAI THẺ BÀI • {actorTitle.ToUpper()}";
            lblBroadcastHeader.ForeColor = card.AccentColor;

            lblBroadcastCardTitle.Text = $"{card.Symbol} {card.Name}  ({card.TierName})";
            lblBroadcastDetail.Text = detailMessage;

            if (pnlBoardFrame != null)
            {
                int boxW = Math.Min(460, Math.Max(320, pnlBoardFrame.Width - 28));
                pnlCardBroadcast.Bounds = new Rectangle((pnlBoardFrame.Width - boxW) / 2, 14, boxW, 74);
                lblBroadcastHeader.Width = boxW - 26;
                lblBroadcastCardTitle.Width = boxW - 26;
                lblBroadcastDetail.Width = boxW - 26;
            }

            pnlCardBroadcast.Visible = true;
            pnlCardBroadcast.BringToFront();
            pnlCardBroadcast.Invalidate();

            _broadcastTimer?.Stop();
            _broadcastTimer ??= new System.Windows.Forms.Timer { Interval = 3200 };
            _broadcastTimer.Tick -= OnBroadcastTimerTick;
            _broadcastTimer.Tick += OnBroadcastTimerTick;
            _broadcastTimer.Start();
        }

        private void OnBroadcastTimerTick(object? sender, EventArgs e)
        {
            _broadcastTimer?.Stop();
            if (pnlCardBroadcast != null && !pnlCardBroadcast.IsDisposed)
            {
                pnlCardBroadcast.Visible = false;
            }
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

            if (_board.CurrentTurn == PieceColor.White)
            {
                if (_whiteSeconds > 0) _whiteSeconds--;
                UpdateClockLabels();
                if (_whiteSeconds == 0)
                {
                    _gameStatus = GameStatus.Checkmate;
                    _clockTimer?.Stop();
                    AudioManager.PlayGameOver();
                    UpdateTurnStatusPanel($"⌛ HẾT GIỜ! {_blackDisplayName.ToUpper()} THẮNG", $"{_whiteDisplayName} đã hết thời gian suy nghĩ.");
                    ConcludeMatch(
                        winnerSide: PieceColor.Black,
                        reason: $"Hết giờ! {_blackDisplayName} giành chiến thắng ván đấu.",
                        isDraw: false);
                }
            }
            else
            {
                if (_blackSeconds > 0) _blackSeconds--;
                UpdateClockLabels();
                if (_blackSeconds == 0)
                {
                    _gameStatus = GameStatus.Checkmate;
                    _clockTimer?.Stop();
                    AudioManager.PlayGameOver();
                    UpdateTurnStatusPanel($"⌛ HẾT GIỜ! {_whiteDisplayName.ToUpper()} THẮNG", $"{_blackDisplayName} đã hết thời gian suy nghĩ.");
                    ConcludeMatch(
                        winnerSide: PieceColor.White,
                        reason: $"Hết giờ! {_whiteDisplayName} giành chiến thắng ván đấu.",
                        isDraw: false);
                }
            }
        }

        private void UpdateClockLabels()
        {
            if (_isUnlimitedTime)
            {
                lblBottomPlayerClock.Text = "∞";
                lblTopPlayerClock.Text = "∞";
                return;
            }

            int bottomSec = BottomStripColor == PieceColor.White ? _whiteSeconds : _blackSeconds;
            int topSec = TopStripColor == PieceColor.White ? _whiteSeconds : _blackSeconds;
            lblBottomPlayerClock.Text = FormatClock(bottomSec);
            lblTopPlayerClock.Text = FormatClock(topSec);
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

            if (_isTargetingCard && _cardHighlightSquares.Contains(pos))
            {
                int ringInset = 5;
                var activeCard = GetHeldCard(_targetingCasterColor);
                Color ringColor = activeCard?.AccentColor ?? Color.FromArgb(182, 54, 54);
                using var ringPen = new Pen(ringColor, 3.6f);
                g.DrawEllipse(ringPen, ringInset, ringInset, btn.Width - ringInset * 2, btn.Height - ringInset * 2);
                return;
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
            if (_isAnalysisMode || _isAiThinking) return;
            if (!_isLocalPvP && _board.CurrentTurn != _humanColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (sender is not Button btn || btn.Tag is not Position clickedPos) return;

            PieceColor moverSide = ActiveControlColor;

            // 1. Nếu đang chọn mục tiêu cho Thẻ Bài Chiến Thuật
            if (_isTargetingCard && GetHeldCard(_targetingCasterColor) != null)
            {
                HandleCardTargetSquareClick(clickedPos);
                if (!_isLocalPvP && _gameStatus is GameStatus.Playing or GameStatus.Check && _board.CurrentTurn == _botColor)
                {
                    await ChoDoiThuDi();
                }
                return;
            }

            // 2. Thực hiện nước đi cờ bình thường
            var chosenMove = _currentValidMoves.FirstOrDefault(m => m.To == clickedPos);
            if (chosenMove != null)
            {
                if (_enableBlunderWarning && ShouldWarnBlunderMove(chosenMove, moverSide))
                {
                    bool proceed = ShowGameDialog(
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

                // Kiểm tra mốc mỗi 20 nước tổng trên bàn cờ (20, 40, 60, 80) ở Chế độ Giải Trí
                TryTriggerTwentyTotalMovesDraft();

                if (consumeExtraTurn && _gameStatus is GameStatus.Playing or GameStatus.Check)
                {
                    SetBoardCurrentTurn(_board, moverSide);
                    RefreshTurnBannerAfterMove();
                    UpdateHeldCardUI();
                    UpdateTurnStatusPanel($"⏳ {GetPlayerName(moverSide).ToUpper()} — LƯỢT ĐI KÉP!", "Được đi thêm 1 nước liên tiếp!");
                    return;
                }

                // Tự động xoay bàn cờ trong chế độ 1vs1 nếu người chơi bật tùy chọn này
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

        private bool ShouldWarnBlunderMove(MoveCommand move, PieceColor moverSide)
        {
            var mover = _board.GetPieceAt(move.From);
            if (mover == null || mover.Type is PieceType.Pawn or PieceType.King) return false;

            int moverVal = GetPiecePoint(mover.Type);
            var target = _board.GetPieceAt(move.To);
            int targetVal = target != null ? GetPiecePoint(target.Type) : 0;

            if (targetVal >= moverVal) return false;

            PieceColor enemySide = moverSide == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var sim = CloneBoardForSimulation(_board);
            var simMove = sim.GetAllValidMoves(moverSide).FirstOrDefault(m => m.From == move.From && m.To == move.To && m.PromotionType == move.PromotionType);
            if (simMove == null) return false;
            sim.ApplyMove(simMove);

            return IsSquareDefendedByColor(sim, move.To, enemySide) && (moverVal - targetVal >= 3);
        }

        private static void SetBoardCurrentTurn(BoardState board, PieceColor turn)
        {
            var prop = typeof(BoardState).GetProperty(nameof(BoardState.CurrentTurn));
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(board, turn);
                return;
            }

            var backingField = typeof(BoardState).GetField(
                $"<{nameof(BoardState.CurrentTurn)}>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            backingField?.SetValue(board, turn);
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

            // 1. Nếu đang ở Chế độ Giải Trí và Bot đang giữ thẻ bài, Bot đánh giá kích hoạt thẻ
            if (_isEntertainmentMode && GetHeldCard(_botColor) != null && _gameStatus == GameStatus.Playing)
            {
                _botCardHeldTurns++;
                if (TryActivateBotHeldCard(out TacticalCard? usedCard, out string effectDesc) && usedCard != null)
                {
                    UpdateTopCardBadgeUI();
                    UpdateCapturedDisplays();

                    var humanStatusAfterCard = RuleEngine.EvaluateGameStatus(_board, _humanColor);
                    var botStatusAfterCard = RuleEngine.EvaluateGameStatus(_board, _botColor);

                    if (humanStatusAfterCard is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
                    {
                        _gameStatus = humanStatusAfterCard;
                        _checkedKingPos = humanStatusAfterCard == GameStatus.Checkmate ? FindKingPosition(_humanColor) : null;
                    }
                    else if (botStatusAfterCard is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
                    {
                        _gameStatus = botStatusAfterCard;
                        _checkedKingPos = botStatusAfterCard == GameStatus.Checkmate ? FindKingPosition(_botColor) : null;
                    }
                    else if (humanStatusAfterCard == GameStatus.Check)
                    {
                        _gameStatus = GameStatus.Playing;
                        _checkedKingPos = FindKingPosition(_humanColor);
                    }
                    else if (botStatusAfterCard == GameStatus.Check)
                    {
                        _gameStatus = GameStatus.Check;
                        _checkedKingPos = FindKingPosition(_botColor);
                    }
                    else
                    {
                        _gameStatus = GameStatus.Playing;
                        _checkedKingPos = null;
                    }

                    CapNhatGiaoDienBanCo();
                    pnlBoardGrid.Update();
                    AudioManager.PlayCapture();

                    RecordAnalysisPly($"{botName} dùng thẻ [{usedCard.Name}]");
                    ShowCardActivationBroadcast(botName, usedCard, effectDesc);
                    UpdateTurnStatusPanel($"📢 {botName.ToUpper()} DÙNG: {usedCard.Name.ToUpper()}", effectDesc);
                    AppendSystemLog($"[🃏 Bot dùng: {usedCard.Name} (C{usedCard.Tier})]");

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

            // 2. Bot thực hiện nước đi cờ
            await ExecuteSingleBotMoveAsync(isOpeningFirstMove);

            // 3. Nếu Bot kích hoạt thẻ Lượt Đi Kép, Bot đi thêm 1 nước liên tiếp
            bool botExtra = _botColor == PieceColor.White ? _whiteExtraTurnActive : _blackExtraTurnActive;
            if (botExtra && !this.IsDisposed && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                if (_botColor == PieceColor.White) _whiteExtraTurnActive = false;
                else _blackExtraTurnActive = false;

                SetBoardCurrentTurn(_board, _botColor);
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

            var thinkDelayTask = Task.Delay(thinkDelayMs);
            var aiMove = SelectBotMoveByDifficulty();
            await thinkDelayTask;

            if (this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                return;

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

        private MoveCommand? SelectBotMoveByDifficulty()
        {
            var validMoves = _board.GetAllValidMoves(_botColor)
                .Where(m => m.PromotionType == null || m.PromotionType == PieceType.Queen)
                .ToList();

            if (validMoves.Count == 0) return null;
            if (validMoves.Count == 1) return validMoves[0];

            int skillTier = GetEffectiveBotSkillTier();

            if (_moveSnapshots.Count < 6 && _gameStatus == GameStatus.Playing)
            {
                var openingMove = PickVariedOpeningMove(validMoves, skillTier);
                if (openingMove != null && (skillTier < 3 || IsOpeningMoveSafe(openingMove)))
                    return openingMove;
            }

            MoveCommand? deepBestMove = null;
            if (skillTier >= 8)
                deepBestMove = _aiSolver.FindBestMove(_board, _botColor, depth: 3);
            else if (skillTier >= 5)
                deepBestMove = _aiSolver.FindBestMove(_board, _botColor, depth: 2);
            else if (skillTier >= 3)
                deepBestMove = _aiSolver.FindBestMove(_board, _botColor, depth: 1);

            int noiseAmplitude = skillTier switch
            {
                <= 2 => 220,
                <= 4 => 140,
                <= 6 => 75,
                <= 8 => 30,
                _ => 8
            };

            var scoredMoves = new List<(MoveCommand Move, int Score)>(validMoves.Count);
            foreach (var move in validMoves)
            {
                int score = EvaluateCandidateMoveWithPersona(move, skillTier);

                if (deepBestMove != null && move.From == deepBestMove.From && move.To == deepBestMove.To)
                {
                    int engineBonus = skillTier >= 8 ? 165 : (skillTier >= 5 ? 110 : 55);
                    score += engineBonus;
                }

                if (noiseAmplitude > 0)
                {
                    score += Random.Shared.Next(-noiseAmplitude, noiseAmplitude + 1);
                }

                scoredMoves.Add((move, score));
            }

            scoredMoves.Sort((a, b) => b.Score.CompareTo(a.Score));

            int candidatePoolSize = skillTier switch
            {
                <= 2 => Math.Min(5, scoredMoves.Count),
                <= 4 => Math.Min(4, scoredMoves.Count),
                <= 6 => Math.Min(3, scoredMoves.Count),
                <= 8 => Math.Min(2, scoredMoves.Count),
                _ => 1
            };

            if (candidatePoolSize == 1)
                return scoredMoves[0].Move;

            int[] weights = { 54, 26, 12, 5, 3 };
            int totalWeight = 0;
            for (int i = 0; i < candidatePoolSize; i++) totalWeight += weights[i];

            int roll = Random.Shared.Next(totalWeight);
            int acc = 0;
            for (int i = 0; i < candidatePoolSize; i++)
            {
                acc += weights[i];
                if (roll < acc)
                    return scoredMoves[i].Move;
            }

            return scoredMoves[0].Move;
        }

        private bool IsOpeningMoveSafe(MoveCommand bookMove)
        {
            var best = _aiSolver.FindBestMove(_board, _botColor, depth: 2);
            if (best == null) return true;

            int bookScore = _aiSolver.ScoreMove(_board, bookMove, _botColor, depth: 2);
            int bestScore = _aiSolver.ScoreMove(_board, best, _botColor, depth: 2);

            return bestScore - bookScore <= 60;
        }

        private MoveCommand? PickVariedOpeningMove(List<MoveCommand> validMoves, int skillTier)
        {
            var preferredUci = new List<(string uci, int weight)>();
            int botOwnMoves = _botColor == PieceColor.White ? _whiteMovesCount : _blackMovesCount;

            if (_botColor == PieceColor.White)
            {
                if (botOwnMoves == 0)
                {
                    if (skillTier <= 3)
                    {
                        preferredUci.Add(("e2e4", 30));
                        preferredUci.Add(("d2d4", 25));
                        preferredUci.Add(("g1f3", 15));
                        preferredUci.Add(("b1c3", 15));
                        preferredUci.Add(("a2a3", 8));
                        preferredUci.Add(("h2h3", 7));
                    }
                    else
                    {
                        switch (_botPersona)
                        {
                            case BotPlaystylePersona.AggressiveAttacker:
                                preferredUci.Add(("e2e4", 60));
                                preferredUci.Add(("d2d4", 25));
                                preferredUci.Add(("f2f4", 15));
                                break;
                            case BotPlaystylePersona.SolidPositional:
                                preferredUci.Add(("d2d4", 55));
                                preferredUci.Add(("c2c4", 25));
                                preferredUci.Add(("e2e4", 20));
                                break;
                            case BotPlaystylePersona.FlankHypermodern:
                                preferredUci.Add(("c2c4", 45));
                                preferredUci.Add(("g1f3", 35));
                                preferredUci.Add(("b2b3", 20));
                                break;
                            default:
                                preferredUci.Add(("e2e4", 42));
                                preferredUci.Add(("d2d4", 36));
                                preferredUci.Add(("c2c4", 12));
                                preferredUci.Add(("g1f3", 10));
                                break;
                        }
                    }
                }
                else
                {
                    preferredUci.Add(("g1f3", 25));
                    preferredUci.Add(("b1c3", 22));
                    preferredUci.Add(("f1c4", 20));
                    preferredUci.Add(("f1b5", 15));
                    preferredUci.Add(("c2c4", 18));
                    preferredUci.Add(("d2d4", 20));
                    preferredUci.Add(("e2e4", 20));
                }
            }
            else
            {
                if (botOwnMoves == 0)
                {
                    if (skillTier <= 3)
                    {
                        preferredUci.Add(("e7e5", 30));
                        preferredUci.Add(("d7d5", 25));
                        preferredUci.Add(("b8c6", 18));
                        preferredUci.Add(("g8f6", 15));
                        preferredUci.Add(("c7c6", 12));
                    }
                    else
                    {
                        switch (_botPersona)
                        {
                            case BotPlaystylePersona.AggressiveAttacker:
                                preferredUci.Add(("c7c5", 45));
                                preferredUci.Add(("e7e5", 35));
                                preferredUci.Add(("g8f6", 20));
                                break;
                            case BotPlaystylePersona.SolidPositional:
                                preferredUci.Add(("c7c6", 35));
                                preferredUci.Add(("e7e6", 35));
                                preferredUci.Add(("d7d5", 30));
                                break;
                            case BotPlaystylePersona.FlankHypermodern:
                                preferredUci.Add(("g8f6", 45));
                                preferredUci.Add(("d7d6", 30));
                                preferredUci.Add(("g7g6", 25));
                                break;
                            default:
                                preferredUci.Add(("e7e5", 32));
                                preferredUci.Add(("c7c5", 26));
                                preferredUci.Add(("d7d5", 24));
                                preferredUci.Add(("e7e6", 18));
                                break;
                        }
                    }
                }
                else
                {
                    preferredUci.Add(("g8f6", 26));
                    preferredUci.Add(("b8c6", 24));
                    preferredUci.Add(("e7e6", 18));
                    preferredUci.Add(("d7d5", 18));
                    preferredUci.Add(("f8e7", 15));
                    preferredUci.Add(("f8c5", 15));
                }
            }

            var matching = new List<(MoveCommand move, int weight)>();
            foreach (var (uci, w) in preferredUci)
            {
                var found = validMoves.FirstOrDefault(m => ToUci(m) == uci);
                if (found != null)
                    matching.Add((found, w));
            }

            if (matching.Count == 0) return null;

            int sum = matching.Sum(x => x.weight);
            int pick = Random.Shared.Next(sum);
            int cur = 0;
            foreach (var (move, w) in matching)
            {
                cur += w;
                if (pick < cur) return move;
            }
            return matching[0].move;
        }

        private static string ToUci(MoveCommand move)
        {
            var (fr, fc) = ResolveCoords(move.From);
            var (tr, tc) = ResolveCoords(move.To);
            return $"{(char)('a' + fc)}{8 - fr}{(char)('a' + tc)}{8 - tr}";
        }

        private int EvaluateCandidateMoveWithPersona(MoveCommand move, int skillTier)
        {
            int score = 0;
            var mover = _board.GetPieceAt(move.From);
            var target = _board.GetPieceAt(move.To);
            var (fromR, fromC) = ResolveCoords(move.From);
            var (toR, toC) = ResolveCoords(move.To);

            if (target != null)
            {
                int victimVal = GetPiecePoint(target.Type) * 100;
                int attackerVal = mover != null ? GetPiecePoint(mover.Type) * 100 : 100;
                score += victimVal;

                if (skillTier >= 4 && IsSquareDefendedByColor(_board, move.To, _humanColor))
                {
                    score -= (int)(attackerVal * 0.85);
                }
            }

            if (move.PromotionType != null)
                score += 750;

            if (skillTier >= 3)
            {
                var sim = CloneBoardForSimulation(_board);
                var simMove = sim.GetAllValidMoves(_botColor).FirstOrDefault(m => m.From == move.From && m.To == move.To && m.PromotionType == move.PromotionType);
                if (simMove == null) return score;
                sim.ApplyMove(simMove);

                var statusAfter = RuleEngine.EvaluateGameStatus(sim, _humanColor);
                if (statusAfter == GameStatus.Checkmate)
                    return 50000;
                if (statusAfter == GameStatus.Check)
                    score += _botPersona == BotPlaystylePersona.AggressiveAttacker ? 65 : 35;

                if (mover != null && target == null && IsSquareDefendedByColor(sim, move.To, _humanColor))
                {
                    int penaltyFactor = skillTier >= 6 ? 90 : 55;
                    score -= GetPiecePoint(mover.Type) * penaltyFactor;
                }
            }

            bool isCenter = (toR is 3 or 4) && (toC is 3 or 4);
            if (isCenter)
                score += _botPersona == BotPlaystylePersona.ClassicBalanced ? 34 : 18;

            if (mover != null)
            {
                if (mover.Type == PieceType.King && Math.Abs(toC - fromC) == 2)
                {
                    score += _botPersona == BotPlaystylePersona.SolidPositional ? 85 : 55;
                }

                int homeRow = _botColor == PieceColor.White ? 7 : 0;
                if ((mover.Type is PieceType.Knight or PieceType.Bishop) && fromR == homeRow && toR != homeRow)
                {
                    score += 32;
                }

                if (_botPersona == BotPlaystylePersona.AggressiveAttacker)
                {
                    int forwardGain = _botColor == PieceColor.White ? (fromR - toR) : (toR - fromR);
                    score += forwardGain * 10;
                }
            }

            return score;
        }

        private static BoardState CloneBoardForSimulation(BoardState source)
        {
            var copy = new BoardState();
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = source.GetPieceAt(pos);
                    copy.SetPieceAt(pos, p != null ? ClonePieceAt(p, pos) : null!);
                }
            }
            SetBoardCurrentTurn(copy, source.CurrentTurn);
            return copy;
        }

        private static bool IsSquareDefendedByColor(BoardState board, Position targetPos, PieceColor defenderColor)
        {
            var (tr, tc) = ResolveCoords(targetPos);

            int pawnAttackFromRow = defenderColor == PieceColor.White ? tr + 1 : tr - 1;
            if (pawnAttackFromRow >= 0 && pawnAttackFromRow <= 7)
            {
                foreach (int dc in new[] { -1, 1 })
                {
                    int pc = tc + dc;
                    if (pc >= 0 && pc <= 7)
                    {
                        var p = board.GetPieceAt(new Position(pawnAttackFromRow, pc));
                        if (p != null && p.Color == defenderColor && p.Type == PieceType.Pawn)
                            return true;
                    }
                }
            }

            int[,] kJumps = { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
            for (int i = 0; i < 8; i++)
            {
                int nr = tr + kJumps[i, 0], nc = tc + kJumps[i, 1];
                if (nr >= 0 && nr <= 7 && nc >= 0 && nc <= 7)
                {
                    var p = board.GetPieceAt(new Position(nr, nc));
                    if (p != null && p.Color == defenderColor && p.Type == PieceType.Knight)
                        return true;
                }
            }

            int[,] ortho = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
            for (int d = 0; d < 4; d++)
            {
                int nr = tr + ortho[d, 0], nc = tc + ortho[d, 1];
                while (nr >= 0 && nr <= 7 && nc >= 0 && nc <= 7)
                {
                    var p = board.GetPieceAt(new Position(nr, nc));
                    if (p != null)
                    {
                        if (p.Color == defenderColor && (p.Type is PieceType.Rook or PieceType.Queen))
                            return true;
                        break;
                    }
                    nr += ortho[d, 0];
                    nc += ortho[d, 1];
                }
            }

            int[,] diag = { { -1, -1 }, { -1, 1 }, { 1, -1 }, { 1, 1 } };
            for (int d = 0; d < 4; d++)
            {
                int nr = tr + diag[d, 0], nc = tc + diag[d, 1];
                while (nr >= 0 && nr <= 7 && nc >= 0 && nc <= 7)
                {
                    var p = board.GetPieceAt(new Position(nr, nc));
                    if (p != null)
                    {
                        if (p.Color == defenderColor && (p.Type is PieceType.Bishop or PieceType.Queen))
                            return true;
                        break;
                    }
                    nr += diag[d, 0];
                    nc += diag[d, 1];
                }
            }

            return false;
        }

        private int ComputeBotThinkDelayMs(bool isOpeningFirstMove)
        {
            if (_isPracticeMode)
                return Random.Shared.Next(550, 950);

            if (isOpeningFirstMove)
                return Random.Shared.Next(800, 1300);

            int moveCount = _moveNotations.Count;
            if (_gameStatus == GameStatus.Check)
                return Random.Shared.Next(900, 1500);
            if (moveCount <= 20)
                return Random.Shared.Next(900, 1700);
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

            await Task.Delay(50);
            _hintMove = _aiSolver.FindBestMove(_board, targetSide, depth: 3);

            _isAiThinking = false;
            UpdateUndoButtonState();
            if (!btnHint.IsDisposed)
            {
                btnHint.Enabled = true;
                btnHint.Text = "✦ Gợi ý nước đi AI";
            }

            CapNhatGiaoDienBanCo();
        }

        // ==================== CHẾ ĐỘ GIẢI TRÍ 52 THẺ: MỐC 20, 40, 60, 80 NƯỚC TỔNG ====================
        private void TryTriggerTwentyTotalMovesDraft()
        {
            if (!_isEntertainmentMode) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (_totalPliesCount <= 0 || _totalPliesCount % 20 != 0) return;
            if (_totalPliesCount == _lastMilestoneProcessed) return;

            _lastMilestoneProcessed = _totalPliesCount;
            int currentTier = Math.Clamp(_totalPliesCount / 20, 1, 4);

            bool wasClockRunning = _clockTimer?.Enabled ?? false;
            _clockTimer?.Stop();

            if (_isLocalPvP)
            {
                var whiteOffers = DrawThreeDistinctCardsForTier(currentTier);
                var pickedWhite = ShowThreeCardDraftDialog(
                    threeCards: whiteOffers,
                    totalPlyMilestone: _totalPliesCount,
                    tierLevel: currentTier,
                    drawerLabel: $"♔ PHE TRẮNG ({_whiteDisplayName.ToUpper()})",
                    privacyHint: $"Lượt rút thẻ riêng của {_whiteDisplayName} • Nhấn nút bên dưới để mở bài",
                    existingHeldCard: _whiteHeldCard,
                    requireRevealFirst: true);

                if (pickedWhite != null)
                {
                    SetHeldCard(PieceColor.White, pickedWhite);
                    SetCardHidden(PieceColor.White, true);
                }

                var blackOffers = DrawThreeDistinctCardsForTier(currentTier);
                var pickedBlack = ShowThreeCardDraftDialog(
                    threeCards: blackOffers,
                    totalPlyMilestone: _totalPliesCount,
                    tierLevel: currentTier,
                    drawerLabel: $"♚ PHE ĐEN ({_blackDisplayName.ToUpper()})",
                    privacyHint: $"Lượt rút thẻ riêng của {_blackDisplayName} • Nhấn nút bên dưới để mở bài",
                    existingHeldCard: _blackHeldCard,
                    requireRevealFirst: true);

                if (pickedBlack != null)
                {
                    SetHeldCard(PieceColor.Black, pickedBlack);
                    SetCardHidden(PieceColor.Black, true);
                }

                AppendSystemLog($"[🎴 Mốc {_totalPliesCount}: Hai bên rút thẻ C{currentTier}]");
            }
            else
            {
                var humanOffers = DrawThreeDistinctCardsForTier(currentTier);
                string humanSideTag = _humanColor == PieceColor.White ? "♔ PHE TRẮNG" : "♚ PHE ĐEN";
                var pickedHuman = ShowThreeCardDraftDialog(
                    threeCards: humanOffers,
                    totalPlyMilestone: _totalPliesCount,
                    tierLevel: currentTier,
                    drawerLabel: $"{humanSideTag} ({GetPlayerName(_humanColor).ToUpper()})",
                    privacyHint: $"Mốc {_totalPliesCount} nước tổng mở khóa bộ thẻ Cấp {currentTier} (tối đa Cấp 4).",
                    existingHeldCard: GetHeldCard(_humanColor),
                    requireRevealFirst: false);

                if (pickedHuman != null)
                {
                    SetHeldCard(_humanColor, pickedHuman);
                    SetCardHidden(_humanColor, false);
                }

                var botOffers = DrawThreeDistinctCardsForTier(currentTier);
                var botPicked = botOffers
                    .OrderByDescending(c => ScoreCardUsabilityForColor(_botColor, c))
                    .First();

                var existingBotCard = GetHeldCard(_botColor);
                if (existingBotCard == null || botPicked.Tier >= existingBotCard.Tier)
                {
                    SetHeldCard(_botColor, botPicked);
                    SetCardHidden(_botColor, true);
                    _botCardHeldTurns = 0;
                    _pendingBotDrawNotice = $"🎴 {GetPlayerName(_botColor)} vừa rút 1 Thẻ Chiến Thuật Cấp {botPicked.Tier}!";
                }

                AppendSystemLog($"[🎴 Mốc {_totalPliesCount}: Hai bên rút thẻ C{currentTier}]");
            }

            if (wasClockRunning && !_isUnlimitedTime && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                _clockTimer?.Start();
            }

            _isTargetingCard = false;
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            UpdateTopBarBadge();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();
            CapNhatGiaoDienBanCo();
        }

        private void UpdateTopBarBadge()
        {
            if (lblMatchBadge == null || lblMatchBadge.IsDisposed) return;

            string modeTag = _isEntertainmentMode
                ? $"♠ Bộ bài {_arcadeDeck.Count}/52"
                : (_isLocalPvP ? "👥 1vs1 Cùng máy" : "🤖 Đấu với AI");

            lblMatchBadge.Text = $"{modeTag}   •   ⏱ {_timeControlText}";
        }

        private TacticalCard? ShowThreeCardDraftDialog(
            TacticalCard[] threeCards,
            int totalPlyMilestone,
            int tierLevel,
            string drawerLabel,
            string privacyHint,
            TacticalCard? existingHeldCard,
            bool requireRevealFirst = false)
        {
            int selectedIdx = 1;
            bool keepExisting = false;
            bool isRevealed = !requireRevealFirst;

            Color bgCream = Color.FromArgb(250, 245, 235);
            Color headerBg = Color.FromArgb(242, 234, 218);

            int dialogW = 920;
            int dialogH = 496;

            using var dialog = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Size = new Size(dialogW, dialogH),
                BackColor = bgCream,
                KeyPreview = true
            };
            SetRoundedRegion(dialog, 20);

            dialog.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var hBrush = new SolidBrush(headerBg);
                e.Graphics.FillRectangle(hBrush, 0, 0, dialog.Width, 72);

                using var divPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.4f);
                e.Graphics.DrawLine(divPen, 0, 72, dialog.Width, 72);

                using var borderPen = new Pen(ThemeManager.Primary, 2.4f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.Width - 3, dialog.Height - 3);
            };

            var lblHeader = new Label
            {
                Text = $"🎴  MỐC {totalPlyMilestone} NƯỚC — {drawerLabel}",
                Font = new Font("Segoe UI", 12.2f, FontStyle.Bold),
                Location = new Point(22, 10),
                Size = new Size(dialogW - 44, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = ThemeManager.Primary,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblHeader);

            string revealedSubText = existingHeldCard != null
                ? $"Đang giữ thẻ [{existingHeldCard.Name}] chưa dùng. Chọn 1 thẻ Cấp {tierLevel} mới để thay thế hoặc giữ thẻ cũ:"
                : (requireRevealFirst ? $"Chọn 1 trong 3 Thẻ Chiến Thuật Cấp {tierLevel} bên dưới:" : privacyHint);

            var lblSub = new Label
            {
                Text = isRevealed ? revealedSubText : privacyHint,
                Font = new Font("Segoe UI", 9.2f),
                Location = new Point(22, 42),
                Size = new Size(dialogW - 44, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(78, 66, 50),
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblSub);

            var cardPanels = new Panel[threeCards.Length];
            int cardW = 276;
            int cardH = 314;
            int gap = 22;
            int startX = (dialogW - (cardW * threeCards.Length + gap * (threeCards.Length - 1))) / 2;
            int startY = 90;

            for (int i = 0; i < threeCards.Length; i++)
            {
                int idx = i;
                var card = threeCards[idx];
                var pnl = new Panel
                {
                    Bounds = new Rectangle(startX + idx * (cardW + gap), startY, cardW, cardH),
                    BackColor = Color.White,
                    Cursor = isRevealed ? Cursors.Hand : Cursors.Default
                };
                SetRoundedRegion(pnl, 16);

                pnl.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    if (!isRevealed)
                    {
                        Color backFill = Color.FromArgb(46, 38, 30);
                        Color goldAccent = Color.FromArgb(212, 175, 95);

                        using var bgBrush = new SolidBrush(backFill);
                        e.Graphics.FillRectangle(bgBrush, 0, 0, pnl.Width, pnl.Height);

                        using var outerPen = new Pen(goldAccent, 2.2f);
                        e.Graphics.DrawRectangle(outerPen, 1, 1, pnl.Width - 3, pnl.Height - 3);

                        using var innerPen = new Pen(Color.FromArgb(95, goldAccent), 1.2f);
                        e.Graphics.DrawRectangle(innerPen, 10, 10, pnl.Width - 21, pnl.Height - 21);

                        int circleD = 78;
                        int cx = (pnl.Width - circleD) / 2;
                        int cy = 84;
                        using var cFill = new SolidBrush(Color.FromArgb(36, goldAccent));
                        using var cPen = new Pen(goldAccent, 1.8f);
                        e.Graphics.FillEllipse(cFill, cx, cy, circleD, circleD);
                        e.Graphics.DrawEllipse(cPen, cx, cy, circleD, circleD);

                        using var symFont = new Font("Segoe UI Symbol", 28f, FontStyle.Bold);
                        using var goldBrush = new SolidBrush(goldAccent);
                        e.Graphics.DrawString("♛", symFont, goldBrush, new RectangleF(cx, cy + 1, circleD, circleD), sfCenter);

                        using var titleFont = new Font("Consolas", 9.6f, FontStyle.Bold);
                        e.Graphics.DrawString($"THẺ CHIẾN THUẬT • CẤP {card.Tier}", titleFont, goldBrush, new RectangleF(12, 178, pnl.Width - 24, 26), sfCenter);

                        using var subBackFont = new Font("Segoe UI", 8.8f);
                        using var mutedLight = new SolidBrush(Color.FromArgb(198, 186, 165));
                        e.Graphics.DrawString($"Lá bài số {idx + 1} • Đang úp", subBackFont, mutedLight, new RectangleF(12, 208, pnl.Width - 24, 24), sfCenter);
                        return;
                    }

                    bool isSel = (selectedIdx == idx);
                    using var fill = new SolidBrush(isSel ? Color.FromArgb(22, card.AccentColor) : Color.White);
                    e.Graphics.FillRectangle(fill, 0, 0, pnl.Width, pnl.Height);

                    using var pen = new Pen(isSel ? card.AccentColor : Color.FromArgb(80, card.AccentColor), isSel ? 3f : 1.4f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnl.Width - 3, pnl.Height - 3);

                    using var tierFont = new Font("Consolas", 9.2f, FontStyle.Bold);
                    using var tierBrush = new SolidBrush(card.AccentColor);
                    e.Graphics.DrawString(card.TierName, tierFont, tierBrush, new RectangleF(10, 12, pnl.Width - 20, 22), sfCenter);

                    int iconD = 68;
                    int ix = (pnl.Width - iconD) / 2;
                    int iy = 44;
                    using var iconFill = new SolidBrush(Color.FromArgb(28, card.AccentColor));
                    using var iconPen = new Pen(card.AccentColor, 1.8f);
                    e.Graphics.FillEllipse(iconFill, ix, iy, iconD, iconD);
                    e.Graphics.DrawEllipse(iconPen, ix, iy, iconD, iconD);

                    using var iconFont = new Font("Segoe UI Symbol", 26f, FontStyle.Bold);
                    e.Graphics.DrawString(card.Symbol, iconFont, tierBrush, new RectangleF(ix, iy + 1, iconD, iconD), sfCenter);

                    using var nameFont = new Font("Segoe UI", 10.6f, FontStyle.Bold);
                    using var nameBrush = new SolidBrush(Color.FromArgb(40, 32, 24));
                    e.Graphics.DrawString(card.Name, nameFont, nameBrush, new RectangleF(10, 122, pnl.Width - 20, 30), sfCenter);

                    using var descFont = new Font("Segoe UI", 9f);
                    using var descBrush = new SolidBrush(Color.FromArgb(76, 66, 54));
                    using var descFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
                    e.Graphics.DrawString(card.Description, descFont, descBrush, new RectangleF(14, 158, pnl.Width - 28, 104), descFmt);

                    string foot = isSel ? "✔ ĐANG CHỌN LÁ NÀY" : "Nhấn để chọn";
                    using var footFont = new Font("Segoe UI", 8.8f, FontStyle.Bold);
                    e.Graphics.DrawString(foot, footFont, isSel ? tierBrush : descBrush, new RectangleF(12, pnl.Height - 36, pnl.Width - 24, 24), sfCenter);
                };

                pnl.Click += (s, e) =>
                {
                    if (!isRevealed) return;
                    selectedIdx = idx;
                    foreach (var p in cardPanels) p.Invalidate();
                };

                cardPanels[idx] = pnl;
                dialog.Controls.Add(pnl);
            }

            int btnY = dialogH - 64;
            var btnPick = new Button
            {
                Text = "✦ Xác nhận nhận thẻ này",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Size = new Size(276, 44),
                Location = new Point(existingHeldCard != null ? (dialogW / 2 + 12) : (dialogW - 276) / 2, btnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK,
                Visible = isRevealed
            };
            btnPick.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnPick, 12);
            dialog.Controls.Add(btnPick);

            Button? btnKeepOld = null;
            if (existingHeldCard != null)
            {
                btnKeepOld = new Button
                {
                    Text = $"Giữ lại thẻ [{existingHeldCard.Name}]",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Size = new Size(276, 44),
                    Location = new Point(dialogW / 2 - 288, btnY),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(236, 228, 212),
                    ForeColor = Color.FromArgb(52, 42, 32),
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseVisualStyleBackColor = false,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand,
                    DialogResult = DialogResult.Cancel,
                    Visible = isRevealed
                };
                btnKeepOld.FlatAppearance.BorderColor = Color.FromArgb(185, 170, 145);
                btnKeepOld.FlatAppearance.BorderSize = 1;
                btnKeepOld.Click += (s, e) => keepExisting = true;
                SetRoundedRegion(btnKeepOld, 12);
                dialog.Controls.Add(btnKeepOld);
            }

            var btnReveal = new Button
            {
                Text = "👁  Lật 3 thẻ bài",
                Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                Size = new Size(260, 44),
                Location = new Point((dialogW - 260) / 2, btnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                Visible = !isRevealed
            };
            btnReveal.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnReveal, 12);
            btnReveal.Click += (s, e) =>
            {
                isRevealed = true;
                btnReveal.Visible = false;
                btnPick.Visible = true;
                if (btnKeepOld != null) btnKeepOld.Visible = true;
                lblSub.Text = revealedSubText;
                dialog.AcceptButton = btnPick;

                foreach (var p in cardPanels)
                {
                    p.Cursor = Cursors.Hand;
                    p.Invalidate();
                }
            };
            dialog.Controls.Add(btnReveal);

            dialog.AcceptButton = isRevealed ? btnPick : btnReveal;

            var owner = this.FindForm();
            var res = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            if (keepExisting && res != DialogResult.OK)
                return null;

            return threeCards[selectedIdx];
        }

        private void UpdateHeldCardUI()
        {
            if (pnlHeldCardBox == null || lblHeldCardTier == null || lblHeldCardName == null || btnUseHeldCard == null)
                return;

            PieceColor activeSide = ActiveControlColor;
            string sideOwnerLabel = _isLocalPvP
                ? $"THẺ CỦA {GetPlayerName(activeSide).ToUpper()}"
                : "THẺ BÀI CỦA BẠN";

            var heldCard = GetHeldCard(activeSide);
            bool hidden = IsCardHidden(activeSide);

            if (btnToggleCardPrivacy != null)
            {
                btnToggleCardPrivacy.Visible = heldCard != null;
                btnToggleCardPrivacy.Text = hidden ? "👁 Hiện" : "🙈 Ẩn";
            }

            if (heldCard == null)
            {
                int nextMilestone = ((_totalPliesCount / 20) + 1) * 20;
                int nextTier = Math.Clamp(nextMilestone / 20, 1, 4);

                lblHeldCardTier.Text = $"{sideOwnerLabel} (MỐC {nextMilestone} • CẤP {nextTier})";
                lblHeldCardName.Text = "Chưa có thẻ bài đang giữ";
                lblHeldCardName.ForeColor = ThemeManager.TextMuted;

                btnUseHeldCard.Text = $"Rút thẻ Cấp {nextTier} ở mốc {nextMilestone} nước";
                btnUseHeldCard.Enabled = false;
                btnUseHeldCard.BackColor = Color.FromArgb(228, 222, 208);
                btnUseHeldCard.ForeColor = Color.FromArgb(120, 110, 96);
            }
            else
            {
                lblHeldCardTier.Text = $"{sideOwnerLabel} • {heldCard.TierName}";

                if (hidden)
                {
                    lblHeldCardName.Text = $"🎴 Thẻ Cấp {heldCard.Tier} (Đang ẩn để tránh lộ bài)";
                    lblHeldCardName.ForeColor = heldCard.AccentColor;

                    btnUseHeldCard.Text = "👁 Nhấn Hiện thẻ để xem & kích hoạt";
                    btnUseHeldCard.Enabled = !_isAiThinking && (_gameStatus is GameStatus.Playing or GameStatus.Check);
                    btnUseHeldCard.BackColor = Color.FromArgb(120, 106, 86);
                    btnUseHeldCard.ForeColor = Color.White;
                }
                else
                {
                    lblHeldCardName.Text = $"{heldCard.Symbol} {heldCard.Name}";
                    lblHeldCardName.ForeColor = heldCard.AccentColor;

                    bool canActivate = !_isAiThinking
                                       && _board.CurrentTurn == activeSide
                                       && (_gameStatus is GameStatus.Playing or GameStatus.Check);

                    if (_isTargetingCard)
                    {
                        btnUseHeldCard.Text = "✕ Hủy chọn mục tiêu thẻ";
                        btnUseHeldCard.Enabled = true;
                        btnUseHeldCard.BackColor = Color.FromArgb(185, 58, 58);
                        btnUseHeldCard.ForeColor = Color.White;
                    }
                    else
                    {
                        btnUseHeldCard.Text = $"⚡ Dùng thẻ: {heldCard.Name}";
                        btnUseHeldCard.Enabled = canActivate;
                        btnUseHeldCard.BackColor = canActivate ? heldCard.AccentColor : Color.FromArgb(200, 195, 185);
                        btnUseHeldCard.ForeColor = Color.White;
                    }
                }
            }

            pnlHeldCardBox.Invalidate();
            UpdateTopCardBadgeUI();
        }

        private void UpdateTopCardBadgeUI()
        {
            if (lblTopPlayerCardBadge == null || lblTopPlayerCardBadge.IsDisposed) return;

            var topCard = GetHeldCard(TopStripColor);
            if (topCard == null)
            {
                lblTopPlayerCardBadge.Text = "🎴 Chưa có thẻ";
                lblTopPlayerCardBadge.BackColor = Color.FromArgb(236, 230, 218);
                lblTopPlayerCardBadge.ForeColor = ThemeManager.TextMuted;
            }
            else
            {
                lblTopPlayerCardBadge.Text = $"🎴 Thẻ Cấp {topCard.Tier}";
                lblTopPlayerCardBadge.BackColor = BlendColor(Color.White, topCard.AccentColor, 0.16f);
                lblTopPlayerCardBadge.ForeColor = topCard.AccentColor;
            }

            lblTopPlayerCardBadge.Invalidate();
        }

        private void BtnUseHeldCard_Click(object? sender, EventArgs e)
        {
            if (_isAnalysisMode) return;
            PieceColor casterSide = ActiveControlColor;
            var card = GetHeldCard(casterSide);
            if (card == null || _isAiThinking || _board.CurrentTurn != casterSide) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            if (IsCardHidden(casterSide))
            {
                SetCardHidden(casterSide, false);
                UpdateHeldCardUI();
                return;
            }

            if (_isTargetingCard)
            {
                _isTargetingCard = false;
                _cardFirstTargetPos = null;
                _cardHighlightSquares.Clear();
                UpdateHeldCardUI();
                RefreshTurnBannerAfterMove();
                CapNhatGiaoDienBanCo();
                return;
            }

            switch (card.Effect)
            {
                case TacticalCardEffect.DoubleTurn:
                    if (casterSide == PieceColor.White) _whiteExtraTurnActive = true;
                    else _blackExtraTurnActive = true;
                    ConsumeHeldCardAndFinishEffect(casterSide, "Kích hoạt [Lượt Đi Kép]: Được đi thêm 1 nước liên tiếp!");
                    break;

                case TacticalCardEffect.RevivePawn:
                    if (!TrySpawnPieceForColor(casterSide, PieceType.Pawn))
                    {
                        ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để hồi sinh Tốt!", false, "OK");
                        return;
                    }
                    ConsumeHeldCardAndFinishEffect(casterSide, "Kích hoạt [Khiên Bảo Hộ]: Triệu hồi 1 quân Tốt về tuyến sau!");
                    break;

                case TacticalCardEffect.ReviveMinorPiece:
                    {
                        PieceType spawnType = Random.Shared.Next(2) == 0 ? PieceType.Knight : PieceType.Bishop;
                        if (!TrySpawnPieceForColor(casterSide, spawnType))
                        {
                            ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để hồi sinh Mã/Tượng!", false, "OK");
                            return;
                        }
                        ConsumeHeldCardAndFinishEffect(casterSide, "Kích hoạt [Chiến Thuật Hồi Sinh]: Triệu hồi thêm quân nhẹ!");
                        break;
                    }

                case TacticalCardEffect.SummonRook:
                    if (!TrySpawnPieceForColor(casterSide, PieceType.Rook))
                    {
                        ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để triệu hồi Xe!", false, "OK");
                        return;
                    }
                    ConsumeHeldCardAndFinishEffect(casterSide, "Kích hoạt [Triệu Hồi Chiến Xa]: Triệu hồi 1 quân Xe!");
                    break;

                case TacticalCardEffect.SummonQueen:
                    if (!TrySpawnPieceForColor(casterSide, PieceType.Queen))
                    {
                        ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để triệu hồi Hậu!", false, "OK");
                        return;
                    }
                    ConsumeHeldCardAndFinishEffect(casterSide, "Kích hoạt [Hồi Sinh Nữ Hoàng]: Triệu hồi 1 quân Hậu!");
                    break;

                default:
                    BeginCardTargetSelection(card, casterSide);
                    break;
            }
        }

        private void BeginCardTargetSelection(TacticalCard card, PieceColor casterColor)
        {
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            _targetingCasterColor = casterColor;
            _selectedPos = null;
            _currentValidMoves.Clear();
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p == null) continue;

                    bool valid = card.Effect switch
                    {
                        TacticalCardEffect.InstantQueen => p.Color == casterColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.PromoteToRook => p.Color == casterColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.SmiteEnemyPawn => p.Color == enemyColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.SnipeMajorMinor => p.Color == enemyColor && (p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight),
                        TacticalCardEffect.MeteorStrike => p.Color == enemyColor && (p.Type is not PieceType.King and not PieceType.Queen),
                        TacticalCardEffect.AllySwap => p.Color == casterColor && p.Type != PieceType.King,
                        TacticalCardEffect.RoyalSwitch => p.Color == casterColor && p.Type == PieceType.Rook && FindKingPosition(casterColor) != null,
                        TacticalCardEffect.KnightLeap => p.Color == casterColor && (p.Type is PieceType.Rook or PieceType.Bishop),
                        TacticalCardEffect.PawnSprint => p.Color == casterColor && p.Type == PieceType.Pawn && CanPawnSprintTwo(r, c, casterColor),
                        TacticalCardEffect.RetreatMinorPiece => p.Color == casterColor && (p.Type is PieceType.Knight or PieceType.Bishop) && IsInEnemyHalf(r, casterColor) && HasFreeBackRankSquare(casterColor),
                        TacticalCardEffect.AdjacentStrike => p.Color == enemyColor && p.Type == PieceType.Pawn && HasAdjacentAllyMinor(r, c, casterColor),
                        _ => false
                    };

                    if (valid)
                        _cardHighlightSquares.Add(pos);
                }
            }

            if (_cardHighlightSquares.Count == 0 || (card.Effect == TacticalCardEffect.AllySwap && _cardHighlightSquares.Count < 2))
            {
                _cardHighlightSquares.Clear();
                ShowGameDialog("Chưa có mục tiêu hợp lệ", $"Hiện tại trên bàn cờ chưa có quân phù hợp để dùng thẻ [{card.Name}]. Thẻ vẫn được giữ lại!", false, "OK");
                return;
            }

            _isTargetingCard = true;
            UpdateHeldCardUI();
            UpdateTurnStatusPanel($"🎴 DÙNG THẺ: {card.Name.ToUpper()}", "Chọn ô được khoanh tròn trên bàn cờ");
            CapNhatGiaoDienBanCo();
        }

        private static bool IsInEnemyHalf(int r, PieceColor casterColor) =>
            casterColor == PieceColor.White ? r <= 3 : r >= 4;

        private bool HasAdjacentAllyMinor(int r, int c, PieceColor casterColor)
        {
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = r + dr;
                    int nc = c + dc;
                    if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                    var ally = _board.GetPieceAt(new Position(nr, nc));
                    if (ally != null && ally.Color == casterColor && (ally.Type is PieceType.Knight or PieceType.Bishop))
                        return true;
                }
            }
            return false;
        }

        private bool CanPawnSprintTwo(int r, int c, PieceColor casterColor)
        {
            int dir = casterColor == PieceColor.White ? -1 : 1;
            int r1 = r + dir;
            int r2 = r + dir * 2;
            if (r2 < 0 || r2 > 7) return false;
            return _board.GetPieceAt(new Position(r1, c)) == null
                && _board.GetPieceAt(new Position(r2, c)) == null;
        }

        private void HandleCardTargetSquareClick(Position clickedPos)
        {
            PieceColor casterColor = _targetingCasterColor;
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var card = GetHeldCard(casterColor);
            if (card == null) return;

            var casterCaptures = casterColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;

            if (!_cardHighlightSquares.Contains(clickedPos))
            {
                var p = _board.GetPieceAt(clickedPos);
                if (p != null && p.Color == casterColor && _cardFirstTargetPos != null)
                {
                    BeginCardTargetSelection(card, casterColor);
                }
                return;
            }

            switch (card.Effect)
            {
                case TacticalCardEffect.InstantQueen:
                    _board.SetPieceAt(clickedPos, new Queen(casterColor, clickedPos));
                    ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Phong Hậu Tức Thì]: Tốt thăng cấp thành Hậu!");
                    break;

                case TacticalCardEffect.PromoteToRook:
                    _board.SetPieceAt(clickedPos, new Rook(casterColor, clickedPos));
                    ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Thăng Cấp Chiến Xa]: Tốt thăng cấp thành Xe!");
                    break;

                case TacticalCardEffect.SmiteEnemyPawn:
                    casterCaptures.Add(PieceType.Pawn);
                    _board.SetPieceAt(clickedPos, null!);
                    ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Tia Chớp Tiêu Diệt]: Tiêu diệt 1 Tốt đối thủ!");
                    break;

                case TacticalCardEffect.SnipeMajorMinor:
                case TacticalCardEffect.MeteorStrike:
                    {
                        var victim = _board.GetPieceAt(clickedPos);
                        if (victim != null) casterCaptures.Add(victim.Type);
                        _board.SetPieceAt(clickedPos, null!);
                        ConsumeHeldCardAndFinishEffect(casterColor, $"Kích hoạt [{card.Name}]: Tiêu diệt quân mục tiêu!");
                        break;
                    }

                case TacticalCardEffect.AdjacentStrike:
                    casterCaptures.Add(PieceType.Pawn);
                    _board.SetPieceAt(clickedPos, null!);
                    ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Xung Kích Cận Chiến]: Tiêu diệt Tốt áp sát!");
                    break;

                case TacticalCardEffect.RetreatMinorPiece:
                    {
                        var piece = _board.GetPieceAt(clickedPos);
                        int homeRow = casterColor == PieceColor.White ? 7 : 0;
                        int[] colOrder = { 1, 2, 5, 6, 0, 3, 4, 7 };
                        foreach (int c in colOrder)
                        {
                            var homePos = new Position(homeRow, c);
                            if (_board.GetPieceAt(homePos) == null && piece != null)
                            {
                                _board.SetPieceAt(clickedPos, null!);
                                _board.SetPieceAt(homePos, ClonePieceAt(piece, homePos));
                                break;
                            }
                        }
                        ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Tái Triển Khai]: Rút quân về tuyến sau an toàn!");
                        break;
                    }

                case TacticalCardEffect.RoyalSwitch:
                    {
                        var kingPos = FindKingPosition(casterColor);
                        if (kingPos != null)
                        {
                            var king = _board.GetPieceAt(kingPos);
                            var rook = _board.GetPieceAt(clickedPos);
                            if (king != null && rook != null)
                            {
                                _board.SetPieceAt(kingPos, ClonePieceAt(rook, kingPos));
                                _board.SetPieceAt(clickedPos, ClonePieceAt(king, clickedPos));
                            }
                        }
                        ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Dịch Chuyển Hoàng Gia]: Hoán đổi Vua và Xe!");
                        break;
                    }

                case TacticalCardEffect.PawnSprint:
                    {
                        var (r, c) = ResolveCoords(clickedPos);
                        int dir = casterColor == PieceColor.White ? -1 : 1;
                        var dest = new Position(r + dir * 2, c);
                        _board.SetPieceAt(clickedPos, null!);
                        _board.SetPieceAt(dest, new Pawn(casterColor, dest));
                        ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Bước Nhảy Linh Hoạt]: Tốt tiến thẳng 2 ô!");
                        break;
                    }

                case TacticalCardEffect.AllySwap:
                    if (_cardFirstTargetPos == null)
                    {
                        _cardFirstTargetPos = clickedPos;
                        _cardHighlightSquares.Remove(clickedPos);
                        UpdateTurnStatusPanel("⇄ HOÁN ĐỔI VỊ TRÍ", "Chọn quân đồng minh thứ 2 để đổi chỗ");
                        CapNhatGiaoDienBanCo();
                    }
                    else
                    {
                        var p1 = _board.GetPieceAt(_cardFirstTargetPos);
                        var p2 = _board.GetPieceAt(clickedPos);
                        if (p1 != null && p2 != null)
                        {
                            _board.SetPieceAt(_cardFirstTargetPos, ClonePieceAt(p2, _cardFirstTargetPos));
                            _board.SetPieceAt(clickedPos, ClonePieceAt(p1, clickedPos));
                        }
                        ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Hoán Đổi Vị Trí]: Đổi chỗ 2 quân đồng minh!");
                    }
                    break;

                case TacticalCardEffect.KnightLeap:
                    if (_cardFirstTargetPos == null)
                    {
                        _cardFirstTargetPos = clickedPos;
                        _cardHighlightSquares.Clear();
                        var (r, c) = ResolveCoords(clickedPos);
                        int[,] jumps = { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
                        for (int i = 0; i < 8; i++)
                        {
                            int nr = r + jumps[i, 0];
                            int nc = c + jumps[i, 1];
                            if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                            var target = new Position(nr, nc);
                            var occupant = _board.GetPieceAt(target);
                            if (occupant == null || (occupant.Color == enemyColor && occupant.Type != PieceType.King))
                            {
                                _cardHighlightSquares.Add(target);
                            }
                        }

                        if (_cardHighlightSquares.Count == 0)
                        {
                            BeginCardTargetSelection(card, casterColor);
                            return;
                        }

                        UpdateTurnStatusPanel("♞ BƯỚC NHẢY KỴ SĨ", "Chọn ô đích hình chữ L để dịch chuyển quân");
                        CapNhatGiaoDienBanCo();
                    }
                    else
                    {
                        var mover = _board.GetPieceAt(_cardFirstTargetPos);
                        var captured = _board.GetPieceAt(clickedPos);
                        if (captured != null && captured.Color == enemyColor)
                        {
                            casterCaptures.Add(captured.Type);
                        }
                        if (mover != null)
                        {
                            _board.SetPieceAt(_cardFirstTargetPos, null!);
                            _board.SetPieceAt(clickedPos, ClonePieceAt(mover, clickedPos));
                        }
                        ConsumeHeldCardAndFinishEffect(casterColor, "Kích hoạt [Bước Nhảy Kỵ Sĩ]: Dịch chuyển quân hình chữ L!");
                    }
                    break;
            }
        }

        private static ChessPiece ClonePieceAt(ChessPiece source, Position newPos) => source.Type switch
        {
            PieceType.Queen => new Queen(source.Color, newPos),
            PieceType.Rook => new Rook(source.Color, newPos),
            PieceType.Bishop => new Bishop(source.Color, newPos),
            PieceType.Knight => new Knight(source.Color, newPos),
            PieceType.King => new King(source.Color, newPos),
            _ => new Pawn(source.Color, newPos)
        };

        private void ConsumeHeldCardAndFinishEffect(PieceColor casterColor, string statusNote)
        {
            var activatedCard = GetHeldCard(casterColor);
            string usedName = activatedCard?.Name ?? "Thẻ chiến thuật";
            int usedTier = activatedCard?.Tier ?? 1;
            string actorName = GetPlayerName(casterColor);
            string shortActor = (!_isLocalPvP && casterColor == _botColor) ? "Bot" : actorName;
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;

            SetHeldCard(casterColor, null);
            SetCardHidden(casterColor, true);
            _isTargetingCard = false;
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            var enemyStatus = RuleEngine.EvaluateGameStatus(_board, enemyColor);
            var casterStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);

            if (enemyStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
            {
                _gameStatus = enemyStatus;
                _checkedKingPos = enemyStatus == GameStatus.Checkmate ? FindKingPosition(enemyColor) : null;
            }
            else if (casterStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
            {
                _gameStatus = casterStatus;
                _checkedKingPos = casterStatus == GameStatus.Checkmate ? FindKingPosition(_board.CurrentTurn) : null;
            }
            else if (enemyStatus == GameStatus.Check)
            {
                _gameStatus = GameStatus.Playing;
                _checkedKingPos = FindKingPosition(enemyColor);
            }
            else if (casterStatus == GameStatus.Check)
            {
                _gameStatus = GameStatus.Check;
                _checkedKingPos = FindKingPosition(_board.CurrentTurn);
            }
            else
            {
                _gameStatus = GameStatus.Playing;
                _checkedKingPos = null;
            }

            CapNhatGiaoDienBanCo();
            pnlBoardGrid.Update();

            if (_gameStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
            {
                _clockTimer?.Stop();
                AudioManager.PlayGameOver();
            }
            else
            {
                AudioManager.PlayCapture();
            }

            UpdateCapturedDisplays();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();

            RecordAnalysisPly($"{actorName} dùng thẻ [{usedName}]");

            if (activatedCard != null)
            {
                ShowCardActivationBroadcast(actorName, activatedCard, statusNote);
            }
            AppendSystemLog($"[🃏 {shortActor} dùng: {usedName} (C{usedTier})]");

            RefreshTurnBannerAfterMove();
            UpdateTurnStatusPanel($"📢 {actorName.ToUpper()} DÙNG: {usedName.ToUpper()}", statusNote);

            if (_gameStatus == GameStatus.Checkmate)
            {
                PieceColor winnerSide = enemyStatus == GameStatus.Checkmate ? casterColor : enemyColor;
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

        // ==================== AI SỬ DỤNG THẺ BÀI TRONG ĐẤU GIẢI TRÍ VS BOT ====================
        private int ScoreCardUsabilityForColor(PieceColor side, TacticalCard card)
        {
            PieceColor enemy = side == PieceColor.White ? PieceColor.Black : PieceColor.White;
            bool hasOwnPawns = HasPiece(side, PieceType.Pawn);
            bool hasEnemyPawns = HasPiece(enemy, PieceType.Pawn);
            bool hasEnemyMinorOrRook = HasPiece(enemy, PieceType.Rook) || HasPiece(enemy, PieceType.Bishop) || HasPiece(enemy, PieceType.Knight);

            return card.Effect switch
            {
                TacticalCardEffect.InstantQueen => hasOwnPawns ? 100 : 10,
                TacticalCardEffect.SummonQueen => HasFreeBackRankSquare(side) ? 95 : 15,
                TacticalCardEffect.MeteorStrike => hasEnemyMinorOrRook || hasEnemyPawns ? 90 : 10,
                TacticalCardEffect.DoubleTurn => 85,
                TacticalCardEffect.SnipeMajorMinor => hasEnemyMinorOrRook ? 88 : 10,
                TacticalCardEffect.PromoteToRook => hasOwnPawns ? 82 : 10,
                TacticalCardEffect.SummonRook => HasFreeBackRankSquare(side) ? 80 : 15,
                TacticalCardEffect.SmiteEnemyPawn => hasEnemyPawns ? 75 : 10,
                TacticalCardEffect.ReviveMinorPiece => HasFreeBackRankSquare(side) ? 72 : 15,
                TacticalCardEffect.RevivePawn => HasFreePawnRowSquare(side) ? 70 : 15,
                _ => 45
            };
        }

        private bool ShouldBotHoldCardForBetterMoment(TacticalCard card)
        {
            var botCaps = _botColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;
            var humanCaps = _humanColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;
            int materialDiff = botCaps.Sum(GetPiecePoint) - humanCaps.Sum(GetPiecePoint);

            int urgency = 38;
            if (_botCardHeldTurns <= 1) urgency -= 24;
            else urgency += Math.Min(32, _botCardHeldTurns * 10);

            if (materialDiff <= -2) urgency += 24;
            else if (materialDiff >= 3) urgency -= 12;

            if (_totalPliesCount % 20 >= 16) urgency += 35;

            int roll = Random.Shared.Next(100);
            return roll >= Math.Clamp(urgency, 14, 92);
        }

        private bool TryActivateBotHeldCard(out TacticalCard? usedCard, out string effectDesc)
        {
            usedCard = null;
            effectDesc = string.Empty;
            var card = GetHeldCard(_botColor);
            if (card == null) return false;
            if (ShouldBotHoldCardForBetterMoment(card)) return false;

            string botName = GetPlayerName(_botColor);
            var botCaptures = _botColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;
            bool activated = false;

            switch (card.Effect)
            {
                case TacticalCardEffect.DoubleTurn:
                    if (_botColor == PieceColor.White) _whiteExtraTurnActive = true;
                    else _blackExtraTurnActive = true;
                    effectDesc = $"{botName} kích hoạt Lượt Đi Kép (đi 2 nước liên tiếp)!";
                    activated = true;
                    break;

                case TacticalCardEffect.RevivePawn:
                    if (TrySpawnPieceForColor(_botColor, PieceType.Pawn))
                    {
                        effectDesc = $"{botName} triệu hồi thêm 1 quân Tốt!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.ReviveMinorPiece:
                    {
                        PieceType spawnType = Random.Shared.Next(2) == 0 ? PieceType.Knight : PieceType.Bishop;
                        if (TrySpawnPieceForColor(_botColor, spawnType))
                        {
                            effectDesc = $"{botName} hồi sinh thêm 1 {(spawnType == PieceType.Knight ? "Mã" : "Tượng")}!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.SummonRook:
                    if (TrySpawnPieceForColor(_botColor, PieceType.Rook))
                    {
                        effectDesc = $"{botName} triệu hồi thêm 1 quân Xe!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.SummonQueen:
                    if (TrySpawnPieceForColor(_botColor, PieceType.Queen))
                    {
                        effectDesc = $"{botName} triệu hồi thêm 1 quân Hậu!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.InstantQueen:
                    {
                        var pawnPos = FindBestPawnToPromote(_botColor);
                        if (pawnPos != null)
                        {
                            _board.SetPieceAt(pawnPos, new Queen(_botColor, pawnPos));
                            effectDesc = $"{botName} phong cấp Tốt thành Hậu ngay lập tức!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.PromoteToRook:
                    {
                        var pawnPos = FindBestPawnToPromote(_botColor);
                        if (pawnPos != null)
                        {
                            _board.SetPieceAt(pawnPos, new Rook(_botColor, pawnPos));
                            effectDesc = $"{botName} phong cấp Tốt thành Xe ngay lập tức!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.SmiteEnemyPawn:
                    {
                        var targetPawn = FindHighestValueTarget(_humanColor, p => p.Type == PieceType.Pawn);
                        if (targetPawn != null)
                        {
                            botCaptures.Add(PieceType.Pawn);
                            _board.SetPieceAt(targetPawn, null!);
                            effectDesc = $"{botName} tiêu diệt 1 quân Tốt của bạn!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.SnipeMajorMinor:
                    {
                        var target = FindHighestValueTarget(_humanColor, p => p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight);
                        if (target != null)
                        {
                            var victim = _board.GetPieceAt(target);
                            if (victim != null) botCaptures.Add(victim.Type);
                            _board.SetPieceAt(target, null!);
                            effectDesc = $"{botName} ám sát 1 quân chủ lực của bạn!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.MeteorStrike:
                    {
                        var target = FindHighestValueTarget(_humanColor, p => p.Type is not PieceType.King and not PieceType.Queen);
                        if (target != null)
                        {
                            var victim = _board.GetPieceAt(target);
                            if (victim != null) botCaptures.Add(victim.Type);
                            _board.SetPieceAt(target, null!);
                            effectDesc = $"{botName} gọi thiên thạch tiêu diệt 1 quân của bạn!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.AdjacentStrike:
                    {
                        var target = FindAdjacentEnemyPawnForColor(_botColor, _humanColor);
                        if (target != null)
                        {
                            botCaptures.Add(PieceType.Pawn);
                            _board.SetPieceAt(target, null!);
                            effectDesc = $"{botName} tiêu diệt Tốt áp sát Mã/Tượng!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.PawnSprint:
                    if (TryExecutePawnSprintForColor(_botColor))
                    {
                        effectDesc = $"{botName} đẩy 1 quân Tốt tiến thẳng 2 ô!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.RetreatMinorPiece:
                    if (TryExecuteRetreatMinorForColor(_botColor))
                    {
                        effectDesc = $"{botName} rút 1 quân nhẹ về tuyến sau!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.RoyalSwitch:
                    {
                        var kingPos = FindKingPosition(_botColor);
                        var rookPos = FindHighestValueTarget(_botColor, p => p.Type == PieceType.Rook);
                        if (kingPos != null && rookPos != null)
                        {
                            var k = _board.GetPieceAt(kingPos);
                            var rk = _board.GetPieceAt(rookPos);
                            if (k != null && rk != null)
                            {
                                _board.SetPieceAt(kingPos, ClonePieceAt(rk, kingPos));
                                _board.SetPieceAt(rookPos, ClonePieceAt(k, rookPos));
                                effectDesc = $"{botName} hoán đổi vị trí Vua và Xe!";
                                activated = true;
                            }
                        }
                        break;
                    }

                case TacticalCardEffect.KnightLeap:
                    if (TryExecuteKnightLeapForColor(_botColor, _humanColor, botCaptures))
                    {
                        effectDesc = $"{botName} dùng Bước Nhảy Kỵ Sĩ dịch chuyển quân!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.AllySwap:
                    if (TryExecuteAllySwapForColor(_botColor))
                    {
                        effectDesc = $"{botName} hoán đổi vị trí 2 quân đồng minh!";
                        activated = true;
                    }
                    break;
            }

            if (!activated) return false;

            usedCard = card;
            SetHeldCard(_botColor, null);
            _botCardHeldTurns = 0;
            return true;
        }

        private bool HasPiece(PieceColor color, PieceType type)
        {
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var p = _board.GetPieceAt(new Position(r, c));
                    if (p != null && p.Color == color && p.Type == type) return true;
                }
            return false;
        }

        private bool HasFreeBackRankSquare(PieceColor color)
        {
            int backRow = color == PieceColor.White ? 7 : 0;
            for (int c = 0; c < 8; c++)
                if (_board.GetPieceAt(new Position(backRow, c)) == null) return true;
            return false;
        }

        private bool HasFreePawnRowSquare(PieceColor color)
        {
            int pawnRow = color == PieceColor.White ? 6 : 1;
            for (int c = 0; c < 8; c++)
                if (_board.GetPieceAt(new Position(pawnRow, c)) == null) return true;
            return false;
        }

        private bool TrySpawnPieceForColor(PieceColor color, PieceType type)
        {
            int targetRow = (type == PieceType.Pawn)
                ? (color == PieceColor.White ? 6 : 1)
                : (color == PieceColor.White ? 7 : 0);

            int[] colOrder = { 3, 4, 2, 5, 1, 6, 0, 7 };
            foreach (int c in colOrder)
            {
                var pos = new Position(targetRow, c);
                if (_board.GetPieceAt(pos) == null)
                {
                    ChessPiece newPiece = type switch
                    {
                        PieceType.Queen => new Queen(color, pos),
                        PieceType.Rook => new Rook(color, pos),
                        PieceType.Knight => new Knight(color, pos),
                        PieceType.Bishop => new Bishop(color, pos),
                        _ => new Pawn(color, pos)
                    };
                    _board.SetPieceAt(pos, newPiece);
                    return true;
                }
            }
            return false;
        }

        private Position? FindBestPawnToPromote(PieceColor color)
        {
            Position? best = null;
            int bestAdvance = -1;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p != null && p.Color == color && p.Type == PieceType.Pawn)
                    {
                        int advance = color == PieceColor.White ? (7 - r) : r;
                        if (advance > bestAdvance)
                        {
                            bestAdvance = advance;
                            best = pos;
                        }
                    }
                }
            }
            return best;
        }

        private Position? FindHighestValueTarget(PieceColor targetColor, Func<ChessPiece, bool> predicate)
        {
            Position? best = null;
            int bestScore = -1;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p != null && p.Color == targetColor && predicate(p))
                    {
                        int advanceBonus = targetColor == PieceColor.White ? (7 - r) : r;
                        int score = GetPiecePoint(p.Type) * 10 + advanceBonus;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = pos;
                        }
                    }
                }
            }
            return best;
        }

        private Position? FindAdjacentEnemyPawnForColor(PieceColor allyColor, PieceColor enemyColor)
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p == null || p.Color != enemyColor || p.Type != PieceType.Pawn) continue;

                    for (int dr = -1; dr <= 1; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (dr == 0 && dc == 0) continue;
                            int nr = r + dr, nc = c + dc;
                            if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                            var ally = _board.GetPieceAt(new Position(nr, nc));
                            if (ally != null && ally.Color == allyColor && (ally.Type is PieceType.Knight or PieceType.Bishop))
                                return pos;
                        }
                    }
                }
            }
            return null;
        }

        private bool TryExecutePawnSprintForColor(PieceColor color)
        {
            int dir = color == PieceColor.White ? -1 : 1;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p == null || p.Color != color || p.Type != PieceType.Pawn) continue;
                    int r1 = r + dir, r2 = r + dir * 2;
                    if (r2 < 0 || r2 > 7) continue;
                    if (_board.GetPieceAt(new Position(r1, c)) == null && _board.GetPieceAt(new Position(r2, c)) == null)
                    {
                        var dest = new Position(r2, c);
                        _board.SetPieceAt(pos, null!);
                        _board.SetPieceAt(dest, new Pawn(color, dest));
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TryExecuteRetreatMinorForColor(PieceColor color)
        {
            int homeRow = color == PieceColor.White ? 7 : 0;
            int[] colOrder = { 1, 2, 5, 6, 0, 3, 4, 7 };
            Position? freeHome = null;
            foreach (int c in colOrder)
            {
                var hp = new Position(homeRow, c);
                if (_board.GetPieceAt(hp) == null)
                {
                    freeHome = hp;
                    break;
                }
            }
            if (freeHome == null) return false;

            for (int r = 0; r < 8; r++)
            {
                bool inEnemyHalf = color == PieceColor.White ? r <= 3 : r >= 4;
                if (!inEnemyHalf) continue;
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p != null && p.Color == color && (p.Type is PieceType.Knight or PieceType.Bishop))
                    {
                        _board.SetPieceAt(pos, null!);
                        _board.SetPieceAt(freeHome, ClonePieceAt(p, freeHome));
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TryExecuteKnightLeapForColor(PieceColor color, PieceColor enemyColor, List<PieceType> captureList)
        {
            int[,] jumps = { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
            Position? bestFrom = null;
            Position? bestTo = null;
            int bestVal = -1;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var from = new Position(r, c);
                    var p = _board.GetPieceAt(from);
                    if (p == null || p.Color != color || (p.Type is not PieceType.Rook and not PieceType.Bishop)) continue;

                    for (int i = 0; i < 8; i++)
                    {
                        int nr = r + jumps[i, 0], nc = c + jumps[i, 1];
                        if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                        var to = new Position(nr, nc);
                        var occ = _board.GetPieceAt(to);
                        if (occ == null)
                        {
                            if (bestVal < 1)
                            {
                                bestVal = 1;
                                bestFrom = from;
                                bestTo = to;
                            }
                        }
                        else if (occ.Color == enemyColor && occ.Type != PieceType.King)
                        {
                            int val = 10 + GetPiecePoint(occ.Type);
                            if (val > bestVal)
                            {
                                bestVal = val;
                                bestFrom = from;
                                bestTo = to;
                            }
                        }
                    }
                }
            }

            if (bestFrom != null && bestTo != null)
            {
                var mover = _board.GetPieceAt(bestFrom);
                var cap = _board.GetPieceAt(bestTo);
                if (cap != null && cap.Color == enemyColor)
                    captureList.Add(cap.Type);
                if (mover != null)
                {
                    _board.SetPieceAt(bestFrom, null!);
                    _board.SetPieceAt(bestTo, ClonePieceAt(mover, bestTo));
                    return true;
                }
            }
            return false;
        }

        private bool TryExecuteAllySwapForColor(PieceColor color)
        {
            var allies = new List<(Position pos, ChessPiece piece)>();
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = _board.GetPieceAt(pos);
                    if (p != null && p.Color == color && p.Type != PieceType.King)
                        allies.Add((pos, p));
                }
            }
            if (allies.Count < 2) return false;

            var first = allies[Random.Shared.Next(allies.Count)];
            var second = allies.FirstOrDefault(a => a.pos != first.pos && a.piece.Type != first.piece.Type);
            if (second.piece == null) second = allies.First(a => a.pos != first.pos);

            _board.SetPieceAt(first.pos, ClonePieceAt(second.piece, first.pos));
            _board.SetPieceAt(second.pos, ClonePieceAt(first.piece, second.pos));
            return true;
        }

        private void AppendSystemLog(string note)
        {
            int plyIndex = Math.Max(0, _analysisTimeline.Count - 1);
            const int maxLineChars = 34;

            var wrappedLines = new List<string>();
            if (note.Length <= maxLineChars)
            {
                wrappedLines.Add(note);
            }
            else
            {
                int splitIdx = note.LastIndexOf(' ', maxLineChars);
                if (splitIdx <= 6) splitIdx = maxLineChars;
                wrappedLines.Add(note[..splitIdx].TrimEnd());
                string rest = note[splitIdx..].TrimStart();
                if (!string.IsNullOrEmpty(rest))
                    wrappedLines.Add($"   └ {rest}");
            }

            lstMoveHistory.BeginUpdate();
            foreach (var line in wrappedLines)
            {
                _moveNotations.Add(line);
                _historyLineEndPly.Add(plyIndex);
                lstMoveHistory.Items.Add(line);
            }
            if (lstMoveHistory.Items.Count > 0)
            {
                lstMoveHistory.TopIndex = lstMoveHistory.Items.Count - 1;
            }
            lstMoveHistory.EndUpdate();
        }

        // ==================== TÍNH NĂNG ĐI LẠI NHIỀU LẦN TRONG ĐẤU LUYỆN ====================
        private bool CanUndoMove()
        {
            if (_isAnalysisMode || !_isPracticeMode || _isAiThinking) return false;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return false;
            return _moveSnapshots.Any(s => s.MoverColor == _humanColor);
        }

        private void UpdateUndoButtonState()
        {
            if (btnUndoMove == null || btnUndoMove.IsDisposed) return;

            bool canUndo = CanUndoMove();
            btnUndoMove.Enabled = canUndo;
            int playerMovesCount = _moveSnapshots.Count(s => s.MoverColor == _humanColor);
            btnUndoMove.Text = playerMovesCount > 0
                ? $"↩ Đi lại nước trước ({playerMovesCount})"
                : "↩ Đi lại nước trước";
        }

        private void BtnUndoMove_Click(object? sender, EventArgs e)
        {
            if (!CanUndoMove()) return;

            while (_moveSnapshots.Count > 0 && _moveSnapshots[^1].MoverColor != _humanColor)
            {
                _moveSnapshots.RemoveAt(_moveSnapshots.Count - 1);
            }
            if (_moveSnapshots.Count > 0 && _moveSnapshots[^1].MoverColor == _humanColor)
            {
                _moveSnapshots.RemoveAt(_moveSnapshots.Count - 1);
            }

            _undoUsedCount++;
            _selectedPos = null;
            _currentValidMoves.Clear();
            _hintMove = null;

            RebuildBoardFromSnapshots();
            AudioManager.PlayMove();
        }

        private void RebuildBoardFromSnapshots()
        {
            _board = new BoardState();
            SetupInitialBoard();

            _capturedByWhite.Clear();
            _capturedByBlack.Clear();
            _moveNotations.Clear();
            _turnCounter = 0;
            _whiteMovesCount = 0;
            _blackMovesCount = 0;
            _totalPliesCount = 0;
            _lastMove = null;

            ResetAnalysisTimeline();

            lstMoveHistory.BeginUpdate();
            lstMoveHistory.Items.Clear();
            lstMoveHistory.EndUpdate();

            foreach (var snap in _moveSnapshots)
            {
                var matchingMove = _board.GetAllValidMoves(_board.CurrentTurn)
                    .FirstOrDefault(m =>
                        m.From == snap.Command.From &&
                        m.To == snap.Command.To &&
                        m.PromotionType == snap.Command.PromotionType)
                    ?? snap.Command;

                _board.ApplyMove(matchingMove);
                _lastMove = matchingMove;
                _totalPliesCount++;
                if (snap.MoverColor == PieceColor.White)
                    _whiteMovesCount++;
                else
                    _blackMovesCount++;

                if (snap.CapturedType != null)
                {
                    if (snap.MoverColor == PieceColor.White)
                        _capturedByWhite.Add(snap.CapturedType.Value);
                    else
                        _capturedByBlack.Add(snap.CapturedType.Value);
                }

                RecordAnalysisPly($"Sau nước {_totalPliesCount}: {snap.Notation}");
                AppendMoveNotation(snap.MoverColor, snap.Notation);
            }

            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? FindKingPosition(_board.CurrentTurn)
                : null;

            UpdateCapturedDisplays();
            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();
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
                if (moverColor == PieceColor.White)
                    _capturedByWhite.Add(capturedType.Value);
                else
                    _capturedByBlack.Add(capturedType.Value);
            }

            string notation = BuildMoveNotation(movingPiece, move, capturedType != null);

            _board.ApplyMove(move);
            _totalPliesCount++;
            if (moverColor == PieceColor.White)
                _whiteMovesCount++;
            else
                _blackMovesCount++;

            if (!_isUnlimitedTime && _incrementSeconds > 0)
            {
                if (moverColor == PieceColor.White)
                    _whiteSeconds += _incrementSeconds;
                else
                    _blackSeconds += _incrementSeconds;
                UpdateClockLabels();
            }

            _lastMove = move;
            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);

            if (_gameStatus == GameStatus.Checkmate)
                notation += "#";
            else if (_gameStatus == GameStatus.Check)
                notation += "+";

            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? FindKingPosition(_board.CurrentTurn)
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
            int plyIndex = Math.Max(0, _analysisTimeline.Count - 1);

            if (moverColor == PieceColor.White)
            {
                _turnCounter++;
                _moveNotations.Add($"{_turnCounter,2}. {notation,-9}");
                _historyLineEndPly.Add(plyIndex);
            }
            else if (_moveNotations.Count > 0 && !_moveNotations[^1].StartsWith("[") && !_moveNotations[^1].StartsWith("   └"))
            {
                _moveNotations[^1] = $"{_moveNotations[^1]} {notation}";
                if (_historyLineEndPly.Count > 0)
                    _historyLineEndPly[^1] = plyIndex;
            }
            else
            {
                if (_turnCounter == 0) _turnCounter = 1;
                _moveNotations.Add($"{_turnCounter,2}. ...       {notation}");
                _historyLineEndPly.Add(plyIndex);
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
            int whiteScore = _capturedByWhite.Sum(GetPiecePoint);
            int blackScore = _capturedByBlack.Sum(GetPiecePoint);

            string whiteDiff = whiteScore > blackScore ? $"  (+{whiteScore - blackScore})" : string.Empty;
            string blackDiff = blackScore > whiteScore ? $"  (+{blackScore - whiteScore})" : string.Empty;

            string whiteText = _capturedByWhite.Count > 0
                ? $"Đã ăn: {FormatCapturedIcons(_capturedByWhite, isBlackVictim: true)}{whiteDiff}"
                : GetSideVietnamese(PieceColor.White);

            string blackText = _capturedByBlack.Count > 0
                ? $"Đã ăn: {FormatCapturedIcons(_capturedByBlack, isBlackVictim: false)}{blackDiff}"
                : GetSideVietnamese(PieceColor.Black);

            lblBottomPlayerSub.Text = BottomStripColor == PieceColor.White ? whiteText : blackText;
            lblTopPlayerSub.Text = TopStripColor == PieceColor.White ? whiteText : blackText;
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
                PieceColor winnerSide = _board.CurrentTurn == PieceColor.White ? PieceColor.Black : PieceColor.White;
                string winnerName = GetPlayerName(winnerSide);
                UpdateTurnStatusPanel(
                    $"🏆 {winnerName.ToUpper()} CHIẾU BÍ!",
                    $"{GetSideVietnamese(winnerSide)} đã giành chiến thắng!"
                );
            }
            else if (_gameStatus is GameStatus.Stalemate or GameStatus.Draw)
            {
                UpdateTurnStatusPanel("🤝 TRẬN ĐẤU HÒA", "Hai bên bất phân thắng bại.");
            }
            else if (_gameStatus == GameStatus.Check)
            {
                PieceColor checkedSide = _board.CurrentTurn;
                UpdateTurnStatusPanel(
                    $"⚠ {GetPlayerName(checkedSide).ToUpper()} ĐANG BỊ CHIẾU!",
                    $"Hãy bảo vệ Vua {GetSideVietnamese(checkedSide)} ngay lập tức."
                );
            }
            else
            {
                PieceColor turnSide = _board.CurrentTurn;
                UpdateTurnStatusPanel(
                    $"●  LƯỢT {GetPlayerName(turnSide).ToUpper()} ({GetSideVietnamese(turnSide).ToUpper()})",
                    $"Chọn quân cờ {GetSideVietnamese(turnSide)} để thực hiện nước đi"
                );
            }

            pnlBottomPlayerCard.Invalidate();
            pnlTopPlayerCard.Invalidate();
            lblBottomPlayerClock.Invalidate();
            lblTopPlayerClock.Invalidate();
            pnlTurnBanner.Invalidate();
        }

        private void UpdateTurnStatusPanel(string title, string sub)
        {
            lblTurnStatus.Text = title;
            lblTurnSub.Text = sub;

            if (!_isAnalysisMode && (_gameStatus is GameStatus.Check or GameStatus.Checkmate))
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
            if (_isAnalysisMode || _gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            PieceColor resigningSide = _isLocalPvP ? _board.CurrentTurn : _humanColor;
            PieceColor winnerSide = resigningSide == PieceColor.White ? PieceColor.Black : PieceColor.White;
            string resignerName = GetPlayerName(resigningSide);

            bool confirmed = ShowGameDialog(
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
                bool confirmed = ShowGameDialog(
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

            PieceColor leftSide = _isLocalPvP ? PieceColor.White : _humanColor;
            PieceColor rightSide = leftSide == PieceColor.White ? PieceColor.Black : PieceColor.White;

            MatchResultType outcome;
            if (isDraw || winnerSide == null)
                outcome = MatchResultType.Draw;
            else if (winnerSide == leftSide)
                outcome = MatchResultType.Victory;
            else
                outcome = MatchResultType.Defeat;

            int leftMoves = leftSide == PieceColor.White ? _whiteMovesCount : _blackMovesCount;
            int rightMoves = rightSide == PieceColor.White ? _whiteMovesCount : _blackMovesCount;

            int leftScore = (leftSide == PieceColor.White ? _capturedByWhite : _capturedByBlack).Sum(GetPiecePoint);
            int rightScore = (rightSide == PieceColor.White ? _capturedByWhite : _capturedByBlack).Sum(GetPiecePoint);

            string leftAcc = $"{Math.Clamp(72 + Math.Max(0, leftScore - rightScore) * 2 + (outcome == MatchResultType.Victory ? 8 : 0), 65, 97)}.{Random.Shared.Next(1, 9)}%";
            string rightAcc = $"{Math.Clamp(72 + Math.Max(0, rightScore - leftScore) * 2 + (outcome == MatchResultType.Defeat ? 8 : 0), 65, 97)}.{Random.Shared.Next(1, 9)}%";

            string remainingTimeText = _isUnlimitedTime
                ? "Không giới hạn"
                : $"{FormatClock(_whiteSeconds)} (Trắng) / {FormatClock(_blackSeconds)} (Đen)";

            int matDiff = _capturedByWhite.Sum(GetPiecePoint) - _capturedByBlack.Sum(GetPiecePoint);
            double finalEval = _plyEvalHistory.Count > 0 ? _plyEvalHistory[^1] : matDiff;
            string evalText = isDraw || Math.Abs(finalEval) < 0.05
                ? "0.0 (Thế cân bằng)"
                : (finalEval > 0 ? $"+{finalEval:0.0} (Ưu thế Trắng)" : $"{finalEval:0.0} (Ưu thế Đen)");

            string highlightText = matDiff == 0
                ? $"{_totalPliesCount} nước • Cân bằng lực lượng"
                : $"{_totalPliesCount} nước • Hơn {Math.Abs(matDiff)} điểm";

            var summary = new MatchResultSummary(
                Outcome: outcome,
                ModeTitle: _roomHeaderTitle,
                ReasonSubtitle: reason,
                PlayerName: GetPlayerName(leftSide),
                PlayerSideSubtitle: $"Cầm {GetSideVietnamese(leftSide)}",
                PlayerMovesCount: leftMoves,
                PlayerAccuracy: leftAcc,
                OpponentName: GetPlayerName(rightSide),
                OpponentSideSubtitle: $"Cầm {GetSideVietnamese(rightSide)}",
                OpponentMovesCount: rightMoves,
                OpponentAccuracy: rightAcc,
                HighlightMovesText: highlightText,
                RemainingTimeText: remainingTimeText,
                EvalSummaryText: evalText,
                TotalMoves: _turnCounter,
                IsLocalPvP: _isLocalPvP,
                EvalHistory: _plyEvalHistory.ToList()
            );

            LastCompletedMatchSummary = summary;
            RecordCompletedMatch(winnerSide, reason, isDraw, summary);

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
                    if (this.FindForm() is Form1 rematchForm)
                    {
                        rematchForm.NavigateTo(new GameView(_config));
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

        private void RecordCompletedMatch(PieceColor? winnerSide, string reason, bool isDraw, MatchResultSummary summary)
        {
            if (_isPracticeMode && _practiceLevel > 0)
            {
                try
                {
                    bool playerWon = !isDraw && winnerSide == _humanColor;
                    BotSelectionView.RecordPracticeMatchResult(_practiceLevel, playerWon, _undoUsedCount);
                }
                catch
                {
                    // Không làm gián đoạn việc ghi nhận lịch sử trận đấu
                }
            }

            var currentUser = LoginView.CurrentAccount;
            PieceColor accountSide = _isLocalPvP ? PieceColor.White : _humanColor;

            if (currentUser != null && _isLocalPvP)
            {
                string accountDisplay = !string.IsNullOrWhiteSpace(currentUser.FullName)
                    ? currentUser.FullName.Trim()
                    : currentUser.Username;

                if (!string.IsNullOrWhiteSpace(accountDisplay) &&
                    string.Equals(_blackDisplayName, accountDisplay, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(_whiteDisplayName, accountDisplay, StringComparison.OrdinalIgnoreCase))
                {
                    accountSide = PieceColor.Black;
                }
            }

            bool accountWon = !isDraw && winnerSide == accountSide;
            string outcomeCode = (isDraw || winnerSide == null) ? "Draw" : (accountWon ? "Win" : "Loss");
            string resultLabel = (isDraw || winnerSide == null) ? "Hòa" : (accountWon ? "Thắng" : "Thua");
            string opponentName = accountSide == PieceColor.White ? _blackDisplayName : _whiteDisplayName;
            int totalMovesPlayed = _turnCounter > 0 ? _turnCounter : _totalPliesCount;

            string shortModeTitle = _config.Mode switch
            {
                GameMode.PracticeVsBot => "Đấu Luyện AI",
                GameMode.StandardLocalPvP => "Đấu Thường 1vs1",
                GameMode.ArcadeQuickBot => "Giải Trí 52 Thẻ",
                GameMode.ArcadeLocalRoom => "Giải Trí 52 Thẻ",
                _ => "Cờ Vua Tiêu Chuẩn"
            };

            string shortModeSub = _config.Mode switch
            {
                GameMode.PracticeVsBot => $"Cấp {_practiceLevel:D2} • {PracticeTierTitles[_practiceLevel]} • {_timeControlText}",
                GameMode.StandardLocalPvP => $"Cùng máy • {_timeControlText}",
                GameMode.ArcadeQuickBot => $"VS Bot • {_timeControlText}",
                GameMode.ArcadeLocalRoom => $"Phòng 1vs1 • {_timeControlText}",
                _ => _timeControlText
            };

            string opponentSub = $"Cầm {GetSideVietnamese(accountSide)} • {totalMovesPlayed} nước";

            // 1. Ghi trực tiếp vào Data/match_history.json cho ProfileView
            ProfileView.RecordMatchResult(
                modeTitle: shortModeTitle,
                modeSub: shortModeSub,
                opponentName: opponentName,
                opponentSub: opponentSub,
                outcome: outcomeCode
            );

            // 2. Lưu kèm chi tiết biên bản vào accounts.json
            if (currentUser != null)
            {
                int elapsedSeconds = Math.Max(1, (int)(DateTime.Now - _matchStartedAt).TotalSeconds);

                currentUser.MatchHistory ??= new List<MatchHistoryRecord>();
                currentUser.MatchHistory.Insert(0, new MatchHistoryRecord
                {
                    PlayedAt = DateTime.Now,
                    ModeTitle = _roomHeaderTitle,
                    OpponentName = opponentName,
                    PlayerSide = GetSideVietnamese(accountSide),
                    Result = resultLabel,
                    Reason = reason,
                    TotalMoves = totalMovesPlayed,
                    TotalPlies = _totalPliesCount,
                    DurationSeconds = elapsedSeconds,
                    Accuracy = accountSide == PieceColor.White ? summary.PlayerAccuracy : summary.OpponentAccuracy,
                    MovesNotation = string.Join(" | ", _moveNotations)
                });

                if (currentUser.MatchHistory.Count > 100)
                {
                    currentUser.MatchHistory.RemoveRange(100, currentUser.MatchHistory.Count - 100);
                }

                LocalAccountStorage.UpdateAccount(currentUser);
            }

            MatchRecorded?.Invoke(summary);
        }

        // ==================== CHẾ ĐỘ PHÂN TÍCH VÁN ĐẤU SAU TRẬN ====================
        private static double EvaluateBoardPositionScore(BoardState board)
        {
            double score = 0.0;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var p = board.GetPieceAt(new Position(r, c));
                    if (p == null) continue;

                    double val = p.Type switch
                    {
                        PieceType.Queen => 9.0,
                        PieceType.Rook => 5.0,
                        PieceType.Bishop => 3.2,
                        PieceType.Knight => 3.0,
                        PieceType.Pawn => 1.0,
                        _ => 0.0
                    };

                    if ((r is 3 or 4) && (c is 3 or 4))
                        val += 0.25;

                    score += p.Color == PieceColor.White ? val : -val;
                }
            }
            return Math.Round(score, 1);
        }

        private Button CreateAnalysisNavButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(236, 228, 212),
                ForeColor = Color.FromArgb(48, 38, 28),
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(185, 170, 145);
            btn.FlatAppearance.BorderSize = 1;
            SetRoundedRegion(btn, 8);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void EnterPostMatchAnalysisMode()
        {
            _isAnalysisMode = true;
            _selectedPos = null;
            _currentValidMoves.Clear();
            _hintMove = null;
            _isTargetingCard = false;
            _cardHighlightSquares.Clear();

            if (pnlHeldCardBox != null) pnlHeldCardBox.Visible = false;
            if (btnUndoMove != null) btnUndoMove.Visible = false;
            btnHint.Visible = false;
            btnResign.Enabled = false;

            if (pnlAnalysisBox != null) pnlAnalysisBox.Visible = true;
            if (btnAnaBestMove != null) btnAnaBestMove.Visible = !_isEntertainmentMode;

            pnlBottomPlayerCard.Invalidate();
            pnlTopPlayerCard.Invalidate();
            lblBottomPlayerClock.Invalidate();
            lblTopPlayerClock.Invalidate();

            LayoutMatchUI();
            JumpToAnalysisPly(_analysisTimeline.Count - 1);
        }

        private void JumpToAnalysisPly(int targetPly, bool syncHistorySelection = true)
        {
            if (!_isAnalysisMode || _analysisTimeline.Count == 0) return;

            _analysisPlyIndex = Math.Clamp(targetPly, 0, _analysisTimeline.Count - 1);
            _hintMove = null;

            var snap = _analysisTimeline[_analysisPlyIndex];
            _board = CloneBoardForSimulation(snap.Board);
            _lastMove = snap.LastMove;

            _capturedByWhite.Clear();
            _capturedByWhite.AddRange(snap.CapturedByWhite);
            _capturedByBlack.Clear();
            _capturedByBlack.AddRange(snap.CapturedByBlack);

            var evalStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _checkedKingPos = (evalStatus == GameStatus.Check || evalStatus == GameStatus.Checkmate)
                ? FindKingPosition(_board.CurrentTurn)
                : null;

            double evalScore = snap.EvalScore;
            string evalStr = Math.Abs(evalScore) < 0.05
                ? "0.0 (Cân bằng)"
                : (evalScore > 0 ? $"+{evalScore:0.0} Trắng ưu" : $"{evalScore:0.0} Đen ưu");

            int maxPly = _analysisTimeline.Count - 1;
            if (lblAnalysisInfo != null)
                lblAnalysisInfo.Text = $"Bước {_analysisPlyIndex}/{maxPly}  •  {evalStr}";

            if (btnAnaFirst != null) btnAnaFirst.Enabled = _analysisPlyIndex > 0;
            if (btnAnaPrev != null) btnAnaPrev.Enabled = _analysisPlyIndex > 0;
            if (btnAnaNext != null) btnAnaNext.Enabled = _analysisPlyIndex < maxPly;
            if (btnAnaLast != null) btnAnaLast.Enabled = _analysisPlyIndex < maxPly;

            if (syncHistorySelection && lstMoveHistory != null && _historyLineEndPly.Count > 0)
            {
                _suppressHistorySelectionEvent = true;
                try
                {
                    if (_analysisPlyIndex == 0)
                    {
                        lstMoveHistory.ClearSelected();
                    }
                    else
                    {
                        int matchLine = -1;
                        for (int i = 0; i < _historyLineEndPly.Count; i++)
                        {
                            if (_historyLineEndPly[i] >= _analysisPlyIndex)
                            {
                                matchLine = i;
                                break;
                            }
                        }
                        if (matchLine >= 0 && matchLine < lstMoveHistory.Items.Count)
                        {
                            lstMoveHistory.SelectedIndex = matchLine;
                        }
                    }
                }
                finally
                {
                    _suppressHistorySelectionEvent = false;
                }
            }

            UpdateCapturedDisplays();
            CapNhatGiaoDienBanCo();
            UpdateTurnStatusPanel($"🔍 PHÂN TÍCH: {snap.Description.ToUpper()}", "Dùng < > hoặc bấm vào biên bản để xem từng nước.");
        }

        private async void BtnAnaBestMove_Click(object? sender, EventArgs e)
        {
            if (!_isAnalysisMode || _isEntertainmentMode || _isAiThinking || btnAnaBestMove == null) return;

            PieceColor sideToMove = _board.CurrentTurn;
            _isAiThinking = true;
            btnAnaBestMove.Enabled = false;
            btnAnaBestMove.Text = "⏳ Đang tính nước tối ưu...";

            _hintMove = await Task.Run(() => _aiSolver.FindBestMove(_board, sideToMove, depth: 3));

            _isAiThinking = false;
            if (!btnAnaBestMove.IsDisposed)
            {
                btnAnaBestMove.Enabled = true;
                btnAnaBestMove.Text = "✦ Phân tích nước tốt nhất tại thế cờ này";
            }

            if (_hintMove != null)
            {
                var piece = _board.GetPieceAt(_hintMove.From);
                string bestNote = BuildMoveNotation(piece, _hintMove, _board.GetPieceAt(_hintMove.To) != null);
                UpdateTurnStatusPanel(
                    $"✦ GỢI Ý CHO {GetSideVietnamese(sideToMove).ToUpper()}: {bestNote}",
                    "Ô màu xanh dương trên bàn cờ là nước đi tối ưu của AI."
                );
            }
            else
            {
                UpdateTurnStatusPanel("✦ KHÔNG CÒN NƯỚC ĐI HỢP LỆ", "Thế cờ tại thời điểm này đã kết thúc.");
            }

            CapNhatGiaoDienBanCo();
        }

        private void ExitRoomToPreviousView()
        {
            _clockTimer?.Stop();
            _broadcastTimer?.Stop();
            if (this.FindForm() is Form1 mainForm)
            {
                if (_config.Mode == GameMode.PracticeVsBot)
                    mainForm.NavigateTo(new BotSelectionView());
                else if (_config.Mode is GameMode.ArcadeQuickBot or GameMode.ArcadeLocalRoom)
                    mainForm.NavigateTo(new CasualRoomView(isArcadeMode: true));
                else if (_config.Mode == GameMode.StandardLocalPvP)
                    mainForm.NavigateTo(new CasualRoomView(isArcadeMode: false));
                else
                    mainForm.NavigateTo(new LobbyView());
            }
        }

        // ==================== HỘP THOẠI THÔNG BÁO ĐỒNG BỘ ====================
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

            int dialogWidth = Math.Max(510, confirmW + cancelW + 84);
            int msgAvailW = dialogWidth - 48;
            int measuredMsgH = TextRenderer.MeasureText(
                message,
                msgFont,
                new Size(msgAvailW, 0),
                TextFormatFlags.WordBreak
            ).Height;
            int msgBoxH = Math.Max(78, measuredMsgH + 22);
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
            if (_cells == null) return;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var btn = _cells[r, c];
                    if (btn == null || btn.IsDisposed) continue;

                    var pos = new Position(r, c);
                    bool isLightSquare = (r + c) % 2 == 0;
                    Color baseColor = isLightSquare ? ThemeManager.BoardLight : ThemeManager.BoardDark;

                    if (_isTargetingCard && _cardFirstTargetPos == pos)
                        btn.BackColor = Color.FromArgb(140, 210, 255);
                    else if (_checkedKingPos != null && _checkedKingPos == pos)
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

            int sideCardW = Math.Clamp((int)(shellW * 0.28), 340, 410);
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

            // 1. Thẻ người chơi phía trên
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
            lblTopPlayerName.Width = Math.Max(120, rightEdgeForTopText - 70);
            lblTopPlayerSub.Width = Math.Max(120, rightEdgeForTopText - 70);

            // 2. Khung bàn cờ ở giữa
            pnlBoardFrame.Bounds = new Rectangle(leftStartX, pnlTopPlayerCard.Bottom + stripGap, frameSide, frameSide);
            pnlBoardGrid.Bounds = new Rectangle(framePad, framePad, boardSide, boardSide);

            if (pnlCardBroadcast != null && lblBroadcastHeader != null && lblBroadcastCardTitle != null && lblBroadcastDetail != null)
            {
                int boxW = Math.Min(460, Math.Max(320, frameSide - 28));
                pnlCardBroadcast.Bounds = new Rectangle((frameSide - boxW) / 2, 14, boxW, 74);
                lblBroadcastHeader.Width = boxW - 26;
                lblBroadcastCardTitle.Width = boxW - 26;
                lblBroadcastDetail.Width = boxW - 26;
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

            // 3. Thẻ người chơi phía dưới
            pnlBottomPlayerCard.Bounds = new Rectangle(leftStartX, pnlBoardFrame.Bottom + stripGap, frameSide, stripH);
            lblBottomPlayerClock.Location = new Point(frameSide - lblBottomPlayerClock.Width - 12, (stripH - lblBottomPlayerClock.Height) / 2);
            lblBottomPlayerName.Width = lblBottomPlayerClock.Left - 72;
            lblBottomPlayerSub.Width = lblBottomPlayerClock.Left - 72;

            // 4. Bảng điều khiển bên phải
            int sideX = leftStartX + frameSide + colGap;
            pnlSideCard.Bounds = new Rectangle(sideX, leftStartY, sideCardW, totalLeftH);

            int sideInnerW = sideCardW - 36;
            pnlTurnBanner.Width = sideInnerW;
            lblTurnStatus.Width = sideInnerW - 20;
            lblTurnSub.Width = sideInnerW - 20;

            int bottomMargin = 18;
            int btnGap = 10;
            int leaveY = totalLeftH - bottomMargin - 42;
            int resignY = leaveY - btnGap - 38;
            int row1Y = resignY - btnGap - 38;

            btnBackLobby.Bounds = new Rectangle(18, leaveY, sideInnerW, 42);
            btnResign.Bounds = new Rectangle(18, resignY, sideInnerW, 38);

            int halfBtnW = (sideInnerW - btnGap) / 2;
            btnFlipBoard.Bounds = new Rectangle(18, row1Y, halfBtnW, 38);
            btnSound.Bounds = new Rectangle(18 + halfBtnW + btnGap, row1Y, sideInnerW - halfBtnW - btnGap, 38);

            int topOfControlsY = row1Y;
            if (btnUndoMove != null && btnUndoMove.Visible)
            {
                int undoY = topOfControlsY - btnGap - 38;
                btnUndoMove.Bounds = new Rectangle(18, undoY, sideInnerW, 38);
                topOfControlsY = undoY;
            }

            if (btnHint.Visible)
            {
                int hintY = topOfControlsY - btnGap - 40;
                btnHint.Bounds = new Rectangle(18, hintY, sideInnerW, 40);
                topOfControlsY = hintY;
            }

            if (pnlAnalysisBox != null && pnlAnalysisBox.Visible)
            {
                bool showBestMoveBtn = btnAnaBestMove != null && !_isEntertainmentMode;
                int anaBoxH = showBestMoveBtn ? 114 : 76;
                int anaY = topOfControlsY - btnGap - anaBoxH;
                pnlAnalysisBox.Bounds = new Rectangle(18, anaY, sideInnerW, anaBoxH);
                if (lblAnalysisInfo != null)
                    lblAnalysisInfo.Width = sideInnerW - 24;

                int navGap = 8;
                int navW = (sideInnerW - 24 - navGap * 3) / 4;
                if (btnAnaFirst != null) btnAnaFirst.Bounds = new Rectangle(12, 34, navW, 32);
                if (btnAnaPrev != null) btnAnaPrev.Bounds = new Rectangle(12 + (navW + navGap), 34, navW, 32);
                if (btnAnaNext != null) btnAnaNext.Bounds = new Rectangle(12 + (navW + navGap) * 2, 34, navW, 32);
                if (btnAnaLast != null) btnAnaLast.Bounds = new Rectangle(12 + (navW + navGap) * 3, 34, sideInnerW - 24 - (navW + navGap) * 3, 32);
                if (btnAnaBestMove != null)
                {
                    btnAnaBestMove.Visible = showBestMoveBtn;
                    if (showBestMoveBtn)
                        btnAnaBestMove.Bounds = new Rectangle(12, 72, sideInnerW - 24, 34);
                }

                topOfControlsY = anaY;
            }

            if (pnlHeldCardBox != null && pnlHeldCardBox.Visible)
            {
                int cardBoxY = topOfControlsY - btnGap - 104;
                pnlHeldCardBox.Bounds = new Rectangle(18, cardBoxY, sideInnerW, 104);
                if (btnToggleCardPrivacy != null)
                    btnToggleCardPrivacy.Location = new Point(sideInnerW - 90, 6);
                if (lblHeldCardTier != null)
                    lblHeldCardTier.Width = sideInnerW - 106;
                if (lblHeldCardName != null)
                    lblHeldCardName.Width = sideInnerW - 24;
                if (btnUseHeldCard != null)
                    btnUseHeldCard.Width = sideInnerW - 24;
                topOfControlsY = cardBoxY;
            }

            int historyTop = 128;
            int historyH = Math.Max(84, topOfControlsY - historyTop - 14);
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