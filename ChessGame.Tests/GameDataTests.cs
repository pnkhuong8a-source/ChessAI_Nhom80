using ChessGame.Core.AI;
using ChessGame.Core.Arcade;
using ChessGame.Core.Exceptions;
using ChessGame.Data;

namespace ChessGame.Tests
{
    // Kiểm tra dữ liệu đọc từ JSON: sai thì phải từ chối, không được đưa vào game
    public class GameDataTests
    {
        [Fact]
        public void UseCards_TierWithOnlyTwoCards_Throws()
        {
            // Bỏ 2 thẻ cấp 1 -> cấp 1 chỉ còn 2 loại, không đủ để rút 3 thẻ khác nhau
            var cards = TacticalCardCatalog.CardTemplates.ToList();
            cards.RemoveAll(c => c.Effect is TacticalCardEffect.RevivePawn or TacticalCardEffect.PawnSprint);

            Assert.Throws<GameDataException>(() => TacticalCardCatalog.UseCards(cards));
        }

        [Theory]
        [InlineData(9, 1)]     // thiếu 1 cấp
        [InlineData(10, 0)]    // độ sâu 0
        [InlineData(10, 31)]   // độ sâu quá lớn
        public void UseLevels_BadTable_Throws(int count, int depth)
        {
            var levels = Enumerable.Range(1, count)
                .Select(i => new BotLevel(i, "Cấp " + i, depth, 0, 0, 0)).ToList();

            Assert.Throws<GameDataException>(() => BotMoveSelector.UseLevels(levels));
        }

        [Fact]
        public void LoadAll_MissingFolder_ThrowsInsteadOfCrashing()
        {
            Assert.Throws<GameDataException>(() => JsonGameData.LoadAll("thu-muc-khong-ton-tai"));
        }

        [Fact]
        public void Settings_SaveThenLoad_KeepsBothChoices()
        {
            string path = Path.GetTempFileName();

            JsonSettings.Save(path, new GameSettings(SoundOn: false, MusicVolume: 25));
            Assert.Equal(new GameSettings(SoundOn: false, MusicVolume: 25), JsonSettings.Load(path));

            JsonSettings.Save(path, new GameSettings(SoundOn: true, MusicVolume: 0));
            Assert.Equal(new GameSettings(SoundOn: true, MusicVolume: 0), JsonSettings.Load(path));
            File.Delete(path);
        }

        [Fact]
        public void Settings_BrokenFile_UsesDefault()
        {
            string path = Path.GetTempFileName();
            File.WriteAllText(path, "{ hong");

            Assert.Equal(new GameSettings(), JsonSettings.Load(path));
            File.Delete(path);
        }
    }
}
