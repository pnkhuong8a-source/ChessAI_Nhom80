using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public enum MatchResultType
    {
        Victory,
        Defeat,
        Draw
    }

    public enum PostMatchAction
    {
        BackToLobby,
        AnalyzeMatch,
        Rematch
    }

    public record MatchResultSummary(
        MatchResultType Outcome,
        string ModeTitle,
        string ReasonSubtitle,
        string PlayerName,
        string PlayerSideSubtitle,
        int PlayerMovesCount,
        string PlayerAccuracy,
        string OpponentName,
        string OpponentSideSubtitle,
        int OpponentMovesCount,
        string OpponentAccuracy,
        string HighlightMovesText,
        string RemainingTimeText,
        string EvalSummaryText,
        int TotalMoves,
        bool IsLocalPvP = false
    )
    {
        public static MatchResultSummary CreateSample(MatchResultType type, string reason = "") => type switch
        {
            MatchResultType.Victory => new(
                MatchResultType.Victory,
                "ĐẤU GIẢI TRÍ  •  52 THẺ BÀI",
                string.IsNullOrWhiteSpace(reason) ? "Chiếu hết bằng quân Hậu tại nước thứ 38" : reason,
                "Người chơi 1", "Cầm quân Trắng", 19, "89.4%",
                "Bot Chiến Thuật", "Cầm quân Đen", 19, "76.2%",
                "2 nước đi nổi bật",
                "04:22",
                "+12.4 (Chiếu hết)",
                38,
                false
            ),
            MatchResultType.Defeat => new(
                MatchResultType.Defeat,
                "ĐẤU LUYỆN  •  CẤP ĐỘ TRUNG BÌNH",
                string.IsNullOrWhiteSpace(reason) ? "Ván đấu kết thúc trước áp lực thế trận" : reason,
                "Người chơi 1", "Cầm quân Trắng", 16, "74.8%",
                "Bot Luyện Tập", "Cầm quân Đen", 15, "91.2%",
                "0 nước đi nổi bật",
                "02:52",
                "-8.6 (Ưu thế Đen)",
                31,
                false
            ),
            _ => new(
                MatchResultType.Draw,
                "ĐẤU THƯỜNG  •  1VS1 CÙNG MÁY",
                string.IsNullOrWhiteSpace(reason) ? "Hai kỳ thủ hòa cờ trong thế cân bằng" : reason,
                "Người chơi 1", "Cầm quân Trắng", 22, "84.5%",
                "Người chơi 2", "Cầm quân Đen", 22, "84.1%",
                "1 nước đi nổi bật",
                "03:15",
                "0.00 (Thế cân bằng)",
                44,
                true
            )
        };
    }

    public partial class GameResultForm : Form
    {
        private readonly MatchResultSummary _data;
        private bool _isPeekingBoard = false;
        private Panel pnlMainCard = null!;
        private Button btnPeekBoard = null!;

        public PostMatchAction SelectedAction { get; private set; } = PostMatchAction.BackToLobby;

        public GameResultForm(MatchResultSummary data)
        {
            _data = data;

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Size = new Size(880, 620);
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    SelectedAction = PostMatchAction.BackToLobby;
                    this.Close();
                }
            };

            BuildResultUI();
            ThemeManager.ApplyTheme(this);
            ApplyOutcomeAccents();
            ApplyRoundedCorners(this, 24);
        }

        private Color OutcomeAccentColor => _data.Outcome switch
        {
            MatchResultType.Victory => ThemeManager.Primary,
            MatchResultType.Defeat => _data.IsLocalPvP ? ThemeManager.Primary : Color.FromArgb(220, 68, 68),
            _ => Color.FromArgb(96, 165, 250)
        };

        private string OutcomeHeadline
        {
            get
            {
                if (_data.IsLocalPvP)
                {
                    return _data.Outcome switch
                    {
                        MatchResultType.Victory => $"{_data.PlayerName.ToUpper()} CHIẾN THẮNG!",
                        MatchResultType.Defeat => $"{_data.OpponentName.ToUpper()} CHIẾN THẮNG!",
                        _ => "HÒA CỜ!"
                    };
                }

                return _data.Outcome switch
                {
                    MatchResultType.Victory => "CHIẾN THẮNG!",
                    MatchResultType.Defeat => "THẤT BẠI!",
                    _ => "HÒA CỜ!"
                };
            }
        }

        private string OutcomeBadgeIcon => _data.Outcome switch
        {
            MatchResultType.Victory => "🏆",
            MatchResultType.Defeat => _data.IsLocalPvP ? "🏆" : "🏳",
            _ => "🤝"
        };

        private void BuildResultUI()
        {
            pnlMainCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(28, 22, 28, 22),
                Tag = "card"
            };
            pnlMainCard.Paint += (s, e) =>
            {
                using var pen = new Pen(OutcomeAccentColor, 2.5f);
                e.Graphics.DrawRectangle(pen, 1, 1, pnlMainCard.Width - 3, pnlMainCard.Height - 3);
            };
            this.Controls.Add(pnlMainCard);

            // Nút Soi Bàn Cờ góc trên bên phải
            btnPeekBoard = new Button
            {
                Text = "👁 Soi bàn cờ",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(118, 30),
                Location = new Point(this.Width - 142, 16),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnPeekBoard.Paint += (s, e) => ApplyRoundedCorners(btnPeekBoard, 14);
            btnPeekBoard.Click += (s, e) =>
            {
                _isPeekingBoard = !_isPeekingBoard;
                this.Opacity = _isPeekingBoard ? 0.22 : 1.0;
                btnPeekBoard.Text = _isPeekingBoard ? "✕ Hiện bảng" : "👁 Soi bàn cờ";
            };
            pnlMainCard.Controls.Add(btnPeekBoard);

            // 1. HEADER: Huy hiệu + Tiêu đề lớn + Lý do kết thúc
            var lblTrophy = new Label
            {
                Name = "lblTrophy",
                Text = OutcomeBadgeIcon,
                Font = new Font("Segoe UI Emoji", 22f),
                Size = new Size(54, 54),
                Location = new Point((this.Width - 54) / 2, 14),
                TextAlign = ContentAlignment.MiddleCenter
            };
            lblTrophy.Paint += (s, e) => ApplyRoundedCorners(lblTrophy, 27);
            pnlMainCard.Controls.Add(lblTrophy);

            var lblMode = new Label
            {
                Text = _data.ModeTitle,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(24, 72),
                Size = new Size(this.Width - 48, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlMainCard.Controls.Add(lblMode);

            var lblHeadline = new Label
            {
                Name = "lblHeadline",
                Text = OutcomeHeadline,
                Font = new Font("Segoe UI", 22f, FontStyle.Bold),
                Location = new Point(24, 90),
                Size = new Size(this.Width - 48, 42),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlMainCard.Controls.Add(lblHeadline);

            var lblReason = new Label
            {
                Text = _data.ReasonSubtitle,
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(24, 134),
                Size = new Size(this.Width - 48, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlMainCard.Controls.Add(lblReason);

            // 2. KHUNG SO SÁNH 2 KỲ THỦ CÂN XỨNG
            int cardTop = 166;
            int cardW = 396;
            int cardH = 152;
            int leftX = 28;
            int rightX = this.Width - 28 - cardW;

            bool leftWon = _data.Outcome == MatchResultType.Victory;
            bool rightWon = _data.Outcome == MatchResultType.Defeat;

            var pnlPlayerBox = BuildPlayerCompareCard(
                leftX, cardTop, cardW, cardH,
                _data.PlayerName,
                string.IsNullOrWhiteSpace(_data.PlayerSideSubtitle) ? "Cầm quân Trắng" : _data.PlayerSideSubtitle,
                "♔",
                showYouBadge: !_data.IsLocalPvP,
                leftWon ? "THẮNG" : (rightWon ? "BẠI" : "HÒA"),
                leftWon,
                _data.PlayerMovesCount,
                _data.PlayerAccuracy
            );
            pnlMainCard.Controls.Add(pnlPlayerBox);

            var pnlOppBox = BuildPlayerCompareCard(
                rightX, cardTop, cardW, cardH,
                _data.OpponentName,
                string.IsNullOrWhiteSpace(_data.OpponentSideSubtitle) ? "Cầm quân Đen" : _data.OpponentSideSubtitle,
                "♚",
                showYouBadge: false,
                rightWon ? "THẮNG" : (leftWon ? "BẠI" : "HÒA"),
                rightWon,
                _data.OpponentMovesCount,
                _data.OpponentAccuracy
            );
            pnlMainCard.Controls.Add(pnlOppBox);

            // Huy hiệu VS tròn căn giữa
            var lblVs = new Label
            {
                Text = "VS",
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Size = new Size(38, 38),
                Location = new Point((this.Width - 38) / 2, cardTop + (cardH - 38) / 2),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "card-high"
            };
            lblVs.Paint += (s, e) => ApplyRoundedCorners(lblVs, 19);
            pnlMainCard.Controls.Add(lblVs);
            lblVs.BringToFront();

            // 3. 2 KHUNG THỐNG KÊ PHỤ CÂN XỨNG 50 - 50
            int statTop = cardTop + cardH + 14;
            int statH = 66;

            var pnlStat1 = BuildMiniStatCard(leftX, statTop, cardW, statH, "✨", "DIỄN BIẾN NỔI BẬT", _data.HighlightMovesText);
            var pnlStat2 = BuildMiniStatCard(rightX, statTop, cardW, statH, "⏱", "THỜI GIAN DƯ LẠI", _data.RemainingTimeText);
            pnlMainCard.Controls.Add(pnlStat1);
            pnlMainCard.Controls.Add(pnlStat2);

            // 4. BIỂU ĐỒ ĐÁNH GIÁ THẾ TRẬN
            int graphTop = statTop + statH + 14;
            int graphW = this.Width - 56;
            int graphH = 82;

            var pnlEvalPanel = new Panel
            {
                Location = new Point(leftX, graphTop),
                Size = new Size(graphW, graphH),
                Tag = "sidebar"
            };
            pnlEvalPanel.Paint += (s, e) => ApplyRoundedCorners(pnlEvalPanel, 14);
            pnlMainCard.Controls.Add(pnlEvalPanel);

            var lblEvalTitle = new Label
            {
                Text = "DIỄN BIẾN ƯU THẾ BÀN CỜ",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(14, 10),
                AutoSize = true,
                Tag = "muted"
            };
            pnlEvalPanel.Controls.Add(lblEvalTitle);

            var lblEvalScore = new Label
            {
                Name = "lblEvalScore",
                Text = _data.EvalSummaryText,
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Location = new Point(graphW - 240, 9),
                Size = new Size(226, 18),
                TextAlign = ContentAlignment.MiddleRight
            };
            pnlEvalPanel.Controls.Add(lblEvalScore);

            var pnlChartCanvas = new Panel
            {
                Location = new Point(14, 34),
                Size = new Size(graphW - 28, 36),
                Tag = "card-high"
            };
            pnlChartCanvas.Paint += (s, e) => DrawEvaluationCurve(e.Graphics, pnlChartCanvas.Width, pnlChartCanvas.Height);
            pnlEvalPanel.Controls.Add(pnlChartCanvas);

            // 5. 3 NÚT HÀNH ĐỘNG ĐỒNG ĐỀU DƯỚI ĐÁY
            int btnTop = graphTop + graphH + 18;
            int btnGap = 14;
            int btnW = (graphW - btnGap * 2) / 3;
            int btnH = 46;

            var btnHome = new Button
            {
                Text = "🏠  VỀ SẢNH CHÍNH",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(leftX, btnTop),
                Size = new Size(btnW, btnH),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnHome.Paint += (s, e) => ApplyRoundedCorners(btnHome, 14);
            btnHome.Click += (s, e) =>
            {
                SelectedAction = PostMatchAction.BackToLobby;
                this.Close();
            };
            pnlMainCard.Controls.Add(btnHome);

            var btnAnalyze = new Button
            {
                Text = "🧠  PHÂN TÍCH VÁN ĐẤU",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(leftX + btnW + btnGap, btnTop),
                Size = new Size(btnW, btnH),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnAnalyze.Paint += (s, e) => ApplyRoundedCorners(btnAnalyze, 14);
            btnAnalyze.Click += (s, e) =>
            {
                SelectedAction = PostMatchAction.AnalyzeMatch;
                this.Close();
            };
            pnlMainCard.Controls.Add(btnAnalyze);

            var btnRematch = new Button
            {
                Name = "btnRematch",
                Text = "🔄  TÁI ĐẤU NGAY",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(leftX + (btnW + btnGap) * 2, btnTop),
                Size = new Size(btnW, btnH),
                Cursor = Cursors.Hand
            };
            btnRematch.Paint += (s, e) => ApplyRoundedCorners(btnRematch, 14);
            btnRematch.Click += (s, e) =>
            {
                SelectedAction = PostMatchAction.Rematch;
                this.Close();
            };
            pnlMainCard.Controls.Add(btnRematch);
        }

        private Panel BuildPlayerCompareCard(
            int x, int y, int w, int h,
            string name, string sideText, string kingSymbol, bool showYouBadge,
            string statusBadge, bool isWinnerSide,
            int movesCount, string accuracy)
        {
            var box = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                Tag = "sidebar"
            };
            box.Paint += (s, e) =>
            {
                ApplyRoundedCorners(box, 16);
                Color stripColor = isWinnerSide
                    ? OutcomeAccentColor
                    : (_data.Outcome == MatchResultType.Draw ? OutcomeAccentColor : Color.FromArgb(110, 115, 128));
                using var brush = new SolidBrush(stripColor);
                e.Graphics.FillRectangle(brush, 0, 0, 5, box.Height);
            };

            var lblAvatar = new Label
            {
                Text = kingSymbol,
                Font = new Font("Segoe UI Symbol", 20f, FontStyle.Bold),
                Size = new Size(46, 46),
                Location = new Point(16, 14),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = showYouBadge ? "primary" : null
            };
            lblAvatar.Paint += (s, e) => ApplyRoundedCorners(lblAvatar, 23);
            box.Controls.Add(lblAvatar);

            var lblName = new Label
            {
                Text = showYouBadge ? $"{name}  [BẠN]" : name,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(70, 14),
                Size = new Size(215, 22)
            };
            box.Controls.Add(lblName);

            var lblSide = new Label
            {
                Text = sideText,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(70, 38),
                Size = new Size(180, 18),
                Tag = "muted"
            };
            box.Controls.Add(lblSide);

            var lblStatusPill = new Label
            {
                Text = statusBadge,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Size = new Size(74, 24),
                Location = new Point(w - 88, 16),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = isWinnerSide ? "primary" : "muted"
            };
            lblStatusPill.Paint += (s, e) => ApplyRoundedCorners(lblStatusPill, 12);
            box.Controls.Add(lblStatusPill);

            // 2 ô con phía dưới: Số nước đã đi & Độ chính xác
            int subW = (w - 36) / 2;
            var pnlMoves = new Panel
            {
                Location = new Point(14, 72),
                Size = new Size(subW, 66),
                Tag = "card-high"
            };
            pnlMoves.Paint += (s, e) => ApplyRoundedCorners(pnlMoves, 12);
            box.Controls.Add(pnlMoves);

            var lblMovesCap = new Label
            {
                Text = "SỐ NƯỚC ĐÃ ĐI",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(10, 8),
                AutoSize = true,
                Tag = "muted"
            };
            pnlMoves.Controls.Add(lblMovesCap);

            var lblMovesVal = new Label
            {
                Text = $"{movesCount} nước",
                Font = new Font("Consolas", 11.5f, FontStyle.Bold),
                Location = new Point(10, 30),
                Size = new Size(subW - 20, 24),
                Tag = isWinnerSide ? "primary" : null
            };
            pnlMoves.Controls.Add(lblMovesVal);

            var pnlAcc = new Panel
            {
                Location = new Point(14 + subW + 8, 72),
                Size = new Size(subW, 66),
                Tag = "card-high"
            };
            pnlAcc.Paint += (s, e) => ApplyRoundedCorners(pnlAcc, 12);
            box.Controls.Add(pnlAcc);

            var lblAccCap = new Label
            {
                Text = "ĐỘ CHÍNH XÁC",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(10, 8),
                AutoSize = true,
                Tag = "muted"
            };
            pnlAcc.Controls.Add(lblAccCap);

            var lblAccVal = new Label
            {
                Text = accuracy,
                Font = new Font("Consolas", 11.5f, FontStyle.Bold),
                Location = new Point(10, 30),
                Size = new Size(subW - 20, 24)
            };
            pnlAcc.Controls.Add(lblAccVal);

            return box;
        }

        private static Panel BuildMiniStatCard(int x, int y, int w, int h, string icon, string caption, string valueText)
        {
            var pnl = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                Tag = "sidebar"
            };
            pnl.Paint += (s, e) => ApplyRoundedCorners(pnl, 14);

            var lblIco = new Label
            {
                Text = icon,
                Font = new Font("Segoe UI Emoji", 15f),
                Size = new Size(42, 42),
                Location = new Point(14, 12),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnl.Controls.Add(lblIco);

            var lblCap = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(62, 12),
                AutoSize = true,
                Tag = "muted"
            };
            pnl.Controls.Add(lblCap);

            var lblVal = new Label
            {
                Text = valueText,
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                Location = new Point(62, 32),
                Size = new Size(w - 76, 22)
            };
            pnl.Controls.Add(lblVal);

            return pnl;
        }

        private void DrawEvaluationCurve(Graphics g, int w, int h)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int midY = h / 2;

            using var dashPen = new Pen(Color.FromArgb(90, 140, 145, 160), 1f) { DashStyle = DashStyle.Dash };
            g.DrawLine(dashPen, 0, midY, w, midY);

            PointF[] pts = _data.Outcome switch
            {
                MatchResultType.Victory => new[]
                {
                    new PointF(0, midY),
                    new PointF(w * 0.2f, midY + 3),
                    new PointF(w * 0.45f, midY - 4),
                    new PointF(w * 0.7f, midY - 10),
                    new PointF(w * 0.88f, 5),
                    new PointF(w, 2)
                },
                MatchResultType.Defeat => new[]
                {
                    new PointF(0, midY),
                    new PointF(w * 0.25f, midY - 2),
                    new PointF(w * 0.5f, midY + 5),
                    new PointF(w * 0.75f, midY + 11),
                    new PointF(w, h - 3)
                },
                _ => new[]
                {
                    new PointF(0, midY),
                    new PointF(w * 0.25f, midY - 3),
                    new PointF(w * 0.5f, midY + 3),
                    new PointF(w * 0.75f, midY - 2),
                    new PointF(w, midY)
                }
            };

            using var linePen = new Pen(OutcomeAccentColor, 2.2f);
            g.DrawCurve(linePen, pts, 0.35f);

            using var textFont = new Font("Consolas", 7.5f, FontStyle.Bold);
            using var textBrush = new SolidBrush(OutcomeAccentColor);
            g.DrawString($"Nước {_data.TotalMoves}", textFont, textBrush, w - 68, 4);
        }

        private void ApplyOutcomeAccents()
        {
            Color accent = OutcomeAccentColor;

            if (pnlMainCard.Controls["lblHeadline"] is Label lblHead)
                lblHead.ForeColor = accent;

            if (pnlMainCard.Controls["lblTrophy"] is Label lblTrophy)
                lblTrophy.ForeColor = accent;

            if (pnlMainCard.Controls["btnRematch"] is Button btnRematch)
            {
                btnRematch.BackColor = accent;
                btnRematch.ForeColor = Color.White;
            }
        }

        private static void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
            using var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(0, 0, d, d, 180, 90);
            path.AddArc(ctrl.Width - d, 0, d, d, 270, 90);
            path.AddArc(ctrl.Width - d, ctrl.Height - d, d, d, 0, 90);
            path.AddArc(0, ctrl.Height - d, d, d, 90, 90);
            path.CloseFigure();
            ctrl.Region = new Region(path);
        }

        private void GameResultForm_Load(object sender, EventArgs e)
        {
        }
    }
}