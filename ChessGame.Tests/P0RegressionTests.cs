using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using ChessGame.Core.AI;
using ChessGame.Core.Arcade;
using ChessGame.Core.Arcade.Cards;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;
using ChessGame.Core.Services;

namespace ChessGame.Tests
{
    /// <summary>
    /// Regression & unit tests khóa toàn bộ các lỗi P0/P1 đã phát hiện trong đợt kiểm toán:
    /// Null-Move Pruning, Check Extension cap, Save/Load validation, CardEffect.Use() guards,
    /// RoyalSwitch HasMoved, AdjacentStrike GetScore, TacticalCardCatalog tier validation,
    /// FEN strict validation, IAISolver DIP và CancellationToken.
    /// </summary>
    public class P0RegressionTests
    {
        // ==================== 1. NULL-MOVE PRUNING & CHECK EXTENSION ====================

        [Fact]
        public void BoardState_ApplyAndUndoNullMove_TogglesTurnAndClearsEnPassant()
        {
            // Arrange: Trắng e5, Đen vừa đi d7-d5 tạo cơ hội En Passant
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/4K2R w");
            board.SetCurrentTurn(PieceColor.Black);
            board.ApplyMove(BoardAnalyzer.FindMove(board, "d7d5"));
            var originalLastMove = board.LastMove;
            Assert.NotNull(originalLastMove);
            Assert.Equal(PieceColor.White, board.CurrentTurn);

            // Act: Null move
            bool prevCleared = board.ApplyNullMove();

            // Assert khi đang trong null move: đảo lượt và tắt En Passant (LastMove == null)
            Assert.Equal(PieceColor.Black, board.CurrentTurn);
            Assert.Null(board.LastMove);

            // Undo null move
            board.UndoNullMove(prevCleared);

            // Assert sau khi undo: khôi phục hoàn toàn lượt đi và LastMove
            Assert.Equal(PieceColor.White, board.CurrentTurn);
            Assert.Same(originalLastMove, board.LastMove);
        }

        [Fact]
        public void BoardState_RealMoveAfterNullMove_RestoresEnPassantFlagOnUndo()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/4K2R w");
            board.SetCurrentTurn(PieceColor.Black);
            board.ApplyMove(BoardAnalyzer.FindMove(board, "d7d5"));

            bool prevCleared = board.ApplyNullMove();
            var blackReply = BoardAnalyzer.FindMove(board, "e8d8");
            blackReply.Execute(board, trackRepetition: false);
            Assert.Same(blackReply, board.LastMove);

            blackReply.Undo(board, trackRepetition: false);
            Assert.Null(board.LastMove); // quay lại trạng thái đang ở trong null move

            board.UndoNullMove(prevCleared);
            Assert.NotNull(board.LastMove); // quay lại trạng thái trước null move
            Assert.Equal(PieceColor.White, board.CurrentTurn);
        }

        [Fact]
        public void AISolver_DeepCheckChain_CompletesWithoutStackOverflow()
        {
            // Arrange: thế cờ có nhiều nước chiếu qua lại giữa Hậu và Vua
            var board = PieceFactory.CreateBoardFromFen("4k3/4q3/8/8/8/8/4Q3/4K3 w");
            IAISolver solver = new AISolver();

            // Act: tìm kiếm ở depth 4 — nếu không có trần Check Extension có thể phình sâu vô hạn
            var best = solver.FindBestMove(board, PieceColor.White, depth: 4);

            // Assert
            Assert.NotNull(best);
            Assert.Equal(PieceColor.White, board.CurrentTurn);
        }

        [Fact]
        public void AISolver_FindBestMoveTimed_RespectsCancellationToken()
        {
            var board = PieceFactory.CreateBoardFromFen("rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b");
            IAISolver solver = new AISolver();
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            var move = solver.FindBestMoveTimed(board, PieceColor.Black, timeLimitMs: 5000, maxDepth: 10, cts.Token);

            // Dù bị hủy ngay vẫn không ném lỗi và không làm hỏng bàn cờ gốc
            Assert.Equal(PieceColor.Black, board.CurrentTurn);
            Assert.True(move == null || board.GetAllValidMoves(PieceColor.Black)
                .Any(m => m.From == move.From && m.To == move.To && m.PromotionType == move.PromotionType));
        }

