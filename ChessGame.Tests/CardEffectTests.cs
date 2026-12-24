using ChessGame.Core.Arcade;
using ChessGame.Core.Arcade.Cards;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;

namespace ChessGame.Tests
{
    // Kiểm tra từng lớp thẻ bài làm đúng việc của nó
    public class CardEffectTests
    {
        [Fact]
        public void EveryCard_HasItsOwnClass()
        {
            // Quên thêm dòng trong bảng CardEffects thì test này đỏ
            foreach (TacticalCardEffect effect in Enum.GetValues<TacticalCardEffect>())
                Assert.NotNull(CardEffects.Get(effect));
        }

        [Theory]
        [InlineData(TacticalCardEffect.InstantQueen, PieceType.Queen)]
        [InlineData(TacticalCardEffect.PromoteToRook, PieceType.Rook)]
        public void PromoteCards_ChangePawnToRightPiece(TacticalCardEffect effect, PieceType expected)
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/4P3/8/8/4K3");
            var e4 = new Position(4, 4);

            CardEffects.Get(effect).Use(board, PieceColor.White, e4, null);

            Assert.Equal(expected, board.GetPieceAt(e4)!.Type);
            Assert.Equal(PieceColor.White, board.GetPieceAt(e4)!.Color);
        }

        [Theory]
        [InlineData(TacticalCardEffect.SmiteEnemyPawn, "p")]
        [InlineData(TacticalCardEffect.SnipeMajorMinor, "rnb")]
        [InlineData(TacticalCardEffect.MeteorStrike, "prnb")]
        public void DestroyCards_OnlyTargetAllowedEnemyPieces(TacticalCardEffect effect, string allowed)
        {
            // Hàng 4 có đủ 5 loại quân Đen: p r n b q. Tốt Trắng ở a2 không được chọn.
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/prnbq3/8/P7/4K3");

            var targets = CardEffects.Get(effect).GetTargets(board, PieceColor.White);

            var expected = "prnbq".Select((ch, col) => (ch, pos: new Position(4, col)))
                                  .Where(x => allowed.Contains(x.ch))
                                  .Select(x => x.pos);
            Assert.Equal(expected, targets);
        }

        [Fact]
        public void DestroyCard_RemovesPiece_AndReportsWhatWasCaptured()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/1n6/8/8/4K3");
            var b4 = new Position(4, 1);

            var result = CardEffects.Get(TacticalCardEffect.SnipeMajorMinor).Use(board, PieceColor.White, b4, null);

            Assert.Null(board.GetPieceAt(b4));
            Assert.Equal(PieceType.Knight, result.CapturedPiece);
        }
    }
}