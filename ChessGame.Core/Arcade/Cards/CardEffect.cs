using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade.Cards
{
    // Lớp cha của mọi thẻ bài (mẫu Strategy).
    // Mỗi thẻ là một lớp con, tự trả lời: chọn được ô nào, dùng thì xảy ra chuyện gì.
    public abstract class CardEffect
    {
        // Thẻ có cần người chơi chọn ô trên bàn cờ không?
        public virtual bool NeedsTarget => true;

        // Ô này có chọn được không?
        public virtual bool CanTarget(BoardState board, PieceColor me, Position pos) => false;

        // Thẻ phải chọn 2 ô: lời nhắc khi chọn ô thứ hai. Để null nghĩa là thẻ chỉ cần chọn 1 ô.
        public virtual string? SecondStepHint => null;

        // Thẻ phải chọn 2 ô: sau khi chọn ô đầu thì được chọn tiếp những ô nào?
        public virtual List<Position> GetSecondTargets(BoardState board, PieceColor me, Position first) => new();

        // Dùng thẻ. "first" chỉ có ở thẻ phải chọn 2 ô.
        public abstract CardExecutionResult Use(BoardState board, PieceColor me, Position? target, Position? first);

        // Bot chấm điểm thẻ khi chọn thẻ (càng cao càng thích)
        public virtual int GetScore(BoardState board, PieceColor me) => 45;

        // Bot dùng thẻ: tự chọn ô có quân giá trị nhất rồi gọi Use như người chơi
        public virtual CardExecutionResult UseByBot(BoardState board, PieceColor me)
        {
            if (!NeedsTarget) return Use(board, me, null, null);

            Position? best = CardBoard.FindBestPiece(board, GetTargets(board, me));
            return best == null ? Fail("Không có mục tiêu.") : Use(board, me, best, null);
        }

        // Tất cả các ô chọn được
        public List<Position> GetTargets(BoardState board, PieceColor me) =>
            CardBoard.AllSquares.Where(pos => CanTarget(board, me, pos)).ToList();

        protected static CardExecutionResult Ok(string text, PieceType? captured = null) =>
            new() { Success = true, Description = text, CapturedPiece = captured };

        protected static CardExecutionResult Fail(string reason) =>
            new() { Success = false, FailureMessage = reason };
    }
}