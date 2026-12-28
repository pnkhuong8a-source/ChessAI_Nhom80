using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Hoán Đổi Vị Trí: đổi chỗ 2 quân của mình (trừ Vua). Phải chọn 2 ô.
    public class AllySwapEffect : CardEffect
    {
        public override string? SecondStepHint => "Chọn quân đồng minh thứ 2 để đổi chỗ";

        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            return p != null && p.Color == me && p.Type != PieceType.King;
        }

        public override List<Position> GetSecondTargets(BoardState board, PieceColor me, Position first) =>
            GetTargets(board, me).Where(pos => pos != first && CanSwap(board, first, pos) && !CardBoard.LeavesOwnKingInCheck(board, me, clone => CardBoard.Swap(clone, first, pos))).ToList();

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || first == null) return Fail("Phải chọn đủ 2 quân.");
            if (!CanTarget(board, me, first) || !GetSecondTargets(board, me, first).Contains(target))
                return Fail("Hai quân đã chọn không thể hoán đổi.");
            string nameA = CardBoard.GetName(board.GetPieceAt(first)!.Type);
            string nameB = CardBoard.GetName(board.GetPieceAt(target)!.Type);
            CardBoard.Swap(board, first, target);
            return Ok($"Đổi chỗ {nameA} {CardBoard.ToSquare(first)} ↔ {nameB} {CardBoard.ToSquare(target)}");
        }

        // Bot: chọn ngẫu nhiên 1 quân, rồi đổi với quân khác loại
        public override CardExecutionResult UseByBot(BoardState board, PieceColor me)
        {
            var allies = GetTargets(board, me);
            if (allies.Count < 2) return Fail("Không đủ quân.");

            Position first = allies[Random.Shared.Next(allies.Count)];
            Position? second = GetSecondTargets(board, me, first)
                .FirstOrDefault(pos => board.GetPieceAt(pos)!.Type != board.GetPieceAt(first)!.Type);
            return Use(board, me, second, first);
        }

        // Tốt không được đứng ở hàng đầu hoặc hàng cuối, nên không đổi chỗ Tốt vào đó
        private static bool CanSwap(BoardState board, Position a, Position b)
        {
            bool pawnAtA = board.GetPieceAt(a)?.Type == PieceType.Pawn;
            bool pawnAtB = board.GetPieceAt(b)?.Type == PieceType.Pawn;

            if (pawnAtA && b.Row is 0 or 7) return false;   // Tốt ở a sẽ sang b
            if (pawnAtB && a.Row is 0 or 7) return false;   // Tốt ở b sẽ sang a
            return true;
        }
    }
}