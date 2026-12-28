using System.Threading;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.AI
{
    /// <summary>
    /// Hợp đồng trừu tượng cho các bộ máy AI tìm nước đi cờ vua (Dependency Inversion Principle).
    /// Cho phép thay thế engine AI hoặc sử dụng Fake/Mock khi kiểm thử tầng ứng dụng.
    /// </summary>
    public interface IAISolver
    {
        MoveCommand? FindBestMove(BoardState board, PieceColor aiColor, int depth = 3, CancellationToken cancellationToken = default);
        MoveCommand? FindBestMoveTimed(BoardState board, PieceColor aiColor, int timeLimitMs = 2000, int maxDepth = 6, CancellationToken cancellationToken = default);
        int ScoreMove(BoardState board, MoveCommand move, PieceColor aiColor, int depth = 2, CancellationToken cancellationToken = default);
    }
}
