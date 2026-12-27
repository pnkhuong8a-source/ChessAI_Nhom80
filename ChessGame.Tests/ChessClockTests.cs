using ChessGame.Core.Enums;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;

namespace ChessGame.Tests
{
    // Đồng hồ ván đấu và luật hết giờ
    public class ChessClockTests
    {
        [Fact]
        public void Tick_OnlyTakesTimeFromTheThinkingSide()
        {
            var clock = new ChessClock(initialMinutes: 3, incrementSeconds: 2);

            clock.Tick(PieceColor.Black);

            Assert.Equal((180, 179), (clock.WhiteSeconds, clock.BlackSeconds));
        }

        [Fact]
        public void Tick_ReportsTimeoutExactlyAtZeroAndNeverGoesNegative()
        {
            var clock = new ChessClock(5, 0);
            clock.Restore(whiteSeconds: 2, blackSeconds: 300);

            Assert.False(clock.Tick(PieceColor.White));   // còn 1 giây
            Assert.True(clock.Tick(PieceColor.White));    // còn 0 giây: hết giờ
            clock.Tick(PieceColor.White);
            Assert.Equal(0, clock.WhiteSeconds);
        }

        [Fact]
        public void AddIncrement_GivesSecondsToTheSideThatJustMoved()
        {
            var clock = new ChessClock(3, 2);

            clock.AddIncrement(PieceColor.White);

            Assert.Equal((182, 180), (clock.WhiteSeconds, clock.BlackSeconds));
        }

        [Fact]
        public void UnlimitedClock_NeverRunsOut()
        {
            var clock = new ChessClock(0, 5);

            clock.AddIncrement(PieceColor.White);

            Assert.True(clock.IsUnlimited);
            Assert.False(clock.Tick(PieceColor.White));
            Assert.Equal(0, clock.WhiteSeconds);
        }

        // Đối thủ hết giờ thì Trắng thắng hay hòa? Tùy Trắng còn đủ quân để chiếu hết không.
        [Theory]
        [InlineData("4k3/8/8/8/8/8/8/4K3", false)]     // chỉ còn Vua
        [InlineData("4k3/8/8/8/8/8/8/4KN2", false)]    // Vua + 1 Mã
        [InlineData("4k3/8/8/8/8/8/8/4KB2", false)]    // Vua + 1 Tượng
        [InlineData("4k3/8/8/8/8/8/8/4KNN1", true)]    // 2 Mã
        [InlineData("4k3/8/8/8/8/8/4P3/4K3", true)]    // Tốt còn phong cấp được
        [InlineData("4k3/8/8/8/8/8/8/4K2R", true)]
        public void CanStillCheckmate_DependsOnRemainingPieces(string fen, bool expected)
        {
            var board = PieceFactory.CreateBoardFromFen(fen);

            Assert.Equal(expected, RuleEngine.CanStillCheckmate(board, PieceColor.White));
        }
    }
}
