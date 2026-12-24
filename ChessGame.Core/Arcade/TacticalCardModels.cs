using System;
using System.Collections.Generic;
using System.Linq;
using ChessGame.Core.Entities;
using ChessGame.Core.Entities.Pieces;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Arcade
{
    public enum TacticalCardEffect
    {
        // Cấp 1
        RevivePawn,
        PawnSprint,
        AllySwap,
        RetreatMinorPiece,

        // Cấp 2
        SmiteEnemyPawn,
        ReviveMinorPiece,
        KnightLeap,
        RoyalSwitch,

        // Cấp 3
        SnipeMajorMinor,
        PromoteToRook,
        SummonRook,
        AdjacentStrike,

        // Cấp 4

        InstantQueen,
        DoubleTurn,
        MeteorStrike,
        SummonQueen
    }

    public sealed class TacticalCard
    {
        public int CardId { get; init; }
        public int Tier { get; init; }
        public string TierName { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Symbol { get; init; } = "✦";
        public string Description { get; init; } = string.Empty;
        public string AccentHex { get; init; } = "#3A8456";
        public TacticalCardEffect Effect { get; init; }
    }

    public sealed record CardExecutionResult
    {
        public bool Success { get; init; }
        public string Description { get; init; } = string.Empty;
        public string? FailureMessage { get; init; }
        public PieceType? CapturedPiece { get; init; }
        public bool GrantsExtraTurn { get; init; }
    }
}
