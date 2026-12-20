using ChessGame.Core.Helpers;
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
using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;

namespace ChessGame.App.Views
{
    public partial class BotSelectionView : UserControl
    {
        private sealed class BotTierInfo
        {
            public int Level { get; init; }
            public string Title { get; init; } = string.Empty;
            public string DifficultyLabel { get; init; } = string.Empty;
            public string Description { get; init; } = string.Empty;
            public string PlayStyle { get; init; } = string.Empty;
            public string PieceSymbol { get; init; } = "?";
            public Color AccentColor { get; init; } = Color.FromArgb(124, 98, 24);
            public bool IsExtreme { get; init; }
        }

        private sealed class LevelProgressRecord
        {
            public int Wins { get; set; }
            public int TotalMatches { get; set; }
            public int BestStars { get; set; }
        }

        private static readonly BotTierInfo[] BotTiers =
        {
            new()
            {
                Level = 1, Title = "T?p S?", DifficultyLabel = "So C?p",
                Description = "Dành cho ngu?i m?i b?t d?u làm quen cách di quân.",
                PlayStyle = "L?i dánh co b?n, thiên v? di chuy?n t? do",
                PieceSymbol = "?", AccentColor = Color.FromArgb(74, 124, 89)
            },
            new()
            {
                Level = 2, Title = "T?p S? Cao C?p", DifficultyLabel = "So C?p+",
                Description = "Bi?t phòng th? các dòn t?n công so d?ng.",
                PlayStyle = "Phòng th? an toàn, uu tiên gi? quân ch? l?c",
                PieceSymbol = "?", AccentColor = Color.FromArgb(74, 124, 89)
            },
            new()
            {
                Level = 3, Title = "Ngu?i Choi M?i", DifficultyLabel = "Co B?n",
                Description = "N?m v?ng nguyên lý khai cu?c và ki?m soát trung tâm.",
                PlayStyle = "Khai cu?c chu?n m?c, phát tri?n Mã và Tu?ng s?m",
                PieceSymbol = "?", AccentColor = Color.FromArgb(56, 118, 138)
            },
            new()
            {
                Level = 4, Title = "Nghi?p Du", DifficultyLabel = "Co B?n+",
                Description = "Bi?t t?n d?ng sai l?m b?t quân không du?c b?o v?.",
                PlayStyle = "Ch?p th?i co t?t, ph?n công khi d?i th? h? su?n",
                PieceSymbol = "?", AccentColor = Color.FromArgb(56, 118, 138)
            },
            new()
            {
                Level = 5, Title = "Bán Chuyên", DifficultyLabel = "Trung Bình",
                Description = "B?t d?u tính toán chi?n thu?t ph?i h?p 2-3 nu?c.",
                PlayStyle = "T?n công tr?c di?n cánh vua, d?i công c?i m?",
                PieceSymbol = "?", AccentColor = Color.FromArgb(146, 108, 28)
            },
            new()
            {
                Level = 6, Title = "K? Th? CLB", DifficultyLabel = "Khó",
                Description = "L?i dánh ch? d?ng, ph?i h?p Xe - Tu?ng ph?n công bén.",
                PlayStyle = "Gây áp l?c liên t?c lên các c?t m? trung tâm",
                PieceSymbol = "?", AccentColor = Color.FromArgb(164, 96, 48)
            },
            new()
            {
                Level = 7, Title = "Ki?n Tu?ng FIDE", DifficultyLabel = "R?t Khó",
                Description = "Khai thác di?m y?u c?u trúc t?t và ghim quân ch?p nhoáng.",
                PlayStyle = "Ðánh v? trí ch?t ch?, ép th? c? tàn uu th?",
                PieceSymbol = "?", AccentColor = Color.FromArgb(164, 96, 48)
            },
            new()
            {
                Level = 8, Title = "Ki?n Tu?ng Qu?c T?", DifficultyLabel = "Th? Thách",
                Description = "Ð? chính xác cao, r?t ít so h? trong giai do?n tàn cu?c.",
                PlayStyle = "Ki?m soát không gian toàn di?n, chuy?n hóa uu th?",
                PieceSymbol = "?", AccentColor = Color.FromArgb(132, 76, 138)
            },
            new()
            {
                Level = 9, Title = "Ð?i Ki?n Tu?ng", DifficultyLabel = "Huy?n Tho?i",
                Description = "Phân tích sâu nhi?u bi?n hóa, giang b?y chi?n thu?t ng?m.",
                PlayStyle = "Hy sinh ch?t l?y th? công, tính toán sâu",
                PieceSymbol = "?", AccentColor = Color.FromArgb(132, 76, 138)
            },
            new()
            {
                Level = 10, Title = "Siêu AI Vô Ð?ch", DifficultyLabel = "C?c H?n",
                Description = "S?c tính t?i da, khai thác m?i sai sót nh? nh?t.",
                PlayStyle = "Toàn di?n hoàn h?o c? khai cu?c, trung cu?c và tàn cu?c",
                PieceSymbol = "?", AccentColor = Color.FromArgb(188, 48, 48), IsExtreme = true
            }
        };

