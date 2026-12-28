using ChessGame.Core.Arcade.Cards;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade
{
    // Giao diện gọi vào đây. Lớp này không biết từng thẻ làm gì, chỉ chuyển việc cho lớp thẻ tương ứng.
    public static class ArcadeCardEngine
    {
        public static bool IsInstantEffect(TacticalCardEffect effect) => !CardEffects.Get(effect).NeedsTarget;

        // ==================== NGƯỜI CHƠI DÙNG THẺ ====================
        public static CardExecutionResult ExecuteInstantCard(BoardState board, PieceColor casterColor, TacticalCard card) =>
            Finish(board, CardEffects.Get(card.Effect).Use(board, casterColor, null, null), $"Kích hoạt [{card.Name}]");

        // Lời nhắc khi phải chọn ô thứ hai, null nếu thẻ chỉ cần 1 ô
        public static string? GetSecondStepHint(TacticalCard card) => CardEffects.Get(card.Effect).SecondStepHint;

        // Với thẻ phải chọn 2 ô: chỉ đưa ra những ô đầu mà sau đó còn ô thứ hai để chọn
        public static List<Position> GetInitialTargetSquares(BoardState board, PieceColor casterColor, TacticalCard card)
        {
            var effect = CardEffects.Get(card.Effect);
            var targets = effect.GetTargets(board, casterColor);
            return effect.SecondStepHint == null
                ? targets
                : targets.Where(pos => effect.GetSecondTargets(board, casterColor, pos).Count > 0).ToList();
        }

        public static List<Position> GetSecondStepTargetSquares(
            BoardState board, PieceColor casterColor, TacticalCard card, Position firstTarget) =>
            CardEffects.Get(card.Effect).GetSecondTargets(board, casterColor, firstTarget);

        public static CardExecutionResult ExecuteTargetedCard(
            BoardState board, PieceColor casterColor, TacticalCard card, Position targetPos, Position? firstTargetPos = null) =>
            Finish(board, CardEffects.Get(card.Effect).Use(board, casterColor, targetPos, firstTargetPos), $"Kích hoạt [{card.Name}]");

        // ==================== BOT DÙNG THẺ ====================
        public static int ScoreCardUsabilityForColor(BoardState board, PieceColor side, TacticalCard card) =>
            CardEffects.Get(card.Effect).GetScore(board, side);

        public static bool ShouldBotHoldCardForBetterMoment(int botCardHeldTurns, int totalPliesCount, int materialDiff)
        {
            int urgency = 38;
            if (botCardHeldTurns <= 1) urgency -= 24;
            else urgency += Math.Min(32, botCardHeldTurns * 10);

            if (materialDiff <= -2) urgency += 24;
            else if (materialDiff >= 3) urgency -= 12;

            if (totalPliesCount % 20 >= 16) urgency += 35;

            int roll = Random.Shared.Next(100);
            return roll >= Math.Clamp(urgency, 14, 92);
        }

        public static bool TryActivateBotHeldCard(
            BoardState board,
            PieceColor botColor,
            string botName,
            TacticalCard card,
            int botCardHeldTurns,
            int totalPliesCount,
            int materialDiff,
            out CardExecutionResult result)
        {
            result = new CardExecutionResult { Success = false };
            if (ShouldBotHoldCardForBetterMoment(botCardHeldTurns, totalPliesCount, materialDiff))
                return false;

            // Thử trên bản nháp trước, giống người chơi: thẻ làm Vua của mình bị chiếu thì không dùng
            var draft = BoardAnalyzer.CloneBoardForSimulation(board);
            var draftResult = CardEffects.Get(card.Effect).UseByBot(draft, botColor);
            if (!draftResult.Success) return false;
            if (!IsInstantEffect(card.Effect) && RuleEngine.IsKingInCheck(draft, botColor)) return false;

            // An toàn: chép bản nháp sang bàn cờ thật (không gọi thẻ lần 2 vì thẻ có thể chọn ngẫu nhiên quân khác)
            foreach (var pos in CardBoard.AllSquares)
                board.SetPieceAt(pos, draft.GetPieceAt(pos));

            result = Finish(board, draftResult, $"{botName} dùng [{card.Name}]");
            return true;
        }

        // Dùng thẻ xong: đếm lại luật 50 nước (thẻ đã làm ván cờ đổi khác),
        // rồi thêm phần đầu câu thông báo, ví dụ "Kích hoạt [Lượt Đi Kép]: ..."
        private static CardExecutionResult Finish(BoardState board, CardExecutionResult result, string prefix)
        {
            if (result.Success) board.ResetHalfMoveClock();
            return result with { Description = $"{prefix}: {result.Description}" };
        }
    }
}