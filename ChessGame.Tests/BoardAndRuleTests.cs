using ChessGame.Core.Arcade;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;
using ChessGame.Data;

namespace ChessGame.Tests
{
    public class BoardAndRuleTests
    {
        private const string StandardStartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR";

        [Fact]
        public void Test01_PieceFactory_CreateBoardFromStandardFen_Has32Pieces()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            Assert.Equal(16, board.GetAllPieces(PieceColor.White).Count);
            Assert.Equal(16, board.GetAllPieces(PieceColor.Black).Count);
        }

        [Fact]
        public void Test02_Pawn_InitialMove_CanMoveOneOrTwoSteps()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            var whitePawn = board.GetPieceAt(new Position(6, 4))!;
            var moves = whitePawn.GetPseudoLegalMoves(board);

            Assert.Equal(2, moves.Count);
            Assert.Contains(new Position(5, 4), moves);
            Assert.Contains(new Position(4, 4), moves);
        }

        [Fact]
        public void Test03_Knight_CanJumpOverPieces()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            var whiteKnight = board.GetPieceAt(new Position(7, 1))!;
            var moves = whiteKnight.GetPseudoLegalMoves(board);

            Assert.Equal(2, moves.Count);
            Assert.Contains(new Position(5, 0), moves);
            Assert.Contains(new Position(5, 2), moves);
        }

        [Fact]
        public void Test04_Rook_BlockedByFriendlyPieces_HasZeroMovesAtStart()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            var whiteRook = board.GetPieceAt(new Position(7, 0))!;
            Assert.Empty(whiteRook.GetPseudoLegalMoves(board));
        }

        [Fact]
        public void Test05_RuleEngine_DetectCheck_WhenKingAttackedByRook()
        {
            var board = PieceFactory.CreateBoardFromFen("4r3/8/8/8/8/8/8/4K3");
            Assert.True(RuleEngine.IsKingInCheck(board, PieceColor.White));
        }

        [Fact]
        public void Test06_RuleEngine_FilterMovesThatLeaveKingInCheck()
        {
            var board = PieceFactory.CreateBoardFromFen("4r3/8/8/8/8/8/4R3/4K3");
            var validMoves = board.GetAllValidMoves(PieceColor.White);

            var rookMoves = validMoves.Where(m => m.MovedPiece.Type == PieceType.Rook).ToList();
            Assert.All(rookMoves, m => Assert.Equal(4, m.To.Col));
        }

        [Fact]
        public void Test07_RuleEngine_DetectCheckmate_BackRankMate()
        {
            var board = PieceFactory.CreateBoardFromFen("R5k1/5ppp/8/8/8/8/8/4K3");
            var status = RuleEngine.EvaluateGameStatus(board, PieceColor.Black);
            Assert.Equal(GameStatus.Checkmate, status);
        }

        [Fact]
        public void Test08_ApplyThenUndoMove_RestoresExactBoardState()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            var move = BoardAnalyzer.FindMove(board, "e2e4");

            board.ApplyMove(move);
            Assert.Equal("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR", board.ToFenString());

            board.UndoMove(move);
            Assert.Equal(StandardStartFen, board.ToFenString());
            Assert.Equal(PieceColor.White, board.CurrentTurn);
        }

        [Fact]
        public void Test10_JsonSaveStorage_SaveLoadAndCorruptedException()
        {
            var storage = new JsonSaveStorage();
            string tempFile = Path.Combine(Path.GetTempPath(), $"test_save_{Guid.NewGuid()}.json");

            // Lưu một ván có 2 nước đi
            var config = new MatchConfig { Mode = GameMode.StandardLocalPvP, WhitePlayerName = "An" };
            var dto = new GameSaveDto(config, new List<string> { "e2e4", "e7e5" }, 300, 280, 1, DateTime.Now);
            storage.SaveGame(tempFile, dto);

            // Mở lại: thông tin phải còn đủ
            var loaded = storage.LoadGame(tempFile);
            Assert.Equal("An", loaded.Config.WhitePlayerName);
            Assert.Equal(280, loaded.BlackSeconds);

            // Đi lại các nước đã lưu thì ra đúng thế cờ và đúng lượt
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            foreach (string text in loaded.Moves)
                board.ApplyMove(BoardAnalyzer.FindMove(board, text));
            Assert.Equal("rnbqkbnr/pppp1ppp/8/4p3/4P3/8/PPPP1PPP/RNBQKBNR", board.ToFenString());
            Assert.Equal(PieceColor.White, board.CurrentTurn);

            // Nước đi sai luật trong file thì phải báo file hỏng
            Assert.Throws<SaveCorruptedException>(() => BoardAnalyzer.FindMove(board, "a1a8"));

            File.WriteAllText(tempFile, "{ invalid_json ");
            Assert.Throws<SaveCorruptedException>(() => storage.LoadGame(tempFile));

            File.Delete(tempFile);
        }

        [Fact]
        public void Test11_Castling_Kingside_MovesBothKingAndRook()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K2R");
            var validMoves = board.GetAllValidMoves(PieceColor.White);
            var castlingMove = validMoves.FirstOrDefault(m => m.IsCastling && m.To.Col == 6);

            Assert.NotNull(castlingMove);
            board.ApplyMove(castlingMove!);
            Assert.Equal(PieceType.King, board.GetPieceAt(new Position(7, 6))?.Type);
            Assert.Equal(PieceType.Rook, board.GetPieceAt(new Position(7, 5))?.Type);
        }

        [Fact]
        public void Test12_EnPassant_CapturesPawnBehindTargetSquare()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/4K3");
            var blackPawn = board.GetPieceAt(new Position(1, 3))!;
            board.ApplyMove(new MoveCommand(new Position(1, 3), new Position(3, 3), blackPawn));

            var whiteMoves = board.GetAllValidMoves(PieceColor.White);
            var epMove = whiteMoves.FirstOrDefault(m => m.IsEnPassant);

            Assert.NotNull(epMove);
            board.ApplyMove(epMove!);
            Assert.Null(board.GetPieceAt(new Position(3, 3)));
            Assert.Equal(PieceType.Pawn, board.GetPieceAt(new Position(2, 3))?.Type);
        }

        [Fact]
        public void Test14_RuleEngine_DetectStalemate_WhenKingHasNoLegalMovesAndNotInCheck()
        {
            var board = PieceFactory.CreateBoardFromFen("7k/8/5KQ1/8/8/8/8/8");
            Assert.False(RuleEngine.IsKingInCheck(board, PieceColor.Black));
            Assert.Equal(GameStatus.Stalemate, RuleEngine.EvaluateGameStatus(board, PieceColor.Black));
        }

        [Fact]
        public void Test25_Castling_NotAllowed_WhenKingNotOnEFile()
        {
            // Vua Trắng ở d1, Xe ở h1: không được nhập thành
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/3K3R");
            var validMoves = board.GetAllValidMoves(PieceColor.White);
            Assert.DoesNotContain(validMoves, m => m.IsCastling);
        }

        [Fact]
        public void Test26_ValidMoves_NeverCaptureEnemyKing()
        {
            // Vua Trắng e1 đang bị Xe Đen e8 chiếu, nhưng vẫn đến lượt Đen (thẻ Lượt Đi Kép)
            var board = PieceFactory.CreateBoardFromFen("4r1k1/5ppp/8/8/8/8/PPP2PPP/4K2R");
            var blackMoves = board.GetAllValidMoves(PieceColor.Black);
            Assert.DoesNotContain(blackMoves, m => board.GetPieceAt(m.To)?.Type == PieceType.King);
        }

        [Fact]
        public void Test27_EnPassant_CannotCaptureOwnPawn_AfterExtraTurn()
        {
            // Trắng đi e2-e4, rồi được đi tiếp (giống thẻ Lượt Đi Kép)
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/3P4/8/4P3/4K3");
            var e2e4 = board.GetAllValidMoves(PieceColor.White)
                .First(m => m.From == new Position(6, 4) && m.To == new Position(4, 4));
            board.ApplyMove(e2e4);
            board.SetCurrentTurn(PieceColor.White);

            // Tốt d4 KHÔNG được "bắt qua đường" Tốt e4 của chính mình
            var whiteMoves = board.GetAllValidMoves(PieceColor.White);
            Assert.DoesNotContain(whiteMoves, m => m.IsEnPassant);
        }


        [Fact]
        public void Test28_CloneBoard_KeepsTurnAndEnPassant_AndDoesNotTouchOriginal()
        {
            // Đen đi d7-d5 cạnh Tốt e5 của Trắng -> Trắng được bắt tốt qua đường
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/4K3");
            board.SetCurrentTurn(PieceColor.Black);
            var d7d5 = board.GetAllValidMoves(PieceColor.Black)
                .First(m => m.From == new Position(1, 3) && m.To == new Position(3, 3));
            board.ApplyMove(d7d5);

            // Bản sao giữ đúng lượt đi và vẫn thấy nước bắt tốt qua đường
            var copy = BoardAnalyzer.CloneBoardForSimulation(board);
            Assert.Equal(PieceColor.White, copy.CurrentTurn);
            var ep = copy.GetAllValidMoves(PieceColor.White).FirstOrDefault(m => m.IsEnPassant);
            Assert.NotNull(ep);

            // Đi thử trên bản sao không làm thay đổi bàn cờ gốc
            string before = board.ToFenString();
            copy.ApplyMove(ep!);
            Assert.Equal(before, board.ToFenString());
        }

        // Hàm phụ: đi lần lượt các nước theo kiểu "g1f3"
        private static void PlayUci(BoardState board, params string[] moves)
        {
            foreach (var uci in moves)
            {
                var move = board.GetAllValidMoves(board.CurrentTurn).First(m => BoardAnalyzer.ToUci(m) == uci);
                board.ApplyMove(move);
            }
        }

        [Fact]
        public void Test29_Threefold_CountsStartingPosition()
        {
            var board = PieceFactory.CreateBoardFromFen(StandardStartFen);
            // Mã ra rồi về 2 lần -> thế cờ xuất phát xuất hiện lần thứ 3
            PlayUci(board, "g1f3", "g8f6", "f3g1", "f6g8", "g1f3", "g8f6", "f3g1", "f6g8");
            Assert.True(board.IsThreefoldRepetition());
        }

        [Fact]
        public void Test30_Threefold_SamePiecesButDifferentSideToMove_IsNotRepetition()
        {
            // Xe Trắng đi qua lại 2 ô, Vua Đen đi vòng 3 ô -> cùng vị trí quân nhưng khác lượt đi
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K3");
            PlayUci(board, "a1a2", "e8d8", "a2a1", "d8d7", "a1a2", "d7e8", "a2a1", "e8d8", "a1a2", "d8d7", "a2a1", "d7e8", "a1a2");
            Assert.False(board.IsThreefoldRepetition());
        }

        [Fact]
        public void Test31_KingBishop_vs_KingBishop_SameSquareColor_IsDraw()
        {
            // Tượng Trắng c1 và Tượng Đen c5 cùng màu ô -> hòa
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/2b5/8/8/8/2B1K3");
            Assert.True(RuleEngine.HasInsufficientMaterial(board));
            Assert.Equal(GameStatus.Draw, RuleEngine.EvaluateGameStatus(board, PieceColor.White));
        }

        [Fact]
        public void Test32_KingBishop_vs_KingBishop_DifferentSquareColor_IsNotDraw()
        {
            // Tượng Trắng c1 và Tượng Đen c4 khác màu ô -> vẫn chơi tiếp
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/2b5/8/8/2B1K3");
            Assert.False(RuleEngine.HasInsufficientMaterial(board));
        }

        [Fact]
        public void Test33_BlunderWarning_QueenNextToKing_IsWarned()
        {
            // Hậu Trắng đi d1-d7, đứng cạnh Vua Đen e8 mà không ai bảo vệ -> Vua Đen ăn được
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/3QK3");
            var move = BoardAnalyzer.FindMove(board, "d1d7");
            Assert.True(BoardAnalyzer.ShouldWarnBlunderMove(board, move, PieceColor.White));
        }

        // BUG-17: nước chiếu hết, hoặc ô chỉ có quân đang bị ghim bảo vệ, vẫn bị cảnh báo "nước đi ẩu"
        [Theory]
        [InlineData("r1bqkb1r/pppp1ppp/2n2n2/4p2Q/2B1P3/8/PPPP1PPP/RNB1K1NR", "h5f7")]   // Hậu ăn f7 chiếu hết
        [InlineData("4k3/4n3/8/8/5Q2/8/8/4RK2", "f4f5")]   // Mã e7 bị Xe e1 ghim nên không ăn được f5
        public void BlunderWarning_PieceCannotBeCaptured_IsNotWarned(string fen, string moveText)
        {
            var board = PieceFactory.CreateBoardFromFen(fen);
            var move = BoardAnalyzer.FindMove(board, moveText);
            Assert.False(BoardAnalyzer.ShouldWarnBlunderMove(board, move, PieceColor.White));
        }
    }
}