        private static readonly object ProgressLock = new();
        private static readonly string ProgressFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChessGameApp",
            "practice_progress.json");

        private Panel pnlTopBar = null!;
        private Button btnBack = null!;
        private Label lblSubHeader = null!;
        private Label lblMainTitle = null!;
        private Panel pnlProgressBadge = null!;

        private Panel pnlCardsGrid = null!;
        private readonly Panel[] _tierCards = new Panel[10];

        private Panel pnlBottomBar = null!;
        private Label lblSelectedEnemy = null!;
        private Label lblSelectedStyle = null!;
        private Label lblSideTitle = null!;
        private readonly List<Button> _sideButtons = new();
        private CheckBox chkOptimalHint = null!;
        private CheckBox chkBlunderWarn = null!;
        private Button btnStartPractice = null!;

        private int _selectedLevelIndex = -1;
        private string _selectedSide = "Tr?ng";
        private Dictionary<int, LevelProgressRecord> _userProgress = new();

        private static readonly string[] SideDisplayLabels = { "? Tr?ng", "? Ng?u nhiên", "? Ðen" };
        private static readonly string[] SideInternalValues = { "Tr?ng", "Ng?u nhiên", "Ðen" };

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;

        public BotSelectionView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = AssetLoader.LoadBackgroundImage();
            _userProgress = LoadCurrentUserProgress();

            BuildPracticeUI();
            RefreshSelectedTierDetails();

