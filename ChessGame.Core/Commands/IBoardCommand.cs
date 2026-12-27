using ChessGame.Core.Entities;

namespace ChessGame.Core.Commands
{
    /// <summary>
    /// Hợp đồng Command Pattern cho mọi lệnh làm biến đổi bàn cờ có thể thực thi và hoàn tác.
    /// </summary>
    public interface IBoardCommand
    {
        void Execute(BoardState board, bool trackRepetition = true);
        void Undo(BoardState board, bool trackRepetition = true);
    }
}
