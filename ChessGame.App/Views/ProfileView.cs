using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class ProfileView : UserControl
    {
        private record MatchHistoryItem(
            string Mode,
            string SubMode,
            string OpponentName,
            string OpponentElo,
            bool IsBot,
            string Result,
            string EloDelta,
            string TimeAgo
        );

        private readonly List<MatchHistoryItem> _recentMatches = new()
        {
            new("Đấu Rank", "Rapid 10+0", "Alexander_RU", "1485 Elo", false, "Thắng", "+16", "15 phút trước"),
            new("Đấu Rank", "Blitz 3+2", "Kavinsky_GM", "1510 Elo", false, "Thua", "-12", "2 giờ trước"),
            new("Đấu với Bot", "Cấp độ 7", "Bot Master AI", "1900 Elo", true, "Thắng", "--", "Hôm qua"),
            new("Đấu Thường", "Phòng 482910", "MinhTri_Chess", "1420 Elo", false, "Thắng", "--", "2 ngày trước"),
            new("Đấu Rank", "Rapid 10+0", "VietAnh_Knight", "1440 Elo", false, "Thắng", "+14", "3 ngày trước")
        };

        private string _playerName = "Grandmaster_VN";
        private Image? _customAvatar;

        private Panel pnlHeader = null!;
        private Panel pnlLeftCard = null!;
        private Panel pnlRightArea = null!;
        private Panel pnlStatsGrid = null!;
        private Panel pnlHistoryCard = null!;
        private Panel pnlHistoryRows = null!;

        private PictureBox picAvatar = null!;
        private Label lblPlayerName = null!;
        private Panel pnlProgressTrack = null!;

        public ProfileView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildProfileUI();

            this.Resize += (s, e) => LayoutUI();
            LayoutUI();
        }

        private void BuildProfileUI()
        {
            // 1. HEADER BAR
            pnlHeader = new Panel
            {
                Height = 56,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlHeader);

            var btnBack = new Button
            {
                Text = "← QUAY LẠI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(125, 38),
                Location = new Point(0, 9),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnBack.Paint += (s, e) => ApplyRoundedCorners(btnBack, 12);
            btnBack.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            pnlHeader.Controls.Add(btnBack);

            var lblTitle = new Label
            {
                Text = "HỒ SƠ TUYỂN THỦ   •   CHESS GO",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(142, 12),
                AutoSize = true
            };
            pnlHeader.Controls.Add(lblTitle);

            var lblQuickMeta = new Label
            {
                Name = "lblQuickMeta",
                Text = "🟢 Máy chủ Việt Nam (18ms)     •     🪙 24,850 Vàng",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlHeader.Controls.Add(lblQuickMeta);

            // 2. CỘT TRÁI (35%): THẺ THÔNG TIN CÁ NHÂN
            pnlLeftCard = new Panel
            {
                Tag = "card"
            };
            pnlLeftCard.Paint += (s, e) => ApplyRoundedCorners(pnlLeftCard, 18);
            this.Controls.Add(pnlLeftCard);

            BuildLeftColumn();

            // 3. CỘT PHẢI (65%): 4 THẺ THỐNG KÊ + LỊCH SỬ ĐẤU GẦN ĐÂY
            pnlRightArea = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlRightArea);

            pnlStatsGrid = new Panel
            {
                Height = 104,
                BackColor = Color.Transparent
            };
            pnlRightArea.Controls.Add(pnlStatsGrid);

            pnlHistoryCard = new Panel
            {
                Tag = "card"
            };
            pnlHistoryCard.Paint += (s, e) => ApplyRoundedCorners(pnlHistoryCard, 18);
            pnlRightArea.Controls.Add(pnlHistoryCard);

            BuildHistoryHeader();
        }

        private void BuildLeftColumn()
        {
            // Khung Avatar tròn
            picAvatar = new PictureBox
            {
                Name = "picAvatar",
                Size = new Size(92, 92),
                SizeMode = PictureBoxSizeMode.Zoom,
                Tag = "card-high",
                Cursor = Cursors.Hand
            };
            picAvatar.Paint += (s, e) =>
            {
                ApplyRoundedCorners(picAvatar, 46);
                if (_customAvatar == null)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var brush = new SolidBrush(ThemeManager.Primary);
                    using var font = new Font("Segoe UI Symbol", 34f, FontStyle.Bold);
                    e.Graphics.DrawString("♚", font, brush, new RectangleF(0, 0, picAvatar.Width, picAvatar.Height), sf);
                }
                using var pen = new Pen(ThemeManager.Primary, 3f);
                e.Graphics.DrawEllipse(pen, 1, 1, picAvatar.Width - 3, picAvatar.Height - 3);
            };
            picAvatar.Click += (s, e) => ChangeAvatarImage();
            pnlLeftCard.Controls.Add(picAvatar);

            // Nút đổi ảnh tròn nhỏ góc dưới avatar
            var btnCam = new Button
            {
                Name = "btnCam",
                Text = "📷",
                Font = new Font("Segoe UI Emoji", 9f),
                Size = new Size(30, 30),
                Cursor = Cursors.Hand
            };
            btnCam.Paint += (s, e) => ApplyRoundedCorners(btnCam, 15);
            btnCam.Click += (s, e) => ChangeAvatarImage();
            pnlLeftCard.Controls.Add(btnCam);
            btnCam.BringToFront();

            lblPlayerName = new Label
            {
                Name = "lblPlayerName",
                Text = _playerName,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Height = 28,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlLeftCard.Controls.Add(lblPlayerName);

            var lblIdBadge = new Label
            {
                Name = "lblIdBadge",
                Text = "ID: #1024   •   ✔ Đã xác thực FIDE",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Height = 20,
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlLeftCard.Controls.Add(lblIdBadge);

            // Khối 1: Rank cao nhất đã đạt (Cao Thủ - 2150 Elo)
            var pnlPeakRank = CreateInfoBlock("RANK CAO NHẤT ĐÃ ĐẠT", "🏆  Cao Thủ (2150 Elo)", "Kỷ lục mùa giải", 184, 58);
            pnlPeakRank.Name = "pnlPeakRank";
            pnlLeftCard.Controls.Add(pnlPeakRank);

            // Khối 2: Bậc Rank hiện tại (Vàng II - 1450 Elo + Progress Bar)
            var pnlCurrentRank = new Panel
            {
                Name = "pnlCurrentRank",
                Location = new Point(18, 252),
                Height = 98,
                Tag = "sidebar"
            };
            pnlCurrentRank.Paint += (s, e) => ApplyRoundedCorners(pnlCurrentRank, 14);
            pnlLeftCard.Controls.Add(pnlCurrentRank);

            var lblCurCap = new Label
            {
                Text = "BẬC RANK HIỆN TẠI",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(14, 10),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCurrentRank.Controls.Add(lblCurCap);

            var lblCurVal = new Label
            {
                Text = "♞  Vàng II (1450 Elo)",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(14, 27),
                AutoSize = true,
                Tag = "primary"
            };
            pnlCurrentRank.Controls.Add(lblCurVal);

            var lblWeeklyDelta = new Label
            {
                Name = "lblWeeklyDelta",
                Text = "+24 tuần này",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Location = new Point(14, 52),
                AutoSize = true,
                Tag = "primary"
            };
            pnlCurrentRank.Controls.Add(lblWeeklyDelta);

            var lblProgText = new Label
            {
                Name = "lblProgText",
                Text = "Lên Vàng I: 1450/1500",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                AutoSize = true,
                Tag = "muted"
            };
            pnlCurrentRank.Controls.Add(lblProgText);

            pnlProgressTrack = new Panel
            {
                Name = "pnlProgressTrack",
                Location = new Point(14, 76),
                Height = 8,
                Tag = "card-high"
            };
            pnlProgressTrack.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlProgressTrack, 4);
                int fillW = (int)(pnlProgressTrack.Width * 0.70);
                using var brush = new SolidBrush(ThemeManager.Primary);
                e.Graphics.FillRectangle(brush, 0, 0, fillW, pnlProgressTrack.Height);
            };
            pnlCurrentRank.Controls.Add(pnlProgressTrack);

            // Khối 3: Điểm Thể Thao - Uy tín 95/100
            var pnlRep = CreateInfoBlock("ĐIỂM THỂ THAO", "🛡  Uy tín: 95/100", "Tuyệt hảo", 360, 58);
            pnlRep.Name = "pnlRep";
            pnlLeftCard.Controls.Add(pnlRep);

            // Nút chỉnh sửa hồ sơ ở đáy cột trái
            var btnEditProfile = new Button
            {
                Name = "btnEditProfile",
                Text = "✎  Chỉnh sửa tên hiển thị",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 34,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnEditProfile.Paint += (s, e) => ApplyRoundedCorners(btnEditProfile, 10);
            btnEditProfile.Click += (s, e) => EditDisplayName();
            pnlLeftCard.Controls.Add(btnEditProfile);
        }

        private Panel CreateInfoBlock(string caption, string mainValue, string badgeText, int top, int height)
        {
            var pnl = new Panel
            {
                Location = new Point(18, top),
                Height = height,
                Tag = "sidebar"
            };
            pnl.Paint += (s, e) => ApplyRoundedCorners(pnl, 14);

            var lblCap = new Label
            {
                Text = caption,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(14, 10),
                AutoSize = true,
                Tag = "muted"
            };
            pnl.Controls.Add(lblCap);

            var lblVal = new Label
            {
                Text = mainValue,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Location = new Point(14, 28),
                AutoSize = true,
                Tag = "primary"
            };
            pnl.Controls.Add(lblVal);

            var lblTag = new Label
            {
                Name = "lblBlockBadge",
                Text = badgeText,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                AutoSize = true,
                Tag = "muted"
            };
            pnl.Controls.Add(lblTag);

            return pnl;
        }

        private void BuildHistoryHeader()
        {
            var lblHistTitle = new Label
            {
                Text = "🕒   LỊCH SỬ ĐẤU GẦN ĐÂY",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(20, 14),
                AutoSize = true
            };
            pnlHistoryCard.Controls.Add(lblHistTitle);

            var lblHistSub = new Label
            {
                Name = "lblHistSub",
                Text = "Hiển thị 5 trận mới nhất",
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Tag = "muted"
            };
            pnlHistoryCard.Controls.Add(lblHistSub);

            var pnlTableHead = new Panel
            {
                Name = "pnlTableHead",
                Location = new Point(16, 48),
                Height = 32,
                Tag = "sidebar"
            };
            pnlTableHead.Paint += (s, e) => ApplyRoundedCorners(pnlTableHead, 8);
            pnlHistoryCard.Controls.Add(pnlTableHead);

            AddColLabel(pnlTableHead, "CHẾ ĐỘ", 14, 150, ContentAlignment.MiddleLeft);
            AddColLabel(pnlTableHead, "ĐỐI THỦ", 175, 220, ContentAlignment.MiddleLeft);
            AddColLabel(pnlTableHead, "KẾT QUẢ", 405, 110, ContentAlignment.MiddleCenter);
            AddColLabel(pnlTableHead, "ĐIỂM ELO", 525, 100, ContentAlignment.MiddleRight);
            AddColLabel(pnlTableHead, "THỜI GIAN", 635, 130, ContentAlignment.MiddleRight);

            pnlHistoryRows = new Panel
            {
                Location = new Point(16, 86),
                AutoScroll = true,
                BackColor = Color.Transparent
            };
            pnlHistoryCard.Controls.Add(pnlHistoryRows);
        }

        private void LayoutUI()
        {
            if (pnlHeader == null || pnlLeftCard == null || pnlRightArea == null) return;

            int marginX = 24;
            int contentW = Math.Max(960, this.ClientSize.Width - marginX * 2);

            pnlHeader.Location = new Point(marginX, 10);
            pnlHeader.Width = contentW;
            var lblMeta = pnlHeader.Controls["lblQuickMeta"];
            if (lblMeta != null)
                lblMeta.Location = new Point(contentW - lblMeta.Width, 18);

            int bodyTop = pnlHeader.Bottom + 12;
            int bodyH = Math.Max(520, this.ClientSize.Height - bodyTop - 18);
            int gap = 18;
            int leftW = (int)(contentW * 0.34);
            int rightW = contentW - leftW - gap;

            // Cột trái (35%)
            pnlLeftCard.Location = new Point(marginX, bodyTop);
            pnlLeftCard.Size = new Size(leftW, bodyH);

            picAvatar.Location = new Point((leftW - picAvatar.Width) / 2, 18);
            var btnCam = pnlLeftCard.Controls["btnCam"];
            if (btnCam != null)
                btnCam.Location = new Point(picAvatar.Right - 24, picAvatar.Bottom - 26);

            lblPlayerName.Location = new Point(12, picAvatar.Bottom + 8);
            lblPlayerName.Width = leftW - 24;

            var lblId = pnlLeftCard.Controls["lblIdBadge"];
            if (lblId != null)
            {
                lblId.Location = new Point(12, lblPlayerName.Bottom + 2);
                lblId.Width = leftW - 24;
            }

            int blockW = leftW - 36;
            foreach (string name in new[] { "pnlPeakRank", "pnlCurrentRank", "pnlRep" })
            {
                if (pnlLeftCard.Controls[name] is Panel blk)
                {
                    blk.Width = blockW;
                    var badge = blk.Controls["lblBlockBadge"];
                    if (badge != null)
                        badge.Location = new Point(blockW - badge.Width - 14, 20);
                }
            }

            if (pnlLeftCard.Controls["pnlCurrentRank"] is Panel curRank)
            {
                pnlProgressTrack.Width = blockW - 28;
                var progText = curRank.Controls["lblProgText"];
                if (progText != null)
                    progText.Location = new Point(blockW - progText.Width - 14, 53);
            }

            var btnEdit = pnlLeftCard.Controls["btnEditProfile"];
            if (btnEdit != null)
            {
                btnEdit.Location = new Point(18, bodyH - 46);
                btnEdit.Width = blockW;
            }

            // Cột phải (65%)
            pnlRightArea.Location = new Point(marginX + leftW + gap, bodyTop);
            pnlRightArea.Size = new Size(rightW, bodyH);

            pnlStatsGrid.Location = new Point(0, 0);
            pnlStatsGrid.Width = rightW;
            RebuildStatCards(rightW);

            pnlHistoryCard.Location = new Point(0, pnlStatsGrid.Bottom + 14);
            pnlHistoryCard.Size = new Size(rightW, bodyH - pnlStatsGrid.Height - 14);

            var lblHistSub = pnlHistoryCard.Controls["lblHistSub"];
            if (lblHistSub != null)
                lblHistSub.Location = new Point(rightW - lblHistSub.Width - 20, 17);

            var tblHead = pnlHistoryCard.Controls["pnlTableHead"];
            if (tblHead != null)
                tblHead.Width = rightW - 32;

            pnlHistoryRows.Size = new Size(rightW - 32, pnlHistoryCard.Height - 98);
            PopulateHistoryRows(rightW - 32);
        }

        private void RebuildStatCards(int totalW)
        {
            pnlStatsGrid.Controls.Clear();
            int gap = 12;
            int cardW = (totalW - gap * 3) / 4;

            var stats = new (string Title, string Icon, string Value, string Sub, bool HighlightPrimary)[]
            {
                ("Tổng trận", "♟", "428", "274 Thắng / 154 Thua", false),
                ("Tỷ lệ thắng", "◔", "64.0%", "Top 15% người chơi", true),
                ("Chuỗi thắng", "🔥", "8 trận", "Kỷ lục: 14 trận", true),
                ("Bot đã thắng", "🤖", "Cấp 7/10", "Kiện tướng FIDE", false)
            };

            for (int i = 0; i < 4; i++)
            {
                var st = stats[i];
                var card = new Panel
                {
                    Location = new Point(i * (cardW + gap), 0),
                    Size = new Size(cardW, pnlStatsGrid.Height),
                    Tag = "card"
                };
                card.Paint += (s, e) => ApplyRoundedCorners(card, 14);

                var lblCap = new Label
                {
                    Text = $"{st.Title}   {st.Icon}",
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Location = new Point(14, 12),
                    Size = new Size(cardW - 28, 20),
                    Tag = "muted"
                };
                card.Controls.Add(lblCap);

                var lblVal = new Label
                {
                    Text = st.Value,
                    Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                    Location = new Point(14, 36),
                    Size = new Size(cardW - 28, 32),
                    Tag = st.HighlightPrimary ? "primary" : null
                };
                card.Controls.Add(lblVal);

                var lblSub = new Label
                {
                    Text = st.Sub,
                    Font = new Font("Segoe UI", 8f),
                    Location = new Point(14, 72),
                    Size = new Size(cardW - 28, 18),
                    Tag = "muted"
                };
                card.Controls.Add(lblSub);

                pnlStatsGrid.Controls.Add(card);
            }
        }

        private void PopulateHistoryRows(int tableW)
        {
            pnlHistoryRows.Controls.Clear();
            int y = 0;
            int rowH = 54;

            foreach (var m in _recentMatches)
            {
                bool isWin = m.Result == "Thắng";

                var row = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(tableW - 6, rowH),
                    Tag = "sidebar"
                };
                row.Paint += (s, e) => ApplyRoundedCorners(row, 10);

                // Cột 1: Chế độ
                var lblMode = new Label
                {
                    Text = m.Mode,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(14, 8),
                    Size = new Size(150, 20)
                };
                row.Controls.Add(lblMode);

                var lblSubMode = new Label
                {
                    Text = m.SubMode,
                    Font = new Font("Segoe UI", 8f),
                    Location = new Point(14, 28),
                    Size = new Size(150, 18),
                    Tag = "muted"
                };
                row.Controls.Add(lblSubMode);

                // Cột 2: Đối thủ
                var lblOpp = new Label
                {
                    Text = (m.IsBot ? "🤖 " : "♚ ") + m.OpponentName,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(175, 8),
                    Size = new Size(220, 20)
                };
                row.Controls.Add(lblOpp);

                var lblOppElo = new Label
                {
                    Text = m.OpponentElo,
                    Font = new Font("Consolas", 8f),
                    Location = new Point(175, 28),
                    Size = new Size(220, 18),
                    Tag = "muted"
                };
                row.Controls.Add(lblOppElo);

                // Cột 3: Kết quả
                var lblResult = new Label
                {
                    Text = m.Result,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Location = new Point(415, 14),
                    Size = new Size(90, 26),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Tag = isWin ? "primary" : "danger"
                };
                row.Controls.Add(lblResult);

                // Cột 4: Điểm Elo
                var lblDelta = new Label
                {
                    Text = m.EloDelta,
                    Font = new Font("Consolas", 10f, FontStyle.Bold),
                    Location = new Point(525, 0),
                    Size = new Size(100, rowH),
                    TextAlign = ContentAlignment.MiddleRight,
                    Tag = m.EloDelta.StartsWith("+") ? "primary" : (m.EloDelta.StartsWith("-") ? "danger" : "muted")
                };
                row.Controls.Add(lblDelta);

                // Cột 5: Thời gian
                var lblTime = new Label
                {
                    Text = m.TimeAgo,
                    Font = new Font("Segoe UI", 8.5f),
                    Location = new Point(Math.Max(635, tableW - 150), 0),
                    Size = new Size(134, rowH),
                    TextAlign = ContentAlignment.MiddleRight,
                    Tag = "muted"
                };
                row.Controls.Add(lblTime);

                pnlHistoryRows.Controls.Add(row);
                y += rowH + 6;
            }
        }

        private void ChangeAvatarImage()
        {
            using var ofd = new OpenFileDialog
            {
                Title = "Chọn ảnh đại diện tuyển thủ",
                Filter = "Ảnh (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                _customAvatar = Image.FromFile(ofd.FileName);
                picAvatar.Image = _customAvatar;
                picAvatar.Invalidate();
            }
        }

        private void EditDisplayName()
        {
            using var dlg = new Form
            {
                Text = "Đổi tên hiển thị - CHESS GO",
                Size = new Size(360, 175),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var txtName = new TextBox
            {
                Text = _playerName,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(22, 24),
                Width = 300
            };
            dlg.Controls.Add(txtName);

            var btnOk = new Button
            {
                Text = "Lưu tên mới",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(120, 34),
                Location = new Point(202, 74),
                Cursor = Cursors.Hand
            };
            btnOk.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(txtName.Text))
                {
                    _playerName = txtName.Text.Trim();
                    lblPlayerName.Text = _playerName;
                }
                dlg.Close();
            };
            dlg.Controls.Add(btnOk);

            ThemeManager.ApplyTheme(dlg);
            dlg.ShowDialog(this);
        }

        private static void AddColLabel(Panel parent, string text, int x, int w, ContentAlignment align)
        {
            var lbl = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(x, 0),
                Size = new Size(w, parent.Height),
                TextAlign = align,
                Tag = "muted"
            };
            parent.Controls.Add(lbl);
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