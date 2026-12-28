using ChessGame.Core.Arcade;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;

namespace ChessGame.Tests
{
    // Mỗi test ở đây khóa lại một lỗi thẻ bài đã từng xảy ra (regression test)
    public class CardBugTests
    {
        // BUG-01: Tốt nhảy 2 ô vào hàng cuối thì bị kẹt, không được phong cấp
        [Fact]
        public void PawnSprint_CannotJumpToLastRow()
        {
            // Arrange: Tốt Trắng ở a6, nhảy 2 ô là tới a8 (hàng cuối)
            var board = PieceFactory.CreateBoardFromFen("6k1/8/P7/8/8/8/8/4K3");
            var card = new TacticalCard { Effect = TacticalCardEffect.PawnSprint };

            // Act: hỏi xem thẻ được dùng lên những quân nào
            var targets = ArcadeCardEngine.GetInitialTargetSquares(board, PieceColor.White, card);

            // Assert: không quân nào được chọn
            Assert.Empty(targets);
        }

        // BUG-02: vẫn bắt được Tốt qua đường dù Tốt đó đã bị thẻ xóa
        [Fact]
        public void EnPassant_NotAllowed_WhenPawnWasRemovedByCard()
        {
            // Arrange: Đen vừa đi Tốt d7-d5, cạnh Tốt Trắng ở e5
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/4K3");
            board.SetCurrentTurn(PieceColor.Black);
            board.ApplyMove(BoardAnalyzer.FindMove(board, "d7d5"));

            // Act: Trắng dùng thẻ xóa Tốt d5 (hàng 3, cột 3)
            var card = new TacticalCard { Effect = TacticalCardEffect.SmiteEnemyPawn };
            ArcadeCardEngine.ExecuteTargetedCard(board, PieceColor.White, card, new Position(3, 3));

            // Assert: không còn nước bắt Tốt qua đường
            Assert.DoesNotContain(board.GetAllValidMoves(PieceColor.White), m => m.IsEnPassant);
        }

        // BUG-03: đổi chỗ làm Tốt đứng ở hàng cuối, bị kẹt và không được phong cấp
        [Fact]
        public void AllySwap_CannotPutPawnOnLastRow()
        {
            // Arrange: Xe Trắng ở a8 (hàng cuối), Tốt Trắng ở a2, Mã Trắng ở c3
            var board = PieceFactory.CreateBoardFromFen("R5k1/8/8/8/8/2N5/P7/4K3");
            var card = new TacticalCard { Effect = TacticalCardEffect.AllySwap };
            var pawn = new Position(6, 0);
            var rook = new Position(0, 0);
            var knight = new Position(5, 2);

            // Act: chọn Tốt trước, hỏi xem được đổi với những quân nào
            var targets = ArcadeCardEngine.GetSecondStepTargetSquares(board, PieceColor.White, card, pawn);

            // Assert: không đổi được với Xe ở hàng cuối, vẫn đổi được với Mã
            Assert.DoesNotContain(rook, targets);
            Assert.Contains(knight, targets);
        }

        // BUG-18: bot dùng thẻ làm Vua của chính bot bị chiếu, trong khi người chơi thì bị chặn
        [Fact]
        public void BotCard_IsNotUsed_WhenItExposesBotKing()
        {
            // Arrange: Tốt Trắng e4 đang chắn Xe Trắng e1 chiếu Vua Đen e8. Xóa Tốt e4 là Vua Đen bị chiếu.
            const string fen = "4k3/8/8/8/4P3/8/8/K3R3";
            var board = PieceFactory.CreateBoardFromFen(fen);
            var card = new TacticalCard { Effect = TacticalCardEffect.SmiteEnemyPawn };

            // Act: bot có lúc giữ thẻ lại một cách ngẫu nhiên, nên hỏi nhiều lần
            bool used = Enumerable.Range(0, 200).Any(_ =>
                ArcadeCardEngine.TryActivateBotHeldCard(board, PieceColor.Black, "Bot", card, 9, 19, 0, out CardExecutionResult _));

            // Assert: không dùng thẻ, bàn cờ giữ nguyên
            Assert.False(used);
            Assert.Equal(fen, board.ToFenString());
        }

        // Thẻ an toàn thì bot vẫn dùng được, và bàn cờ thật phải thay đổi theo
        [Fact]
        public void BotCard_SafeCard_ChangesRealBoard()
        {
            // Tốt Trắng a4 không chắn quân nào, xóa đi thì Vua Đen vẫn an toàn
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/P7/8/8/4K3");
            var card = new TacticalCard { Effect = TacticalCardEffect.SmiteEnemyPawn };

            bool used = Enumerable.Range(0, 200).Any(_ =>
                ArcadeCardEngine.TryActivateBotHeldCard(board, PieceColor.Black, "Bot", card, 9, 19, 0, out CardExecutionResult _));

            Assert.True(used);
            Assert.Null(board.GetPieceAt(new Position(4, 0)));
        }

        // BUG-19: Xe đã bị thẻ chuyển chỗ vẫn được nhập thành như chưa từng đi
        [Fact]
        public void Castling_NotAllowed_AfterCardMovedRooks()
        {
            // Arrange: Vua e1 và 2 Xe a1, h1 chưa đi, hai bên đều nhập thành được
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K2R");
            Assert.Equal(2, board.GetAllValidMoves(PieceColor.White).Count(m => m.IsCastling));

            // Act: dùng thẻ đổi chỗ 2 Xe
            var card = new TacticalCard { Effect = TacticalCardEffect.AllySwap };
            ArcadeCardEngine.ExecuteTargetedCard(board, PieceColor.White, card, new Position(7, 7), new Position(7, 0));

            // Assert: cả 2 Xe đều đã đi, không còn nước nhập thành
            Assert.DoesNotContain(board.GetAllValidMoves(PieceColor.White), m => m.IsCastling);
        }
    }
}