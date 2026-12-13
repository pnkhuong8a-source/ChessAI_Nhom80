using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.AI
{
    public class AISolver
    {
        private const int Infinity = 1_000_000;
        private const int CheckmateScore = 100_000;

        /// <summary>
        /// Tìm nước đi tốt nhất cho phe aiColor với độ sâu depth (khuyên dùng 3 hoặc 4)
        /// </summary>
        public MoveCommand? FindBestMove(BoardState board, PieceColor aiColor, int depth = 3)
        {
            var validMoves = board.GetAllValidMoves(aiColor);
            if (validMoves.Count == 0) return null;

            // Sắp xếp ưu tiên nước ăn quân & phong cấp trước để Alpha-Beta cắt tỉa hiệu quả
            validMoves = OrderMoves(board, validMoves);

            MoveCommand? bestMove = null;
            bool isMaximizing = (aiColor == PieceColor.White);
            int bestScore = isMaximizing ? -Infinity : Infinity;
            int alpha = -Infinity;
            int beta = Infinity;

            foreach (var move in validMoves)
            {
                board.ApplyMove(move);
                int score = Minimax(board, depth - 1, alpha, beta, !isMaximizing);
                board.UndoMove(move);

                if (isMaximizing)
                {
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestMove = move;
                    }
                    alpha = Math.Max(alpha, bestScore);
                }
                else
                {
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestMove = move;
                    }
                    beta = Math.Min(beta, bestScore);
                }
            }

            return bestMove;
        }

        /// <summary>
        /// Chấm điểm 1 nước đi cụ thể theo góc nhìn của aiColor (càng lớn càng tốt cho aiColor)
        /// </summary>
        public int ScoreMove(BoardState board, MoveCommand move, PieceColor aiColor, int depth = 2)
        {
            board.ApplyMove(move);
            int score = Minimax(board, depth - 1, -Infinity, Infinity, aiColor != PieceColor.White);
            board.UndoMove(move);
            return aiColor == PieceColor.White ? score : -score;
        }

        private int Minimax(BoardState board, int depth, int alpha, int beta, bool isMaximizing)
        {
            PieceColor currentTurn = isMaximizing ? PieceColor.White : PieceColor.Black;
            var status = RuleEngine.EvaluateGameStatus(board, currentTurn);

            if (status == GameStatus.Checkmate)
            {
                // Cộng/trừ depth để AI ưu tiên chiếu bí nhanh nhất và né bị chiếu bí lâu nhất
                return isMaximizing ? (-CheckmateScore - depth) : (CheckmateScore + depth);
            }
            if (status == GameStatus.Stalemate || status == GameStatus.Draw)
            {
                return 0;
            }
            if (depth <= 0)
            {
                return HeuristicEvaluator.Evaluate(board);
            }

            var moves = OrderMoves(board, board.GetAllValidMoves(currentTurn));

            if (isMaximizing)
            {
                int maxEval = -Infinity;
                foreach (var move in moves)
                {
                    board.ApplyMove(move);
                    int eval = Minimax(board, depth - 1, alpha, beta, false);
                    board.UndoMove(move);

                    maxEval = Math.Max(maxEval, eval);
                    alpha = Math.Max(alpha, eval);
                    if (beta <= alpha) break; // Cắt tỉa Beta
                }
                return maxEval;
            }
            else
            {
                int minEval = Infinity;
                foreach (var move in moves)
                {
                    board.ApplyMove(move);
                    int eval = Minimax(board, depth - 1, alpha, beta, true);
                    board.UndoMove(move);

                    minEval = Math.Min(minEval, eval);
                    beta = Math.Min(beta, eval);
                    if (beta <= alpha) break; // Cắt tỉa Alpha
                }
                return minEval;
            }
        }

        private List<MoveCommand> OrderMoves(BoardState board, List<MoveCommand> moves)
        {
            return moves
                .OrderByDescending(m => m.PromotionType != null ? 1000 : 0)
                .ThenByDescending(m => board.GetPieceAt(m.To) != null ? 500 : 0)
                .ToList();
        }
    }
}