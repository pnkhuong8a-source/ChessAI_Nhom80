using ChessGame.Core.Arcade;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Rules
{
    public static class RuleEngine
    {
        private static readonly (int dr, int dc)[] KnightJumps =
    { (-2, -1), (-2, 1), (-1, -2), (-1, 2), (1, -2), (1, 2), (2, -1), (2, 1) };
        private static readonly (int dr, int dc)[] StraightDirs = { (-1, 0), (1, 0), (0, -1), (0, 1) };
        private static readonly (int dr, int dc)[] DiagonalDirs = { (-1, -1), (-1, 1), (1, -1), (1, 1) };

        /// <summary>
        /// Ô "target" có bị quân màu byAttackerColor tấn công không?
        /// Cách nhanh: đứng TỪ ô target nhìn ra ngoài (như thể target là Mã, Xe, Tượng...)
        /// rồi xem ở đó có quân địch đúng loại không. Không cần sinh nước đi của mọi quân địch.
        /// </summary>
        public static bool IsSquareAttacked(BoardState board, Position target, PieceColor byAttackerColor)
        {
            bool IsEnemy(int r, int c, PieceType type)
            {
                var p = board.GetPieceAt(new Position(r, c));
                return p != null && p.Color == byAttackerColor && p.Type == type;
            }

            // 1. Tốt: Tốt Trắng ăn chéo lên trên, nên nó phải đứng ở hàng BÊN DƯỚI ô target (và ngược lại)
            int pawnRow = byAttackerColor == PieceColor.White ? target.Row + 1 : target.Row - 1;
            if (IsEnemy(pawnRow, target.Col - 1, PieceType.Pawn) || IsEnemy(pawnRow, target.Col + 1, PieceType.Pawn))
                return true;

            // 2. Mã và Vua: chỉ nhảy 1 bước
            foreach (var (dr, dc) in KnightJumps)
                if (IsEnemy(target.Row + dr, target.Col + dc, PieceType.Knight)) return true;
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                    if ((dr != 0 || dc != 0) && IsEnemy(target.Row + dr, target.Col + dc, PieceType.King)) return true;

            // 3. Xe/Hậu theo hàng-cột, Tượng/Hậu theo đường chéo: đi tới khi gặp quân đầu tiên
            return SlidingAttack(board, target, byAttackerColor, StraightDirs, PieceType.Rook)
                || SlidingAttack(board, target, byAttackerColor, DiagonalDirs, PieceType.Bishop);
        }

        private static bool SlidingAttack(BoardState board, Position target, PieceColor attacker,
                                          (int dr, int dc)[] dirs, PieceType slider)
        {
            foreach (var (dr, dc) in dirs)
            {
                int r = target.Row + dr, c = target.Col + dc;
                while (r >= 0 && r < 8 && c >= 0 && c < 8)
                {
                    var p = board.GetPieceAt(new Position(r, c));
                    if (p != null)
                    {
                        if (p.Color == attacker && (p.Type == slider || p.Type == PieceType.Queen)) return true;
                        break;   // bị quân đầu tiên chắn đường
                    }
                    r += dr; c += dc;
                }
            }
            return false;
        }

        public static bool IsKingInCheck(BoardState board, PieceColor kingColor)
        {
            var king = board.GetAllPieces(kingColor).FirstOrDefault(p => p.Type == PieceType.King);
            if (king == null) return true;

            PieceColor enemyColor = (kingColor == PieceColor.White) ? PieceColor.Black : PieceColor.White;
            return IsSquareAttacked(board, king.CurrentPosition, enemyColor);
        }

        public static List<MoveCommand> GetValidMovesForColor(BoardState board, PieceColor color)
            => GetValidMovesForColor(board, color, null);

        public static List<MoveCommand> GetValidMovesForColor(
            BoardState board,
            PieceColor color,
            ArcadeMatchManager? arcadeManager)
        {
            var validMoves = new List<MoveCommand>();
            PieceColor enemyColor = (color == PieceColor.White) ? PieceColor.Black : PieceColor.White;

            foreach (var piece in board.GetAllPieces(color))
            {
                var pieceBaseMoves = new List<MoveCommand>();

                // 1. Các nước đi cơ bản & Phong cấp 4 quân
                foreach (var targetPos in piece.GetPseudoLegalMoves(board))
                {
                    // Vua không bao giờ bị "ăn": bỏ mọi nước có ô đích là Vua đối phương
                    var victim = board.GetPieceAt(targetPos);
                    if (victim != null && victim.Type == PieceType.King)
                        continue;

                    if (piece.Type == PieceType.Pawn && (targetPos.Row == 0 || targetPos.Row == 7))
                    {
                        PieceType[] promoOptions = { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };
                        foreach (var promo in promoOptions)
                            TryAddSafeMove(board, color, new MoveCommand(piece.CurrentPosition, targetPos, piece, promo), pieceBaseMoves);
                    }
                    else
                    {
                        TryAddSafeMove(board, color, new MoveCommand(piece.CurrentPosition, targetPos, piece), pieceBaseMoves);
                    }
                }

                // 2. Luật Bắt tốt qua đường (En Passant)
                if (piece.Type == PieceType.Pawn && board.LastMove != null)
                {
                    var last = board.LastMove;
                    if (last.MovedPiece.Type == PieceType.Pawn &&
                        Math.Abs(last.From.Row - last.To.Row) == 2 &&
                        last.To.Row == piece.CurrentPosition.Row &&
                        Math.Abs(last.To.Col - piece.CurrentPosition.Col) == 1)
                    {
                        int dir = (color == PieceColor.White) ? -1 : 1;
                        var epTarget = new Position(piece.CurrentPosition.Row + dir, last.To.Col);
                        var epCmd = new MoveCommand(piece.CurrentPosition, epTarget, piece) { IsEnPassant = true };
                        TryAddSafeMove(board, color, epCmd, pieceBaseMoves);
                    }
                }

                // 3. Luật Nhập thành (Castling)
                // Vua phải đứng đúng ô xuất phát: hàng cuối của mình, cột e (cột 4)
                int homeRow = (color == PieceColor.White) ? 7 : 0;
                if (piece.Type == PieceType.King && !piece.HasMoved &&
                    piece.CurrentPosition.Row == homeRow &&
                    piece.CurrentPosition.Col == 4 &&
                    !IsKingInCheck(board, color))
               
                    {
                    int row = piece.CurrentPosition.Row;
                    // Nhập thành gần (cánh Vua: cột 4 -> 6, Xe ở cột 7)
                    var kingRook = board.GetPieceAt(new Position(row, 7));
                    if (kingRook != null && kingRook.Type == PieceType.Rook && !kingRook.HasMoved &&
                        board.GetPieceAt(new Position(row, 5)) == null &&
                        board.GetPieceAt(new Position(row, 6)) == null &&
                        !IsSquareAttacked(board, new Position(row, 5), enemyColor) &&
                        !IsSquareAttacked(board, new Position(row, 6), enemyColor))
                    {
                        pieceBaseMoves.Add(new MoveCommand(piece.CurrentPosition, new Position(row, 6), piece) { IsCastling = true });
                    }

                    // Nhập thành xa (cánh Hậu: cột 4 -> 2, Xe ở cột 0)
                    var queenRook = board.GetPieceAt(new Position(row, 0));
                    if (queenRook != null && queenRook.Type == PieceType.Rook && !queenRook.HasMoved &&
                        board.GetPieceAt(new Position(row, 1)) == null &&
                        board.GetPieceAt(new Position(row, 2)) == null &&
                        board.GetPieceAt(new Position(row, 3)) == null &&
                        !IsSquareAttacked(board, new Position(row, 3), enemyColor) &&
                        !IsSquareAttacked(board, new Position(row, 2), enemyColor))
                    {
                        pieceBaseMoves.Add(new MoveCommand(piece.CurrentPosition, new Position(row, 2), piece) { IsCastling = true });
                    }
                }

                // Chế độ thường / Rank -> giữ nguyên danh sách nước đi chuẩn
                if (arcadeManager == null)
                {
                    validMoves.AddRange(pieceBaseMoves);
                    continue;
                }

                // Chế độ Giải trí -> lọc theo hiệu ứng thẻ & bổ sung các bước di chuyển đặc biệt
                var baseTargets = pieceBaseMoves
                    .Select(m => m.To)
                    .Distinct()
                    .ToList();

                var arcadeTargets = ArcadeRulesEngine.GetArcadeLegalMoves(
                    board,
                    piece,
                    baseTargets,
                    arcadeManager,
                    ArcadeMoveProcessor.IsExecutingSubMove);

                foreach (var dest in arcadeTargets)
                {
                    var matchingBaseCmds = pieceBaseMoves
                        .Where(m => m.To.Row == dest.Row && m.To.Col == dest.Col)
                        .ToList();

                    if (matchingBaseCmds.Count > 0)
                    {
                        validMoves.AddRange(matchingBaseCmds);
                    }
                    else
                    {
                        // Nước đi mới được mở khóa từ thẻ buff (Lách Chéo, Mã Nhảy Xa, Tượng Xuyên Thấu, Hậu Tàng Hình...)
                        if (piece.Type == PieceType.Pawn && (dest.Row == 0 || dest.Row == 7))
                        {
                            PieceType[] promoOptions = { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight };
                            foreach (var promo in promoOptions)
                                validMoves.Add(new MoveCommand(piece.CurrentPosition, dest, piece, promo));
                        }
                        else
                        {
                            validMoves.Add(new MoveCommand(piece.CurrentPosition, dest, piece));
                        }
                    }
                }
            }

            return validMoves;
        }

        private static void TryAddSafeMove(BoardState board, PieceColor color, MoveCommand cmd, List<MoveCommand> validMoves)
        {
            // Đi thử rồi hoàn tác ngay -> không cần ghi lịch sử lặp thế cờ (nhanh hơn nhiều)
            board.ApplyMove(cmd, trackRepetition: false);
            bool stillInCheck = IsKingInCheck(board, color);
            board.UndoMove(cmd, trackRepetition: false);

            if (!stillInCheck)
                validMoves.Add(cmd);
        }

        public static bool HasInsufficientMaterial(BoardState board)
        {
            var whitePieces = board.GetAllPieces(PieceColor.White);
            var blackPieces = board.GetAllPieces(PieceColor.Black);

            if (whitePieces.Count == 1 && blackPieces.Count == 1) return true; // Vua đấu Vua
            if (whitePieces.Count == 1 && blackPieces.Count == 2 &&
                blackPieces.Any(p => p.Type == PieceType.Bishop || p.Type == PieceType.Knight)) return true;
            if (blackPieces.Count == 1 && whitePieces.Count == 2 &&
                whitePieces.Any(p => p.Type == PieceType.Bishop || p.Type == PieceType.Knight)) return true;

            return false;
        }

        public static GameStatus EvaluateGameStatus(BoardState board, PieceColor turnColor)
            => EvaluateGameStatus(board, turnColor, null);

        public static GameStatus EvaluateGameStatus(
            BoardState board,
            PieceColor turnColor,
            ArcadeMatchManager? arcadeManager)
        {
            bool inCheck = IsKingInCheck(board, turnColor);
            var validMoves = GetValidMovesForColor(board, turnColor, arcadeManager);

            if (validMoves.Count == 0)
                return inCheck ? GameStatus.Checkmate : GameStatus.Stalemate;

            // Các điều kiện hòa cờ chuẩn quốc tế
            if (board.HalfMoveClock >= 100 || board.IsThreefoldRepetition() || HasInsufficientMaterial(board))
                return GameStatus.Draw;

            return inCheck ? GameStatus.Check : GameStatus.Playing;
        }
    }
}