            this.Disposed += (s, e) =>
            {
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutPracticeUI();
                    this.Invalidate();
                }
            };
        }

        private static string GetAccountProgressKey()
        {
            string? username = UserSession.CurrentAccount?.Username;
            return string.IsNullOrWhiteSpace(username) ? "guest" : username.Trim().ToLowerInvariant();
        }

        private static Dictionary<string, Dictionary<int, LevelProgressRecord>> LoadAllProgressStore()
        {
            try
            {
                if (!File.Exists(ProgressFilePath))
                    return new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);

                string json = File.ReadAllText(ProgressFilePath);
                return JsonSerializer.Deserialize<Dictionary<string, Dictionary<int, LevelProgressRecord>>>(json)
                       ?? new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new Dictionary<string, Dictionary<int, LevelProgressRecord>>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static void SaveAllProgressStore(Dictionary<string, Dictionary<int, LevelProgressRecord>> store)
        {
            try
            {
                string? dir = Path.GetDirectoryName(ProgressFilePath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(store, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ProgressFilePath, json);
            }
            catch
            {
            }
        }

        private static Dictionary<int, LevelProgressRecord> LoadCurrentUserProgress()
        {
            lock (ProgressLock)
            {
                var store = LoadAllProgressStore();
                string key = GetAccountProgressKey();
                return store.TryGetValue(key, out var progress)
                    ? progress
                    : new Dictionary<int, LevelProgressRecord>();
            }
        }

        public static void RecordPracticeMatchResult(int level, bool playerWon, int undoCount = 0)
        {
            if (level < 1 || level > 10) return;

            lock (ProgressLock)
            {
                var store = LoadAllProgressStore();
                string key = GetAccountProgressKey();
                if (!store.TryGetValue(key, out var userMap))
                {
                    userMap = new Dictionary<int, LevelProgressRecord>();
                    store[key] = userMap;
                }

                if (!userMap.TryGetValue(level, out var record))
                {
                    record = new LevelProgressRecord();
                    userMap[level] = record;
                }

                record.TotalMatches++;
                if (playerWon)
                {
                    record.Wins++;
                    int earnedStars = undoCount <= 0 ? 3 : (undoCount <= 2 ? 2 : 1);
                    if (earnedStars > record.BestStars)
                        record.BestStars = earnedStars;
                }

                SaveAllProgressStore(store);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _userProgress = LoadCurrentUserProgress();
            pnlProgressBadge?.Invalidate();
            LayoutPracticeUI();
            RefreshSideButtonStyles();
        }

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

        private void BuildPracticeUI()
        {
            this.SuspendLayout();

            // 1. THANH TIÊU Ð? TRÊN CÙNG
            pnlTopBar = new Panel
            {
                Height = 64,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnBack = new Button
            {
                Text = "? QUAY L?I",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(0, 12),
                Size = new Size(156, 40),
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBack, 12);
            btnBack.Click += (s, e) =>
            {
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            pnlTopBar.Controls.Add(btnBack);

            lblSubHeader = new Label
            {
                Text = "HU?N LUY?N K? PH? TRÍ TU? NHÂN T?O",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Size = new Size(560, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblSubHeader);

            lblMainTitle = new Label
            {
                Text = "?  Ð?U LUY?N - LUY?N T?P AI",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Size = new Size(560, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblMainTitle);

            pnlProgressBadge = new Panel
            {
                Size = new Size(242, 52),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlProgressBadge, 14);
            pnlProgressBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var fill = new SolidBrush(Color.FromArgb(26, ThemeManager.Primary));
                using var pen = new Pen(Color.FromArgb(95, ThemeManager.Primary), 1.4f);
                e.Graphics.FillRectangle(fill, 0, 0, pnlProgressBadge.Width, pnlProgressBadge.Height);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlProgressBadge.Width - 1, pnlProgressBadge.Height - 1);

                int totalStars = _userProgress.Values.Sum(r => Math.Clamp(r.BestStars, 0, 3));

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var capFont = new Font("Segoe UI", 8f, FontStyle.Bold);
                using var valFont = new Font("Segoe UI", 9.8f, FontStyle.Bold);
                using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);
                using var primBrush = new SolidBrush(ThemeManager.Primary);

                e.Graphics.DrawString("TI?N Ð? Ð?U LUY?N", capFont, mutedBrush, new RectangleF(6, 4, pnlProgressBadge.Width - 12, 20), sf);
                e.Graphics.DrawString($"? {totalStars} / 30 Sao Vàng", valFont, primBrush, new RectangleF(6, 23, pnlProgressBadge.Width - 12, 24), sf);
            };
            pnlTopBar.Controls.Add(pnlProgressBadge);

            // 2. LU?I 10 TH? C?P Ð? AI (2 HÀNG x 5 C?T)
            pnlCardsGrid = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlCardsGrid);

            for (int i = 0; i < BotTiers.Length; i++)
            {
                int tierIndex = i;
                var card = new Panel
                {
                    Tag = "card",
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(card, 18);
                card.Paint += (s, e) => PaintTierCard(card, tierIndex, e.Graphics);
                card.Click += (s, e) =>
                {
                    _selectedLevelIndex = tierIndex;
                    RefreshSelectedTierDetails();
                };

                _tierCards[i] = card;
                pnlCardsGrid.Controls.Add(card);
            }

            // 3. THANH ÐI?U KHI?N DU?I CÙNG
            pnlBottomBar = new Panel
            {
                Height = 84,
                Tag = "card"
            };
            SetRoundedRegion(pnlBottomBar, 18);
            pnlBottomBar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var borderPen = new Pen(Color.FromArgb(80, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, pnlBottomBar.Width - 1, pnlBottomBar.Height - 1);
            };
            this.Controls.Add(pnlBottomBar);

            lblSelectedEnemy = new Label
            {
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Height = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlBottomBar.Controls.Add(lblSelectedEnemy);

            lblSelectedStyle = new Label
            {
                Font = new Font("Segoe UI", 9f),
                Height = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlBottomBar.Controls.Add(lblSelectedStyle);

            lblSideTitle = new Label
            {
                Text = "CH?N PHE C?M QUÂN",
                Font = new Font("Segoe UI", 8.2f, FontStyle.Bold),
                Height = 20,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlBottomBar.Controls.Add(lblSideTitle);

            _sideButtons.Clear();
            for (int i = 0; i < SideDisplayLabels.Length; i++)
            {
                string internalVal = SideInternalValues[i];
                var btnSide = new Button
                {
                    Text = SideDisplayLabels[i],
                    Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                    Height = 38,
                    Padding = new Padding(0),
                    Margin = new Padding(0),
                    TextAlign = ContentAlignment.MiddleCenter,
                    FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(btnSide, 10);
                btnSide.Click += (s, e) =>
                {
                    _selectedSide = internalVal;
                    RefreshSideButtonStyles();
                };
                _sideButtons.Add(btnSide);
                pnlBottomBar.Controls.Add(btnSide);
            }

            chkOptimalHint = new CheckBox
            {
                Text = "G?i ý AI T?i Uu",
                Checked = true,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(215, 28),
                UseCompatibleTextRendering = true,
                Tag = "primary",
                Cursor = Cursors.Hand
            };
            pnlBottomBar.Controls.Add(chkOptimalHint);

            chkBlunderWarn = new CheckBox
            {
                Text = "C?nh Báo Nu?c Ði ?u",
                Checked = true,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(235, 28),
                UseCompatibleTextRendering = true,
                Tag = "primary",
                Cursor = Cursors.Hand
            };
            pnlBottomBar.Controls.Add(chkBlunderWarn);

            btnStartPractice = new Button
            {
                Text = "?  B?T Ð?U",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Size = new Size(184, 48),
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btnStartPractice.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnStartPractice, 14);
            btnStartPractice.Click += BtnStartPractice_Click;
            pnlBottomBar.Controls.Add(btnStartPractice);

            RefreshSideButtonStyles();
            this.ResumeLayout(false);
        }

        private void PaintTierCard(Panel card, int index, Graphics g)
        {
            var tier = BotTiers[index];
            bool isSelected = index == _selectedLevelIndex;
            _userProgress.TryGetValue(tier.Level, out var prog);

            int wins = prog?.Wins ?? 0;
            int totalMatches = prog?.TotalMatches ?? 0;
            int starsEarned = Math.Clamp(prog?.BestStars ?? 0, 0, 3);
            bool hasPassed = wins > 0;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            if (isSelected)
            {
                using var selBg = new SolidBrush(Color.FromArgb(34, ThemeManager.Primary));
                g.FillRectangle(selBg, 0, 0, card.Width, card.Height);

                using var innerGlow = new Pen(Color.FromArgb(90, ThemeManager.Primary), 5f);
                g.DrawRectangle(innerGlow, 3, 3, card.Width - 7, card.Height - 7);

                using var selPen = new Pen(ThemeManager.Primary, 3f);
                g.DrawRectangle(selPen, 1, 1, card.Width - 3, card.Height - 3);
            }
            else
            {
                using var borderPen = new Pen(Color.FromArgb(55, ThemeManager.Primary), 1.2f);
                g.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
            }

            int padX = 16;
            int contentW = card.Width - padX * 2;

            // 1. Dòng trên cùng: C?P XX • Ð? KHÓ + Tr?ng thái
            using var headerFont = new Font("Consolas", 9f, FontStyle.Bold);
            using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);
            using var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            using var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
            using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            string levelHeader = $"C?P {tier.Level:D2} • {tier.DifficultyLabel.ToUpper()}";
            g.DrawString(levelHeader, headerFont, mutedBrush,
                new RectangleF(padX, 12, contentW * 0.64f, 24), sfLeft);

            string badgeText = isSelected
                ? "? Ðang ch?n"
                : (hasPassed ? "? Ðã vu?t" : "S?n sàng");
            Color badgeColor = isSelected
                ? ThemeManager.Primary
                : (hasPassed
                    ? Color.FromArgb(46, 125, 68)
                    : (tier.IsExtreme ? Color.FromArgb(188, 48, 48) : tier.AccentColor));

            using var badgeFont = new Font("Segoe UI", 8.6f, FontStyle.Bold);
            using var badgeBrush = new SolidBrush(badgeColor);
            g.DrawString(badgeText, badgeFont, badgeBrush,
                new RectangleF(padX + contentW * 0.56f, 11, contentW * 0.44f, 24), sfRight);

            // 2. Hàng sao dánh giá th?c t? (3 sao)
            string starsStr = new string('?', starsEarned) + new string('?', 3 - starsEarned);
            using var starFont = new Font("Segoe UI Symbol", 11.5f, FontStyle.Bold);
            using var starBrush = new SolidBrush(starsEarned > 0 ? Color.FromArgb(204, 152, 24) : Color.FromArgb(180, 170, 154));
            g.DrawString(starsStr, starFont, starBrush, new RectangleF(padX, 36, contentW, 24), sfLeft);

            // 3. Huy hi?u quân c? AI ? vùng gi?a th?
            int footerH = 36;
            int textBlockH = 78;
            int middleTop = 64;
            int middleBottom = card.Height - footerH - textBlockH - 8;
            int middleH = Math.Max(52, middleBottom - middleTop);

            int emblemSize = Math.Clamp((int)(middleH * 0.72), 48, 84);
            int emblemX = (card.Width - emblemSize) / 2;
            int emblemY = middleTop + (middleH - emblemSize) / 2;

            Color emblemColor = isSelected ? ThemeManager.Primary : tier.AccentColor;
            using var emblemFill = new SolidBrush(Color.FromArgb(isSelected ? 42 : 20, emblemColor));
            using var emblemPen = new Pen(Color.FromArgb(isSelected ? 210 : 90, emblemColor), isSelected ? 2.5f : 1.4f);
            g.FillEllipse(emblemFill, emblemX, emblemY, emblemSize, emblemSize);
            g.DrawEllipse(emblemPen, emblemX, emblemY, emblemSize, emblemSize);

            float symbolSize = Math.Clamp(emblemSize * 0.46f, 22f, 38f);
            using var symbolFont = new Font("Segoe UI Symbol", symbolSize, FontStyle.Bold);
            using var symbolBrush = new SolidBrush(emblemColor);
            g.DrawString(tier.PieceSymbol, symbolFont, symbolBrush,
                new RectangleF(emblemX, emblemY + 1, emblemSize, emblemSize), sfCenter);

            // 4. Tên c?p d? AI & Mô t? ng?n
            int titleY = card.Height - footerH - textBlockH;
            using var titleFont = new Font("Segoe UI", 12f, FontStyle.Bold);
            Color titleColor = isSelected
                ? ThemeManager.Primary
                : (tier.IsExtreme ? Color.FromArgb(188, 48, 48) : Color.FromArgb(44, 36, 26));
            using var titleBrush = new SolidBrush(titleColor);
            g.DrawString(tier.Title, titleFont, titleBrush,
                new RectangleF(padX, titleY, contentW, 28), sfLeft);

            using var descFont = new Font("Segoe UI", 8.8f);
            using var descFormat = new StringFormat
            {
                Alignment = StringAlignment.Near,
                LineAlignment = StringAlignment.Near,
                Trimming = StringTrimming.Word
            };
            g.DrawString(tier.Description, descFont, mutedBrush,
                new RectangleF(padX, titleY + 30, contentW, 44), descFormat);

            // 5. Chân th?: Th?ng kê th?c t?
            int footerY = card.Height - footerH;
            using var linePen = new Pen(Color.FromArgb(45, ThemeManager.Primary), 1f);
            g.DrawLine(linePen, padX, footerY, card.Width - padX, footerY);

            string footerText;
            if (totalMatches == 0)
            {
                footerText = $"Chua thi d?u • {starsEarned}/3 Sao";
            }
            else
            {
                int winRate = (int)Math.Round(wins * 100.0 / totalMatches);
                footerText = $"T? l? th?ng: {winRate}% ({wins}/{totalMatches}) • {starsEarned}/3 Sao";
            }

            using var footerFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var footerBrush = new SolidBrush(
                isSelected ? ThemeManager.Primary : (hasPassed ? Color.FromArgb(46, 125, 68) : ThemeManager.TextMuted));
            g.DrawString(footerText, footerFont, footerBrush,
                new RectangleF(padX, footerY + 2, contentW, footerH - 4), sfCenter);
        }

        private void RefreshSelectedTierDetails()
        {
            if (_selectedLevelIndex < 0 || _selectedLevelIndex >= BotTiers.Length)
            {
                lblSelectedEnemy.Text = "CHUA CH?N C?P Ð? AI — Nh?n vào m?t ô bên trên d? ch?n";
                lblSelectedStyle.Text = "Ch?n m?t trong 10 c?p d? AI d? xem phong cách thi d?u chi ti?t";
            }
            else
            {
                var tier = BotTiers[_selectedLevelIndex];
                lblSelectedEnemy.Text = $"Ð?I TH?: C?P {tier.Level:D2} - {tier.Title.ToUpper()} ({tier.DifficultyLabel})";
                lblSelectedStyle.Text = $"Phong cách: {tier.PlayStyle}";
            }

            for (int i = 0; i < _tierCards.Length; i++)
            {
                _tierCards[i]?.Invalidate();
            }
        }

        private void RefreshSideButtonStyles()
        {
            Color activeBg = ThemeManager.Primary;
            Color activeFg = Color.White;
            Color inactiveBg = Color.FromArgb(252, 250, 246);
            Color inactiveFg = Color.FromArgb(52, 44, 34);
            Color inactiveBorder = Color.FromArgb(205, 193, 168);

            for (int i = 0; i < _sideButtons.Count; i++)
            {
                bool isSelected = SideInternalValues[i] == _selectedSide;
                var btn = _sideButtons[i];

                if (isSelected)
                {
                    btn.BackColor = activeBg;
                    btn.ForeColor = activeFg;
                    btn.FlatAppearance.BorderColor = activeBg;
                    btn.FlatAppearance.BorderSize = 2;
                    btn.FlatAppearance.MouseOverBackColor = activeBg;
                    btn.FlatAppearance.MouseDownBackColor = activeBg;
                }
                else
                {
                    btn.BackColor = inactiveBg;
                    btn.ForeColor = inactiveFg;
                    btn.FlatAppearance.BorderColor = inactiveBorder;
                    btn.FlatAppearance.BorderSize = 1;
                    btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(242, 236, 222);
                    btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(234, 226, 208);
                }
            }
        }

        private void BtnStartPractice_Click(object? sender, EventArgs e)
        {
            if (_selectedLevelIndex < 0 || _selectedLevelIndex >= BotTiers.Length)
            {
                ChessMessageBox.Show(
                    this,
                    "Vui lòng ?n chu?t ch?n m?t ô c?p d? AI ? phía trên tru?c khi b?t d?u Ð?u Luy?n!",
                    "Chua ch?n c?p d? AI",
                    ChessMsgType.Warning
                );
                return;
            }

            var tier = BotTiers[_selectedLevelIndex];
            PieceColor playerColor = PlayerColorHelper.ResolvePlayerColor(_selectedSide);

            BotDifficulty diff = tier.Level switch
            {
                <= 3 => BotDifficulty.Easy,
                <= 6 => BotDifficulty.Medium,
                _ => BotDifficulty.Hard
            };

            var config = new MatchConfig
            {
                Mode = GameMode.PracticeVsBot,
                HumanColor = playerColor,
                Difficulty = diff,
                BotLevel = tier.Level,
                InitialMinutes = 0,
                IncrementSeconds = 0,
                EnableAiHint = chkOptimalHint.Checked,
                EnableBlunderWarning = chkBlunderWarn.Checked
            };

            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView(config));
            }
        }

        private void LayoutPracticeUI()
        {
            if (pnlTopBar == null || pnlCardsGrid == null || pnlBottomBar == null) return;
            if (this.ClientSize.Width < 500 || this.ClientSize.Height < 450) return;

            this.SuspendLayout();

            int marginX = 20;
            int shellW = Math.Max(960, this.ClientSize.Width - marginX * 2);
            int shellX = (this.ClientSize.Width - shellW) / 2;

            // 1. Top Bar
            pnlTopBar.Location = new Point(shellX, 10);
            pnlTopBar.Width = shellW;

            lblSubHeader.Location = new Point((shellW - lblSubHeader.Width) / 2, 2);
            lblMainTitle.Location = new Point((shellW - lblMainTitle.Width) / 2, 23);
            pnlProgressBadge.Location = new Point(shellW - pnlProgressBadge.Width, 6);

            // 2. Bottom Bar
            int bottomY = Math.Max(520, this.ClientSize.Height - pnlBottomBar.Height - 14);
            pnlBottomBar.Bounds = new Rectangle(shellX, bottomY, shellW, 84);

            int pad = 16;
            btnStartPractice.Location = new Point(shellW - pad - btnStartPractice.Width, (pnlBottomBar.Height - btnStartPractice.Height) / 2);

            int checkBoxW = 228;
            int checksX = btnStartPractice.Left - checkBoxW - 14;
            chkOptimalHint.Bounds = new Rectangle(checksX, 12, checkBoxW, 28);
            chkBlunderWarn.Bounds = new Rectangle(checksX, 44, checkBoxW, 28);

            int sideBtnGap = 8;
            using var sideFont = new Font("Segoe UI", 9.2f, FontStyle.Bold);
            int wWhite = Math.Max(104, TextRenderer.MeasureText(SideDisplayLabels[0], sideFont).Width + 30);
            int wRandom = Math.Max(158, TextRenderer.MeasureText(SideDisplayLabels[1], sideFont).Width + 32);
            int wBlack = Math.Max(100, TextRenderer.MeasureText(SideDisplayLabels[2], sideFont).Width + 30);

            int sideGroupW = wWhite + wRandom + wBlack + sideBtnGap * 2;
            int sideGroupX = checksX - sideGroupW - 18;

            lblSideTitle.Bounds = new Rectangle(sideGroupX, 8, sideGroupW, 20);
            if (_sideButtons.Count == 3)
            {
                _sideButtons[0].Bounds = new Rectangle(sideGroupX, 32, wWhite, 38);
                _sideButtons[1].Bounds = new Rectangle(sideGroupX + wWhite + sideBtnGap, 32, wRandom, 38);
                _sideButtons[2].Bounds = new Rectangle(sideGroupX + wWhite + wRandom + sideBtnGap * 2, 32, wBlack, 38);
            }

            int leftTextW = Math.Max(240, sideGroupX - pad - 14);
            lblSelectedEnemy.Bounds = new Rectangle(pad, 13, leftTextW, 28);
            lblSelectedStyle.Bounds = new Rectangle(pad, 44, leftTextW, 24);

            // 3. Lu?i 10 th? c?p d? (2 hàng x 5 c?t)
            int gridTop = pnlTopBar.Bottom + 10;
            int gridH = Math.Max(420, pnlBottomBar.Top - gridTop - 12);
            pnlCardsGrid.Bounds = new Rectangle(shellX, gridTop, shellW, gridH);

            int colGap = 14;
            int rowGap = 14;
            int cardW = (shellW - colGap * 4) / 5;
            int cardH = (gridH - rowGap) / 2;

            for (int i = 0; i < _tierCards.Length; i++)
            {
                int row = i / 5;
                int col = i % 5;
                _tierCards[i].Bounds = new Rectangle(col * (cardW + colGap), row * (cardH + rowGap), cardW, cardH);
                _tierCards[i].Invalidate();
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

        private void BotSelectionView_Load(object sender, EventArgs e)
        {
        }
    }
}