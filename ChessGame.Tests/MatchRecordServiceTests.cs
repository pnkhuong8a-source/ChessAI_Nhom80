using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;
using ChessGame.Core.Services;

namespace ChessGame.Tests
{
    // Kiểm tra việc ghi kết quả ván đấu, dùng lớp giả thay cho file JSON thật
    public class MatchRecordServiceTests
    {
        private readonly FakeAccountRepository _accounts = new();
        private readonly FakePracticeProgressRepository _practice = new();
        private readonly FakeMatchHistoryRepository _history = new();
        private readonly UserAccountRecord _user = new() { Username = "an", FullName = "An" };

        private MatchRecordService CreateService(IMatchHistoryRepository? history = null) =>
            new(_accounts, _practice, history ?? _history);

        // Ván luyện cấp 3, người chơi cầm Trắng, đã đi lại 2 lần
        private static MatchCompletionInput PracticeMatch(PieceColor? winner) => new()
        {
            Config = new MatchConfig { Mode = GameMode.PracticeVsBot },
            IsPracticeMode = true,
            PracticeLevel = 3,
            UndoUsedCount = 2,
            HumanColor = PieceColor.White,
            WinnerSide = winner,
            IsDraw = winner == null
        };

        [Theory]
        [InlineData(PieceColor.White, true)]
        [InlineData(PieceColor.Black, false)]
        [InlineData(null, false)]   // hòa không được tính là thắng
        public void PracticeMatch_RecordsLevelResultAndUndoCount(PieceColor? winner, bool playerWon)
        {
            CreateService().BuildAndRecordMatch(PracticeMatch(winner), _user);

            Assert.Equal((3, playerWon, 2), Assert.Single(_practice.Results));
        }

        [Theory]
        [InlineData(PieceColor.White, "Win", 1, 0, 0)]
        [InlineData(null, "Draw", 0, 1, 0)]
        [InlineData(PieceColor.Black, "Loss", 0, 0, 1)]
        public void Match_CountsOnceAndSavesAccount(PieceColor? winner, string outcome, int wins, int draws, int losses)
        {
            CreateService().BuildAndRecordMatch(PracticeMatch(winner), _user);

            Assert.Equal(("an", outcome), Assert.Single(_history.Results));
            Assert.Equal((wins, draws, losses), (_user.Wins, _user.Draws, _user.Losses));
            Assert.Same(_user, Assert.Single(_accounts.Saved));
        }

        [Fact]
        public void Guest_SavesHistoryButNoAccount()
        {
            CreateService().BuildAndRecordMatch(PracticeMatch(PieceColor.White), currentUser: null);

            Assert.Equal(("guest", "Win"), Assert.Single(_history.Results));
            Assert.Empty(_accounts.Saved);
        }

        [Fact]
        public void LocalPvP_AccountPlaysBlack_BlackWinIsAWin()
        {
            var match = new MatchCompletionInput
            {
                Config = new MatchConfig { Mode = GameMode.StandardLocalPvP },
                IsLocalPvP = true,
                WhiteDisplayName = "Bình",
                BlackDisplayName = "An",
                WinnerSide = PieceColor.Black
            };

            CreateService().BuildAndRecordMatch(match, _user);

            Assert.Equal(1, _user.Wins);
            Assert.Empty(_practice.Results);
        }

        [Fact]
        public void ProfileHistory_KeepsOnly100NewestMatches()
        {
            var service = CreateService();
            for (int i = 0; i < 101; i++)
                service.BuildAndRecordMatch(PracticeMatch(PieceColor.White), _user);
            service.BuildAndRecordMatch(PracticeMatch(PieceColor.Black), _user);

            Assert.Equal(100, _user.MatchHistory.Count);
            Assert.Equal(101, _user.Wins);   // tổng số trận thắng thì không bị cắt
            Assert.Equal("Thua", _user.MatchHistory[0].Result);   // ván mới nhất nằm đầu danh sách
        }

        [Fact]
        public void HistoryFileBroken_DoesNotCrashAndStillSavesAccount()
        {
            var service = CreateService(new BrokenMatchHistoryRepository());

            var summary = service.BuildAndRecordMatch(PracticeMatch(PieceColor.White), _user);

            Assert.Equal(MatchResultType.Victory, summary.Outcome);
            Assert.Single(_accounts.Saved);
        }

        [Fact]
        public void PracticeFileBroken_StillSavesHistoryAndAccount()
        {
            var service = new MatchRecordService(_accounts, new BrokenPracticeProgressRepository(), _history);

            service.BuildAndRecordMatch(PracticeMatch(PieceColor.White), _user);

            Assert.Equal(("an", "Win"), Assert.Single(_history.Results));
            Assert.Single(_accounts.Saved);
        }
        [Fact]
        public void TwoMatches_SaveAccountTwice()
        {
            // Arrange
            var accounts = new CountingAccountRepository();
            var service = new MatchRecordService(accounts, _practice, _history);

            // Act
            service.BuildAndRecordMatch(PracticeMatch(PieceColor.White), _user);
            service.BuildAndRecordMatch(PracticeMatch(PieceColor.White), _user);

            // Assert
            Assert.Equal(2, accounts.Calls);
        }
    }
}
