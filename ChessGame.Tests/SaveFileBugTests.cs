using ChessGame.Core.Exceptions;
using ChessGame.Core.Patterns;
using ChessGame.Data;
using ChessGame.Data.Repositories;

namespace ChessGame.Tests
{
    // Mỗi test ở đây khóa lại một lỗi về file lưu và dữ liệu hỏng (regression test)
    public class SaveFileBugTests : IDisposable
    {
        private readonly string _folder = Directory.CreateTempSubdirectory().FullName;

        // Chạy sau mỗi test: xóa thư mục tạm
        public void Dispose() => Directory.Delete(_folder, recursive: true);

        // BUG-04: file tiến độ bị hỏng thì bị ghi đè, mất tiến độ của mọi người chơi
        [Fact]
        public void PracticeProgress_CorruptedFile_IsBackedUp()
        {
            // Arrange: file tiến độ bị hỏng
            string file = Path.Combine(_folder, "practice_progress.json");
            File.WriteAllText(file, "{ du lieu bi hong");
            var repo = new JsonPracticeProgressRepository(file);

            // Act: chơi xong một ván, game ghi đè lên file
            repo.RecordResult("user1", level: 1, playerWon: true);

            // Assert: dữ liệu cũ còn trong file .bak
            string backup = Assert.Single(Directory.GetFiles(_folder, "*.bak"));
            Assert.Equal("{ du lieu bi hong", File.ReadAllText(backup));
        }

        // BUG-05: chuỗi FEN có hàng thiếu hoặc thừa ô vẫn được chấp nhận
        [Theory]
        [InlineData("4k3/7/8/8/8/8/8/4K3")]   // hàng 2 chỉ có 7 ô
        [InlineData("4k3/9/8/8/8/8/8/4K3")]   // hàng 2 có tới 9 ô
        public void Fen_WrongRowLength_Throws(string fen)
        {
            Assert.Throws<SaveCorruptedException>(() => PieceFactory.CreateBoardFromFen(fen));
        }

        // BUG-06: chọn "Ghi nhớ" thì mật khẩu bị lưu nguyên văn, ai mở file cũng đọc được
        [Fact]
        public void RememberLogin_DoesNotSavePassword()
        {
            var repo = new JsonAccountRepository(_folder);

            repo.SaveRemembered("user1");

            string json = File.ReadAllText(Path.Combine(_folder, "remember_login.json"));
            Assert.Contains("user1", json);
            Assert.Contains("\"Password\":\"\"", json);
        }

        // BUG-16: file lưu đang bị chương trình khác mở thì game văng lỗi thay vì báo cho người chơi
        [Fact]
        public void LoadGame_FileInUse_ThrowsGameError()
        {
            string file = Path.Combine(_folder, "save.json");
            using var otherProgram = new FileStream(file, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

            Assert.Throws<SaveCorruptedException>(() => new JsonSaveStorage().LoadGame(file));
        }

        // BUG-22: xóa ván dở của phiên bản cũ rồi, về sảnh lại thấy ván đó hiện ra
        [Fact]
        public void DeletedOldSave_DoesNotComeBack()
        {
            // Arrange: phiên bản cũ lưu mỗi người 1 file saves/an.json
            string oldFile = Path.Combine(_folder, "saves", "an.json");
            Directory.CreateDirectory(Path.GetDirectoryName(oldFile)!);
            File.WriteAllText(oldFile, "{\"Config\":{},\"Moves\":[\"e2e4\"]}");
            var storage = new JsonSaveStorage();
            var oldGame = Assert.Single(storage.ListGames(AppDataPaths.GetUserSavesDirectory("an", _folder)));

            // Act: người chơi xóa ván, rồi quay lại sảnh
            storage.DeleteGame(oldGame.FilePath);

            // Assert
            Assert.Empty(storage.ListGames(AppDataPaths.GetUserSavesDirectory("an", _folder)));
        }
    }
}
