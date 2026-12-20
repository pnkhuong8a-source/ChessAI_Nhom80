using ChessGame.App.UI;
using ChessGame.App.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class ProfileView : UserControl
    {
        public sealed class RecordedMatchItem
        {
            public string Username { get; set; } = string.Empty;
            public string ModeTitle { get; set; } = string.Empty;
            public string ModeSub { get; set; } = string.Empty;
            public string OpponentName { get; set; } = string.Empty;
            public string OpponentSub { get; set; } = string.Empty;
            /// <summary>"Win", "Loss", ho?c "Draw"</summary>
            public string Outcome { get; set; } = "Draw";
            public DateTime PlayedAtUtc { get; set; } = DateTime.UtcNow;
        }

        private static readonly string HistoryFilePath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Data",
            "match_history.json");

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;

        // Top bar
        private Panel pnlTopBar = null!;
        private Button btnBack = null!;
        private Label lblPageTitle = null!;
        private Label lblTopRightTag = null!;

        // Main shell
        private Panel pnlContent = null!;

        // Left profile card
        private Panel pnlLeftCard = null!;
        private Panel pnlAvatarCircle = null!;
        private bool _avatarHovered;
        private Label lblDisplayName = null!;
        private Label lblSubMeta = null!;
        private Panel pnlLeftDivider = null!;
        private Panel pnlRowAccount = null!;
        private Label lblAccountValue = null!;
        private Panel pnlRowCountry = null!;
        private Label lblCountryValue = null!;
        private Panel pnlRowDeck = null!;
        private Panel pnlRankSummaryCard = null!;
        private Label lblRankTitle = null!;
        private Label lblRankDetail = null!;
        private Button btnEditAvatar = null!;
        private Button btnEditName = null!;

        // Right KPI cards
        private Panel pnlKpiGrid = null!;
        private Panel cardTotalMatches = null!;
        private Label lblTotalMatchesVal = null!;
        private Label lblTotalMatchesSub = null!;

        private Panel cardWinRate = null!;
        private Label lblWinRateVal = null!;
        private Label lblWinRateSub = null!;

        private Panel cardWins = null!;
        private Label lblWinsVal = null!;
        private Label lblWinsSub = null!;

        private Panel cardModes = null!;
        private Label lblModesVal = null!;
        private Label lblModesSub = null!;

        // Right match history card
        private Panel pnlHistoryCard = null!;
        private Label lblHistoryHeader = null!;
        private Label lblHistorySub = null!;
        private Panel pnlTableColHeader = null!;
        private Label lblColMode = null!;
        private Label lblColOpponent = null!;
        private Label lblColResult = null!;
        private Label lblColTime = null!;
        private Panel pnlTableDivider = null!;
        private Panel pnlHistoryRowsHost = null!;

        private List<RecordedMatchItem> _userMatches = new();

        public ProfileView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = AssetLoader.LoadBackgroundImage();

            BuildProfileUI();
            ReloadProfileData();

            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible && !this.IsDisposed)
                {
                    ReloadProfileData();
                }
            };

            this.ParentChanged += (s, e) =>
            {
                if (this.Parent != null && !this.IsDisposed)
                {
                    ReloadProfileData();
                }
            };

            this.Disposed += (s, e) =>
            {
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutProfileUI();
                    this.Invalidate();
                }
            };
        }

        private static string GetCurrentUsername()
        {
            var user = UserSession.CurrentAccount;
            return !string.IsNullOrWhiteSpace(user?.Username)
                ? user.Username.Trim()
                : "guest";
        }

        // ==================== LUU & TÍNH TOÁN L?CH S? / T? L? TH?NG ====================
        public static void RecordMatchResult(
            string modeTitle,
            string modeSub,
            string opponentName,
            string opponentSub,
            string outcome)
        {
            try
            {
                var user = UserSession.CurrentAccount;
                string username = GetCurrentUsername();

                var allMatches = LoadAllMatches();
                allMatches.Insert(0, new RecordedMatchItem
                {
                    Username = username,
                    ModeTitle = modeTitle,
                    ModeSub = modeSub,
                    OpponentName = opponentName,
                    OpponentSub = opponentSub,
                    Outcome = outcome,
                    PlayedAtUtc = DateTime.UtcNow
                });

                if (allMatches.Count > 200)
                {
                    allMatches = allMatches.Take(200).ToList();
                }

                SaveAllMatches(allMatches);

                if (user != null)
                {
                    var userMatches = allMatches
                        .Where(m => string.Equals(m.Username, username, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    user.Wins = userMatches.Count(m => string.Equals(m.Outcome, "Win", StringComparison.OrdinalIgnoreCase));
                    user.Losses = userMatches.Count(m => string.Equals(m.Outcome, "Loss", StringComparison.OrdinalIgnoreCase));
                    user.Draws = userMatches.Count(m => string.Equals(m.Outcome, "Draw", StringComparison.OrdinalIgnoreCase));
                    AppServices.Accounts.UpdateAccount(user);
                }
            }
            catch
            {
                // B? qua l?i I/O ngo?i l? d? không ?nh hu?ng lu?ng k?t thúc tr?n
            }
        }

        private static List<RecordedMatchItem> LoadAllMatches()
        {
            try
            {
                if (!File.Exists(HistoryFilePath))
                    return new List<RecordedMatchItem>();

                string json = File.ReadAllText(HistoryFilePath);
                return JsonSerializer.Deserialize<List<RecordedMatchItem>>(json) ?? new List<RecordedMatchItem>();
            }
            catch
            {
                return new List<RecordedMatchItem>();
            }
        }

        private static void SaveAllMatches(List<RecordedMatchItem> items)
        {
            string? dir = Path.GetDirectoryName(HistoryFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(items, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(HistoryFilePath, json);
        }

        private static string GetAccountCountry()
        {
            var user = UserSession.CurrentAccount;
            if (user == null) return "Vi?t Nam";

            if (!string.IsNullOrWhiteSpace(user.Nationality))
                return user.Nationality.Trim();

            return "Vi?t Nam";
        }

        // ==================== V? N?N ====================
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_bgImage != null && this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
            {
                EnsureCachedBackground();
                if (_cachedBgBitmap != null)
                {
                    e.Graphics.DrawImageUnscaled(_cachedBgBitmap, 0, 0);
                    return;
                }
            }
            base.OnPaintBackground(e);
        }

        private void EnsureCachedBackground()
        {
            if (_bgImage == null) return;
            if (_cachedBgBitmap != null && _cachedBgSize == this.ClientSize) return;

            _cachedBgBitmap?.Dispose();
            _cachedBgSize = this.ClientSize;
            _cachedBgBitmap = new Bitmap(_cachedBgSize.Width, _cachedBgSize.Height);

            using var g = Graphics.FromImage(_cachedBgBitmap);
            AssetLoader.DrawCoverBackground(g, new Rectangle(Point.Empty, _cachedBgSize), _bgImage);
            using var veilBrush = new SolidBrush(Color.FromArgb(168, 248, 244, 236));
            g.FillRectangle(veilBrush, new Rectangle(Point.Empty, _cachedBgSize));
        }

        // ==================== KH?I T?O GIAO DI?N ====================
        private void BuildProfileUI()
        {
            this.SuspendLayout();

            // 1. Thanh di?u hu?ng trên cùng
            pnlTopBar = new Panel
            {
                Height = 44,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnBack = new Button
            {
                Text = "? QUAY L?I",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(124, 36),
                Location = new Point(0, 4),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBack, 10);
            btnBack.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            pnlTopBar.Controls.Add(btnBack);

            lblPageTitle = new Label
            {
                Text = "H? SO K? TH?  •  CHESS GO",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Size = new Size(460, 36),
                Location = new Point(140, 4),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblPageTitle);

            lblTopRightTag = new Label
            {
                Text = "? CHOI C?C B?   •   3 CH? Ð? Ð?U",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(340, 36),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblTopRightTag);

            // 2. Khung n?i dung chính
            pnlContent = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlContent);

            // 3. Th? H? So Bên Trái
            pnlLeftCard = new Panel
            {
                Tag = "card"
            };
            SetRoundedRegion(pnlLeftCard, 18);
            pnlLeftCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlLeftCard.Width - 1, pnlLeftCard.Height - 1);
            };
            pnlContent.Controls.Add(pnlLeftCard);

            pnlAvatarCircle = new Panel
            {
                Size = new Size(92, 92),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlAvatarCircle.MouseEnter += (s, e) =>
            {
                _avatarHovered = true;
                pnlAvatarCircle.Invalidate();
            };
            pnlAvatarCircle.MouseLeave += (s, e) =>
            {
                _avatarHovered = false;
                pnlAvatarCircle.Invalidate();
            };
            pnlAvatarCircle.Click += (s, e) => OpenAvatarPicker();
            pnlAvatarCircle.Paint += (s, e) =>
            {
                bool isDark = (this.FindForm()?.BackColor.GetBrightness() ?? this.BackColor.GetBrightness()) < 0.5f;
                AvatarHelper.DrawAvatar(
                    e.Graphics,
                    new Rectangle(0, 0, pnlAvatarCircle.Width, pnlAvatarCircle.Height),
                    UserSession.CurrentAccount,
                    isDark);

                if (_avatarHovered)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var hoverPen = new Pen(Color.FromArgb(210, ThemeManager.Primary), 2.5f);
                    e.Graphics.DrawEllipse(hoverPen, 2, 2, pnlAvatarCircle.Width - 5, pnlAvatarCircle.Height - 5);
                }
            };
            pnlLeftCard.Controls.Add(pnlAvatarCircle);

            lblDisplayName = new Label
            {
                Text = "K? th?",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Height = 36,
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true
            };
            pnlLeftCard.Controls.Add(lblDisplayName);

            lblSubMeta = new Label
            {
                Text = "@guest  •  Vi?t Nam",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Height = 24,
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlLeftCard.Controls.Add(lblSubMeta);

            pnlLeftDivider = new Panel
            {
                Height = 1,
                BackColor = Color.FromArgb(65, ThemeManager.Primary)
            };
            pnlLeftCard.Controls.Add(pnlLeftDivider);

            pnlRowAccount = CreateLeftInfoRow("TÀI KHO?N C?C B?", "?? @guest", "Ðã luu máy", out lblAccountValue);
            pnlRowCountry = CreateLeftInfoRow("QU?C GIA / KHU V?C", "?? Vi?t Nam", "H? so", out lblCountryValue);
            pnlRowDeck = CreateLeftInfoRow("B? SUU T?P TH? BÀI", "?? 52 Th? Chi?n Thu?t", "4 C?p d?", out _);

            pnlLeftCard.Controls.Add(pnlRowAccount);
            pnlLeftCard.Controls.Add(pnlRowCountry);
            pnlLeftCard.Controls.Add(pnlRowDeck);

            pnlRankSummaryCard = new Panel
            {
                Height = 96,
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlRankSummaryCard, 14);
            pnlRankSummaryCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlRankSummaryCard.Width - 1, pnlRankSummaryCard.Height - 1);
            };
            pnlLeftCard.Controls.Add(pnlRankSummaryCard);

            var lblRankCap = new Label
            {
                Text = "DANH HI?U & PHONG Ð?",
                Font = new Font("Consolas", 8.4f, FontStyle.Bold),
                Location = new Point(16, 12),
                Size = new Size(300, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlRankSummaryCard.Controls.Add(lblRankCap);

            lblRankTitle = new Label
            {
                Text = "? Tân K? Th?",
                Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                Location = new Point(16, 33),
                Size = new Size(320, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlRankSummaryCard.Controls.Add(lblRankTitle);

            lblRankDetail = new Label
            {
                Text = "Chua có ván d?u nào du?c ghi nh?n",
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(16, 62),
                Size = new Size(320, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlRankSummaryCard.Controls.Add(lblRankDetail);

            btnEditAvatar = new Button
            {
                Text = "??  Ð?i Avatar",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                Height = 42,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnEditAvatar, 12);
            btnEditAvatar.Click += (s, e) => OpenAvatarPicker();
            pnlLeftCard.Controls.Add(btnEditAvatar);

            btnEditName = new Button
            {
                Text = "?  Ð?i tên",
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                Height = 42,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnEditName, 12);
            btnEditName.Click += BtnEditName_Click;
            pnlLeftCard.Controls.Add(btnEditName);

            // 4. Hàng 4 Th? Th?ng Kê KPI Bên Ph?i Trên
            pnlKpiGrid = new Panel
            {
                Height = 114,
                BackColor = Color.Transparent
            };
            pnlContent.Controls.Add(pnlKpiGrid);

            cardTotalMatches = CreateKpiCard("T?ng tr?n", "?", ThemeManager.Primary, "0", "0 Th?ng / 0 Thua / 0 Hòa", out lblTotalMatchesVal, out lblTotalMatchesSub);
            cardWinRate = CreateKpiCard("T? l? th?ng", "?", Color.FromArgb(46, 125, 82), "0.0%", "Chua có d? li?u", out lblWinRateVal, out lblWinRateSub);
            cardWins = CreateKpiCard("Tr?n th?ng", "??", Color.FromArgb(182, 118, 34), "0", "S? ván giành chi?n th?ng", out lblWinsVal, out lblWinsSub);
            cardModes = CreateKpiCard("Ch? d? choi", "?", Color.FromArgb(62, 108, 168), "3 Ch? d?", "Luy?n • Thu?ng • Gi?i trí", out lblModesVal, out lblModesSub);

            pnlKpiGrid.Controls.Add(cardTotalMatches);
            pnlKpiGrid.Controls.Add(cardWinRate);
            pnlKpiGrid.Controls.Add(cardWins);
            pnlKpiGrid.Controls.Add(cardModes);

            // 5. B?ng L?ch S? Ð?u G?n Ðây
            pnlHistoryCard = new Panel
            {
                Tag = "card"
            };
            SetRoundedRegion(pnlHistoryCard, 18);
            pnlHistoryCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlHistoryCard.Width - 1, pnlHistoryCard.Height - 1);
            };
            pnlContent.Controls.Add(pnlHistoryCard);

            lblHistoryHeader = new Label
            {
                Text = "??  L?CH S? Ð?U G?N ÐÂY",
                Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                Location = new Point(22, 16),
                Size = new Size(360, 28),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlHistoryCard.Controls.Add(lblHistoryHeader);

            lblHistorySub = new Label
            {
                Text = "Các ván d?u g?n nh?t",
                Font = new Font("Segoe UI", 9f),
                Size = new Size(240, 28),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlHistoryCard.Controls.Add(lblHistorySub);

            pnlTableColHeader = new Panel
            {
                Height = 28,
                BackColor = Color.Transparent
            };
            pnlHistoryCard.Controls.Add(pnlTableColHeader);

            lblColMode = CreateTableHeaderLabel("CH? Ð?", ContentAlignment.MiddleLeft);
            lblColOpponent = CreateTableHeaderLabel("Ð?I TH?", ContentAlignment.MiddleLeft);
            lblColResult = CreateTableHeaderLabel("K?T QU?", ContentAlignment.MiddleCenter);
            lblColTime = CreateTableHeaderLabel("TH?I GIAN", ContentAlignment.MiddleRight);

            pnlTableColHeader.Controls.AddRange(new Control[] { lblColMode, lblColOpponent, lblColResult, lblColTime });

            pnlTableDivider = new Panel
            {
                Height = 1,
                BackColor = Color.FromArgb(65, ThemeManager.Primary)
            };
            pnlHistoryCard.Controls.Add(pnlTableDivider);

            pnlHistoryRowsHost = new Panel
            {
                BackColor = Color.Transparent,
                AutoScroll = true
            };
            pnlHistoryCard.Controls.Add(pnlHistoryRowsHost);

            this.ResumeLayout(false);
        }

        private Panel CreateLeftInfoRow(string caption, string mainValue, string rightTag, out Label valueLabelOut)
        {
            var box = new Panel
            {
                Height = 64,
                Tag = "sidebar"
            };
            SetRoundedRegion(box, 14);
            box.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(55, ThemeManager.Primary), 1.1f);
                e.Graphics.DrawRectangle(pen, 0, 0, box.Width - 1, box.Height - 1);
            };

            var lblCap = new Label
            {
                Text = caption,
                Font = new Font("Consolas", 8.2f, FontStyle.Bold),
                Location = new Point(16, 10),
                Size = new Size(220, 18),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            box.Controls.Add(lblCap);

            valueLabelOut = new Label
            {
                Text = mainValue,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Location = new Point(16, 30),
                Size = new Size(240, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            box.Controls.Add(valueLabelOut);

            var lblTag = new Label
            {
                Text = rightTag,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                Size = new Size(100, 44),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted",
                Name = "lblRightTag"
            };
            box.Controls.Add(lblTag);

            box.Resize += (s, e) =>
            {
                lblTag.Location = new Point(box.Width - lblTag.Width - 16, 10);
            };

            return box;
        }

        private Panel CreateKpiCard(
            string title,
            string iconSymbol,
            Color accentColor,
            string defaultVal,
            string defaultSub,
            out Label valLabelOut,
            out Label subLabelOut)
        {
            var card = new Panel
            {
                Height = 114,
                Tag = "card"
            };
            SetRoundedRegion(card, 16);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(70, ThemeManager.Primary), 1.3f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                Location = new Point(16, 12),
                Size = new Size(160, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            card.Controls.Add(lblTitle);

            var lblIcon = new Label
            {
                Text = iconSymbol,
                Font = new Font("Segoe UI Symbol", 11.5f, FontStyle.Bold),
                Size = new Size(28, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = accentColor,
                UseCompatibleTextRendering = true,
                Name = "lblKpiIcon"
            };
            card.Controls.Add(lblIcon);

            valLabelOut = new Label
            {
                Text = defaultVal,
                Font = new Font("Segoe UI", 18.5f, FontStyle.Bold),
                Location = new Point(16, 38),
                Size = new Size(220, 40),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            card.Controls.Add(valLabelOut);

            subLabelOut = new Label
            {
                Text = defaultSub,
                Font = new Font("Segoe UI", 8.6f),
                Location = new Point(16, 82),
                Size = new Size(230, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            card.Controls.Add(subLabelOut);

            var capturedVal = valLabelOut;
            var capturedSub = subLabelOut;
            card.Resize += (s, e) =>
            {
                lblIcon.Location = new Point(card.Width - lblIcon.Width - 14, 11);
                lblTitle.Width = card.Width - 52;
                capturedVal.Width = card.Width - 32;
                capturedSub.Width = card.Width - 32;
            };

            return card;
        }

        private static Label CreateTableHeaderLabel(string text, ContentAlignment align)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Consolas", 8.8f, FontStyle.Bold),
                Height = 24,
                TextAlign = align,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
        }

        // ==================== N?P D? LI?U & TÍNH T? L? TH?NG ====================
        private void ReloadProfileData()
        {
            var user = UserSession.CurrentAccount;
            string username = GetCurrentUsername();
            string fullName = !string.IsNullOrWhiteSpace(user?.FullName) ? user.FullName.Trim() : username;
            string country = GetAccountCountry();

            pnlAvatarCircle?.Invalidate();
            lblDisplayName.Text = fullName;
            lblSubMeta.Text = $"@{username}  •  {country}";
            lblAccountValue.Text = $"?? @{username}";
            lblCountryValue.Text = $"?? {country}";

            var allMatches = LoadAllMatches();
            _userMatches = allMatches
                .Where(m => string.Equals(m.Username, username, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(m => m.PlayedAtUtc)
                .ToList();

            // Ð?ng b? d? phòng n?u d? li?u n?m trong CurrentAccount.MatchHistory
            if (_userMatches.Count == 0 && user?.MatchHistory != null && user.MatchHistory.Count > 0)
            {
                foreach (var h in user.MatchHistory)
                {
                    string outcomeCode = h.Result switch
                    {
                        "Th?ng" => "Win",
                        "Thua" => "Loss",
                        _ => "Draw"
                    };

                    var item = new RecordedMatchItem
                    {
                        Username = username,
                        ModeTitle = h.ModeTitle,
                        ModeSub = $"{h.PlayerSide} • {h.TotalMoves} nu?c",
                        OpponentName = h.OpponentName,
                        OpponentSub = h.Reason,
                        Outcome = outcomeCode,
                        PlayedAtUtc = h.PlayedAt.Kind == DateTimeKind.Utc ? h.PlayedAt : h.PlayedAt.ToUniversalTime()
                    };
                    _userMatches.Add(item);
                    allMatches.Add(item);
                }
                SaveAllMatches(allMatches);
            }

            int totalMatches = _userMatches.Count;
            int wins = _userMatches.Count(m => string.Equals(m.Outcome, "Win", StringComparison.OrdinalIgnoreCase));
            int losses = _userMatches.Count(m => string.Equals(m.Outcome, "Loss", StringComparison.OrdinalIgnoreCase));
            int draws = _userMatches.Count(m => string.Equals(m.Outcome, "Draw", StringComparison.OrdinalIgnoreCase));

            if (user != null && (user.Wins != wins || user.Losses != losses || user.Draws != draws))
            {
                user.Wins = wins;
                user.Losses = losses;
                user.Draws = draws;
                AppServices.Accounts.UpdateAccount(user);
            }

            double winRate = totalMatches > 0 ? (wins * 100.0 / totalMatches) : 0.0;

            lblTotalMatchesVal.Text = totalMatches.ToString();
            lblTotalMatchesSub.Text = $"{wins} Th?ng / {losses} Thua / {draws} Hòa";

            lblWinRateVal.Text = $"{winRate:0.0}%";
            lblWinRateSub.Text = totalMatches > 0
                ? $"Th?ng {wins}/{totalMatches} ván dã d?u"
                : "Chua có d? li?u tr?n d?u";

            lblWinsVal.Text = wins.ToString();
            lblWinsSub.Text = wins > 0
                ? $"Ð?t {winRate:0.0}% t?ng s? ván"
                : "S? ván giành chi?n th?ng";

            if (totalMatches == 0)
            {
                lblRankTitle.Text = "? Tân K? Th?";
                lblRankDetail.Text = "Chua có tr?n d?u nào du?c ghi nh?n";
            }
            else if (winRate >= 70.0 && wins >= 5)
            {
                lblRankTitle.Text = "?? Ð?i Ki?n Tu?ng";
                lblRankDetail.Text = $"T? l? th?ng ?n tu?ng {winRate:0.0}% ({wins} th?ng)";
            }
            else if (winRate >= 50.0)
            {
                lblRankTitle.Text = "? Chi?n Thu?t Gia";
                lblRankDetail.Text = $"Phong d? ?n d?nh • T? l? th?ng {winRate:0.0}%";
            }
            else
            {
                lblRankTitle.Text = "? K? Th? Tri?n V?ng";
                lblRankDetail.Text = $"Ðã hoàn thành {totalMatches} ván • {winRate:0.0}% th?ng";
            }

            lblHistorySub.Text = totalMatches > 0
                ? $"Hi?n th? {Math.Min(15, totalMatches)}/{totalMatches} ván g?n nh?t"
                : "Chua có ván d?u nào";

            RenderMatchHistoryRows();
            LayoutProfileUI();
        }

        private void RenderMatchHistoryRows()
        {
            if (pnlHistoryRowsHost == null) return;

            pnlHistoryRowsHost.SuspendLayout();
            pnlHistoryRowsHost.Controls.Clear();

            if (_userMatches.Count == 0)
            {
                var lblEmpty = new Label
                {
                    Text = "Chua có tr?n d?u nào du?c ghi nh?n.\nHãy hoàn thành m?t ván c? d? xem l?ch s? và t? l? th?ng t?i dây!",
                    Font = new Font("Segoe UI", 9.8f),
                    Size = new Size(Math.Max(320, pnlHistoryRowsHost.Width - 24), 120),
                    Location = new Point(12, 36),
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };
                pnlHistoryRowsHost.Controls.Add(lblEmpty);
                pnlHistoryRowsHost.ResumeLayout(true);
                return;
            }

            int rowW = Math.Max(460, pnlHistoryRowsHost.ClientSize.Width - 6);
            int y = 4;

            foreach (var item in _userMatches.Take(15))
            {
                var row = new Panel
                {
                    Location = new Point(0, y),
                    Size = new Size(rowW, 56),
                    BackColor = Color.Transparent
                };

                row.Paint += (s, e) =>
                {
                    using var linePen = new Pen(Color.FromArgb(35, ThemeManager.Primary), 1f);
                    e.Graphics.DrawLine(linePen, 16, row.Height - 1, row.Width - 16, row.Height - 1);
                };

                var lblModeMain = new Label
                {
                    Text = item.ModeTitle,
                    Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                    Location = new Point(16, 7),
                    Height = 22,
                    TextAlign = ContentAlignment.MiddleLeft,
                    UseCompatibleTextRendering = true
                };
                var lblModeSub = new Label
                {
                    Text = item.ModeSub,
                    Font = new Font("Segoe UI", 8.4f),
                    Location = new Point(16, 29),
                    Height = 20,
                    TextAlign = ContentAlignment.MiddleLeft,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };

                var lblOppMain = new Label
                {
                    Text = $"? {item.OpponentName}",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(180, 7),
                    Height = 22,
                    TextAlign = ContentAlignment.MiddleLeft,
                    UseCompatibleTextRendering = true
                };
                var lblOppSub = new Label
                {
                    Text = item.OpponentSub,
                    Font = new Font("Segoe UI", 8.4f),
                    Location = new Point(180, 29),
                    Height = 20,
                    TextAlign = ContentAlignment.MiddleLeft,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };

                string outcomeCode = item.Outcome.ToLowerInvariant();
                string resText = outcomeCode switch
                {
                    "win" => "Th?ng",
                    "loss" => "Thua",
                    _ => "Hòa"
                };
                Color resColor = outcomeCode switch
                {
                    "win" => Color.FromArgb(42, 134, 78),
                    "loss" => Color.FromArgb(192, 56, 56),
                    _ => Color.FromArgb(145, 112, 46)
                };

                var lblResult = new Label
                {
                    Text = resText,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Location = new Point(360, 14),
                    Size = new Size(92, 28),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = resColor,
                    BackColor = Color.FromArgb(24, resColor),
                    UseCompatibleTextRendering = true
                };
                SetRoundedRegion(lblResult, 8);

                var lblTime = new Label
                {
                    Text = FormatRelativeTime(item.PlayedAtUtc),
                    Font = new Font("Segoe UI", 9f),
                    Location = new Point(460, 14),
                    Size = new Size(120, 28),
                    TextAlign = ContentAlignment.MiddleRight,
                    UseCompatibleTextRendering = true,
                    Tag = "muted"
                };

                row.Controls.AddRange(new Control[]
                {
                    lblModeMain, lblModeSub,
                    lblOppMain, lblOppSub,
                    lblResult, lblTime
                });

                void ArrangeRowColumns()
                {
                    int w = row.Width;
                    int c1X = 16;
                    int c1W = Math.Max(140, (int)(w * 0.31));
                    int c2X = c1X + c1W + 12;
                    int c2W = Math.Max(140, (int)(w * 0.30));
                    int c3X = c2X + c2W + 10;
                    int c3W = Math.Max(88, (int)(w * 0.16));
                    int c4X = c3X + c3W + 10;
                    int c4W = Math.Max(90, w - c4X - 16);

                    lblModeMain.Bounds = new Rectangle(c1X, 7, c1W, 22);
                    lblModeSub.Bounds = new Rectangle(c1X, 29, c1W, 20);

                    lblOppMain.Bounds = new Rectangle(c2X, 7, c2W, 22);
                    lblOppSub.Bounds = new Rectangle(c2X, 29, c2W, 20);

                    int badgeW = Math.Min(92, c3W);
                    lblResult.Bounds = new Rectangle(c3X + (c3W - badgeW) / 2, 14, badgeW, 28);

                    lblTime.Bounds = new Rectangle(c4X, 14, c4W, 28);
                }

                ArrangeRowColumns();
                row.Resize += (s, e) => ArrangeRowColumns();

                pnlHistoryRowsHost.Controls.Add(row);
                y += 58;
            }

            pnlHistoryRowsHost.ResumeLayout(true);
        }

        private static string FormatRelativeTime(DateTime utcTime)
        {
            var span = DateTime.UtcNow - utcTime;
            if (span.TotalMinutes < 2) return "V?a xong";
            if (span.TotalHours < 1) return $"{(int)span.TotalMinutes} phút tru?c";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} gi? tru?c";
            if (span.TotalDays < 2) return "Hôm qua";
            if (span.TotalDays < 30) return $"{(int)span.TotalDays} ngày tru?c";
            return utcTime.ToLocalTime().ToString("dd/MM/yyyy");
        }

        // ==================== CH?NH S?A AVATAR & TÊN HI?N TH? ====================
        private void OpenAvatarPicker()
        {
            var user = UserSession.CurrentAccount;
            if (user == null)
            {
                ChessMessageBox.Show(this,
                    "B?n c?n dang nh?p tài kho?n d? d?i Avatar!",
                    "Chua dang nh?p",
                    ChessMsgType.Warning);
                return;
            }

            if (AvatarHelper.ShowAvatarPicker(this, user))
            {
                pnlAvatarCircle.Invalidate();
            }
        }

        private void BtnEditName_Click(object? sender, EventArgs e)
        {
            var user = UserSession.CurrentAccount;
            if (user == null) return;

            string currentName = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName.Trim() : user.Username;

            using var dlg = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Size = new Size(440, 224),
                BackColor = Color.FromArgb(251, 247, 239),
                KeyPreview = true
            };
            SetRoundedRegion(dlg, 18);

            dlg.Paint += (s, ev) =>
            {
                ev.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(ThemeManager.Primary, 2.2f);
                ev.Graphics.DrawRectangle(pen, 1, 1, dlg.Width - 3, dlg.Height - 3);
            };

            var lblTitle = new Label
            {
                Text = "?  CH?NH S?A TÊN HI?N TH?",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Location = new Point(22, 18),
                Size = new Size(396, 28),
                ForeColor = ThemeManager.Primary,
                UseCompatibleTextRendering = true
            };
            dlg.Controls.Add(lblTitle);

            var lblHint = new Label
            {
                Text = "Nh?p tên k? th? m?i c?a b?n (2 – 24 ký t?):",
                Font = new Font("Segoe UI", 9.2f),
                Location = new Point(22, 54),
                Size = new Size(396, 22),
                ForeColor = Color.FromArgb(78, 66, 50),
                UseCompatibleTextRendering = true
            };
            dlg.Controls.Add(lblHint);

            var txtName = new TextBox
            {
                Text = currentName,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Location = new Point(22, 84),
                Size = new Size(396, 32),
                MaxLength = 24
            };
            dlg.Controls.Add(txtName);

            var btnSave = new Button
            {
                Text = "Luu thay d?i",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(136, 40),
                Location = new Point(282, 156),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            btnSave.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnSave, 10);
            dlg.Controls.Add(btnSave);

            var btnCancel = new Button
            {
                Text = "H?y",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(104, 40),
                Location = new Point(168, 156),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(236, 228, 212),
                ForeColor = Color.FromArgb(52, 42, 32),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnCancel, 10);
            dlg.Controls.Add(btnCancel);

            dlg.AcceptButton = btnSave;
            dlg.CancelButton = btnCancel;

            var owner = this.FindForm();
            if ((owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog()) == DialogResult.OK)
            {
                string newName = txtName.Text.Trim();
                if (newName.Length >= 2)
                {
                    user.FullName = newName;
                    AppServices.Accounts.UpdateAccount(user);
                    ReloadProfileData();
                }
            }
        }

        // ==================== CAN CH?NH B? C?C ====================
        private void LayoutProfileUI()
        {
            if (pnlTopBar == null || pnlContent == null || pnlLeftCard == null || pnlKpiGrid == null || pnlHistoryCard == null)
                return;
            if (this.ClientSize.Width < 500 || this.ClientSize.Height < 420)
                return;

            this.SuspendLayout();

            int marginX = 24;
            int shellW = Math.Min(1640, Math.Max(920, this.ClientSize.Width - marginX * 2));
            int shellX = (this.ClientSize.Width - shellW) / 2;

            pnlTopBar.Bounds = new Rectangle(shellX, 12, shellW, 44);
            lblTopRightTag.Location = new Point(shellW - lblTopRightTag.Width, 4);

            int contentTop = pnlTopBar.Bottom + 10;
            int contentH = Math.Max(520, this.ClientSize.Height - contentTop - 20);
            pnlContent.Bounds = new Rectangle(shellX, contentTop, shellW, contentH);

            int leftW = Math.Clamp((int)(shellW * 0.29), 330, 420);
            int colGap = 20;
            pnlLeftCard.Bounds = new Rectangle(0, 0, leftW, contentH);

            int leftInnerW = leftW - 40;
            pnlAvatarCircle.Location = new Point((leftW - pnlAvatarCircle.Width) / 2, 28);

            lblDisplayName.Bounds = new Rectangle(20, pnlAvatarCircle.Bottom + 14, leftInnerW, 36);
            lblSubMeta.Bounds = new Rectangle(20, lblDisplayName.Bottom + 4, leftInnerW, 24);

            pnlLeftDivider.Bounds = new Rectangle(20, lblSubMeta.Bottom + 16, leftInnerW, 1);

            int rowStartY = pnlLeftDivider.Bottom + 18;
            int rowGap = 12;
            pnlRowAccount.Bounds = new Rectangle(20, rowStartY, leftInnerW, 64);
            pnlRowCountry.Bounds = new Rectangle(20, pnlRowAccount.Bottom + rowGap, leftInnerW, 64);
            pnlRowDeck.Bounds = new Rectangle(20, pnlRowCountry.Bottom + rowGap, leftInnerW, 64);

            int btnY = contentH - 22 - 42;
            int btnGap = 10;
            int halfBtnW = (leftInnerW - btnGap) / 2;
            btnEditAvatar.Bounds = new Rectangle(20, btnY, halfBtnW, 42);
            btnEditName.Bounds = new Rectangle(20 + halfBtnW + btnGap, btnY, leftInnerW - halfBtnW - btnGap, 42);

            int rankTop = pnlRowDeck.Bottom + 14;
            int availForRank = btnEditName.Top - 14 - rankTop;
            if (availForRank >= 84)
            {
                pnlRankSummaryCard.Visible = true;
                pnlRankSummaryCard.Bounds = new Rectangle(20, rankTop, leftInnerW, Math.Min(108, availForRank));
                lblRankTitle.Width = leftInnerW - 32;
                lblRankDetail.Width = leftInnerW - 32;
            }
            else
            {
                pnlRankSummaryCard.Visible = false;
            }

            int rightX = leftW + colGap;
            int rightW = shellW - rightX;
            pnlKpiGrid.Bounds = new Rectangle(rightX, 0, rightW, 114);

            int kpiGap = 14;
            int kpiW = (rightW - kpiGap * 3) / 4;
            cardTotalMatches.Bounds = new Rectangle(0, 0, kpiW, 114);
            cardWinRate.Bounds = new Rectangle(kpiW + kpiGap, 0, kpiW, 114);
            cardWins.Bounds = new Rectangle((kpiW + kpiGap) * 2, 0, kpiW, 114);
            cardModes.Bounds = new Rectangle((kpiW + kpiGap) * 3, 0, rightW - (kpiW + kpiGap) * 3, 114);

            int historyTop = pnlKpiGrid.Bottom + 18;
            int historyH = Math.Max(260, contentH - historyTop);
            pnlHistoryCard.Bounds = new Rectangle(rightX, historyTop, rightW, historyH);

            lblHistorySub.Location = new Point(rightW - lblHistorySub.Width - 22, 16);

            int tableX = 20;
            int tableW = rightW - 40;
            pnlTableColHeader.Bounds = new Rectangle(tableX, 54, tableW, 26);

            int c1X = 16;
            int c1W = Math.Max(140, (int)(tableW * 0.31));
            int c2X = c1X + c1W + 12;
            int c2W = Math.Max(140, (int)(tableW * 0.30));
            int c3X = c2X + c2W + 10;
            int c3W = Math.Max(88, (int)(tableW * 0.16));
            int c4X = c3X + c3W + 10;
            int c4W = Math.Max(90, tableW - c4X - 16);

            lblColMode.Bounds = new Rectangle(c1X, 0, c1W, 24);
            lblColOpponent.Bounds = new Rectangle(c2X, 0, c2W, 24);
            lblColResult.Bounds = new Rectangle(c3X, 0, c3W, 24);
            lblColTime.Bounds = new Rectangle(c4X, 0, c4W, 24);

            pnlTableDivider.Bounds = new Rectangle(tableX, pnlTableColHeader.Bottom + 4, tableW, 1);

            int hostTop = pnlTableDivider.Bottom + 6;
            int hostH = Math.Max(120, historyH - hostTop - 16);
            pnlHistoryRowsHost.Bounds = new Rectangle(tableX, hostTop, tableW, hostH);

            foreach (Control ctrl in pnlHistoryRowsHost.Controls)
            {
                if (ctrl is Panel rowPanel)
                    rowPanel.Width = Math.Max(460, pnlHistoryRowsHost.ClientSize.Width - 6);
                else if (ctrl is Label emptyLbl)
                    emptyLbl.Width = Math.Max(320, pnlHistoryRowsHost.ClientSize.Width - 24);
            }

            this.ResumeLayout(true);
        }

        private static void SetRoundedRegion(Control ctrl, int radius)
        {
            void UpdateRegion()
            {
                if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
                using var path = new GraphicsPath();
                int d = radius * 2;
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(ctrl.Width - d, 0, d, d, 270, 90);
                path.AddArc(ctrl.Width - d, ctrl.Height - d, d, d, 0, 90);
                path.AddArc(0, ctrl.Height - d, d, d, 90, 90);
                path.CloseFigure();
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }

            UpdateRegion();
            ctrl.Resize += (s, e) => UpdateRegion();
        }

        private void ProfileView_Load(object sender, EventArgs e)
        {
        }
    }
}