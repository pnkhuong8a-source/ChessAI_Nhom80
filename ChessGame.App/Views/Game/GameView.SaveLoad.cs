using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChessGame.Core.Enums;
using ChessGame.Core.Exceptions;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Rules;
using ChessGame.Core.Services;

namespace ChessGame.App.Views
{
    // Lưu ván đang chơi và mở lại.
    // Ý tưởng: file lưu ghi lại từng việc đã xảy ra theo thứ tự, khi mở thì làm lại y như vậy.
    public partial class GameView
    {
        // Nhật ký ván giải trí: nước đi, dùng thẻ, rút thẻ, đi kép
        private readonly List<string> _arcadeEvents = new();

        private void LogArcadeEvent(string text)
        {
            if (_isEntertainmentMode) _arcadeEvents.Add(text);
        }

        // Dùng thẻ xong: ghi lại cả bàn cờ, vì thẻ làm bàn cờ đổi mà không có nước đi nào
        private void RecordCardUse(string description)
        {
            LogArcadeEvent($"{GameSaveValidator.CardMark}{BoardAnalyzer.BoardToText(_board)}|{description}");
            RecordAnalysisPly(description);
        }

        private void GiveExtraTurn(PieceColor side)
        {
            LogArcadeEvent(GameSaveValidator.TurnMark + side);
            _board.SetCurrentTurn(side);
        }

        public void SaveMatch()
        {
            bool isPlaying = _gameStatus is GameStatus.Playing or GameStatus.Check;
            if (_matchConcluded || !isPlaying || _moveSnapshots.Count == 0) return;

            var moves = _isEntertainmentMode
                ? _arcadeEvents
                : _moveSnapshots.Select(s => BoardAnalyzer.MoveToText(s.Command)).ToList();

            var arcade = !_isEntertainmentMode ? null : new ArcadeSaveDto(
                _arcadeDeck, _white.HeldCard, _black.HeldCard,
                _white.HasExtraTurn, _black.HasExtraTurn, _botCardHeldTurns, _lastMilestoneProcessed,
                _white.Captured.ToList(), _black.Captured.ToList());

            try
            {
                _saves.SaveGame(_savePath,
                    new GameSaveDto(_config, moves, _clock.WhiteSeconds, _clock.BlackSeconds, _undoUsedCount, DateTime.Now, arcade));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ChessMessageBox.Show(this, ex.Message, "Không lưu được ván đấu", ChessMsgType.Error);
            }
        }

        private bool _isRestoring;

        private void RestoreMatch(GameSaveDto save)
        {
            _isRestoring = true;
            bool wasMuted = AudioManager.IsMuted;
            AudioManager.IsMuted = true;   // đi lại các nước cũ thì không phát tiếng
            try
            {
                foreach (string text in save.Moves) ReplayEvent(text);
            }
            finally
            {
                AudioManager.IsMuted = wasMuted;
                _isRestoring = false;
            }

            if (_isEntertainmentMode)
                RestoreCards(save.Arcade ?? throw new SaveCorruptedException("File lưu thiếu phần thẻ bài."));

            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _clock.Restore(save.WhiteSeconds, save.BlackSeconds);
            _undoUsedCount = save.UndoUsedCount;
            UpdateClockLabels();
        }

        // Làm lại một việc đã ghi trong file
        private void ReplayEvent(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new SaveCorruptedException("File lưu chứa sự kiện rỗng.");

            if (text.StartsWith(GameSaveValidator.CardMark, StringComparison.Ordinal))
            {
                GameSaveValidator.ParseCardEvent(text, out string boardText, out string description);
                BoardAnalyzer.LoadBoardText(_board, boardText);
                RecordCardUse(description);
            }
            else if (text.StartsWith(GameSaveValidator.LogMark, StringComparison.Ordinal))
                AppendSystemLog(text[GameSaveValidator.LogMark.Length..]);
            else if (text.StartsWith(GameSaveValidator.TurnMark, StringComparison.Ordinal))
                GiveExtraTurn(GameSaveValidator.ParseTurnEvent(text));
            else
                ThucHienNuocDi(BoardAnalyzer.FindMove(_board, text));
        }

        private void RestoreCards(ArcadeSaveDto arcade)
        {
            _arcadeDeck = arcade.Deck;
            _white.HeldCard = arcade.WhiteCard;
            _black.HeldCard = arcade.BlackCard;
            _white.HasExtraTurn = arcade.WhiteExtraTurn;
            _black.HasExtraTurn = arcade.BlackExtraTurn;
            _botCardHeldTurns = arcade.BotCardHeldTurns;
            _lastMilestoneProcessed = arcade.LastMilestone;

            _white.RestoreCaptured(arcade.CapturedByWhite);
            _black.RestoreCaptured(arcade.CapturedByBlack);
            UpdateCapturedDisplays();
        }
    }
}
