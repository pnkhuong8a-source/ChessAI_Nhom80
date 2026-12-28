using System.Text;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Entities
{
    public class BoardState
    {
        private readonly ChessPiece?[,] _grid = new ChessPiece?[8, 8];
        private readonly Stack<MoveCommand> _moveHistory = new();
        private readonly Dictionary<string, int> _fenRepetitionCount = new();

        private string? _startPositionKey;   // thế cờ lúc bắt đầu ván
        private bool _lastMoveCleared;       // dùng khi AI mô phỏng nhường lượt (null move) để tắt En Passant

        public PieceColor CurrentTurn { get; private set; } = PieceColor.White;
        public void SetCurrentTurn(PieceColor turn) => CurrentTurn = turn;
        public MoveCommand? LastMove => _lastMoveCleared ? null : (_moveHistory.Count > 0 ? _moveHistory.Peek() : null);

        /// <summary>
        /// Mô phỏng nhường lượt (Null Move) trong tìm kiếm AI:
        /// đảo lượt đi và vô hiệu hóa cơ hội bắt Tốt qua đường (En Passant).
        /// Phải luôn ghép cặp với UndoNullMove trong khối finally.
        /// </summary>
        public bool ApplyNullMove()
        {
            bool prevCleared = _lastMoveCleared;
            _lastMoveCleared = true;
            CurrentTurn = (CurrentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;
            return prevCleared;
        }

        public void UndoNullMove(bool previousLastMoveCleared)
        {
            _lastMoveCleared = previousLastMoveCleared;
            CurrentTurn = (CurrentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;
        }
        public int HalfMoveClock { get; private set; } = 0; // Đếm luật 50 nước (100 nửa nước)
        public void ResetHalfMoveClock() => HalfMoveClock = 0;


        // Chép lượt đi, luật 50 nước, nước vừa đi và lịch sử lặp thế cờ từ bàn cờ khác (dùng khi photo bàn cờ)
        public void CopyStateFrom(BoardState source)
        {
            CurrentTurn = source.CurrentTurn;
            HalfMoveClock = source.HalfMoveClock;
            _startPositionKey = source._startPositionKey;
            _lastMoveCleared = source._lastMoveCleared;
            _fenRepetitionCount.Clear();
            foreach (var kv in source._fenRepetitionCount)
                _fenRepetitionCount[kv.Key] = kv.Value;

            if (source.LastMove != null)
                _moveHistory.Push(source.LastMove);   // cần cho luật bắt tốt qua đường
        }

        public ChessPiece? GetPieceAt(Position pos) => pos.IsValid() ? _grid[pos.Row, pos.Col] : null;

        public void SetPieceAt(Position pos, ChessPiece? piece)
        {
            if (!pos.IsValid()) return;
            _grid[pos.Row, pos.Col] = piece;
            if (piece != null)
                piece.CurrentPosition = pos;
        }

        public List<ChessPiece> GetAllPieces(PieceColor color)
        {
            var pieces = new List<ChessPiece>();
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if (_grid[r, c] != null && _grid[r, c]!.Color == color)
                        pieces.Add(_grid[r, c]!);
            return pieces;
        }

        public List<MoveCommand> GetAllValidMoves(PieceColor color)
        {
            return RuleEngine.GetValidMovesForColor(this, color);
        }

        /// <param name="trackRepetition">
        /// false = đi thử rồi hoàn tác ngay (chỉ để kiểm tra Vua có bị chiếu không):
        /// bỏ qua việc tạo chuỗi FEN để chạy nhanh hơn. Phải truyền cùng giá trị cho UndoMove.
        /// </param>
        public void ApplyMove(MoveCommand move, bool trackRepetition = true)
        {
            // Ghi nhớ thế cờ xuất phát (chỉ 1 lần, TRƯỚC khi đi nước đầu tiên)
            if (trackRepetition && _startPositionKey == null)
                _startPositionKey = PositionKey();

            move.WasFirstMove = move.MovedPiece.HasMoved;
            move.PreviousHalfMoveClock = HalfMoveClock;
            move.PreviousLastMoveCleared = _lastMoveCleared;
            _lastMoveCleared = false;

            // 1. Xử lý Bắt tốt qua đường (En Passant)
            if (move.IsEnPassant)
            {
                var capturedPawnPos = new Position(move.From.Row, move.To.Col);
                move.CapturedPiece = GetPieceAt(capturedPawnPos);
                SetPieceAt(capturedPawnPos, null);
            }
            else
            {
                move.CapturedPiece = GetPieceAt(move.To);
            }

            // 2. Di chuyển quân chính
            SetPieceAt(move.To, move.MovedPiece);
            SetPieceAt(move.From, null);
            move.MovedPiece.HasMoved = true;

            // 3. Xử lý Nhập thành (Castling) -> dịch chuyển thêm Xe
            if (move.IsCastling)
            {
                int row = move.From.Row;
                if (move.To.Col == 6) // Nhập thành gần (cánh Vua)
                {
                    var rook = GetPieceAt(new Position(row, 7))!;
                    SetPieceAt(new Position(row, 5), rook);
                    SetPieceAt(new Position(row, 7), null);
                    rook.HasMoved = true;
                }
                else if (move.To.Col == 2) // Nhập thành xa (cánh Hậu)
                {
                    var rook = GetPieceAt(new Position(row, 0))!;
                    SetPieceAt(new Position(row, 3), rook);
                    SetPieceAt(new Position(row, 0), null);
                    rook.HasMoved = true;
                }
            }

            // 4. Xử lý Phong cấp Tốt (Promotion)
            if (move.PromotionType != null)
            {
                ChessPiece promoted = move.PromotionType switch
                {
                    PieceType.Rook => new Rook(move.MovedPiece.Color, move.To) { HasMoved = true },
                    PieceType.Bishop => new Bishop(move.MovedPiece.Color, move.To) { HasMoved = true },
                    PieceType.Knight => new Knight(move.MovedPiece.Color, move.To) { HasMoved = true },
                    _ => new Queen(move.MovedPiece.Color, move.To) { HasMoved = true }
                };
                move.PromotedPiece = promoted;
                SetPieceAt(move.To, promoted);
            }

            // 5. Cập nhật luật 50 nước & Lịch sử lặp thế cờ
            if (move.MovedPiece.Type == PieceType.Pawn || move.CapturedPiece != null)
                HalfMoveClock = 0;
            else
                HalfMoveClock++;

            _moveHistory.Push(move);
            CurrentTurn = (CurrentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;

            // Đếm thế cờ SAU khi đổi lượt, để khóa có cả "lượt của ai"
            if (trackRepetition)
            {
                string key = PositionKey();
                _fenRepetitionCount[key] = _fenRepetitionCount.GetValueOrDefault(key, 0) + 1;
            }
        }

        public void UndoMove(MoveCommand move, bool trackRepetition = true)
        {
            if (trackRepetition)
            {
                string currentFen = PositionKey();
                if (_fenRepetitionCount.TryGetValue(currentFen, out int count))
                {
                    if (count <= 1)
                        _fenRepetitionCount.Remove(currentFen);
                    else
                        _fenRepetitionCount[currentFen] = count - 1;
                }
            }

            // Bỏ nước đi SAU khi trừ số lần lặp, vì khóa thế cờ cần biết nước vừa đi (ô bắt Tốt qua đường)
            if (_moveHistory.Count > 0 && _moveHistory.Peek() == move)
                _moveHistory.Pop();

            // Hoàn tác quân chính (trả lại quân Tốt gốc nếu đã phong cấp)
            SetPieceAt(move.From, move.MovedPiece);
            move.MovedPiece.HasMoved = move.WasFirstMove;
            HalfMoveClock = move.PreviousHalfMoveClock;

            if (move.IsEnPassant)
            {
                SetPieceAt(move.To, null);
                SetPieceAt(new Position(move.From.Row, move.To.Col), move.CapturedPiece);
            }
            else
            {
                SetPieceAt(move.To, move.CapturedPiece);
            }

            // Hoàn tác Nhập thành
            if (move.IsCastling)
            {
                int row = move.From.Row;
                if (move.To.Col == 6)
                {
                    var rook = GetPieceAt(new Position(row, 5))!;
                    SetPieceAt(new Position(row, 7), rook);
                    SetPieceAt(new Position(row, 5), null);
                    rook.HasMoved = false;
                }
                else if (move.To.Col == 2)
                {
                    var rook = GetPieceAt(new Position(row, 3))!;
                    SetPieceAt(new Position(row, 0), rook);
                    SetPieceAt(new Position(row, 3), null);
                    rook.HasMoved = false;
                }
            }

            _lastMoveCleared = move.PreviousLastMoveCleared;
            CurrentTurn = (CurrentTurn == PieceColor.White) ? PieceColor.Black : PieceColor.White;
        }

        public int TrackedPositionCount => _fenRepetitionCount.Count;

        public bool IsThreefoldRepetition()
        {
            string key = PositionKey();
            int count = _fenRepetitionCount.GetValueOrDefault(key, 0);
            if (key == _startPositionKey) count++;   // thế cờ xuất phát được tính là 1 lần xuất hiện
            return count >= 3;
        }

        // Hai thế cờ chỉ "giống nhau" theo chuẩn FIDE khi cùng vị trí quân, cùng lượt đi,
        // cùng quyền nhập thành và cùng ô bắt tốt qua đường khả dụng (nếu có).
        private string PositionKey()
        {
            string turn = CurrentTurn == PieceColor.White ? "w" : "b";
            string castling = GetCastlingRightsKey();
            string enPassant = GetEnPassantKey();
            return $"{ToFenString()} {turn} {castling} {enPassant}";
        }

        private string GetCastlingRightsKey()
        {
            var sb = new StringBuilder(4);
            bool CanCastle(int row, int rookCol)
            {
                var king = _grid[row, 4];
                var rook = _grid[row, rookCol];
                return king != null && king.Type == PieceType.King && !king.HasMoved
                    && rook != null && rook.Type == PieceType.Rook && !rook.HasMoved;
            }

            if (CanCastle(7, 7)) sb.Append('K');
            if (CanCastle(7, 0)) sb.Append('Q');
            if (CanCastle(0, 7)) sb.Append('k');
            if (CanCastle(0, 0)) sb.Append('q');
            return sb.Length > 0 ? sb.ToString() : "-";
        }

        private string GetEnPassantKey()
        {
            var last = LastMove;
            if (last == null
                || last.MovedPiece.Type != PieceType.Pawn
                || last.MovedPiece.Color == CurrentTurn
                || Math.Abs(last.From.Row - last.To.Row) != 2)
                return "-";

            var landedPawn = GetPieceAt(last.To);
            if (landedPawn == null || landedPawn.Type != PieceType.Pawn || landedPawn.Color == CurrentTurn)
                return "-";

            // Chỉ ghi nhận ô bắt tốt qua đường khi có Tốt đối phương đứng kề cạnh có thể bắt
            int row = last.To.Row;
            bool hasAdjacentEnemyPawn =
                IsPawnAt(row, last.To.Col - 1, CurrentTurn) ||
                IsPawnAt(row, last.To.Col + 1, CurrentTurn);
            if (!hasAdjacentEnemyPawn)
                return "-";

            int epRow = (last.From.Row + last.To.Row) / 2;
            return new Position(epRow, last.To.Col).ToAlgebraic();
        }

        private bool IsPawnAt(int row, int col, PieceColor color)
        {
            var p = GetPieceAt(new Position(row, col));
            return p != null && p.Color == color && p.Type == PieceType.Pawn;
        }

        public string ToFenString()
        {
            var sb = new StringBuilder();
            for (int r = 0; r < 8; r++)
            {
                int emptyCount = 0;
                for (int c = 0; c < 8; c++)
                {
                    var p = _grid[r, c];
                    if (p == null) emptyCount++;
                    else
                    {
                        if (emptyCount > 0) { sb.Append(emptyCount); emptyCount = 0; }
                        char ch = p.Type switch
                        {
                            PieceType.Pawn => 'p',
                            PieceType.Rook => 'r',
                            PieceType.Knight => 'n',
                            PieceType.Bishop => 'b',
                            PieceType.Queen => 'q',
                            PieceType.King => 'k',
                            _ => '?'
                        };
                        sb.Append(p.Color == PieceColor.White ? char.ToUpper(ch) : ch);
                    }
                }
                if (emptyCount > 0) sb.Append(emptyCount);
                if (r < 7) sb.Append('/');
            }
            return sb.ToString();
        }
    }
}