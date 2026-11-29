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

        private Position? _selectedPos = null;
        private List<MoveCommand> _currentValidMoves = new();
        private MoveCommand? _hintMove = null;
        private bool _isAiThinking = false;

        public GameView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;

            LoadPieceImages();
            SetupInitialBoard();
            BuildBoardUI();
            CapNhatGiaoDienBanCo();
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

        private void BuildBoardUI()
        {
            int cellSize = 72;
            int offsetX = 240;
            int offsetY = 40;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var btn = new Button
                    {
                        Size = new Size(cellSize, cellSize),
                        Location = new Point(offsetX + c * cellSize, offsetY + r * cellSize),
                        FlatStyle = FlatStyle.Flat,
                        BackgroundImageLayout = ImageLayout.Zoom,
                        Tag = new Position(r, c)
                    };
                    btn.FlatAppearance.BorderSize = 0;
                    btn.Click += OnCellClick;

                    _cells[r, c] = btn;
                    this.Controls.Add(btn);
                }
            }

            var btnHint = new Button
            {
                Text = "Gợi ý nước đi AI",
                Size = new Size(200, 44),
                Location = new Point(880, 40)
            };
            btnHint.Click += BtnHint_Click;
            this.Controls.Add(btnHint);

            var btnSound = new Button
            {
                Text = "Âm thanh: BẬT",
                Size = new Size(200, 44),
                Location = new Point(880, 96),
                Tag = "nav"
            };
            btnSound.Click += (s, e) =>
            {
                AudioManager.IsMuted = !AudioManager.IsMuted;
                btnSound.Text = AudioManager.IsMuted ? "Âm thanh: TẮT" : "Âm thanh: BẬT";
            };
            this.Controls.Add(btnSound);

            var btnBackLobby = new Button
            {
                Text = "Rời trận về Sảnh",
                Size = new Size(200, 44),
                Location = new Point(880, 152),
                Tag = "danger"
            };
            btnBackLobby.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            this.Controls.Add(btnBackLobby);
        }

        private async void OnCellClick(object? sender, EventArgs e)
        {
            if (_isAiThinking || _board.CurrentTurn != PieceColor.White) return;
            if (sender is not Button btn || btn.Tag is not Position clickedPos) return;

            var chosenMove = _currentValidMoves.FirstOrDefault(m => m.To == clickedPos);
            if (chosenMove != null)
            {
                _selectedPos = null;
                _currentValidMoves.Clear();
                _hintMove = null;

                ThucHienNuocDi(chosenMove);

                if (RuleEngine.EvaluateGameStatus(_board, PieceColor.Black) is GameStatus.Playing or GameStatus.Check)
                {
                    await ChoMayDi();
                }
                return;
            }

            var piece = _board.GetPieceAt(clickedPos);
            if (piece != null && piece.Color == PieceColor.White)
            {
                _selectedPos = clickedPos;
                _currentValidMoves = _board.GetAllValidMoves(PieceColor.White)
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

        private async Task ChoMayDi()
        {
            _isAiThinking = true;
            var aiMove = await Task.Run(() => _aiSolver.FindBestMove(_board, PieceColor.Black, depth: 3));
            _isAiThinking = false;

            if (aiMove != null)
            {
                ThucHienNuocDi(aiMove);
            }
        }

        private async void BtnHint_Click(object? sender, EventArgs e)
        {
            if (_isAiThinking || _board.CurrentTurn != PieceColor.White) return;

            _isAiThinking = true;
            _hintMove = await Task.Run(() => _aiSolver.FindBestMove(_board, PieceColor.White, depth: 3));
            _isAiThinking = false;

            CapNhatGiaoDienBanCo();
        }

        private void ThucHienNuocDi(MoveCommand move)
        {
            _board.ApplyMove(move);
            GameStatus status = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);

            if (status == GameStatus.Checkmate || status == GameStatus.Stalemate || status == GameStatus.Draw)
                AudioManager.PlayGameOver();
            else if (status == GameStatus.Check)
                AudioManager.PlayCheck();
            else if (move.CapturedPiece != null || move.IsEnPassant)
                AudioManager.PlayCapture();
            else
                AudioManager.PlayMove();

            CapNhatGiaoDienBanCo();

            if (status == GameStatus.Checkmate)
                MessageBox.Show($"Chiếu bí! {(_board.CurrentTurn == PieceColor.Black ? "Trắng" : "Đen")} thắng!");
            else if (status == GameStatus.Stalemate || status == GameStatus.Draw)
                MessageBox.Show("Trận đấu hòa!");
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
                    btn.BackColor = isLightSquare ? ThemeManager.BoardLight : ThemeManager.BoardDark;

                    if (_selectedPos == pos)
                        btn.BackColor = Color.FromArgb(246, 246, 105);
                    else if (_currentValidMoves.Any(m => m.To == pos))
                        btn.BackColor = Color.FromArgb(130, 151, 105);
                    else if (_hintMove != null && (_hintMove.From == pos || _hintMove.To == pos))
                        btn.BackColor = Color.FromArgb(100, 180, 255);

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
                }
            }
        }
    }
}