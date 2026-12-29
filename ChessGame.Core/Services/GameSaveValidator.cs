using System;
using System.Collections.Generic;
using ChessGame.Core.Arcade;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Rules;

namespace ChessGame.Core.Services
{
    /// <summary>
    /// Kiểm tra tính hợp lệ toàn vẹn của dữ liệu Save TRƯỚC khi khởi tạo màn hình GameView.
    /// Đặt ở tầng Core để kiểm thử tự động (headless) và đảm bảo không crash UI với file hỏng nội dung.
    /// </summary>
    public static class GameSaveValidator
    {
        public const string CardMark = "card:";
        public const string LogMark = "log:";
        public const string TurnMark = "turn:";

        public static bool IsEntertainmentMode(GameMode mode) =>
            mode is GameMode.ArcadeLocalRoom or GameMode.ArcadeQuickBot;

        public static void Validate(GameSaveDto? save)
        {
            if (save == null)
                throw new SaveCorruptedException("Dữ liệu ván đấu bị rỗng.");

            if (save.Config == null)
                throw new SaveCorruptedException("File lưu thiếu cấu hình trận đấu (Config).");

            if (!Enum.IsDefined(typeof(GameMode), save.Config.Mode))
                throw new SaveCorruptedException($"Chế độ chơi trong file lưu không hợp lệ: {save.Config.Mode}.");

            if (save.Moves == null)
                throw new SaveCorruptedException("File lưu thiếu danh sách nước đi (Moves).");

            if (save.WhiteSeconds < 0 || save.BlackSeconds < 0)
                throw new SaveCorruptedException("Thời gian đồng hồ trong file lưu không được âm.");

            if (save.UndoUsedCount < 0)
                throw new SaveCorruptedException("Số lần đi lại (Undo) trong file lưu không được âm.");

            bool isArcade = IsEntertainmentMode(save.Config.Mode);
            if (isArcade)
            {
                if (save.Arcade == null)
                    throw new SaveCorruptedException("File lưu chế độ giải trí thiếu dữ liệu thẻ bài (Arcade).");

                if (save.Arcade.Deck == null || save.Arcade.Deck.Any(card => card == null))
                    throw new SaveCorruptedException("File lưu chế độ giải trí thiếu bộ bài (Deck).");

                if (save.Arcade.CapturedByWhite == null || save.Arcade.CapturedByBlack == null)
                    throw new SaveCorruptedException("File lưu thiếu danh sách quân đã ăn.");
            }

            // Replay thử toàn bộ nước đi & sự kiện trên bàn cờ nháp trong Core
            var simBoard = CreateStandardInitialBoard();
            foreach (string rawEvent in save.Moves)
            {
                if (string.IsNullOrWhiteSpace(rawEvent))
                    throw new SaveCorruptedException("File lưu chứa sự kiện/nước đi rỗng.");

                if (rawEvent.Length > 4096)
                    throw new SaveCorruptedException("File lưu chứa sự kiện vượt quá độ dài cho phép.");

                if (rawEvent.StartsWith(CardMark, StringComparison.Ordinal))
                {
                    if (!isArcade)
                        throw new SaveCorruptedException("Sự kiện thẻ bài không hợp lệ trong chế độ cờ thường.");

                    ParseCardEvent(rawEvent, out string boardText, out _);
                    BoardAnalyzer.LoadBoardText(simBoard, boardText);
                }
                else if (rawEvent.StartsWith(LogMark, StringComparison.Ordinal))
                {
                    if (!isArcade)
                        throw new SaveCorruptedException("Sự kiện nhật ký thẻ bài không hợp lệ trong chế độ cờ thường.");
                }
                else if (rawEvent.StartsWith(TurnMark, StringComparison.Ordinal))
                {
                    if (!isArcade)
                        throw new SaveCorruptedException("Sự kiện lượt đi kép không hợp lệ trong chế độ cờ thường.");

                    PieceColor side = ParseTurnEvent(rawEvent);
                    simBoard.SetCurrentTurn(side);
                }
                else
                {
                    var move = BoardAnalyzer.FindMove(simBoard, rawEvent);
                    move.Execute(simBoard);
                }
            }

            // Kiểm tra trạng thái cuối cùng hợp lệ (phải có đủ 2 Vua)
            if (BoardAnalyzer.FindKingPosition(simBoard, PieceColor.White) == null ||
                BoardAnalyzer.FindKingPosition(simBoard, PieceColor.Black) == null)
            {
                throw new SaveCorruptedException("Trạng thái bàn cờ sau khi khôi phục thiếu quân Vua.");
            }
        }

        public static void ParseCardEvent(string rawEvent, out string boardText, out string description)
        {
            if (!rawEvent.StartsWith(CardMark, StringComparison.Ordinal))
                throw new SaveCorruptedException("Định dạng sự kiện thẻ bài không hợp lệ.");

            string payload = rawEvent[CardMark.Length..];
            int sepIndex = payload.IndexOf('|');
            if (sepIndex <= 0)
                throw new SaveCorruptedException("Sự kiện thẻ bài trong file lưu thiếu dấu phân cách '|' hoặc thiếu thế cờ.");

            boardText = payload[..sepIndex];
            description = payload[(sepIndex + 1)..];
            if (string.IsNullOrWhiteSpace(boardText))
                throw new SaveCorruptedException("Thế cờ trong sự kiện thẻ bài bị trống.");
        }

        public static PieceColor ParseTurnEvent(string rawEvent)
        {
            if (!rawEvent.StartsWith(TurnMark, StringComparison.Ordinal))
                throw new SaveCorruptedException("Định dạng sự kiện lượt đi kép không hợp lệ.");

            string value = rawEvent[TurnMark.Length..];
            if (string.Equals(value, nameof(PieceColor.White), StringComparison.Ordinal))
                return PieceColor.White;
            if (string.Equals(value, nameof(PieceColor.Black), StringComparison.Ordinal))
                return PieceColor.Black;

            throw new SaveCorruptedException($"Màu quân không hợp lệ trong sự kiện '{TurnMark}': '{value}'.");
        }

        private static BoardState CreateStandardInitialBoard()
        {
            return Patterns.PieceFactory.CreateBoardFromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR");
        }
    }
}
