using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Phong cấp 1 Tốt của mình thành Hậu hoặc Xe
    public class PromotePawnEffect : CardEffect
    {
        private readonly PieceType _newType;
        private readonly int _score;

        public PromotePawnEffect(int score, PieceType newType)
        {
            _score = score;
            _newType = newType;
        }

        public override int GetScore(BoardState board, PieceColor me) =>
            CardBoard.HasPiece(board, me, PieceType.Pawn) ? _score : 10;

        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            return p != null && p.Color == me && p.Type == PieceType.Pawn;
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || !CanTarget(board, me, target))
                return Fail("Mục tiêu không phải quân Tốt hợp lệ để phong cấp.");
            var promoted = CardBoard.CreatePiece(_newType, me, target);
            promoted.HasMoved = true;
            board.SetPieceAt(target, promoted);
            return Ok($"Phong {CardBoard.GetName(_newType)} Tốt {CardBoard.ToSquare(target)}");
        }
    }
}