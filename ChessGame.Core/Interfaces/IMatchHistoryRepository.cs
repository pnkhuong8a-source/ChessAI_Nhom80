using System.Collections.Generic;
using ChessGame.Core.Models;

namespace ChessGame.Core.Interfaces
{
    public interface IMatchHistoryRepository
    {
        List<RecordedMatchItem> LoadAll();
        void SaveAll(List<RecordedMatchItem> items);
        List<RecordedMatchItem> RecordResult(
            string username,
            string modeTitle,
            string modeSub,
            string opponentName,
            string opponentSub,
            string outcome);
    }
}