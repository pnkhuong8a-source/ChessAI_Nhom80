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
            if (p == null || p.Color != me || p.Type is not (PieceType.Knight or PieceType.Bishop) || !inEnemyHalf)
                return false;
            Position? home = FindHome(board, me);
            return home != null && !CardBoard.LeavesOwnKingInCheck(board, me, clone => CardBoard.Move(clone, pos, home));
        }

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || !CanTarget(board, me, target))
                return Fail("Quân đã chọn không thể tái triển khai.");
            Position? home = FindHome(board, me);
            if (home == null) return Fail("Hàng cuối không còn ô trống.");
            string name = CardBoard.GetName(board.GetPieceAt(target)!.Type);
            CardBoard.Move(board, target, home);
            return Ok($"Rút {name} {CardBoard.ToSquare(target)}→{CardBoard.ToSquare(home)}");
        }

        private static Position? FindHome(BoardState board, PieceColor me) =>
            CardBoard.FindFreeSquare(board, CardBoard.HomeRow(me), ColOrder);
    }
}