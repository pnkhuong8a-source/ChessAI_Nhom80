using ChessGame.Core.AI;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using Xunit;

namespace ChessGame.Tests
{
    public class AISolverTests
    {
        private readonly AISolver _solver = new AISolver();

        // Test 1: Chiếu bí hàng ngang (Back-rank Mate) bằng Xe trong 1 nước
        [Fact]
        public void Test01_FindBackRankCheckmate_InOneMove()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 6), new King(PieceColor.Black, new Position(0, 6)));
            board.SetPieceAt(new Position(1, 5), new Pawn(PieceColor.Black, new Position(1, 5)));
            board.SetPieceAt(new Position(1, 6), new Pawn(PieceColor.Black, new Position(1, 6)));
            board.SetPieceAt(new Position(1, 7), new Pawn(PieceColor.Black, new Position(1, 7)));

            board.SetPieceAt(new Position(7, 6), new King(PieceColor.White, new Position(7, 6)));
            board.SetPieceAt(new Position(2, 0), new Rook(PieceColor.White, new Position(2, 0)));

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.NotNull(bestMove);
            Assert.Equal(new Position(2, 0), bestMove!.From);
            Assert.Equal(new Position(0, 0), bestMove.To);
        }

        // Test 2: Chiếu bí bằng Hậu được Vua bảo vệ trong 1 nước
        [Fact]
        public void Test02_FindQueenCheckmate_SupportedByKing()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 0), new King(PieceColor.Black, new Position(0, 0)));
            board.SetPieceAt(new Position(2, 1), new King(PieceColor.White, new Position(2, 1)));
            board.SetPieceAt(new Position(3, 1), new Queen(PieceColor.White, new Position(3, 1)));

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.NotNull(bestMove);
            board.ApplyMove(bestMove!);
            Assert.Equal(ChessGame.Core.Enums.GameStatus.Checkmate, ChessGame.Core.Rules.RuleEngine.EvaluateGameStatus(board, PieceColor.Black));
        }
        // Test 3: Ưu tiên ăn Hậu đối phương không có quân bảo vệ
        [Fact]
        public void Test03_CaptureFreeEnemyQueen()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 7), new King(PieceColor.Black, new Position(0, 7)));
            board.SetPieceAt(new Position(7, 7), new King(PieceColor.White, new Position(7, 7)));

            board.SetPieceAt(new Position(4, 3), new Queen(PieceColor.Black, new Position(4, 3)));
            board.SetPieceAt(new Position(4, 0), new Rook(PieceColor.White, new Position(4, 0)));

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.NotNull(bestMove);
            Assert.Equal(new Position(4, 0), bestMove!.From);
            Assert.Equal(new Position(4, 3), bestMove.To);
        }

        // Test 4: Tự động chọn phong cấp thành Hậu khi Tốt chạm hàng cuối
        [Fact]
        public void Test04_PromotePawnToQueen()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 7), new King(PieceColor.Black, new Position(0, 7)));
            board.SetPieceAt(new Position(7, 7), new King(PieceColor.White, new Position(7, 7)));
            board.SetPieceAt(new Position(1, 0), new Pawn(PieceColor.White, new Position(1, 0)));

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.NotNull(bestMove);
            Assert.Equal(new Position(1, 0), bestMove!.From);
            Assert.Equal(new Position(0, 0), bestMove.To);
            Assert.Equal(PieceType.Queen, bestMove.PromotionType);
        }

        // Test 5: Giải nguy khi Vua đang bị chiếu
        [Fact]
        public void Test05_EscapeWhenKingIsInCheck()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 0), new King(PieceColor.Black, new Position(0, 0)));
            board.SetPieceAt(new Position(7, 4), new King(PieceColor.White, new Position(7, 4)));
            board.SetPieceAt(new Position(0, 4), new Rook(PieceColor.Black, new Position(0, 4))); // Đang chiếu Vua Trắng

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.NotNull(bestMove);
            Assert.Equal(new Position(7, 4), bestMove!.From);
            Assert.NotEqual(4, bestMove.To.Col); // Vua phải né khỏi cột 4
        }

        // Test 6: Cứu Hậu đang bị Tốt đối phương đe dọa
        [Fact]
        public void Test06_SaveQueenFromPawnAttack()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 0), new King(PieceColor.Black, new Position(0, 0)));
            board.SetPieceAt(new Position(7, 7), new King(PieceColor.White, new Position(7, 7)));

            board.SetPieceAt(new Position(4, 4), new Queen(PieceColor.White, new Position(4, 4)));
            board.SetPieceAt(new Position(3, 3), new Pawn(PieceColor.Black, new Position(3, 3))); // Đang dọa ăn Hậu

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.NotNull(bestMove);
            Assert.Equal(new Position(4, 4), bestMove!.From); // AI phải di chuyển Hậu đi chỗ khác
        }

        // Test 7: AI cầm quân Đen tìm nước chiếu bí quân Trắng
        [Fact]
        public void Test07_BlackAI_FindCheckmateInOne()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 0), new King(PieceColor.Black, new Position(0, 0)));
            board.SetPieceAt(new Position(7, 6), new King(PieceColor.White, new Position(7, 6)));
            board.SetPieceAt(new Position(6, 5), new Pawn(PieceColor.White, new Position(6, 5)));
            board.SetPieceAt(new Position(6, 6), new Pawn(PieceColor.White, new Position(6, 6)));
            board.SetPieceAt(new Position(6, 7), new Pawn(PieceColor.White, new Position(6, 7)));

            board.SetPieceAt(new Position(5, 0), new Rook(PieceColor.Black, new Position(5, 0)));

            var bestMove = _solver.FindBestMove(board, PieceColor.Black, depth: 2);

            Assert.NotNull(bestMove);
            Assert.Equal(new Position(5, 0), bestMove!.From);
            Assert.Equal(new Position(7, 0), bestMove.To);
        }

        // Test 8: Tránh bẫy ăn quân độc (ăn Tốt nhưng mất Hậu)
        [Fact]
        public void Test08_AvoidPoisonedPawnTrap()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 4), new King(PieceColor.Black, new Position(0, 4)));
            board.SetPieceAt(new Position(7, 4), new King(PieceColor.White, new Position(7, 4)));

            board.SetPieceAt(new Position(4, 3), new Queen(PieceColor.White, new Position(4, 3)));
            board.SetPieceAt(new Position(2, 3), new Pawn(PieceColor.Black, new Position(2, 3))); // Tốt mồi
            board.SetPieceAt(new Position(2, 0), new Rook(PieceColor.Black, new Position(2, 0))); // Xe bảo vệ Tốt

            var bestMove = _solver.FindBestMove(board, PieceColor.White, depth: 3);

            Assert.NotNull(bestMove);
            // AI không được dùng Hậu ăn vào (2,3) vì sẽ bị Xe ở (2,0) ăn lại
            Assert.False(bestMove!.From == new Position(4, 3) && bestMove.To == new Position(2, 3));
        }

        // Test 9: Trả về null khi đã hết nước đi hợp lệ (Chiếu bí hoặc Hòa pat)
        [Fact]
        public void Test09_ReturnNull_WhenNoValidMoves()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 0), new King(PieceColor.Black, new Position(0, 0)));
            board.SetPieceAt(new Position(2, 1), new Queen(PieceColor.White, new Position(2, 1)));
            board.SetPieceAt(new Position(2, 2), new King(PieceColor.White, new Position(2, 2)));

            // Đen bị hòa Stalemate (không bị chiếu nhưng không còn ô nào đi được)
            var bestMove = _solver.FindBestMove(board, PieceColor.Black, depth: 2);

            Assert.Null(bestMove);
        }

        // Test 10: Tính năng Gợi ý (Hint) trả về nước đi hợp lệ ở thế cờ trung cuộc
        [Fact]
        public void Test10_HintFeature_ReturnsValidMove_Depth3()
        {
            var board = new BoardState();
            board.SetPieceAt(new Position(0, 4), new King(PieceColor.Black, new Position(0, 4)));
            board.SetPieceAt(new Position(7, 4), new King(PieceColor.White, new Position(7, 4)));
            board.SetPieceAt(new Position(7, 1), new Knight(PieceColor.White, new Position(7, 1)));
            board.SetPieceAt(new Position(6, 4), new Pawn(PieceColor.White, new Position(6, 4)));

            var hintMove = _solver.FindBestMove(board, PieceColor.White, depth: 3);
            var allValidMoves = board.GetAllValidMoves(PieceColor.White);

            Assert.NotNull(hintMove);
            Assert.Contains(allValidMoves, m => m.From == hintMove!.From && m.To == hintMove.To);
        }

        // Test 11: Tìm kiếm của AI không được để lại thế cờ "rác" trong bảng đếm lặp
        [Fact]
        public void Test11_Search_DoesNotLeakRepetitionEntries()
        {
            var board = ChessGame.Core.Patterns.PieceFactory.CreateBoardFromFen(
                "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR");
            int before = board.TrackedPositionCount;

            _solver.FindBestMove(board, PieceColor.White, depth: 2);

            Assert.Equal(before, board.TrackedPositionCount);
        }
        // Test 12: ScoreMove phải phạt nặng nước khai cuộc để bị chiếu hết 1 nước (Qxf7#)
        [Fact]
        public void Test12_ScoreMove_PunishesMoveThatAllowsScholarsMate()
        {
            // 1.e4 e5 2.Qh5 Nc6 3.Bc4, Đen đi
            var board = ChessGame.Core.Patterns.PieceFactory.CreateBoardFromFen(
                "r1bqkbnr/pppp1ppp/2n5/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR");
            var moves = board.GetAllValidMoves(PieceColor.Black);
            var blunder = moves.First(m => m.From == new Position(0, 6) && m.To == new Position(2, 5)); // Nf6??
            var defend = moves.First(m => m.From == new Position(1, 6) && m.To == new Position(2, 6)); // g6

            int blunderScore = _solver.ScoreMove(board, blunder, PieceColor.Black, depth: 2);
            int defendScore = _solver.ScoreMove(board, defend, PieceColor.Black, depth: 2);

            Assert.True(defendScore - blunderScore > 10_000);
        }

    }
}