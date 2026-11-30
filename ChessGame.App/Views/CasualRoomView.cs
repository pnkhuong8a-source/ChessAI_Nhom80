using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;
using ChessGame.Core.Enums;

namespace ChessGame.App.Views
{
    public sealed class MatchOpponentProfile
    {
        public string DisplayName { get; init; } = "Minh Quân";
        public string Handle { get; init; } = "@minhquan_hn";
        public int Elo { get; init; } = 1150;
        public string AvatarSymbol { get; init; } = "♞";
        public Color AvatarAccent { get; init; } = Color.FromArgb(46, 118, 138);
    }

    public partial class CasualRoomView : UserControl
    {
        public sealed class RoomSyncRecord
        {
            public string RoomCode { get; set; } = string.Empty;
            public string HostSide { get; set; } = "Ngẫu nhiên";
            public string TimeControl { get; set; } = "10+0";
            public string HostName { get; set; } = string.Empty;
            public string HostHandle { get; set; } = string.Empty;
            public int HostElo { get; set; } = 1000;
            public string? GuestName { get; set; }
            public string? GuestHandle { get; set; }
            public int GuestElo { get; set; } = 1000;
            public bool IsStarted { get; set; } = false;
            public bool HostPlaysWhite { get; set; } = true;
            public long UpdatedTicks { get; set; } = DateTime.UtcNow.Ticks;
        }

        private static readonly object StorageLock = new();
        private static readonly string SharedDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChessGameApp"
        );
        private static readonly string ReputationFilePath = Path.Combine(SharedDataDir, "reputation_store.json");
        private static readonly string RoomsFilePath = Path.Combine(SharedDataDir, "active_rooms.json");

        private static readonly MatchOpponentProfile[] QuickMatchOpponents =
        {
            new() { DisplayName = "Minh Quân", Handle = "@minhquan_hn", Elo = 1140, AvatarSymbol = "♞", AvatarAccent = Color.FromArgb(42, 115, 138) },
            new() { DisplayName = "Thảo Vy", Handle = "@thaovy_chess", Elo = 1085, AvatarSymbol = "♝", AvatarAccent = Color.FromArgb(168, 92, 64) },
            new() { DisplayName = "Hoàng Nam", Handle = "@namhoang99", Elo = 1215, AvatarSymbol = "♜", AvatarAccent = Color.FromArgb(62, 108, 84) },
            new() { DisplayName = "Khánh Linh", Handle = "@klinh_2k4", Elo = 1120, AvatarSymbol = "♛", AvatarAccent = Color.FromArgb(126, 78, 134) },
            new() { DisplayName = "Đức Anh", Handle = "@ducanh_bk", Elo = 1245, AvatarSymbol = "♚", AvatarAccent = Color.FromArgb(148, 104, 44) },
            new() { DisplayName = "Tuấn Kiệt", Handle = "@kiet_tuan", Elo = 1175, AvatarSymbol = "♟", AvatarAccent = Color.FromArgb(72, 96, 136) },
            new() { DisplayName = "Gia Huy", Handle = "@giahuy_04", Elo = 1160, AvatarSymbol = "♞", AvatarAccent = Color.FromArgb(54, 122, 106) }
        };

        private Panel pnlTopBar = null!;
        private Button btnBack = null!;
        private Label lblHeaderTitle = null!;
        private Label lblHeaderStats = null!;

        private Panel pnlColumns = null!;
        private Panel pnlColQuick = null!;
        private Panel pnlColCreate = null!;
        private Panel pnlColJoin = null!;
        private Panel pnlTipBar = null!;

        // Cột 1: Ghép ngẫu nhiên
        private Panel pnlKnightBox = null!;
        private Button btnQuickMatch = null!;
        private System.Windows.Forms.Timer? _matchmakingTimer;
        private bool _isSearchingMatch;
        private bool _matchFoundTransition;
        private int _searchElapsedSeconds;
        private int _totalSearchLimit;
        private MatchOpponentProfile? _matchedOpponent;

        // Cột 2: Tạo phòng mới
        private Panel pnlRoomCodeBox = null!;
        private Label lblRoomCodeValue = null!;
        private Button btnCopyCode = null!;
        private readonly List<Button> _sideButtons = new();
        private readonly List<Button> _timeButtons = new();
        private Label lblCreateSummary = null!;
        private Button btnCreateRoom = null!;

        // Cột 3: Vào phòng bạn bè
        private Panel pnlDigitsRow = null!;
        private readonly Label[] _digitBoxes = new Label[6];
        private Button btnPasteCode = null!;
        private Panel pnlKeypad = null!;
        private Label lblJoinStatus = null!;
        private Button btnJoinRoom = null!;
        private System.Windows.Forms.Timer? _joinCheckTimer;
        private bool _isCheckingRoom;
        private bool _joinError;

        private static readonly string[] SideLabels = { "♔ Trắng", "⇄ Ngẫu nhiên", "♚ Đen" };
        private static readonly string[] SideValues = { "Trắng", "Ngẫu nhiên", "Đen" };
        private static readonly string[] TimeValues = { "3+2", "5+0", "10+0", "Tự do" };

        private string _generatedRoomCode = string.Empty;
        private string _selectedSide = "Ngẫu nhiên";
        private string _selectedTime = "10+0";
        private string _enteredCode = string.Empty;

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;
        private System.Windows.Forms.Timer? _copyFeedbackTimer;

        public CasualRoomView()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            _bgImage = LoginView.LoadBackgroundImage();
            _generatedRoomCode = GenerateUniqueRoomCode();

            BuildCasualUI();

