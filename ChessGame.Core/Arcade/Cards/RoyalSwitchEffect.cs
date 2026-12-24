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
            return p != null && p.Color == me && p.Type == PieceType.Rook
                && BoardAnalyzer.FindKingPosition(board, me) != null;
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            Position? king = BoardAnalyzer.FindKingPosition(board, me);
            if (target == null || king == null) return Fail("Chưa chọn Xe.");
            CardBoard.Swap(board, king, target);
            return Ok("Hoán đổi Vua và Xe!");
        }
    }
}