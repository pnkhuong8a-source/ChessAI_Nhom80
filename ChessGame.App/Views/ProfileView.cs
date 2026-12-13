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
            bool IsBot,
            string Result,
            string TimeAgo
        );

        private readonly List<MatchHistoryItem> _recentMatches = new()
        {
            new("Đấu Giải Trí", "Vào nhanh • 52 Thẻ", "Bot Chiến Thuật", true, "Thắng", "Gần đây"),
            new("Đấu Luyện", "Cấp độ Trung bình", "Bot Luyện Tập", true, "Thắng", "Hôm qua"),
            new("Đấu Thường", "1vs1 Cùng máy", "Người chơi 2", false, "Hòa", "2 ngày trước"),
            new("Đấu Giải Trí", "Phòng 1vs1 • 52 Thẻ", "Người chơi 2", false, "Thắng", "3 ngày trước")
        };

        private string _playerName = "Kỳ Thủ ChessGo";
        private Image? _customAvatar;

        private Panel pnlHeader = null!;
        private Panel pnlLeftCard = null!;
        private Panel pnlRightArea = null!;
        private Panel pnlStatsGrid = null!;
        private Panel pnlHistoryCard = null!;
        private Panel pnlHistoryRows = null!;

        private PictureBox picAvatar = null!;
        private Label lblPlayerName = null!;

        public ProfileView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;

            var acc = LoginView.CurrentAccount;
            if (acc != null && !string.IsNullOrWhiteSpace(acc.FullName))
                _playerName = acc.FullName;
            else if (acc != null && !string.IsNullOrWhiteSpace(acc.Username))
                _playerName = acc.Username;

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
                Text = "HỒ SƠ KỲ THỦ   •   CHESS GO",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(142, 12),
                AutoSize = true
            };
            pnlHeader.Controls.Add(lblTitle);

            var lblQuickMeta = new Label
            {
                Name = "lblQuickMeta",
                Text = "♟ CHƠI CỤC BỘ   •   3 CHẾ ĐỘ ĐẤU",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlHeader.Controls.Add(lblQuickMeta);

            // 2. CỘT TRÁI (34%): THẺ THÔNG TIN CÁ NHÂN
            pnlLeftCard = new Panel
            {
                Tag = "card"
            };
            pnlLeftCard.Paint += (s, e) => ApplyRoundedCorners(pnlLeftCard, 18);
            this.Controls.Add(pnlLeftCard);

            BuildLeftColumn();

            // 3. CỘT PHẢI (66%): 4 THẺ THỐNG KÊ + LỊCH SỬ ĐẤU GẦN ĐÂY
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
            var acc = LoginView.CurrentAccount;
            string usernameText = acc != null && !string.IsNullOrWhiteSpace(acc.Username)
                ? $"@{acc.Username}"
                : "@guest";
            string nationText = acc != null && !string.IsNullOrWhiteSpace(acc.Nationality)
                ? acc.Nationality
                : "Việt Nam";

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
                Text = $"{usernameText}   •   {nationText}",
                Font = new Font("Consolas", 8.8f, FontStyle.Bold),
                Height = 20,
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlLeftCard.Controls.Add(lblIdBadge);

            // Khối 1: Thông tin tài khoản
            var pnlAccountInfo = CreateInfoBlock("TÀI KHOẢN CỤC BỘ", $"👤  {usernameText}", "Đã lưu máy", 184, 62);
            pnlAccountInfo.Name = "pnlAccountInfo";
            pnlLeftCard.Controls.Add(pnlAccountInfo);

            // Khối 2: Khu vực / Quốc tịch
            var pnlNation = CreateInfoBlock("QUỐC GIA / KHU VỰC", $"🌏  {nationText}", "Hồ sơ", 258, 62);
            pnlNation.Name = "pnlNation";
            pnlLeftCard.Controls.Add(pnlNation);

            // Khối 3: Chế độ yêu thích
            var pnlFavoriteMode = CreateInfoBlock("BỘ SƯU TẬP THẺ BÀI", "🎴  52 Thẻ Chiến Thuật", "4 Cấp độ", 332, 62);
            pnlFavoriteMode.Name = "pnlFavoriteMode";
            pnlLeftCard.Controls.Add(pnlFavoriteMode);

            // Nút chỉnh sửa hồ sơ ở đáy cột trái
            var btnEditProfile = new Button
            {
                Name = "btnEditProfile",
                Text = "✎  Chỉnh sửa tên hiển thị",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Height = 36,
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
                Location = new Point(14, 29),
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
                Text = "Các ván đấu gần nhất",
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

            AddColLabel(pnlTableHead, "CHẾ ĐỘ", 14, 190, ContentAlignment.MiddleLeft);
            AddColLabel(pnlTableHead, "ĐỐI THỦ", 220, 230, ContentAlignment.MiddleLeft);
            AddColLabel(pnlTableHead, "KẾT QUẢ", 465, 110, ContentAlignment.MiddleCenter);
            AddColLabel(pnlTableHead, "THỜI GIAN", 595, 160, ContentAlignment.MiddleRight);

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

            // Cột trái (34%)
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
            foreach (string name in new[] { "pnlAccountInfo", "pnlNation", "pnlFavoriteMode" })
            {
                if (pnlLeftCard.Controls[name] is Panel blk)
                {
                    blk.Width = blockW;
                    var badge = blk.Controls["lblBlockBadge"];
                    if (badge != null)
                        badge.Location = new Point(blockW - badge.Width - 14, 21);
                }
            }

            var btnEdit = pnlLeftCard.Controls["btnEditProfile"];
            if (btnEdit != null)
            {
                btnEdit.Location = new Point(18, bodyH - 48);
                btnEdit.Width = blockW;
            }

            // Cột phải (66%)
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

            var acc = LoginView.CurrentAccount;
            int wins = acc?.Wins ?? 0;
            int losses = acc?.Losses ?? 0;
            int draws = acc?.Draws ?? 0;
            int total = wins + losses + draws;
            double winRate = total == 0 ? 0.0 : Math.Round((double)wins / total * 100, 1);

            var stats = new (string Title, string Icon, string Value, string Sub, bool HighlightPrimary)[]
            {
                ("Tổng trận", "♟", total.ToString(), $"{wins} Thắng / {losses} Thua / {draws} Hòa", false),
                ("Tỷ lệ thắng", "◔", $"{winRate:0.0}%", total > 0 ? "Thành tích cá nhân" : "Chưa có dữ liệu", true),
                ("Trận thắng", "🏆", wins.ToString(), "Số ván giành chiến thắng", true),
                ("Chế độ chơi", "🎴", "3 Chế độ", "Luyện • Thường • Giải trí", false)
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
                bool isDraw = m.Result == "Hòa";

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
                    Size = new Size(190, 20)
                };
                row.Controls.Add(lblMode);

                var lblSubMode = new Label
                {
                    Text = m.SubMode,
                    Font = new Font("Segoe UI", 8f),
                    Location = new Point(14, 28),
                    Size = new Size(190, 18),
                    Tag = "muted"
                };
                row.Controls.Add(lblSubMode);

                // Cột 2: Đối thủ
                var lblOpp = new Label
                {
                    Text = (m.IsBot ? "🤖 " : "♚ ") + m.OpponentName,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(220, 8),
                    Size = new Size(230, 20)
                };
                row.Controls.Add(lblOpp);

                var lblOppType = new Label
                {
                    Text = m.IsBot ? "Đối thủ máy (AI)" : "Người chơi cùng máy",
                    Font = new Font("Segoe UI", 8f),
                    Location = new Point(220, 28),
                    Size = new Size(230, 18),
                    Tag = "muted"
                };
                row.Controls.Add(lblOppType);

                // Cột 3: Kết quả
                var lblResult = new Label
                {
                    Text = m.Result,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Location = new Point(465, 14),
                    Size = new Size(110, 26),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Tag = isWin ? "primary" : (isDraw ? "muted" : "danger")
                };
                row.Controls.Add(lblResult);

                // Cột 4: Thời gian
                var lblTime = new Label
                {
                    Text = m.TimeAgo,
                    Font = new Font("Segoe UI", 8.5f),
                    Location = new Point(Math.Max(595, tableW - 175), 0),
                    Size = new Size(155, rowH),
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
                Title = "Chọn ảnh đại diện kỳ thủ",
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

                    if (LoginView.CurrentAccount != null)
                    {
                        LoginView.CurrentAccount.FullName = _playerName;
                        LocalAccountStorage.UpdateAccount(LoginView.CurrentAccount);
                    }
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

        private void ProfileView_Load(object sender, EventArgs e)
        {

        }
    }
}