            this.Disposed += (s, e) =>
            {
                _copyFeedbackTimer?.Stop();
                _copyFeedbackTimer?.Dispose();
                _matchmakingTimer?.Stop();
                _matchmakingTimer?.Dispose();
                _joinCheckTimer?.Stop();
                _joinCheckTimer?.Dispose();
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutCasualUI();
                    this.Invalidate();
                }
            };
        }

        // ==================== QUẢN LÝ ĐIỂM UY TÍN LƯU VĨNH VIỄN THEO TÀI KHOẢN ====================
        private static string GetCurrentAccountKey()
        {
            var acc = LoginView.CurrentAccount;
            if (acc != null && !string.IsNullOrWhiteSpace(acc.Username))
            {
                return acc.Username.Trim().ToLowerInvariant();
            }
            return "__guest__";
        }

        private static Dictionary<string, int> LoadReputationMap()
        {
            try
            {
                if (!File.Exists(ReputationFilePath))
                    return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                string json = File.ReadAllText(ReputationFilePath);
                var data = JsonSerializer.Deserialize<Dictionary<string, int>>(json);
                return data != null
                    ? new Dictionary<string, int>(data, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static void SaveReputationMap(Dictionary<string, int> map)
        {
            try
            {
                Directory.CreateDirectory(SharedDataDir);
                string json = JsonSerializer.Serialize(map, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ReputationFilePath, json);
            }
            catch
            {
            }
        }

        public static int GetEffectiveReputation()
        {
            lock (StorageLock)
            {
                string key = GetCurrentAccountKey();
                var map = LoadReputationMap();
                int storedRep;

                if (map.TryGetValue(key, out int saved))
                {
                    storedRep = Math.Clamp(saved, 0, 100);
                }
                else
                {
                    storedRep = Math.Clamp(LoginView.CurrentAccount?.Reputation ?? 100, 0, 100);
                    map[key] = storedRep;
                    SaveReputationMap(map);
                }

                // Đồng bộ lại vào đối tượng tài khoản đang đăng nhập
                var account = LoginView.CurrentAccount;
                if (account != null)
                {
                    var prop = account.GetType().GetProperty("Reputation");
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(account, storedRep);
                    }
                }

                return storedRep;
            }
        }

        public static void DeductReputation(int amount)
        {
            if (amount <= 0) return;

            lock (StorageLock)
            {
                string key = GetCurrentAccountKey();
                var map = LoadReputationMap();
                int current = map.TryGetValue(key, out int saved)
                    ? saved
                    : (LoginView.CurrentAccount?.Reputation ?? 100);

                int updated = Math.Clamp(current - amount, 0, 100);
                map[key] = updated;
                SaveReputationMap(map);

                var account = LoginView.CurrentAccount;
                if (account != null)
                {
                    var prop = account.GetType().GetProperty("Reputation");
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(account, updated);
                    }
                }
            }
        }
        public static void RestoreReputation(int amount)
        {
            if (amount <= 0) return;

            lock (StorageLock)
            {
                string key = GetCurrentAccountKey();
                var map = LoadReputationMap();
                int current = map.TryGetValue(key, out int saved)
                    ? saved
                    : (LoginView.CurrentAccount?.Reputation ?? 100);

                int updated = Math.Clamp(current + amount, 0, 100);
                map[key] = updated;
                SaveReputationMap(map);

                var account = LoginView.CurrentAccount;
                if (account != null)
                {
                    var prop = account.GetType().GetProperty("Reputation");
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(account, updated);
                    }
                }
            }
        }

        // ==================== ĐỒNG BỘ PHÒNG NGƯỜI CHƠI THẬT QUA FILE DÙNG CHUNG ====================
        internal static Dictionary<string, RoomSyncRecord> LoadAllRooms()
        {
            lock (StorageLock)
            {
                try
                {
                    if (!File.Exists(RoomsFilePath))
                        return new Dictionary<string, RoomSyncRecord>();

                    string json = File.ReadAllText(RoomsFilePath);
                    var rooms = JsonSerializer.Deserialize<Dictionary<string, RoomSyncRecord>>(json)
                                ?? new Dictionary<string, RoomSyncRecord>();

                    // Tự dọn các phòng quá cũ (trên 2 giờ)
                    long cutoff = DateTime.UtcNow.AddHours(-2).Ticks;
                    var expiredKeys = new List<string>();
                    foreach (var kv in rooms)
                    {
                        if (kv.Value.UpdatedTicks < cutoff)
                            expiredKeys.Add(kv.Key);
                    }
                    if (expiredKeys.Count > 0)
                    {
                        foreach (var k in expiredKeys) rooms.Remove(k);
                        SaveAllRoomsInternal(rooms);
                    }

                    return rooms;
                }
                catch
                {
                    return new Dictionary<string, RoomSyncRecord>();
                }
            }
        }

        private static void SaveAllRoomsInternal(Dictionary<string, RoomSyncRecord> rooms)
        {
            try
            {
                Directory.CreateDirectory(SharedDataDir);
                string json = JsonSerializer.Serialize(rooms, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(RoomsFilePath, json);
            }
            catch
            {
            }
        }

        internal static void UpsertRoom(RoomSyncRecord record)
        {
            lock (StorageLock)
            {
                var rooms = LoadAllRooms();
                record.UpdatedTicks = DateTime.UtcNow.Ticks;
                rooms[record.RoomCode] = record;
                SaveAllRoomsInternal(rooms);
            }
        }

        internal static RoomSyncRecord? GetRoom(string roomCode)
        {
            lock (StorageLock)
            {
                var rooms = LoadAllRooms();
                return rooms.TryGetValue(roomCode, out var rec) ? rec : null;
            }
        }

        internal static void RemoveRoom(string roomCode)
        {
            lock (StorageLock)
            {
                var rooms = LoadAllRooms();
                if (rooms.Remove(roomCode))
                {
                    SaveAllRoomsInternal(rooms);
                }
            }
        }

        internal static MatchOpponentProfile PickQuickMatchOpponent()
        {
            int myElo = LoginView.CurrentAccount?.Elo ?? 1100;
            var template = QuickMatchOpponents[Random.Shared.Next(QuickMatchOpponents.Length)];
            int adjustedElo = Math.Clamp(myElo + Random.Shared.Next(-65, 75), 850, 1850);
            return new MatchOpponentProfile
            {
                DisplayName = template.DisplayName,
                Handle = template.Handle,
                Elo = adjustedElo,
                AvatarSymbol = template.AvatarSymbol,
                AvatarAccent = template.AvatarAccent
            };
        }

        internal static PieceColor ResolvePlayerColor(string sideChoice)
        {
            if (string.Equals(sideChoice, "Trắng", StringComparison.OrdinalIgnoreCase))
                return PieceColor.White;
            if (string.Equals(sideChoice, "Đen", StringComparison.OrdinalIgnoreCase))
                return PieceColor.Black;

            return Random.Shared.Next(2) == 0 ? PieceColor.White : PieceColor.Black;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            lblHeaderStats.Text = $"✦ Uy tín: {GetEffectiveReputation()}/100   •   ● Trong Sảnh: 1,842 Kỳ Thủ";
            LayoutCasualUI();
            RefreshAllOptionGroups();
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
            LoginView.DrawCoverBackground(g, new Rectangle(Point.Empty, _cachedBgSize), _bgImage);
            using var veilBrush = new SolidBrush(Color.FromArgb(165, 248, 244, 236));
            g.FillRectangle(veilBrush, new Rectangle(Point.Empty, _cachedBgSize));
        }

        private static string GenerateUniqueRoomCode()
        {
            var existing = LoadAllRooms();
            string code;
            do
            {
                code = Random.Shared.Next(100000, 999999).ToString();
            } while (existing.ContainsKey(code));
            return code;
        }

        internal static string FormatSixDigits(string raw)
        {
            if (raw.Length != 6) return raw;
            return $"{raw[..3]} {raw[3..]}";
        }

        internal static string FormatSeconds(int totalSeconds)
        {
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            return $"{mins:D2}:{secs:D2}";
        }

        private void BuildCasualUI()
        {
            this.SuspendLayout();

            // 1. THANH TIÊU ĐỀ PHÍA TRÊN
            pnlTopBar = new Panel
            {
                Height = 48,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnBack = new Button
            {
                Text = "← QUAY LẠI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(0, 5),
                Size = new Size(148, 38),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnBack, 12);
            btnBack.Click += (s, e) =>
            {
                StopQuickMatchSearch();
                if (this.FindForm() is Form1 mainForm)
                    mainForm.NavigateTo(new LobbyView());
            };
            pnlTopBar.Controls.Add(btnBack);

            lblHeaderTitle = new Label
            {
                Text = "⚔  ĐẤU THƯỜNG",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Size = new Size(360, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblHeaderTitle);

            int reputation = GetEffectiveReputation();
            lblHeaderStats = new Label
            {
                Text = $"✦ Uy tín: {reputation}/100   •   ● Trong Sảnh: 1,842 Kỳ Thủ",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(500, 38),
                TextAlign = ContentAlignment.MiddleRight,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTopBar.Controls.Add(lblHeaderStats);

            // 2. KHUNG CHỨA 3 CỘT CHẾ ĐỘ
            pnlColumns = new Panel
            {
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlColumns);

            pnlColQuick = CreateColumnCard();
            pnlColCreate = CreateColumnCard();
            pnlColJoin = CreateColumnCard();

            pnlColumns.Controls.Add(pnlColQuick);
            pnlColumns.Controls.Add(pnlColCreate);
            pnlColumns.Controls.Add(pnlColJoin);

            BuildColumn1QuickMatch();
            BuildColumn2CreateRoom();
            BuildColumn3JoinRoom();

            // 3. THANH MẸO HỆ THỐNG DƯỚI ĐÁY
            pnlTipBar = new Panel
            {
                Height = 56,
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlTipBar, 14);
            pnlTipBar.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlTipBar.Width - 1, pnlTipBar.Height - 1);
            };
            this.Controls.Add(pnlTipBar);

            var lblTipTitle = new Label
            {
                Text = "❖  MẸO HỆ THỐNG:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(20, 7),
                Size = new Size(300, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTipBar.Controls.Add(lblTipTitle);

            var lblTipBody = new Label
            {
                Text = "Thoát trận giữa chừng hoặc AFK liên tục sẽ bị trừ điểm Uy tín và tạm khóa ghép trận từ 15 - 60 phút.",
                Font = new Font("Segoe UI", 9f),
                Location = new Point(20, 27),
                Size = new Size(1200, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTipBar.Controls.Add(lblTipBody);

            this.ResumeLayout(false);
        }

        internal static Panel CreateColumnCard()
        {
            bool isHovered = false;
            var card = new Panel
            {
                Tag = "card"
            };
            SetRoundedRegion(card, 20);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (isHovered)
                {
                    using var activePen = new Pen(ThemeManager.Primary, 2.5f);
                    e.Graphics.DrawRectangle(activePen, 1, 1, card.Width - 3, card.Height - 3);
                }
                else
                {
                    using var borderPen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.5f);
                    e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            void BindHover(Control ctrl)
            {
                ctrl.MouseEnter += (s, e) =>
                {
                    if (!isHovered)
                    {
                        isHovered = true;
                        card.Invalidate();
                    }
                };
                ctrl.MouseLeave += (s, e) =>
                {
                    if (!card.IsHandleCreated) return;
                    Point pt = card.PointToClient(Cursor.Position);
                    if (!card.ClientRectangle.Contains(pt) && isHovered)
                    {
                        isHovered = false;
                        card.Invalidate();
                    }
                };
                ctrl.ControlAdded += (s, e) =>
                {
                    if (e.Control != null) BindHover(e.Control);
                };
            }

            BindHover(card);
            return card;
        }

        // ==================== CỘT 1: GHÉP NGẪU NHIÊN (1 GIAI ĐOẠN DUY NHẤT) ====================
        private void BuildColumn1QuickMatch()
        {
            var lblTitle = new Label
            {
                Text = "GHÉP NGẪU NHIÊN",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(24, 22),
                Size = new Size(340, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlColQuick.Controls.Add(lblTitle);

            pnlKnightBox = new Panel
            {
                Location = new Point(24, 70),
                Size = new Size(360, 360),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlKnightBox, 16);
            pnlKnightBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                int pulseExpand = _isSearchingMatch ? ((_searchElapsedSeconds % 2 == 0) ? 0 : 12) : 0;
                int outerSize = Math.Min(150, Math.Min(pnlKnightBox.Width, pnlKnightBox.Height) - 86) + pulseExpand;
                int innerSize = Math.Max(82, outerSize - 26 - pulseExpand);

                int centerY = _isSearchingMatch ? (pnlKnightBox.Height / 2) - 34 : (pnlKnightBox.Height / 2);
                int centerX = pnlKnightBox.Width / 2;

                int ox = centerX - outerSize / 2;
                int oy = centerY - outerSize / 2;
                int ix = centerX - innerSize / 2;
                int iy = centerY - innerSize / 2;

                int outerAlpha = _isSearchingMatch ? 145 : 65;
                float outerWidth = _isSearchingMatch ? 2.4f : 1.5f;
                int innerFillAlpha = _matchFoundTransition ? 52 : (_isSearchingMatch ? 38 : 26);

                using var outerPen = new Pen(Color.FromArgb(outerAlpha, ThemeManager.Primary), outerWidth);
                using var innerBrush = new SolidBrush(Color.FromArgb(innerFillAlpha, ThemeManager.Primary));
                using var innerPen = new Pen(Color.FromArgb(125, ThemeManager.Primary), 2f);

                e.Graphics.DrawEllipse(outerPen, ox, oy, outerSize, outerSize);
                e.Graphics.FillEllipse(innerBrush, ix, iy, innerSize, innerSize);
                e.Graphics.DrawEllipse(innerPen, ix, iy, innerSize, innerSize);

                string symbol = (_matchFoundTransition && _matchedOpponent != null)
                    ? _matchedOpponent.AvatarSymbol
                    : "♞";
                float fontSize = Math.Clamp(innerSize * 0.44f, 36f, 52f);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(ThemeManager.Primary);
                using var font = new Font("Segoe UI Symbol", fontSize, FontStyle.Bold);
                e.Graphics.DrawString(symbol, font, brush, new RectangleF(centerX - 60, centerY - 58, 120, 120), sf);

                if (_isSearchingMatch)
                {
                    string statusLine;
                    string subLine;
                    if (_matchFoundTransition && _matchedOpponent != null)
                    {
                        statusLine = $"✔ Đã tìm thấy: {_matchedOpponent.DisplayName}";
                        subLine = $"{_matchedOpponent.Handle} • {_matchedOpponent.Elo} Elo";
                    }
                    else
                    {
                        statusLine = "Đang tìm đối thủ phù hợp...";
                        subLine = $"Thời gian chờ: {FormatSeconds(_searchElapsedSeconds)}";
                    }

                    using var statusFont = new Font("Segoe UI", 9.6f, FontStyle.Bold);
                    using var timerFont = new Font("Consolas", 13.5f, FontStyle.Bold);
                    using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);

                    float textStartY = oy + outerSize + 14;
                    e.Graphics.DrawString(statusLine, statusFont, _matchFoundTransition ? brush : mutedBrush,
                        new RectangleF(12, textStartY, pnlKnightBox.Width - 24, 24), sf);
                    e.Graphics.DrawString(subLine, timerFont, brush,
                        new RectangleF(12, textStartY + 26, pnlKnightBox.Width - 24, 28), sf);
                }
            };
            pnlColQuick.Controls.Add(pnlKnightBox);

            btnQuickMatch = new Button
            {
                Text = "⚡ TÌM TRẬN NGAY",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Height = 46,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            btnQuickMatch.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnQuickMatch, 14);
            btnQuickMatch.Click += (s, e) =>
            {
                if (_isSearchingMatch)
                    StopQuickMatchSearch();
                else
                    StartQuickMatchSearch();
            };
            pnlColQuick.Controls.Add(btnQuickMatch);
        }

        private void StartQuickMatchSearch()
        {
            if (_isSearchingMatch) return;

            _isSearchingMatch = true;
            _matchFoundTransition = false;
            _matchedOpponent = null;
            _searchElapsedSeconds = 0;
            _totalSearchLimit = Random.Shared.Next(4, 8);

            btnQuickMatch.Text = "✕ HỦY TÌM TRẬN";
            btnQuickMatch.Tag = "danger";
            btnQuickMatch.BackColor = Color.FromArgb(195, 55, 55);
            btnQuickMatch.ForeColor = Color.White;
            pnlKnightBox.Invalidate();

            _matchmakingTimer?.Stop();
            _matchmakingTimer ??= new System.Windows.Forms.Timer { Interval = 1000 };
            _matchmakingTimer.Tick -= OnMatchmakingTimerTick;
            _matchmakingTimer.Tick += OnMatchmakingTimerTick;
            _matchmakingTimer.Start();
        }

        private void OnMatchmakingTimerTick(object? sender, EventArgs e)
        {
            if (!_isSearchingMatch)
            {
                _matchmakingTimer?.Stop();
                return;
            }

            if (_matchFoundTransition)
            {
                _matchmakingTimer?.Stop();
                var opponent = _matchedOpponent ?? PickQuickMatchOpponent();
                _isSearchingMatch = false;
                _matchFoundTransition = false;

                PieceColor assignedColor = ResolvePlayerColor("Ngẫu nhiên");
                EnterGameBoard(opponent, assignedColor, "10+0", "ĐẤU THƯỜNG • GHÉP NHANH");
                return;
            }

            _searchElapsedSeconds++;
            pnlKnightBox.Invalidate();

            if (_searchElapsedSeconds >= _totalSearchLimit)
            {
                _matchedOpponent = PickQuickMatchOpponent();
                _matchFoundTransition = true;
                btnQuickMatch.Enabled = false;
                btnQuickMatch.Text = "✔ ĐANG VÀO PHÒNG ĐẤU...";
                btnQuickMatch.Tag = null;
                btnQuickMatch.BackColor = ThemeManager.Primary;
                btnQuickMatch.ForeColor = Color.White;
                pnlKnightBox.Invalidate();
            }
        }

        private void StopQuickMatchSearch()
        {
            _matchmakingTimer?.Stop();
            _isSearchingMatch = false;
            _matchFoundTransition = false;
            _matchedOpponent = null;
            _searchElapsedSeconds = 0;

            if (btnQuickMatch != null && !btnQuickMatch.IsDisposed)
            {
                btnQuickMatch.Enabled = true;
                btnQuickMatch.Text = "⚡ TÌM TRẬN NGAY";
                btnQuickMatch.Tag = null;
                btnQuickMatch.BackColor = ThemeManager.Primary;
                btnQuickMatch.ForeColor = Color.White;
            }
            pnlKnightBox?.Invalidate();
        }

        // ==================== CỘT 2: TẠO PHÒNG MỚI ====================
        private void BuildColumn2CreateRoom()
        {
            var lblTitle = new Label
            {
                Text = "TẠO PHÒNG MỚI",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(24, 22),
                Size = new Size(340, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlColCreate.Controls.Add(lblTitle);

            pnlRoomCodeBox = new Panel
            {
                Location = new Point(24, 70),
                Size = new Size(360, 120),
                Tag = "sidebar"
            };
            SetRoundedRegion(pnlRoomCodeBox, 16);
            pnlRoomCodeBox.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlRoomCodeBox.Width - 1, pnlRoomCodeBox.Height - 1);
            };
            pnlColCreate.Controls.Add(pnlRoomCodeBox);

            lblRoomCodeValue = new Label
            {
                Text = FormatSixDigits(_generatedRoomCode),
                Font = new Font("Consolas", 23f, FontStyle.Bold),
                Location = new Point(12, 18),
                Size = new Size(336, 46),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlRoomCodeBox.Controls.Add(lblRoomCodeValue);

            btnCopyCode = new Button
            {
                Text = "⧉ Sao chép mã",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Size = new Size(172, 34),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnCopyCode, 10);
            btnCopyCode.Click += (s, e) => CopyRoomCodeToClipboard();
            pnlRoomCodeBox.Controls.Add(btnCopyCode);

            var lblSideCaption = new Label
            {
                Text = "LỰA CHỌN PHE",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(24, 214),
                Size = new Size(340, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColCreate.Controls.Add(lblSideCaption);

            _sideButtons.Clear();
            for (int i = 0; i < SideLabels.Length; i++)
            {
                string val = SideValues[i];
                var btn = CreateOptionButton(SideLabels[i], fontSize: 8.8f);
                btn.Click += (s, e) =>
                {
                    _selectedSide = val;
                    RefreshAllOptionGroups();
                    UpdateCreateSummary();
                };
                _sideButtons.Add(btn);
                pnlColCreate.Controls.Add(btn);
            }

            var lblTimeCaption = new Label
            {
                Text = "THỜI GIAN VÁN ĐẤU",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(24, 310),
                Size = new Size(340, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColCreate.Controls.Add(lblTimeCaption);

            _timeButtons.Clear();
            for (int i = 0; i < TimeValues.Length; i++)
            {
                string val = TimeValues[i];
                var btn = CreateOptionButton(val, fontSize: 9f);
                btn.Click += (s, e) =>
                {
                    _selectedTime = val;
                    RefreshAllOptionGroups();
                    UpdateCreateSummary();
                };
                _timeButtons.Add(btn);
                pnlColCreate.Controls.Add(btn);
            }

            RefreshAllOptionGroups();

            lblCreateSummary = new Label
            {
                Text = $"Phòng {_generatedRoomCode} • {_selectedSide} • {_selectedTime} • Cờ Tiêu Chuẩn",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Size = new Size(360, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColCreate.Controls.Add(lblCreateSummary);

            btnCreateRoom = new Button
            {
                Text = "▶ TẠO PHÒNG CHỜ",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Height = 46,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            btnCreateRoom.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnCreateRoom, 14);
            btnCreateRoom.Click += (s, e) =>
            {
                StopQuickMatchSearch();
                var currentUser = LoginView.CurrentAccount;
                string hostName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                    ? currentUser.FullName
                    : (currentUser?.Username ?? "Chủ Phòng");
                string hostHandle = currentUser != null ? $"@{currentUser.Username}" : "@kythu_vn";
                int hostElo = currentUser?.Elo ?? 1000;

                var record = new RoomSyncRecord
                {
                    RoomCode = _generatedRoomCode,
                    HostSide = _selectedSide,
                    TimeControl = _selectedTime,
                    HostName = hostName,
                    HostHandle = hostHandle,
                    HostElo = hostElo,
                    GuestName = null,
                    GuestHandle = null,
                    GuestElo = 1000,
                    IsStarted = false,
                    HostPlaysWhite = (ResolvePlayerColor(_selectedSide) == PieceColor.White)
                };
                UpsertRoom(record);

                if (this.FindForm() is Form1 mainForm)
                {
                    mainForm.NavigateTo(new RoomWaitingView(record, isHost: true));
                }
            };
            pnlColCreate.Controls.Add(btnCreateRoom);
        }

        private static Button CreateOptionButton(string text, float fontSize)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
                Height = 42,
                Padding = new Padding(0),
                Margin = new Padding(0),
                TextAlign = ContentAlignment.MiddleCenter,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Tag = "option",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btn, 10);
            return btn;
        }

        private void RefreshAllOptionGroups()
        {
            ApplyOptionGroupStyle(_sideButtons, SideValues, _selectedSide);
            ApplyOptionGroupStyle(_timeButtons, TimeValues, _selectedTime);
        }

        private static void ApplyOptionGroupStyle(List<Button> buttons, string[] values, string activeValue)
        {
            Color activeBg = ThemeManager.Primary;
            Color activeFg = Color.White;
            Color inactiveBg = Color.FromArgb(252, 250, 246);
            Color inactiveFg = Color.FromArgb(52, 44, 34);
            Color inactiveBorder = Color.FromArgb(205, 193, 168);

            for (int i = 0; i < buttons.Count && i < values.Length; i++)
            {
                bool isSelected = values[i] == activeValue;
                var btn = buttons[i];
                btn.FlatStyle = FlatStyle.Flat;
                btn.UseVisualStyleBackColor = false;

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

        private void UpdateCreateSummary()
        {
            if (lblCreateSummary != null)
            {
                lblCreateSummary.Text = $"Phòng {_generatedRoomCode} • {_selectedSide} • {_selectedTime} • Cờ Tiêu Chuẩn";
            }
        }

        private void CopyRoomCodeToClipboard()
        {
            try
            {
                Clipboard.SetText(_generatedRoomCode);
                btnCopyCode.Text = "✔ Đã sao chép!";
                _copyFeedbackTimer?.Stop();
                _copyFeedbackTimer ??= new System.Windows.Forms.Timer { Interval = 1600 };
                _copyFeedbackTimer.Tick += (s, e) =>
                {
                    _copyFeedbackTimer?.Stop();
                    if (!btnCopyCode.IsDisposed)
                        btnCopyCode.Text = "⧉ Sao chép mã";
                };
                _copyFeedbackTimer.Start();
            }
            catch
            {
            }
        }

        // ==================== CỘT 3: VÀO PHÒNG BẠN BÈ ====================
        private void BuildColumn3JoinRoom()
        {
            var lblTitle = new Label
            {
                Text = "VÀO PHÒNG BẠN BÈ",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(24, 22),
                Size = new Size(340, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlColJoin.Controls.Add(lblTitle);

            pnlDigitsRow = new Panel
            {
                Location = new Point(24, 74),
                Size = new Size(360, 50),
                BackColor = Color.Transparent
            };
            pnlColJoin.Controls.Add(pnlDigitsRow);

            for (int i = 0; i < 6; i++)
            {
                int slotIndex = i;
                var lblSlot = new Label
                {
                    Text = "-",
                    Font = new Font("Consolas", 16f, FontStyle.Bold),
                    Size = new Size(48, 48),
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseCompatibleTextRendering = true,
                    Tag = "sidebar"
                };
                SetRoundedRegion(lblSlot, 12);
                lblSlot.Paint += (s, e) =>
                {
                    Color borderColor;
                    float penWidth;
                    if (_joinError)
                    {
                        borderColor = Color.FromArgb(195, 50, 50);
                        penWidth = 1.8f;
                    }
                    else
                    {
                        bool isCurrent = slotIndex == _enteredCode.Length;
                        bool isFilled = slotIndex < _enteredCode.Length;
                        borderColor = isCurrent
                            ? ThemeManager.Primary
                            : Color.FromArgb(isFilled ? 130 : 60, ThemeManager.Primary);
                        penWidth = isCurrent ? 2f : 1.2f;
                    }
                    using var pen = new Pen(borderColor, penWidth);
                    e.Graphics.DrawRectangle(pen, 1, 1, lblSlot.Width - 3, lblSlot.Height - 3);
                };
                _digitBoxes[i] = lblSlot;
                pnlDigitsRow.Controls.Add(lblSlot);
            }

            btnPasteCode = new Button
            {
                Text = "⧉ Dán mã từ bộ nhớ tạm",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Location = new Point(24, 136),
                Size = new Size(256, 34),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnPasteCode, 10);
            btnPasteCode.Click += (s, e) => PasteRoomCodeFromClipboard();
            pnlColJoin.Controls.Add(btnPasteCode);

            pnlKeypad = new Panel
            {
                Size = new Size(276, 214),
                BackColor = Color.Transparent
            };
            pnlColJoin.Controls.Add(pnlKeypad);

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", "Xóa" };
            int keyW = 84;
            int keyH = 46;
            int keyGapX = 12;
            int keyGapY = 10;

            for (int idx = 0; idx < keys.Length; idx++)
            {
                int row = idx / 3;
                int col = idx % 3;
                string keyLabel = keys[idx];

                var btnKey = new Button
                {
                    Text = keyLabel,
                    Font = new Font("Segoe UI", keyLabel == "Xóa" ? 9.5f : 12f, FontStyle.Bold),
                    Location = new Point(col * (keyW + keyGapX), row * (keyH + keyGapY)),
                    Size = new Size(keyW, keyH),
                    UseCompatibleTextRendering = true,
                    Tag = "nav",
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(btnKey, 12);
                btnKey.Click += (s, e) => HandleKeypadPress(keyLabel);
                pnlKeypad.Controls.Add(btnKey);
            }

            lblJoinStatus = new Label
            {
                Text = "Nhập đủ 6 chữ số để tham gia phòng",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Size = new Size(360, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlColJoin.Controls.Add(lblJoinStatus);

            btnJoinRoom = new Button
            {
                Text = "▶ THAM GIA PHÒNG",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Height = 46,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnJoinRoom, 14);
            btnJoinRoom.Click += (s, e) => TryJoinFriendRoom();
            pnlColJoin.Controls.Add(btnJoinRoom);
        }

        private void HandleKeypadPress(string key)
        {
            if (_isCheckingRoom) return;
            _joinError = false;

            if (key == "Xóa")
            {
                _enteredCode = string.Empty;
            }
            else if (key == "⌫")
            {
                if (_enteredCode.Length > 0)
                    _enteredCode = _enteredCode[..^1];
            }
            else if (key.Length == 1 && char.IsDigit(key[0]))
            {
                if (_enteredCode.Length < 6)
                    _enteredCode += key;
            }

            UpdateDigitDisplay();
        }

        private void PasteRoomCodeFromClipboard()
        {
            if (_isCheckingRoom) return;
            try
            {
                if (!Clipboard.ContainsText()) return;
                string raw = Clipboard.GetText();
                string digitsOnly = string.Empty;
                foreach (char ch in raw)
                {
                    if (char.IsDigit(ch))
                    {
                        digitsOnly += ch;
                        if (digitsOnly.Length == 6) break;
                    }
                }

                if (digitsOnly.Length > 0)
                {
                    _joinError = false;
                    _enteredCode = digitsOnly;
                    UpdateDigitDisplay();
                }
            }
            catch
            {
            }
        }

        private void UpdateDigitDisplay()
        {
            for (int i = 0; i < 6; i++)
            {
                if (i < _enteredCode.Length)
                {
                    _digitBoxes[i].Text = _enteredCode[i].ToString();
                    _digitBoxes[i].Tag = _joinError ? "danger" : "primary";
                }
                else
                {
                    _digitBoxes[i].Text = "-";
                    _digitBoxes[i].Tag = "muted";
                }
                ThemeManager.ApplyTheme(_digitBoxes[i]);
                _digitBoxes[i].Invalidate();
            }

            bool ready = _enteredCode.Length == 6;
            lblJoinStatus.Text = ready
                ? $"Sẵn sàng kiểm tra phòng {FormatSixDigits(_enteredCode)}"
                : $"Đã nhập {_enteredCode.Length}/6 chữ số";
            lblJoinStatus.Tag = ready ? "primary" : "muted";
            ThemeManager.ApplyTheme(lblJoinStatus);

            btnJoinRoom.Tag = ready ? null : "nav";
            ThemeManager.ApplyTheme(btnJoinRoom);
        }

        private void TryJoinFriendRoom()
        {
            if (_isCheckingRoom) return;

            if (_enteredCode.Length < 6)
            {
                _joinError = true;
                for (int i = 0; i < 6; i++) _digitBoxes[i].Invalidate();

                lblJoinStatus.Text = "⚠ Vui lòng nhập đủ 6 chữ số mã phòng!";
                lblJoinStatus.ForeColor = Color.FromArgb(195, 50, 50);
                return;
            }

            _isCheckingRoom = true;
            _joinError = false;
            btnJoinRoom.Enabled = false;
            btnJoinRoom.Text = "⏳ ĐANG KIỂM TRA PHÒNG...";
            lblJoinStatus.Text = $"Đang kiểm tra phòng {FormatSixDigits(_enteredCode)}...";
            lblJoinStatus.Tag = "primary";
            ThemeManager.ApplyTheme(lblJoinStatus);

            _joinCheckTimer?.Stop();
            _joinCheckTimer ??= new System.Windows.Forms.Timer { Interval = 350 };
            _joinCheckTimer.Tick -= OnJoinCheckTimerTick;
            _joinCheckTimer.Tick += OnJoinCheckTimerTick;
            _joinCheckTimer.Start();
        }

        private void OnJoinCheckTimerTick(object? sender, EventArgs e)
        {
            _joinCheckTimer?.Stop();
            _isCheckingRoom = false;

            if (btnJoinRoom.IsDisposed) return;
            btnJoinRoom.Enabled = true;
            btnJoinRoom.Text = "▶ THAM GIA PHÒNG";

            var room = GetRoom(_enteredCode);
            if (room != null && !room.IsStarted)
            {
                var currentUser = LoginView.CurrentAccount;
                string guestName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                    ? currentUser.FullName
                    : (currentUser?.Username ?? "Người chơi 2");
                string guestHandle = currentUser != null ? $"@{currentUser.Username}" : "@nguoichoi2";
                int guestElo = currentUser?.Elo ?? 1000;

                if (!string.IsNullOrWhiteSpace(room.GuestName) &&
                    !string.Equals(room.GuestHandle, guestHandle, StringComparison.OrdinalIgnoreCase))
                {
                    _joinError = true;
                    for (int i = 0; i < 6; i++) _digitBoxes[i].Invalidate();
                    lblJoinStatus.Text = $"✖ Phòng {FormatSixDigits(_enteredCode)} đã đủ 2 người chơi!";
                    lblJoinStatus.ForeColor = Color.FromArgb(195, 50, 50);
                    return;
                }

                room.GuestName = guestName;
                room.GuestHandle = guestHandle;
                room.GuestElo = guestElo;
                UpsertRoom(room);

                _joinError = false;
                StopQuickMatchSearch();

                if (this.FindForm() is Form1 mainForm)
                {
                    mainForm.NavigateTo(new RoomWaitingView(room, isHost: false));
                }
            }
            else
            {
                _joinError = true;
                for (int i = 0; i < 6; i++) _digitBoxes[i].Invalidate();

                lblJoinStatus.Text = $"✖ Phòng {FormatSixDigits(_enteredCode)} không tồn tại hoặc đã đóng!";
                lblJoinStatus.ForeColor = Color.FromArgb(195, 50, 50);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.V))
            {
                PasteRoomCodeFromClipboard();
                return true;
            }
            if (keyData == Keys.Back)
            {
                HandleKeypadPress("⌫");
                return true;
            }
            if (keyData == Keys.Delete)
            {
                HandleKeypadPress("Xóa");
                return true;
            }
            if (keyData == Keys.Enter && _enteredCode.Length == 6)
            {
                TryJoinFriendRoom();
                return true;
            }

            if (keyData >= Keys.D0 && keyData <= Keys.D9)
            {
                HandleKeypadPress(((char)('0' + (keyData - Keys.D0))).ToString());
                return true;
            }
            if (keyData >= Keys.NumPad0 && keyData <= Keys.NumPad9)
            {
                HandleKeypadPress(((char)('0' + (keyData - Keys.NumPad0))).ToString());
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ==================== CĂN CHỈNH BỐ CỤC RESPONSIVE ====================
        private void LayoutCasualUI()
        {
            if (pnlTopBar == null || pnlColumns == null || pnlTipBar == null) return;
            if (this.ClientSize.Width < 300 || this.ClientSize.Height < 300) return;

            this.SuspendLayout();

            int rawW = Math.Max(920, this.ClientSize.Width - 56);
            int shellW = Math.Min(rawW, 1460);
            int shellX = 28 + (rawW - shellW) / 2;

            pnlTopBar.Location = new Point(shellX, 16);
            pnlTopBar.Width = shellW;
            lblHeaderTitle.Location = new Point((shellW - lblHeaderTitle.Width) / 2, 4);
            lblHeaderStats.Location = new Point(shellW - lblHeaderStats.Width, 5);

            pnlTipBar.Location = new Point(shellX, Math.Max(640, this.ClientSize.Height - pnlTipBar.Height - 18));
            pnlTipBar.Width = shellW;

            int availableH = Math.Max(520, pnlTipBar.Top - pnlTopBar.Bottom - 28);
            int colH = Math.Clamp((int)(availableH * 0.94), 520, 640);
            int colY = pnlTopBar.Bottom + (pnlTipBar.Top - pnlTopBar.Bottom - colH) / 2;

            pnlColumns.Location = new Point(shellX, colY);
            pnlColumns.Size = new Size(shellW, colH);

            int gap = 24;
            int colW = (shellW - gap * 2) / 3;

            pnlColQuick.Bounds = new Rectangle(0, 0, colW, colH);
            pnlColCreate.Bounds = new Rectangle(colW + gap, 0, colW, colH);
            pnlColJoin.Bounds = new Rectangle((colW + gap) * 2, 0, colW, colH);

            LayoutColumn1(colW, colH);
            LayoutColumn2(colW, colH);
            LayoutColumn3(colW, colH);
            RefreshAllOptionGroups();

            this.ResumeLayout(true);
        }

        private void LayoutColumn1(int colW, int colH)
        {
            int innerW = colW - 48;
            int btnTop = colH - 46 - 22;
            int knightTop = 70;
            int knightH = Math.Max(220, btnTop - knightTop - 22);

            pnlKnightBox.Bounds = new Rectangle(24, knightTop, innerW, knightH);
            btnQuickMatch.Bounds = new Rectangle(24, btnTop, innerW, 46);
        }

        private void LayoutColumn2(int colW, int colH)
        {
            int innerW = colW - 48;
            int btnTop = colH - 46 - 22;
            int summaryTop = btnTop - 32;

            pnlRoomCodeBox.Bounds = new Rectangle(24, 70, innerW, 120);
            lblRoomCodeValue.Width = innerW - 24;
            btnCopyCode.Location = new Point((innerW - btnCopyCode.Width) / 2, 72);

            int sideGap = 8;
            int sideAvailW = innerW - sideGap * 2;
            int wSideShort = (int)(sideAvailW * 0.29);
            int wSideRandom = sideAvailW - wSideShort * 2;

            if (_sideButtons.Count == 3)
            {
                _sideButtons[0].Bounds = new Rectangle(24, 244, wSideShort, 42);
                _sideButtons[1].Bounds = new Rectangle(24 + wSideShort + sideGap, 244, wSideRandom, 42);
                _sideButtons[2].Bounds = new Rectangle(24 + wSideShort + wSideRandom + sideGap * 2, 244, wSideShort, 42);
            }

            int timeGap = 8;
            int timeBtnW = (innerW - timeGap * 3) / 4;
            for (int i = 0; i < _timeButtons.Count; i++)
            {
                _timeButtons[i].Bounds = new Rectangle(24 + i * (timeBtnW + timeGap), 340, timeBtnW, 42);
            }

            lblCreateSummary.Bounds = new Rectangle(24, summaryTop, innerW, 24);
            btnCreateRoom.Bounds = new Rectangle(24, btnTop, innerW, 46);
        }

        private void LayoutColumn3(int colW, int colH)
        {
            int innerW = colW - 48;
            int btnTop = colH - 46 - 22;
            int statusTop = btnTop - 30;

            pnlDigitsRow.Bounds = new Rectangle(24, 74, innerW, 50);
            int slotGap = 8;
            int slotW = Math.Min(54, (innerW - slotGap * 5) / 6);
            int totalSlotsW = slotW * 6 + slotGap * 5;
            int slotStartX = (innerW - totalSlotsW) / 2;
            for (int i = 0; i < 6; i++)
            {
                _digitBoxes[i].Bounds = new Rectangle(slotStartX + i * (slotW + slotGap), 1, slotW, 48);
            }

            btnPasteCode.Location = new Point(24 + (innerW - btnPasteCode.Width) / 2, 136);

            int keypadAreaTop = 180;
            int keypadAreaH = Math.Max(214, statusTop - keypadAreaTop - 8);
            int keypadY = keypadAreaTop + Math.Max(0, (keypadAreaH - pnlKeypad.Height) / 2);
            int keypadX = 24 + (innerW - pnlKeypad.Width) / 2;
            pnlKeypad.Location = new Point(keypadX, keypadY);

            lblJoinStatus.Bounds = new Rectangle(24, statusTop, innerW, 24);
            btnJoinRoom.Bounds = new Rectangle(24, btnTop, innerW, 46);
        }

        private void EnterGameBoard(MatchOpponentProfile opponent, PieceColor playerColor, string timeControl, string roomTitle)
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView(opponent, playerColor, timeControl, roomTitle, returnToCasualRoom: true));
            }
        }

        internal static void SetRoundedRegion(Control ctrl, int radius)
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

        private void CasualRoomView_Load(object sender, EventArgs e)
        {
        }
    }

    // ==================== GIAO DIỆN PHÒNG CHỜ NGƯỜI CHƠI THẬT ====================
    public sealed class RoomWaitingView : UserControl
    {
        private CasualRoomView.RoomSyncRecord _room;
        private readonly bool _isHost;

        private Panel pnlTopBar = null!;
        private Button btnLeaveRoom = null!;
        private Label lblTitle = null!;
        private Label lblHeaderInfo = null!;

        private Panel pnlCenterCard = null!;
        private Panel pnlCodeBanner = null!;
        private Label lblCodeDisplay = null!;
        private Button btnCopyRoomCode = null!;
        private Label lblRoomMeta = null!;

        private Panel pnlSelfCard = null!;
        private Panel pnlVsBadge = null!;
        private Panel pnlOpponentCard = null!;

        private Label lblActionPrompt = null!;
        private Button btnReadyStart = null!;

        private System.Windows.Forms.Timer? _pollTimer;
        private System.Windows.Forms.Timer? _copyTimer;
        private int _waitSeconds = 0;
        private int _pollTicks = 0;
        private bool _enteringGame = false;

        private Image? _bgImage;
        private Bitmap? _cachedBgBitmap;
        private Size _cachedBgSize = Size.Empty;

        internal RoomWaitingView(CasualRoomView.RoomSyncRecord room, bool isHost)
        {
            _room = room;
            _isHost = isHost;

            this.DoubleBuffered = true;
            _bgImage = LoginView.LoadBackgroundImage();

            BuildWaitingUI();
            RefreshWaitingStateUI();
            StartRoomPollingTimer();

            this.Disposed += (s, e) =>
            {
                _pollTimer?.Stop();
                _pollTimer?.Dispose();
                _copyTimer?.Stop();
                _copyTimer?.Dispose();
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutWaitingUI();
                    this.Invalidate();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            LayoutWaitingUI();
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
            LoginView.DrawCoverBackground(g, new Rectangle(Point.Empty, _cachedBgSize), _bgImage);
            using var veilBrush = new SolidBrush(Color.FromArgb(165, 248, 244, 236));
            g.FillRectangle(veilBrush, new Rectangle(Point.Empty, _cachedBgSize));
        }

        private void BuildWaitingUI()
        {
            this.SuspendLayout();

            // 1. Top bar
            pnlTopBar = new Panel
            {
                Height = 48,
                BackColor = Color.Transparent
            };
            this.Controls.Add(pnlTopBar);

            btnLeaveRoom = new Button
            {
                Text = _isHost ? "← HỦY PHÒNG" : "← RỜI PHÒNG",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(0, 5),
                Size = new Size(176, 38),
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            CasualRoomView.SetRoundedRegion(btnLeaveRoom, 12);
            btnLeaveRoom.Click += (s, e) => LeaveWaitingRoom();
            pnlTopBar.Controls.Add(btnLeaveRoom);

            lblTitle = new Label
            {
                Text = "⚔  PHÒNG CHỜ THI ĐẤU",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Size = new Size(440, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlTopBar.Controls.Add(lblTitle);

            int rep = CasualRoomView.GetEffectiveReputation();
            lblHeaderInfo = new Label
            {
                Text = $"✦ Uy tín: {rep}/100   •   Thời gian: {_room.TimeControl}",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(440, 38),
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlTopBar.Controls.Add(lblHeaderInfo);

            // 2. Center card
            pnlCenterCard = new Panel
            {
                Tag = "card"
            };
            CasualRoomView.SetRoundedRegion(pnlCenterCard, 22);
            pnlCenterCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var borderPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.6f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, pnlCenterCard.Width - 1, pnlCenterCard.Height - 1);
            };
            this.Controls.Add(pnlCenterCard);

            // Banner mã phòng
            pnlCodeBanner = new Panel
            {
                Height = 114,
                Tag = "sidebar"
            };
            CasualRoomView.SetRoundedRegion(pnlCodeBanner, 16);
            pnlCodeBanner.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlCodeBanner.Width - 1, pnlCodeBanner.Height - 1);
            };
            pnlCenterCard.Controls.Add(pnlCodeBanner);

            var lblCodeCaption = new Label
            {
                Text = "MÃ PHÒNG ĐẤU",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Location = new Point(22, 12),
                Size = new Size(220, 20),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlCodeBanner.Controls.Add(lblCodeCaption);

            lblCodeDisplay = new Label
            {
                Text = CasualRoomView.FormatSixDigits(_room.RoomCode),
                Font = new Font("Consolas", 25f, FontStyle.Bold),
                Location = new Point(20, 32),
                Size = new Size(260, 44),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlCodeBanner.Controls.Add(lblCodeDisplay);

            lblRoomMeta = new Label
            {
                Text = $"Phe chủ phòng: {_room.HostSide}  •  Thời gian: {_room.TimeControl}  •  Cờ Tiêu Chuẩn",
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Location = new Point(22, 80),
                Size = new Size(580, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlCodeBanner.Controls.Add(lblRoomMeta);

            btnCopyRoomCode = new Button
            {
                Text = "⧉ Sao chép mã phòng",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(228, 40),
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            CasualRoomView.SetRoundedRegion(btnCopyRoomCode, 11);
            btnCopyRoomCode.Click += (s, e) =>
            {
                try
                {
                    Clipboard.SetText(_room.RoomCode);
                    btnCopyRoomCode.Text = "✔ Đã sao chép mã!";
                    _copyTimer?.Stop();
                    _copyTimer ??= new System.Windows.Forms.Timer { Interval = 1600 };
                    _copyTimer.Tick += (_, _) =>
                    {
                        _copyTimer?.Stop();
                        if (!btnCopyRoomCode.IsDisposed)
                            btnCopyRoomCode.Text = "⧉ Sao chép mã phòng";
                    };
                    _copyTimer.Start();
                }
                catch
                {
                }
            };
            pnlCodeBanner.Controls.Add(btnCopyRoomCode);

            // Thẻ bên trái: Chủ phòng
            pnlSelfCard = new Panel
            {
                Tag = "sidebar"
            };
            CasualRoomView.SetRoundedRegion(pnlSelfCard, 18);
            pnlSelfCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(ThemeManager.Primary, 2f);
                e.Graphics.DrawRectangle(pen, 1, 1, pnlSelfCard.Width - 3, pnlSelfCard.Height - 3);

                PaintPlayerSlot(
                    e.Graphics,
                    pnlSelfCard.ClientRectangle,
                    avatarSymbol: "♟",
                    accent: ThemeManager.Primary,
                    roleTag: "★ CHỦ PHÒNG",
                    displayName: _room.HostName,
                    subText: $"{_room.HostHandle} • {_room.HostElo} Elo",
                    sideText: $"Phe chọn: {_room.HostSide}",
                    statusText: "✔ SẴN SÀNG MỞ TRẬN",
                    isReady: true
                );
            };
            pnlCenterCard.Controls.Add(pnlSelfCard);

            // Huy hiệu VS ở giữa
            pnlVsBadge = new Panel
            {
                Size = new Size(68, 68),
                BackColor = Color.Transparent
            };
            pnlVsBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var fill = new SolidBrush(Color.FromArgb(28, ThemeManager.Primary));
                using var pen = new Pen(ThemeManager.Primary, 2.2f);
                e.Graphics.FillEllipse(fill, 4, 4, 60, 60);
                e.Graphics.DrawEllipse(pen, 4, 4, 60, 60);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var font = new Font("Segoe UI", 14f, FontStyle.Bold);
                using var brush = new SolidBrush(ThemeManager.Primary);
                e.Graphics.DrawString("VS", font, brush, new RectangleF(0, 0, 68, 68), sf);
            };
            pnlCenterCard.Controls.Add(pnlVsBadge);

            // Thẻ bên phải: Người chơi tham gia (chờ người thật nhập mã)
            pnlOpponentCard = new Panel
            {
                Tag = "sidebar"
            };
            CasualRoomView.SetRoundedRegion(pnlOpponentCard, 18);
            pnlOpponentCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool hasGuest = !string.IsNullOrWhiteSpace(_room.GuestName);
                Color guestAccent = Color.FromArgb(62, 108, 84);

                using var pen = new Pen(
                    hasGuest ? guestAccent : Color.FromArgb(90, ThemeManager.Primary),
                    hasGuest ? 2f : 1.4f
                );
                if (!hasGuest)
                    pen.DashStyle = DashStyle.Dash;
                e.Graphics.DrawRectangle(pen, 1, 1, pnlOpponentCard.Width - 3, pnlOpponentCard.Height - 3);

                if (hasGuest)
                {
                    PaintPlayerSlot(
                        e.Graphics,
                        pnlOpponentCard.ClientRectangle,
                        avatarSymbol: "♞",
                        accent: guestAccent,
                        roleTag: "⚔ NGƯỜI CHƠI ĐÃ VÀO",
                        displayName: _room.GuestName!,
                        subText: $"{_room.GuestHandle} • {_room.GuestElo} Elo",
                        sideText: "Sẵn sàng thi đấu",
                        statusText: "✔ ĐÃ VÀO PHÒNG",
                        isReady: true
                    );
                }
                else
                {
                    PaintWaitingOpponentSlot(e.Graphics, pnlOpponentCard.ClientRectangle);
                }
            };
            pnlCenterCard.Controls.Add(pnlOpponentCard);

            // Dòng thông báo trạng thái & Nút Sẵn sàng
            lblActionPrompt = new Label
            {
                Text = "Chia sẻ mã phòng 6 số cho bạn bè để tham gia...",
                Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                Height = 28,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlCenterCard.Controls.Add(lblActionPrompt);

            btnReadyStart = new Button
            {
                Text = "⏳ ĐANG CHỜ NGƯỜI CHƠI NHẬP MÃ VÀO PHÒNG...",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Height = 50,
                FlatStyle = FlatStyle.Flat,
                UseVisualStyleBackColor = false,
                BackColor = Color.FromArgb(215, 206, 188),
                ForeColor = Color.FromArgb(110, 100, 86),
                Enabled = false,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand
            };
            btnReadyStart.FlatAppearance.BorderSize = 0;
            CasualRoomView.SetRoundedRegion(btnReadyStart, 14);
            btnReadyStart.Click += BtnReadyStart_Click;
            pnlCenterCard.Controls.Add(btnReadyStart);

            this.ResumeLayout(false);
        }

        private static void PaintPlayerSlot(
            Graphics g,
            Rectangle bounds,
            string avatarSymbol,
            Color accent,
            string roleTag,
            string displayName,
            string subText,
            string sideText,
            string statusText,
            bool isReady)
        {
            int cx = bounds.Width / 2;
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            using var roleFont = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            using var roleBrush = new SolidBrush(accent);
            g.DrawString(roleTag, roleFont, roleBrush, new RectangleF(10, 14, bounds.Width - 20, 22), sf);

            int avSize = 72;
            int avX = cx - avSize / 2;
            int avY = 44;
            using var avBg = new SolidBrush(Color.FromArgb(28, accent));
            using var avPen = new Pen(accent, 2f);
            g.FillEllipse(avBg, avX, avY, avSize, avSize);
            g.DrawEllipse(avPen, avX, avY, avSize, avSize);

            using var avFont = new Font("Segoe UI Symbol", 28f, FontStyle.Bold);
            g.DrawString(avatarSymbol, avFont, roleBrush, new RectangleF(avX, avY + 2, avSize, avSize), sf);

            using var nameFont = new Font("Segoe UI", 12f, FontStyle.Bold);
            using var nameBrush = new SolidBrush(Color.FromArgb(44, 36, 26));
            g.DrawString(displayName, nameFont, nameBrush, new RectangleF(12, 126, bounds.Width - 24, 26), sf);

            using var subFont = new Font("Segoe UI", 9f);
            using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);
            g.DrawString(subText, subFont, mutedBrush, new RectangleF(12, 152, bounds.Width - 24, 22), sf);

            using var sideFont = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            g.DrawString(sideText, sideFont, mutedBrush, new RectangleF(12, 174, bounds.Width - 24, 20), sf);

            Color pillBg = isReady ? Color.FromArgb(34, 139, 84) : Color.FromArgb(180, 140, 60);
            int pillW = Math.Min(236, bounds.Width - 24);
            int pillH = 34;
            int pillX = cx - pillW / 2;
            int pillY = bounds.Height - 48;
            using var pillBrush = new SolidBrush(Color.FromArgb(26, pillBg));
            using var pillPen = new Pen(pillBg, 1.3f);
            g.FillRectangle(pillBrush, pillX, pillY, pillW, pillH);
            g.DrawRectangle(pillPen, pillX, pillY, pillW, pillH);

            using var statusFont = new Font("Segoe UI", 8.6f, FontStyle.Bold);
            using var statusBrush = new SolidBrush(pillBg);
            g.DrawString(statusText, statusFont, statusBrush, new RectangleF(pillX + 4, pillY, pillW - 8, pillH), sf);
        }

        private void PaintWaitingOpponentSlot(Graphics g, Rectangle bounds)
        {
            int cx = bounds.Width / 2;
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            using var roleFont = new Font("Segoe UI", 8.8f, FontStyle.Bold);
            using var mutedBrush = new SolidBrush(ThemeManager.TextMuted);
            g.DrawString("VỊ TRÍ NGƯỜI CHƠI 2", roleFont, mutedBrush, new RectangleF(10, 14, bounds.Width - 20, 22), sf);

            int pulse = (_waitSeconds % 2 == 0) ? 0 : 8;
            int avSize = 72 + pulse;
            int avX = cx - avSize / 2;
            int avY = 46 - pulse / 2;

            using var pen = new Pen(Color.FromArgb(120, ThemeManager.Primary), 1.8f) { DashStyle = DashStyle.Dash };
            using var fill = new SolidBrush(Color.FromArgb(16, ThemeManager.Primary));
            g.FillEllipse(fill, avX, avY, avSize, avSize);
            g.DrawEllipse(pen, avX, avY, avSize, avSize);

            using var qFont = new Font("Segoe UI", 24f, FontStyle.Bold);
            using var primBrush = new SolidBrush(ThemeManager.Primary);
            g.DrawString("?", qFont, primBrush, new RectangleF(avX, avY, avSize, avSize), sf);

            using var waitTitleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            g.DrawString("Đang chờ người chơi...", waitTitleFont, primBrush, new RectangleF(12, 130, bounds.Width - 24, 24), sf);

            using var waitHintFont = new Font("Segoe UI", 8.6f);
            g.DrawString("Nhập mã phòng ở mục Vào phòng bạn bè", waitHintFont, mutedBrush, new RectangleF(12, 156, bounds.Width - 24, 20), sf);

            using var waitSubFont = new Font("Consolas", 10f, FontStyle.Bold);
            g.DrawString($"Thời gian chờ: {CasualRoomView.FormatSeconds(_waitSeconds)}", waitSubFont, mutedBrush, new RectangleF(12, 182, bounds.Width - 24, 22), sf);
        }

        private void StartRoomPollingTimer()
        {
            _pollTimer?.Stop();
            _pollTimer ??= new System.Windows.Forms.Timer { Interval = 500 };
            _pollTimer.Tick -= OnPollTimerTick;
            _pollTimer.Tick += OnPollTimerTick;
            _pollTimer.Start();
        }

        private void OnPollTimerTick(object? sender, EventArgs e)
        {
            if (_enteringGame) return;

            _pollTicks++;
            if (_pollTicks % 2 == 0)
            {
                _waitSeconds++;
                if (string.IsNullOrWhiteSpace(_room.GuestName))
                {
                    pnlOpponentCard.Invalidate();
                }
            }

            var latest = CasualRoomView.GetRoom(_room.RoomCode);
            if (latest == null)
            {
                // Chủ phòng đã hủy phòng
                if (!_isHost)
                {
                    _pollTimer?.Stop();
                    if (this.FindForm() is Form1 mainForm)
                        mainForm.NavigateTo(new CasualRoomView());
                }
                return;
            }

            bool guestChanged = !string.Equals(_room.GuestName, latest.GuestName, StringComparison.Ordinal);
            _room = latest;

            if (guestChanged)
            {
                RefreshWaitingStateUI();
            }

            // Khi chủ phòng ấn Sẵn sàng & Bắt đầu trận, tự động đưa cả 2 bên vào bàn cờ
            if (_room.IsStarted && !string.IsNullOrWhiteSpace(_room.GuestName))
            {
                LaunchMatchFromRoom();
            }
        }

        private void RefreshWaitingStateUI()
        {
            pnlSelfCard.Invalidate();
            pnlOpponentCard.Invalidate();

            bool hasGuest = !string.IsNullOrWhiteSpace(_room.GuestName);
            if (!hasGuest)
            {
                lblActionPrompt.Text = "Đang chờ người chơi khác nhập mã phòng để tham gia...";
                lblActionPrompt.Tag = "muted";
                ThemeManager.ApplyTheme(lblActionPrompt);

                btnReadyStart.Enabled = false;
                btnReadyStart.Text = "⏳ ĐANG CHỜ NGƯỜI CHƠI VÀO PHÒNG...";
                btnReadyStart.BackColor = Color.FromArgb(215, 206, 188);
                btnReadyStart.ForeColor = Color.FromArgb(110, 100, 86);
                return;
            }

            if (_isHost)
            {
                lblActionPrompt.Text = $"✔ Kỳ thủ {_room.GuestName} đã vào phòng! Chủ phòng ấn SẴN SÀNG để bắt đầu trận.";
                lblActionPrompt.Tag = "primary";
                ThemeManager.ApplyTheme(lblActionPrompt);

                btnReadyStart.Enabled = true;
                btnReadyStart.Text = "▶ SẴN SÀNG & BẮT ĐẦU TRẬN";
                btnReadyStart.BackColor = ThemeManager.Primary;
                btnReadyStart.ForeColor = Color.White;
            }
            else
            {
                lblActionPrompt.Text = $"✔ Đã vào phòng của {_room.HostName}. Đang chờ chủ phòng ấn Sẵn sàng...";
                lblActionPrompt.Tag = "primary";
                ThemeManager.ApplyTheme(lblActionPrompt);

                btnReadyStart.Enabled = false;
                btnReadyStart.Text = "✔ ĐÃ SẴN SÀNG • CHỜ CHỦ PHÒNG BẮT ĐẦU";
                btnReadyStart.BackColor = Color.FromArgb(62, 108, 84);
                btnReadyStart.ForeColor = Color.White;
            }
        }

        private void BtnReadyStart_Click(object? sender, EventArgs e)
        {
            if (!_isHost || string.IsNullOrWhiteSpace(_room.GuestName) || _enteringGame) return;

            _room.IsStarted = true;
            CasualRoomView.UpsertRoom(_room);
            LaunchMatchFromRoom();
        }

        private void LaunchMatchFromRoom()
        {
            if (_enteringGame) return;
            _enteringGame = true;
            _pollTimer?.Stop();

            PieceColor playerColor = _isHost
                ? (_room.HostPlaysWhite ? PieceColor.White : PieceColor.Black)
                : (_room.HostPlaysWhite ? PieceColor.Black : PieceColor.White);

            var opponent = _isHost
                ? new MatchOpponentProfile
                {
                    DisplayName = _room.GuestName ?? "Người chơi 2",
                    Handle = _room.GuestHandle ?? "@nguoichoi2",
                    Elo = _room.GuestElo,
                    AvatarSymbol = "♞",
                    AvatarAccent = Color.FromArgb(62, 108, 84)
                }
                : new MatchOpponentProfile
                {
                    DisplayName = _room.HostName,
                    Handle = _room.HostHandle,
                    Elo = _room.HostElo,
                    AvatarSymbol = "♟",
                    AvatarAccent = ThemeManager.Primary
                };

            if (_isHost)
            {
                CasualRoomView.RemoveRoom(_room.RoomCode);
            }

            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(new GameView(
                    opponent,
                    playerColor,
                    _room.TimeControl,
                    $"PHÒNG ĐẤU #{_room.RoomCode}",
                    returnToCasualRoom: true
                ));
            }
        }

        private void LeaveWaitingRoom()
        {
            _pollTimer?.Stop();
            if (_isHost)
            {
                CasualRoomView.RemoveRoom(_room.RoomCode);
            }
            else
            {
                var latest = CasualRoomView.GetRoom(_room.RoomCode);
                if (latest != null && !latest.IsStarted)
                {
                    latest.GuestName = null;
                    latest.GuestHandle = null;
                    CasualRoomView.UpsertRoom(latest);
                }
            }

            if (this.FindForm() is Form1 mainForm)
                mainForm.NavigateTo(new CasualRoomView());
        }

        private void LayoutWaitingUI()
        {
            if (pnlTopBar == null || pnlCenterCard == null) return;
            if (this.ClientSize.Width < 400 || this.ClientSize.Height < 400) return;

            this.SuspendLayout();

            int rawW = Math.Max(860, this.ClientSize.Width - 56);
            int shellW = Math.Min(rawW, 1180);
            int shellX = 28 + (rawW - shellW) / 2;

            pnlTopBar.Location = new Point(shellX, 16);
            pnlTopBar.Width = shellW;
            lblTitle.Location = new Point((shellW - lblTitle.Width) / 2, 4);
            lblHeaderInfo.Location = new Point(shellW - lblHeaderInfo.Width, 5);

            int cardW = Math.Min(940, shellW);
            int cardH = Math.Clamp(this.ClientSize.Height - pnlTopBar.Bottom - 56, 490, 560);
            int cardX = shellX + (shellW - cardW) / 2;
            int cardY = pnlTopBar.Bottom + Math.Max(16, (this.ClientSize.Height - pnlTopBar.Bottom - cardH) / 2 - 10);

            pnlCenterCard.Bounds = new Rectangle(cardX, cardY, cardW, cardH);

            int pad = 28;
            int innerW = cardW - pad * 2;

            pnlCodeBanner.Bounds = new Rectangle(pad, 24, innerW, 114);
            btnCopyRoomCode.Location = new Point(innerW - btnCopyRoomCode.Width - 20, (pnlCodeBanner.Height - btnCopyRoomCode.Height) / 2);

            int btnY = cardH - 24 - 50;
            int promptY = btnY - 36;

            btnReadyStart.Bounds = new Rectangle(pad, btnY, innerW, 50);
            lblActionPrompt.Bounds = new Rectangle(pad, promptY, innerW, 28);

            int slotsTop = pnlCodeBanner.Bottom + 20;
            int slotsH = Math.Max(235, promptY - slotsTop - 16);
            int vsGap = 92;
            int slotW = (innerW - vsGap) / 2;

            pnlSelfCard.Bounds = new Rectangle(pad, slotsTop, slotW, slotsH);
            pnlOpponentCard.Bounds = new Rectangle(pad + slotW + vsGap, slotsTop, slotW, slotsH);
            pnlVsBadge.Location = new Point(pad + slotW + (vsGap - pnlVsBadge.Width) / 2, slotsTop + (slotsH - pnlVsBadge.Height) / 2);

            this.ResumeLayout(true);
        }
    }
}