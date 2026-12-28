using ChessGame.Core.Entities;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Commands
{
    public class MoveCommand : IBoardCommand
    {
        public Position From { get; }
        public Position To { get; }
        public ChessPiece MovedPiece { get; }
        public ChessPiece? CapturedPiece { get; set; }
        public PieceType? PromotionType { get; set; }
        public ChessPiece? PromotedPiece { get; set; }
        public bool WasFirstMove { get; set; }
        public bool IsCastling { get; set; }
        public bool IsEnPassant { get; set; }
        public int PreviousHalfMoveClock { get; set; }
        public bool PreviousLastMoveCleared { get; set; }

        public MoveCommand(Position from, Position to, ChessPiece movedPiece, PieceType? promotion = null)
        {
            From = from;
            To = to;
            MovedPiece = movedPiece;
            PromotionType = promotion;
        }

        public void Execute(BoardState board, bool trackRepetition = true) =>
            board.ApplyMove(this, trackRepetition);

        public void Undo(BoardState board, bool trackRepetition = true) =>
            board.UndoMove(this, trackRepetition);

        public override string ToString() => $"{MovedPiece.Type}: {From.ToAlgebraic()} -> {To.ToAlgebraic()}";
    }
}