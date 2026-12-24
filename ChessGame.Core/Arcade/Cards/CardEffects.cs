using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade.Cards
{
    // Bảng tra: loại thẻ -> lớp xử lý. Thêm thẻ mới = thêm 1 lớp + 1 dòng ở đây.
    public static class CardEffects
    {
        private static readonly Dictionary<TacticalCardEffect, CardEffect> All = new()
        {
            [TacticalCardEffect.RevivePawn] = new SummonEffect(70, PieceType.Pawn),
            [TacticalCardEffect.ReviveMinorPiece] = new SummonEffect(72, PieceType.Knight, PieceType.Bishop),
            [TacticalCardEffect.SummonRook] = new SummonEffect(80, PieceType.Rook),
            [TacticalCardEffect.SummonQueen] = new SummonEffect(95, PieceType.Queen),

            [TacticalCardEffect.PromoteToRook] = new PromotePawnEffect(82, PieceType.Rook),
            [TacticalCardEffect.InstantQueen] = new PromotePawnEffect(100, PieceType.Queen),

            [TacticalCardEffect.SmiteEnemyPawn] = new DestroyEffect(75, PieceType.Pawn),
            [TacticalCardEffect.SnipeMajorMinor] = new DestroyEffect(88, PieceType.Rook, PieceType.Bishop, PieceType.Knight),
            [TacticalCardEffect.MeteorStrike] = new DestroyEffect(90, PieceType.Rook, PieceType.Bishop, PieceType.Knight, PieceType.Pawn),
            [TacticalCardEffect.AdjacentStrike] = new AdjacentStrikeEffect(),

            [TacticalCardEffect.PawnSprint] = new PawnSprintEffect(),
            [TacticalCardEffect.RetreatMinorPiece] = new RetreatEffect(),
            [TacticalCardEffect.RoyalSwitch] = new RoyalSwitchEffect(),
            [TacticalCardEffect.AllySwap] = new AllySwapEffect(),
            [TacticalCardEffect.KnightLeap] = new KnightLeapEffect(),
            [TacticalCardEffect.DoubleTurn] = new DoubleTurnEffect(),
        };

        public static CardEffect Get(TacticalCardEffect effect) => All[effect];
    }
}