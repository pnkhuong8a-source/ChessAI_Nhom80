using System;
using System.Drawing;
using System.Linq;
using ChessGame.App.Views.Dialogs;
using ChessGame.Core.Arcade;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.App.Views
{
    public partial class GameView
    {
        private void TryTriggerTwentyTotalMovesDraft()
        {
            if (!_isEntertainmentMode) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;
            if (_totalPliesCount <= 0 || _totalPliesCount % 20 != 0) return;
            if (_totalPliesCount == _lastMilestoneProcessed) return;

            _lastMilestoneProcessed = _totalPliesCount;
            int currentTier = Math.Clamp(_totalPliesCount / 20, 1, 4);

            bool wasClockRunning = _clockTimer?.Enabled ?? false;
            _clockTimer?.Stop();

            if (_isLocalPvP)
            {
                foreach (var side in new[] { PieceColor.White, PieceColor.Black })
                    LetPlayerDraftCard(side, currentTier, isPrivate: true,
                        $"Lượt rút thẻ riêng của {GetPlayerName(side)} • Nhấn nút bên dưới để mở bài");
            }
            else
            {
                LetPlayerDraftCard(_humanColor, currentTier, isPrivate: false,
                    $"Mốc {_totalPliesCount} nước tổng mở khóa bộ thẻ Cấp {currentTier} (tối đa Cấp 4).");

                var botOffers = TacticalCardCatalog.DrawThreeDistinctCardsForTier(_arcadeDeck, currentTier);
                var botPicked = botOffers
                    .OrderByDescending(c => ArcadeCardEngine.ScoreCardUsabilityForColor(_board, _botColor, c))
                    .First();

                var existingBotCard = GetPlayer(_botColor).HeldCard;
                if (existingBotCard == null || botPicked.Tier >= existingBotCard.Tier)
                {
                    GetPlayer(_botColor).HeldCard = botPicked;
                    GetPlayer(_botColor).IsCardHidden = true;
                    _botCardHeldTurns = 0;
                    _pendingBotDrawNotice = $"♠ {GetPlayerName(_botColor)} vừa rút 1 Thẻ Chiến Thuật Cấp {botPicked.Tier}!";
                }
            }
            AppendSystemLog($"[♠ Mốc {_totalPliesCount}: Hai bên rút thẻ C{currentTier}]");

            if (wasClockRunning && !_clock.IsUnlimited && _gameStatus is GameStatus.Playing or GameStatus.Check)
            {
                _clockTimer?.Start();
            }

            _isTargetingCard = false;
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            UpdateTopBarBadge();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();
            CapNhatGiaoDienBanCo();
        }

        // Cho một người chơi xem 3 thẻ và chọn 1. isPrivate: chơi chung máy nên thẻ được úp lại, tránh lộ bài.
        private void LetPlayerDraftCard(PieceColor side, int tier, bool isPrivate, string hint)
        {
            var player = GetPlayer(side);
            string sideTag = side == PieceColor.White ? "♔ PHE TRẮNG" : "♚ PHE ĐEN";
            var picked = GameModalDialogs.ShowThreeCardDraftDialog(
                owner: this.FindForm(),
                threeCards: TacticalCardCatalog.DrawThreeDistinctCardsForTier(_arcadeDeck, tier),
                totalPlyMilestone: _totalPliesCount,
                tierLevel: tier,
                drawerLabel: $"{sideTag} ({player.Name.ToUpper()})",
                privacyHint: hint,
                existingHeldCard: player.HeldCard,
                requireRevealFirst: isPrivate);

            if (picked == null) return;
            player.HeldCard = picked;
            player.IsCardHidden = isPrivate;
        }

        private void UpdateHeldCardUI()
        {
            if (pnlHeldCardBox == null || lblHeldCardTier == null || lblHeldCardName == null || btnUseHeldCard == null)
                return;

            PieceColor activeSide = ActiveControlColor;
            string sideOwnerLabel = _isLocalPvP
                ? $"THẺ CỦA {GetPlayerName(activeSide).ToUpper()}"
                : "THẺ BÀI CỦA BẠN";

            var heldCard = GetPlayer(activeSide).HeldCard;
            bool hidden = GetPlayer(activeSide).IsCardHidden;

            if (btnToggleCardPrivacy != null)
            {
                btnToggleCardPrivacy.Visible = heldCard != null;
                btnToggleCardPrivacy.Text = hidden ? "◎ Hiện" : "✕ Ẩn";
            }

            if (heldCard == null)
            {
                int nextMilestone = ((_totalPliesCount / 20) + 1) * 20;
                int nextTier = Math.Clamp(nextMilestone / 20, 1, 4);

                lblHeldCardTier.Text = $"{sideOwnerLabel} (MỐC {nextMilestone} • CẤP {nextTier})";
                lblHeldCardName.Text = "Chưa có thẻ bài đang giữ";
                lblHeldCardName.ForeColor = ThemeManager.TextMuted;

                btnUseHeldCard.Text = $"Rút thẻ Cấp {nextTier} ở mốc {nextMilestone} nước";
                btnUseHeldCard.Enabled = false;
                btnUseHeldCard.BackColor = Color.FromArgb(228, 222, 208);
                btnUseHeldCard.ForeColor = Color.FromArgb(120, 110, 96);
            }
            else
            {
                Color accent = GetCardColor(heldCard);
                lblHeldCardTier.Text = $"{sideOwnerLabel} • {heldCard.TierName}";

                if (hidden)
                {
                    lblHeldCardName.Text = $"♠ Thẻ Cấp {heldCard.Tier} (Đang ẩn để tránh lộ bài)";
                    lblHeldCardName.ForeColor = accent;

                    btnUseHeldCard.UseMnemonic = false;
                    btnUseHeldCard.Text = "Nhấn Hiện thẻ để xem & kích hoạt";
                    btnUseHeldCard.Enabled = !_isAiThinking && (_gameStatus is GameStatus.Playing or GameStatus.Check);
                    btnUseHeldCard.BackColor = Color.FromArgb(120, 106, 86);
                    btnUseHeldCard.ForeColor = Color.White;
                }
                else
                {
                    lblHeldCardName.UseMnemonic = false;
                    lblHeldCardName.Text = $"{heldCard.Symbol} {heldCard.Name}\n{heldCard.Description}";
                    lblHeldCardName.ForeColor = accent;

                    bool canActivate = !_isAiThinking
                                       && _board.CurrentTurn == activeSide
                                       && (_gameStatus is GameStatus.Playing or GameStatus.Check);

                    if (_isTargetingCard)
                    {
                        btnUseHeldCard.Text = "✕ Hủy chọn mục tiêu thẻ";
                        btnUseHeldCard.Enabled = true;
                        btnUseHeldCard.BackColor = Color.FromArgb(185, 58, 58);
                        btnUseHeldCard.ForeColor = Color.White;
                    }
                    else
                    {
                        btnUseHeldCard.Text = "⚡ Dùng thẻ";
                        btnUseHeldCard.Enabled = canActivate;
                        btnUseHeldCard.BackColor = canActivate ? accent : Color.FromArgb(200, 195, 185);
                        btnUseHeldCard.ForeColor = Color.White;
                    }
                }
            }

            pnlHeldCardBox.Invalidate();
            UpdateTopCardBadgeUI();
        }

        private void UpdateTopCardBadgeUI()
        {
            if (lblTopPlayerCardBadge == null || lblTopPlayerCardBadge.IsDisposed) return;

            var topCard = GetPlayer(TopStripColor).HeldCard;
            if (topCard == null)
            {
                lblTopPlayerCardBadge.Text = "♠ Chưa có thẻ";
                lblTopPlayerCardBadge.BackColor = Color.FromArgb(236, 230, 218);
                lblTopPlayerCardBadge.ForeColor = ThemeManager.TextMuted;
            }
            else
            {
                Color accent = GetCardColor(topCard);
                lblTopPlayerCardBadge.Text = $"♠ Thẻ Cấp {topCard.Tier}";
                lblTopPlayerCardBadge.BackColor = BlendColor(Color.White, accent, 0.16f);
                lblTopPlayerCardBadge.ForeColor = accent;
            }

            lblTopPlayerCardBadge.Invalidate();
        }

        private void BtnUseHeldCard_Click(object? sender, EventArgs e)
        {
            if (_isAnalysisMode) return;
            PieceColor casterSide = ActiveControlColor;
            var card = GetPlayer(casterSide).HeldCard;
            if (card == null || _isAiThinking || _board.CurrentTurn != casterSide) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            if (GetPlayer(casterSide).IsCardHidden)
            {
                GetPlayer(casterSide).IsCardHidden = false;
                UpdateHeldCardUI();
                return;
            }

            if (_isTargetingCard)
            {
                _isTargetingCard = false;
                _cardFirstTargetPos = null;
                _cardHighlightSquares.Clear();
                UpdateHeldCardUI();
                RefreshTurnBannerAfterMove();
                CapNhatGiaoDienBanCo();
                return;
            }

            if (ArcadeCardEngine.IsInstantEffect(card.Effect))
            {
                var instantResult = ArcadeCardEngine.ExecuteInstantCard(_board, casterSide, card);
                if (!instantResult.Success)
                {
                    GameModalDialogs.ShowGameDialog(
                        this.FindForm(),
                        "Không thể dùng thẻ",
                        instantResult.FailureMessage ?? "Không đủ điều kiện kích hoạt thẻ.",
                        isConfirm: false,
                        confirmText: "OK");
                    return;
                }

                if (instantResult.GrantsExtraTurn)
                    GetPlayer(casterSide).HasExtraTurn = true;

                ConsumeHeldCardAndFinishEffect(casterSide, instantResult.Description);
                return;
            }

            BeginCardTargetSelection(card, casterSide);
        }

        private void BeginCardTargetSelection(TacticalCard card, PieceColor casterColor)
        {
            _targetingCasterColor = casterColor;
            _selectedPos = null;
            _currentValidMoves.Clear();
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            var validTargets = ArcadeCardEngine.GetInitialTargetSquares(_board, casterColor, card);
            if (validTargets.Count == 0)
            {
                GameModalDialogs.ShowGameDialog(
                    this.FindForm(),
                    "Chưa có mục tiêu hợp lệ",
                    $"Hiện tại trên bàn cờ chưa có quân phù hợp để dùng thẻ [{card.Name}]. Thẻ vẫn được giữ lại!",
                    isConfirm: false,
                    confirmText: "OK");
                return;
            }

            _cardHighlightSquares.AddRange(validTargets);
            _isTargetingCard = true;
            UpdateHeldCardUI();
            UpdateTurnStatusPanel($"♠ DÙNG THẺ: {card.Name.ToUpper()}", "Chọn ô được khoanh tròn trên bàn cờ");
            CapNhatGiaoDienBanCo();
        }

        private void HandleCardTargetSquareClick(Position clickedPos)
        {
            PieceColor casterColor = _targetingCasterColor;
            var card = GetPlayer(casterColor).HeldCard;
            if (card == null) return;

            if (!_cardHighlightSquares.Contains(clickedPos))
            {
                var p = _board.GetPieceAt(clickedPos);
                if (p != null && p.Color == casterColor && _cardFirstTargetPos != null)
                {
                    BeginCardTargetSelection(card, casterColor);
                }
                return;
            }

            // Thẻ phải chọn 2 ô: thẻ tự cho biết lời nhắc, giao diện không cần biết đó là thẻ nào
            string? secondStepHint = ArcadeCardEngine.GetSecondStepHint(card);
            if (secondStepHint != null && _cardFirstTargetPos == null)
            {
                _cardFirstTargetPos = clickedPos;
                _cardHighlightSquares.Clear();
                _cardHighlightSquares.AddRange(
                    ArcadeCardEngine.GetSecondStepTargetSquares(_board, casterColor, card, clickedPos));

                UpdateTurnStatusPanel($"{card.Symbol} {card.Name.ToUpper()}", secondStepHint);
                CapNhatGiaoDienBanCo();
                return;
            }

            // Thử thẻ trên bản nháp trước: nếu làm Vua của mình bị chiếu thì không cho dùng
            var banNhap = BoardAnalyzer.CloneBoardForSimulation(_board);
            ArcadeCardEngine.ExecuteTargetedCard(banNhap, casterColor, card, clickedPos, _cardFirstTargetPos);
            if (RuleEngine.IsKingInCheck(banNhap, casterColor))
            {
                UpdateTurnStatusPanel("⚠ KHÔNG DÙNG THẺ Ở ĐÂY ĐƯỢC", "Vua của bạn sẽ bị chiếu. Hãy chọn ô khác.");
                return;
            }

            var execResult = ArcadeCardEngine.ExecuteTargetedCard(_board, casterColor, card, clickedPos, _cardFirstTargetPos);
            if (execResult.Success)
            {
                if (execResult.CapturedPiece != null)
                    GetPlayer(casterColor).Capture(execResult.CapturedPiece.Value);

                ConsumeHeldCardAndFinishEffect(casterColor, execResult.Description);
            }
        }

        private void ConsumeHeldCardAndFinishEffect(PieceColor casterColor, string statusNote)
        {
            var activatedCard = GetPlayer(casterColor).HeldCard;
            string usedName = activatedCard?.Name ?? "Thẻ chiến thuật";
            int usedTier = activatedCard?.Tier ?? 1;
            string actorName = GetPlayerName(casterColor);
            string shortActor = (!_isLocalPvP && casterColor == _botColor) ? "Bot" : actorName;

            GetPlayer(casterColor).HeldCard = null;
            GetPlayer(casterColor).IsCardHidden = true;
            _isTargetingCard = false;
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            UpdateStatusAfterCard(casterColor);

            CapNhatGiaoDienBanCo();
            pnlBoardGrid.Update();

            if (_gameStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
            {
                _clockTimer?.Stop();
                AudioManager.PlayGameOver();
            }
            else
            {
                AudioManager.PlayCapture();
            }

            UpdateCapturedDisplays();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();

            RecordCardUse($"{actorName} dùng thẻ [{usedName}]");

            if (activatedCard != null)
            {
                ShowCardActivationBroadcast(actorName, activatedCard, statusNote);
            }
            AppendSystemLog($"[♠ {shortActor}] {usedName} (C{usedTier})");
            if (!string.IsNullOrWhiteSpace(statusNote))
                AppendSystemLog($"  └ {statusNote}");

            RefreshTurnBannerAfterMove();
            UpdateTurnStatusPanel($"📢 {actorName.ToUpper()} DÙNG: {usedName.ToUpper()}", statusNote);

            ConcludeIfGameOver();
        }

        // Cập nhật trạng thái ván sau khi một bên dùng thẻ
        private void UpdateStatusAfterCard(PieceColor casterColor)
        {
            (_gameStatus, PieceColor? checkedSide) = RuleEngine.EvaluateAfterCard(_board, casterColor);
            _checkedKingPos = checkedSide == null ? null : BoardAnalyzer.FindKingPosition(_board, checkedSide.Value);
        }

        private void ShowCardActivationBroadcast(string actorTitle, TacticalCard card, string detailMessage)
        {
            if (pnlCardBroadcast == null || lblBroadcastHeader == null || lblBroadcastCardTitle == null || lblBroadcastDetail == null)
                return;

            Color accent = GetCardColor(card);
            _broadcastAccent = accent;
            lblBroadcastHeader.Text = $"📢 CÔNG KHAI THẺ BÀI • {actorTitle.ToUpper()}";
            lblBroadcastHeader.ForeColor = accent;

            lblBroadcastCardTitle.Text = $"{card.Symbol} {card.Name}  ({card.TierName})";
            lblBroadcastDetail.Text = detailMessage;

            pnlCardBroadcast.Visible = true;
            pnlCardBroadcast.BringToFront();
            pnlCardBroadcast.Invalidate();

            _broadcastTimer?.Stop();
            _broadcastTimer ??= new System.Windows.Forms.Timer { Interval = 3200 };
            _broadcastTimer.Tick -= OnBroadcastTimerTick;
            _broadcastTimer.Tick += OnBroadcastTimerTick;
            _broadcastTimer.Start();
        }

        private void OnBroadcastTimerTick(object? sender, EventArgs e)
        {
            _broadcastTimer?.Stop();
            if (pnlCardBroadcast != null && !pnlCardBroadcast.IsDisposed)
            {
                pnlCardBroadcast.Visible = false;
            }
        }
    }
}