using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Xung Kích Cận Chiến (Cấp 3): tiêu diệt Tốt, Mã hoặc Tượng đối thủ đứng kề cạnh Mã/Tượng của mình
    public class AdjacentStrikeEffect : DestroyEffect
    {
        public AdjacentStrikeEffect() : base(78, PieceType.Pawn, PieceType.Knight, PieceType.Bishop) { }

        public override int GetScore(BoardState board, PieceColor me) =>
            GetTargets(board, me).Count > 0 ? 78 : 10;

        public override bool CanTarget(BoardState board, PieceColor me, Position pos) =>
            base.CanTarget(board, me, pos) && CardBoard.AllSquares.Any(other => IsMyMinorNextTo(board, me, pos, other));

        private static bool IsMyMinorNextTo(BoardState board, PieceColor me, Position pos, Position other)
        {
            var p = board.GetPieceAt(other);
            return p != null && p.Color == me && (p.Type is PieceType.Knight or PieceType.Bishop)
                && Math.Abs(pos.Row - other.Row) <= 1
                && Math.Abs(pos.Col - other.Col) <= 1;
        }
    }
}
