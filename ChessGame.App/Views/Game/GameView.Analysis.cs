using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ChessGame.Core.Commands;
using ChessGame.Core.Entities;
using ChessGame.Core.Enums;
using ChessGame.Core.Rules;

namespace ChessGame.App.Views
{
    public partial class GameView
    {
        private void ResetAnalysisTimeline()
        {
            _plyEvalHistory.Clear();
            _analysisTimeline.Clear();
            _historyLineEndPly.Clear();

            double initEval = BoardAnalyzer.EvaluateBoardPositionScore(_board);
            _plyEvalHistory.Add(initEval);
            _analysisTimeline.Add(new AnalysisPlySnapshot
            {
                Board = BoardAnalyzer.CloneBoardForSimulation(_board),
                LastMove = null,
                CapturedByWhite = new List<PieceType>(),
                CapturedByBlack = new List<PieceType>(),
                Description = "Thế cờ xuất phát",
                EvalScore = initEval
            });
        }

        private void RecordAnalysisPly(string description)
        {
            double evalNow = BoardAnalyzer.EvaluateBoardPositionScore(_board);
            _plyEvalHistory.Add(evalNow);
            _analysisTimeline.Add(new AnalysisPlySnapshot
            {
                Board = BoardAnalyzer.CloneBoardForSimulation(_board),
                LastMove = _lastMove,
                CapturedByWhite = new List<PieceType>(_white.Captured),
                CapturedByBlack = new List<PieceType>(_black.Captured),
                Description = description,
                EvalScore = evalNow
            });
        }

