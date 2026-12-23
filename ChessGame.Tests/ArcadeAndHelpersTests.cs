using ChessGame.Core.Arcade;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Helpers;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;

namespace ChessGame.Tests
{
    public class ArcadeAndHelpersTests
    {
        private const string StandardStartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR";

        [Fact]
        public void BoardAnalyzer_ResolveCoords_ReturnsExactRowAndCol()
        {
            var pos = new Position(5, 3);
            var (r, c) = BoardAnalyzer.ResolveCoords(pos);
            Assert.Equal(5, r);
            Assert.Equal(3, c);
        }

        [Fact]
        public void BoardAnalyzer_SetBoardCurrentTurn_UpdatesTurnWithoutReflection()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            BoardAnalyzer.SetBoardCurrentTurn(board, PieceColor.Black);
            Assert.Equal(PieceColor.Black, board.CurrentTurn);

            BoardAnalyzer.SetBoardCurrentTurn(board, PieceColor.White);
            Assert.Equal(PieceColor.White, board.CurrentTurn);
        }

        [Fact]
        public void BoardAnalyzer_ClonePieceAt_PreservesHasMovedFlag()
        {
            var rook = new Rook(PieceColor.White, new Position(7, 7)) { HasMoved = true };
            var cloned = BoardAnalyzer.ClonePieceAt(rook, new Position(7, 5));

            Assert.Equal(PieceType.Rook, cloned.Type);
            Assert.Equal(PieceColor.White, cloned.Color);
            Assert.Equal(new Position(7, 5), cloned.CurrentPosition);
            Assert.True(cloned.HasMoved);
        }

        [Fact]
        public void BoardAnalyzer_CloneBoardForSimulation_PreservesTurnAndPieces()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            board.SetCurrentTurn(PieceColor.Black);
            var rook = board.GetPieceAt(new Position(7, 0));
            Assert.NotNull(rook);
            rook!.HasMoved = true;

            var copy = BoardAnalyzer.CloneBoardForSimulation(board);
            Assert.Equal(PieceColor.Black, copy.CurrentTurn);
            Assert.True(copy.GetPieceAt(new Position(7, 0))!.HasMoved);
        }

        [Theory]
        [InlineData(PieceType.Pawn, 1)]
        [InlineData(PieceType.Knight, 3)]
        [InlineData(PieceType.Bishop, 3)]
        [InlineData(PieceType.Rook, 5)]
        [InlineData(PieceType.Queen, 9)]
        [InlineData(PieceType.King, 0)]
        public void BoardAnalyzer_GetPiecePoint_MatchesStandardValues(PieceType type, int expected)
        {
            Assert.Equal(expected, BoardAnalyzer.GetPiecePoint(type));
        }

        [Fact]
        public void BoardAnalyzer_ToUci_FormatsAlgebraicMove()
        {
            var pawn = new Pawn(PieceColor.White, new Position(6, 4));
            var move = new MoveCommand(new Position(6, 4), new Position(4, 4), pawn);
            Assert.Equal("e2e4", BoardAnalyzer.ToUci(move));
        }

        [Fact]
        public void PlayerColorHelper_ResolvePlayerColor_HandlesExplicitAndRandom()
        {
            Assert.Equal(PieceColor.White, PlayerColorHelper.ResolvePlayerColor("Trắng"));
            Assert.Equal(PieceColor.Black, PlayerColorHelper.ResolvePlayerColor("Đen"));

            var randomSide = PlayerColorHelper.ResolvePlayerColor("Ngẫu nhiên");
            Assert.True(randomSide is PieceColor.White or PieceColor.Black);
        }

        [Fact]
        public void TacticalCardCatalog_Build52CardDeck_HasExactly52Cards()
        {
            var deck = TacticalCardCatalog.Build52CardDeck();
            Assert.Equal(52, deck.Count);
        }

        [Fact]
        public void TacticalCardCatalog_DrawThreeDistinctCardsForTier_ReturnsValidCards()
        {
            var deck = TacticalCardCatalog.Build52CardDeck();
            var drawn = TacticalCardCatalog.DrawThreeDistinctCardsForTier(deck, 1);

            Assert.Equal(3, drawn.Length);
            Assert.All(drawn, c => Assert.NotNull(c));
        }

        [Fact]
        public void ArcadeCardEngine_IsInstantEffect_IdentifiesDoubleTurn()
        {
            Assert.True(ArcadeCardEngine.IsInstantEffect(TacticalCardEffect.DoubleTurn));
        }

        [Fact]
        public void SummonRook_CannotBeUsedForCastling()
        {
            // Hàng 1 chỉ còn trống ô h1 -> Xe triệu hồi xuất hiện ở h1
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/RNBQKBN1");
            var card = new TacticalCard { Effect = TacticalCardEffect.SummonRook };
            ArcadeCardEngine.ExecuteInstantCard(board, PieceColor.White, card);
            Assert.Equal(PieceType.Rook, board.GetPieceAt(new Position(7, 7))?.Type);

            // Giả sử Tượng f1 và Mã g1 đã đi chỗ khác -> đường nhập thành trống
            board.SetPieceAt(new Position(7, 5), null);
            board.SetPieceAt(new Position(7, 6), null);

            // Vẫn KHÔNG được nhập thành với Xe vừa triệu hồi
            Assert.DoesNotContain(board.GetAllValidMoves(PieceColor.White), m => m.IsCastling);
        }

    }
}
