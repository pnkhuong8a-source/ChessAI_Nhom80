using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Tái Triển Khai: rút Mã/Tượng ở nửa sân đối thủ về hàng cuối của mình
    public class RetreatEffect : CardEffect
    {
        private static readonly int[] ColOrder = { 1, 2, 5, 6, 0, 3, 4, 7 };   // ưu tiên ô gốc của Mã/Tượng

        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            bool inEnemyHalf = me == PieceColor.White ? pos.Row <= 3 : pos.Row >= 4;
            return p != null && p.Color == me && (p.Type is PieceType.Knight or PieceType.Bishop)
                && inEnemyHalf && FindHome(board, me) != null;
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            Position? home = FindHome(board, me);
            if (target == null || home == null) return Fail("Hàng cuối không còn ô trống.");
            CardBoard.Move(board, target, home);
            return Ok("Rút quân về tuyến sau an toàn!");
        }

        private static Position? FindHome(BoardState board, PieceColor me) =>
            CardBoard.FindFreeSquare(board, CardBoard.HomeRow(me), ColOrder);
    }
}