        private Button CreateAnalysisNavButton(string text, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(236, 228, 212),
                ForeColor = Color.FromArgb(48, 38, 28),
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(185, 170, 145);
            btn.FlatAppearance.BorderSize = 1;
            SetRoundedRegion(btn, 8);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void EnterPostMatchAnalysisMode()
        {
            _isAnalysisMode = true;
            _selectedPos = null;
            _currentValidMoves.Clear();
            _hintMove = null;
            _isTargetingCard = false;
            _cardHighlightSquares.Clear();

            if (pnlHeldCardBox != null) pnlHeldCardBox.Visible = false;
            if (btnUndoMove != null) btnUndoMove.Visible = false;
            btnHint.Visible = false;
            btnResign.Enabled = false;
            btnPause.Enabled = false;

            if (pnlAnalysisBox != null) pnlAnalysisBox.Visible = true;
            if (btnAnaBestMove != null) btnAnaBestMove.Visible = !_isEntertainmentMode;

            pnlBottomPlayerCard.Invalidate();
            pnlTopPlayerCard.Invalidate();
            lblBottomPlayerClock.Invalidate();
            lblTopPlayerClock.Invalidate();

            LayoutMatchUI();
            JumpToAnalysisPly(_analysisTimeline.Count - 1);
        }

        private void JumpToAnalysisPly(int targetPly, bool syncHistorySelection = true)
        {
            if (!_isAnalysisMode || _analysisTimeline.Count == 0) return;

            _analysisPlyIndex = Math.Clamp(targetPly, 0, _analysisTimeline.Count - 1);
            _hintMove = null;

            var snap = _analysisTimeline[_analysisPlyIndex];
            _board = BoardAnalyzer.CloneBoardForSimulation(snap.Board);
            _lastMove = snap.LastMove;

            _white.RestoreCaptured(snap.CapturedByWhite);
            _black.RestoreCaptured(snap.CapturedByBlack);

            var evalStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _checkedKingPos = (evalStatus == GameStatus.Check || evalStatus == GameStatus.Checkmate)
                ? BoardAnalyzer.FindKingPosition(_board, _board.CurrentTurn)
                : null;

            double evalScore = snap.EvalScore;
            string evalStr = Math.Abs(evalScore) < 0.05
                ? "0.0 (Cân bằng)"
                : (evalScore > 0 ? $"+{evalScore:0.0} Trắng ưu" : $"{evalScore:0.0} Đen ưu");

            int maxPly = _analysisTimeline.Count - 1;
            if (lblAnalysisInfo != null)
                lblAnalysisInfo.Text = $"Bước {_analysisPlyIndex}/{maxPly}  •  {evalStr}";

            if (btnAnaFirst != null) btnAnaFirst.Enabled = _analysisPlyIndex > 0;
            if (btnAnaPrev != null) btnAnaPrev.Enabled = _analysisPlyIndex > 0;
            if (btnAnaNext != null) btnAnaNext.Enabled = _analysisPlyIndex < maxPly;
            if (btnAnaLast != null) btnAnaLast.Enabled = _analysisPlyIndex < maxPly;

            if (syncHistorySelection && lstMoveHistory != null && _historyLineEndPly.Count > 0)
            {
                _suppressHistorySelectionEvent = true;
                try
                {
                    if (_analysisPlyIndex == 0)
                    {
                        lstMoveHistory.ClearSelected();
                    }
                    else
                    {
                        int matchLine = -1;
                        for (int i = 0; i < _historyLineEndPly.Count; i++)
                        {
                            if (_historyLineEndPly[i] >= _analysisPlyIndex)
                            {
                                matchLine = i;
                                break;
                            }
                        }
                        if (matchLine >= 0 && matchLine < lstMoveHistory.Items.Count)
                        {
                            lstMoveHistory.SelectedIndex = matchLine;
                        }
                    }
                }
                finally
                {
                    _suppressHistorySelectionEvent = false;
                }
            }

            UpdateCapturedDisplays();
            CapNhatGiaoDienBanCo();
            UpdateTurnStatusPanel($"🔍 PHÂN TÍCH: {snap.Description.ToUpper()}", "Dùng < > hoặc bấm vào biên bản để xem từng nước.");
        }

        private async void BtnAnaBestMove_Click(object? sender, EventArgs e)
        {
            if (!_isAnalysisMode || _isEntertainmentMode || _isAiThinking || btnAnaBestMove == null) return;

            PieceColor sideToMove = _board.CurrentTurn;
            int plyDangXem = _analysisPlyIndex;
            _isAiThinking = true;
            btnAnaBestMove.Enabled = false;
            btnAnaBestMove.Text = "⏳ Đang tính nước tối ưu...";

            var token = _aiCts.Token;
            MoveCommand? best;
            try
            {
                best = await Task.Run(() => _aiSolver.FindBestMoveTimed(BoardAnalyzer.CloneBoardForSimulation(_board), sideToMove, timeLimitMs: 7000, maxDepth: 30, token), token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AI Analysis] Lỗi phân tích nước đi: {ex.Message}");
                best = null;
            }

            if (this.IsDisposed || !this.IsHandleCreated || token.IsCancellationRequested)
                return;

            _isAiThinking = false;
            if (btnAnaBestMove != null && !btnAnaBestMove.IsDisposed)
            {
                btnAnaBestMove.Enabled = true;
                btnAnaBestMove.Text = "✦ Phân tích nước tốt nhất tại thế cờ này";
            }

            if (_analysisPlyIndex != plyDangXem) return;   // người chơi đã chuyển sang nước khác, gợi ý này không còn đúng
            _hintMove = best;

            if (_hintMove != null)
            {
                var piece = _board.GetPieceAt(_hintMove.From);
                string bestNote = BoardAnalyzer.BuildMoveNotation(piece, _hintMove, _board.GetPieceAt(_hintMove.To) != null);
                UpdateTurnStatusPanel(
                    $"✦ GỢI Ý CHO {GetSideVietnamese(sideToMove).ToUpper()}: {bestNote}",
                    "Ô màu xanh dương trên bàn cờ là nước đi tối ưu của AI."
                );
            }
            else
            {
                UpdateTurnStatusPanel("✦ KHÔNG CÒN NƯỚC ĐI HỢP LỆ", "Thế cờ tại thời điểm này đã kết thúc.");
            }

            CapNhatGiaoDienBanCo();
        }

        // ==================== ĐI LẠI NƯỚC TRƯỚC TRONG ĐẤU LUYỆN ====================
        private bool CanUndoMove()
        {
            if (_isAnalysisMode || !_isPracticeMode || _isAiThinking) return false;
            if (_gameStatus is not (GameStatus.Playing or GameStatus.Check)) return false;
            return _moveSnapshots.Any(s => s.MoverColor == _humanColor);
        }

        private void UpdateUndoButtonState()
        {
            if (btnUndoMove == null || btnUndoMove.IsDisposed) return;

            bool canUndo = CanUndoMove();
            btnUndoMove.Enabled = canUndo;
            int playerMovesCount = _moveSnapshots.Count(s => s.MoverColor == _humanColor);
            btnUndoMove.Text = playerMovesCount > 0
                ? $"↩ Đi lại nước trước ({playerMovesCount})"
                : "↩ Đi lại nước trước";
        }

        private void BtnUndoMove_Click(object? sender, EventArgs e)
        {
            if (!CanUndoMove()) return;

            while (_moveSnapshots.Count > 0 && _moveSnapshots[^1].MoverColor != _humanColor)
            {
                _moveSnapshots.RemoveAt(_moveSnapshots.Count - 1);
            }
            if (_moveSnapshots.Count > 0 && _moveSnapshots[^1].MoverColor == _humanColor)
            {
                _moveSnapshots.RemoveAt(_moveSnapshots.Count - 1);
            }

            _undoUsedCount++;
            _selectedPos = null;
            _currentValidMoves.Clear();
            _hintMove = null;

            RebuildBoardFromSnapshots();
            AudioManager.PlayMove();
        }

        private void RebuildBoardFromSnapshots()
        {
            _board = new BoardState();
            SetupInitialBoard();

            _white.ResetMoves();
            _black.ResetMoves();
            _moveNotations.Clear();
            _turnCounter = 0;
            _totalPliesCount = 0;
            _lastMove = null;

            ResetAnalysisTimeline();

            lstMoveHistory.BeginUpdate();
            lstMoveHistory.Items.Clear();
            lstMoveHistory.EndUpdate();

            foreach (var snap in _moveSnapshots)
            {
                var matchingMove = _board.GetAllValidMoves(_board.CurrentTurn)
                    .FirstOrDefault(m =>
                        m.From == snap.Command.From &&
                        m.To == snap.Command.To &&
                        m.PromotionType == snap.Command.PromotionType)
                    ?? snap.Command;

                _board.ApplyMove(matchingMove);
                _lastMove = matchingMove;
                _totalPliesCount++;
                GetPlayer(snap.MoverColor).CountMove();

                if (snap.CapturedType != null)
                    GetPlayer(snap.MoverColor).Capture(snap.CapturedType.Value);

                RecordAnalysisPly($"Sau nước {_totalPliesCount}: {snap.Notation}");
                AppendMoveNotation(snap.MoverColor, snap.Notation);
            }

            _gameStatus = RuleEngine.EvaluateGameStatus(_board, _board.CurrentTurn);
            _checkedKingPos = (_gameStatus == GameStatus.Check || _gameStatus == GameStatus.Checkmate)
                ? BoardAnalyzer.FindKingPosition(_board, _board.CurrentTurn)
                : null;

            UpdateCapturedDisplays();
            CapNhatGiaoDienBanCo();
            RefreshTurnBannerAfterMove();
            UpdateUndoButtonState();
            UpdateHeldCardUI();
            UpdateTopCardBadgeUI();
        }
    }
}