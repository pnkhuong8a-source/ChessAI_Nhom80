using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;

namespace ChessGame.Core.Patterns
{
    public static class PieceFactory
    {
        // Chuyển ký tự FEN ('P', 'n', 'K'...) thành đối tượng quân cờ
        public static ChessPiece CreateFromFenChar(char fenChar, Position pos)
        {
            PieceColor color = char.IsUpper(fenChar) ? PieceColor.White : PieceColor.Black;
            return char.ToLower(fenChar) switch
            {
                'p' => new Pawn(color, pos),
                'r' => new Rook(color, pos),
                'n' => new Knight(color, pos),
                'b' => new Bishop(color, pos),
                'q' => new Queen(color, pos),
                'k' => new King(color, pos),
                _ => throw new SaveCorruptedException($"Ký tự quân cờ FEN không hợp lệ: '{fenChar}'")
            };
        }

        // Dựng bàn cờ từ chuỗi FEN chuẩn (VD: "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR")
        public static BoardState CreateBoardFromFen(string fen)
        {
            if (string.IsNullOrWhiteSpace(fen))
                throw new SaveCorruptedException("Chuỗi FEN không được để trống.");

            string[] fenParts = fen.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string boardPart = fenParts[0];

            // Nếu có trường phụ (lượt đi, quyền nhập thành, ô bắt tốt qua đường) thì kiểm tra hợp lệ
            if (fenParts.Length >= 2 && fenParts[1] is not ("w" or "b"))
                throw new SaveCorruptedException($"Lượt đi trong FEN không hợp lệ: '{fenParts[1]}'.");
            if (fenParts.Length >= 3 && fenParts[2] != "-" && fenParts[2].Any(c => c is not ('K' or 'Q' or 'k' or 'q')))
                throw new SaveCorruptedException($"Quyền nhập thành trong FEN không hợp lệ: '{fenParts[2]}'.");
            if (fenParts.Length >= 4 && fenParts[3] != "-" && (fenParts[3].Length != 2 || fenParts[3][0] < 'a' || fenParts[3][0] > 'h' || fenParts[3][1] is not ('3' or '6')))
                throw new SaveCorruptedException($"Ô bắt tốt qua đường trong FEN không hợp lệ: '{fenParts[3]}'.");

            var board = new BoardState();
            string[] ranks = boardPart.Split('/');

            if (ranks.Length != 8)
                throw new SaveCorruptedException("Chuỗi FEN phải có đúng 8 hàng.");

            for (int r = 0; r < 8; r++)
            {
                int col = 0;
                foreach (char ch in ranks[r])
                {
                    if (char.IsDigit(ch))
                    {
                        int empty = ch - '0';
                        if (empty < 1 || empty > 8)
                            throw new SaveCorruptedException($"Số ô trống không hợp lệ trong FEN: '{ch}'.");
                        col += empty;
                    }
                    else
                    {
                        if (col >= 8) throw new SaveCorruptedException("Số cột trong FEN vượt quá 8.");
                        board.SetPieceAt(new Position(r, col), CreateFromFenChar(ch, new Position(r, col)));
                        col++;
                    }
                }
                if (col != 8) throw new SaveCorruptedException($"Hàng {r + 1} trong FEN phải có đúng 8 ô.");
            }
            if (fenParts.Length >= 2)
                board.SetCurrentTurn(fenParts[1] == "b" ? PieceColor.Black : PieceColor.White);

            // Áp dụng quyền nhập thành từ trường thứ 3 của FEN nếu có (VD: "Kq", "-")
            if (fenParts.Length >= 3)
            {
                string rights = fenParts[2];
                if (!rights.Contains('K'))
                {
                    var rook = board.GetPieceAt(new Position(7, 7));
                    if (rook?.Type == PieceType.Rook) rook.HasMoved = true;
                }
                if (!rights.Contains('Q'))
                {
                    var rook = board.GetPieceAt(new Position(7, 0));
                    if (rook?.Type == PieceType.Rook) rook.HasMoved = true;
                }
                if (!rights.Contains('K') && !rights.Contains('Q'))
                {
                    var king = board.GetPieceAt(new Position(7, 4));
                    if (king?.Type == PieceType.King) king.HasMoved = true;
                }
                if (!rights.Contains('k'))
                {
                    var rook = board.GetPieceAt(new Position(0, 7));
                    if (rook?.Type == PieceType.Rook) rook.HasMoved = true;
                }
                if (!rights.Contains('q'))
                {
                    var rook = board.GetPieceAt(new Position(0, 0));
                    if (rook?.Type == PieceType.Rook) rook.HasMoved = true;
                }
                if (!rights.Contains('k') && !rights.Contains('q'))
                {
                    var king = board.GetPieceAt(new Position(0, 4));
                    if (king?.Type == PieceType.King) king.HasMoved = true;
                }
            }
            return board;
        }
    }
}