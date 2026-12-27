using ChessGame.Core.Arcade;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Patterns;
using ChessGame.Core.Rules;
using ChessGame.Data;

namespace ChessGame.Tests
{
    // Kiểm tra lưu và mở lại ván đấu
    public class SaveMatchTests
    {
        [Fact]
        public void BoardText_RoundTrip_KeepsPiecesAndCastlingRight()
        {
            // Arrange: Xe h1 đã đi, Xe a1 chưa đi -> chỉ được nhập thành bên cánh Hậu
            var board = PieceFactory.CreateBoardFromFen("4k3/8/8/8/8/8/8/R3K2R");
            board.GetPieceAt(new Position(7, 7))!.HasMoved = true;

            // Act: đổi bàn cờ thành chữ rồi đọc lại vào một bàn cờ trống
            var loaded = new BoardState();
            BoardAnalyzer.LoadBoardText(loaded, BoardAnalyzer.BoardToText(board));

            // Assert
            Assert.Equal(board.ToFenString(), loaded.ToFenString());
            var castling = Assert.Single(loaded.GetAllValidMoves(PieceColor.White), m => m.IsCastling);
            Assert.Equal(new Position(7, 2), castling.To);
        }

        [Theory]
        [InlineData("")]
        [InlineData("4k3/8/8/8/8/8/8/4K3")]        // thiếu phần 64 số
        [InlineData("4k3/8/8/8/8/8/8/4K3 0101")]   // phần số quá ngắn
        public void LoadBoardText_BrokenText_Throws(string text)
        {
            Assert.Throws<SaveCorruptedException>(() => BoardAnalyzer.LoadBoardText(new BoardState(), text));
        }

        [Fact]
        public void ArcadeSave_RoundTrip_KeepsEveryField()
        {
            // Arrange: Trắng đang giữ 1 thẻ, bộ bài còn 51 lá
            var deck = TacticalCardCatalog.Build52CardDeck();
            var card = deck[0];
            deck.RemoveAt(0);
            var arcade = new ArcadeSaveDto(deck, card, null, true, false, 2, 20,
                new List<PieceType> { PieceType.Knight }, new List<PieceType>());
            var config = new MatchConfig { Mode = GameMode.ArcadeLocalRoom };
            var save = new GameSaveDto(config, new List<string> { "e2e4" }, 300, 280, 3, DateTime.Now, arcade);
            string file = Path.GetTempFileName();

            // Act
            var storage = new JsonSaveStorage();
            storage.SaveGame(file, save);
            var match = storage.LoadGame(file);
            var loaded = match.Arcade!;
            File.Delete(file);

            // Assert: bỏ sót một trường nào trong file lưu thì test này đỏ
            Assert.Equal(GameMode.ArcadeLocalRoom, match.Config.Mode);
            Assert.Equal("e2e4", Assert.Single(match.Moves));
            Assert.Equal((300, 280, 3), (match.WhiteSeconds, match.BlackSeconds, match.UndoUsedCount));
            Assert.Equal((2, 20), (loaded.BotCardHeldTurns, loaded.LastMilestone));
            Assert.False(loaded.BlackExtraTurn);
            Assert.Empty(loaded.CapturedByBlack);
            Assert.Equal(51, loaded.Deck.Count);
            Assert.Equal(card.Effect, loaded.WhiteCard!.Effect);
            Assert.Null(loaded.BlackCard);
            Assert.True(loaded.WhiteExtraTurn);
            Assert.Equal(PieceType.Knight, Assert.Single(loaded.CapturedByWhite));
        }
    }
}
