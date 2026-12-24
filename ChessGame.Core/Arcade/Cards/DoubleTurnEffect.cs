using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Lượt Đi Kép: được đi thêm 1 nước
    public class DoubleTurnEffect : CardEffect
    {
        public override bool NeedsTarget => false;
        public override int GetScore(BoardState board, PieceColor me) => 85;

        public override CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first) =>
            new() { Success = true, GrantsExtraTurn = true, Description = "Được đi thêm 1 nước liên tiếp!" };
    }
}