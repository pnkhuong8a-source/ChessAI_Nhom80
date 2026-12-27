using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Tests
{
    public class PlayerStateTests
    {
        private readonly PlayerState _player = new("An");

        [Fact]
        public void TakeExtraTurn_WorksOnlyOnce()
        {
            _player.HasExtraTurn = true;

            Assert.True(_player.TakeExtraTurn());
            Assert.False(_player.TakeExtraTurn());
        }

        [Fact]
        public void RestoreCaptured_ReplacesOldPiecesAndPoints()
        {
            _player.Capture(PieceType.Pawn);

            _player.RestoreCaptured(new[] { PieceType.Queen, PieceType.Knight });

            Assert.Equal(12, _player.CapturedPoints);   // Hậu 9 + Mã 3, không còn Tốt
        }

        [Fact]
        public void ResetMoves_ClearsCountsButKeepsHeldCard()
        {
            _player.HeldCard = new() { Name = "Thiên Thạch" };
            _player.CountMove();
            _player.Capture(PieceType.Rook);

            _player.ResetMoves();

            Assert.Equal((0, 0), (_player.MovesCount, _player.Captured.Count));
            Assert.NotNull(_player.HeldCard);
        }
    }
}
