using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;

namespace ChessGame.Tests
{
    // Kiểm tra luật hòa 50 nước và luật nhập thành
    public class DrawAndCastlingTests
    {
        [Fact]
        public void FiftyMoveRule_IsDraw_OnlyAfter100HalfMoves()
        {
            // 100 nửa nước = mỗi bên 50 nước, không ăn quân, không đi Tốt
            var board = PieceFactory.CreateBoardFromFen("k7/8/8/8/8/8/P7/K6R");
            WalkWithoutRepeating(board, 99);
            Assert.NotEqual(GameStatus.Draw, RuleEngine.EvaluateGameStatus(board, board.CurrentTurn));

            WalkWithoutRepeating(board, 1);
            Assert.Equal(GameStatus.Draw, RuleEngine.EvaluateGameStatus(board, board.CurrentTurn));
        }

        [Fact]
        public void HalfMoveClock_ResetsToZero_WhenPawnMoves()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/P7/4K2R");
            Play(board, "h1h5", "e8d8");
            Assert.Equal(2, board.HalfMoveClock);

            Play(board, "a2a3");
            Assert.Equal(0, board.HalfMoveClock);
        }

        [Fact]
        public void Castling_NotAllowed_WhenKingPassesAttackedSquare()
        {
            // Xe Đen ở f8 canh ô f1 -> Vua Trắng không được đi qua f1 để nhập thành
            var board = PieceFactory.CreateBoardFromFen("4kr2/8/8/8/8/8/8/4K2R");
            Assert.DoesNotContain(board.GetAllValidMoves(PieceColor.White), m => m.IsCastling);
        }

        [Fact]
        public void Castling_Queenside_KingGoesToC1_RookGoesToD1()
        {
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K3");

            board.ApplyMove(board.GetAllValidMoves(PieceColor.White).Single(m => m.IsCastling));

            Assert.Equal(PieceType.King, board.GetPieceAt(new Position(7, 2))?.Type);
            Assert.Equal(PieceType.Rook, board.GetPieceAt(new Position(7, 3))?.Type);
        }

        private static void Play(BoardState board, params string[] moves)
        {
            foreach (string move in moves)
                board.ApplyMove(BoardAnalyzer.FindMove(board, move));
        }

        // Đi "count" nước không ăn quân, không đi Tốt, không lặp lại thế cờ 3 lần
        private static void WalkWithoutRepeating(BoardState board, int count)
        {
            for (int i = 0; i < count; i++)
            {
                foreach (var move in board.GetAllValidMoves(board.CurrentTurn))
                {
                    if (move.MovedPiece.Type == PieceType.Pawn || move.CapturedPiece != null) continue;

                    board.ApplyMove(move);
                    if (!board.IsThreefoldRepetition()
                        && board.GetAllValidMoves(board.CurrentTurn).Count > 0) break;
                    board.UndoMove(move);
                }
            }
        }
    }
}