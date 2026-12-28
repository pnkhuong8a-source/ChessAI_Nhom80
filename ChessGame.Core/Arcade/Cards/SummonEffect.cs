using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Triệu hồi 1 quân vào ô trống ở tuyến sau (Tốt, Mã/Tượng, Xe, Hậu).
    // Nếu đưa vào nhiều loại quân thì chọn ngẫu nhiên một loại.
    public class SummonEffect : CardEffect
    {
        private static readonly int[] ColOrder = { 3, 4, 2, 5, 1, 6, 0, 7 };   // ưu tiên ô giữa
        private readonly PieceType[] _types;
        private readonly int _score;

        public SummonEffect(int score, params PieceType[] types)
        {
            _score = score;
            _types = types;
        }

        public override bool NeedsTarget => false;

        public override int GetScore(BoardState board, PieceColor me) =>
            FindSquare(board, me, _types[0]) != null ? _score : 15;

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first)
        {
            PieceType type = _types[Random.Shared.Next(_types.Length)];
            Position? pos = FindSquare(board, me, type);
            if (pos == null) return Fail("Hàng xuất phát không còn ô trống để triệu hồi quân!");

            var piece = CardBoard.CreatePiece(type, me, pos);
            piece.HasMoved = true;   // coi như đã đi -> Xe này không được nhập thành
            board.SetPieceAt(pos, piece);
            return Ok($"Triệu hồi {CardBoard.GetName(type)} tại {CardBoard.ToSquare(pos)}");
        }

        // Tốt đứng ở hàng Tốt, quân khác đứng ở hàng cuối
        private static Position? FindSquare(BoardState board, PieceColor me, PieceType type)
        {
            int row = CardBoard.HomeRow(me);
            if (type == PieceType.Pawn) row += CardBoard.Forward(me);
            return CardBoard.FindFreeSquare(board, row, ColOrder);
        }
    }
}