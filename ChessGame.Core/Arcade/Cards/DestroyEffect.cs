using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Tiêu diệt 1 quân đối thủ thuộc các loại cho trước
    public class DestroyEffect : CardEffect
    {
        private readonly PieceType[] _types;
        private readonly int _score;

        public DestroyEffect(int score, params PieceType[] types)
        {
            _score = score;
            _types = types;
        }

        public override int GetScore(BoardState board, PieceColor me) =>
            GetTargets(board, me).Count > 0 ? _score : 10;

        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            return p != null && p.Color != me && _types.Contains(p.Type);
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || !CanTarget(board, me, target))
                return Fail("Mục tiêu không hợp lệ để tiêu diệt.");

            var victim = board.GetPieceAt(target)!;
            board.SetPieceAt(target, null);
            return Ok($"Diệt {CardBoard.GetName(victim.Type)} {CardBoard.ToSquare(target)}", victim.Type);
        }
    }
}