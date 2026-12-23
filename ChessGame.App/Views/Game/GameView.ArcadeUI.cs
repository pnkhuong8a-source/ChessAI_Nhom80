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

            var owner = this.FindForm();

            if (_isLocalPvP)
            {
                var whiteOffers = TacticalCardCatalog.DrawThreeDistinctCardsForTier(_arcadeDeck, currentTier);
                var pickedWhite = GameModalDialogs.ShowThreeCardDraftDialog(
                    owner: owner,
                    threeCards: whiteOffers,
                    totalPlyMilestone: _totalPliesCount,
                    tierLevel: currentTier,
                    drawerLabel: $"♔ PHE TRẮNG ({_whiteDisplayName.ToUpper()})",
                    privacyHint: $"Lượt rút thẻ riêng của {_whiteDisplayName} • Nhấn nút bên dưới để mở bài",
                    existingHeldCard: _whiteHeldCard,
                    requireRevealFirst: true);

                if (pickedWhite != null)
                {
                    SetHeldCard(PieceColor.White, pickedWhite);
                    SetCardHidden(PieceColor.White, true);
                }

                var blackOffers = TacticalCardCatalog.DrawThreeDistinctCardsForTier(_arcadeDeck, currentTier);
                var pickedBlack = GameModalDialogs.ShowThreeCardDraftDialog(
                    owner: owner,
                    threeCards: blackOffers,
                    totalPlyMilestone: _totalPliesCount,
                    tierLevel: currentTier,
                    drawerLabel: $"♚ PHE ĐEN ({_blackDisplayName.ToUpper()})",
                    privacyHint: $"Lượt rút thẻ riêng của {_blackDisplayName} • Nhấn nút bên dưới để mở bài",
                    existingHeldCard: _blackHeldCard,
                    requireRevealFirst: true);

                if (pickedBlack != null)
                {
                    SetHeldCard(PieceColor.Black, pickedBlack);
                    SetCardHidden(PieceColor.Black, true);
                }

                AppendSystemLog($"[🎴 Mốc {_totalPliesCount}: Hai bên rút thẻ C{currentTier}]");
            }
            else
            {
                var humanOffers = TacticalCardCatalog.DrawThreeDistinctCardsForTier(_arcadeDeck, currentTier);
                string humanSideTag = _humanColor == PieceColor.White ? "♔ PHE TRẮNG" : "♚ PHE ĐEN";
                var pickedHuman = GameModalDialogs.ShowThreeCardDraftDialog(
                    owner: owner,
                    threeCards: humanOffers,
                    totalPlyMilestone: _totalPliesCount,
                    tierLevel: currentTier,
                    drawerLabel: $"{humanSideTag} ({GetPlayerName(_humanColor).ToUpper()})",
                    privacyHint: $"Mốc {_totalPliesCount} nước tổng mở khóa bộ thẻ Cấp {currentTier} (tối đa Cấp 4).",
                    existingHeldCard: GetHeldCard(_humanColor),
                    requireRevealFirst: false);

                if (pickedHuman != null)
                {
                    SetHeldCard(_humanColor, pickedHuman);
                    SetCardHidden(_humanColor, false);
                }

                var botOffers = TacticalCardCatalog.DrawThreeDistinctCardsForTier(_arcadeDeck, currentTier);
                var botPicked = botOffers
                    .OrderByDescending(c => ArcadeCardEngine.ScoreCardUsabilityForColor(_board, _botColor, c))
                    .First();

                var existingBotCard = GetHeldCard(_botColor);
                if (existingBotCard == null || botPicked.Tier >= existingBotCard.Tier)
                {
                    SetHeldCard(_botColor, botPicked);
                    SetCardHidden(_botColor, true);
                    _botCardHeldTurns = 0;
                    _pendingBotDrawNotice = $"🎴 {GetPlayerName(_botColor)} vừa rút 1 Thẻ Chiến Thuật Cấp {botPicked.Tier}!";
                }

                AppendSystemLog($"[🎴 Mốc {_totalPliesCount}: Hai bên rút thẻ C{currentTier}]");
            }

            if (wasClockRunning && !_isUnlimitedTime && _gameStatus is GameStatus.Playing or GameStatus.Check)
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

        private void UpdateHeldCardUI()
        {
            if (pnlHeldCardBox == null || lblHeldCardTier == null || lblHeldCardName == null || btnUseHeldCard == null)
                return;

            PieceColor activeSide = ActiveControlColor;
            string sideOwnerLabel = _isLocalPvP
                ? $"THẺ CỦA {GetPlayerName(activeSide).ToUpper()}"
                : "THẺ BÀI CỦA BẠN";

            var heldCard = GetHeldCard(activeSide);
            bool hidden = IsCardHidden(activeSide);

            if (btnToggleCardPrivacy != null)
            {
                btnToggleCardPrivacy.Visible = heldCard != null;
                btnToggleCardPrivacy.Text = hidden ? "👁 Hiện" : "🙈 Ẩn";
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
                    lblHeldCardName.Text = $"🎴 Thẻ Cấp {heldCard.Tier} (Đang ẩn để tránh lộ bài)";
                    lblHeldCardName.ForeColor = accent;

                    btnUseHeldCard.Text = "👁 Nhấn Hiện thẻ để xem & kích hoạt";
                    btnUseHeldCard.Enabled = !_isAiThinking && (_gameStatus is GameStatus.Playing or GameStatus.Check);
                    btnUseHeldCard.BackColor = Color.FromArgb(120, 106, 86);
                    btnUseHeldCard.ForeColor = Color.White;
                }
                else
                {
                    lblHeldCardName.Text = $"{heldCard.Symbol} {heldCard.Name}";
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
                        btnUseHeldCard.Text = $"⚡ Dùng thẻ: {heldCard.Name}";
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

            var topCard = GetHeldCard(TopStripColor);
            if (topCard == null)
            {
                lblTopPlayerCardBadge.Text = "🎴 Chưa có thẻ";
                lblTopPlayerCardBadge.BackColor = Color.FromArgb(236, 230, 218);
                lblTopPlayerCardBadge.ForeColor = ThemeManager.TextMuted;
            }
            else
            {
                Color accent = GetCardColor(topCard);
                lblTopPlayerCardBadge.Text = $"🎴 Thẻ Cấp {topCard.Tier}";
                lblTopPlayerCardBadge.BackColor = BlendColor(Color.White, accent, 0.16f);
                lblTopPlayerCardBadge.ForeColor = accent;
            }

            lblTopPlayerCardBadge.Invalidate();
        }

        private void BtnUseHeldCard_Click(object? sender, EventArgs e)
        {
            if (_isAnalysisMode) return;
            PieceColor casterSide = ActiveControlColor;
            var card = GetHeldCard(casterSide);
            if (card == null || _isAiThinking || _board.CurrentTurn != casterSide) return;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            if (IsCardHidden(casterSide))
            {
                SetCardHidden(casterSide, false);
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
                {
                    if (casterSide == PieceColor.White) _whiteExtraTurnActive = true;
                    else _blackExtraTurnActive = true;
                }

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
            if (validTargets.Count == 0 || (card.Effect == TacticalCardEffect.AllySwap && validTargets.Count < 2))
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
            UpdateTurnStatusPanel($"🎴 DÙNG THẺ: {card.Name.ToUpper()}", "Chọn ô được khoanh tròn trên bàn cờ");
            CapNhatGiaoDienBanCo();
        }

        private void HandleCardTargetSquareClick(Position clickedPos)
        {
            PieceColor casterColor = _targetingCasterColor;
            var card = GetHeldCard(casterColor);
            if (card == null) return;

            var casterCaptures = casterColor == PieceColor.White ? _capturedByWhite : _capturedByBlack;

            if (!_cardHighlightSquares.Contains(clickedPos))
            {
                var p = _board.GetPieceAt(clickedPos);
                if (p != null && p.Color == casterColor && _cardFirstTargetPos != null)
                {
                    BeginCardTargetSelection(card, casterColor);
                }
                return;
            }

            if (card.Effect is TacticalCardEffect.AllySwap or TacticalCardEffect.KnightLeap && _cardFirstTargetPos == null)
            {
                var secondTargets = ArcadeCardEngine.GetSecondStepTargetSquares(_board, casterColor, card, clickedPos);
                if (secondTargets.Count == 0)
                {
                    BeginCardTargetSelection(card, casterColor);
                    return;
                }

                _cardFirstTargetPos = clickedPos;
                _cardHighlightSquares.Clear();
                _cardHighlightSquares.AddRange(secondTargets);

                if (card.Effect == TacticalCardEffect.AllySwap)
                    UpdateTurnStatusPanel("⇄ HOÁN ĐỔI VỊ TRÍ", "Chọn quân đồng minh thứ 2 để đổi chỗ");
                else
                    UpdateTurnStatusPanel("♞ BƯỚC NHẢY KỴ SĨ", "Chọn ô đích hình chữ L để dịch chuyển quân");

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
                    casterCaptures.Add(execResult.CapturedPiece.Value);

                ConsumeHeldCardAndFinishEffect(casterColor, execResult.Description);
            }
        }

        private void ConsumeHeldCardAndFinishEffect(PieceColor casterColor, string statusNote)
        {
            var activatedCard = GetHeldCard(casterColor);
            string usedName = activatedCard?.Name ?? "Thẻ chiến thuật";
            int usedTier = activatedCard?.Tier ?? 1;
            string actorName = GetPlayerName(casterColor);
            string shortActor = (!_isLocalPvP && casterColor == _botColor) ? "Bot" : actorName;
            PieceColor enemyColor = casterColor == PieceColor.White ? PieceColor.Black : PieceColor.White;

            SetHeldCard(casterColor, null);
            SetCardHidden(casterColor, true);
            _isTargetingCard = false;
            _cardFirstTargetPos = null;
            _cardHighlightSquares.Clear();

            var enemyStatus = RuleEngine.EvaluateGameStatus(_board, enemyColor);
            var casterStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);

            if (enemyStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
            {
                _gameStatus = enemyStatus;
                _checkedKingPos = enemyStatus == GameStatus.Checkmate ? BoardAnalyzer.FindKingPosition(_board, enemyColor) : null;
            }
            else if (casterStatus is GameStatus.Checkmate or GameStatus.Stalemate or GameStatus.Draw)
            {
                _gameStatus = casterStatus;
                _checkedKingPos = casterStatus == GameStatus.Checkmate ? BoardAnalyzer.FindKingPosition(_board, _board.CurrentTurn) : null;
            }
            else if (enemyStatus == GameStatus.Check)
            {
                _gameStatus = GameStatus.Playing;
                _checkedKingPos = BoardAnalyzer.FindKingPosition(_board, enemyColor);
            }
            else if (casterStatus == GameStatus.Check)
            {
                _gameStatus = GameStatus.Check;
                _checkedKingPos = BoardAnalyzer.FindKingPosition(_board, _board.CurrentTurn);
            }
            else
            {
                _gameStatus = GameStatus.Playing;
                _checkedKingPos = null;
            }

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

            RecordAnalysisPly($"{actorName} dùng thẻ [{usedName}]");

            if (activatedCard != null)
            {
                ShowCardActivationBroadcast(actorName, activatedCard, statusNote);
            }
            AppendSystemLog($"[🃏 {shortActor} dùng: {usedName} (C{usedTier})]");

            RefreshTurnBannerAfterMove();
            UpdateTurnStatusPanel($"📢 {actorName.ToUpper()} DÙNG: {usedName.ToUpper()}", statusNote);

            if (_gameStatus == GameStatus.Checkmate)
            {
                PieceColor winnerSide = enemyStatus == GameStatus.Checkmate ? casterColor : enemyColor;
                string winnerName = GetPlayerName(winnerSide);
                ConcludeMatch(
                    winnerSide: winnerSide,
                    reason: $"Chiếu bí! {winnerName} ({GetSideVietnamese(winnerSide)}) giành chiến thắng.",
                    isDraw: false);
            }
            else if (_gameStatus is GameStatus.Stalemate or GameStatus.Draw)
            {
                ConcludeMatch(
                    winnerSide: null,
                    reason: "Trận đấu kết thúc với tỷ số hòa!",
                    isDraw: true);
            }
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