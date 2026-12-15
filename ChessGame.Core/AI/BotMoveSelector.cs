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

            if (totalSnapshotsCount < 6 && gameStatus == GameStatus.Playing)
            {
                var openingMove = PickVariedOpeningMove(validMoves, botColor, botOwnMovesCount, skillTier, persona);
                if (openingMove != null && (skillTier < 3 || IsOpeningMoveSafe(board, aiSolver, botColor, openingMove)))
                    return openingMove;
            }

            MoveCommand? deepBestMove = null;
            if (skillTier >= 8)
                deepBestMove = aiSolver.FindBestMove(board, botColor, depth: 3);
            else if (skillTier >= 5)
                deepBestMove = aiSolver.FindBestMove(board, botColor, depth: 2);
            else if (skillTier >= 3)
                deepBestMove = aiSolver.FindBestMove(board, botColor, depth: 1);

            int noiseAmplitude = skillTier switch
            {
                <= 2 => 220,
                <= 4 => 140,
                <= 6 => 75,
                <= 8 => 30,
                _ => 8
            };

            var scoredMoves = new List<(MoveCommand Move, int Score)>(validMoves.Count);
            foreach (var move in validMoves)
            {
                int score = EvaluateCandidateMoveWithPersona(board, botColor, move, skillTier, persona);

                if (deepBestMove != null && move.From == deepBestMove.From && move.To == deepBestMove.To)
                {
                    int engineBonus = skillTier >= 8 ? 165 : (skillTier >= 5 ? 110 : 55);
                    score += engineBonus;
                }

                if (noiseAmplitude > 0)
                {
                    score += Random.Shared.Next(-noiseAmplitude, noiseAmplitude + 1);
                }

                scoredMoves.Add((move, score));
            }

            scoredMoves.Sort((a, b) => b.Score.CompareTo(a.Score));

            int candidatePoolSize = skillTier switch
            {
                <= 2 => Math.Min(5, scoredMoves.Count),
                <= 4 => Math.Min(4, scoredMoves.Count),
                <= 6 => Math.Min(3, scoredMoves.Count),
                <= 8 => Math.Min(2, scoredMoves.Count),
                _ => 1
            };

            if (candidatePoolSize == 1)
                return scoredMoves[0].Move;

            int[] weights = { 54, 26, 12, 5, 3 };
            int totalWeight = 0;
            for (int i = 0; i < candidatePoolSize; i++) totalWeight += weights[i];

            int roll = Random.Shared.Next(totalWeight);
            int acc = 0;
            for (int i = 0; i < candidatePoolSize; i++)
            {
                acc += weights[i];
                if (roll < acc)
                    return scoredMoves[i].Move;
            }

            return scoredMoves[0].Move;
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

        private static int EvaluateCandidateMoveWithPersona(
            BoardState board,
            PieceColor botColor,
            MoveCommand move,
            int skillTier,
            BotPlaystylePersona persona)
        {
            PieceColor enemyColor = botColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            int score = 0;
            var mover = board.GetPieceAt(move.From);
            var target = board.GetPieceAt(move.To);
            var (fromR, fromC) = BoardAnalyzer.ResolveCoords(move.From);
            var (toR, toC) = BoardAnalyzer.ResolveCoords(move.To);

            if (target != null)
            {
                int victimVal = BoardAnalyzer.GetPiecePoint(target.Type) * 100;
                int attackerVal = mover != null ? BoardAnalyzer.GetPiecePoint(mover.Type) * 100 : 100;
                score += victimVal;

                if (skillTier >= 4 && BoardAnalyzer.IsSquareDefendedByColor(board, move.To, enemyColor))
                {
                    score -= (int)(attackerVal * 0.85);
                }
            }

            if (move.PromotionType != null)
                score += 750;

            if (skillTier >= 3)
            {
                var sim = BoardAnalyzer.CloneBoardForSimulation(board);
                var simMove = sim.GetAllValidMoves(botColor).FirstOrDefault(m =>
                    m.From == move.From && m.To == move.To && m.PromotionType == move.PromotionType);
                if (simMove == null) return score;
                sim.ApplyMove(simMove);

                var statusAfter = RuleEngine.EvaluateGameStatus(sim, enemyColor);
                if (statusAfter == GameStatus.Checkmate)
                    return 50000;
                if (statusAfter == GameStatus.Check)
                    score += persona == BotPlaystylePersona.AggressiveAttacker ? 65 : 35;

                if (mover != null && target == null && BoardAnalyzer.IsSquareDefendedByColor(sim, move.To, enemyColor))
                {
                    int penaltyFactor = skillTier >= 6 ? 90 : 55;
                    score -= BoardAnalyzer.GetPiecePoint(mover.Type) * penaltyFactor;
                }
            }

            bool isCenter = (toR is 3 or 4) && (toC is 3 or 4);
            if (isCenter)
                score += persona == BotPlaystylePersona.ClassicBalanced ? 34 : 18;

            if (mover != null)
            {
                if (mover.Type == PieceType.King && Math.Abs(toC - fromC) == 2)
                {
                    score += persona == BotPlaystylePersona.SolidPositional ? 85 : 55;
                }

                int homeRow = botColor == PieceColor.White ? 7 : 0;
                if ((mover.Type is PieceType.Knight or PieceType.Bishop) && fromR == homeRow && toR != homeRow)
                {
                    score += 32;
                }

                if (persona == BotPlaystylePersona.AggressiveAttacker)
                {
                    int forwardGain = botColor == PieceColor.White ? (fromR - toR) : (toR - fromR);
                    score += forwardGain * 10;
                }
            }

            return score;
        }
    }
}