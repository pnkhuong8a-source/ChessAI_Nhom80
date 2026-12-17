using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.AI
{
    /// <summary>
    /// Hàm chấm điểm thế cờ (dùng ở cuối mỗi nhánh tìm kiếm).
    /// Điểm = (giá trị quân + điểm vị trí của Trắng) - (của Đen).
    /// Dương = Trắng lợi thế, Âm = Đen lợi thế. 100 điểm ≈ 1 Tốt.
    /// </summary>
    public static class HeuristicEvaluator
    {
        // =====================================================================
        // 1. GIÁ TRỊ QUÂN CỜ
        // =====================================================================
        public static int GetPieceValue(PieceType type) => type switch
        {
            PieceType.Pawn => 100,
            PieceType.Knight => 320,
            PieceType.Bishop => 330,
            PieceType.Rook => 500,
            PieceType.Queen => 900,
            PieceType.King => 20000,
            _ => 0
        };

        // =====================================================================
        // 2. BẢNG ĐIỂM VỊ TRÍ (Piece-Square Tables)
        //    Viết cho quân TRẮNG: dòng 0 = hàng 8 (phía Đen), dòng 7 = hàng 1 (phía Trắng).
        //    Với quân Đen ta lật bảng theo chiều dọc (xem GetPositionBonus).
        // =====================================================================

        // Tốt: khuyến khích tiến lên và chiếm trung tâm
        private static readonly int[,] PawnTable = {
            {  0,  0,  0,  0,  0,  0,  0,  0 },
            { 50, 50, 50, 50, 50, 50, 50, 50 },
            { 10, 10, 20, 30, 30, 20, 10, 10 },
            {  5,  5, 10, 25, 25, 10,  5,  5 },
            {  0,  0,  0, 20, 20,  0,  0,  0 },
            {  5, -5,-10,  0,  0,-10, -5,  5 },
            {  5, 10, 10,-20,-20, 10, 10,  5 },
            {  0,  0,  0,  0,  0,  0,  0,  0 }
        };

        // Mã: rất mạnh ở trung tâm, rất yếu ở góc ("Mã ở biên là Mã chết")
        private static readonly int[,] KnightTable = {
            {-50,-40,-30,-30,-30,-30,-40,-50 },
            {-40,-20,  0,  0,  0,  0,-20,-40 },
            {-30,  0, 10, 15, 15, 10,  0,-30 },
            {-30,  5, 15, 20, 20, 15,  5,-30 },
            {-30,  0, 15, 20, 20, 15,  0,-30 },
            {-30,  5, 10, 15, 15, 10,  5,-30 },
            {-40,-20,  0,  5,  5,  0,-20,-40 },
            {-50,-40,-30,-30,-30,-30,-40,-50 }
        };

        // Tượng: thích các đường chéo dài, tránh góc
        private static readonly int[,] BishopTable = {
            {-20,-10,-10,-10,-10,-10,-10,-20 },
            {-10,  0,  0,  0,  0,  0,  0,-10 },
            {-10,  0,  5, 10, 10,  5,  0,-10 },
            {-10,  5,  5, 10, 10,  5,  5,-10 },
            {-10,  0, 10, 10, 10, 10,  0,-10 },
            {-10, 10, 10, 10, 10, 10, 10,-10 },
            {-10,  5,  0,  0,  0,  0,  5,-10 },
            {-20,-10,-10,-10,-10,-10,-10,-20 }
        };

        // Xe: thích hàng 7 (hàng Tốt đối phương) và cột giữa
        private static readonly int[,] RookTable = {
            {  0,  0,  0,  0,  0,  0,  0,  0 },
            {  5, 10, 10, 10, 10, 10, 10,  5 },
            { -5,  0,  0,  0,  0,  0,  0, -5 },
            { -5,  0,  0,  0,  0,  0,  0, -5 },
            { -5,  0,  0,  0,  0,  0,  0, -5 },
            { -5,  0,  0,  0,  0,  0,  0, -5 },
            { -5,  0,  0,  0,  0,  0,  0, -5 },
            {  0,  0,  0,  5,  5,  0,  0,  0 }
        };

        // Hậu: hơi thích trung tâm, không nên ra quá sớm vào góc
        private static readonly int[,] QueenTable = {
            {-20,-10,-10, -5, -5,-10,-10,-20 },
            {-10,  0,  0,  0,  0,  0,  0,-10 },
            {-10,  0,  5,  5,  5,  5,  0,-10 },
            { -5,  0,  5,  5,  5,  5,  0, -5 },
            { -5,  0,  5,  5,  5,  5,  0, -5 },
            {-10,  0,  5,  5,  5,  5,  0,-10 },
            {-10,  0,  0,  0,  0,  0,  0,-10 },
            {-20,-10,-10, -5, -5,-10,-10,-20 }
        };

        // Vua TRUNG CUỘC: trốn trong góc sau khi nhập thành
        private static readonly int[,] KingMiddleTable = {
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-20,-30,-30,-40,-40,-30,-30,-20 },
            {-10,-20,-20,-20,-20,-20,-20,-10 },
            { 20, 20,  0,  0,  0,  0, 20, 20 },
            { 20, 30, 10,  0,  0, 10, 30, 20 }
        };

        // Vua TÀN CUỘC: ít quân, Vua phải ra trung tâm để chiến đấu
        private static readonly int[,] KingEndTable = {
            {-50,-40,-30,-20,-20,-30,-40,-50 },
            {-30,-20,-10,  0,  0,-10,-20,-30 },
            {-30,-10, 20, 30, 30, 20,-10,-30 },
            {-30,-10, 30, 40, 40, 30,-10,-30 },
            {-30,-10, 30, 40, 40, 30,-10,-30 },
            {-30,-10, 20, 30, 30, 20,-10,-30 },
            {-30,-30,  0,  0,  0,  0,-30,-30 },
            {-50,-30,-30,-30,-30,-30,-30,-50 }
        };

        // =====================================================================
        // 3. CHẤM ĐIỂM
        // =====================================================================

        public static int Evaluate(BoardState board)
        {
            var whitePieces = board.GetAllPieces(PieceColor.White);
            var blackPieces = board.GetAllPieces(PieceColor.Black);
            bool endgame = IsEndgame(whitePieces, blackPieces);

            int score = 0;
            foreach (var p in whitePieces)
                score += GetPieceValue(p.Type) + GetPositionBonus(p, endgame);
            foreach (var p in blackPieces)
                score -= GetPieceValue(p.Type) + GetPositionBonus(p, endgame);

            score += PawnAndBishopBonus(whitePieces, blackPieces, PieceColor.White);
            score -= PawnAndBishopBonus(blackPieces, whitePieces, PieceColor.Black);
            return score;
        }

        /// <summary>
        /// Tàn cuộc khi tổng giá trị quân (không tính Vua và Tốt) của 2 bên ≤ 1300,
        /// ví dụ mỗi bên chỉ còn 1 Xe + 1 quân nhẹ.
        /// </summary>
        // Thưởng Tốt thông theo số hàng đã tiến (0..7). Càng gần phong cấp càng nguy hiểm.
        private static readonly int[] PassedPawnBonus = { 0, 10, 15, 25, 40, 60, 90, 0 };

        /// <summary>
        /// Điểm cộng thêm cho 1 bên ("my"):
        ///   + Cặp Tượng: +30 (hai Tượng khống chế được cả ô trắng lẫn ô đen)
        ///   + Tốt chồng (2 Tốt cùng cột): -20 mỗi con thừa (khó bảo vệ, cản nhau)
        ///   + Tốt thông (không Tốt địch nào chặn phía trước ở cột mình và 2 cột bên): thưởng theo bảng trên
        /// </summary>
        private static int PawnAndBishopBonus(List<ChessPiece> my, List<ChessPiece> enemy, PieceColor color)
        {
            int bonus = 0;
            if (my.Count(p => p.Type == PieceType.Bishop) >= 2) bonus += 30;

            var myPawns = my.Where(p => p.Type == PieceType.Pawn).ToList();
            var enemyPawns = enemy.Where(p => p.Type == PieceType.Pawn).ToList();

            foreach (var pawn in myPawns)
            {
                int row = pawn.CurrentPosition.Row, col = pawn.CurrentPosition.Col;

                // Tốt chồng: chỉ phạt 1 lần cho mỗi con thừa
                if (myPawns.Any(o => o != pawn && o.CurrentPosition.Col == col && o.CurrentPosition.Row < row))
                    bonus -= 20;

                // Tốt thông: Trắng đi lên (row giảm), Đen đi xuống (row tăng)
                bool blocked = enemyPawns.Any(e =>
                    Math.Abs(e.CurrentPosition.Col - col) <= 1 &&
                    (color == PieceColor.White ? e.CurrentPosition.Row < row : e.CurrentPosition.Row > row));
                if (!blocked)
                {
                    int advanced = color == PieceColor.White ? 7 - row : row;   // Tốt ở hàng xuất phát = 1, sắp phong cấp = 6
                    bonus += PassedPawnBonus[Math.Clamp(advanced, 0, 7)];
                }
            }
            return bonus;
        }

        private static bool IsEndgame(List<ChessPiece> white, List<ChessPiece> black)
        {
            int material = white.Concat(black)
                .Where(p => p.Type != PieceType.King && p.Type != PieceType.Pawn)
                .Sum(p => GetPieceValue(p.Type));
            return material <= 1300;
        }

        private static int GetPositionBonus(ChessPiece piece, bool endgame)
        {
            // Quân Đen: lật bảng theo chiều dọc (hàng 0 của Đen tương ứng hàng 7 của Trắng)
            int r = piece.Color == PieceColor.White ? piece.CurrentPosition.Row : 7 - piece.CurrentPosition.Row;
            int c = piece.CurrentPosition.Col;

            return piece.Type switch
            {
                PieceType.Pawn => PawnTable[r, c],
                PieceType.Knight => KnightTable[r, c],
                PieceType.Bishop => BishopTable[r, c],
                PieceType.Rook => RookTable[r, c],
                PieceType.Queen => QueenTable[r, c],
                PieceType.King => endgame ? KingEndTable[r, c] : KingMiddleTable[r, c],
                _ => 0
            };
        }
    }
}
