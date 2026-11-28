using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Arcade
{
    public class MovePostProcessResult
    {
        public bool KeepTurnForSubMove { get; set; }
        public bool ShouldOpenDraftPopup { get; set; }
        public bool CounterStrikeTriggered { get; set; }
        public bool FreezeTrapTriggered { get; set; }
    }

    public static class ArcadeMoveProcessor
    {
        public static bool IsExecutingSubMove { get; private set; } = false;

        /// <summary>
        /// Gọi ngay TRƯỚC khi cập nhật nước đi lên bàn cờ (để phục vụ thẻ Nghịch Đảo Thời Gian C4_06).
        /// </summary>
        public static void BeforeMove(BoardState board, ArcadeMatchManager match)
        {
            if (!IsExecutingSubMove)
                match.SaveSnapshotBeforeMove(board);
        }

        /// <summary>
        /// Gọi ngay SAU khi quân cờ đã di chuyển tới ô đích.
        /// </summary>
        public static MovePostProcessResult AfterMove(
            BoardState board,
            ChessPiece movedPiece,
            Position destination,
            ChessPiece? capturedPiece,
            ArcadeMatchManager match)
        {
            var result = new MovePostProcessResult();
            var playerState = match.GetPlayerState(movedPiece.Color);

            // 1. Ghi nhận quân bị ăn & kiểm tra ấn ký Phản Đòn (C4_08)
            if (capturedPiece != null)
            {
                match.RecordCapturedPiece(capturedPiece);
                if (capturedPiece.Buffs.HasCounterStrike)
                {
                    board.SetPieceAt(destination, null);
                    result.CounterStrikeTriggered = true;
                }
            }

            // 2. Kiểm tra kích hoạt Cạm Bẫy (C2_09) tại ô đích
            var trap = match.ZoneEffects.FirstOrDefault(z =>
                z.Type == ZoneEffectType.FreezeTrap &&
                z.OwnerColor != movedPiece.Color &&
                z.Squares.Any(s => s.Row == destination.Row && s.Col == destination.Col));

            if (trap != null)
            {
                if (movedPiece.Type != PieceType.King && !movedPiece.Buffs.HasHolyShield && board.GetPieceAt(destination) == movedPiece)
                {
                    movedPiece.Buffs.FrozenTurns = 1;
                    result.FreezeTrapTriggered = true;
                }
                match.ZoneEffects.Remove(trap);
            }

            // 3. Xử lý thẻ Nước Đi Kép (C4_03)
            if (playerState.HasPendingSubMove && !IsExecutingSubMove)
            {
                playerState.HasPendingSubMove = false;
                IsExecutingSubMove = true;
                result.KeepTurnForSubMove = true;
                return result; // Giữ nguyên lượt cho người chơi đi thêm 1 nước phụ
            }

            IsExecutingSubMove = false;

            // 4. Kết thúc nửa nước -> giảm thời hạn buff & kiểm tra mốc bốc 3 thẻ (20, 40, 60, 80)
            result.ShouldOpenDraftPopup = match.OnHalfMoveCompleted(board, movedPiece.Color);
            return result;
        }
    }
}