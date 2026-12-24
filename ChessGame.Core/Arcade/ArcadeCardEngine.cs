using System;
using System.Collections.Generic;
using System.Linq;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade
{
    public static class ArcadeCardEngine
    {
        public static bool IsInstantEffect(TacticalCardEffect effect) => effect is
            TacticalCardEffect.DoubleTurn or
            TacticalCardEffect.RevivePawn or
            TacticalCardEffect.ReviveMinorPiece or
            TacticalCardEffect.SummonRook or
            TacticalCardEffect.SummonQueen;

        public static CardExecutionResult ExecuteInstantCard(BoardState board, PieceColor casterColor, TacticalCard card)
        {
            switch (card.Effect)
            {
                case TacticalCardEffect.DoubleTurn:
                    return new CardExecutionResult
                    {
                        Success = true,
                        GrantsExtraTurn = true,
                        Description = "Kích hoạt [Lượt Đi Kép]: Được đi thêm 1 nước liên tiếp!"
                    };

                case TacticalCardEffect.RevivePawn:
                    return TrySpawnPieceForColor(board, casterColor, PieceType.Pawn)
                        ? new CardExecutionResult { Success = true, Description = "Kích hoạt [Khiên Bảo Hộ]: Triệu hồi 1 quân Tốt về tuyến sau!" }
                        : new CardExecutionResult { Success = false, FailureMessage = "Hàng xuất phát không còn ô trống để hồi sinh Tốt!" };

                case TacticalCardEffect.ReviveMinorPiece:
                    {
                        PieceType spawnType = Random.Shared.Next(2) == 0 ? PieceType.Knight : PieceType.Bishop;
                        return TrySpawnPieceForColor(board, casterColor, spawnType)
                            ? new CardExecutionResult { Success = true, Description = "Kích hoạt [Chiến Thuật Hồi Sinh]: Triệu hồi thêm quân nhẹ!" }
                            : new CardExecutionResult { Success = false, FailureMessage = "Hàng xuất phát không còn ô trống để hồi sinh Mã/Tượng!" };
                    }

                case TacticalCardEffect.SummonRook:
                    return TrySpawnPieceForColor(board, casterColor, PieceType.Rook)
                        ? new CardExecutionResult { Success = true, Description = "Kích hoạt [Triệu Hồi Chiến Xa]: Triệu hồi 1 quân Xe!" }
                        : new CardExecutionResult { Success = false, FailureMessage = "Hàng xuất phát không còn ô trống để triệu hồi Xe!" };

                case TacticalCardEffect.SummonQueen:
                    return TrySpawnPieceForColor(board, casterColor, PieceType.Queen)
                        ? new CardExecutionResult { Success = true, Description = "Kích hoạt [Hồi Sinh Nữ Hoàng]: Triệu hồi 1 quân Hậu!" }
                        : new CardExecutionResult { Success = false, FailureMessage = "Hàng xuất phát không còn ô trống để triệu hồi Hậu!" };

                default:
                    return new CardExecutionResult { Success = false, FailureMessage = "Thẻ bài này yêu cầu chọn mục tiêu trên bàn cờ." };
            }
        }

        public static List<Position> GetInitialTargetSquares(BoardState board, PieceColor casterColor, TacticalCard card)
        {
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var results = new List<Position>();

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p == null) continue;

                    bool valid = card.Effect switch
                    {
                        TacticalCardEffect.InstantQueen => p.Color == casterColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.PromoteToRook => p.Color == casterColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.SmiteEnemyPawn => p.Color == enemyColor && p.Type == PieceType.Pawn,
                        TacticalCardEffect.SnipeMajorMinor => p.Color == enemyColor && (p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight),
                        TacticalCardEffect.MeteorStrike => p.Color == enemyColor && (p.Type is not PieceType.King and not PieceType.Queen),
                        TacticalCardEffect.AllySwap => p.Color == casterColor && p.Type != PieceType.King,
                        TacticalCardEffect.RoyalSwitch => p.Color == casterColor && p.Type == PieceType.Rook && BoardAnalyzer.FindKingPosition(board, casterColor) != null,
                        TacticalCardEffect.KnightLeap => p.Color == casterColor && (p.Type is PieceType.Rook or PieceType.Bishop),
                        TacticalCardEffect.PawnSprint => p.Color == casterColor && p.Type == PieceType.Pawn && CanPawnSprintTwo(board, r, c, casterColor),
                        TacticalCardEffect.RetreatMinorPiece => p.Color == casterColor && (p.Type is PieceType.Knight or PieceType.Bishop) && IsInEnemyHalf(r, casterColor) && HasFreeBackRankSquare(board, casterColor),
                        TacticalCardEffect.AdjacentStrike => p.Color == enemyColor && p.Type == PieceType.Pawn && HasAdjacentAllyMinor(board, r, c, casterColor),
                        _ => false
                    };

                    if (valid)
                        results.Add(pos);
                }
            }

            return results;
        }

        public static List<Position> GetSecondStepTargetSquares(
            BoardState board,
            PieceColor casterColor,
            TacticalCard card,
            Position firstTarget)
        {
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var results = new List<Position>();

            if (card.Effect == TacticalCardEffect.AllySwap)
            {
                for (int r = 0; r < 8; r++)
                {
                    for (int c = 0; c < 8; c++)
                    {
                        var pos = new Position(r, c);
                        if (pos == firstTarget) continue;
                        var p = board.GetPieceAt(pos);
                        if(p != null && p.Color == casterColor && p.Type != PieceType.King && CanSwap(board, firstTarget, pos))
                            results.Add(pos);
                    }
                }
            }
            else if (card.Effect == TacticalCardEffect.KnightLeap)
            {
                var (r, c) = BoardAnalyzer.ResolveCoords(firstTarget);
                int[,] jumps = { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
                for (int i = 0; i < 8; i++)
                {
                    int nr = r + jumps[i, 0];
                    int nc = c + jumps[i, 1];
                    if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                    var target = new Position(nr, nc);
                    var occupant = board.GetPieceAt(target);
                    if (occupant == null || (occupant.Color == enemyColor && occupant.Type != PieceType.King))
                    {
                        results.Add(target);
                    }
                }
            }

            return results;
        }

        public static CardExecutionResult ExecuteTargetedCard(
            BoardState board,
            PieceColor casterColor,
            TacticalCard card,
            Position targetPos,
            Position? firstTargetPos = null)
        {
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;

            switch (card.Effect)
            {
                case TacticalCardEffect.InstantQueen:
                    board.SetPieceAt(targetPos, new Queen(casterColor, targetPos));
                    return new CardExecutionResult { Success = true, Description = "Kích hoạt [Phong Hậu Tức Thì]: Tốt thăng cấp thành Hậu!" };

                case TacticalCardEffect.PromoteToRook:
                    board.SetPieceAt(targetPos, new Rook(casterColor, targetPos));
                    return new CardExecutionResult { Success = true, Description = "Kích hoạt [Thăng Cấp Chiến Xa]: Tốt thăng cấp thành Xe!" };

                case TacticalCardEffect.SmiteEnemyPawn:
                    board.SetPieceAt(targetPos, null!);
                    return new CardExecutionResult { Success = true, CapturedPiece = PieceType.Pawn, Description = "Kích hoạt [Tia Chớp Tiêu Diệt]: Tiêu diệt 1 Tốt đối thủ!" };

                case TacticalCardEffect.SnipeMajorMinor:
                case TacticalCardEffect.MeteorStrike:
                    {
                        var victim = board.GetPieceAt(targetPos);
                        board.SetPieceAt(targetPos, null!);
                        return new CardExecutionResult
                        {
                            Success = true,
                            CapturedPiece = victim?.Type,
                            Description = $"Kích hoạt [{card.Name}]: Tiêu diệt quân mục tiêu!"
                        };
                    }

                case TacticalCardEffect.AdjacentStrike:
                    board.SetPieceAt(targetPos, null!);
                    return new CardExecutionResult { Success = true, CapturedPiece = PieceType.Pawn, Description = "Kích hoạt [Xung Kích Cận Chiến]: Tiêu diệt Tốt áp sát!" };

                case TacticalCardEffect.RetreatMinorPiece:
                    {
                        var piece = board.GetPieceAt(targetPos);
                        int homeRow = casterColor == PieceColor.White ? 7 : 0;
                        int[] colOrder = { 1, 2, 5, 6, 0, 3, 4, 7 };
                        foreach (int c in colOrder)
                        {
                            var homePos = new Position(homeRow, c);
                            if (board.GetPieceAt(homePos) == null && piece != null)
                            {
                                board.SetPieceAt(targetPos, null!);
                                board.SetPieceAt(homePos, BoardAnalyzer.ClonePieceAt(piece, homePos));
                                break;
                            }
                        }
                        return new CardExecutionResult { Success = true, Description = "Kích hoạt [Tái Triển Khai]: Rút quân về tuyến sau an toàn!" };
                    }

                case TacticalCardEffect.RoyalSwitch:
                    {
                        var kingPos = BoardAnalyzer.FindKingPosition(board, casterColor);
                        if (kingPos != null)
                        {
                            var king = board.GetPieceAt(kingPos);
                            var rook = board.GetPieceAt(targetPos);
                            if (king != null && rook != null)
                            {
                                board.SetPieceAt(kingPos, BoardAnalyzer.ClonePieceAt(rook, kingPos));
                                board.SetPieceAt(targetPos, BoardAnalyzer.ClonePieceAt(king, targetPos));
                            }
                        }
                        return new CardExecutionResult { Success = true, Description = "Kích hoạt [Dịch Chuyển Hoàng Gia]: Hoán đổi Vua và Xe!" };
                    }

                case TacticalCardEffect.PawnSprint:
                    {
                        var (r, c) = BoardAnalyzer.ResolveCoords(targetPos);
                        int dir = casterColor == PieceColor.White ? -1 : 1;
                        var dest = new Position(r + dir * 2, c);
                        board.SetPieceAt(targetPos, null!);
                        board.SetPieceAt(dest, new Pawn(casterColor, dest));
                        return new CardExecutionResult { Success = true, Description = "Kích hoạt [Bước Nhảy Linh Hoạt]: Tốt tiến thẳng 2 ô!" };
                    }

                case TacticalCardEffect.AllySwap:
                    if (firstTargetPos != null)
                    {
                        var p1 = board.GetPieceAt(firstTargetPos);
                        var p2 = board.GetPieceAt(targetPos);
                        if (p1 != null && p2 != null)
                        {
                            board.SetPieceAt(firstTargetPos, BoardAnalyzer.ClonePieceAt(p2, firstTargetPos));
                            board.SetPieceAt(targetPos, BoardAnalyzer.ClonePieceAt(p1, targetPos));
                        }
                        return new CardExecutionResult { Success = true, Description = "Kích hoạt [Hoán Đổi Vị Trí]: Đổi chỗ 2 quân đồng minh!" };
                    }
                    return new CardExecutionResult { Success = false };

                case TacticalCardEffect.KnightLeap:
                    if (firstTargetPos != null)
                    {
                        var mover = board.GetPieceAt(firstTargetPos);
                        var captured = board.GetPieceAt(targetPos);
                        PieceType? capType = (captured != null && captured.Color == enemyColor) ? captured.Type : null;
                        if (mover != null)
                        {
                            board.SetPieceAt(firstTargetPos, null!);
                            board.SetPieceAt(targetPos, BoardAnalyzer.ClonePieceAt(mover, targetPos));
                        }
                        return new CardExecutionResult
                        {
                            Success = true,
                            CapturedPiece = capType,
                            Description = "Kích hoạt [Bước Nhảy Kỵ Sĩ]: Dịch chuyển quân hình chữ L!"
                        };
                    }
                    return new CardExecutionResult { Success = false };

                default:
                    return new CardExecutionResult { Success = false };
            }
        }

        // ==================== LOGIC BOT ĐÁNH GIÁ & DÙNG THẺ ====================
        public static int ScoreCardUsabilityForColor(BoardState board, PieceColor side, TacticalCard card)
        {
            PieceColor enemy = side == PieceColor.White ? PieceColor.Black : PieceColor.White;
            bool hasOwnPawns = HasPiece(board, side, PieceType.Pawn);
            bool hasEnemyPawns = HasPiece(board, enemy, PieceType.Pawn);
            bool hasEnemyMinorOrRook = HasPiece(board, enemy, PieceType.Rook)
                                    || HasPiece(board, enemy, PieceType.Bishop)
                                    || HasPiece(board, enemy, PieceType.Knight);

            return card.Effect switch
            {
                TacticalCardEffect.InstantQueen => hasOwnPawns ? 100 : 10,
                TacticalCardEffect.SummonQueen => HasFreeBackRankSquare(board, side) ? 95 : 15,
                TacticalCardEffect.MeteorStrike => hasEnemyMinorOrRook || hasEnemyPawns ? 90 : 10,
                TacticalCardEffect.DoubleTurn => 85,
                TacticalCardEffect.SnipeMajorMinor => hasEnemyMinorOrRook ? 88 : 10,
                TacticalCardEffect.PromoteToRook => hasOwnPawns ? 82 : 10,
                TacticalCardEffect.SummonRook => HasFreeBackRankSquare(board, side) ? 80 : 15,
                TacticalCardEffect.SmiteEnemyPawn => hasEnemyPawns ? 75 : 10,
                TacticalCardEffect.ReviveMinorPiece => HasFreeBackRankSquare(board, side) ? 72 : 15,
                TacticalCardEffect.RevivePawn => HasFreePawnRowSquare(board, side) ? 70 : 15,
                _ => 45
            };
        }

        public static bool ShouldBotHoldCardForBetterMoment(int botCardHeldTurns, int totalPliesCount, int materialDiff)
        {
            int urgency = 38;
            if (botCardHeldTurns <= 1) urgency -= 24;
            else urgency += Math.Min(32, botCardHeldTurns * 10);

            if (materialDiff <= -2) urgency += 24;
            else if (materialDiff >= 3) urgency -= 12;

            if (totalPliesCount % 20 >= 16) urgency += 35;

            int roll = Random.Shared.Next(100);
            return roll >= Math.Clamp(urgency, 14, 92);
        }

        public static bool TryActivateBotHeldCard(
            BoardState board,
            PieceColor botColor,
            string botName,
            TacticalCard card,
            int botCardHeldTurns,
            int totalPliesCount,
            int materialDiff,
            out CardExecutionResult result)
        {
            result = new CardExecutionResult { Success = false };
            if (ShouldBotHoldCardForBetterMoment(botCardHeldTurns, totalPliesCount, materialDiff))
                return false;

            PieceColor enemyColor = botColor == PieceColor.White ? PieceColor.Black : PieceColor.White;

            switch (card.Effect)
            {
                case TacticalCardEffect.DoubleTurn:
                    result = new CardExecutionResult
                    {
                        Success = true,
                        GrantsExtraTurn = true,
                        Description = $"{botName} kích hoạt Lượt Đi Kép (đi 2 nước liên tiếp)!"
                    };
                    return true;

                case TacticalCardEffect.RevivePawn:
                    if (TrySpawnPieceForColor(board, botColor, PieceType.Pawn))
                    {
                        result = new CardExecutionResult { Success = true, Description = $"{botName} triệu hồi thêm 1 quân Tốt!" };
                        return true;
                    }
                    return false;

                case TacticalCardEffect.ReviveMinorPiece:
                    {
                        PieceType spawnType = Random.Shared.Next(2) == 0 ? PieceType.Knight : PieceType.Bishop;
                        if (TrySpawnPieceForColor(board, botColor, spawnType))
                        {
                            result = new CardExecutionResult
                            {
                                Success = true,
                                Description = $"{botName} hồi sinh thêm 1 {(spawnType == PieceType.Knight ? "Mã" : "Tượng")}!"
                            };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.SummonRook:
                    if (TrySpawnPieceForColor(board, botColor, PieceType.Rook))
                    {
                        result = new CardExecutionResult { Success = true, Description = $"{botName} triệu hồi thêm 1 quân Xe!" };
                        return true;
                    }
                    return false;

                case TacticalCardEffect.SummonQueen:
                    if (TrySpawnPieceForColor(board, botColor, PieceType.Queen))
                    {
                        result = new CardExecutionResult { Success = true, Description = $"{botName} triệu hồi thêm 1 quân Hậu!" };
                        return true;
                    }
                    return false;

                case TacticalCardEffect.InstantQueen:
                    {
                        var pawnPos = FindBestPawnToPromote(board, botColor);
                        if (pawnPos != null)
                        {
                            board.SetPieceAt(pawnPos, new Queen(botColor, pawnPos));
                            result = new CardExecutionResult { Success = true, Description = $"{botName} phong cấp Tốt thành Hậu ngay lập tức!" };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.PromoteToRook:
                    {
                        var pawnPos = FindBestPawnToPromote(board, botColor);
                        if (pawnPos != null)
                        {
                            board.SetPieceAt(pawnPos, new Rook(botColor, pawnPos));
                            result = new CardExecutionResult { Success = true, Description = $"{botName} phong cấp Tốt thành Xe ngay lập tức!" };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.SmiteEnemyPawn:
                    {
                        var targetPawn = FindHighestValueTarget(board, enemyColor, p => p.Type == PieceType.Pawn);
                        if (targetPawn != null)
                        {
                            board.SetPieceAt(targetPawn, null!);
                            result = new CardExecutionResult
                            {
                                Success = true,
                                CapturedPiece = PieceType.Pawn,
                                Description = $"{botName} tiêu diệt 1 quân Tốt của bạn!"
                            };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.SnipeMajorMinor:
                    {
                        var target = FindHighestValueTarget(board, enemyColor, p => p.Type is PieceType.Rook or PieceType.Bishop or PieceType.Knight);
                        if (target != null)
                        {
                            var victim = board.GetPieceAt(target);
                            board.SetPieceAt(target, null!);
                            result = new CardExecutionResult
                            {
                                Success = true,
                                CapturedPiece = victim?.Type,
                                Description = $"{botName} ám sát 1 quân chủ lực của bạn!"
                            };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.MeteorStrike:
                    {
                        var target = FindHighestValueTarget(board, enemyColor, p => p.Type is not PieceType.King and not PieceType.Queen);
                        if (target != null)
                        {
                            var victim = board.GetPieceAt(target);
                            board.SetPieceAt(target, null!);
                            result = new CardExecutionResult
                            {
                                Success = true,
                                CapturedPiece = victim?.Type,
                                Description = $"{botName} gọi thiên thạch tiêu diệt 1 quân của bạn!"
                            };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.AdjacentStrike:
                    {
                        var target = FindAdjacentEnemyPawnForColor(board, botColor, enemyColor);
                        if (target != null)
                        {
                            board.SetPieceAt(target, null!);
                            result = new CardExecutionResult
                            {
                                Success = true,
                                CapturedPiece = PieceType.Pawn,
                                Description = $"{botName} tiêu diệt Tốt áp sát Mã/Tượng!"
                            };
                            return true;
                        }
                        return false;
                    }

                case TacticalCardEffect.PawnSprint:
                    if (TryExecutePawnSprintForColor(board, botColor))
                    {
                        result = new CardExecutionResult { Success = true, Description = $"{botName} đẩy 1 quân Tốt tiến thẳng 2 ô!" };
                        return true;
                    }
                    return false;

                case TacticalCardEffect.RetreatMinorPiece:
                    if (TryExecuteRetreatMinorForColor(board, botColor))
                    {
                        result = new CardExecutionResult { Success = true, Description = $"{botName} rút 1 quân nhẹ về tuyến sau!" };
                        return true;
                    }
                    return false;

                case TacticalCardEffect.RoyalSwitch:
                    {
                        var kingPos = BoardAnalyzer.FindKingPosition(board, botColor);
                        var rookPos = FindHighestValueTarget(board, botColor, p => p.Type == PieceType.Rook);
                        if (kingPos != null && rookPos != null)
                        {
                            var k = board.GetPieceAt(kingPos);
                            var rk = board.GetPieceAt(rookPos);
                            if (k != null && rk != null)
                            {
                                board.SetPieceAt(kingPos, BoardAnalyzer.ClonePieceAt(rk, kingPos));
                                board.SetPieceAt(rookPos, BoardAnalyzer.ClonePieceAt(k, rookPos));
                                result = new CardExecutionResult { Success = true, Description = $"{botName} hoán đổi vị trí Vua và Xe!" };
                                return true;
                            }
                        }
                        return false;
                    }

                case TacticalCardEffect.KnightLeap:
                    if (TryExecuteKnightLeapForColor(board, botColor, enemyColor, out PieceType? captured))
                    {
                        result = new CardExecutionResult
                        {
                            Success = true,
                            CapturedPiece = captured,
                            Description = $"{botName} dùng Bước Nhảy Kỵ Sĩ dịch chuyển quân!"
                        };
                        return true;
                    }
                    return false;

                case TacticalCardEffect.AllySwap:
                    if (TryExecuteAllySwapForColor(board, botColor))
                    {
                        result = new CardExecutionResult { Success = true, Description = $"{botName} hoán đổi vị trí 2 quân đồng minh!" };
                        return true;
                    }
                    return false;

                default:
                    return false;
            }
        }

        // Tốt không được đứng ở hàng đầu hoặc hàng cuối, nên không đổi chỗ Tốt vào đó
        private static bool CanSwap(BoardState board, Position a, Position b)
        {
            bool pawnAtA = board.GetPieceAt(a)?.Type == PieceType.Pawn;
            bool pawnAtB = board.GetPieceAt(b)?.Type == PieceType.Pawn;

            if (pawnAtA && b.Row is 0 or 7) return false;   // Tốt ở a sẽ sang b
            if (pawnAtB && a.Row is 0 or 7) return false;   // Tốt ở b sẽ sang a
            return true;
        }
        private static bool IsInEnemyHalf(int r, PieceColor casterColor) =>
            casterColor == PieceColor.White ? r <= 3 : r >= 4;

        private static bool HasAdjacentAllyMinor(BoardState board, int r, int c, PieceColor casterColor)
        {
            for (int dr = -1; dr <= 1; dr++)
            {
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = r + dr;
                    int nc = c + dc;
                    if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                    var ally = board.GetPieceAt(new Position(nr, nc));
                    if (ally != null && ally.Color == casterColor && (ally.Type is PieceType.Knight or PieceType.Bishop))
                        return true;
                }
            }
            return false;
        }

        private static bool CanPawnSprintTwo(BoardState board, int r, int c, PieceColor casterColor)
        {
            int dir = casterColor == PieceColor.White ? -1 : 1;
            int r1 = r + dir;
            int r2 = r + dir * 2;
            if(r2 < 1 || r2 > 6) return false;   // không cho Tốt nhảy vào hàng cuối
            return board.GetPieceAt(new Position(r1, c)) == null
                && board.GetPieceAt(new Position(r2, c)) == null;
        }

        private static bool HasPiece(BoardState board, PieceColor color, PieceType type)
        {
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                {
                    var p = board.GetPieceAt(new Position(r, c));
                    if (p != null && p.Color == color && p.Type == type) return true;
                }
            return false;
        }

        private static bool HasFreeBackRankSquare(BoardState board, PieceColor color)
        {
            int backRow = color == PieceColor.White ? 7 : 0;
            for (int c = 0; c < 8; c++)
                if (board.GetPieceAt(new Position(backRow, c)) == null) return true;
            return false;
        }

        private static bool HasFreePawnRowSquare(BoardState board, PieceColor color)
        {
            int pawnRow = color == PieceColor.White ? 6 : 1;
            for (int c = 0; c < 8; c++)
                if (board.GetPieceAt(new Position(pawnRow, c)) == null) return true;
            return false;
        }

        private static bool TrySpawnPieceForColor(BoardState board, PieceColor color, PieceType type)
        {
            int targetRow = (type == PieceType.Pawn)
                ? (color == PieceColor.White ? 6 : 1)
                : (color == PieceColor.White ? 7 : 0);

            int[] colOrder = { 3, 4, 2, 5, 1, 6, 0, 7 };
            foreach (int c in colOrder)
            {
                var pos = new Position(targetRow, c);
                if (board.GetPieceAt(pos) == null)
                {
                    ChessPiece newPiece = type switch
                    {
                        PieceType.Queen => new Queen(color, pos),
                        PieceType.Rook => new Rook(color, pos),
                        PieceType.Knight => new Knight(color, pos),
                        PieceType.Bishop => new Bishop(color, pos),
                        _ => new Pawn(color, pos)
                    };
                    newPiece.HasMoved = true;   // quân triệu hồi coi như đã đi -> Xe này không được nhập thành
                    board.SetPieceAt(pos, newPiece);
                    return true;
                }
            }
            return false;
        }

        private static Position? FindBestPawnToPromote(BoardState board, PieceColor color)
        {
            Position? best = null;
            int bestAdvance = -1;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p != null && p.Color == color && p.Type == PieceType.Pawn)
                    {
                        int advance = color == PieceColor.White ? (7 - r) : r;
                        if (advance > bestAdvance)
                        {
                            bestAdvance = advance;
                            best = pos;
                        }
                    }
                }
            }
            return best;
        }

        private static Position? FindHighestValueTarget(BoardState board, PieceColor targetColor, Func<ChessPiece, bool> predicate)
        {
            Position? best = null;
            int bestScore = -1;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p != null && p.Color == targetColor && predicate(p))
                    {
                        int advanceBonus = targetColor == PieceColor.White ? (7 - r) : r;
                        int score = BoardAnalyzer.GetPiecePoint(p.Type) * 10 + advanceBonus;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = pos;
                        }
                    }
                }
            }
            return best;
        }

        private static Position? FindAdjacentEnemyPawnForColor(BoardState board, PieceColor allyColor, PieceColor enemyColor)
        {
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p == null || p.Color != enemyColor || p.Type != PieceType.Pawn) continue;

                    for (int dr = -1; dr <= 1; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (dr == 0 && dc == 0) continue;
                            int nr = r + dr, nc = c + dc;
                            if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                            var ally = board.GetPieceAt(new Position(nr, nc));
                            if (ally != null && ally.Color == allyColor && (ally.Type is PieceType.Knight or PieceType.Bishop))
                                return pos;
                        }
                    }
                }
            }
            return null;
        }

        private static bool TryExecutePawnSprintForColor(BoardState board, PieceColor color)
        {
            int dir = color == PieceColor.White ? -1 : 1;
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p == null || p.Color != color || p.Type != PieceType.Pawn) continue;
                    int r1 = r + dir, r2 = r + dir * 2;
                    if (r2 < 1 || r2 > 6) continue;   // không cho Tốt nhảy vào hàng cuối
                    if (board.GetPieceAt(new Position(r1, c)) == null && board.GetPieceAt(new Position(r2, c)) == null)
                    {
                        var dest = new Position(r2, c);
                        board.SetPieceAt(pos, null!);
                        board.SetPieceAt(dest, new Pawn(color, dest));
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool TryExecuteRetreatMinorForColor(BoardState board, PieceColor color)
        {
            int homeRow = color == PieceColor.White ? 7 : 0;
            int[] colOrder = { 1, 2, 5, 6, 0, 3, 4, 7 };
            Position? freeHome = null;
            foreach (int c in colOrder)
            {
                var hp = new Position(homeRow, c);
                if (board.GetPieceAt(hp) == null)
                {
                    freeHome = hp;
                    break;
                }
            }
            if (freeHome == null) return false;

            for (int r = 0; r < 8; r++)
            {
                if (!IsInEnemyHalf(r, color)) continue;
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p != null && p.Color == color && (p.Type is PieceType.Knight or PieceType.Bishop))
                    {
                        board.SetPieceAt(pos, null!);
                        board.SetPieceAt(freeHome, BoardAnalyzer.ClonePieceAt(p, freeHome));
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool TryExecuteKnightLeapForColor(BoardState board, PieceColor color, PieceColor enemyColor, out PieceType? captured)
        {
            captured = null;
            int[,] jumps = { { -2, -1 }, { -2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 }, { 2, -1 }, { 2, 1 } };
            Position? bestFrom = null;
            Position? bestTo = null;
            int bestVal = -1;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var from = new Position(r, c);
                    var p = board.GetPieceAt(from);
                    if (p == null || p.Color != color || (p.Type is not PieceType.Rook and not PieceType.Bishop)) continue;

                    for (int i = 0; i < 8; i++)
                    {
                        int nr = r + jumps[i, 0], nc = c + jumps[i, 1];
                        if (nr < 0 || nr > 7 || nc < 0 || nc > 7) continue;
                        var to = new Position(nr, nc);
                        var occ = board.GetPieceAt(to);
                        if (occ == null)
                        {
                            if (bestVal < 1)
                            {
                                bestVal = 1;
                                bestFrom = from;
                                bestTo = to;
                            }
                        }
                        else if (occ.Color == enemyColor && occ.Type != PieceType.King)
                        {
                            int val = 10 + BoardAnalyzer.GetPiecePoint(occ.Type);
                            if (val > bestVal)
                            {
                                bestVal = val;
                                bestFrom = from;
                                bestTo = to;
                            }
                        }
                    }
                }
            }

            if (bestFrom != null && bestTo != null)
            {
                var mover = board.GetPieceAt(bestFrom);
                var cap = board.GetPieceAt(bestTo);
                if (cap != null && cap.Color == enemyColor)
                    captured = cap.Type;
                if (mover != null)
                {
                    board.SetPieceAt(bestFrom, null!);
                    board.SetPieceAt(bestTo, BoardAnalyzer.ClonePieceAt(mover, bestTo));
                    return true;
                }
            }
            return false;
        }

        private static bool TryExecuteAllySwapForColor(BoardState board, PieceColor color)
        {
            var allies = new List<(Position pos, ChessPiece piece)>();
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var pos = new Position(r, c);
                    var p = board.GetPieceAt(pos);
                    if (p != null && p.Color == color && p.Type != PieceType.King)
                        allies.Add((pos, p));
                }
            }
            if (allies.Count < 2) return false;

            var first = allies[Random.Shared.Next(allies.Count)];
            var second = allies.FirstOrDefault(a => a.pos != first.pos && a.piece.Type != first.piece.Type);
            if (second.piece == null) second = allies.First(a => a.pos != first.pos);

            board.SetPieceAt(first.pos, BoardAnalyzer.ClonePieceAt(second.piece, first.pos));
            board.SetPieceAt(second.pos, BoardAnalyzer.ClonePieceAt(first.piece, second.pos));
            return true;
        }
    }
}
