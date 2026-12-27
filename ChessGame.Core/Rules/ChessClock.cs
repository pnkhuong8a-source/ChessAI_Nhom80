using ChessGame.Core.Enums;

namespace ChessGame.Core.Rules
{
    // Đồng hồ ván đấu: chỉ giữ số giây còn lại của 2 bên.
    // Không biết gì về giao diện: GameView cứ mỗi giây gọi Tick một lần.
    public class ChessClock
    {
        private readonly int _incrementSeconds;

        public bool IsUnlimited { get; }
        public int WhiteSeconds { get; private set; }
        public int BlackSeconds { get; private set; }

        // 0 phút nghĩa là chơi tự do, không tính giờ
        public ChessClock(int initialMinutes, int incrementSeconds)
        {
            IsUnlimited = initialMinutes <= 0;
            WhiteSeconds = BlackSeconds = Math.Max(0, initialMinutes) * 60;
            _incrementSeconds = Math.Max(0, incrementSeconds);
        }

        public int GetSeconds(PieceColor side) => side == PieceColor.White ? WhiteSeconds : BlackSeconds;

        // Trừ 1 giây của bên đang nghĩ. Trả về true nếu bên đó hết giờ.
        public bool Tick(PieceColor side)
        {
            if (IsUnlimited) return false;
            SetSeconds(side, GetSeconds(side) - 1);
            return GetSeconds(side) == 0;
        }

        // Đi xong một nước thì được cộng thêm giây, ví dụ "3+2" là cộng 2 giây
        public void AddIncrement(PieceColor side)
        {
            if (!IsUnlimited) SetSeconds(side, GetSeconds(side) + _incrementSeconds);
        }

        // Mở lại ván đã lưu
        public void Restore(int whiteSeconds, int blackSeconds)
        {
            SetSeconds(PieceColor.White, whiteSeconds);
            SetSeconds(PieceColor.Black, blackSeconds);
        }

        // Mọi thay đổi đều đi qua đây nên số giây không bao giờ âm
        private void SetSeconds(PieceColor side, int seconds)
        {
            if (side == PieceColor.White) WhiteSeconds = Math.Max(0, seconds);
            else BlackSeconds = Math.Max(0, seconds);
        }
    }
}
