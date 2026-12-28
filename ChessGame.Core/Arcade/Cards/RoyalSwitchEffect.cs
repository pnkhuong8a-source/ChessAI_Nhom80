using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade.Cards
{
    // Dịch Chuyển Hoàng Gia: đổi chỗ Vua với 1 Xe của mình
    public class RoyalSwitchEffect : CardEffect
    {
        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            if (p == null || p.Color != me || p.Type != PieceType.Rook) return false;
            var king = BoardAnalyzer.FindKingPosition(board, me);
            if (king == null) return false;
            return !CardBoard.LeavesOwnKingInCheck(board, me, clone => CardBoard.Swap(clone, king, pos));
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || !CanTarget(board, me, target))
                return Fail("Quân Xe đã chọn không hợp lệ.");
            Position king = BoardAnalyzer.FindKingPosition(board, me)!;
            CardBoard.Swap(board, king, target);
            if (board.GetPieceAt(target) is { } movedKing) movedKing.HasMoved = true;
            if (board.GetPieceAt(king) is { } movedRook) movedRook.HasMoved = true;
            return Ok($"Đổi chỗ Vua {CardBoard.ToSquare(king)} ↔ Xe {CardBoard.ToSquare(target)}");
        }
    }
}