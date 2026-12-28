using System.Diagnostics;
using System.Threading;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.AI
{
    /// <summary>
    /// Bộ não AI cờ vua: Minimax + Cắt tỉa Alpha-Beta + Quiescence Search.
    ///
    /// QUY ƯỚC ĐIỂM: điểm luôn tính theo góc nhìn quân TRẮNG.
    ///   - Điểm dương  (+) = Trắng đang lợi thế  -> Trắng muốn điểm càng LỚN càng tốt (Max)
    ///   - Điểm âm     (-) = Đen đang lợi thế    -> Đen muốn điểm càng NHỎ càng tốt  (Min)
    ///   - Đơn vị "centipawn": 100 điểm ≈ 1 con Tốt.
    /// </summary>
    public class AISolver : IAISolver
    {
        private const int Infinity = 1_000_000;        // "vô cực" dùng làm giá trị khởi đầu
        private const int CheckmateScore = 100_000;    // điểm chiếu hết (lớn hơn mọi điểm quân cờ)
        private const int QuiescenceMaxDepth = 4;      // tối đa 4 lần ăn qua ăn lại ở cuối nhánh
        private const int MaxCheckExtensions = 3;      // giới hạn số lần mở rộng độ sâu khi bị chiếu để tránh tràn stack

        // Ngữ cảnh thời gian cục bộ cho MỖI lần gọi tìm kiếm (thread-safe khi gọi song song)
        private readonly struct SearchContext
        {
            public Stopwatch? Timer { get; }
            public long TimeLimitMs { get; }
            public CancellationToken CancellationToken { get; }
            public bool TimeUp => CancellationToken.IsCancellationRequested || (Timer != null && Timer.ElapsedMilliseconds >= TimeLimitMs);

            public SearchContext(Stopwatch? timer, long timeLimitMs, CancellationToken cancellationToken = default)
            {
                Timer = timer;
                TimeLimitMs = timeLimitMs;
                CancellationToken = cancellationToken;
            }
        }

        // =====================================================================
        // 1. HÀM CÔNG KHAI
        // =====================================================================

        /// <summary>
        /// Tìm nước đi tốt nhất cho phe aiColor, nhìn trước depth nửa nước (khuyên dùng 2 hoặc 3).
        /// </summary>
        public MoveCommand? FindBestMove(BoardState board, PieceColor aiColor, int depth = 3, CancellationToken cancellationToken = default)
        {
            return SearchRoot(board, aiColor, depth, tryFirst: null, context: new SearchContext(null, 0, cancellationToken));
        }

        /// <summary>
        /// Tìm nước tốt nhất trong khoảng thời gian cho phép (dùng cho GỢI Ý và bot cấp cao).
        /// "Iterative deepening": tính xong độ sâu 1, rồi 2, rồi 3, 4... cho tới khi hết giờ.
        /// Hết giờ giữa chừng thì bỏ kết quả dở dang, dùng kết quả của độ sâu đã tính XONG gần nhất.
        /// </summary>
        public MoveCommand? FindBestMoveTimed(BoardState board, PieceColor aiColor, int timeLimitMs = 2000, int maxDepth = 6, CancellationToken cancellationToken = default)
        {
            var context = new SearchContext(Stopwatch.StartNew(), timeLimitMs, cancellationToken);

            MoveCommand? bestMove = null;
            for (int depth = 1; depth <= maxDepth; depth++)
            {
                // Thử nước tốt nhất của độ sâu trước TRƯỚC TIÊN -> alpha-beta cắt tỉa nhiều hơn
                var move = SearchRoot(board, aiColor, depth, tryFirst: bestMove, context: context);
                if (context.TimeUp) break;          // độ sâu này chưa tính xong -> không dùng
                bestMove = move;
            }

            if (context.CancellationToken.IsCancellationRequested) return bestMove;
            return bestMove ?? FindBestMove(board, aiColor, 1, cancellationToken);   // phòng khi máy quá chậm
        }

        private MoveCommand? SearchRoot(BoardState board, PieceColor aiColor, int depth, MoveCommand? tryFirst, SearchContext context)
        {
            var moves = OrderMoves(board, board.GetAllValidMoves(aiColor));
            if (moves.Count == 0) return null;

            // Đưa nước "tryFirst" lên đầu danh sách (so theo ô đi, ô đến, loại phong cấp)
            if (tryFirst != null)
            {
                var first = moves.FirstOrDefault(m => m.From == tryFirst.From && m.To == tryFirst.To && m.PromotionType == tryFirst.PromotionType);
                if (first != null)
                {
                    moves.Remove(first);
                    moves.Insert(0, first);
                }
            }

            bool isWhite = aiColor == PieceColor.White;
            MoveCommand? bestMove = null;
            int bestScore = isWhite ? -Infinity : Infinity;
            int alpha = -Infinity, beta = Infinity;

            foreach (var move in moves)
            {
                // Đi thử -> để đối thủ trả lời (Minimax) -> hoàn tác
                move.Execute(board);
                int score = Minimax(board, depth - 1, alpha, beta, !isWhite, context, MaxCheckExtensions, allowNullMove: true);
                move.Undo(board);
                if (context.TimeUp) break;

                // Trắng tìm điểm lớn nhất, Đen tìm điểm nhỏ nhất
                bool isBetter = isWhite ? score > bestScore : score < bestScore;
                if (isBetter)
                {
                    bestScore = score;
                    bestMove = move;
                }

                // Cập nhật cửa sổ alpha-beta để các nước sau được cắt tỉa nhanh hơn
                if (isWhite) alpha = Math.Max(alpha, bestScore);
                else beta = Math.Min(beta, bestScore);
            }
            return bestMove;
        }

        /// <summary>
        /// Chấm điểm 1 nước đi cụ thể, theo góc nhìn của aiColor (càng lớn càng tốt cho aiColor).
        /// </summary>
        public int ScoreMove(BoardState board, MoveCommand move, PieceColor aiColor, int depth = 2, CancellationToken cancellationToken = default)
        {
            var context = new SearchContext(null, 0, cancellationToken);
            move.Execute(board);
            int score = Minimax(board, depth - 1, -Infinity, Infinity, aiColor != PieceColor.White, context, MaxCheckExtensions, allowNullMove: true);
            move.Undo(board);

            // Minimax trả điểm theo góc nhìn Trắng -> đổi dấu nếu AI cầm quân Đen
            return aiColor == PieceColor.White ? score : -score;
        }

        // =====================================================================
        // 2. MINIMAX + ALPHA-BETA
        // =====================================================================

        private int Minimax(BoardState board, int depth, int alpha, int beta, bool isWhiteTurn, SearchContext context, int checkExtensionsLeft, bool allowNullMove)
        {
            if (context.TimeUp) return 0;   // hết giờ / hủy: thoát nhanh, kết quả độ sâu này sẽ bị bỏ

            PieceColor turn = isWhiteTurn ? PieceColor.White : PieceColor.Black;
            var moves = board.GetAllValidMoves(turn);

            // --- Ván cờ đã kết thúc? ---
            if (moves.Count == 0)
            {
                if (RuleEngine.IsKingInCheck(board, turn))
                {
                    // Bị chiếu hết. Cộng thêm depth: chiếu hết càng SỚM (depth còn lớn) càng được ưu tiên.
                    return isWhiteTurn ? -(CheckmateScore + depth) : (CheckmateScore + depth);
                }
                return 0; // Hết nước đi mà không bị chiếu -> hòa
            }
            if (IsDraw(board)) return 0;

            // --- Đang bị chiếu: tính thêm 1 nửa nước (CÓ GIỚI HẠN để tránh tràn stack khi chuỗi chiếu dài) ---
            bool inCheck = RuleEngine.IsKingInCheck(board, turn);
            if (inCheck && checkExtensionsLeft > 0)
            {
                depth++;
                checkExtensionsLeft--;
            }

            // --- Hết độ sâu: không chấm điểm ngay mà tính nốt các nước ăn quân ---
            if (depth <= 0)
                return Quiescence(board, alpha, beta, isWhiteTurn, QuiescenceMaxDepth, context);

            // --- Null-move pruning đồng bộ trạng thái: đảo CurrentTurn, tắt En Passant, cấm double null-move ---
            if (allowNullMove && !inCheck && depth >= 3 && HasPiecesOtherThanPawns(board, turn))
            {
                int standPat = HeuristicEvaluator.Evaluate(board);
                bool shouldTryNull = (isWhiteTurn && standPat >= beta) || (!isWhiteTurn && standPat <= alpha);
                if (shouldTryNull)
                {
                    bool prevCleared = board.ApplyNullMove();
                    int nullScore;
                    try
                    {
                        nullScore = isWhiteTurn
                            ? Minimax(board, depth - 3, beta - 1, beta, false, context, checkExtensionsLeft, allowNullMove: false)
                            : Minimax(board, depth - 3, alpha, alpha + 1, true, context, checkExtensionsLeft, allowNullMove: false);
                    }
                    finally
                    {
                        board.UndoNullMove(prevCleared);
                    }
                    if (context.TimeUp) return 0;
                    if (isWhiteTurn && nullScore >= beta) return beta;
                    if (!isWhiteTurn && nullScore <= alpha) return alpha;
                }
            }

            // --- Thử từng nước, nước "hứa hẹn" trước để cắt tỉa được nhiều ---
            int best = isWhiteTurn ? -Infinity : Infinity;
            foreach (var move in OrderMoves(board, moves))
            {
                move.Execute(board);
                int score = Minimax(board, depth - 1, alpha, beta, !isWhiteTurn, context, checkExtensionsLeft, allowNullMove: true);
                move.Undo(board);
                if (context.TimeUp) return 0;

                if (isWhiteTurn)
                {
                    best = Math.Max(best, score);
                    alpha = Math.Max(alpha, score);
                }
                else
                {
                    best = Math.Min(best, score);
                    beta = Math.Min(beta, score);
                }

                if (beta <= alpha) break; // Cắt tỉa
            }
            return best;
        }

        // =====================================================================
        // 3. QUIESCENCE SEARCH (tìm kiếm "yên tĩnh")
        // =====================================================================

        private int Quiescence(BoardState board, int alpha, int beta, bool isWhiteTurn, int depthLeft, SearchContext context)
        {
            if (context.TimeUp) return 0;

            // "Stand pat": điểm nếu bên đang đi KHÔNG ăn gì nữa (cờ vua không bắt buộc phải ăn)
            int standPat = HeuristicEvaluator.Evaluate(board);
            if (depthLeft == 0) return standPat;

            if (isWhiteTurn)
            {
                if (standPat >= beta) return standPat;
                alpha = Math.Max(alpha, standPat);
            }
            else
            {
                if (standPat <= alpha) return standPat;
                beta = Math.Min(beta, standPat);
            }

            PieceColor turn = isWhiteTurn ? PieceColor.White : PieceColor.Black;
            int best = standPat;
            foreach (var move in OrderMoves(board, GetCaptureMoves(board, turn)))
            {
                // Đi thử. Nước làm Vua mình bị chiếu là không hợp lệ -> bỏ qua.
                move.Execute(board, trackRepetition: false);
                bool illegal = RuleEngine.IsKingInCheck(board, turn);
                int score = illegal ? 0 : Quiescence(board, alpha, beta, !isWhiteTurn, depthLeft - 1, context);
                move.Undo(board, trackRepetition: false);
                if (illegal) continue;
                if (context.TimeUp) return 0;

                if (isWhiteTurn)
                {
                    best = Math.Max(best, score);
                    alpha = Math.Max(alpha, score);
                }
                else
                {
                    best = Math.Min(best, score);
                    beta = Math.Min(beta, score);
                }

                if (beta <= alpha) break;
            }
            return best;
        }

        // =====================================================================
        // 4. HÀM PHỤ
        // =====================================================================

        private static bool IsDraw(BoardState board) => RuleEngine.IsDrawRule(board);

        /// <summary>Còn quân nào khác Tốt và Vua không (dùng cho "nhường lượt").</summary>
        private static bool HasPiecesOtherThanPawns(BoardState board, PieceColor color) =>
            board.GetAllPieces(color).Any(p => p.Type != PieceType.Pawn && p.Type != PieceType.King);

        /// <summary>
        /// Lấy NHANH các nước ăn quân (bao gồm cả bắt tốt qua đường).
        /// Chưa kiểm tra Vua có bị chiếu không (để lúc đi thử mới kiểm tra).
        /// </summary>
        private static List<MoveCommand> GetCaptureMoves(BoardState board, PieceColor color)
        {
            var captures = new List<MoveCommand>();
            var last = board.LastMove;
            bool canEnPassant = last != null
                && last.MovedPiece.Type == PieceType.Pawn
                && last.MovedPiece.Color != color
                && board.GetPieceAt(last.To)?.Type == PieceType.Pawn
                && Math.Abs(last.From.Row - last.To.Row) == 2;

            foreach (var piece in board.GetAllPieces(color))
            {
                foreach (var to in piece.GetPseudoLegalMoves(board))
                {
                    var victim = board.GetPieceAt(to);
                    if (victim == null || victim.Type == PieceType.King) continue;
                    bool isPromotion = piece.Type == PieceType.Pawn && (to.Row == 0 || to.Row == 7);
                    captures.Add(new MoveCommand(piece.CurrentPosition, to, piece, isPromotion ? PieceType.Queen : null));
                }

                if (canEnPassant && piece.Type == PieceType.Pawn
                    && last!.To.Row == piece.CurrentPosition.Row
                    && Math.Abs(last.To.Col - piece.CurrentPosition.Col) == 1)
                {
                    int dir = color == PieceColor.White ? -1 : 1;
                    var epTarget = new Position(piece.CurrentPosition.Row + dir, last.To.Col);
                    captures.Add(new MoveCommand(piece.CurrentPosition, epTarget, piece) { IsEnPassant = true });
                }
            }
            return captures;
        }

        /// <summary>
        /// Sắp xếp nước đi: phong cấp trước, rồi các nước ăn quân theo MVV-LVA.
        /// </summary>
        private static List<MoveCommand> OrderMoves(BoardState board, List<MoveCommand> moves) =>
            moves.OrderByDescending(m => MoveOrderScore(board, m)).ToList();

        private static int MoveOrderScore(BoardState board, MoveCommand move)
        {
            int score = 0;
            if (move.PromotionType != null) score += 1000;

            if (move.IsEnPassant)
            {
                // Bắt tốt qua đường: Tốt ăn Tốt
                score += HeuristicEvaluator.GetPieceValue(PieceType.Pawn)
                       - HeuristicEvaluator.GetPieceValue(PieceType.Pawn) / 10;
            }
            else
            {
                var victim = board.GetPieceAt(move.To);
                if (victim != null)
                    score += HeuristicEvaluator.GetPieceValue(victim.Type)
                           - HeuristicEvaluator.GetPieceValue(move.MovedPiece.Type) / 10;
            }

            return score;
        }
    }
}
