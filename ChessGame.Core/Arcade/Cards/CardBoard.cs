using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade.Cards
{
    // Các hàm nhỏ mà nhiều thẻ cùng dùng
    public static class CardBoard
    {
        // 64 ô của bàn cờ
        public static readonly List<Position> AllSquares =
            Enumerable.Range(0, 64).Select(i => new Position(i / 8, i % 8)).ToList();

        // Hàng cuối của mình (nơi Vua đứng lúc đầu)
        public static int HomeRow(PieceColor color) => color == PieceColor.White ? 7 : 0;

        // Hướng Tốt đi: Trắng đi lên (-1), Đen đi xuống (+1)
        public static int Forward(PieceColor color) => color == PieceColor.White ? -1 : 1;

        public static bool HasPiece(BoardState board, PieceColor color, params PieceType[] types) =>
            AllSquares.Any(pos => board.GetPieceAt(pos) is { } p && p.Color == color && types.Contains(p.Type));

        // Ô trống đầu tiên trên một hàng, xét theo thứ tự cột cho trước
        public static Position? FindFreeSquare(BoardState board, int row, int[] colOrder) =>
            colOrder.Select(col => new Position(row, col)).FirstOrDefault(pos => board.GetPieceAt(pos) == null);

        // Ô có quân đáng giá nhất (bằng điểm thì lấy quân đã tiến xa hơn)
        public static Position? FindBestPiece(BoardState board, List<Position> squares) =>
            squares.OrderByDescending(pos =>
            {
                var piece = board.GetPieceAt(pos)!;
                int advance = piece.Color == PieceColor.White ? 7 - pos.Row : pos.Row;
                return BoardAnalyzer.GetPiecePoint(piece.Type) * 10 + advance;
            }).FirstOrDefault();

        // Chuyển quân từ ô này sang ô khác (ăn quân đang đứng ở ô đích nếu có)
        public static void Move(BoardState board, Position from, Position to)
        {
            var piece = board.GetPieceAt(from)!;
            board.SetPieceAt(from, null);
            PutMovedPiece(board, piece, to);
        }

        // Đổi chỗ 2 quân
        public static void Swap(BoardState board, Position a, Position b)
        {
            var pieceA = board.GetPieceAt(a)!;
            var pieceB = board.GetPieceAt(b)!;
            PutMovedPiece(board, pieceB, a);
            PutMovedPiece(board, pieceA, b);
        }

        // Quân bị thẻ chuyển chỗ thì tính là đã đi -> Vua và Xe đó không được nhập thành nữa
        private static void PutMovedPiece(BoardState board, ChessPiece piece, Position to)
        {
            var moved = BoardAnalyzer.ClonePieceAt(piece, to);
            moved.HasMoved = true;
            board.SetPieceAt(to, moved);
        }

        // Kiểm tra sau khi thực hiện hiệu ứng thẻ, Vua của mình có rơi vào thế bị chiếu không
        public static bool LeavesOwnKingInCheck(BoardState board, PieceColor me, Action<BoardState> simulate)
        {
            if (BoardAnalyzer.FindKingPosition(board, me) == null)
                return false;

            var clone = BoardAnalyzer.CloneBoardForSimulation(board);
            simulate(clone);
            return RuleEngine.IsKingInCheck(clone, me);
        }

        // Đổi tọa độ bàn cờ nội bộ (row 0..7, col 0..7) sang ký hiệu ô chuẩn (a1..h8)
        public static string ToSquare(Position pos) => $"{(char)('a' + pos.Col)}{8 - pos.Row}";

        public static string GetName(PieceType type) => type switch
        {
            PieceType.Queen => "Hậu",
            PieceType.Rook => "Xe",
            PieceType.Knight => "Mã",
            PieceType.Bishop => "Tượng",
            PieceType.King => "Vua",
            _ => "Tốt"
        };

        public static ChessPiece CreatePiece(PieceType type, PieceColor color, Position pos)
        {
            char ch = type switch
            {
                PieceType.Queen => 'q',
                PieceType.Rook => 'r',
                PieceType.Knight => 'n',
                PieceType.Bishop => 'b',
                PieceType.King => 'k',
                _ => 'p'
            };
            return PieceFactory.CreateFromFenChar(color == PieceColor.White ? char.ToUpper(ch) : ch, pos);
        }
    }
}