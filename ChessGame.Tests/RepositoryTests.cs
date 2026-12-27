using System;
using System.IO;
using System.Linq;
using ChessGame.Core.Models;
using ChessGame.Data.Repositories;

namespace ChessGame.Tests
{
    public class RepositoryTests : IDisposable
    {
        private readonly string _tempDir;

        public RepositoryTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "ChessGameTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Fact]
        public void AccountRepository_RegisterAndAuthenticate_Success()
        {
            var repo = new JsonAccountRepository(_tempDir);
            var reg = repo.Register("Nguyen Van A", "player1", "secret123", "Việt Nam");

            Assert.True(reg.Success);

            var auth = repo.Authenticate("player1", "secret123");
            Assert.Equal(AuthStatus.Success, auth.Status);
            Assert.NotNull(auth.Account);
            Assert.Equal("Nguyen Van A", auth.Account!.FullName);
        }

        [Fact]
        public void AccountRepository_StoresHashedPassword_NotPlaintext()
        {
            var repo = new JsonAccountRepository(_tempDir);
            repo.Register("Hash Test", "hashuser", "MySecret!99", "Việt Nam");

            string rawJson = File.ReadAllText(Path.Combine(_tempDir, "accounts.json"));
            Assert.DoesNotContain("MySecret!99", rawJson);
            Assert.Contains("pbkdf2$", rawJson);

            var auth = repo.Authenticate("hashuser", "MySecret!99");
            Assert.Equal(AuthStatus.Success, auth.Status);
        }

        [Fact]
        public void AccountRepository_DuplicateUsername_Fails()
        {
            var repo = new JsonAccountRepository(_tempDir);
            Assert.True(repo.Register("A", "dupuser", "123", "Việt Nam").Success);
            Assert.False(repo.Register("B", "DUPUSER", "456", "Việt Nam").Success);
        }

        [Fact]
        public void AccountRepository_WrongPasswordAndNotFound_ReturnsProperStatus()
        {
            var repo = new JsonAccountRepository(_tempDir);
            repo.Register("A", "user1", "correct", "Việt Nam");

            Assert.Equal(AuthStatus.AccountNotFound, repo.Authenticate("ghost", "123").Status);
            Assert.Equal(AuthStatus.WrongPassword, repo.Authenticate("user1", "wrong").Status);
        }

        [Fact]
        public void AccountRepository_UpdateAndRememberLogin_Persists()
        {
            var repo = new JsonAccountRepository(_tempDir);
            repo.Register("Old Name", "user2", "pw", "Việt Nam");

            var acc = repo.Authenticate("user2", "pw").Account!;
            acc.FullName = "New Name";
            acc.AvatarId = "queen";
            acc.Wins = 5;
            repo.UpdateAccount(acc);

            var reloaded = repo.Authenticate("user2", "pw").Account!;
            Assert.Equal("New Name", reloaded.FullName);
            Assert.Equal("queen", reloaded.AvatarId);
            Assert.Equal(5, reloaded.Wins);

            repo.SaveRemembered("user2", "pw");
            var rem = repo.LoadRemembered();
            Assert.NotNull(rem);
            Assert.Equal("user2", rem!.Username);

            repo.SaveRemembered(null, null);
            Assert.Null(repo.LoadRemembered());
        }

        [Fact]
        public void PracticeProgressRepository_RecordsWinsAndStarsByUndoCount()
        {
            string file = Path.Combine(_tempDir, "practice_progress.json");
            var repo = new JsonPracticeProgressRepository(file);

            repo.RecordResult("user1", level: 1, playerWon: true, undoCount: 3); // 1 star
            repo.RecordResult("user1", level: 1, playerWon: true, undoCount: 0); // 3 stars
            repo.RecordResult("user1", level: 1, playerWon: false, undoCount: 0);

            var progress = repo.LoadUserProgress("user1");
            Assert.True(progress.ContainsKey(1));
            Assert.Equal(3, progress[1].TotalMatches);
            Assert.Equal(2, progress[1].Wins);
            Assert.Equal(3, progress[1].BestStars);
        }

        [Theory]
        [InlineData(0, 3)]
        [InlineData(1, 2)]
        [InlineData(2, 2)]
        [InlineData(3, 1)]
        public void PracticeProgress_StarsByUndoCount_AtBoundaries(int undoCount, int stars)
        {
            var repo = new JsonPracticeProgressRepository(Path.Combine(_tempDir, "stars.json"));

            repo.RecordResult("user1", level: 1, playerWon: true, undoCount);

            Assert.Equal(stars, repo.LoadUserProgress("user1")[1].BestStars);
        }

        [Fact]
        public void MatchHistory_KeepsOnlyNewest200Matches()
        {
            var repo = new JsonMatchHistoryRepository(Path.Combine(_tempDir, "limit.json"));
            repo.SaveAll(Enumerable.Range(1, 200).Select(i => new RecordedMatchItem()).ToList());

            repo.RecordResult("user1", "Đấu Luyện AI", "Cấp 01", "Bot", "Cầm Quân Trắng", "Win");

            var all = repo.LoadAll();
            Assert.Equal(200, all.Count);
            Assert.Equal("user1", all[0].Username);
        }

        [Fact]
        public void MatchHistoryRepository_RecordAndReload_PreservesNewestFirst()
        {
            string file = Path.Combine(_tempDir, "match_history.json");
            var repo = new JsonMatchHistoryRepository(file);

            repo.RecordResult("user1", "Đấu Luyện AI", "Cấp 01", "Bot Tập Sự", "Cầm Quân Trắng", "Win");
            repo.RecordResult("user1", "Đấu Thường 1vs1", "Cùng máy", "Player 2", "Cầm Quân Đen", "Loss");

            var all = repo.LoadAll();
            Assert.Equal(2, all.Count);
            Assert.Equal("Loss", all[0].Outcome);
            Assert.Equal("Win", all[1].Outcome);
        }

        [Fact]
        public void AccountRepository_CorruptedFile_IsBackedUp_NotLost()
        {
            // File tài khoản bị hỏng
            string accountsFile = Path.Combine(_tempDir, "accounts.json");
            File.WriteAllText(accountsFile, "{ du lieu bi hong");

            var repo = new JsonAccountRepository(_tempDir);
            var reg = repo.Register("Nguoi Moi", "newbie", "secret123", "Việt Nam");

            // Đăng ký vẫn được, và dữ liệu cũ được giữ lại trong file .bak
            Assert.True(reg.Success);
            var backups = Directory.GetFiles(_tempDir, "accounts.json.loi_*.bak");
            Assert.Single(backups);
            Assert.Equal("{ du lieu bi hong", File.ReadAllText(backups[0]));
        }
    }
}