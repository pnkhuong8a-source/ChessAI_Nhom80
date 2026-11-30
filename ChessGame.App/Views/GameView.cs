using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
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

        private enum BotPlaystylePersona
        {
            ClassicBalanced,    // Cân bằng cổ điển: kiểm soát trung tâm e4/d4
            AggressiveAttacker, // Tấn công chủ động: ưu tiên chiếu, bắt quân, đẩy cánh
            SolidPositional,    // Chắc chắn thực dụng: giữ cấu trúc tốt, phát triển an toàn
            FlankHypermodern    // Linh hoạt cánh: mở cờ c4, Nf3, g3/b3
        }

        private enum TacticalCardEffect
        {
            // Cấp 1
            RevivePawn,         // Hồi sinh 1 Tốt về hàng xuất phát
            PawnSprint,         // Đẩy 1 Tốt tiến thẳng 2 ô
            AllySwap,           // Hoán đổi vị trí 2 quân đồng minh (trừ Vua)
            RetreatMinorPiece,  // Rút 1 Mã/Tượng từ nửa sân địch về hàng xuất phát

            // Cấp 2
            SmiteEnemyPawn,     // Loại bỏ 1 Tốt của đối thủ
            ReviveMinorPiece,   // Hồi sinh 1 Mã hoặc Tượng
            KnightLeap,         // Cho 1 Xe hoặc Tượng nhảy 1 nước như Mã
            RoyalSwitch,        // Hoán đổi vị trí Vua và 1 Xe đồng minh bất kỳ

            // Cấp 3
            SnipeMajorMinor,    // Loại bỏ 1 Xe, Mã hoặc Tượng của đối thủ
            PromoteToRook,      // Phong 1 Tốt thành Xe ngay lập tức
            SummonRook,         // Triệu hồi 1 Xe đồng minh vào ô trống hàng xuất phát
            AdjacentStrike,     // Chọn 1 Mã/Tượng tiêu diệt 1 Tốt địch nằm kề cạnh

            // Cấp 4 (Tối đa)
            InstantQueen,       // Phong 1 Tốt của bạn thành Hậu ngay lập tức
            DoubleTurn,         // Nhận thêm 1 lượt đi liên tiếp
            MeteorStrike,       // Tiêu diệt 1 quân bất kỳ của đối thủ (trừ Vua và Hậu)
            SummonQueen         // Triệu hồi 1 Hậu đồng minh vào ô trống hàng xuất phát
        }

        private sealed class TacticalCard
        {
            public int Tier { get; init; } // 1..4
            public string TierName { get; init; } = string.Empty;
            public string Name { get; init; } = string.Empty;
            public string Symbol { get; init; } = "✦";
            public string Description { get; init; } = string.Empty;
            public Color AccentColor { get; init; }
            public TacticalCardEffect Effect { get; init; }
        }

        private static readonly (string Name, string Handle, string Symbol, Color Accent)[] RealisticPlayerPool =
        {
            ("Minh Anh", "@minhanh_hn", "♞", Color.FromArgb(58, 114, 88)),
            ("Quang Huy", "@quanghuy04", "♜", Color.FromArgb(48, 96, 148)),
            ("Linh Chi", "@linhchi_chess", "♝", Color.FromArgb(136, 74, 156)),
            ("Tuấn Kiệt", "@tuankiet2k5", "♞", Color.FromArgb(168, 92, 46)),
            ("Thảo Vy", "@thaovy_03", "♛", Color.FromArgb(156, 62, 82)),
            ("Đức Mạnh", "@ducmanh_bk", "♜", Color.FromArgb(44, 108, 124)),
            ("Khánh Linh", "@khanhlinh22", "♝", Color.FromArgb(72, 122, 68)),
            ("Gia Bảo", "@giabao_vn", "♟", Color.FromArgb(124, 88, 52)),
            ("Thanh Tùng", "@thanhtung98", "♜", Color.FromArgb(52, 86, 138)),
            ("Ngọc Hân", "@ngochan_04", "♞", Color.FromArgb(148, 68, 118)),
            ("Hoàng Long", "@hoanglong_chess", "♛", Color.FromArgb(162, 74, 52)),
            ("Phương Thảo", "@phuongthao02", "♝", Color.FromArgb(64, 118, 104)),
            ("Anh Khoa", "@anhkhoa_sg", "♞", Color.FromArgb(78, 96, 152)),
            ("Bảo Trâm", "@baotram_05", "♟", Color.FromArgb(138, 84, 62)),
            ("Trung Hiếu", "@trunghieu99", "♜", Color.FromArgb(56, 112, 76)),
            ("Minh Quân", "@minhquan_2k4", "♝", Color.FromArgb(118, 72, 148)),
            ("Hà My", "@hamy_chess", "♞", Color.FromArgb(164, 82, 76)),
            ("Việt Hoàng", "@viethoang01", "♜", Color.FromArgb(46, 102, 132)),
            ("Yến Nhi", "@yennhi_2k3", "♛", Color.FromArgb(142, 68, 96)),
            ("Thành Đạt", "@thanhdat_hn", "♟", Color.FromArgb(68, 106, 64))
        };

        private static readonly TacticalCard[] AllTacticalCards =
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

        /// <summary>
        /// Tạo hồ sơ đối thủ ẩn danh ngang trình độ (Elo ±55) khi ghép trận Đấu Giải Trí không tìm thấy người chơi thật.
        /// </summary>
        public static MatchOpponentProfile CreateDisguisedEntertainmentOpponent(int playerElo)
        {
            int baseElo = playerElo > 0 ? playerElo : 1000;
            int eloOffset = Random.Shared.Next(-55, 56);
            int matchedElo = Math.Max(600, baseElo + eloOffset);

            var pick = RealisticPlayerPool[Random.Shared.Next(RealisticPlayerPool.Length)];
            return new MatchOpponentProfile
            {
                DisplayName = pick.Name,
                Handle = pick.Handle,
                Elo = matchedElo,
                AvatarSymbol = pick.Symbol,
                AvatarAccent = pick.Accent
            };
        }

        private static bool LooksLikeObviousBotProfile(MatchOpponentProfile profile)
        {
            if (profile == null || string.IsNullOrWhiteSpace(profile.DisplayName))
                return true;

            string name = profile.DisplayName.Trim();
            string handle = profile.Handle?.Trim() ?? string.Empty;
            return name.Contains("bot", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("ai", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("máy", StringComparison.OrdinalIgnoreCase)
                   || name.Contains("giải trí", StringComparison.OrdinalIgnoreCase)
                   || handle.Contains("bot", StringComparison.OrdinalIgnoreCase)
                   || handle.Contains("_ai", StringComparison.OrdinalIgnoreCase)
                   || profile.AvatarSymbol == "🤖";
        }

        private static readonly object StatsStorageLock = new();
        private static readonly string ReputationFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChessGameApp",
            "reputation_store.json");

        private BoardState _board = new BoardState();
        private readonly AISolver _aiSolver = new AISolver();
        private readonly BoardSquareButton[,] _cells = new BoardSquareButton[8, 8];
        private readonly Dictionary<string, Image> _pieceImages = new();

        private readonly MatchOpponentProfile _opponent;
        private readonly PieceColor _playerColor;
        private readonly PieceColor _opponentColor;
        private readonly string _timeControl;
        private readonly string _roomHeaderTitle;
        private readonly bool _returnToCasualRoom;
        private readonly bool _isUnlimitedTime;
        private readonly int _practiceLevel;
        private readonly bool _isPracticeMode;
        private readonly bool _isRankedMatch;
        private readonly bool _isEntertainmentMode;
        private readonly BotPlaystylePersona _opponentPersona;

        private Position? _selectedPos = null;
        private List<MoveCommand> _currentValidMoves = new();
        private MoveCommand? _hintMove = null;
        private MoveCommand? _lastMove = null;
        private Position? _checkedKingPos = null;
        private GameStatus _gameStatus = GameStatus.Playing;
        private bool _isAiThinking = false;
        private bool _isBoardFlipped = false;
        private bool _openingStarted = false;
        private int _undoUsedCount = 0;

        // Trạng thái Thẻ Bài Chiến Thuật của NGƯỜI CHƠI (mốc 10 nước của bạn, Cấp 1 -> Cấp 4)
        private int _playerMovesCount = 0;
        private int _lastCardDraftPlayerMove = 0;
        private TacticalCard? _heldCard = null;
        private bool _isTargetingCard = false;
        private Position? _cardFirstTargetPos = null;
        private readonly List<Position> _cardHighlightSquares = new();
        private bool _extraTurnActive = false;

        // Trạng thái Thẻ Bài Chiến Thuật của ĐỐI THỦ (mốc 10 nước của đối thủ, Cấp 1 -> Cấp 4)
        private int _opponentMovesCount = 0;
        private int _lastCardDraftOpponentMove = 0;
        private TacticalCard? _opponentHeldCard = null;
        private int _opponentCardHeldTurns = 0;
        private bool _opponentExtraTurnActive = false;
        private string? _pendingOpponentDrawNotice = null;

        // Thống kê quân đã ăn & lịch sử nước đi
        private readonly List<PieceType> _capturedByPlayer = new();
        private readonly List<PieceType> _capturedByOpponent = new();
        private readonly List<string> _moveNotations = new();
        private readonly List<MoveHistorySnapshot> _moveSnapshots = new();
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
        private Label? lblOpponentCardBadge;
        private Label lblOpponentClock = null!;

        private Panel pnlBoardFrame = null!;
        private Panel pnlBoardGrid = null!;

        // Bảng công khai thẻ bài khi kích hoạt (hiển thị cho cả 2 phía)
        private Panel? pnlCardBroadcast;
        private Label? lblBroadcastHeader;
        private Label? lblBroadcastCardTitle;
        private Label? lblBroadcastDetail;
        private System.Windows.Forms.Timer? _broadcastTimer;
        private Color _broadcastAccent = Color.FromArgb(58, 132, 86);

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

        // Khung hiển thị Thẻ bài đang giữ của người chơi (Chế độ Giải trí)
        private Panel? pnlHeldCardBox;
        private Label? lblHeldCardTier;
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

        public GameView()
            : this(
                CreateDisguisedEntertainmentOpponent(LoginView.CurrentAccount?.Elo ?? 1000),
                CasualRoomView.ResolvePlayerColor("Ngẫu nhiên"),
                "10+0",
                "ĐẤU THƯỜNG • TIÊU CHUẨN",
                returnToCasualRoom: true,
                practiceLevel: 0)
        {
        }

        public GameView(
            MatchOpponentProfile opponent,
            PieceColor playerColor,
            string timeControl,
            string roomHeaderTitle,
            bool returnToCasualRoom = true,
            int practiceLevel = 0)
        {
            _playerColor = playerColor;
            _opponentColor = playerColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            _isBoardFlipped = (_playerColor == PieceColor.Black);

            _timeControl = string.IsNullOrWhiteSpace(timeControl) ? "10+0" : timeControl;
            _roomHeaderTitle = string.IsNullOrWhiteSpace(roomHeaderTitle) ? "ĐẤU THƯỜNG • TIÊU CHUẨN" : roomHeaderTitle;
            _returnToCasualRoom = returnToCasualRoom;
            _isUnlimitedTime = string.Equals(_timeControl, "Tự do", StringComparison.OrdinalIgnoreCase);
            _practiceLevel = practiceLevel;

            _isPracticeMode = practiceLevel > 0 || _roomHeaderTitle.Contains("ĐẤU LUYỆN", StringComparison.OrdinalIgnoreCase);
            _isRankedMatch = _roomHeaderTitle.Contains("RANK", StringComparison.OrdinalIgnoreCase);
            _isEntertainmentMode = _roomHeaderTitle.Contains("GIẢI TRÍ", StringComparison.OrdinalIgnoreCase)
                                   || _roomHeaderTitle.Contains("THẺ BÀI", StringComparison.OrdinalIgnoreCase);

            // Trong Đấu Giải Trí, nếu phòng ghép truyền hồ sơ bot lộ hoặc lệch trình độ quá xa,
            // tự động chuyển sang hồ sơ người chơi ẩn danh có Elo ngang bằng người chơi.
            int myElo = LoginView.CurrentAccount?.Elo ?? 1000;
            if (_isEntertainmentMode && (LooksLikeObviousBotProfile(opponent) || Math.Abs(opponent.Elo - myElo) > 160))
            {
                _opponent = CreateDisguisedEntertainmentOpponent(myElo);
            }
            else
            {
                _opponent = opponent;
            }

            // Mỗi ván chọn ngẫu nhiên 1 phong cách chơi để AI không lặp lại cùng 1 kịch bản
            var personas = Enum.GetValues<BotPlaystylePersona>();
            _opponentPersona = personas[Random.Shared.Next(personas.Length)];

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
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateOpponentHeldCardUI();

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
            if (lblMatchBadge != null && !lblMatchBadge.IsDisposed)
            {
                lblMatchBadge.Text = $"✦ Uy tín: {CasualRoomView.GetEffectiveReputation()}/100   •   ● {_timeControl}";
            }
            LayoutMatchUI();
            CapNhatGiaoDienBanCo();

            this.BeginInvoke((System.Windows.Forms.MethodInvoker)(() =>
            {
                if (!this.IsDisposed)
                {
                    CapNhatGiaoDienBanCo();
                    UpdateOpponentHeldCardUI();
                    pnlBoardGrid?.Refresh();
                }
            }));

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
                Size = new Size(640, 34),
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

            // Huy hiệu hiển thị Cấp độ thẻ đối thủ đang giữ (ẩn tên thẻ cho đến khi kích hoạt)
            if (_isEntertainmentMode)
            {
                lblOpponentCardBadge = new Label
                {
                    Text = "🎴 Chưa có thẻ",
                    Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                    Size = new Size(128, 32),
                    TextAlign = ContentAlignment.MiddleCenter,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true
                };
                SetRoundedRegion(lblOpponentCardBadge, 10);
                lblOpponentCardBadge.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Color borderCol = _opponentHeldCard != null
                        ? _opponentHeldCard.AccentColor
                        : Color.FromArgb(80, ThemeManager.Primary);
                    using var pen = new Pen(borderCol, _opponentHeldCard != null ? 1.8f : 1f);
                    e.Graphics.DrawRectangle(pen, 1, 1, lblOpponentCardBadge.Width - 3, lblOpponentCardBadge.Height - 3);
                };
                pnlOpponentCard.Controls.Add(lblOpponentCardBadge);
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

            // 2b-bis. Bảng thông báo công khai thẻ bài khi kích hoạt (cả hai bên đều thấy rõ tên thẻ)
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
                Text = $"●  LƯỢT CỦA BẠN ({GetSideVietnamese(_playerColor).ToUpper()})",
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
                Text = $"Chọn quân cờ {GetSideVietnamese(_playerColor)} để bắt đầu nước đi",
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
                SelectionMode = SelectionMode.None
            };
            pnlHistoryBox.Controls.Add(lstMoveHistory);

            // Khung THẺ BÀI ĐANG GIỮ của người chơi (chỉ hiển thị trong Chế độ Đấu Giải Trí)
            if (_isEntertainmentMode)
            {
                pnlHeldCardBox = new Panel
                {
                    Height = 92,
                    Tag = "sidebar"
                };
                SetRoundedRegion(pnlHeldCardBox, 14);
                pnlHeldCardBox.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Color borderCol = _heldCard != null ? _heldCard.AccentColor : Color.FromArgb(70, ThemeManager.Primary);
                    using var pen = new Pen(borderCol, _heldCard != null ? 2f : 1.2f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnlHeldCardBox.Width - 3, pnlHeldCardBox.Height - 3);
                };
                pnlSideCard.Controls.Add(pnlHeldCardBox);

                lblHeldCardTier = new Label
                {
                    Text = "THẺ BÀI CỦA BẠN (NƯỚC THỨ 10 • CẤP 1)",
                    Font = new Font("Consolas", 7.9f, FontStyle.Bold),
                    Location = new Point(12, 6),
                    Size = new Size(340, 18),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };
                pnlHeldCardBox.Controls.Add(lblHeldCardTier);

                lblHeldCardName = new Label
                {
                    Text = "Chưa có thẻ bài đang giữ",
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    Location = new Point(12, 24),
                    Size = new Size(340, 24),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Tag = "primary"
                };
                pnlHeldCardBox.Controls.Add(lblHeldCardName);

                btnUseHeldCard = new Button
                {
                    Text = "Rút thẻ ở nước thứ 10 của bạn",
                    Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                    Location = new Point(12, 52),
                    Size = new Size(340, 32),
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
                Size = new Size(94, 36),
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
                    FinishMatchAndReturn(
                        $"Hết giờ! {_opponent.DisplayName} giành chiến thắng trận đấu.",
                        playerWon: false,
                        isResignation: false);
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
                    FinishMatchAndReturn(
                        $"Hết giờ! Bạn đã giành chiến thắng trước {_opponent.DisplayName}.",
                        playerWon: true,
                        isResignation: false);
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

            if (_isTargetingCard && _cardHighlightSquares.Contains(pos))
            {
                int ringInset = 5;
                Color ringColor = _heldCard?.AccentColor ?? Color.FromArgb(182, 54, 54);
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
            if (_isAiThinking || _board.CurrentTurn != _playerColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (sender is not Button btn || btn.Tag is not Position clickedPos) return;

            // 1. Nếu đang chọn mục tiêu cho Thẻ Bài Chiến Thuật
            if (_isTargetingCard && _heldCard != null)
            {
                HandleCardTargetSquareClick(clickedPos);
                return;
            }

            // 2. Thực hiện nước đi cờ bình thường
            var chosenMove = _currentValidMoves.FirstOrDefault(m => m.To == clickedPos);
            if (chosenMove != null)
            {
                _selectedPos = null;
                _currentValidMoves.Clear();
                _hintMove = null;
                _pendingOpponentDrawNotice = null;

                bool consumeExtraTurn = _extraTurnActive;
                _extraTurnActive = false;

                ThucHienNuocDi(chosenMove);

                // Kiểm tra mốc mỗi 10 nước đi CỦA RIÊNG NGƯỜI CHƠI ở Chế độ Giải Trí
                TryTriggerPlayerTenMoveCardDraft();

                if (consumeExtraTurn && _gameStatus is GameStatus.Playing or GameStatus.Check)
                {
                    SetBoardCurrentTurn(_board, _playerColor);
                    RefreshTurnBannerAfterMove();
                    UpdateTurnStatusPanel("⏳ LƯỢT ĐI KÉP ĐANG KÍCH HOẠT!", "Bạn được đi thêm 1 nước liên tiếp!");
                    return;
                }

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
            if (_isAiThinking) return;

            _isAiThinking = true;
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateTurnStatusPanel($"⏳ {_opponent.DisplayName.ToUpper()} ĐANG SUY NGHĨ...", "Đang cân nhắc nước đi tiếp theo...");
            pnlPlayerCard.Invalidate();
            pnlOpponentCard.Invalidate();
            lblPlayerClock.Invalidate();
            lblOpponentClock.Invalidate();

            // 1. Nếu đang ở Chế độ Giải Trí và đối thủ đang giữ thẻ bài, AI đánh giá xem đã đến lúc dùng hay nên giữ lại
            if (_isEntertainmentMode && _opponentHeldCard != null && _gameStatus == GameStatus.Playing)
            {
                _opponentCardHeldTurns++;
                if (TryActivateOpponentHeldCard(out TacticalCard? usedCard, out string effectDesc) && usedCard != null)
                {
                    UpdateOpponentHeldCardUI();
                    AudioManager.PlayCapture();
                    UpdateCapturedDisplays();

                    _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
                    _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                        ? FindKingPosition(_board.CurrentTurn)
                        : null;

                    CapNhatGiaoDienBanCo();
                    ShowCardActivationBroadcast(_opponent.DisplayName, usedCard, effectDesc);
                    UpdateTurnStatusPanel($"📢 {_opponent.DisplayName.ToUpper()} DÙNG: {usedCard.Name.ToUpper()}", effectDesc);
                    AppendSystemLog($"[📢 {_opponent.DisplayName} dùng: {usedCard.Name} (Cấp {usedCard.Tier})]");

                    if (_gameStatus == GameStatus.Checkmate || _gameStatus == GameStatus.Stalemate || _gameStatus == GameStatus.Draw)
                    {
                        _isAiThinking = false;
                        _clockTimer?.Stop();
                        AudioManager.PlayGameOver();
                        RefreshTurnBannerAfterMove();
                        if (_gameStatus == GameStatus.Checkmate)
                        {
                            FinishMatchAndReturn($"Chiếu bí! {_opponent.DisplayName} đã giành chiến thắng.", playerWon: false, isResignation: false);
                        }
                        else
                        {
                            FinishMatchAndReturn("Trận đấu kết thúc với tỷ số hòa!", playerWon: false, isResignation: false, isDraw: true);
                        }
                        return;
                    }

                    // Dừng 1.25 giây để người chơi quan sát rõ thẻ bài và hiệu ứng của đối thủ
                    await Task.Delay(1250);
                    if (this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                    {
                        _isAiThinking = false;
                        return;
                    }
                }
            }

            // 2. Đối thủ thực hiện nước đi cờ
            await ExecuteSingleOpponentMoveAsync(isOpeningFirstMove);

            // 3. Nếu đối thủ vừa kích hoạt thẻ Lượt Đi Kép, đối thủ được đi thêm 1 nước liên tiếp!
            if (_opponentExtraTurnActive
                && !this.IsDisposed
                && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                _opponentExtraTurnActive = false;
                SetBoardCurrentTurn(_board, _opponentColor);
                UpdateTurnStatusPanel($"⏳ {_opponent.DisplayName.ToUpper()} — LƯỢT ĐI KÉP!", "Đối thủ được đi thêm 1 nước liên tiếp...");
                await Task.Delay(800);
                if (!this.IsDisposed && _gameStatus is GameStatus.Playing or GameStatus.Check)
                {
                    await ExecuteSingleOpponentMoveAsync(isOpeningFirstMove: false);
                }
            }

            _isAiThinking = false;
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateOpponentHeldCardUI();

            if (!this.IsDisposed && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                RefreshTurnBannerAfterMove();
                if (!string.IsNullOrEmpty(_pendingOpponentDrawNotice))
                {
                    lblTurnSub.Text = _pendingOpponentDrawNotice;
                }
            }
        }

        private async Task ExecuteSingleOpponentMoveAsync(bool isOpeningFirstMove)
        {
            int thinkDelayMs = _isPracticeMode
                ? Random.Shared.Next(600, 1100)
                : ComputeRealisticThinkDelayMs(isOpeningFirstMove);

            var thinkDelayTask = Task.Delay(thinkDelayMs);
            var computeMoveTask = Task.Run(() => SelectMoveCalibratedToEloAndPersona());

            await Task.WhenAll(thinkDelayTask, computeMoveTask);
            var aiMove = computeMoveTask.Result;

            if (this.IsDisposed || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
                return;

            if (aiMove != null)
            {
                ThucHienNuocDi(aiMove);
                TryTriggerOpponentTenMoveCardDraft();
            }
        }

        // ==================== AI CHỌN NƯỚC ĐI ĐA DẠNG & CHUẨN XÁC THEO ELO ====================
        private MoveCommand? SelectMoveCalibratedToEloAndPersona()
        {
            var validMoves = _board.GetAllValidMoves(_opponentColor)
                .Where(m => m.PromotionType == null || m.PromotionType == PieceType.Queen)
                .ToList();

            if (validMoves.Count == 0) return null;
            if (validMoves.Count == 1) return validMoves[0];

            int elo = _opponent.Elo;

            // 1. Trong 6 nước đầu tiên (khai cuộc), dùng kho khai cuộc đa dạng theo phong cách & Elo
            //    để mỗi ván đối thủ xuất phát một kiểu khác nhau, không lặp lại máy móc.
            if (_moveSnapshots.Count < 6 && _gameStatus == GameStatus.Playing)
            {
                var openingMove = PickVariedOpeningMove(validMoves, elo);
                if (openingMove != null)
                    return openingMove;
            }

            // 2. Đánh giá tất cả nước đi hợp lệ theo trình độ Elo & phong cách của đối thủ
            var scoredMoves = new List<(MoveCommand Move, int Score)>(validMoves.Count);

            // Chỉ chạy tìm kiếm sâu cho mốc Elo trung cấp trở lên; Elo thấp đánh theo tầm nhìn ngắn
            MoveCommand? deepBestMove = null;
            if (elo >= 1750)
                deepBestMove = _aiSolver.FindBestMove(_board, _opponentColor, depth: 3);
            else if (elo >= 1250)
                deepBestMove = _aiSolver.FindBestMove(_board, _opponentColor, depth: 2);
            else if (elo >= 1000)
                deepBestMove = _aiSolver.FindBestMove(_board, _opponentColor, depth: 1);

            int noiseAmplitude = elo switch
            {
                < 900 => 220,   // Người mới: dễ bỏ sót đòn chiến thuật và đổi quân bất lợi
                < 1100 => 145,  // Sơ cấp: biết bắt quân cơ bản nhưng hay đi nước thiếu chính xác
                < 1350 => 85,   // Trung cấp thấp: đôi khi bỏ lỡ nước tối ưu
                < 1600 => 42,   // Trung cấp khá: đánh chắc, thỉnh thoảng chọn phương án 2
                < 1850 => 18,   // Khá giỏi: tính toán ổn định, biến hóa nhẹ theo phong cách
                _ => 8          // Cao thủ: sắc bén, gần như chuẩn xác
            };

            foreach (var move in validMoves)
            {
                int score = EvaluateCandidateMoveWithPersona(move, elo);

                if (deepBestMove != null && move.From == deepBestMove.From && move.To == deepBestMove.To)
                {
                    int engineBonus = elo >= 1750 ? 160 : (elo >= 1450 ? 115 : (elo >= 1250 ? 75 : 40));
                    score += engineBonus;
                }

                if (noiseAmplitude > 0)
                {
                    score += Random.Shared.Next(-noiseAmplitude, noiseAmplitude + 1);
                }

                scoredMoves.Add((move, score));
            }

            scoredMoves.Sort((a, b) => b.Score.CompareTo(a.Score));

            // Chọn ngẫu nhiên có trọng số trong nhóm nước đi top phù hợp từng mốc Elo
            int candidatePoolSize = elo switch
            {
                < 950 => Math.Min(5, scoredMoves.Count),
                < 1200 => Math.Min(4, scoredMoves.Count),
                < 1500 => Math.Min(3, scoredMoves.Count),
                < 1800 => Math.Min(2, scoredMoves.Count),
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

        private MoveCommand? PickVariedOpeningMove(List<MoveCommand> validMoves, int elo)
        {
            var preferredUci = new List<(string uci, int weight)>();

            if (_opponentColor == PieceColor.White)
            {
                if (_opponentMovesCount == 0)
                {
                    if (elo < 1000)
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
                        switch (_opponentPersona)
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
                    preferredUci.Add(("g2g3", 12));
                }
            }
            else
            {
                if (_opponentMovesCount == 0)
                {
                    if (elo < 1000)
                    {
                        preferredUci.Add(("e7e5", 30));
                        preferredUci.Add(("d7d5", 25));
                        preferredUci.Add(("b8c6", 18));
                        preferredUci.Add(("g8f6", 15));
                        preferredUci.Add(("c7c6", 12));
                    }
                    else
                    {
                        switch (_opponentPersona)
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
                    preferredUci.Add(("g7g6", 12));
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

        private int EvaluateCandidateMoveWithPersona(MoveCommand move, int elo)
        {
            int score = 0;
            var mover = _board.GetPieceAt(move.From);
            var target = _board.GetPieceAt(move.To);
            var (fromR, fromC) = ResolveCoords(move.From);
            var (toR, toC) = ResolveCoords(move.To);

            // Điểm ăn quân
            if (target != null)
            {
                int victimVal = GetPiecePoint(target.Type) * 100;
                int attackerVal = mover != null ? GetPiecePoint(mover.Type) * 100 : 100;
                score += victimVal;

                // Elo cao biết cân nhắc đổi quân lời/lỗ; Elo thấp dễ ham ăn quân được bảo vệ
                if (elo >= 1100 && IsSquareDefendedByColor(_board, move.To, _playerColor))
                {
                    score -= (int)(attackerVal * 0.85);
                }
            }

            if (move.PromotionType != null)
                score += 750;

            // Mô phỏng 1 nước để kiểm tra chiếu tướng và an toàn ô đích (cho Elo >= 1000)
            if (elo >= 1000)
            {
                var sim = CloneBoardForSimulation(_board);
                var simMove = sim.GetAllValidMoves(_opponentColor)
                    .FirstOrDefault(m => m.From == move.From && m.To == move.To && m.PromotionType == move.PromotionType)
                    ?? move;
                sim.ApplyMove(simMove);

                var statusAfter = RuleEngine.EvaluateGameStatus(sim, _playerColor);
                if (statusAfter == GameStatus.Checkmate)
                    return 50000;
                if (statusAfter == GameStatus.Check)
                    score += _opponentPersona == BotPlaystylePersona.AggressiveAttacker ? 65 : 35;

                // Tránh đưa quân vào ô bị đối thủ ăn miễn phí
                if (mover != null && target == null && IsSquareDefendedByColor(sim, move.To, _playerColor))
                {
                    int penaltyFactor = elo >= 1400 ? 90 : 55;
                    score -= GetPiecePoint(mover.Type) * penaltyFactor;
                }
            }

            // Điều chỉnh theo phong cách chơi của đối thủ
            bool isCenter = (toR is 3 or 4) && (toC is 3 or 4);
            if (isCenter)
                score += _opponentPersona == BotPlaystylePersona.ClassicBalanced ? 34 : 18;

            if (mover != null)
            {
                // Nhập thành
                if (mover.Type == PieceType.King && Math.Abs(toC - fromC) == 2)
                {
                    score += _opponentPersona == BotPlaystylePersona.SolidPositional ? 85 : 55;
                }

                // Khuyến khích phát triển Mã/Tượng khỏi hàng cuối ở đầu ván
                int homeRow = _opponentColor == PieceColor.White ? 7 : 0;
                if ((mover.Type is PieceType.Knight or PieceType.Bishop) && fromR == homeRow && toR != homeRow)
                {
                    score += 32;
                }

                // Phong cách tấn công thích đẩy quân sang nửa sân đối phương
                if (_opponentPersona == BotPlaystylePersona.AggressiveAttacker)
                {
                    int forwardGain = _opponentColor == PieceColor.White ? (fromR - toR) : (toR - fromR);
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

            // Kiểm tra Tốt bảo vệ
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

            // Kiểm tra Mã bảo vệ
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

            // Kiểm tra Xe / Hậu theo hàng & cột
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

            // Kiểm tra Tượng / Hậu theo đường chéo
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

        private int ComputeRealisticThinkDelayMs(bool isOpeningFirstMove)
        {
            if (isOpeningFirstMove)
                return Random.Shared.Next(1300, 2300);

            int moveCount = _moveNotations.Count;
            if (_gameStatus == GameStatus.Check)
                return Random.Shared.Next(1800, 3400);
            if (moveCount <= 4)
                return Random.Shared.Next(1400, 2600);
            if (moveCount <= 22)
                return Random.Shared.Next(2000, 4200);
            return Random.Shared.Next(1600, 3600);
        }

        private async void BtnHint_Click(object? sender, EventArgs e)
        {
            if (_isAiThinking || _board.CurrentTurn != _playerColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            _isAiThinking = true;
            UpdateUndoButtonState();
            btnHint.Enabled = false;
            btnHint.Text = "⏳ Đang phân tích...";

            _hintMove = await Task.Run(() => _aiSolver.FindBestMove(_board, _playerColor, depth: 3));

            _isAiThinking = false;
            UpdateUndoButtonState();
            if (!btnHint.IsDisposed)
            {
                btnHint.Enabled = true;
                btnHint.Text = "✦ Gợi ý nước đi AI";
            }

            CapNhatGiaoDienBanCo();
        }

        // ==================== LOGIC THẺ BÀI CỦA ĐỐI THỦ (GIỮ THẺ CHIẾN THUẬT, KHÔNG DÙNG VỘI) ====================
        private void TryTriggerOpponentTenMoveCardDraft()
        {
            if (!_isEntertainmentMode) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (_opponentMovesCount <= 0 || _opponentMovesCount % 10 != 0) return;
            if (_opponentMovesCount == _lastCardDraftOpponentMove) return;

            _lastCardDraftOpponentMove = _opponentMovesCount;
            int currentTier = Math.Clamp(_opponentMovesCount / 10, 1, 4);

            var offeredThree = AllTacticalCards
                .Where(c => c.Tier == currentTier)
                .OrderBy(_ => Random.Shared.Next())
                .Take(3)
                .ToList();

            if (offeredThree.Count == 0) return;

            var picked = offeredThree
                .OrderByDescending(ScoreCardUsabilityForOpponent)
                .First();

            if (_opponentHeldCard == null || picked.Tier >= _opponentHeldCard.Tier)
            {
                _opponentHeldCard = picked;
                _opponentCardHeldTurns = 0;
                _pendingOpponentDrawNotice = $"🎴 {_opponent.DisplayName} vừa rút 1 Thẻ Chiến Thuật Cấp {picked.Tier}!";
                UpdateOpponentHeldCardUI();
            }
        }

        private int ScoreCardUsabilityForOpponent(TacticalCard card)
        {
            bool hasOpponentPawns = HasPiece(_opponentColor, PieceType.Pawn);
            bool hasPlayerPawns = HasPiece(_playerColor, PieceType.Pawn);
            bool hasPlayerMinorOrRook = HasPiece(_playerColor, PieceType.Rook) || HasPiece(_playerColor, PieceType.Bishop) || HasPiece(_playerColor, PieceType.Knight);

            return card.Effect switch
            {
                TacticalCardEffect.InstantQueen => hasOpponentPawns ? 100 : 10,
                TacticalCardEffect.SummonQueen => HasFreeBackRankSquare(_opponentColor) ? 95 : 15,
                TacticalCardEffect.MeteorStrike => hasPlayerMinorOrRook || hasPlayerPawns ? 90 : 10,
                TacticalCardEffect.DoubleTurn => 85,
                TacticalCardEffect.SnipeMajorMinor => hasPlayerMinorOrRook ? 88 : 10,
                TacticalCardEffect.PromoteToRook => hasOpponentPawns ? 82 : 10,
                TacticalCardEffect.SummonRook => HasFreeBackRankSquare(_opponentColor) ? 80 : 15,
                TacticalCardEffect.SmiteEnemyPawn => hasPlayerPawns ? 75 : 10,
                TacticalCardEffect.ReviveMinorPiece => HasFreeBackRankSquare(_opponentColor) ? 72 : 15,
                TacticalCardEffect.RevivePawn => HasFreePawnRowSquare(_opponentColor) ? 70 : 15,
                _ => 45
            };
        }

        private bool ShouldOpponentHoldCardForBetterMoment(TacticalCard card)
        {
            int opponentScore = _capturedByOpponent.Sum(GetPiecePoint);
            int playerScore = _capturedByPlayer.Sum(GetPiecePoint);
            int materialDiff = opponentScore - playerScore; // Dương = đối thủ đang dẫn điểm

            // Tính độ cấp bách khi dùng thẻ ngay lúc này (0..100)
            int urgency = 35;

            // 1. Vừa rút xong ở đầu lượt trước (_opponentCardHeldTurns <= 1): ưu tiên giữ quan sát tình huống
            if (_opponentCardHeldTurns <= 1)
                urgency -= 28;
            else
                urgency += Math.Min(32, _opponentCardHeldTurns * 9);

            // 2. Nếu đang thua thế / kém quân, có xu hướng dùng thẻ sớm hơn để lật kèo
            if (materialDiff <= -2)
                urgency += 24;
            else if (materialDiff >= 3)
                urgency -= 15; // Đang dẫn điểm nhiều -> giữ thẻ dự phòng

            // 3. Nếu sắp chạm mốc rút thẻ mới (nước thứ 8, 9 của chu kỳ 10 nước), dùng thẻ cũ để tránh lãng phí
            if (_opponentMovesCount % 10 >= 8)
                urgency += 35;

            // 4. Đánh giá chất lượng mục tiêu cụ thể trên bàn cờ
            switch (card.Effect)
            {
                case TacticalCardEffect.InstantQueen:
                case TacticalCardEffect.PromoteToRook:
                    {
                        var bestPawn = FindBestPawnToPromote(_opponentColor);
                        if (bestPawn == null) return true;
                        var (pr, _) = ResolveCoords(bestPawn);
                        int advance = _opponentColor == PieceColor.White ? (7 - pr) : pr;
                        urgency += advance >= 4 ? 30 : 10;
                        break;
                    }
                case TacticalCardEffect.SnipeMajorMinor:
                case TacticalCardEffect.MeteorStrike:
                    {
                        var target = FindHighestValueTarget(_playerColor, p => p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight);
                        urgency += target != null ? 22 : -25;
                        break;
                    }
                case TacticalCardEffect.SmiteEnemyPawn:
                    {
                        var targetPawn = FindHighestValueTarget(_playerColor, p => p.Type == PieceType.Pawn);
                        if (targetPawn == null) return true;
                        var (tr, _) = ResolveCoords(targetPawn);
                        int enemyAdvance = _playerColor == PieceColor.White ? (7 - tr) : tr;
                        urgency += enemyAdvance >= 4 ? 25 : -10;
                        break;
                    }
                case TacticalCardEffect.DoubleTurn:
                    urgency += _opponentMovesCount >= 12 ? 18 : -20;
                    break;
            }

            int roll = Random.Shared.Next(100);
            return roll >= Math.Clamp(urgency, 12, 92);
        }

        private bool TryActivateOpponentHeldCard(out TacticalCard? usedCard, out string effectDesc)
        {
            usedCard = null;
            effectDesc = string.Empty;
            if (_opponentHeldCard == null) return false;

            var card = _opponentHeldCard;
            if (ShouldOpponentHoldCardForBetterMoment(card))
                return false;

            bool activated = false;

            switch (card.Effect)
            {
                case TacticalCardEffect.DoubleTurn:
                    _opponentExtraTurnActive = true;
                    effectDesc = $"{_opponent.DisplayName} kích hoạt Lượt Đi Kép (đi 2 nước liên tiếp)!";
                    activated = true;
                    break;

                case TacticalCardEffect.RevivePawn:
                    if (TrySpawnPieceForColor(_opponentColor, PieceType.Pawn))
                    {
                        effectDesc = $"{_opponent.DisplayName} triệu hồi thêm 1 quân Tốt!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.ReviveMinorPiece:
                    {
                        PieceType spawnType = Random.Shared.Next(2) == 0 ? PieceType.Knight : PieceType.Bishop;
                        if (TrySpawnPieceForColor(_opponentColor, spawnType))
                        {
                            effectDesc = $"{_opponent.DisplayName} hồi sinh thêm 1 {(spawnType == PieceType.Knight ? "Mã" : "Tượng")}!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.SummonRook:
                    if (TrySpawnPieceForColor(_opponentColor, PieceType.Rook))
                    {
                        effectDesc = $"{_opponent.DisplayName} triệu hồi thêm 1 quân Xe!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.SummonQueen:
                    if (TrySpawnPieceForColor(_opponentColor, PieceType.Queen))
                    {
                        effectDesc = $"{_opponent.DisplayName} triệu hồi thêm 1 quân Hậu!";
                        activated = true;
                    }
                    break;

                case TacticalCardEffect.InstantQueen:
                    {
                        var pawnPos = FindBestPawnToPromote(_opponentColor);
                        if (pawnPos != null)
                        {
                            _board.SetPieceAt(pawnPos, new Queen(_opponentColor, pawnPos));
                            effectDesc = $"{_opponent.DisplayName} phong cấp Tốt thành Hậu ngay lập tức!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.PromoteToRook:
                    {
                        var pawnPos = FindBestPawnToPromote(_opponentColor);
                        if (pawnPos != null)
                        {
                            _board.SetPieceAt(pawnPos, new Rook(_opponentColor, pawnPos));
                            effectDesc = $"{_opponent.DisplayName} phong cấp Tốt thành Xe ngay lập tức!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.SmiteEnemyPawn:
                    {
                        var targetPawn = FindHighestValueTarget(_playerColor, p => p.Type == PieceType.Pawn);
                        if (targetPawn != null)
                        {
                            _capturedByOpponent.Add(PieceType.Pawn);
                            _board.SetPieceAt(targetPawn, null!);
                            effectDesc = $"{_opponent.DisplayName} tiêu diệt 1 quân Tốt của bạn!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.SnipeMajorMinor:
                    {
                        var target = FindHighestValueTarget(_playerColor, p => p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight);
                        if (target != null)
                        {
                            var victim = _board.GetPieceAt(target);
                            if (victim != null) _capturedByOpponent.Add(victim.Type);
                            _board.SetPieceAt(target, null!);
                            effectDesc = $"{_opponent.DisplayName} ám sát 1 quân chủ lực của bạn!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.MeteorStrike:
                    {
                        var target = FindHighestValueTarget(_playerColor, p => p.Type is not PieceType.King and not PieceType.Queen);
                        if (target != null)
                        {
                            var victim = _board.GetPieceAt(target);
                            if (victim != null) _capturedByOpponent.Add(victim.Type);
                            _board.SetPieceAt(target, null!);
                            effectDesc = $"{_opponent.DisplayName} gọi thiên thạch tiêu diệt 1 quân của bạn!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.AdjacentStrike:
                    {
                        var target = FindAdjacentEnemyPawnForColor(_opponentColor, _playerColor);
                        if (target != null)
                        {
                            _capturedByOpponent.Add(PieceType.Pawn);
                            _board.SetPieceAt(target, null!);
                            effectDesc = $"{_opponent.DisplayName} tiêu diệt Tốt áp sát Mã/Tượng!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.PawnSprint:
                    {
                        if (TryExecutePawnSprintForColor(_opponentColor))
                        {
                            effectDesc = $"{_opponent.DisplayName} đẩy 1 quân Tốt tiến thẳng 2 ô!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.RetreatMinorPiece:
                    {
                        if (TryExecuteRetreatMinorForColor(_opponentColor))
                        {
                            effectDesc = $"{_opponent.DisplayName} rút 1 quân nhẹ về tuyến sau!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.RoyalSwitch:
                    {
                        var kingPos = FindKingPosition(_opponentColor);
                        var rookPos = FindHighestValueTarget(_opponentColor, p => p.Type == PieceType.Rook);
                        if (kingPos != null && rookPos != null)
                        {
                            var k = _board.GetPieceAt(kingPos);
                            var rk = _board.GetPieceAt(rookPos);
                            if (k != null && rk != null)
                            {
                                _board.SetPieceAt(kingPos, ClonePieceAt(rk, kingPos));
                                _board.SetPieceAt(rookPos, ClonePieceAt(k, rookPos));
                                effectDesc = $"{_opponent.DisplayName} hoán đổi vị trí Vua và Xe!";
                                activated = true;
                            }
                        }
                        break;
                    }

                case TacticalCardEffect.KnightLeap:
                    {
                        if (TryExecuteKnightLeapForColor(_opponentColor, _playerColor))
                        {
                            effectDesc = $"{_opponent.DisplayName} dùng Bước Nhảy Kỵ Sĩ dịch chuyển quân!";
                            activated = true;
                        }
                        break;
                    }

                case TacticalCardEffect.AllySwap:
                    {
                        if (TryExecuteAllySwapForColor(_opponentColor))
                        {
                            effectDesc = $"{_opponent.DisplayName} hoán đổi vị trí 2 quân đồng minh!";
                            activated = true;
                        }
                        break;
                    }
            }

            if (!activated) return false;

            usedCard = card;
            _opponentHeldCard = null;
            _opponentCardHeldTurns = 0;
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

        private bool TryExecuteKnightLeapForColor(PieceColor color, PieceColor enemyColor)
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
                    _capturedByOpponent.Add(cap.Type);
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

        private void UpdateOpponentHeldCardUI()
        {
            if (lblOpponentCardBadge == null || lblOpponentCardBadge.IsDisposed) return;

            if (_opponentHeldCard == null)
            {
                lblOpponentCardBadge.Text = "🎴 Chưa có thẻ";
                lblOpponentCardBadge.BackColor = Color.FromArgb(236, 230, 218);
                lblOpponentCardBadge.ForeColor = ThemeManager.TextMuted;
            }
            else
            {
                lblOpponentCardBadge.Text = $"🎴 Thẻ Cấp {_opponentHeldCard.Tier}";
                lblOpponentCardBadge.BackColor = BlendColor(Color.White, _opponentHeldCard.AccentColor, 0.16f);
                lblOpponentCardBadge.ForeColor = _opponentHeldCard.AccentColor;
            }

            lblOpponentCardBadge.Invalidate();
        }

        private void AppendSystemLog(string note)
        {
            lstMoveHistory.BeginUpdate();
            lstMoveHistory.Items.Add(note);
            if (lstMoveHistory.Items.Count > 0)
            {
                lstMoveHistory.TopIndex = lstMoveHistory.Items.Count - 1;
            }
            lstMoveHistory.EndUpdate();
        }

        // ==================== CHẾ ĐỘ GIẢI TRÍ: RÚT 3 THẺ CÙNG CẤP CỦA NGƯỜI CHƠI (CẤP 1 -> CẤP 4) ====================
        private void TryTriggerPlayerTenMoveCardDraft()
        {
            if (!_isEntertainmentMode) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (_playerMovesCount <= 0 || _playerMovesCount % 10 != 0) return;
            if (_playerMovesCount == _lastCardDraftPlayerMove) return;

            _lastCardDraftPlayerMove = _playerMovesCount;

            int currentTier = Math.Clamp(_playerMovesCount / 10, 1, 4);

            var tierPool = AllTacticalCards.Where(c => c.Tier == currentTier).ToList();
            var offeredThree = tierPool
                .OrderBy(_ => Random.Shared.Next())
                .Take(3)
                .ToArray();

            bool wasClockRunning = _clockTimer?.Enabled ?? false;
            _clockTimer?.Stop();

            var picked = ShowThreeCardDraftDialog(offeredThree, _playerMovesCount, currentTier, _heldCard);

            if (wasClockRunning && !_isUnlimitedTime && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                _clockTimer?.Start();
            }

            if (picked != null)
            {
                _heldCard = picked;
                _isTargetingCard = false;
                _cardFirstTargetPos = null;
                _cardHighlightSquares.Clear();
                UpdateHeldCardUI();
                CapNhatGiaoDienBanCo();
            }
        }

        private TacticalCard? ShowThreeCardDraftDialog(
            TacticalCard[] threeCards,
            int playerMoveMilestone,
            int tierLevel,
            TacticalCard? existingHeldCard)
        {
            int selectedIdx = 1;
            bool keepExisting = false;

            Color bgCream = Color.FromArgb(250, 245, 235);
            Color headerBg = Color.FromArgb(242, 234, 218);

            int dialogW = 920;
            int dialogH = 490;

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
                e.Graphics.FillRectangle(hBrush, 0, 0, dialog.Width, 68);

                using var divPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.4f);
                e.Graphics.DrawLine(divPen, 0, 68, dialog.Width, 68);

                using var borderPen = new Pen(ThemeManager.Primary, 2.4f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.Width - 3, dialog.Height - 3);
            };

            var lblHeader = new Label
            {
                Text = $"🎴  NƯỚC THỨ {playerMoveMilestone} CỦA BẠN — CHỌN 1 THẺ BÀI CẤP {tierLevel}",
                Font = new Font("Segoe UI", 12.8f, FontStyle.Bold),
                Location = new Point(22, 10),
                Size = new Size(dialogW - 44, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = ThemeManager.Primary,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblHeader);

            string subPrompt = existingHeldCard != null
                ? $"Bạn đang giữ thẻ [{existingHeldCard.Name}] chưa dùng. Chọn 1 thẻ Cấp {tierLevel} mới để thay thế hoặc giữ thẻ cũ:"
                : $"Mốc {playerMoveMilestone} nước đi mở khóa bộ thẻ Cấp {tierLevel} (tối đa Cấp 4). Chọn 1 lá và giữ đến khi sử dụng:";

            var lblSub = new Label
            {
                Text = subPrompt,
                Font = new Font("Segoe UI", 9.2f),
                Location = new Point(22, 40),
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
            int startY = 86;

            for (int i = 0; i < threeCards.Length; i++)
            {
                int idx = i;
                var card = threeCards[idx];
                var pnl = new Panel
                {
                    Bounds = new Rectangle(startX + idx * (cardW + gap), startY, cardW, cardH),
                    BackColor = Color.White,
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(pnl, 16);

                pnl.Paint += (s, e) =>
                {
                    bool isSel = (selectedIdx == idx);
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                    using var fill = new SolidBrush(isSel ? Color.FromArgb(22, card.AccentColor) : Color.White);
                    e.Graphics.FillRectangle(fill, 0, 0, pnl.Width, pnl.Height);

                    using var pen = new Pen(isSel ? card.AccentColor : Color.FromArgb(80, card.AccentColor), isSel ? 3f : 1.4f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnl.Width - 3, pnl.Height - 3);

                    using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var tierFont = new Font("Consolas", 9.2f, FontStyle.Bold);
                    using var tierBrush = new SolidBrush(card.AccentColor);
                    e.Graphics.DrawString(card.TierName, tierFont, tierBrush, new RectangleF(10, 12, pnl.Width - 20, 22), sfCenter);

                    int circleD = 68;
                    int cx = (pnl.Width - circleD) / 2;
                    int cy = 44;
                    using var cFill = new SolidBrush(Color.FromArgb(28, card.AccentColor));
                    using var cPen = new Pen(card.AccentColor, 1.8f);
                    e.Graphics.FillEllipse(cFill, cx, cy, circleD, circleD);
                    e.Graphics.DrawEllipse(cPen, cx, cy, circleD, circleD);

                    using var symFont = new Font("Segoe UI Symbol", 26f, FontStyle.Bold);
                    e.Graphics.DrawString(card.Symbol, symFont, tierBrush, new RectangleF(cx, cy + 1, circleD, circleD), sfCenter);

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
                DialogResult = DialogResult.OK
            };
            btnPick.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnPick, 12);
            dialog.Controls.Add(btnPick);
            dialog.AcceptButton = btnPick;

            if (existingHeldCard != null)
            {
                var btnKeepOld = new Button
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
                    DialogResult = DialogResult.Cancel
                };
                btnKeepOld.FlatAppearance.BorderColor = Color.FromArgb(185, 170, 145);
                btnKeepOld.FlatAppearance.BorderSize = 1;
                btnKeepOld.Click += (s, e) => keepExisting = true;
                SetRoundedRegion(btnKeepOld, 12);
                dialog.Controls.Add(btnKeepOld);
            }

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

            if (_heldCard == null)
            {
                int nextMilestone = ((_playerMovesCount / 10) + 1) * 10;
                int nextTier = Math.Clamp(nextMilestone / 10, 1, 4);

                lblHeldCardTier.Text = $"THẺ BÀI CỦA BẠN (NƯỚC THỨ {nextMilestone} • CẤP {nextTier})";
                lblHeldCardName.Text = "Chưa có thẻ bài đang giữ";
                lblHeldCardName.ForeColor = ThemeManager.TextMuted;

                btnUseHeldCard.Text = $"Rút thẻ Cấp {nextTier} ở nước thứ {nextMilestone}";
                btnUseHeldCard.Enabled = false;
                btnUseHeldCard.BackColor = Color.FromArgb(228, 222, 208);
                btnUseHeldCard.ForeColor = Color.FromArgb(120, 110, 96);
            }
            else
            {
                lblHeldCardTier.Text = _heldCard.TierName;
                lblHeldCardName.Text = $"{_heldCard.Symbol} {_heldCard.Name}";
                lblHeldCardName.ForeColor = _heldCard.AccentColor;

                bool canActivate = !_isAiThinking
                                   && _board.CurrentTurn == _playerColor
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
                    btnUseHeldCard.Text = $"⚡ Dùng thẻ: {_heldCard.Name}";
                    btnUseHeldCard.Enabled = canActivate;
                    btnUseHeldCard.BackColor = canActivate ? _heldCard.AccentColor : Color.FromArgb(200, 195, 185);
                    btnUseHeldCard.ForeColor = Color.White;
                }
            }

            pnlHeldCardBox.Invalidate();
        }

        private void BtnUseHeldCard_Click(object? sender, EventArgs e)
        {
            if (_heldCard == null || _isAiThinking || _board.CurrentTurn != _playerColor) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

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

            switch (_heldCard.Effect)
            {
                case TacticalCardEffect.DoubleTurn:
                    _extraTurnActive = true;
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Lượt Đi Kép]: Bạn được đi thêm 1 nước liên tiếp!");
                    break;

                case TacticalCardEffect.RevivePawn:
                    if (!TrySpawnAllyPiece(PieceType.Pawn))
                    {
                        ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để hồi sinh Tốt!", false, "OK");
                        return;
                    }
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Khiên Bảo Hộ]: Triệu hồi 1 quân Tốt về tuyến sau!");
                    break;

                case TacticalCardEffect.ReviveMinorPiece:
                    {
                        PieceType spawnType = _capturedByPlayer.Contains(PieceType.Knight) || !_capturedByOpponent.Contains(PieceType.Bishop)
                            ? PieceType.Knight
                            : PieceType.Bishop;
                        if (!TrySpawnAllyPiece(spawnType))
                        {
                            ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để hồi sinh Mã/Tượng!", false, "OK");
                            return;
                        }
                        ConsumeHeldCardAndFinishEffect("Kích hoạt [Chiến Thuật Hồi Sinh]: Triệu hồi thêm quân nhẹ!");
                        break;
                    }

                case TacticalCardEffect.SummonRook:
                    if (!TrySpawnAllyPiece(PieceType.Rook))
                    {
                        ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để triệu hồi Xe!", false, "OK");
                        return;
                    }
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Triệu Hồi Chiến Xa]: Triệu hồi 1 quân Xe!");
                    break;

                case TacticalCardEffect.SummonQueen:
                    if (!TrySpawnAllyPiece(PieceType.Queen))
                    {
                        ShowGameDialog("Không thể dùng thẻ", "Hàng xuất phát không còn ô trống để triệu hồi Hậu!", false, "OK");
                        return;
                    }
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Hồi Sinh Nữ Hoàng]: Triệu hồi 1 quân Hậu!");
                    break;

                default:
                    BeginCardTargetSelection(_heldCard);
                    break;
            }
        }

        private bool TrySpawnAllyPiece(PieceType type) => TrySpawnPieceForColor(_playerColor, type);

        private void BeginCardTargetSelection(TacticalCard card)
        {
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
                        TacticalCardEffect.InstantQueen => p.Color == _playerColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.PromoteToRook => p.Color == _playerColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.SmiteEnemyPawn => p.Color == _opponentColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.SnipeMajorMinor => p.Color == _opponentColor && (p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight),
                        TacticalCardEffect.MeteorStrike => p.Color == _opponentColor && (p.Type is not PieceType.King and not PieceType.Queen),
                        TacticalCardEffect.AllySwap => p.Color == _playerColor && p.Type != PieceType.King,
                        TacticalCardEffect.RoyalSwitch => p.Color == _playerColor && p.Type == PieceType.Rook && FindKingPosition(_playerColor) != null,
                        TacticalCardEffect.KnightLeap => p.Color == _playerColor && (p.Type is PieceType.Rook or PieceType.Bishop),
                        TacticalCardEffect.PawnSprint => p.Color == _playerColor && p.Type == PieceType.Pawn && CanPawnSprintTwo(r, c),
                        TacticalCardEffect.RetreatMinorPiece => p.Color == _playerColor && (p.Type is PieceType.Knight or PieceType.Bishop) && IsInEnemyHalf(r) && HasFreeHomeSquare(),
                        TacticalCardEffect.AdjacentStrike => p.Color == _opponentColor && p.Type == PieceType.Pawn && HasAdjacentAllyMinor(r, c),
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

        private bool IsInEnemyHalf(int r) =>
            _playerColor == PieceColor.White ? r <= 3 : r >= 4;

        private bool HasFreeHomeSquare() => HasFreeBackRankSquare(_playerColor);

        private bool HasAdjacentAllyMinor(int r, int c)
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
                    if (ally != null && ally.Color == _playerColor && (ally.Type is PieceType.Knight or PieceType.Bishop))
                        return true;
                }
            }
            return false;
        }

        private bool CanPawnSprintTwo(int r, int c)
        {
            int dir = _playerColor == PieceColor.White ? -1 : 1;
            int r1 = r + dir;
            int r2 = r + dir * 2;
            if (r2 < 0 || r2 > 7) return false;
            return _board.GetPieceAt(new Position(r1, c)) == null
                && _board.GetPieceAt(new Position(r2, c)) == null;
        }

        private void HandleCardTargetSquareClick(Position clickedPos)
        {
            if (_heldCard == null) return;

            if (!_cardHighlightSquares.Contains(clickedPos))
            {
                var p = _board.GetPieceAt(clickedPos);
                if (p != null && p.Color == _playerColor && _cardFirstTargetPos != null)
                {
                    BeginCardTargetSelection(_heldCard);
                }
                return;
            }

            switch (_heldCard.Effect)
            {
                case TacticalCardEffect.InstantQueen:
                    _board.SetPieceAt(clickedPos, new Queen(_playerColor, clickedPos));
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Phong Hậu Tức Thì]: Tốt thăng cấp thành Hậu!");
                    break;

                case TacticalCardEffect.PromoteToRook:
                    _board.SetPieceAt(clickedPos, new Rook(_playerColor, clickedPos));
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Thăng Cấp Chiến Xa]: Tốt thăng cấp thành Xe!");
                    break;

                case TacticalCardEffect.SmiteEnemyPawn:
                    _capturedByPlayer.Add(PieceType.Pawn);
                    _board.SetPieceAt(clickedPos, null!);
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Tia Chớp Tiêu Diệt]: Tiêu diệt 1 Tốt đối thủ!");
                    break;

                case TacticalCardEffect.SnipeMajorMinor:
                case TacticalCardEffect.MeteorStrike:
                    {
                        var victim = _board.GetPieceAt(clickedPos);
                        if (victim != null) _capturedByPlayer.Add(victim.Type);
                        _board.SetPieceAt(clickedPos, null!);
                        ConsumeHeldCardAndFinishEffect($"Kích hoạt [{_heldCard.Name}]: Tiêu diệt quân mục tiêu!");
                        break;
                    }

                case TacticalCardEffect.AdjacentStrike:
                    _capturedByPlayer.Add(PieceType.Pawn);
                    _board.SetPieceAt(clickedPos, null!);
                    ConsumeHeldCardAndFinishEffect("Kích hoạt [Xung Kích Cận Chiến]: Tiêu diệt Tốt áp sát!");
                    break;

                case TacticalCardEffect.RetreatMinorPiece:
                    {
                        var piece = _board.GetPieceAt(clickedPos);
                        int homeRow = _playerColor == PieceColor.White ? 7 : 0;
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
                        ConsumeHeldCardAndFinishEffect("Kích hoạt [Tái Triển Khai]: Rút quân về tuyến sau an toàn!");
                        break;
                    }

                case TacticalCardEffect.RoyalSwitch:
                    {
                        var kingPos = FindKingPosition(_playerColor);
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
                        ConsumeHeldCardAndFinishEffect("Kích hoạt [Dịch Chuyển Hoàng Gia]: Hoán đổi Vua và Xe!");
                        break;
                    }

                case TacticalCardEffect.PawnSprint:
                    {
                        var (r, c) = ResolveCoords(clickedPos);
                        int dir = _playerColor == PieceColor.White ? -1 : 1;
                        var dest = new Position(r + dir * 2, c);
                        _board.SetPieceAt(clickedPos, null!);
                        _board.SetPieceAt(dest, new Pawn(_playerColor, dest));
                        ConsumeHeldCardAndFinishEffect("Kích hoạt [Bước Nhảy Linh Hoạt]: Tốt tiến thẳng 2 ô!");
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
                        ConsumeHeldCardAndFinishEffect("Kích hoạt [Hoán Đổi Vị Trí]: Đổi chỗ 2 quân đồng minh!");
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
                            if (occupant == null || (occupant.Color == _opponentColor && occupant.Type != PieceType.King))
                            {
                                _cardHighlightSquares.Add(target);
                            }
                        }

                        if (_cardHighlightSquares.Count == 0)
                        {
                            BeginCardTargetSelection(_heldCard);
                            return;
                        }

                        UpdateTurnStatusPanel("♞ BƯỚC NHẢY KỴ SĨ", "Chọn ô đích hình chữ L để dịch chuyển quân");
                        CapNhatGiaoDienBanCo();
                    }
                    else
                    {
                        var mover = _board.GetPieceAt(_cardFirstTargetPos);
                        var captured = _board.GetPieceAt(clickedPos);
                        if (captured != null && captured.Color == _opponentColor)
                        {
                            _capturedByPlayer.Add(captured.Type);
                        }
                        if (mover != null)
                        {
                            _board.SetPieceAt(_cardFirstTargetPos, null!);
                            _board.SetPieceAt(clickedPos, ClonePieceAt(mover, clickedPos));
                        }
                        ConsumeHeldCardAndFinishEffect("Kích hoạt [Bước Nhảy Kỵ Sĩ]: Dịch chuyển quân hình chữ L!");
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

        private void ConsumeHeldCardAndFinishEffect(string statusNote)
        {
            var activatedCard = _heldCard;
            string usedName = activatedCard?.Name ?? "Thẻ chiến thuật";
            int usedTier = activatedCard?.Tier ?? 1;

            _heldCard = null;
            _isTargetingCard = false;
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            AudioManager.PlayCapture();
            UpdateCapturedDisplays();
            UpdateHeldCardUI();

            // Công khai thẻ bài vừa dùng cho cả đối thủ và người chơi cùng thấy
            if (activatedCard != null)
            {
                ShowCardActivationBroadcast($"Bạn (Công khai cho {_opponent.DisplayName})", activatedCard, statusNote);
            }
            AppendSystemLog($"[📢 Bạn dùng: {usedName} (Cấp {usedTier})]");

            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? FindKingPosition(_board.CurrentTurn)
                : null;

            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();
            UpdateTurnStatusPanel($"📢 ĐÃ CÔNG KHAI: {usedName.ToUpper()}", $"{statusNote} ({_opponent.DisplayName} đã thấy thẻ)");
        }

        // ==================== TÍNH NĂNG ĐI LẠI NHIỀU LẦN TRONG ĐẤU LUYỆN ====================
        private bool CanUndoMove()
        {
            if (!_isPracticeMode || _isAiThinking) return false;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return false;
            return _moveSnapshots.Any(s => s.MoverColor == _playerColor);
        }

        private void UpdateUndoButtonState()
        {
            if (btnUndoMove == null || btnUndoMove.IsDisposed) return;

            bool canUndo = CanUndoMove();
            btnUndoMove.Enabled = canUndo;
            int playerMovesCount = _moveSnapshots.Count(s => s.MoverColor == _playerColor);
            btnUndoMove.Text = playerMovesCount > 0
                ? $"↩ Đi lại nước trước ({playerMovesCount})"
                : "↩ Đi lại nước trước";
        }

        private void BtnUndoMove_Click(object? sender, EventArgs e)
        {
            if (!CanUndoMove()) return;

            while (_moveSnapshots.Count > 0 && _moveSnapshots[^1].MoverColor != _playerColor)
            {
                _moveSnapshots.RemoveAt(_moveSnapshots.Count - 1);
            }
            if (_moveSnapshots.Count > 0 && _moveSnapshots[^1].MoverColor == _playerColor)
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

            _capturedByPlayer.Clear();
            _capturedByOpponent.Clear();
            _moveNotations.Clear();
            _turnCounter = 0;
            _playerMovesCount = 0;
            _opponentMovesCount = 0;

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
                if (snap.MoverColor == _playerColor)
                    _playerMovesCount++;
                else
                    _opponentMovesCount++;

                if (snap.CapturedType != null)
                {
                    if (snap.MoverColor == _playerColor)
                        _capturedByPlayer.Add(snap.CapturedType.Value);
                    else
                        _capturedByOpponent.Add(snap.CapturedType.Value);
                }

                AppendMoveNotation(snap.MoverColor, snap.Notation);
            }

            _lastMove = _moveSnapshots.Count > 0 ? _moveSnapshots[^1].Command : null;
            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? FindKingPosition(_board.CurrentTurn)
                : null;

            UpdateCapturedDisplays();
            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateOpponentHeldCardUI();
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
            if (moverColor == _playerColor)
                _playerMovesCount++;
            else
                _opponentMovesCount++;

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

            _moveSnapshots.Add(new MoveHistorySnapshot
            {
                Command = move,
                MoverColor = moverColor,
                CapturedType = capturedType,
                Notation = notation
            });

            AppendMoveNotation(moverColor, notation);
            UpdateCapturedDisplays();
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateOpponentHeldCardUI();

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
                FinishMatchAndReturn(endMsg, playerWon: playerWon, isResignation: false);
            }
            else if (_gameStatus == GameStatus.Stalemate || _gameStatus == GameStatus.Draw)
            {
                FinishMatchAndReturn("Trận đấu kết thúc với tỷ số hòa!", playerWon: false, isResignation: false, isDraw: true);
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
            else if (_moveNotations.Count > 0 && !_moveNotations[^1].StartsWith("["))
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

            string resignNote = _isRankedMatch
                ? "Bạn có chắc chắn muốn đầu hàng ván Đấu Rank này không?\n(Thua do đầu hàng sẽ KHÔNG được cộng điểm Uy tín và bị trừ 15 điểm Elo.)"
                : "Bạn có chắc chắn muốn đầu hàng ván đấu này không?\n(Thua do đầu hàng sẽ KHÔNG được cộng điểm Uy tín.)";

            bool confirmed = ShowGameDialog(
                title: "Xác nhận đầu hàng",
                message: resignNote,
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

            FinishMatchAndReturn(
                $"Bạn đã đầu hàng. {_opponent.DisplayName} giành chiến thắng ván đấu.",
                playerWon: false,
                isResignation: true);
        }

        private void ConfirmAndLeaveMatch()
        {
            if (_gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                if (_isPracticeMode)
                {
                    bool confirmedPractice = ShowGameDialog(
                        title: "Rời trận Đấu Luyện",
                        message: "Bạn đang trong chế độ Đấu Luyện nên rời trận lúc này sẽ KHÔNG bị trừ điểm Uy tín.\n\nBạn có muốn quay lại màn hình chọn cấp độ AI không?",
                        isConfirm: true,
                        confirmText: "Rời trận",
                        cancelText: "Tiếp tục luyện",
                        isDanger: false
                    );

                    if (!confirmedPractice) return;
                    ExitRoomToPreviousView();
                    return;
                }

                int currentRep = CasualRoomView.GetEffectiveReputation();
                int nextRep = Math.Max(0, currentRep - 5);

                string rankedWarning = _isRankedMatch
                    ? $"Ván Đấu Rank vẫn đang diễn ra! Nếu rời trận giữa chừng, bạn sẽ bị xử thua, trừ 5 điểm Uy tín ({currentRep} → {nextRep}/100) và trừ 15 điểm Elo.\n\nBạn có chắc chắn muốn rời trận không?"
                    : $"Ván đấu vẫn đang diễn ra! Nếu rời trận ngay lúc này, bạn sẽ bị xử thua và trừ 5 điểm Uy tín ({currentRep} → {nextRep}/100).\n\nBạn có chắc chắn muốn rời trận không?";

                bool confirmed = ShowGameDialog(
                    title: "Cảnh báo rời trận giữa chừng",
                    message: rankedWarning,
                    isConfirm: true,
                    confirmText: "Rời trận (-5 Uy tín)",
                    cancelText: "Ở lại trận",
                    isDanger: true
                );

                if (!confirmed) return;

                CasualRoomView.DeductReputation(5);
                if (_isRankedMatch)
                {
                    ApplyEloDelta(-15);
                }
                lblMatchBadge.Text = $"✦ Uy tín: {CasualRoomView.GetEffectiveReputation()}/100   •   ● {_timeControl}";
            }

            ExitRoomToPreviousView();
        }

        private void FinishMatchAndReturn(string resultMessage, bool playerWon = false, bool isResignation = false, bool isDraw = false)
        {
            if (_isPracticeMode && _practiceLevel > 0)
            {
                BotSelectionView.RecordPracticeMatchResult(_practiceLevel, playerWon, _undoUsedCount);
            }

            int repDelta = 0;
            if (playerWon)
                repDelta = 2;
            else if (!isResignation)
                repDelta = 1;

            int beforeRep = CasualRoomView.GetEffectiveReputation();
            int afterRep = beforeRep;
            if (repDelta > 0)
            {
                afterRep = AdjustReputationAndPersist(repDelta);
                if (lblMatchBadge != null && !lblMatchBadge.IsDisposed)
                {
                    lblMatchBadge.Text = $"✦ Uy tín: {afterRep}/100   •   ● {_timeControl}";
                }
            }

            int eloDelta = 0;
            int updatedElo = LoginView.CurrentAccount?.Elo ?? 1000;
            if (_isRankedMatch && !isDraw)
            {
                eloDelta = playerWon ? 18 : -15;
                updatedElo = ApplyEloDelta(eloDelta);
            }

            var summaryLines = new List<string> { resultMessage };
            if (repDelta > 0)
                summaryLines.Add($"✦ Uy tín: +{repDelta} điểm ({beforeRep} → {afterRep}/100)");
            else if (isResignation)
                summaryLines.Add($"✦ Uy tín: +0 điểm (Thua do đầu hàng không được cộng uy tín — {afterRep}/100)");

            if (_isRankedMatch && eloDelta != 0)
            {
                string sign = eloDelta > 0 ? "+" : "";
                summaryLines.Add($"♛ Điểm Rank: {sign}{eloDelta} Elo (Hiện tại: {updatedElo} Elo)");
            }

            ShowGameDialog(
                title: "Kết thúc trận đấu",
                message: string.Join("\n", summaryLines),
                isConfirm: false,
                confirmText: "OK"
            );

            ExitRoomToPreviousView();
        }

        private static int AdjustReputationAndPersist(int delta)
        {
            lock (StatsStorageLock)
            {
                var account = LoginView.CurrentAccount;
                string key = string.IsNullOrWhiteSpace(account?.Username)
                    ? "guest"
                    : account.Username.Trim().ToLowerInvariant();

                Dictionary<string, int> map;
                try
                {
                    map = File.Exists(ReputationFilePath)
                        ? (JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(ReputationFilePath))
                           ?? new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase))
                        : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                }
                catch
                {
                    map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                }

                int current = map.TryGetValue(key, out int saved)
                    ? saved
                    : CasualRoomView.GetEffectiveReputation();

                int updated = Math.Clamp(current + delta, 0, 100);
                map[key] = updated;

                try
                {
                    string? dir = Path.GetDirectoryName(ReputationFilePath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    File.WriteAllText(ReputationFilePath, JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true }));
                }
                catch
                {
                }

                if (account != null)
                {
                    account.Reputation = updated;
                    PersistAccountRecordToDisk(account);
                }

                return updated;
            }
        }

        private static int ApplyEloDelta(int delta)
        {
            lock (StatsStorageLock)
            {
                var account = LoginView.CurrentAccount;
                if (account == null) return Math.Max(0, 1000 + delta);

                account.Elo = Math.Max(0, account.Elo + delta);
                PersistAccountRecordToDisk(account);
                return account.Elo;
            }
        }

        private static void PersistAccountRecordToDisk(UserAccountRecord updatedAccount)
        {
            try
            {
                string accountsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "accounts.json");
                if (!File.Exists(accountsPath)) return;

                var list = JsonSerializer.Deserialize<List<UserAccountRecord>>(File.ReadAllText(accountsPath));
                if (list == null) return;

                var match = list.FirstOrDefault(a =>
                    a.Username.Equals(updatedAccount.Username, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    match.Elo = updatedAccount.Elo;
                    match.Reputation = updatedAccount.Reputation;
                    File.WriteAllText(accountsPath, JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true }));
                }
            }
            catch
            {
            }
        }

        private void ExitRoomToPreviousView()
        {
            _clockTimer?.Stop();
            _broadcastTimer?.Stop();
            if (this.FindForm() is Form1 mainForm)
            {
                if (_isPracticeMode)
                    mainForm.NavigateTo(new BotSelectionView());
                else if (_returnToCasualRoom)
                    mainForm.NavigateTo(new CasualRoomView());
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

            // 1. Thẻ đối thủ trên cùng
            pnlOpponentCard.Bounds = new Rectangle(leftStartX, leftStartY, frameSide, stripH);
            lblOpponentClock.Location = new Point(frameSide - lblOpponentClock.Width - 12, (stripH - lblOpponentClock.Height) / 2);

            int rightEdgeForOpponentText = lblOpponentClock.Left;
            if (lblOpponentCardBadge != null)
            {
                lblOpponentCardBadge.Location = new Point(
                    lblOpponentClock.Left - lblOpponentCardBadge.Width - 8,
                    (stripH - lblOpponentCardBadge.Height) / 2);
                rightEdgeForOpponentText = lblOpponentCardBadge.Left;
            }
            lblOpponentName.Width = Math.Max(120, rightEdgeForOpponentText - 70);
            lblOpponentCaptured.Width = Math.Max(120, rightEdgeForOpponentText - 70);

            // 2. Khung bàn cờ ở giữa
            pnlBoardFrame.Bounds = new Rectangle(leftStartX, pnlOpponentCard.Bottom + stripGap, frameSide, frameSide);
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

            int topOfControlsY;
            if (btnUndoMove != null)
            {
                int undoY = row1Y - btnGap - 38;
                int hintY = undoY - btnGap - 40;
                btnUndoMove.Bounds = new Rectangle(18, undoY, sideInnerW, 38);
                btnHint.Bounds = new Rectangle(18, hintY, sideInnerW, 40);
                topOfControlsY = hintY;
            }
            else if (pnlHeldCardBox != null)
            {
                int hintY = row1Y - btnGap - 40;
                int cardBoxY = hintY - btnGap - 92;
                btnHint.Bounds = new Rectangle(18, hintY, sideInnerW, 40);
                pnlHeldCardBox.Bounds = new Rectangle(18, cardBoxY, sideInnerW, 92);
                if (lblHeldCardTier != null) lblHeldCardTier.Width = sideInnerW - 22;
                if (lblHeldCardName != null) lblHeldCardName.Width = sideInnerW - 22;
                if (btnUseHeldCard != null) btnUseHeldCard.Width = sideInnerW - 22;
                topOfControlsY = cardBoxY;
            }
            else
            {
                int hintY = row1Y - btnGap - 40;
                btnHint.Bounds = new Rectangle(18, hintY, sideInnerW, 40);
                topOfControlsY = hintY;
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