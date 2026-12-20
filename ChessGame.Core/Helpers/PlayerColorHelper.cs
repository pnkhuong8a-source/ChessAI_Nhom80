using System;
using ChessGame.Core.Enums;

namespace ChessGame.Core.Helpers
{
    public static class PlayerColorHelper
    {
        public static PieceColor ResolvePlayerColor(string sideChoice)
        {
            if (string.Equals(sideChoice, "Trắng", StringComparison.OrdinalIgnoreCase))
                return PieceColor.White;
            if (string.Equals(sideChoice, "Đen", StringComparison.OrdinalIgnoreCase))
                return PieceColor.Black;

            return Random.Shared.Next(2) == 0 ? PieceColor.White : PieceColor.Black;
        }
    }
}