namespace ChessGame.Core.Exceptions
{
    // Lớp cha của mọi lỗi do game tự định nghĩa
    public abstract class ChessGameException : Exception
    {
        protected ChessGameException(string message, Exception? inner = null) : base(message, inner) { }
    }

    // Ván cờ đã lưu (hoặc chuỗi FEN) bị hỏng
    public class SaveCorruptedException : ChessGameException
    {
        public SaveCorruptedException(string message, Exception? inner = null) : base(message, inner) { }
    }

    // File dữ liệu game (cards.json, bot_levels.json) bị thiếu hoặc sai
    public class GameDataException : ChessGameException
    {
        public GameDataException(string message, Exception? inner = null) : base(message, inner) { }
    }
}
