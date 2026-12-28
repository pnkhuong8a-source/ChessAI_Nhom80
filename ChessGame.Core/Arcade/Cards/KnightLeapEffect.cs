using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade.Cards
{
    // Bước Nhảy Kỵ Sĩ: Xe hoặc Tượng nhảy hình chữ L như Mã. Phải chọn 2 ô.
    public class KnightLeapEffect : CardEffect
    {
        public override string? SecondStepHint => "Chọn ô đích hình chữ L để dịch chuyển quân";

        public override bool CanTarget(BoardState board, PieceColor me, Position pos)
        {
            var p = board.GetPieceAt(pos);
            return p != null && p.Color == me && (p.Type is PieceType.Rook or PieceType.Bishop);
        }

        // Nhảy chữ L: lệch 1 hàng 2 cột, hoặc 2 hàng 1 cột -> tích bằng 2
        public override List<Position> GetSecondTargets(BoardState board, PieceColor me, Position first) =>
            CardBoard.AllSquares.Where(pos =>
            {
                bool isLShape = Math.Abs(pos.Row - first.Row) * Math.Abs(pos.Col - first.Col) == 2;
                var p = board.GetPieceAt(pos);
                return isLShape && (p == null || (p.Color != me && p.Type != PieceType.King)) && !CardBoard.LeavesOwnKingInCheck(board, me, clone => CardBoard.Move(clone, first, pos));
            }).ToList();

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            if (target == null || first == null) return Fail("Phải chọn quân và ô đích.");
            if (!CanTarget(board, me, first) || !GetSecondTargets(board, me, first).Contains(target))
                return Fail("Nước nhảy chữ L không hợp lệ.");
            string moverName = CardBoard.GetName(board.GetPieceAt(first)!.Type);
            PieceType? captured = board.GetPieceAt(target)?.Type;
            CardBoard.Move(board, first, target);
            string capText = captured.HasValue ? $" (ăn {CardBoard.GetName(captured.Value)})" : "";
            return Ok($"{moverName} {CardBoard.ToSquare(first)}→{CardBoard.ToSquare(target)}{capText}", captured);
        }

        // Bot: thử mọi cú nhảy, chọn cú ăn được quân đáng giá nhất
        public override CardExecutionResult UseByBot(BoardState board, PieceColor me)
        {
            Position? bestFrom = null, bestTo = null;
            int bestValue = -1;
            foreach (var from in GetTargets(board, me))
            {
                foreach (var to in GetSecondTargets(board, me, from))
                {
                    var victim = board.GetPieceAt(to);
                    int value = victim == null ? 0 : BoardAnalyzer.GetPiecePoint(victim.Type);
                    if (value > bestValue)
                    {
                        bestValue = value;
                        bestFrom = from;
                        bestTo = to;
                    }
                }
            }
            return Use(board, me, bestTo, bestFrom);
        }
    }
}