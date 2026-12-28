using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Bước Nhảy Linh Hoạt: Tốt tiến thẳng 2 ô
    public class PawnSprintEffect : CardEffect
    {
        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            if (p == null || p.Color != me || p.Type != PieceType.Pawn) return false;

            var oneStep = new Position(pos.Row + CardBoard.Forward(me), pos.Col);
            var twoSteps = new Position(pos.Row + 2 * CardBoard.Forward(me), pos.Col);
            if (twoSteps.Row < 1 || twoSteps.Row > 6) return false;   // không cho Tốt nhảy vào hàng cuối

            return board.GetPieceAt(oneStep) == null && board.GetPieceAt(twoSteps) == null && !CardBoard.LeavesOwnKingInCheck(board, me, clone => CardBoard.Move(clone, pos, twoSteps));
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || !CanTarget(board, me, target))
                return Fail("Quân Tốt đã chọn không thể tiến thẳng 2 ô.");
            var dest = new Position(target.Row + 2 * CardBoard.Forward(me), target.Col);
            CardBoard.Move(board, target, dest);
            return Ok($"Tốt {CardBoard.ToSquare(target)}→{CardBoard.ToSquare(dest)}");
        }
    }
}