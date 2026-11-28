using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.AI
{
    public static class HeuristicEvaluator
    {
        // Giá trị cơ bản của từng quân cờ (đơn vị: centipawns)
        private static int GetPieceValue(PieceType type) => type switch
        {
            PieceType.Pawn => 100,
            PieceType.Knight => 320,
            PieceType.Bishop => 330,
            PieceType.Rook => 500,
            PieceType.Queen => 900,
            PieceType.King => 20000,
            _ => 0
        };

        // Bảng điểm vị trí cho Tốt Trắng (Row 0 là hàng 8 - đích phong cấp, Row 7 là hàng 1)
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

        // Bảng điểm vị trí cho Mã (ưu tiên kiểm soát trung tâm)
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

        // Bảng điểm vị trí cho Tượng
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

        // Bảng điểm vị trí cho Vua (khuyến khích nhập thành ẩn nấp ở góc)
        private static readonly int[,] KingTable = {
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-30,-40,-40,-50,-50,-40,-40,-30 },
            {-20,-30,-30,-40,-40,-30,-30,-20 },
            {-10,-20,-20,-20,-20,-20,-20,-10 },
            { 20, 20,  0,  0,  0,  0, 20, 20 },
            { 20, 30, 10,  0,  0, 10, 30, 20 }
        };

        private static int GetPositionBonus(ChessPiece piece)
        {
            int r = (piece.Color == PieceColor.White) ? piece.CurrentPosition.Row : 7 - piece.CurrentPosition.Row;
            int c = piece.CurrentPosition.Col;

            return piece.Type switch
            {
                PieceType.Pawn => PawnTable[r, c],
                PieceType.Knight => KnightTable[r, c],
                PieceType.Bishop => BishopTable[r, c],
                PieceType.King => KingTable[r, c],
                _ => 0
            };
        }

        /// <summary>
        /// Chấm điểm bàn cờ theo góc nhìn của quân Trắng (Dương = Trắng lợi thế, Âm = Đen lợi thế)
        /// </summary>
        public static int Evaluate(BoardState board)
        {
            int score = 0;

            foreach (var p in board.GetAllPieces(PieceColor.White))
                score += GetPieceValue(p.Type) + GetPositionBonus(p);

            foreach (var p in board.GetAllPieces(PieceColor.Black))
                score -= GetPieceValue(p.Type) + GetPositionBonus(p);

            return score;
        }
    }
}