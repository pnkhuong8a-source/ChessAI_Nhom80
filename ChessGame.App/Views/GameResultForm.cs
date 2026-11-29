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
        int PlayerNewElo,
        int PlayerEloDelta,
        string PlayerAccuracy,
        string OpponentName,
        int OpponentNewElo,
        int OpponentEloDelta,
        string OpponentAccuracy,
        string BrilliantMovesText,
        string RemainingTimeText,
        string StockfishEvalText,
        int TotalMoves
    )
    {
        public static MatchResultSummary CreateSample(MatchResultType type, string reason = "") => type switch
        {
            MatchResultType.Victory => new(
                MatchResultType.Victory,
                "TRẬN ĐẤU XẾP HẠNG  •  RAPID 10+0",
                string.IsNullOrWhiteSpace(reason) ? "Chiếu hết bằng quân Hậu tại nước thứ 38" : reason,
                "Grandmaster_VN", 1468, +18, "89.4%",
                "Alexander_Chess", 1469, -16, "76.2%",
                "2   Brilliant (Nxe5, Qh7#)",
                "04:22   (+1.2s/nước)",
                "+12.4 (Checkmate)",
                38
            ),
            MatchResultType.Defeat => new(
                MatchResultType.Defeat,
                "TRẬN ĐẤU XẾP HẠNG  •  RAPID 10+0",
                string.IsNullOrWhiteSpace(reason) ? "Bạn đã đầu hàng trước áp lực thế trận" : reason,
                "Grandmaster_VN", 1438, -12, "74.8%",
                "Alexander_Chess", 1501, +16, "91.2%",
                "0   Chưa có nước xuất sắc",
                "02:52   (-0.8s/nước)",
                "-8.6 (Black Winning)",
                31
            ),
            _ => new(
                MatchResultType.Draw,
                "TRẬN ĐẤU XẾP HẠNG  •  RAPID 10+0",
                string.IsNullOrWhiteSpace(reason) ? "Hai kỳ thủ đồng ý hòa cờ thế cân bằng" : reason,
                "Grandmaster_VN", 1451, +1, "84.5%",
                "Alexander_Chess", 1484, -1, "84.1%",
                "1   Brilliant (Rd8+)",
                "03:15   (Cân bằng nhịp độ)",
                "0.00 (Equal Position)",
                44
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
            MatchResultType.Defeat => Color.FromArgb(220, 68, 68),
            _ => Color.FromArgb(96, 165, 250)
        };

        private string OutcomeHeadline => _data.Outcome switch
        {
            MatchResultType.Victory => "CHIẾN THẮNG!",
            MatchResultType.Defeat => "THẤT BẠI!",
            _ => "HÒA CỜ!"
        };

        private string OutcomeBadgeIcon => _data.Outcome switch
        {
            MatchResultType.Victory => "🏆",
            MatchResultType.Defeat => "🏳",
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
                Font = new Font("Segoe UI", 24f, FontStyle.Bold),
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

            // 2. KHUNG SO SÁNH 2 KỲ THỦ CÂN XỨNG (50% - VS - 50%)
            int cardTop = 166;
            int cardW = 396;
            int cardH = 152;
            int leftX = 28;
            int rightX = this.Width - 28 - cardW;

            bool playerWon = _data.Outcome == MatchResultType.Victory;
            bool oppWon = _data.Outcome == MatchResultType.Defeat;

            var pnlPlayerBox = BuildPlayerCompareCard(
                leftX, cardTop, cardW, cardH,
                _data.PlayerName, "Cầm quân Trắng", "♔", true,
                _data.Outcome == MatchResultType.Victory ? "THẮNG" : (_data.Outcome == MatchResultType.Defeat ? "BẠI" : "HÒA"),
                playerWon,
                _data.PlayerNewElo, _data.PlayerEloDelta, _data.PlayerAccuracy
            );
            pnlMainCard.Controls.Add(pnlPlayerBox);

            var pnlOppBox = BuildPlayerCompareCard(
                rightX, cardTop, cardW, cardH,
                _data.OpponentName, "Cầm quân Đen", "♚", false,
                _data.Outcome == MatchResultType.Defeat ? "THẮNG" : (_data.Outcome == MatchResultType.Victory ? "BẠI" : "HÒA"),
                oppWon,
                _data.OpponentNewElo, _data.OpponentEloDelta, _data.OpponentAccuracy
            );
            pnlMainCard.Controls.Add(pnlOppBox);

            // Huy hiệu VS tròn căn giữa tuyệt đối giữa 2 khung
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

            var pnlStat1 = BuildMiniStatCard(leftX, statTop, cardW, statH, "✨", "NƯỚC ĐI XUẤT SẮC", _data.BrilliantMovesText);
            var pnlStat2 = BuildMiniStatCard(rightX, statTop, cardW, statH, "⏱", "THỜI GIAN DƯ LẠI", _data.RemainingTimeText);
            pnlMainCard.Controls.Add(pnlStat1);
            pnlMainCard.Controls.Add(pnlStat2);

            // 4. ĐỒ THỊ ĐÁNH GIÁ STOCKFISH 16
            int graphTop = statTop + statH + 14;
            int graphW = this.Width - 56;
            int graphH = 82;

            var pnlStockfish = new Panel
            {
                Location = new Point(leftX, graphTop),
                Size = new Size(graphW, graphH),
                Tag = "sidebar"
            };
            pnlStockfish.Paint += (s, e) => ApplyRoundedCorners(pnlStockfish, 14);
            pnlMainCard.Controls.Add(pnlStockfish);

            var lblSfTitle = new Label
            {
                Text = "ƯU THẾ BÀN CỜ (STOCKFISH 16 EVALUATION)",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(14, 10),
                AutoSize = true,
                Tag = "muted"
            };
            pnlStockfish.Controls.Add(lblSfTitle);

            var lblSfScore = new Label
            {
                Name = "lblSfScore",
                Text = _data.StockfishEvalText,
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                Location = new Point(graphW - 220, 9),
                Size = new Size(206, 18),
                TextAlign = ContentAlignment.MiddleRight
            };
            pnlStockfish.Controls.Add(lblSfScore);

            var pnlChartCanvas = new Panel
            {
                Location = new Point(14, 34),
                Size = new Size(graphW - 28, 36),
                Tag = "card-high"
            };
            pnlChartCanvas.Paint += (s, e) => DrawStockfishCurve(e.Graphics, pnlChartCanvas.Width, pnlChartCanvas.Height);
            pnlStockfish.Controls.Add(pnlChartCanvas);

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
            string name, string sideText, string kingSymbol, bool isMe,
            string statusBadge, bool isWinnerSide,
            int newElo, int eloDelta, string accuracy)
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
                Tag = isMe ? "primary" : null
            };
            lblAvatar.Paint += (s, e) => ApplyRoundedCorners(lblAvatar, 23);
            box.Controls.Add(lblAvatar);

            var lblName = new Label
            {
                Text = isMe ? $"{name}  [BẠN]" : name,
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

            // 2 ô con phía dưới: ELO Cập nhật & Độ chính xác
            int subW = (w - 36) / 2;
            var pnlElo = new Panel
            {
                Location = new Point(14, 72),
                Size = new Size(subW, 66),
                Tag = "card-high"
            };
            pnlElo.Paint += (s, e) => ApplyRoundedCorners(pnlElo, 12);
            box.Controls.Add(pnlElo);

            var lblEloCap = new Label
            {
                Text = "ELO CẬP NHẬT",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(10, 8),
                AutoSize = true,
                Tag = "muted"
            };
            pnlElo.Controls.Add(lblEloCap);

            string deltaStr = eloDelta >= 0 ? $"+{eloDelta}" : eloDelta.ToString();
            var lblEloVal = new Label
            {
                Text = $"{newElo:N0}   ({deltaStr})",
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Location = new Point(10, 30),
                Size = new Size(subW - 20, 24),
                Tag = eloDelta > 0 ? "primary" : (eloDelta < 0 ? "danger" : "muted")
            };
            pnlElo.Controls.Add(lblEloVal);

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

        private void DrawStockfishCurve(Graphics g, int w, int h)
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
    }
}