using ChessGame.Core.Exceptions;
using System;
using System.Linq;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;

namespace ChessGame.Core.Rules
{
    public static class BoardAnalyzer
    {
        public static (int r, int c) ResolveCoords(Position targetPos) => (targetPos.Row, targetPos.Col);

        public static string ToUci(MoveCommand move)
        {
            var (fr, fc) = ResolveCoords(move.From);
            var (tr, tc) = ResolveCoords(move.To);
            return $"{(char)('a' + fc)}{8 - fr}{(char)('a' + tc)}{8 - tr}";
        }

        // Đổi nước đi thành chữ để ghi vào file, ví dụ "e2e4" hoặc "a7a8Queen" (phong cấp)
        public static string MoveToText(MoveCommand move) => ToUci(move) + move.PromotionType;

        // Đọc ngược: tìm nước đi HỢP LỆ khớp với chữ trong file, không có thì coi như file hỏng
        public static MoveCommand FindMove(BoardState board, string text)
        {
            return board.GetAllValidMoves(board.CurrentTurn).FirstOrDefault(m => MoveToText(m) == text)
                   ?? throw new SaveCorruptedException($"Nước đi '{text}' trong file lưu không hợp lệ.");
        }

        // Chép cả bàn cờ thành chữ: FEN + 64 số 0/1 (1 = quân ở ô đó đã từng đi, cần cho luật nhập thành)
        public static string BoardToText(BoardState board)
        {
            var moved = Enumerable.Range(0, 64)
                .Select(i => board.GetPieceAt(new Position(i / 8, i % 8))?.HasMoved == true ? '1' : '0');
            return board.ToFenString() + " " + string.Concat(moved);
        }

        // Đọc ngược: xếp lại quân trên bàn cờ theo chữ trong file
        public static void LoadBoardText(BoardState board, string text)
        {
            string[] parts = text.Split(' ');
            if (parts.Length != 2 || parts[1].Length != 64)
                throw new SaveCorruptedException("Thế cờ trong file lưu bị hỏng.");

            var source = PieceFactory.CreateBoardFromFen(parts[0]);
            for (int i = 0; i < 64; i++)
            {
                var pos = new Position(i / 8, i % 8);
                var piece = source.GetPieceAt(pos);
                if (piece != null) piece.HasMoved = parts[1][i] == '1';
                board.SetPieceAt(pos, piece);
            }
            board.ResetHalfMoveClock();   // giống lúc dùng thẻ: đếm lại luật 50 nước từ đầu
        }

        public static int GetPiecePoint(PieceType type) => type switch
        {
            PieceType.Queen => 9,
            PieceType.Rook => 5,
            PieceType.Bishop => 3,
            PieceType.Knight => 3,
            PieceType.Pawn => 1,
            _ => 0
        };

        public static double EvaluateBoardPositionScore(BoardState board)
        {
            double score = 0.0;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var p = board.GetPieceAt(new Position(r, c));
                    if (p == null) continue;

                    double val = p.Type switch
                    {
                        PieceType.Queen => 9.0,
                        PieceType.Rook => 5.0,
                        PieceType.Bishop => 3.2,
                        PieceType.Knight => 3.0,
                        PieceType.Pawn => 1.0,
                        _ => 0.0
                    };

                    if ((r is 3 or 4) && (c is 3 or 4))
                        val += 0.25;

                    score += p.Color == PieceColor.White ? val : -val;
                }
            }
            return Math.Round(score, 1);
        }

        public static ChessPiece ClonePieceAt(ChessPiece source, Position newPos)
        {
            ChessPiece cloned = source.Clone();   // quân cờ tự tạo bản sao của chính nó
            cloned.CurrentPosition = newPos;      // đặt bản sao vào ô mới
            return cloned;
        }

        public static BoardState CloneBoardForSimulation(BoardState source)
        {
            var copy = new BoardState();
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = source.GetPieceAt(pos);
                    copy.SetPieceAt(pos, p != null ? ClonePieceAt(p, pos) : null!);
                }
            }
            copy.CopyStateFrom(source);
            return copy;
        }

        public static Position? FindKingPosition(BoardState board, PieceColor kingColor)
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var piece = board.GetPieceAt(pos);
                    if (piece != null && piece.Color == kingColor && piece.Type == PieceType.King)
                        return pos;
                }
            }
            return null;
        }

        public static bool ShouldWarnBlunderMove(BoardState board, MoveCommand move, PieceColor moverSide)
        {
            var mover = board.GetPieceAt(move.From);
            if (mover == null || mover.Type is PieceType.Pawn or PieceType.King) return false;

            int moverVal = GetPiecePoint(mover.Type);
            var target = board.GetPieceAt(move.To);
            int targetVal = target != null ? GetPiecePoint(target.Type) : 0;

            if (targetVal >= moverVal) return false;

            PieceColor enemySide = moverSide == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var sim = CloneBoardForSimulation(board);
            var simMove = sim.GetAllValidMoves(moverSide).FirstOrDefault(m =>
                m.From == move.From && m.To == move.To && m.PromotionType == move.PromotionType);
            if (simMove == null) return false;
            sim.ApplyMove(simMove);

            // Chỉ cảnh báo khi đối thủ thật sự có nước hợp lệ để ăn quân vừa đi
            // (chiếu hết, hoặc quân bảo vệ bị ghim thì không ăn được)
            bool canBeCaptured = sim.GetAllValidMoves(enemySide).Any(m => m.To == move.To);
            return canBeCaptured && (moverVal - targetVal >= 3);
        }

        public static string BuildMoveNotation(ChessPiece? piece, MoveCommand move, bool isCapture)
        {
            var (fromR, fromC) = ResolveCoords(move.From);
            var (toR, toC) = ResolveCoords(move.To);

            if (piece != null && piece.Type == PieceType.King && Math.Abs(toC - fromC) == 2)
            {
                return toC > fromC ? "O-O" : "O-O-O";
            }

            string piecePrefix = piece?.Type switch
            {
                PieceType.King => "K",
                PieceType.Queen => "Q",
                PieceType.Rook => "R",
                PieceType.Bishop => "B",
                PieceType.Knight => "N",
                _ => string.Empty
            };

            string fromSq = $"{(char)('a' + fromC)}{8 - fromR}";
            string toSq = $"{(char)('a' + toC)}{8 - toR}";
            string sep = isCapture ? "x" : "-";
            string promo = move.PromotionType switch
            {
                PieceType.Queen => "=Q",
                PieceType.Rook => "=R",
                PieceType.Bishop => "=B",
                PieceType.Knight => "=N",
                _ => string.Empty
            };

            return $"{piecePrefix}{fromSq}{sep}{toSq}{promo}";
        }
    }
}