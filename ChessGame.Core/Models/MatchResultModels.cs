using System.Collections.Generic;

namespace ChessGame.Core.Models
{
    public enum MatchResultType
    {
        Victory,
        Defeat,
        Draw
    }

    public record MatchResultSummary(
        MatchResultType Outcome,
        string ModeTitle,
        string ReasonSubtitle,
        string PlayerName,
        string PlayerSideSubtitle,
        int PlayerMovesCount,
        string PlayerAccuracy,
        string OpponentName,
        string OpponentSideSubtitle,
        int OpponentMovesCount,
        string OpponentAccuracy,
        string HighlightMovesText,
        string RemainingTimeText,
        string EvalSummaryText,
        int TotalMoves,
        bool IsLocalPvP = false,
        IReadOnlyList<double>? EvalHistory = null
    );
}