        [Fact]
        public void AISolver_WithNullMoveAndEnPassant_PreservesRepetitionCountAndTurn()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/3p4/8/4P3/8/8/8/R3K2R w");
            board.SetCurrentTurn(PieceColor.Black);
            board.ApplyMove(BoardAnalyzer.FindMove(board, "d7d5"));
            int trackedBefore = board.TrackedPositionCount;
            var lastBefore = board.LastMove;

            IAISolver solver = new AISolver();
            var best = solver.FindBestMove(board, PieceColor.White, depth: 3);

            Assert.NotNull(best);
            Assert.Equal(PieceColor.White, board.CurrentTurn);
            Assert.Equal(trackedBefore, board.TrackedPositionCount);
            Assert.Same(lastBefore, board.LastMove);
        }

        // ==================== 2. DIP: IAISolver WITH FAKE ====================

        private sealed class FakeAISolver : IAISolver
        {
            public MoveCommand? FindBestMove(BoardState board, PieceColor aiColor, int depth = 3, CancellationToken cancellationToken = default) =>
                board.GetAllValidMoves(aiColor).FirstOrDefault();

            public MoveCommand? FindBestMoveTimed(BoardState board, PieceColor aiColor, int timeLimitMs = 2000, int maxDepth = 6, CancellationToken cancellationToken = default) =>
                board.GetAllValidMoves(aiColor).FirstOrDefault();

            public int ScoreMove(BoardState board, MoveCommand move, PieceColor aiColor, int depth = 2, CancellationToken cancellationToken = default) => 0;
        }

        [Fact]
        public void BotMoveSelector_AcceptsIAISolverInterface_WorksWithFake()
        {
            var board = PieceFactory.CreateBoardFromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w");
            IAISolver fake = new FakeAISolver();

            var move = BotMoveSelector.SelectBotMove(
                board, fake, PieceColor.White, skillTier: 1, BotPlaystylePersona.ClassicBalanced,
                GameStatus.Playing, totalSnapshotsCount: 0, botOwnMovesCount: 0);

            Assert.NotNull(move);
        }

        // Giả vờ AI bị hỏng: không tìm được nước nào
        private sealed class BrokenAISolver : IAISolver
        {
            public MoveCommand? FindBestMove(BoardState board, PieceColor aiColor, int depth = 3, CancellationToken cancellationToken = default) => null;

            public MoveCommand? FindBestMoveTimed(BoardState board, PieceColor aiColor, int timeLimitMs = 2000, int maxDepth = 6, CancellationToken cancellationToken = default) => null;

            public int ScoreMove(BoardState board, MoveCommand move, PieceColor aiColor, int depth = 2, CancellationToken cancellationToken = default) => 0;
        }

        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        public void BotMoveSelector_SolverFindsNothing_StillPlaysLegalMove(int skillTier)
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/4P3/4K3 w");

            var move = BotMoveSelector.SelectBotMove(
                board, new BrokenAISolver(), PieceColor.White, skillTier, BotPlaystylePersona.ClassicBalanced,
                GameStatus.Playing, totalSnapshotsCount: 10, botOwnMovesCount: 5);

            Assert.Contains(board.GetAllValidMoves(PieceColor.White), m => m.From == move!.From && m.To == move.To);
        }

        // ==================== 3. SAVE/LOAD VALIDATION & REPLAY EVENT ====================

        [Fact]
        public void GameSaveValidator_ValidStandardSave_Passes()
        {
            var save = new GameSaveDto(
                new MatchConfig { Mode = GameMode.StandardLocalPvP },
                new List<string> { "e2e4", "e7e5", "g1f3" },
                WhiteSeconds: 300, BlackSeconds: 300, UndoUsedCount: 0, SavedAt: DateTime.Now);

            var ex = Record.Exception(() => GameSaveValidator.Validate(save));
            Assert.Null(ex);
        }

        [Fact]
        public void GameSaveValidator_IllegalMove_ThrowsSaveCorruptedException()
        {
            var save = new GameSaveDto(
                new MatchConfig { Mode = GameMode.StandardLocalPvP },
                new List<string> { "e2e5" }, // Tốt không thể đi 3 ô
                WhiteSeconds: 300, BlackSeconds: 300, UndoUsedCount: 0, SavedAt: DateTime.Now);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(save));
        }

        [Fact]
        public void GameSaveValidator_ArcadeMissingArcadeDto_ThrowsSaveCorruptedException()
        {
            var save = new GameSaveDto(
                new MatchConfig { Mode = GameMode.ArcadeQuickBot },
                new List<string> { "e2e4" },
                WhiteSeconds: 300, BlackSeconds: 300, UndoUsedCount: 0, SavedAt: DateTime.Now, Arcade: null);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(save));
        }

        [Theory]
        [InlineData("card:khong-co-dau-phan-cach")]
        [InlineData("card:|mo ta nhung khong co ban co")]
        [InlineData("turn:Green")]
        [InlineData("turn:")]
        [InlineData("")]
        public void GameSaveValidator_MalformedEvent_ThrowsSaveCorruptedException(string badEvent)
        {
            var arcade = new ArcadeSaveDto(new List<TacticalCard>(), null, null, false, false, 0, 0,
                new List<PieceType>(), new List<PieceType>());
            var save = new GameSaveDto(
                new MatchConfig { Mode = GameMode.ArcadeLocalRoom },
                new List<string> { badEvent },
                WhiteSeconds: 300, BlackSeconds: 300, UndoUsedCount: 0, SavedAt: DateTime.Now, Arcade: arcade);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(save));
        }

        [Fact]
        public void GameSaveValidator_EmptyCardInDeck_ThrowsSaveCorruptedException()
        {
            var arcade = new ArcadeSaveDto(new List<TacticalCard> { null! }, null, null, false, false, 0, 0,
                new List<PieceType>(), new List<PieceType>());
            var save = new GameSaveDto(new MatchConfig { Mode = GameMode.ArcadeLocalRoom }, new List<string>(),
                WhiteSeconds: 300, BlackSeconds: 300, UndoUsedCount: 0, SavedAt: DateTime.Now, Arcade: arcade);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(save));
        }

        [Fact]
        public void GameSaveValidator_CardEventInStandardMode_ThrowsSaveCorruptedException()
        {
            var save = new GameSaveDto(
                new MatchConfig { Mode = GameMode.StandardLocalPvP },
                new List<string> { "card:4k3/8/8/8/8/8/8/4K3 " + new string('0', 64) + "|test" },
                WhiteSeconds: 300, BlackSeconds: 300, UndoUsedCount: 0, SavedAt: DateTime.Now);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(save));
        }

        [Theory]
        [InlineData(-1, 100, 0)]
        [InlineData(100, -1, 0)]
        [InlineData(100, 100, -1)]
        public void GameSaveValidator_NegativeNumbers_ThrowsSaveCorruptedException(int ws, int bs, int undos)
        {
            var save = new GameSaveDto(
                new MatchConfig { Mode = GameMode.StandardLocalPvP },
                new List<string>(), ws, bs, undos, DateTime.Now);

            Assert.Throws<SaveCorruptedException>(() => GameSaveValidator.Validate(save));
        }

        // ==================== 4. CARD EFFECT USE() GUARDS & EDGE CASES ====================

        [Fact]
        public void DestroyEffect_DirectUseOnKing_FailsAndPreservesKing()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K3 w");
            var effect = new DestroyEffect(90, PieceType.Pawn, PieceType.Rook, PieceType.Queen);

            var result = effect.Use(board, PieceColor.White, new Position(0, 4), null);

            Assert.False(result.Success);
            Assert.Equal(PieceType.King, board.GetPieceAt(new Position(0, 4))?.Type);
        }

        [Fact]
        public void PawnSprintEffect_DirectUseOnRow6_Fails()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/P7/8/8/8/8/4K3 w");
            var a6 = new Position(2, 0);

            var result = CardEffects.Get(TacticalCardEffect.PawnSprint).Use(board, PieceColor.White, a6, null);

            Assert.False(result.Success);
            Assert.Equal(PieceType.Pawn, board.GetPieceAt(a6)?.Type);
        }

        [Fact]
        public void PromotePawnEffect_DirectUseOnRook_Fails_AndValidPromotionSetsHasMoved()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/4P3/8/8/R3K3 w");
            var effect = CardEffects.Get(TacticalCardEffect.InstantQueen);

            Assert.False(effect.Use(board, PieceColor.White, new Position(7, 0), null).Success);
            Assert.Equal(PieceType.Rook, board.GetPieceAt(new Position(7, 0))?.Type);

            var ok = effect.Use(board, PieceColor.White, new Position(4, 4), null);
            Assert.True(ok.Success);
            Assert.True(board.GetPieceAt(new Position(4, 4))!.HasMoved);
        }

        [Fact]
        public void RoyalSwitchEffect_SetsHasMovedTrueOnBothKingAndRook()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K3 w");
            var rookPos = new Position(7, 0);
            var kingPos = new Position(7, 4);

            var result = CardEffects.Get(TacticalCardEffect.RoyalSwitch).Use(board, PieceColor.White, rookPos, null);

            Assert.True(result.Success);
            Assert.True(board.GetPieceAt(rookPos)!.HasMoved); // Vua mới chuyển sang
            Assert.True(board.GetPieceAt(kingPos)!.HasMoved); // Xe mới chuyển sang
        }

        [Fact]
        public void AdjacentStrikeEffect_GetScore_ReflectsAvailableTargets()
        {
            var emptyTargets = PieceFactory.CreateBoardFromFen("4k3/p7/8/8/8/8/8/4KN2 w");
            var hasTarget = PieceFactory.CreateBoardFromFen("4k3/8/8/4p3/3N4/8/8/4K3 w");
            var effect = new AdjacentStrikeEffect();

            Assert.Equal(10, effect.GetScore(emptyTargets, PieceColor.White));
            Assert.Equal(78, effect.GetScore(hasTarget, PieceColor.White));
        }

        [Fact]
        public void AllySwapEffect_DirectUsePuttingPawnOnLastRow_Fails()
        {
            var board = PieceFactory.CreateBoardFromFen("R3k3/8/8/8/8/8/P7/4K3 w");
            var result = CardEffects.Get(TacticalCardEffect.AllySwap)
                .Use(board, PieceColor.White, new Position(0, 0), new Position(6, 0));

            Assert.False(result.Success);
            Assert.Equal(PieceType.Rook, board.GetPieceAt(new Position(0, 0))?.Type);
            Assert.Equal(PieceType.Pawn, board.GetPieceAt(new Position(6, 0))?.Type);
        }

        [Fact]
        public void KnightLeapEffect_DirectUseCapturingKing_Fails()
        {
            var board = PieceFactory.CreateBoardFromFen("8/8/4k3/8/3R4/8/8/4K3 w");
            var result = CardEffects.Get(TacticalCardEffect.KnightLeap)
                .Use(board, PieceColor.White, new Position(2, 4), new Position(4, 3));

            Assert.False(result.Success);
            Assert.Equal(PieceType.King, board.GetPieceAt(new Position(2, 4))?.Type);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void TacticalCardCatalog_UseCards_InvalidTier_Throws(int badTier)
        {
            var cards = TacticalCardCatalog.CardTemplates.ToList();
            cards.Add(new TacticalCard { Tier = badTier, Name = "Invalid", Effect = TacticalCardEffect.RevivePawn });

            Assert.Throws<GameDataException>(() => TacticalCardCatalog.UseCards(cards));
        }

        // ==================== 5. STRICT FEN VALIDATION ====================

        [Theory]
        [InlineData("")]
        [InlineData("4k3/80/8/8/8/8/8/4K3")]
        [InlineData("4k3/8/8/8/8/8/8/4K3 x")]
        [InlineData("4k3/8/8/8/8/8/8/4K3 w Z")]
        [InlineData("4k3/8/8/8/8/8/8/4K3 w - e4")]
        public void PieceFactory_CreateBoardFromFen_InvalidFen_Throws(string fen)
        {
            Assert.Throws<SaveCorruptedException>(() => PieceFactory.CreateBoardFromFen(fen));
        }

        // ==================== 6. SHARED DRAW RULE ====================

        [Fact]
        public void RuleEngine_IsDrawRule_DetectsInsufficientMaterial()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/4K3 w");
            Assert.True(RuleEngine.IsDrawRule(board));
            Assert.Equal(GameStatus.Draw, RuleEngine.EvaluateGameStatus(board, PieceColor.White));
        }

        // ==================== 7. FEN CASTLING RIGHTS (BUG-25) ====================

        [Fact]
        public void PieceFactory_CreateBoardFromFen_RespectsNoCastlingRights()
        {
            // Arrange & Act: FEN ghi rõ "-" (cả 2 bên mất quyền nhập thành)
            var board = PieceFactory.CreateBoardFromFen("r3k2r/8/8/8/8/8/8/R3K2R w - - 0 1");

            // Assert: cả Trắng lẫn Đen đều không còn nước nhập thành
            Assert.DoesNotContain(board.GetAllValidMoves(PieceColor.White), m => m.IsCastling);
            Assert.DoesNotContain(board.GetAllValidMoves(PieceColor.Black), m => m.IsCastling);
        }

        [Fact]
        public void PieceFactory_CreateBoardFromFen_RespectsPartialCastlingRights()
        {
            // Arrange & Act: Trắng chỉ được nhập thành cánh Vua ('K'), Đen chỉ được cánh Hậu ('q')
            var board = PieceFactory.CreateBoardFromFen("r3k2r/8/8/8/8/8/8/R3K2R w Kq - 0 1");
            var whiteCastles = board.GetAllValidMoves(PieceColor.White).Where(m => m.IsCastling).ToList();
            var blackCastles = board.GetAllValidMoves(PieceColor.Black).Where(m => m.IsCastling).ToList();

            // Assert
            Assert.Single(whiteCastles);
            Assert.Equal(6, whiteCastles[0].To.Col); // g1 (cánh Vua)
            Assert.Single(blackCastles);
            Assert.Equal(2, blackCastles[0].To.Col); // c8 (cánh Hậu)
        }

        [Fact]
        public void PieceFactory_CreateBoardFromFen_AllowsBothCastlesWhenKQkq()
        {
            var board = PieceFactory.CreateBoardFromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");

            Assert.Equal(2, board.GetAllValidMoves(PieceColor.White).Count(m => m.IsCastling));
            Assert.Equal(2, board.GetAllValidMoves(PieceColor.Black).Count(m => m.IsCastling));
        }

        [Fact]
        public void PieceFactory_CreateBoardFromFen_DisablesOnlyWhiteKingsideWhenMissingK()
        {
            // Arrange & Act: thiếu 'K' nhưng vẫn còn 'Q' -> Vua chưa đi, chỉ Xe h1 mất quyền nhập thành
            var board = PieceFactory.CreateBoardFromFen("r3k2r/8/8/8/8/8/8/R3K2R w Qkq - 0 1");
            var whiteCastles = board.GetAllValidMoves(PieceColor.White).Where(m => m.IsCastling).ToList();

            // Assert
            Assert.Single(whiteCastles);
            Assert.Equal(2, whiteCastles[0].To.Col); // chỉ còn cánh Hậu (c1)
        }

        [Fact]
        public void RuleEngine_ThreefoldRepetition_TriggersDraw()
        {
            // Arrange: di chuyển Mã qua lại 2 lần để thế cờ xuất phát lặp lại đúng 3 lần
            var board = PieceFactory.CreateBoardFromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
            string[] cycle = { "g1f3", "g8f6", "f3g1", "f6g8", "g1f3", "g8f6", "f3g1", "f6g8" };

            // Act
            foreach (var uci in cycle)
                board.ApplyMove(BoardAnalyzer.FindMove(board, uci));

            // Assert
            Assert.True(board.IsThreefoldRepetition());
            Assert.Equal(GameStatus.Draw, RuleEngine.EvaluateGameStatus(board, board.CurrentTurn));
        }

        [Fact]
        public void RuleEngine_BishopSameColor_IsInsufficientMaterial()
        {
            // Hai Tượng khác phe nhưng cùng màu ô (row+col đều lẻ: (2,1)=3, (5,2)=7) -> hòa
            var board = PieceFactory.CreateBoardFromFen("4k3/8/1b6/8/8/2B5/8/4K3 w");
            Assert.True(RuleEngine.HasInsufficientMaterial(board));
        }

        [Fact]
        public void RuleEngine_BishopOppositeColor_IsNotInsufficientMaterial()
        {
            // Hai Tượng khác phe khác màu ô ((2,1)=3 lẻ, (5,1)=6 chẵn) -> không tự hòa
            var board = PieceFactory.CreateBoardFromFen("4k3/8/1b6/8/8/1B6/8/4K3 w");
            Assert.False(RuleEngine.HasInsufficientMaterial(board));
        }
    }
}
