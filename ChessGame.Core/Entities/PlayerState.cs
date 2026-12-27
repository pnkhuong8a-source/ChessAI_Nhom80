using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Entities
{
    // Mọi thứ của MỘT bên trong ván đấu: tên, quân đã ăn, số nước đã đi, thẻ đang giữ.
    // Mỗi ván có 2 đối tượng: một cho Trắng, một cho Đen.
    public class PlayerState
    {
        private readonly List<PieceType> _captured = new();

        public string Name { get; }
        public int MovesCount { get; private set; }

        // Bên ngoài chỉ xem được, muốn thêm quân đã ăn thì phải gọi Capture
        public IReadOnlyList<PieceType> Captured => _captured;
        public int CapturedPoints => _captured.Sum(BoardAnalyzer.GetPiecePoint);

        // Chỉ dùng ở chế độ giải trí
        public TacticalCard? HeldCard { get; set; }
        public bool IsCardHidden { get; set; } = true;
        public bool HasExtraTurn { get; set; }

        public PlayerState(string name)
        {
            Name = name;
        }

        public void CountMove() => MovesCount++;

        public void Capture(PieceType piece) => _captured.Add(piece);

        // Thay cả danh sách quân đã ăn: khi mở ván đã lưu hoặc xem lại một nước cũ
        public void RestoreCaptured(IEnumerable<PieceType> pieces)
        {
            _captured.Clear();
            _captured.AddRange(pieces);
        }

        // Đi lại nước trước: xóa số liệu rồi đếm lại từ đầu
        public void ResetMoves()
        {
            MovesCount = 0;
            _captured.Clear();
        }

        // Dùng lượt đi thêm (thẻ Lượt Đi Kép). Mỗi lần được tặng chỉ dùng được một lần.
        public bool TakeExtraTurn()
        {
            bool hadExtraTurn = HasExtraTurn;
            HasExtraTurn = false;
            return hadExtraTurn;
        }
    }
}
