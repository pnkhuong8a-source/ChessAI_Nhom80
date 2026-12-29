using ChessGame.Core.Arcade;
using ChessGame.Core.Arcade.Cards;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;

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

        [Fact]
        public void KnightLeap_JumpsInLShape_AndCannotTakeKing()
        {
            // Xe Trắng ở d4. Vua Đen ở e6 đúng ô chữ L nhưng không được ăn, Mã Đen ở c2 thì ăn được
            var board = PieceFactory.CreateBoardFromFen("8/8/4k3/8/3R4/8/2n5/7K");
            var card = CardEffects.Get(TacticalCardEffect.KnightLeap);
            var d4 = new Position(4, 3);
            var c2 = new Position(6, 2);

            var targets = card.GetSecondTargets(board, PieceColor.White, d4);

            Assert.Equal(7, targets.Count);   // 8 ô chữ L, trừ ô có Vua
            Assert.DoesNotContain(new Position(2, 4), targets);
            Assert.Equal(PieceType.Knight, card.Use(board, PieceColor.White, c2, d4).CapturedPiece);
            Assert.Equal(PieceType.Rook, board.GetPieceAt(c2)!.Type);
        }

        [Fact]
        public void RoyalSwitch_SwapsKingAndRook()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K3");

            CardEffects.Get(TacticalCardEffect.RoyalSwitch).Use(board, PieceColor.White, new Position(7, 0), null);

            Assert.Equal("4k3/8/8/8/8/8/8/K3R3", board.ToFenString());
        }

        [Fact]
        public void Retreat_OnlyPiecesInEnemyHalf_GoHome()
        {
            // Mã ở c5 (nửa sân đối thủ) được rút, Tượng ở f4 (nửa sân mình) thì không
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/2N5/5B2/8/8/4K3");
            var card = CardEffects.Get(TacticalCardEffect.RetreatMinorPiece);

            var target = Assert.Single(card.GetTargets(board, PieceColor.White));
            card.Use(board, PieceColor.White, target, null);

            Assert.Equal("4k3/8/8/8/5B2/8/8/1N2K3", board.ToFenString());
        }

        [Fact]
        public void AdjacentStrike_OnlyPawnNextToMyMinorPiece()
        {
            // Mã Trắng ở d4: Tốt e5 đứng cạnh, Tốt a7 và d6 đứng xa
            var board = PieceFactory.CreateBoardFromFen("4k3/p7/3p4/4p3/3N4/8/8/4K3");

            var targets = CardEffects.Get(TacticalCardEffect.AdjacentStrike).GetTargets(board, PieceColor.White);

            Assert.Equal(new Position(3, 4), Assert.Single(targets));
        }

        [Theory]
        [InlineData(TacticalCardEffect.RevivePawn, "4k3/8/8/8/8/8/3P4/4K3")]    // Tốt về hàng Tốt
        [InlineData(TacticalCardEffect.SummonQueen, "4k3/8/8/8/8/8/8/3QK3")]    // Hậu về hàng cuối
        public void SummonCards_PutPieceOnRightRow(TacticalCardEffect effect, string expected)
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K3");

            CardEffects.Get(effect).Use(board, PieceColor.White, null, null);

            Assert.Equal(expected, board.ToFenString());
        }

        [Fact]
        public void DoubleTurn_GrantsExtraTurn()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K3");
            Assert.True(CardEffects.Get(TacticalCardEffect.DoubleTurn).Use(board, PieceColor.White, null, null).GrantsExtraTurn);
        }

        // Trắng vừa dùng thẻ xong: thế cờ này tính là gì, và bên nào đang bị chiếu?
        [Theory]
        [InlineData("4k3/4p3/8/8/8/8/4P3/4K3", GameStatus.Playing, null)]
        [InlineData("R3k3/8/8/8/8/8/8/4K3", GameStatus.Playing, PieceColor.Black)]        // Đen bị chiếu nhưng vẫn là lượt Trắng
        [InlineData("4k3/8/8/8/8/8/8/r3K3", GameStatus.Check, PieceColor.White)]
        [InlineData("R5k1/5ppp/8/8/8/8/8/4K3", GameStatus.Checkmate, PieceColor.Black)]
        [InlineData("4k3/8/8/8/8/8/5PPP/r5K1", GameStatus.Checkmate, PieceColor.White)]
        [InlineData("k7/2Q5/8/8/8/8/8/4K3", GameStatus.Playing, null)]        // Đen hết nước đi nhưng vẫn là lượt Trắng
        [InlineData("4k3/8/8/8/8/2q5/8/K7", GameStatus.Check, PieceColor.White)]
        [InlineData("4k3/8/8/8/8/1q6/8/K7", GameStatus.Stalemate, null)]        // Trắng hết nước đi trong lượt của mình
        [InlineData("4k3/8/8/8/8/8/8/4KN2", GameStatus.Draw, null)]
        public void EvaluateAfterCard_ChecksBothSides(string fen, GameStatus status, PieceColor? checkedSide)
        {
            var board = PieceFactory.CreateBoardFromFen(fen);

            Assert.Equal((status, checkedSide), RuleEngine.EvaluateAfterCard(board, PieceColor.White));
        }

        // Trắng vừa đi Hậu lên c7, Đen hết nước đi: có lượt đi kép thì ván chưa hòa
        [Theory]
        [InlineData(false, GameStatus.Stalemate)]
        [InlineData(true, GameStatus.Playing)]
        public void DoubleTurn_EnemyWithoutMoves_IsNotDrawYet(bool hasExtraTurn, GameStatus expected)
        {
            var board = PieceFactory.CreateBoardFromFen("k7/8/2Q5/8/8/8/8/4K3 w");
            board.ApplyMove(BoardAnalyzer.FindMove(board, "c6c7"));

            Assert.Equal(expected, RuleEngine.EvaluateAfterMove(board, PieceColor.White, hasExtraTurn));
        }

        [Fact]
        public void OnlyTwoSquareCards_HaveSecondStepHint()
        {
            var twoSquareCards = Enum.GetValues<TacticalCardEffect>()
                .Where(effect => CardEffects.Get(effect).SecondStepHint != null);

            Assert.Equal(new[] { TacticalCardEffect.AllySwap, TacticalCardEffect.KnightLeap }, twoSquareCards.Order());
        }

        [Fact]
        public void AllySwap_WithOnlyOnePiece_HasNoFirstTarget()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K2R");
            var card = new TacticalCard { Effect = TacticalCardEffect.AllySwap };

            Assert.Empty(ArcadeCardEngine.GetInitialTargetSquares(board, PieceColor.White, card));
        }

        [Fact]
        public void AdjacentStrike_TargetsAdjacentPawnKnightOrBishop()
        {
            // Mã Trắng ở d4 đứng cạnh Tốt e5 và Mã c5; Tượng d8 ở xa không chọn được
            var board = PieceFactory.CreateBoardFromFen("3bk3/8/8/2n1p3/3N4/8/8/4K3");

            var targets = CardEffects.Get(TacticalCardEffect.AdjacentStrike).GetTargets(board, PieceColor.White);

            Assert.Equal(2, targets.Count);
            Assert.Contains(new Position(3, 2), targets);
            Assert.Contains(new Position(3, 4), targets);
        }

        [Fact]
        public void RoyalSwitch_BlocksSwapThatLeavesKingInCheck()
        {
            // Xe Đen kiểm soát cột a: đổi Vua e1 với Xe a1 sẽ khiến Vua Trắng bị chiếu
            var board = PieceFactory.CreateBoardFromFen("r3k3/8/8/8/8/8/8/R3K3");

            var targets = CardEffects.Get(TacticalCardEffect.RoyalSwitch).GetTargets(board, PieceColor.White);

            Assert.Empty(targets);
        }

        [Fact]
        public void AllySwap_BlocksSwapThatLeavesKingInCheck()
        {
            // Vua Trắng e1 đang bị Xe Đen e8 chiếu; đổi Tượng a2 với Mã h1 không chắn được đường chiếu nên bị chặn
            var board = PieceFactory.CreateBoardFromFen("4r2k/8/8/8/8/8/B7/4K2N");
            var card = CardEffects.Get(TacticalCardEffect.AllySwap);

            var secondTargets = card.GetSecondTargets(board, PieceColor.White, new Position(6, 0));

            Assert.Empty(secondTargets);
        }

        [Fact]
        public void CardEffects_ReturnDetailedCoordinateDescriptions()
        {
            Assert.Equal("e2", CardBoard.ToSquare(new Position(6, 4)));
            Assert.Equal("a8", CardBoard.ToSquare(new Position(0, 0)));

            var sprintBoard = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/4P3/4K3");
            var sprintRes = CardEffects.Get(TacticalCardEffect.PawnSprint).Use(sprintBoard, PieceColor.White, new Position(6, 4), null);
            Assert.Equal("Tốt e2→e4", sprintRes.Description);

            var destroyBoard = PieceFactory.CreateBoardFromFen("4k3/8/8/3r4/8/8/8/4K3");
            var destroyRes = CardEffects.Get(TacticalCardEffect.SnipeMajorMinor).Use(destroyBoard, PieceColor.White, new Position(3, 3), null);
            Assert.Equal("Diệt Xe d5", destroyRes.Description);

            var promoteBoard = PieceFactory.CreateBoardFromFen("4k3/8/4P3/8/8/8/8/4K3");
            var promoteRes = CardEffects.Get(TacticalCardEffect.InstantQueen).Use(promoteBoard, PieceColor.White, new Position(2, 4), null);
            Assert.Equal("Phong Hậu Tốt e6", promoteRes.Description);

            var summonBoard = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K3");
            var summonRes = CardEffects.Get(TacticalCardEffect.SummonQueen).Use(summonBoard, PieceColor.White, null, null);
            Assert.Equal("Triệu hồi Hậu tại d1", summonRes.Description);

            var royalBoard = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K3");
            var royalRes = CardEffects.Get(TacticalCardEffect.RoyalSwitch).Use(royalBoard, PieceColor.White, new Position(7, 0), null);
            Assert.Equal("Đổi chỗ Vua e1 ↔ Xe a1", royalRes.Description);
        }

        // Mọi thẻ dùng chung cách chọn mục tiêu của lớp cha CardEffect, nên chỉ cần thử 1 lần bằng thẻ giả
        [Fact]
        public void BotDefault_PicksMostValuableTarget()
        {
            // Đen có Tốt a7, Mã c6, Hậu h5 -> bot cầm Trắng phải chọn Hậu
            var board = PieceFactory.CreateBoardFromFen("8/p7/2n5/7q/8/8/8/4K3");
            var card = new FakeCardEffect();

            Assert.True(card.UseByBot(board, PieceColor.White).Success);
            Assert.Equal(new Position(3, 7), Assert.Single(card.UsedTargets));
        }

        [Fact]
        public void BotDefault_NoTarget_DoesNotUseCard()
        {
            var board = PieceFactory.CreateBoardFromFen("8/8/8/8/8/8/8/4K3");   // không có quân đối thủ nào
            var card = new FakeCardEffect();

            Assert.False(card.UseByBot(board, PieceColor.White).Success);
            Assert.Empty(card.UsedTargets);
        }
    }
}
