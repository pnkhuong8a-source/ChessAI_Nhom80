using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using ChessGame.Core.AI;
using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Models;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Services
{
    public sealed class MatchCompletionInput
    {
        public MatchConfig Config { get; init; } = null!;
        public string RoomHeaderTitle { get; init; } = string.Empty;
        public string TimeControlText { get; init; } = string.Empty;
        public bool IsLocalPvP { get; init; }
        public bool IsPracticeMode { get; init; }
        public bool IsUnlimitedTime { get; init; }
        public int PracticeLevel { get; init; }
        public int UndoUsedCount { get; init; }
        public PieceColor HumanColor { get; init; }
        public PieceColor? WinnerSide { get; init; }
        public string Reason { get; init; } = string.Empty;
        public bool IsDraw { get; init; }
        public string WhiteDisplayName { get; init; } = string.Empty;
        public string BlackDisplayName { get; init; } = string.Empty;
        public int WhiteMovesCount { get; init; }
        public int BlackMovesCount { get; init; }
        public int WhiteSeconds { get; init; }
        public int BlackSeconds { get; init; }
        public IReadOnlyList<PieceType> CapturedByWhite { get; init; } = Array.Empty<PieceType>();
        public IReadOnlyList<PieceType> CapturedByBlack { get; init; } = Array.Empty<PieceType>();
        public IReadOnlyList<double> PlyEvalHistory { get; init; } = Array.Empty<double>();
        public IReadOnlyList<string> MoveNotations { get; init; } = Array.Empty<string>();
        public int TotalPliesCount { get; init; }
        public int TurnCounter { get; init; }
        public DateTime MatchStartedAt { get; init; }
    }

    // Ghi kết quả ván đấu. Nơi lưu được truyền vào qua constructor (Dependency Injection):
    // game thật truyền vào lớp ghi file JSON, unit test truyền vào lớp giả.
    public class MatchRecordService
    {
        private readonly IAccountRepository _accounts;
        private readonly IPracticeProgressRepository _practiceProgress;
        private readonly IMatchHistoryRepository _matchHistory;

        public MatchRecordService(IAccountRepository accounts, IPracticeProgressRepository practiceProgress, IMatchHistoryRepository matchHistory)
        {
            _accounts = accounts;
            _practiceProgress = practiceProgress;
            _matchHistory = matchHistory;
        }

        public MatchResultSummary BuildAndRecordMatch(MatchCompletionInput input, UserAccountRecord? currentUser)
        {
            PieceColor leftSide = input.IsLocalPvP ? PieceColor.White : input.HumanColor;
            PieceColor rightSide = leftSide == PieceColor.White ? PieceColor.Black : PieceColor.White;

            MatchResultType outcome;
            if (input.IsDraw || input.WinnerSide == null)
                outcome = MatchResultType.Draw;
            else if (input.WinnerSide == leftSide)
                outcome = MatchResultType.Victory;
            else
                outcome = MatchResultType.Defeat;

            int leftMoves = leftSide == PieceColor.White ? input.WhiteMovesCount : input.BlackMovesCount;
            int rightMoves = rightSide == PieceColor.White ? input.WhiteMovesCount : input.BlackMovesCount;

            int leftScore = (leftSide == PieceColor.White ? input.CapturedByWhite : input.CapturedByBlack)
                .Sum(BoardAnalyzer.GetPiecePoint);
            int rightScore = (rightSide == PieceColor.White ? input.CapturedByWhite : input.CapturedByBlack)
                .Sum(BoardAnalyzer.GetPiecePoint);

            double leftAccValue = Math.Clamp(72.0 + Math.Max(0, leftScore - rightScore) * 2.0 + (outcome == MatchResultType.Victory ? 8.0 : 0.0), 65.0, 97.5);
            double rightAccValue = Math.Clamp(72.0 + Math.Max(0, rightScore - leftScore) * 2.0 + (outcome == MatchResultType.Defeat ? 8.0 : 0.0), 65.0, 97.5);
            string leftAcc = $"{leftAccValue:0.0}%";
            string rightAcc = $"{rightAccValue:0.0}%";

            string remainingTimeText = input.IsUnlimitedTime
                ? "Không giới hạn"
                : $"{FormatClock(input.WhiteSeconds)} (Trắng) / {FormatClock(input.BlackSeconds)} (Đen)";

            int matDiff = input.CapturedByWhite.Sum(BoardAnalyzer.GetPiecePoint) - input.CapturedByBlack.Sum(BoardAnalyzer.GetPiecePoint);
            double finalEval = input.PlyEvalHistory.Count > 0 ? input.PlyEvalHistory[^1] : matDiff;
            string evalText = input.IsDraw || Math.Abs(finalEval) < 0.05
                ? "0.0 (Thế cân bằng)"
                : (finalEval > 0 ? $"+{finalEval:0.0} (Ưu thế Trắng)" : $"{finalEval:0.0} (Ưu thế Đen)");

            string highlightText = matDiff == 0
                ? $"{input.TotalPliesCount} nước • Cân bằng lực lượng"
                : $"{input.TotalPliesCount} nước • Hơn {Math.Abs(matDiff)} điểm";

            string GetName(PieceColor side) => side == PieceColor.White ? input.WhiteDisplayName : input.BlackDisplayName;
            string GetSideVn(PieceColor side) => side == PieceColor.White ? "Quân Trắng" : "Quân Đen";

            var summary = new MatchResultSummary(
                Outcome: outcome,
                ModeTitle: input.RoomHeaderTitle,
                ReasonSubtitle: input.Reason,
                PlayerName: GetName(leftSide),
                PlayerSideSubtitle: $"Cầm {GetSideVn(leftSide)}",
                PlayerMovesCount: leftMoves,
                PlayerAccuracy: leftAcc,
                OpponentName: GetName(rightSide),
                OpponentSideSubtitle: $"Cầm {GetSideVn(rightSide)}",
                OpponentMovesCount: rightMoves,
                OpponentAccuracy: rightAcc,
                HighlightMovesText: highlightText,
                RemainingTimeText: remainingTimeText,
                EvalSummaryText: evalText,
                TotalMoves: input.TurnCounter,
                IsLocalPvP: input.IsLocalPvP,
                EvalHistory: input.PlyEvalHistory.ToList()
            );

            SavePersistentRecords(input, summary, currentUser);
            return summary;
        }

        private void SavePersistentRecords(MatchCompletionInput input, MatchResultSummary summary, UserAccountRecord? currentUser)
        {
            if (input.IsPracticeMode && input.PracticeLevel > 0)
            {
                try
                {
                    bool playerWon = !input.IsDraw && input.WinnerSide == input.HumanColor;
                    _practiceProgress.RecordResult(currentUser?.Username, input.PracticeLevel, playerWon, input.UndoUsedCount);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[MatchRecordService] Lỗi lưu tiến trình luyện tập: {ex.Message}");
                }
            }

            PieceColor accountSide = input.IsLocalPvP ? PieceColor.White : input.HumanColor;

            if (currentUser != null && input.IsLocalPvP)
            {
                string accountDisplay = !string.IsNullOrWhiteSpace(currentUser.FullName)
                    ? currentUser.FullName.Trim()
                    : currentUser.Username;

                if (!string.IsNullOrWhiteSpace(accountDisplay) &&
                    string.Equals(input.BlackDisplayName, accountDisplay, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(input.WhiteDisplayName, accountDisplay, StringComparison.OrdinalIgnoreCase))
                {
                    accountSide = PieceColor.Black;
                }
            }

            bool accountWon = !input.IsDraw && input.WinnerSide == accountSide;
            string outcomeCode = (input.IsDraw || input.WinnerSide == null) ? "Draw" : (accountWon ? "Win" : "Loss");
            string resultLabel = (input.IsDraw || input.WinnerSide == null) ? "Hòa" : (accountWon ? "Thắng" : "Thua");
            string opponentName = accountSide == PieceColor.White ? input.BlackDisplayName : input.WhiteDisplayName;
            int totalMovesPlayed = input.TurnCounter > 0 ? input.TurnCounter : input.TotalPliesCount;
            string sideVn = accountSide == PieceColor.White ? "Quân Trắng" : "Quân Đen";

            string shortModeTitle = input.Config.Mode switch
            {
                GameMode.PracticeVsBot => "Đấu Luyện AI",
                GameMode.StandardLocalPvP => "Đấu Thường 1vs1",
                GameMode.ArcadeQuickBot => "Giải Trí 52 Thẻ",
                GameMode.ArcadeLocalRoom => "Giải Trí 52 Thẻ",
                _ => "Cờ Vua Tiêu Chuẩn"
            };

            string shortModeSub = input.Config.Mode switch
            {
                GameMode.PracticeVsBot => $"Cấp {input.PracticeLevel:D2} • {BotMoveSelector.GetPracticeTierTitle(input.PracticeLevel)} • {input.TimeControlText}",
                GameMode.StandardLocalPvP => $"Cùng máy • {input.TimeControlText}",
                GameMode.ArcadeQuickBot => $"VS Bot • {input.TimeControlText}",
                GameMode.ArcadeLocalRoom => $"Phòng 1vs1 • {input.TimeControlText}",
                _ => input.TimeControlText
            };

            string opponentSub = $"Cầm {sideVn} • {totalMovesPlayed} nước";

            try
            {
                string username = !string.IsNullOrWhiteSpace(currentUser?.Username)
                    ? currentUser.Username.Trim()
                    : "guest";

                _matchHistory.RecordResult(
                    username: username,
                    modeTitle: shortModeTitle,
                    modeSub: shortModeSub,
                    opponentName: opponentName,
                    opponentSub: opponentSub,
                    outcome: outcomeCode
                );

                // Cộng thêm 1 vào bộ đếm của tài khoản.
                // Không đếm lại từ lịch sử, vì lịch sử chỉ giữ 200 trận gần nhất của TẤT CẢ người chơi.
                if (currentUser != null)
                {
                    if (outcomeCode == "Win") currentUser.Wins++;
                    else if (outcomeCode == "Loss") currentUser.Losses++;
                    else currentUser.Draws++;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[MatchRecordService] Lỗi lưu lịch sử trận đấu: {ex.Message}");
            }

            if (currentUser != null)
            {
                int elapsedSeconds = Math.Max(1, (int)(DateTime.Now - input.MatchStartedAt).TotalSeconds);

                currentUser.MatchHistory ??= new List<MatchHistoryRecord>();
                currentUser.MatchHistory.Insert(0, new MatchHistoryRecord
                {
                    PlayedAt = DateTime.Now,
                    ModeTitle = input.RoomHeaderTitle,
                    OpponentName = opponentName,
                    PlayerSide = sideVn,
                    Result = resultLabel,
                    Reason = input.Reason,
                    TotalMoves = totalMovesPlayed,
                    TotalPlies = input.TotalPliesCount,
                    DurationSeconds = elapsedSeconds,
                    Accuracy = accountSide == PieceColor.White ? summary.PlayerAccuracy : summary.OpponentAccuracy,
                    MovesNotation = string.Join(" | ", input.MoveNotations)
                });

                if (currentUser.MatchHistory.Count > 100)
                {
                    currentUser.MatchHistory.RemoveRange(100, currentUser.MatchHistory.Count - 100);
                }

                _accounts.UpdateAccount(currentUser);
            }
        }

        private static string FormatClock(int seconds) => $"{seconds / 60:D2}:{seconds % 60:D2}";
    }
}