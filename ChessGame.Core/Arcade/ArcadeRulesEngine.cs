using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade
{
    public static class ArcadeRulesEngine
    {
        private static bool SamePos(Position a, Position b) => a.Row == b.Row && a.Col == b.Col;
        private static bool InBounds(int r, int c) => r is >= 0 and <= 7 && c is >= 0 and <= 7;

        private static bool IsHardBlockedSquare(Position pos, ArcadeMatchManager match)
        {
            return match.ZoneEffects.Any(z =>
                z.Type is (ZoneEffectType.Barricade or ZoneEffectType.SealedZone) &&
                z.Squares.Any(s => SamePos(s, pos)));
        }

        private static bool IsFogBlockedFor(Position pos, PieceColor moverColor, ArcadeMatchManager match)
        {
            return match.ZoneEffects.Any(z =>
                z.Type == ZoneEffectType.Fog &&
                z.OwnerColor != moverColor &&
                z.Squares.Any(s => SamePos(s, pos)));
        }

        private static bool IsEnemyProtected(ChessPiece? target, PieceColor moverColor)
        {
            return target != null && target.Color != moverColor &&
                   (target.Buffs.HasShield || target.Buffs.HasHolyShield);
        }

        /// <summary>
        /// Tính danh sách nước đi hợp lệ cuối cùng cho 1 quân cờ trong Chế độ Giải trí.
        /// Truyền vào danh sách nước đi hợp lệ chuẩn (baseLegalMoves) từ RuleEngine.
        /// </summary>
        public static List<Position> GetArcadeLegalMoves(
            BoardState board,
            ChessPiece piece,
            List<Position> baseLegalMoves,
            ArcadeMatchManager match,
            bool isExecutingSubMove = false)
        {
            var playerState = match.GetPlayerState(piece.Color);

            // 1. Thẻ Khiêu Khích (C3_09): Bắt buộc đi đúng quân bị chỉ định (nếu quân đó còn nước đi)
            if (playerState.ForcedPiecePosition != null && !SamePos(piece.CurrentPosition, playerState.ForcedPiecePosition))
            {
                var forcedPiece = board.GetPieceAt(playerState.ForcedPiecePosition);
                if (forcedPiece != null && forcedPiece.Color == piece.Color && !forcedPiece.Buffs.IsFrozen)
                    return new List<Position>();
            }

            // 2. Quân đang bị Đóng Băng -> không thể di chuyển
            if (piece.Buffs.IsFrozen)
                return new List<Position>();

            var candidates = new List<Position>();

            // 3. Lọc danh sách nước đi cơ bản theo debuff và hiệu ứng vùng
            foreach (var dest in baseLegalMoves)
            {
                if (IsHardBlockedSquare(dest, match) || IsFogBlockedFor(dest, piece.Color, match))
                    continue;

                if (IsPathBlockedByHardZone(piece, dest, match))
                    continue;

                var target = board.GetPieceAt(dest);
                if (IsEnemyProtected(target, piece.Color))
                    continue;

                if (piece.Buffs.IsDisarmed && target != null && target.Color != piece.Color)
                    continue;

                if (piece.Buffs.IsDiagonalLocked &&
                    dest.Row != piece.CurrentPosition.Row &&
                    dest.Col != piece.CurrentPosition.Col)
                    continue;

                AddUnique(candidates, dest);
            }

            // 4. Bổ sung nước đi đặc biệt từ các thẻ buff 1 lượt
            AddBuffedMoves(board, piece, candidates, match);

            // 5. Lọc lại lần cuối: đảm bảo không tự lộ chiếu Vua và tuân thủ luật Nước Đi Kép
            var enemyColor = piece.Color == PieceColor.White ? PieceColor.Black : PieceColor.White;
            var finalMoves = new List<Position>();

            foreach (var dest in candidates)
            {
                if (IsHardBlockedSquare(dest, match) || IsFogBlockedFor(dest, piece.Color, match))
                    continue;

                var captured = board.GetPieceAt(dest);
                if (captured != null && captured.Color == piece.Color)
                    continue;
                if (IsEnemyProtected(captured, piece.Color))
                    continue;

                // Nước phụ của thẻ Nước Đi Kép (C4_03): cấm ăn quân và cấm chiếu Vua địch
                if (isExecutingSubMove && captured != null)
                    continue;

                var origPos = piece.CurrentPosition;
                board.SetPieceAt(origPos, null);
                board.SetPieceAt(dest, piece);
                piece.CurrentPosition = dest;

                bool ownKingInCheck = RuleEngine.IsKingInCheck(board, piece.Color);
                bool enemyKingInCheck = isExecutingSubMove && RuleEngine.IsKingInCheck(board, enemyColor);

                board.SetPieceAt(dest, captured);
                board.SetPieceAt(origPos, piece);
                piece.CurrentPosition = origPos;

                if (!ownKingInCheck && !enemyKingInCheck)
                    AddUnique(finalMoves, dest);
            }

            return finalMoves;
        }

        private static bool IsPathBlockedByHardZone(ChessPiece piece, Position dest, ArcadeMatchManager match)
        {
            if (piece.Type is not (PieceType.Rook or PieceType.Bishop or PieceType.Queen))
                return false;

            int dr = Math.Sign(dest.Row - piece.CurrentPosition.Row);
            int dc = Math.Sign(dest.Col - piece.CurrentPosition.Col);
            int r = piece.CurrentPosition.Row + dr;
            int c = piece.CurrentPosition.Col + dc;

            while (r != dest.Row || c != dest.Col)
            {
                if (IsHardBlockedSquare(new Position(r, c), match))
                    return true;
                r += dr;
                c += dc;
            }
            return false;
        }

        private static void AddBuffedMoves(BoardState board, ChessPiece piece, List<Position> candidates, ArcadeMatchManager match)
        {
            int r0 = piece.CurrentPosition.Row;
            int c0 = piece.CurrentPosition.Col;
            int forward = piece.Color == PieceColor.White ? -1 : 1;

            switch (piece.Buffs.ActiveMoveBuff)
            {
                case OneTurnMoveBuff.PawnDiagonalEmpty: // C1_07: Lách Chéo (vào ô trống, không tự phong cấp)
                    {
                        int nr = r0 + forward;
                        int promoRow = piece.Color == PieceColor.White ? 0 : 7;
                        if (nr != promoRow && InBounds(nr, c0))
                        {
                            foreach (int dc in new[] { -1, 1 })
                            {
                                int nc = c0 + dc;
                                if (InBounds(nr, nc) && board.GetPieceAt(new Position(nr, nc)) == null)
                                    AddUnique(candidates, new Position(nr, nc));
                            }
                        }
                        break;
                    }

                case OneTurnMoveBuff.PawnForwardCapture: // C1_09: Đâm Thẳng (ăn thẳng 1 ô phía trước)
                    {
                        if (piece.Buffs.IsDisarmed) break;
                        int nr = r0 + forward;
                        if (InBounds(nr, c0))
                        {
                            var target = board.GetPieceAt(new Position(nr, c0));
                            if (target != null && target.Color != piece.Color && target.Type != PieceType.King && !IsEnemyProtected(target, piece.Color))
                                AddUnique(candidates, new Position(nr, c0));
                        }
                        break;
                    }

                case OneTurnMoveBuff.KnightOrthoStep: // C1_10: Vũ Điệu Mã (đi thẳng 1 ô trống)
                    {
                        int[] d = { -1, 1 };
                        foreach (int step in d)
                        {
                            if (InBounds(r0 + step, c0) && board.GetPieceAt(new Position(r0 + step, c0)) == null)
                                AddUnique(candidates, new Position(r0 + step, c0));
                            if (InBounds(r0, c0 + step) && board.GetPieceAt(new Position(r0, c0 + step)) == null)
                                AddUnique(candidates, new Position(r0, c0 + step));
                        }
                        break;
                    }

                case OneTurnMoveBuff.KnightExtendedL: // C2_04: Mã Nhảy Xa (3x1)
                    {
                        int[,] deltas = { { -3, -1 }, { -3, 1 }, { 3, -1 }, { 3, 1 }, { -1, -3 }, { -1, 3 }, { 1, -3 }, { 1, 3 } };
                        for (int i = 0; i < 8; i++)
                        {
                            int nr = r0 + deltas[i, 0], nc = c0 + deltas[i, 1];
                            if (!InBounds(nr, nc)) continue;
                            var t = board.GetPieceAt(new Position(nr, nc));
                            if (t == null || (t.Color != piece.Color && !piece.Buffs.IsDisarmed && !IsEnemyProtected(t, piece.Color)))
                                AddUnique(candidates, new Position(nr, nc));
                        }
                        break;
                    }

                case OneTurnMoveBuff.BishopPhase: // C2_05: Tượng Xuyên Thấu (nhảy qua tối đa 1 quân cản)
                    {
                        if (piece.Buffs.IsDiagonalLocked) break;
                        int[,] dirs = { { -1, -1 }, { -1, 1 }, { 1, -1 }, { 1, 1 } };
                        for (int i = 0; i < 4; i++)
                        {
                            int jumped = 0;
                            int nr = r0 + dirs[i, 0], nc = c0 + dirs[i, 1];
                            while (InBounds(nr, nc))
                            {
                                var pos = new Position(nr, nc);
                                if (IsHardBlockedSquare(pos, match)) break;
                                var t = board.GetPieceAt(pos);
                                if (t == null)
                                {
                                    AddUnique(candidates, pos);
                                }
                                else
                                {
                                    if (jumped == 0)
                                    {
                                        jumped++; // Nhảy qua quân cản đầu tiên, không ăn quân này
                                    }
                                    else
                                    {
                                        if (t.Color != piece.Color && !piece.Buffs.IsDisarmed && !IsEnemyProtected(t, piece.Color))
                                            AddUnique(candidates, pos);
                                        break;
                                    }
                                }
                                nr += dirs[i, 0];
                                nc += dirs[i, 1];
                            }
                        }
                        break;
                    }

                case OneTurnMoveBuff.RookDiagStep: // C1_12: Xe Nhích Bước (đi chéo 1 ô trống)
                    {
                        if (piece.Buffs.IsDiagonalLocked) break;
                        int[,] dirs = { { -1, -1 }, { -1, 1 }, { 1, -1 }, { 1, 1 } };
                        for (int i = 0; i < 4; i++)
                        {
                            int nr = r0 + dirs[i, 0], nc = c0 + dirs[i, 1];
                            if (InBounds(nr, nc) && board.GetPieceAt(new Position(nr, nc)) == null)
                                AddUnique(candidates, new Position(nr, nc));
                        }
                        break;
                    }

                case OneTurnMoveBuff.RookJumpPawn: // C2_06: Xe Xung Kích (nhảy qua 1 Tốt đồng minh)
                    {
                        int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
                        for (int i = 0; i < 4; i++)
                        {
                            bool jumpedAllyPawn = false;
                            int nr = r0 + dirs[i, 0], nc = c0 + dirs[i, 1];
                            while (InBounds(nr, nc))
                            {
                                var pos = new Position(nr, nc);
                                if (IsHardBlockedSquare(pos, match)) break;
                                var t = board.GetPieceAt(pos);
                                if (t == null)
                                {
                                    AddUnique(candidates, pos);
                                }
                                else if (!jumpedAllyPawn && t.Color == piece.Color && t.Type == PieceType.Pawn)
                                {
                                    jumpedAllyPawn = true;
                                }
                                else
                                {
                                    if (jumpedAllyPawn && t.Color != piece.Color && !piece.Buffs.IsDisarmed && !IsEnemyProtected(t, piece.Color))
                                        AddUnique(candidates, pos);
                                    break;
                                }
                                nr += dirs[i, 0];
                                nc += dirs[i, 1];
                            }
                        }
                        break;
                    }

                case OneTurnMoveBuff.KingMarch2: // C2_08: Vua Hành Quân (đi thẳng tối đa 2 ô trống)
                    {
                        int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 } };
                        for (int i = 0; i < 4; i++)
                        {
                            int r1 = r0 + dirs[i, 0], c1 = c0 + dirs[i, 1];
                            int r2 = r0 + 2 * dirs[i, 0], c2 = c0 + 2 * dirs[i, 1];
                            if (InBounds(r1, c1) && InBounds(r2, c2) &&
                                board.GetPieceAt(new Position(r1, c1)) == null &&
                                board.GetPieceAt(new Position(r2, c2)) == null)
                            {
                                AddUnique(candidates, new Position(r2, c2));
                            }
                        }
                        break;
                    }

                case OneTurnMoveBuff.KingQueen3: // C4_07: Vua Xuất Chinh (đi như Hậu tối đa 3 ô trống)
                    {
                        int[,] dirs = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 }, { -1, -1 }, { -1, 1 }, { 1, -1 }, { 1, 1 } };
                        for (int i = 0; i < 8; i++)
                        {
                            if (piece.Buffs.IsDiagonalLocked && dirs[i, 0] != 0 && dirs[i, 1] != 0) continue;
                            for (int step = 1; step <= 3; step++)
                            {
                                int nr = r0 + step * dirs[i, 0], nc = c0 + step * dirs[i, 1];
                                if (!InBounds(nr, nc)) break;
                                var pos = new Position(nr, nc);
                                if (IsHardBlockedSquare(pos, match) || board.GetPieceAt(pos) != null) break;
                                AddUnique(candidates, pos);
                            }
                        }
                        break;
                    }

                case OneTurnMoveBuff.QueenKnightMove: // C3_08: Hậu Tàng Hình (nhảy chữ L như Mã)
                    {
                        int[,] deltas = { { -2, -1 }, { -2, 1 }, { 2, -1 }, { 2, 1 }, { -1, -2 }, { -1, 2 }, { 1, -2 }, { 1, 2 } };
                        for (int i = 0; i < 8; i++)
                        {
                            int nr = r0 + deltas[i, 0], nc = c0 + deltas[i, 1];
                            if (!InBounds(nr, nc)) continue;
                            var t = board.GetPieceAt(new Position(nr, nc));
                            if (t == null || (t.Color != piece.Color && !piece.Buffs.IsDisarmed && !IsEnemyProtected(t, piece.Color)))
                                AddUnique(candidates, new Position(nr, nc));
                        }
                        break;
                    }
            }
        }

        private static void AddUnique(List<Position> list, Position pos)
        {
            if (!list.Any(p => SamePos(p, pos)))
                list.Add(pos);
        }
    }
}