using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class BotSelectionView : UserControl
    {
        private record BotLevelInfo(
            int Level,
            string Name,
            int Elo,
            string Description,
            string StatusBadge,
            string StatLabel,
            string StatValue,
            int Stars,
            string PlayStyle,
            bool IsExtreme = false
        );

        private readonly List<BotLevelInfo> _bots = new()
        {
            new(1, "Tập Sự", 400, "Dành cho người mới học đi quân.", "✔ Xong", "Tỉ lệ thắng", "100% (3/3)", 3, "Phòng thủ cơ bản, thường bỏ sót quân không bảo vệ."),
            new(2, "Tập Sự Cao Cấp", 600, "Biết phòng thủ các đòn tấn công sơ đẳng.", "✔ Xong", "Tỉ lệ thắng", "100% (2/2)", 3, "Ưu tiên phát triển Mã và Tượng sớm ở khai cuộc."),
            new(3, "Người Chơi Mới", 800, "Nắm vững nguyên lý khai cuộc cơ bản.", "✔ Xong", "Tỉ lệ thắng", "100% (1/1)", 3, "Biết nhập thành an toàn và kiểm soát khu trung tâm."),
            new(4, "Nghiệp Dư", 1000, "Biết tận dụng sai lầm bắt quân không giữ.", "✔ Xong", "Tỉ lệ thắng", "100% (2/2)", 3, "Tận dụng đòn ghim và chĩa đôi khi đối thủ sơ hở."),
            new(5, "Bán Chuyên", 1200, "Bắt đầu tính toán chiến thuật 2-3 nước.", "🎯 Đang chọn", "Thử thách sao", "2 / 3 Sao", 2, "Tấn công trực diện cánh vua, đổi quân khi có lợi thế."),
            new(6, "Kỳ Thủ CLB", 1400, "Lối đánh chủ động, phản công sắc bén.", "🔥 Khó", "Độ nguy hiểm", "Cao", 0, "Chủ động mở cột tấn công và phối hợp Xe - Hậu."),
            new(7, "Kiện Tướng FIDE", 1600, "Khai thác điểm yếu cấu trúc tốt chớp nhoáng.", "⚡ Rất Khó", "Đặc trưng AI", "Tia Sét Tím", 0, "Áp đặt thế trận chặt chẽ, bóp nghẹt không gian di chuyển."),
            new(8, "Kiện Tướng Quốc Tế", 1900, "Độ chính xác cao, rất ít sơ hở tàn cuộc.", "🏅 Thử Thách", "Huy hiệu", "Vương Miện Đồng", 0, "Tính toán sâu trung cuộc và chuyển tàn cuộc chuẩn xác."),
            new(9, "Đại Kiện Tướng", 2200, "Phân tích sâu 18 nước, bẫy chiến thuật ngầm.", "🤖 Huyền Thoại", "Phân tích", "Crystal Core AI", 0, "Thí quân tạo thế công dài hạn theo phong cách Đại Kiện Tướng."),
            new(10, "Siêu AI Vô Địch", 2600, "Khả năng tự học lượng tử không tì vết.", "⚠ Cực Hạn", "Lõi tính toán", "Quantum Dark", 0, "Sức mạnh tính toán tối đa, trừng phạt mọi nước đi thiếu chính xác.", true)
        };

        private int _selectedLevel = 5;
        private string _selectedSide = "White";

        private Panel pnlHeader = null!;
        private Panel pnlGrid = null!;
        private Panel pnlBottomDeck = null!;

        private Label lblSelectedBotTitle = null!;
        private Label lblSelectedBotStyle = null!;
        private Button btnWhite = null!;
        private Button btnRandom = null!;
        private Button btnBlack = null!;
        private CheckBox chkAiHint = null!;
        private CheckBox chkBlunderWarn = null!;

        public BotSelectionView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildUI();

            this.Resize += (s, e) => LayoutUI();
            LayoutUI();
        }

        private void BuildUI()
        {
            // 1. TOP HEADER BAR
            pnlHeader = new Panel
            {
                Height = 64,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlHeader);

            var btnBack = new Button
            {
                Text = "← QUAY LẠI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(125, 38),
                Location = new Point(0, 13),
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
                Name = "lblTitle",
                Text = "ĐẤU VỚI BOT - LUYỆN TẬP",
                Font = new Font("Segoe UI", 17.5f, FontStyle.Bold),
                Size = new Size(440, 34),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlHeader.Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Name = "lblSub",
                Text = "HUẤN LUYỆN KỲ PHỔ TRÍ TUỆ NHÂN TẠO",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Size = new Size(440, 18),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "primary"
            };
            pnlHeader.Controls.Add(lblSub);

            var pnlStarBadge = new Panel
            {
                Name = "pnlStarBadge",
                Size = new Size(195, 44),
                Tag = "card"
            };
            pnlStarBadge.Paint += (s, e) => ApplyRoundedCorners(pnlStarBadge, 12);
            pnlHeader.Controls.Add(pnlStarBadge);

            var lblProgressTitle = new Label
            {
                Text = "TIẾN ĐỘ DIỆT BOT",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Location = new Point(12, 5),
                AutoSize = true,
                Tag = "muted"
            };
            pnlStarBadge.Controls.Add(lblProgressTitle);

            var lblProgressVal = new Label
            {
                Text = "★ 14 / 30 Sao Vàng",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(12, 21),
                AutoSize = true,
                Tag = "primary"
            };
            pnlStarBadge.Controls.Add(lblProgressVal);

            // 2. GRID 5x2 (10 CẤP ĐỘ BOT)
            pnlGrid = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlGrid);

            // 3. BOTTOM CONTROL DECK BAR
            pnlBottomDeck = new Panel
            {
                Height = 82,
                Tag = "sidebar"
            };
            pnlBottomDeck.Paint += (s, e) => ApplyRoundedCorners(pnlBottomDeck, 16);
            this.Controls.Add(pnlBottomDeck);

            lblSelectedBotTitle = new Label
            {
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Location = new Point(20, 14),
                Size = new Size(360, 26),
                Tag = "primary"
            };
            pnlBottomDeck.Controls.Add(lblSelectedBotTitle);

            lblSelectedBotStyle = new Label
            {
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(20, 42),
                Size = new Size(370, 24),
                Tag = "muted"
            };
            pnlBottomDeck.Controls.Add(lblSelectedBotStyle);

            // Chọn phe cầm quân
            var lblSideCaption = new Label
            {
                Name = "lblSideCaption",
                Text = "CHỌN PHE CẦM QUÂN",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Size = new Size(330, 16),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "muted"
            };
            pnlBottomDeck.Controls.Add(lblSideCaption);

            btnWhite = CreateSideButton("⚪ Trắng", 104, () => SelectSide("White"));
            btnRandom = CreateSideButton("⇄ Ngẫu nhiên", 112, () => SelectSide("Random"));
            btnBlack = CreateSideButton("⚫ Đen", 96, () => SelectSide("Black"));
            pnlBottomDeck.Controls.Add(btnWhite);
            pnlBottomDeck.Controls.Add(btnRandom);
            pnlBottomDeck.Controls.Add(btnBlack);

            // Trợ giúp ván đấu
            chkAiHint = new CheckBox
            {
                Name = "chkAiHint",
                Text = "Gợi ý AI Tối Ưu",
                Checked = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = true
            };
            pnlBottomDeck.Controls.Add(chkAiHint);

            chkBlunderWarn = new CheckBox
            {
                Name = "chkBlunderWarn",
                Text = "Cảnh Báo Nước Đi Ẩu",
                Checked = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = true
            };
            pnlBottomDeck.Controls.Add(chkBlunderWarn);

            // Nút CTA BẮT ĐẦU ĐẤU
            var btnStart = new Button
            {
                Name = "btnStart",
                Text = "⚔  BẮT ĐẦU ĐẤU",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Size = new Size(205, 48),
                Cursor = Cursors.Hand
            };
            btnStart.Paint += (s, e) => ApplyRoundedCorners(btnStart, 14);
            btnStart.Click += (s, e) => StartBotMatch();
            pnlBottomDeck.Controls.Add(btnStart);

            UpdateSelectedBotSummary();
            UpdateSideButtonsVisual();
        }

        private void LayoutUI()
        {
            if (pnlHeader == null || pnlGrid == null || pnlBottomDeck == null) return;

            int marginX = 24;
            int contentW = Math.Max(940, this.ClientSize.Width - marginX * 2);

            pnlHeader.Location = new Point(marginX, 10);
            pnlHeader.Width = contentW;

            var lblSub = pnlHeader.Controls["lblSub"];
            var lblTitle = pnlHeader.Controls["lblTitle"];
            var pnlStar = pnlHeader.Controls["pnlStarBadge"];
            if (lblSub != null) lblSub.Location = new Point((contentW - lblSub.Width) / 2, 4);
            if (lblTitle != null) lblTitle.Location = new Point((contentW - lblTitle.Width) / 2, 22);
            if (pnlStar != null) pnlStar.Location = new Point(contentW - pnlStar.Width, 10);

            pnlBottomDeck.Location = new Point(marginX, Math.Max(540, this.ClientSize.Height - 96));
            pnlBottomDeck.Width = contentW;

            // Căn chỉnh các thành phần trong thanh điều khiển dưới đáy
            var btnStart = pnlBottomDeck.Controls["btnStart"];
            if (btnStart != null)
                btnStart.Location = new Point(contentW - btnStart.Width - 18, 17);

            int sideStartX = Math.Max(395, (contentW - 520) / 2);
            var lblSideCap = pnlBottomDeck.Controls["lblSideCaption"];
            if (lblSideCap != null) lblSideCap.Location = new Point(sideStartX, 10);

            btnWhite.Location = new Point(sideStartX, 30);
            btnRandom.Location = new Point(btnWhite.Right + 6, 30);
            btnBlack.Location = new Point(btnRandom.Right + 6, 30);

            int chkX = btnBlack.Right + 18;
            chkAiHint.Location = new Point(chkX, 20);
            chkBlunderWarn.Location = new Point(chkX, 44);

            // Lưới 5x2
            int gridTop = pnlHeader.Bottom + 10;
            int gridH = Math.Max(390, pnlBottomDeck.Top - gridTop - 12);
            pnlGrid.Location = new Point(marginX, gridTop);
            pnlGrid.Size = new Size(contentW, gridH);

            RebuildBotGrid(contentW, gridH);
        }

        private void RebuildBotGrid(int totalW, int totalH)
        {
            pnlGrid.Controls.Clear();
            int cols = 5;
            int rows = 2;
            int gapX = 14;
            int gapY = 12;

            int cardW = (totalW - gapX * (cols - 1)) / cols;
            int cardH = (totalH - gapY * (rows - 1)) / rows;

            for (int i = 0; i < _bots.Count; i++)
            {
                int r = i / cols;
                int c = i % cols;
                int x = c * (cardW + gapX);
                int y = r * (cardH + gapY);

                pnlGrid.Controls.Add(CreateBotCard(_bots[i], x, y, cardW, cardH));
            }
        }

        private Panel CreateBotCard(BotLevelInfo bot, int x, int y, int w, int h)
        {
            bool isSelected = bot.Level == _selectedLevel;

            var card = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                Tag = isSelected ? "card-high" : "card",
                Cursor = Cursors.Hand
            };
            card.Paint += (s, e) =>
            {
                ApplyRoundedCorners(card, 16);
                if (isSelected)
                {
                    using var pen = new Pen(ThemeManager.Primary, 3);
                    e.Graphics.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);
                }
            };

            // Dòng trên: Cấp độ + ELO + Huy hiệu trạng thái
            var lblLevel = new Label
            {
                Text = $"CẤP {bot.Level:00}  •  {bot.Elo} ELO",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                Location = new Point(12, 10),
                Size = new Size(w - 24, 18),
                Tag = isSelected ? "primary" : (bot.IsExtreme ? "danger" : "muted")
            };
            card.Controls.Add(lblLevel);

            // Số sao đạt được
            string starsText = bot.Stars switch
            {
                3 => "★★★",
                2 => "★★☆",
                1 => "★☆☆",
                _ => "☆☆☆"
            };
            var lblStars = new Label
            {
                Text = $"{starsText}   {bot.StatusBadge}",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(12, 30),
                Size = new Size(w - 24, 18),
                Tag = bot.Stars > 0 ? "primary" : "muted"
            };
            card.Controls.Add(lblStars);

            // Tên Bot
            var lblName = new Label
            {
                Text = bot.Name,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(12, 54),
                Size = new Size(w - 24, 24),
                ForeColor = bot.IsExtreme ? ThemeManager.Danger : (isSelected ? ThemeManager.Primary : ThemeManager.TextPrimary)
            };
            card.Controls.Add(lblName);

            // Mô tả ngắn
            var lblDesc = new Label
            {
                Text = bot.Description,
                Font = new Font("Segoe UI", 8f),
                Location = new Point(12, 80),
                Size = new Size(w - 24, Math.Max(34, h - 122)),
                Tag = "muted"
            };
            card.Controls.Add(lblDesc);

            // Thanh chỉ số đáy thẻ
            var pnlStat = new Panel
            {
                Location = new Point(10, h - 34),
                Size = new Size(w - 20, 24),
                Tag = "sidebar"
            };
            pnlStat.Paint += (s, e) => ApplyRoundedCorners(pnlStat, 8);
            card.Controls.Add(pnlStat);

            var lblStat = new Label
            {
                Text = $"{bot.StatLabel}: {bot.StatValue}",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = isSelected ? "primary" : "muted"
            };
            pnlStat.Controls.Add(lblStat);

            // Bấm vào thẻ hoặc control con đều chọn cấp độ Bot này
            void SelectThisBot(object? sender, EventArgs e)
            {
                _selectedLevel = bot.Level;
                UpdateSelectedBotSummary();
                RebuildBotGrid(pnlGrid.Width, pnlGrid.Height);
                ThemeManager.ApplyTheme(this);
            }

            card.Click += SelectThisBot;
            foreach (Control child in card.Controls)
                child.Click += SelectThisBot;

            return card;
        }

        private Button CreateSideButton(string text, int w, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Size = new Size(w, 36),
                Cursor = Cursors.Hand
            };
            btn.Paint += (s, e) => ApplyRoundedCorners(btn, 10);
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private void SelectSide(string side)
        {
            _selectedSide = side;
            UpdateSideButtonsVisual();
        }

        private void UpdateSideButtonsVisual()
        {
            if (btnWhite == null) return;
            btnWhite.Tag = _selectedSide == "White" ? null : "nav";
            btnRandom.Tag = _selectedSide == "Random" ? null : "nav";
            btnBlack.Tag = _selectedSide == "Black" ? null : "nav";
            ThemeManager.ApplyTheme(this);
        }

        private void UpdateSelectedBotSummary()
        {
            var bot = _bots.Find(b => b.Level == _selectedLevel) ?? _bots[4];
            lblSelectedBotTitle.Text = $"ĐỐI THỦ: CẤP {bot.Level:00} - {bot.Name.ToUpper()} ({bot.Elo} ELO)";
            lblSelectedBotStyle.Text = $"Phong cách: {bot.PlayStyle}";
        }

        private void StartBotMatch()
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView());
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