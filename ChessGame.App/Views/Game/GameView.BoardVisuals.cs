using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ChessGame.App.Views.Dialogs;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.App.Views
{
    public partial class GameView
    {
        private readonly Image?[,] _cellPieceImages = new Image?[8, 8];

        private void CapNhatGiaoDienBanCo()
        {
            if (_cells == null) return;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var btn = _cells[r, c];
                    if (btn == null || btn.IsDisposed) continue;

                    var pos = new Position(r, c);
                    bool isLightSquare = (r + c) % 2 == 0;
                    Color baseColor = isLightSquare ? ThemeManager.BoardLight : ThemeManager.BoardDark;

                    if (_isTargetingCard && _cardFirstTargetPos == pos)
                        btn.BackColor = Color.FromArgb(140, 210, 255);
                    else if (_checkedKingPos != null && _checkedKingPos == pos)
                        btn.BackColor = Color.FromArgb(232, 92, 92);
                    else if (_selectedPos == pos)
                        btn.BackColor = Color.FromArgb(246, 246, 105);
                    else if (_hintMove != null && (_hintMove.From == pos || _hintMove.To == pos))
                        btn.BackColor = Color.FromArgb(120, 190, 250);
                    else if (_lastMove != null && (_lastMove.From == pos || _lastMove.To == pos))
                        btn.BackColor = BlendColor(baseColor, Color.FromArgb(245, 224, 95), 0.45f);
                    else
                        btn.BackColor = baseColor;

                    // Tắt BackgroundImage mặc định (vốn scale mờ và sát đáy) để tự vẽ nét cao
                    if (btn.BackgroundImage != null)
                        btn.BackgroundImage = null;

                    var piece = _board.GetPieceAt(pos);
                    if (piece != null)
                    {
                        string prefix = piece.Color == PieceColor.White ? "w_" : "b_";
                        string key = prefix + piece.Type.ToString().ToLower();
                        _cellPieceImages[r, c] = _pieceImages.GetValueOrDefault(key);
                    }
                    else
                    {
                        _cellPieceImages[r, c] = null;
                    }

                    btn.Invalidate();
                }
            }
        }

        private void PaintCellOverlays(Button btn, int logicalR, int logicalC, Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var pos = new Position(logicalR, logicalC);

            int visR = _isBoardFlipped ? 7 - logicalR : logicalR;
            int visC = _isBoardFlipped ? 7 - logicalC : logicalC;
            bool isLightSquare = (logicalR + logicalC) % 2 == 0;
            Color coordColor = isLightSquare ? ThemeManager.BoardDark : ThemeManager.BoardLight;

            float coordFontSize = Math.Max(8f, btn.Width * 0.13f);
            using var coordFont = new Font("Consolas", coordFontSize, FontStyle.Bold);
            using var coordBrush = new SolidBrush(coordColor);

            if (visC == 0)
            {
                string rankText = (8 - logicalR).ToString();
                g.DrawString(rankText, coordFont, coordBrush, 4, 3);
            }
            if (visR == 7)
            {
                string fileText = ((char)('a' + logicalC)).ToString();
                var textSize = g.MeasureString(fileText, coordFont);
                g.DrawString(fileText, coordFont, coordBrush, btn.Width - textSize.Width - 3, btn.Height - textSize.Height - 2);
            }

            // Vẽ quân cờ bằng HighQualityBicubic + lề đệm dưới để không bị mờ và không cắt đế quân
            var pieceImg = _cellPieceImages[logicalR, logicalC];
            if (pieceImg != null && pieceImg.Width > 0 && pieceImg.Height > 0)
            {
                int padX = Math.Max(5, (int)Math.Round(btn.Width * 0.08f));
                int padTop = Math.Max(4, (int)Math.Round(btn.Height * 0.07f));
                int padBottom = Math.Max(6, (int)Math.Round(btn.Height * 0.095f));

                int availW = Math.Max(8, btn.Width - padX * 2);
                int availH = Math.Max(8, btn.Height - padTop - padBottom);

                float scale = Math.Min((float)availW / pieceImg.Width, (float)availH / pieceImg.Height);
                int drawW = Math.Max(1, (int)Math.Round(pieceImg.Width * scale));
                int drawH = Math.Max(1, (int)Math.Round(pieceImg.Height * scale));
                int drawX = padX + (availW - drawW) / 2;
                int drawY = padTop + (availH - drawH) / 2;

                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;

                g.DrawImage(pieceImg, new Rectangle(drawX, drawY, drawW, drawH));
            }

            if (_isTargetingCard && _cardHighlightSquares.Contains(pos))
            {
                int ringInset = 5;
                var activeCard = GetHeldCard(_targetingCasterColor);
                Color ringColor = activeCard != null ? GetCardColor(activeCard) : Color.FromArgb(182, 54, 54);
                using var ringPen = new Pen(ringColor, 3.6f);
                g.DrawEllipse(ringPen, ringInset, ringInset, btn.Width - ringInset * 2, btn.Height - ringInset * 2);
                return;
            }

            if (_currentValidMoves.Any(m => m.To == pos))
            {
                var targetPiece = _board.GetPieceAt(pos);
                if (targetPiece == null)
                {
                    int dotSize = Math.Max(16, btn.Width / 4);
                    int dx = (btn.Width - dotSize) / 2;
                    int dy = (btn.Height - dotSize) / 2;
                    using var dotBrush = new SolidBrush(Color.FromArgb(115, 42, 42, 42));
                    g.FillEllipse(dotBrush, dx, dy, dotSize, dotSize);
                }
                else
                {
                    int ringInset = 5;
                    using var ringPen = new Pen(Color.FromArgb(155, 195, 55, 55), 3.4f);
                    g.DrawEllipse(ringPen, ringInset, ringInset, btn.Width - ringInset * 2, btn.Height - ringInset * 2);
                }
            }
        }

        private static Color BlendColor(Color c1, Color c2, float ratio)
        {
            int r = (int)(c1.R * (1 - ratio) + c2.R * ratio);
            int g = (int)(c1.G * (1 - ratio) + c2.G * ratio);
            int b = (int)(c1.B * (1 - ratio) + c2.B * ratio);
            return Color.FromArgb(r, g, b);
        }

        // ==================== ĐỒNG HỒ VÁN ĐẤU ====================
        private void StartMatchClock()
        {
            if (_isUnlimitedTime) return;

            _clockTimer?.Stop();
            _clockTimer ??= new System.Windows.Forms.Timer { Interval = 1000 };
            _clockTimer.Tick -= OnMatchClockTick;
            _clockTimer.Tick += OnMatchClockTick;
            _clockTimer.Start();
        }

        private void OnMatchClockTick(object? sender, EventArgs e)
        {
            if (_isUnlimitedTime || _gameStatus is not (GameStatus.Playing or GameStatus.Check))
            {
                _clockTimer?.Stop();
                return;
            }

            if (_board.CurrentTurn == PieceColor.White)
            {
                if (_whiteSeconds > 0) _whiteSeconds--;
                UpdateClockLabels();
                if (_whiteSeconds == 0)
                    HandleTimeout(PieceColor.White);
            }
            else
            {
                if (_blackSeconds > 0) _blackSeconds--;
                UpdateClockLabels();
                if (_blackSeconds == 0)
                    HandleTimeout(PieceColor.Black);
            }
        }

        // ==================== TẠM DỪNG ====================
        private bool _isPaused;

        private void BtnPause_Click(object? sender, EventArgs e)
        {
            if (_isPaused || _gameStatus is not (GameStatus.Playing or GameStatus.Check)) return;

            _isPaused = true;
            _clockTimer?.Stop();
            pnlBoardGrid.Visible = false;   // che bàn cờ để không ai ngồi nghĩ khi đồng hồ đã dừng

            GameModalDialogs.ShowGameDialog(this.FindForm(), "Đã tạm dừng",
                "Đồng hồ đang dừng và bàn cờ được che lại.", isConfirm: false, confirmText: "Chơi tiếp");

            pnlBoardGrid.Visible = true;
            _isPaused = false;
            StartMatchClock();
        }

        // Bot nghĩ xong lúc đang tạm dừng thì chờ, bấm Chơi tiếp mới đi
        private async Task WaitWhilePaused()
        {
            while (_isPaused) await Task.Delay(100);
        }

        // Một bên hết giờ. Theo luật FIDE: nếu bên kia không đủ quân để chiếu hết thì HÒA, ngược lại bên kia THẮNG.
        private void HandleTimeout(PieceColor flaggedSide)
        {
            PieceColor otherSide = flaggedSide == PieceColor.White ? PieceColor.Black : PieceColor.White;
            _clockTimer?.Stop();
            AudioManager.PlayGameOver();

            if (!CanStillCheckmate(otherSide))
            {
                _gameStatus = GameStatus.Draw;
                UpdateTurnStatusPanel("⌛ HẾT GIỜ - HÒA", $"{GetPlayerName(otherSide)} không đủ quân để chiếu hết.");
                ConcludeMatch(null, $"{GetPlayerName(flaggedSide)} hết giờ nhưng đối thủ không đủ quân chiếu hết. Ván cờ hòa!", isDraw: true);
                return;
            }

            _gameStatus = GameStatus.Checkmate;
            UpdateTurnStatusPanel($"⌛ HẾT GIỜ! {GetPlayerName(otherSide).ToUpper()} THẮNG", $"{GetPlayerName(flaggedSide)} đã hết thời gian suy nghĩ.");
            ConcludeMatch(otherSide, $"Hết giờ! {GetPlayerName(otherSide)} giành chiến thắng ván đấu.", isDraw: false);
        }

        // Chỉ còn Vua, hoặc Vua + 1 Mã/Tượng -> không thể chiếu hết
        private bool CanStillCheckmate(PieceColor side)
        {
            var pieces = _board.GetAllPieces(side).Where(p => p.Type != PieceType.King).ToList();
            if (pieces.Count == 0) return false;
            if (pieces.Count == 1 && pieces[0].Type is PieceType.Bishop or PieceType.Knight) return false;
            return true;
        }


        private void UpdateClockLabels()
        {
            if (_isUnlimitedTime)
            {
                lblBottomPlayerClock.Text = "∞";
                lblTopPlayerClock.Text = "∞";
                return;
            }

            int bottomSec = BottomStripColor == PieceColor.White ? _whiteSeconds : _blackSeconds;
            int topSec = TopStripColor == PieceColor.White ? _whiteSeconds : _blackSeconds;
            lblBottomPlayerClock.Text = FormatClock(bottomSec);
            lblTopPlayerClock.Text = FormatClock(topSec);
        }

        private static string FormatClock(int seconds) => $"{seconds / 60:D2}:{seconds % 60:D2}";

        // ==================== THỐNG KÊ QUÂN ĐÃ ĂN & BIÊN BẢN ====================
        private void UpdateCapturedDisplays()
        {
            int whiteScore = _capturedByWhite.Sum(BoardAnalyzer.GetPiecePoint);
            int blackScore = _capturedByBlack.Sum(BoardAnalyzer.GetPiecePoint);

            string whiteDiff = whiteScore > blackScore ? $"  (+{whiteScore - blackScore})" : string.Empty;
            string blackDiff = blackScore > whiteScore ? $"  (+{blackScore - whiteScore})" : string.Empty;

            string whiteText = _capturedByWhite.Count > 0
                ? $"Đã ăn: {FormatCapturedIcons(_capturedByWhite, isBlackVictim: true)}{whiteDiff}"
                : GetSideVietnamese(PieceColor.White);

            string blackText = _capturedByBlack.Count > 0
                ? $"Đã ăn: {FormatCapturedIcons(_capturedByBlack, isBlackVictim: false)}{blackDiff}"
                : GetSideVietnamese(PieceColor.Black);

            lblBottomPlayerSub.Text = BottomStripColor == PieceColor.White ? whiteText : blackText;
            lblTopPlayerSub.Text = TopStripColor == PieceColor.White ? whiteText : blackText;
        }

        private static string FormatCapturedIcons(List<PieceType> list, bool isBlackVictim)
        {
            var ordered = list.OrderByDescending(BoardAnalyzer.GetPiecePoint);
            return string.Concat(ordered.Select(t => (t, isBlackVictim) switch
            {
                (PieceType.Queen, true) => "♛",
                (PieceType.Rook, true) => "♜",
                (PieceType.Bishop, true) => "♝",
                (PieceType.Knight, true) => "♞",
                (PieceType.Pawn, true) => "♟",
                (PieceType.Queen, false) => "♕",
                (PieceType.Rook, false) => "♖",
                (PieceType.Bishop, false) => "♗",
                (PieceType.Knight, false) => "♘",
                _ => "♙"
            }));
        }

        private void RefreshTurnBannerAfterMove()
        {
            if (_gameStatus == GameStatus.Checkmate)
            {
                PieceColor winnerSide = _board.CurrentTurn == PieceColor.White ? PieceColor.Black : PieceColor.White;
                string winnerName = GetPlayerName(winnerSide);
                UpdateTurnStatusPanel(
                    $"🏆 {winnerName.ToUpper()} CHIẾU BÍ!",
                    $"{GetSideVietnamese(winnerSide)} đã giành chiến thắng!"
                );
            }
            else if (_gameStatus is GameStatus.Stalemate or GameStatus.Draw)
            {
                UpdateTurnStatusPanel("🤝 TRẬN ĐẤU HÒA", "Hai bên bất phân thắng bại.");
            }
            else if (_gameStatus == GameStatus.Check)
            {
                PieceColor checkedSide = _board.CurrentTurn;
                UpdateTurnStatusPanel(
                    $"⚠ {GetPlayerName(checkedSide).ToUpper()} ĐANG BỊ CHIẾU!",
                    $"Hãy bảo vệ Vua {GetSideVietnamese(checkedSide)} ngay lập tức."
                );
            }
            else
            {
                PieceColor turnSide = _board.CurrentTurn;
                UpdateTurnStatusPanel(
                    $"●  LƯỢT {GetPlayerName(turnSide).ToUpper()} ({GetSideVietnamese(turnSide).ToUpper()})",
                    $"Chọn quân cờ {GetSideVietnamese(turnSide)} để thực hiện nước đi"
                );
            }

            pnlBottomPlayerCard.Invalidate();
            pnlTopPlayerCard.Invalidate();
            lblBottomPlayerClock.Invalidate();
            lblTopPlayerClock.Invalidate();
            pnlTurnBanner.Invalidate();
        }

        private void UpdateTurnStatusPanel(string title, string sub)
        {
            lblTurnStatus.Text = title;
            lblTurnSub.Text = sub;

            if (!_isAnalysisMode && (_gameStatus is GameStatus.Check or GameStatus.Checkmate))
            {
                lblTurnStatus.ForeColor = Color.FromArgb(195, 50, 50);
            }
            else
            {
                lblTurnStatus.Tag = "primary";
                ThemeManager.ApplyTheme(lblTurnStatus);
            }
        }

        private void AppendMoveNotation(PieceColor moverColor, string notation)
        {
            int plyIndex = Math.Max(0, _analysisTimeline.Count - 1);

            if (moverColor == PieceColor.White)
            {
                _turnCounter++;
                _moveNotations.Add($"{_turnCounter,2}. {notation,-9}");
                _historyLineEndPly.Add(plyIndex);
            }
            else if (_moveNotations.Count > 0 && !_moveNotations[^1].StartsWith("[") && !_moveNotations[^1].StartsWith("   └"))
            {
                _moveNotations[^1] = $"{_moveNotations[^1]} {notation}";
                if (_historyLineEndPly.Count > 0)
                    _historyLineEndPly[^1] = plyIndex;
            }
            else
            {
                if (_turnCounter == 0) _turnCounter = 1;
                _moveNotations.Add($"{_turnCounter,2}. ...       {notation}");
                _historyLineEndPly.Add(plyIndex);
            }

            lstMoveHistory.BeginUpdate();
            lstMoveHistory.Items.Clear();
            foreach (var line in _moveNotations)
            {
                lstMoveHistory.Items.Add(line);
            }
            if (lstMoveHistory.Items.Count > 0)
            {
                lstMoveHistory.TopIndex = lstMoveHistory.Items.Count - 1;
            }
            lstMoveHistory.EndUpdate();
        }

        private void AppendSystemLog(string note)
        {
            LogArcadeEvent("log:" + note);
            int plyIndex = Math.Max(0, _analysisTimeline.Count - 1);
            const int maxLineChars = 34;

            var wrappedLines = new List<string>();
            if (note.Length <= maxLineChars)
            {
                wrappedLines.Add(note);
            }
            else
            {
                int splitIdx = note.LastIndexOf(' ', maxLineChars);
                if (splitIdx <= 6) splitIdx = maxLineChars;
                wrappedLines.Add(note[..splitIdx].TrimEnd());
                string rest = note[splitIdx..].TrimStart();
                if (!string.IsNullOrEmpty(rest))
                    wrappedLines.Add($"   └ {rest}");
            }

            lstMoveHistory.BeginUpdate();
            foreach (var line in wrappedLines)
            {
                _moveNotations.Add(line);
                _historyLineEndPly.Add(plyIndex);
                lstMoveHistory.Items.Add(line);
            }
            if (lstMoveHistory.Items.Count > 0)
            {
                lstMoveHistory.TopIndex = lstMoveHistory.Items.Count - 1;
            }
            lstMoveHistory.EndUpdate();
        }
    }
}