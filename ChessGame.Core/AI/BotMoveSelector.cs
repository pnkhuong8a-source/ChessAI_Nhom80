using System;
using System.Collections.Generic;
using System.Linq;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.AI
{
    public enum BotPlaystylePersona
    {
        ClassicBalanced,
        AggressiveAttacker,
        SolidPositional,
        FlankHypermodern
    }

    public static class BotMoveSelector
    {
        public static readonly string[] PracticeTierTitles =
        {
            "",
            "Tập Sự",
            "Tập Sự Cao Cấp",
            "Người Chơi Mới",
            "Nghiệp Dư",
            "Bán Chuyên",
            "Kỳ Thủ CLB",
            "Kiện Tướng FIDE",
            "Kiện Tướng Quốc Tế",
            "Đại Kiện Tướng",
            "Siêu AI Vô Địch"
        };

        public static string GetPracticeTierTitle(int level) =>
            PracticeTierTitles[Math.Clamp(level, 1, 10)];

        public static BotPlaystylePersona PickRandomPersona()
        {
            var personas = Enum.GetValues<BotPlaystylePersona>();
            return personas[Random.Shared.Next(personas.Length)];
        }

        // =====================================================================
        // BẢNG ĐỘ KHÓ: mỗi cấp có 3 thông số riêng, cấp sau luôn khó hơn cấp trước
        //   Depth          : AI nhìn trước bao nhiêu nửa nước (càng sâu càng giỏi, càng chậm)
        //   MistakePercent : bao nhiêu % số nước bot cố tình KHÔNG đi nước tốt nhất
        //   MaxLoss        : khi đi nước "kém", được kém nước tốt nhất tối đa bao nhiêu điểm
        //                    (100 điểm ≈ 1 Tốt)
        // =====================================================================
        private static readonly (int Depth, int MistakePercent, int MaxLoss, int ThinkMs)[] Levels =
{
            (0, 0, 0, 0),        // (bỏ trống để cấp bắt đầu từ chỉ số 1)
            (1, 60, 600, 0),     // Cấp 1  - Tập Sự
            (1, 45, 400, 0),     // Cấp 2  - Tập Sự Cao Cấp
            (1, 35, 300, 0),     // Cấp 3  - Người Chơi Mới
            (2, 30, 250, 0),     // Cấp 4  - Nghiệp Dư
            (2, 20, 160, 0),     // Cấp 5  - Bán Chuyên
            (3, 15, 120, 0),     // Cấp 6  - Kỳ Thủ CLB
            (5, 4, 50, 800),     // Cấp 7  - Kiện Tướng FIDE
            (8, 0, 0, 1500),     // Cấp 8  - Kiện Tướng Quốc Tế (không cố tình đi kém nữa)
            (12, 0, 0, 3500),    // Cấp 9  - Đại Kiện Tướng (rất khó)
            (30, 0, 0, 7000),    // Cấp 10 - Siêu AI Vô Địch (cực khó: nghĩ tới 7 giây, tính sâu hết mức có thể)
        };
        //   ThinkMs        : > 0 thì nghĩ theo thời gian (mili giây), tính sâu dần tới khi hết giờ

        public static MoveCommand? SelectBotMove(
            BoardState board,
            AISolver aiSolver,
            PieceColor botColor,
            int skillTier,
            BotPlaystylePersona persona,
            GameStatus gameStatus,
            int totalSnapshotsCount,
            int botOwnMovesCount)
        {
            var validMoves = board.GetAllValidMoves(botColor)
                .Where(m => m.PromotionType == null || m.PromotionType == PieceType.Queen)
                .ToList();

            if (validMoves.Count == 0) return null;
            if (validMoves.Count == 1) return validMoves[0];

            skillTier = Math.Clamp(skillTier, 1, 10);
            var (depth, mistakePercent, maxLoss, thinkMs) = Levels[skillTier];

            // 1. Khai cuộc: đi theo sổ cho đa dạng, nhưng chỉ khi nước đó an toàn.
            //    Cấp 9-10 chỉ dùng sổ cho NƯỚC ĐẦU TIÊN (để ván nào cũng khác nhau), sau đó tự tính hết.
            bool useOpeningBook = skillTier >= 9 ? botOwnMovesCount == 0 : totalSnapshotsCount < 6;
            if (useOpeningBook && gameStatus == GameStatus.Playing)
            {
                var openingMove = PickVariedOpeningMove(validMoves, botColor, botOwnMovesCount, skillTier, persona);
                if (openingMove != null && IsOpeningMoveSafe(board, aiSolver, botColor, openingMove))
                    return openingMove;
            }

            // 2. Tìm nước tốt nhất theo độ sâu của cấp
            //    Cấp cao (thinkMs > 0): nghĩ theo thời gian, tính sâu dần 1, 2, 3... tới tối đa "depth"
            var bestMove = thinkMs > 0
                ? aiSolver.FindBestMoveTimed(board, botColor, thinkMs, maxDepth: depth)
                : aiSolver.FindBestMove(board, botColor, depth);
            if (bestMove == null) return validMoves[0];

            // 3. Phần lớn thời gian: đi nước tốt nhất
            if (Random.Shared.Next(100) >= mistakePercent)
                return bestMove;

            // 4. Thỉnh thoảng "đi kém": chọn ngẫu nhiên 1 nước không tệ hơn nước tốt nhất quá maxLoss điểm
            int scoreDepth = Math.Min(depth, 2);   // chấm điểm ở độ sâu ≤ 2 cho nhanh
            int bestScore = aiSolver.ScoreMove(board, bestMove, botColor, scoreDepth);

            var okMoves = validMoves
                .Where(m => m != bestMove)
                .Where(m => bestScore - aiSolver.ScoreMove(board, m, botColor, scoreDepth) <= maxLoss)
                .ToList();

            return okMoves.Count > 0 ? okMoves[Random.Shared.Next(okMoves.Count)] : bestMove;
        }

        private static bool IsOpeningMoveSafe(BoardState board, AISolver aiSolver, PieceColor botColor, MoveCommand bookMove)
        {
            var best = aiSolver.FindBestMove(board, botColor, depth: 2);
            if (best == null) return true;

            int bookScore = aiSolver.ScoreMove(board, bookMove, botColor, depth: 2);
            int bestScore = aiSolver.ScoreMove(board, best, botColor, depth: 2);

            return bestScore - bookScore <= 60;
        }

        private static MoveCommand? PickVariedOpeningMove(
            List<MoveCommand> validMoves,
            PieceColor botColor,
            int botOwnMoves,
            int skillTier,
            BotPlaystylePersona persona)
        {
            var preferredUci = new List<(string uci, int weight)>();

            if (botColor == PieceColor.White)
            {
                if (botOwnMoves == 0)
                {
                    if (skillTier <= 3)
                    {
                        preferredUci.Add(("e2e4", 30));
                        preferredUci.Add(("d2d4", 25));
                        preferredUci.Add(("g1f3", 15));
                        preferredUci.Add(("b1c3", 15));
                        preferredUci.Add(("a2a3", 8));
                        preferredUci.Add(("h2h3", 7));
                    }
                    else
                    {
                        switch (persona)
                        {
                            case BotPlaystylePersona.AggressiveAttacker:
                                preferredUci.Add(("e2e4", 60));
                                preferredUci.Add(("d2d4", 25));
                                preferredUci.Add(("f2f4", 15));
                                break;
                            case BotPlaystylePersona.SolidPositional:
                                preferredUci.Add(("d2d4", 55));
                                preferredUci.Add(("c2c4", 25));
                                preferredUci.Add(("e2e4", 20));
                                break;
                            case BotPlaystylePersona.FlankHypermodern:
                                preferredUci.Add(("c2c4", 45));
                                preferredUci.Add(("g1f3", 35));
                                preferredUci.Add(("b2b3", 20));
                                break;
                            default:
                                preferredUci.Add(("e2e4", 42));
                                preferredUci.Add(("d2d4", 36));
                                preferredUci.Add(("c2c4", 12));
                                preferredUci.Add(("g1f3", 10));
                                break;
                        }
                    }
                }
                else
                {
                    preferredUci.Add(("g1f3", 25));
                    preferredUci.Add(("b1c3", 22));
                    preferredUci.Add(("f1c4", 20));
                    preferredUci.Add(("f1b5", 15));
                    preferredUci.Add(("c2c4", 18));
                    preferredUci.Add(("d2d4", 20));
                    preferredUci.Add(("e2e4", 20));
                }
            }
            else
            {
                if (botOwnMoves == 0)
                {
                    if (skillTier <= 3)
                    {
                        preferredUci.Add(("e7e5", 30));
                        preferredUci.Add(("d7d5", 25));
                        preferredUci.Add(("b8c6", 18));
                        preferredUci.Add(("g8f6", 15));
                        preferredUci.Add(("c7c6", 12));
                    }
                    else
                    {
                        switch (persona)
                        {
                            case BotPlaystylePersona.AggressiveAttacker:
                                preferredUci.Add(("c7c5", 45));
                                preferredUci.Add(("e7e5", 35));
                                preferredUci.Add(("g8f6", 20));
                                break;
                            case BotPlaystylePersona.SolidPositional:
                                preferredUci.Add(("c7c6", 35));
                                preferredUci.Add(("e7e6", 35));
                                preferredUci.Add(("d7d5", 30));
                                break;
                            case BotPlaystylePersona.FlankHypermodern:
                                preferredUci.Add(("g8f6", 45));
                                preferredUci.Add(("d7d6", 30));
                                preferredUci.Add(("g7g6", 25));
                                break;
                            default:
                                preferredUci.Add(("e7e5", 32));
                                preferredUci.Add(("c7c5", 26));
                                preferredUci.Add(("d7d5", 24));
                                preferredUci.Add(("e7e6", 18));
                                break;
                        }
                    }
                }
                else
                {
                    preferredUci.Add(("g8f6", 26));
                    preferredUci.Add(("b8c6", 24));
                    preferredUci.Add(("e7e6", 18));
                    preferredUci.Add(("d7d5", 18));
                    preferredUci.Add(("f8e7", 15));
                    preferredUci.Add(("f8c5", 15));
                }
            }

            var matching = new List<(MoveCommand move, int weight)>();
            foreach (var (uci, w) in preferredUci)
            {
                var found = validMoves.FirstOrDefault(m => BoardAnalyzer.ToUci(m) == uci);
                if (found != null)
                    matching.Add((found, w));
            }

            if (matching.Count == 0) return null;

            int sum = matching.Sum(x => x.weight);
            int pick = Random.Shared.Next(sum);
            int cur = 0;
            foreach (var (move, w) in matching)
            {
                cur += w;
                if (pick < cur) return move;
            }
            return matching[0].move;
        }
    }
}