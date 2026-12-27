using ChessGame.Core.AI;
using ChessGame.Core.Arcade;
using ChessGame.Core.Arcade.Cards;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;
using ChessGame.Data;
using ChessGame.Data.Repositories;

namespace ChessGame.Tests
{
    /// <summary>
    /// Kiểm thử xác minh các lỗi và cải tiến kỹ thuật sau các đợt rà soát kiến trúc &amp; luật cờ.
    /// </summary>
    public class AuditFixTests : IDisposable
    {
        private readonly string _tempDir = Directory.CreateTempSubdirectory().FullName;

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Fact]
        public void MoveCommand_ImplementsIBoardCommand_ExecuteAndUndoRestoreBoard()
        {
            // Arrange
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/4P3/4K3");
            string initialFen = board.ToFenString();
            IBoardCommand cmd = BoardAnalyzer.FindMove(board, "e2e4");

            // Act
            cmd.Execute(board);
            string afterFen = board.ToFenString();
            cmd.Undo(board);

            // Assert
            Assert.NotEqual(initialFen, afterFen);
            Assert.Equal(initialFen, board.ToFenString());
            Assert.Equal(PieceColor.White, board.CurrentTurn);
        }

        [Fact]
        public void ThreefoldRepetition_DistinguishesCastlingRights_AndDetectsRealThreefold()
        {
            // Arrange: Vua và Xe h1 chưa từng đi (còn quyền nhập thành cánh Vua)
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K2R");

            // Lần 1 sau khi mất quyền nhập thành
            Play(board, "e1f1", "e8d8", "f1e1", "d8e8");
            Assert.False(board.IsThreefoldRepetition());

            // Lần 2 với trạng thái không còn quyền nhập thành: thế cờ gốc (còn quyền) khác thế cờ sau (mất quyền)
            Play(board, "e1f1", "e8d8", "f1e1", "d8e8");
            Assert.False(board.IsThreefoldRepetition());

            // Lần 3 với CÙNG trạng thái mất quyền nhập thành -> phải phát hiện hòa lặp 3 lần
            Play(board, "e1f1", "e8d8", "f1e1", "d8e8");
            Assert.True(board.IsThreefoldRepetition());
        }

        [Fact]
        public void CopyStateFrom_PreservesRepetitionHistoryForSimulation()
        {
            // Arrange: lặp 2 lần cùng thế cờ
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K2R");
            Play(board, "e1f1", "e8d8", "f1e1", "d8e8");
            Play(board, "e1f1", "e8d8", "f1e1", "d8e8");

            // Act: clone bàn cờ để mô phỏng AI
            var clone = BoardAnalyzer.CloneBoardForSimulation(board);

            // Assert: clone giữ đủ lịch sử lặp, nên chỉ cần lặp thêm 1 lần nữa là IsThreefoldRepetition() == true
            Assert.Equal(board.TrackedPositionCount, clone.TrackedPositionCount);
            Play(clone, "e1f1", "e8d8", "f1e1", "d8e8");
            Assert.True(clone.IsThreefoldRepetition());
        }

        [Fact]
        public async Task AISolver_ConcurrentTimedSearches_DoNotThrowOrInterfere()
        {
            // Arrange: dùng CHUNG một instance AISolver trên 2 luồng nền với 2 bàn cờ độc lập
            var solver = new AISolver();
            var board1 = PieceFactory.CreateBoardFromFen("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR");
            board1.SetCurrentTurn(PieceColor.Black);
            var board2 = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/4Q3/4K3");
            board2.SetCurrentTurn(PieceColor.White);

            // Act
            var t1 = Task.Run(() => solver.FindBestMoveTimed(board1, PieceColor.Black, timeLimitMs: 300, maxDepth: 4));
            var t2 = Task.Run(() => solver.FindBestMoveTimed(board2, PieceColor.White, timeLimitMs: 300, maxDepth: 4));
            var results = await Task.WhenAll(t1, t2);

            // Assert
            Assert.NotNull(results[0]);
            Assert.NotNull(results[1]);
        }

