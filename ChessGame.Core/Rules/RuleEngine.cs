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
                        last.MovedPiece.Color != color &&          // phải là Tốt của ĐỐI PHƯƠNG
                        board.GetPieceAt(last.To)?.Type == PieceType.Pawn &&   // Tốt đó phải còn trên bàn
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

                validMoves.AddRange(pieceBaseMoves);
            }

            return validMoves;
        }

        private static void TryAddSafeMove(BoardState board, PieceColor color, MoveCommand cmd, List<MoveCommand> validMoves)
        {
            // Đi thử rồi hoàn tác ngay -> không cần ghi lịch sử lặp thế cờ (nhanh hơn nhiều)
            cmd.Execute(board, trackRepetition: false);
            bool stillInCheck = IsKingInCheck(board, color);
            cmd.Undo(board, trackRepetition: false);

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

            // Ngoài 2 Vua chỉ còn Tượng, và mọi Tượng đứng cùng màu ô -> không bên nào chiếu hết được
            var others = whitePieces.Concat(blackPieces).Where(p => p.Type != PieceType.King).ToList();
            if (others.Count > 0 && others.All(p => p.Type == PieceType.Bishop))
            {
                int firstColor = SquareColor(others[0]);
                if (others.All(p => SquareColor(p) == firstColor))
                    return true;
            }

            return false;
        }

        // Màu ô của quân cờ: 0 hoặc 1 (hai ô cạnh nhau luôn khác màu)
        private static int SquareColor(ChessPiece piece)
        {
            return (piece.CurrentPosition.Row + piece.CurrentPosition.Col) % 2;
        }

        // Bên này còn đủ quân để chiếu hết không? Chỉ còn Vua, hoặc Vua + 1 Mã/Tượng thì không.
        // Dùng khi đối thủ hết giờ: còn đủ quân thì thắng, không đủ thì hòa (luật FIDE).
        public static bool CanStillCheckmate(BoardState board, PieceColor side)
        {
            var pieces = board.GetAllPieces(side).Where(p => p.Type != PieceType.King).ToList();
            if (pieces.Count == 0) return false;
            if (pieces.Count == 1) return pieces[0].Type is not (PieceType.Bishop or PieceType.Knight);
            return true;
        }

        // Thẻ bài có thể làm MỘT TRONG HAI bên bị chiếu, nên phải xét cả hai (đối thủ trước, mình sau).
        // CheckedSide là bên đang bị chiếu hoặc chiếu hết, null nếu không bên nào.
        public static (GameStatus Status, PieceColor? CheckedSide) EvaluateAfterCard(BoardState board, PieceColor caster)
        {
            PieceColor enemy = caster == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var enemyStatus = EvaluateGameStatus(board, enemy);
            var casterStatus = EvaluateGameStatus(board, caster);

            // Ván kết thúc ngay
            if (enemyStatus == GameStatus.Checkmate) return (GameStatus.Checkmate, enemy);
            // Đối thủ hết nước đi thì chưa hòa, vì vẫn là lượt của người dùng thẻ
            if (enemyStatus == GameStatus.Draw) return (enemyStatus, null);
            if (casterStatus == GameStatus.Checkmate) return (GameStatus.Checkmate, caster);
            if (casterStatus is GameStatus.Stalemate or GameStatus.Draw) return (casterStatus, null);

            // Đối thủ bị chiếu nhưng vẫn là lượt của người dùng thẻ, nên ván chơi tiếp bình thường
            if (enemyStatus == GameStatus.Check) return (GameStatus.Playing, enemy);
            if (casterStatus == GameStatus.Check) return (GameStatus.Check, caster);
            return (GameStatus.Playing, null);
        }

        // Vừa đi xong một nước. Bình thường thì xét đối thủ, nhưng nếu còn lượt đi kép
        // mà đối thủ hết nước đi thì chưa hòa: người đi còn đi tiếp, nên xét chính người đi.
        public static GameStatus EvaluateAfterMove(BoardState board, PieceColor mover, bool hasExtraTurn)
        {
            PieceColor enemy = mover == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var status = EvaluateGameStatus(board, enemy);
            return hasExtraTurn && status == GameStatus.Stalemate ? EvaluateGameStatus(board, mover) : status;
        }

        /// <summary>Kiểm tra 3 điều kiện hòa cờ chuẩn FIDE (50 nước, lặp 3 lần, không đủ quân chiếu hết).</summary>
        public static bool IsDrawRule(BoardState board) =>
            board.HalfMoveClock >= 100 || board.IsThreefoldRepetition() || HasInsufficientMaterial(board);

        public static GameStatus EvaluateGameStatus(BoardState board, PieceColor turnColor)
        {
            bool inCheck = IsKingInCheck(board, turnColor);
            var validMoves = GetValidMovesForColor(board, turnColor);

            if (validMoves.Count == 0)
                return inCheck ? GameStatus.Checkmate : GameStatus.Stalemate;

            // Các điều kiện hòa cờ chuẩn quốc tế
            if (IsDrawRule(board))
                return GameStatus.Draw;

            return inCheck ? GameStatus.Check : GameStatus.Playing;
        }
    }
}