        [Fact]
        public void BoardAnalyzer_IsSquareDefendedByColor_MatchesRuleEngineIsSquareAttacked()
        {
            // Arrange
            var board = PieceFactory.CreateBoardFromFen("rnbqkbnr/pppp1ppp/8/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R");
            var e4 = new Position(4, 4);
            var e5 = new Position(3, 4);
            var f3 = new Position(5, 5);

            // Assert
            Assert.Equal(RuleEngine.IsSquareAttacked(board, e5, PieceColor.White),
                         BoardAnalyzer.IsSquareDefendedByColor(board, e5, PieceColor.White));
            Assert.Equal(RuleEngine.IsSquareAttacked(board, e4, PieceColor.Black),
                         BoardAnalyzer.IsSquareDefendedByColor(board, e4, PieceColor.Black));
            Assert.Equal(RuleEngine.IsSquareAttacked(board, f3, PieceColor.White),
                         BoardAnalyzer.IsSquareDefendedByColor(board, f3, PieceColor.White));
        }

        [Fact]
        public void AtomicFileWriter_AndJsonSaveStorage_LeaveNoTempFile()
        {
            // Arrange
            string savePath = Path.Combine(_tempDir, "nested", "match.json");
            var storage = new JsonSaveStorage();
            var dto = new GameSaveDto(
                new MatchConfig { Mode = GameMode.StandardLocalPvP },
                new List<string> { "e2e4", "e7e5" },
                WhiteSeconds: 300,
                BlackSeconds: 295,
                UndoUsedCount: 0,
                SavedAt: DateTime.Now);

            // Act
            storage.SaveGame(savePath, dto);
            var loaded = storage.LoadGame(savePath);

            // Assert
            Assert.True(File.Exists(savePath));
            Assert.False(File.Exists(savePath + ".tmp"));
            Assert.Equal(2, loaded.Moves.Count);
            Assert.Equal(300, loaded.WhiteSeconds);
        }

        [Fact]
        public void SaveRemembered_UsesAtomicWrite_AndDoesNotStorePassword()
        {
            // Arrange
            var repo = new JsonAccountRepository(_tempDir);
            string rememberPath = Path.Combine(_tempDir, "remember_login.json");

            // Act
            repo.SaveRemembered("student_hust", "SecretPass!1");

            // Assert
            Assert.True(File.Exists(rememberPath));
            Assert.False(File.Exists(rememberPath + ".tmp"));
            string json = File.ReadAllText(rememberPath);
            Assert.Contains("student_hust", json);
            Assert.DoesNotContain("SecretPass!1", json);
        }

        [Theory]
        [InlineData(PieceType.Queen, PieceColor.White)]
        [InlineData(PieceType.Rook, PieceColor.Black)]
        [InlineData(PieceType.Knight, PieceColor.White)]
        [InlineData(PieceType.Bishop, PieceColor.Black)]
        [InlineData(PieceType.Pawn, PieceColor.White)]
        public void CardBoard_CreatePiece_DelegatesCorrectlyToPieceFactory(PieceType type, PieceColor color)
        {
            var pos = new Position(4, 4);

            var piece = CardBoard.CreatePiece(type, color, pos);

            Assert.Equal(type, piece.Type);
            Assert.Equal(color, piece.Color);
            Assert.Equal(pos, piece.CurrentPosition);
        }

        [Fact]
        public void AISolver_WithEnPassantOpportunity_ReturnsValidMoveAndCleansState()
        {
            // Arrange: Trắng đi e5, Đen vừa đi d7-d5 tạo cơ hội bắt tốt qua đường
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/4K3");
            board.SetCurrentTurn(PieceColor.Black);
            Play(board, "d7d5");
            int trackedBefore = board.TrackedPositionCount;
            var solver = new AISolver();

            // Act
            var best = solver.FindBestMove(board, PieceColor.White, depth: 2);

            // Assert
            Assert.NotNull(best);
            Assert.Contains(board.GetAllValidMoves(PieceColor.White),
                m => m.From == best!.From && m.To == best.To && m.PromotionType == best.PromotionType);
            Assert.Equal(trackedBefore, board.TrackedPositionCount);
        }

        private static void Play(BoardState board, params string[] moves)
        {
            foreach (string move in moves)
                board.ApplyMove(BoardAnalyzer.FindMove(board, move));
        }
    }
}
