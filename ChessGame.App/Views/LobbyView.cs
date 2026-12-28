using ChessGame.Core.Helpers;
using ChessGame.Core.Interfaces;
using ChessGame.Core.Services;
using ChessGame.Core.Models;
using ChessGame.App.Navigation;
using ChessGame.App.UI;
using ChessGame.App.Views.Dialogs;
using System.Linq;
using ChessGame.Core.Exceptions;
using System.IO;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class LobbyView : BackgroundView
    {
        private sealed class ModeCardVisual
        {
            public int Index { get; init; }
            public Panel Card { get; set; } = null!;
            public Panel IconBox { get; set; } = null!;
            public Label Badge { get; set; } = null!;
            public Label Title { get; set; } = null!;
            public Label Subtitle { get; set; } = null!;
            public Button ActionButton { get; set; } = null!;
            public int BaseX { get; init; }
            public int CardWidth { get; init; }
            public int FullHeight { get; init; }
            public bool IsHovered { get; set; }
            public bool IsDimmed { get; set; }
        }

        private Panel pnlSidebar = null!;
        private Panel pnlContentArea = null!;
        private Panel pnlPlayerBanner = null!;
        private Panel pnlAvatar = null!;
        private bool _avatarHovered;
        private Panel pnlCardsGrid = null!;

        private Label lblPlayerName = null!;
        private Label lblUsernameHandle = null!;
        private Label lblBadges = null!;

        private Button btnLogout = null!;
        private Button btnSavedMatches = null!;
        private Button btnSound = null!;
        private Button btnMusic = null!;

        private Image? _logoImage;
        private Size _lastCardsGridSize = Size.Empty;

        private readonly List<ModeCardVisual> _modeCards = new();
        private int _hoveredCardIndex = -1;

        private readonly UserAccountRecord? _account;
        private readonly ISaveStorage _saves;
        private readonly ISaveLibrary _saveLibrary;
        private readonly string _userSavesDirectory;
        private List<SavedMatchSummary> _savedMatches = new();

        public LobbyView(UserAccountRecord? account, ISaveStorage saves, ISaveLibrary saveLibrary, string userSavesDirectory)
        {
            _account = account;
            _saves = saves;
            _saveLibrary = saveLibrary;
            _userSavesDirectory = userSavesDirectory;
            InitializeComponent();
            _logoImage = AssetLoader.LoadLogoImage();
            BuildDashboardUI();

            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible && !this.IsDisposed)
                {
                    RefreshPlayerBanner();
                    RefreshAudioButtons();
                    RefreshSavedMatchesButton();
                }
            };

            this.Disposed += (s, e) =>
            {
                _logoImage?.Dispose();
            };

            this.Resize += (s, e) =>
            {
                if (this.ClientSize.Width > 0 && this.ClientSize.Height > 0)
                {
                    LayoutDashboard();
                    this.Invalidate();
                }
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshPlayerBanner();
            RefreshAudioButtons();
            RefreshSavedMatchesButton();
            LayoutDashboard();
        }

        private void BuildDashboardUI()
        {
            this.SuspendLayout();

            // 1. THANH BÊN TRÁI (Sidebar 250px)
            pnlSidebar = new Panel
            {
                Width = 250,
                Dock = DockStyle.Left,
                Tag = "sidebar",
                Padding = new Padding(14, 18, 14, 16)
            };
            this.Controls.Add(pnlSidebar);

            var pnlSideLogo = new Panel
            {
                Size = new Size(46, 46),
                Location = new Point(16, 16),
                Tag = "card"
            };
            SetRoundedRegion(pnlSideLogo, 23);
            pnlSideLogo.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

                if (_logoImage != null)
                {
                    e.Graphics.DrawImage(_logoImage, new Rectangle(-2, -2, 50, 50));
                }
                else
                {
                    using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var brush = new SolidBrush(ThemeManager.Primary);
                    using var font = new Font("Segoe UI Symbol", 20f, FontStyle.Bold);
                    e.Graphics.DrawString("♞", font, brush, new RectangleF(0, 0, 46, 46), sf);
                }
            };
            pnlSidebar.Controls.Add(pnlSideLogo);

            var lblSideBrand = new Label
            {
                Text = "CHESS GO",
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                Location = new Point(70, 12),
                Size = new Size(166, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlSidebar.Controls.Add(lblSideBrand);

            var lblSideSub = new Label
            {
                Text = "Bản lĩnh kỳ thủ",
                Font = new Font("Segoe UI", 8.8f),
                Location = new Point(71, 43),
                Size = new Size(165, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlSidebar.Controls.Add(lblSideSub);

            // Menu điều hướng bên trái
            AddNavButton(pnlSidebar, "⊞  Sảnh Chính", 90, isActive: true, () => { });
            AddNavButton(pnlSidebar, "♜  Đấu Luyện", 140, isActive: false, () =>
            {
                if (this.FindForm() is INavigator nav)
                    nav.ShowBotSelection();
            });
            AddNavButton(pnlSidebar, "⚔  Đấu Thường", 190, isActive: false, () =>
            {
                if (this.FindForm() is INavigator nav)
                    nav.ShowCasualRoom(isArcadeMode: false);
            });
            AddNavButton(pnlSidebar, "♠  Đấu Giải Trí", 240, isActive: false, () =>
            {
                if (this.FindForm() is INavigator nav)
                    nav.ShowCasualRoom(isArcadeMode: true);
            });
            AddNavButton(pnlSidebar, "●  Hồ Sơ Kỳ Thủ", 290, isActive: false, () =>
            {
                if (this.FindForm() is INavigator nav)
                    nav.ShowProfile();
            });

            btnSavedMatches = AddNavButton(pnlSidebar, "▶  Ván Đang Dở (0)", 340, isActive: false, OpenSavedMatchesDialog);
            RefreshSavedMatchesButton();

            // Cụm nút âm thanh & nhạc nền đặt gọn dưới đáy thanh bên
            var pnlAudioControls = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 104,
                BackColor = Color.Transparent
            };
            pnlSidebar.Controls.Add(pnlAudioControls);

            btnSound = new Button
            {
                Text = GetSoundButtonText(),
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                Location = new Point(14, 6),
                Size = new Size(222, 40),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnSound, 16);
            btnSound.Click += (s, e) =>
            {
                AudioManager.ToggleSound();
                RefreshAudioButtons();
            };
            pnlAudioControls.Controls.Add(btnSound);

            btnMusic = new Button
            {
                Text = GetMusicButtonText(),
                Font = new Font("Segoe UI", 9.2f, FontStyle.Regular),
                Location = new Point(14, 52),
                Size = new Size(222, 40),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                UseCompatibleTextRendering = true,
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnMusic, 16);
            btnMusic.Click += (s, e) =>
            {
                AudioManager.ChangeMusicVolume();
                RefreshAudioButtons();
            };
            pnlAudioControls.Controls.Add(btnMusic);

            // 2. VÙNG NỘI DUNG CHÍNH BÊN PHẢI
            pnlContentArea = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(18, 14, 18, 14)
            };
            this.Controls.Add(pnlContentArea);
            pnlContentArea.BringToFront();

            // 2a. Banner thông tin người chơi phía trên
            var currentUser = _account;
            string fullName = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                ? currentUser.FullName
                : (currentUser?.Username ?? "Kỳ thủ CHESS GO");
            string handleText = currentUser != null ? $"@{currentUser.Username}" : "@guest_player";
            string nationality = currentUser?.Nationality ?? "Việt Nam";

            pnlPlayerBanner = new Panel
            {
                Height = 104,
                Tag = "card-high"
            };
            SetRoundedRegion(pnlPlayerBanner, 20);
            pnlPlayerBanner.Paint += (s, e) =>
            {
                using var borderPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.5f);
                e.Graphics.DrawRectangle(borderPen, 0, 0, pnlPlayerBanner.Width - 1, pnlPlayerBanner.Height - 1);
            };
            pnlContentArea.Controls.Add(pnlPlayerBanner);

            pnlAvatar = new Panel
            {
                Size = new Size(64, 64),
                Location = new Point(22, 20),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            pnlAvatar.MouseEnter += (s, e) =>
            {
                _avatarHovered = true;
                pnlAvatar.Invalidate();
            };
            pnlAvatar.MouseLeave += (s, e) =>
            {
                _avatarHovered = false;
                pnlAvatar.Invalidate();
            };
            pnlAvatar.Paint += (s, e) =>
            {
                bool isDark = (this.FindForm()?.BackColor.GetBrightness() ?? this.BackColor.GetBrightness()) < 0.5f;
                AvatarHelper.DrawAvatar(
                    e.Graphics,
                    new Rectangle(0, 0, pnlAvatar.Width, pnlAvatar.Height),
                    _account,
                    isDark);

                if (_avatarHovered)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var hoverPen = new Pen(Color.FromArgb(210, ThemeManager.Primary), 2.2f);
                    e.Graphics.DrawEllipse(hoverPen, 1, 1, pnlAvatar.Width - 3, pnlAvatar.Height - 3);
                }
            };
            pnlAvatar.Click += (s, e) =>
            {
                if (this.FindForm() is INavigator nav)
                    nav.ShowProfile();
            };
            pnlPlayerBanner.Controls.Add(pnlAvatar);

            lblPlayerName = new Label
            {
                UseMnemonic = false,
                Text = fullName,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Location = new Point(100, 9),
                Size = new Size(640, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true
            };
            pnlPlayerBanner.Controls.Add(lblPlayerName);

            lblUsernameHandle = new Label
            {
                Text = handleText,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Location = new Point(101, 41),
                Size = new Size(640, 24),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "muted"
            };
            pnlPlayerBanner.Controls.Add(lblUsernameHandle);

            lblBadges = new Label
            {
                Text = $"◈ {nationality}",
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(100, 67),
                Size = new Size(680, 26),
                TextAlign = ContentAlignment.MiddleLeft,
                UseCompatibleTextRendering = true,
                Tag = "primary"
            };
            pnlPlayerBanner.Controls.Add(lblBadges);

            btnLogout = new Button
            {
                Text = "Đăng xuất",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(130, 44),
                UseCompatibleTextRendering = true,
                Tag = "danger",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnLogout, 12);
            btnLogout.Click += (s, e) =>
            {
                if (this.FindForm() is INavigator nav)
                    nav.ShowLogin();
            };
            pnlPlayerBanner.Controls.Add(btnLogout);

            // 2b. Lưới 3 Thẻ Chế Độ Chơi (Đấu Luyện - Đấu Thường - Đấu Giải Trí)
            pnlCardsGrid = new Panel
            {
                Height = 720,
                BackColor = Color.Transparent
            };
            pnlContentArea.Controls.Add(pnlCardsGrid);

            this.ResumeLayout(false);
        }

        private static string GetSoundButtonText() =>
            AudioManager.IsMuted ? "🔇 Âm thanh: Tắt" : "🔊 Âm thanh: Bật";

        private static string GetMusicButtonText() =>
            AudioManager.MusicVolume > 0 ? $"♪ Nhạc: {AudioManager.MusicVolume}%" : "♪ Nhạc: Tắt";

        private void RefreshAudioButtons()
        {
            if (btnSound != null && !btnSound.IsDisposed)
                btnSound.Text = GetSoundButtonText();
            if (btnMusic != null && !btnMusic.IsDisposed)
                btnMusic.Text = GetMusicButtonText();
        }

        private void RefreshSavedMatchesButton()
        {
            _savedMatches = _saveLibrary.ListGames(_userSavesDirectory).ToList();
            if (btnSavedMatches != null && !btnSavedMatches.IsDisposed)
            {
                btnSavedMatches.Visible = _savedMatches.Count >= 1;
                btnSavedMatches.Text = $"▶  Ván Đang Dở ({_savedMatches.Count})";
            }
        }

        private void OpenSavedMatchesDialog()
        {
            RefreshSavedMatchesButton();
            if (_savedMatches.Count == 0) return;

            Form? parentForm = this.FindForm();
            bool isDark = parentForm != null && parentForm.BackColor.GetBrightness() < 0.5f;

            using var dialog = new SavedMatchesDialog(_saveLibrary, _userSavesDirectory, _savedMatches, isDark);
            DialogResult result = parentForm != null ? dialog.ShowDialog(parentForm) : dialog.ShowDialog();

            if (result == DialogResult.OK && dialog.SelectedMatch is SavedMatchSummary selected)
            {
                try
                {
                    var save = _saves.LoadGame(selected.FilePath);
                    GameSaveValidator.Validate(save);
                    if (this.FindForm() is INavigator nav)
                        nav.ShowGame(save.Config, save, selected.FilePath);
                }
                catch (SaveCorruptedException ex)
                {
                    ChessMessageBox.Show(this, ex.Message + "\nBạn có thể chọn ván khác hoặc bắt đầu ván mới.", "Không mở được ván đã lưu", ChessMsgType.Error);
                }
                return;
            }

            if (dialog.HasChanges)
                RefreshSavedMatchesButton();
        }

        private void RefreshPlayerBanner()
        {
            var currentUser = _account;

            if (lblPlayerName != null && !lblPlayerName.IsDisposed)
            {
                lblPlayerName.Text = currentUser != null && !string.IsNullOrWhiteSpace(currentUser.FullName)
                    ? currentUser.FullName
                    : (currentUser?.Username ?? "Kỳ thủ CHESS GO");
            }

            if (lblUsernameHandle != null && !lblUsernameHandle.IsDisposed)
            {
                lblUsernameHandle.Text = currentUser != null ? $"@{currentUser.Username}" : "@guest_player";
            }

            if (lblBadges != null && !lblBadges.IsDisposed)
            {
                string nationality = currentUser?.Nationality ?? "Việt Nam";
                lblBadges.Text = $"◈ {nationality}";
            }

            if (pnlAvatar != null && !pnlAvatar.IsDisposed)
            {
                pnlAvatar.Invalidate();
            }
        }

        private void LayoutDashboard()
        {
            if (pnlContentArea == null || pnlCardsGrid == null) return;
            if (this.ClientSize.Width < 300 || this.ClientSize.Height < 300) return;

            this.SuspendLayout();

            int marginX = 18;
            int rawW = Math.Max(880, pnlContentArea.ClientSize.Width - marginX * 2);
            int shellW = Math.Min(rawW, 1840);
            int shellX = marginX + (rawW - shellW) / 2;

            pnlPlayerBanner.Location = new Point(shellX, 14);
            pnlPlayerBanner.Width = shellW;

            if (btnLogout != null)
            {
                btnLogout.Location = new Point(pnlPlayerBanner.Width - btnLogout.Width - 22, 30);
            }

            int bottomLimit = Math.Max(620, pnlContentArea.ClientSize.Height - 18);
            int spaceBetween = Math.Max(480, bottomLimit - pnlPlayerBanner.Bottom - 16);
            int gridH = Math.Clamp((int)(spaceBetween * 0.96), 500, 920);
            int gridY = pnlPlayerBanner.Bottom + (bottomLimit - pnlPlayerBanner.Bottom - gridH) / 2;

            pnlCardsGrid.Location = new Point(shellX, gridY);
            pnlCardsGrid.Size = new Size(shellW, gridH);

            var targetSize = new Size(shellW, gridH);
            if (_lastCardsGridSize != targetSize)
            {
                _lastCardsGridSize = targetSize;
                RebuildModeCards(shellW, gridH);
                ThemeManager.ApplyTheme(pnlCardsGrid);
            }

            this.ResumeLayout(true);
        }

        private void RebuildModeCards(int totalWidth, int cardHeight)
        {
            pnlCardsGrid.SuspendLayout();
            pnlCardsGrid.Controls.Clear();
            _modeCards.Clear();
            _hoveredCardIndex = -1;

            int gap = 24;
            int cardW = (totalWidth - gap * 2) / 3;

            var card0 = CreateModeCard(
                index: 0, x: 0, width: cardW, height: cardHeight,
                tagBadge: "CỜ TIÊU CHUẨN VỚI 10 CẤP ĐỘ", iconSymbol: "♜", title: "ĐẤU LUYỆN",
                subtitle: "Luyện tập đỉnh cao cùng AI",
                btnText: "Chọn Cấp Độ →",
                onClick: () =>
                {
                    if (this.FindForm() is INavigator nav)
                        nav.ShowBotSelection();
                }
            );

            var card1 = CreateModeCard(
                index: 1, x: cardW + gap, width: cardW, height: cardHeight,
                tagBadge: "KỲ PHÙNG ĐỊCH THỦ", iconSymbol: "⚔", title: "ĐẤU THƯỜNG",
                subtitle: "So tài cờ vua cổ điển 2 người",
                btnText: "Vào Trận →",
                onClick: () =>
                {
                    if (this.FindForm() is INavigator nav)
                        nav.ShowCasualRoom(isArcadeMode: false);
                }
            );

            var card2 = CreateModeCard(
                index: 2, x: (cardW + gap) * 2, width: cardW, height: cardHeight,
                tagBadge: "52 THẺ CHIẾN THUẬT", iconSymbol: "♠", title: "ĐẤU GIẢI TRÍ",
                subtitle: "Biến hóa khôn lường với 52 thẻ bài",
                btnText: "Vào Sảnh Giải Trí →",
                onClick: () =>
                {
                    if (this.FindForm() is INavigator nav)
                        nav.ShowCasualRoom(isArcadeMode: true);
                }
            );

            _modeCards.AddRange(new[] { card0, card1, card2 });
            foreach (var item in _modeCards)
            {
                pnlCardsGrid.Controls.Add(item.Card);
            }

            pnlCardsGrid.ResumeLayout(true);
        }

        private ModeCardVisual CreateModeCard(
            int index, int x, int width, int height,
            string tagBadge, string iconSymbol, string title, string subtitle,
            string btnText, Action onClick)
        {
            const int restingOffset = 16;
            int restingHeight = height - restingOffset;

            var visual = new ModeCardVisual
            {
                Index = index,
                BaseX = x,
                CardWidth = width,
                FullHeight = height,
                IsHovered = false,
                IsDimmed = false
            };

            var card = new Panel
            {
                Location = new Point(x, restingOffset),
                Size = new Size(width, restingHeight),
                Tag = "card",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(card, 24);
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                if (visual.IsHovered)
                {
                    using var borderPen = new Pen(ThemeManager.Primary, 3.2f);
                    e.Graphics.DrawRectangle(borderPen, 1, 1, card.Width - 3, card.Height - 3);
                }
                else
                {
                    int alpha = visual.IsDimmed ? 35 : 70;
                    using var subtlePen = new Pen(Color.FromArgb(alpha, ThemeManager.Primary), 1.6f);
                    e.Graphics.DrawRectangle(subtlePen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            var lblBadge = new Label
            {
                Text = tagBadge,
                Font = new Font("Consolas", 11f, FontStyle.Bold),
                Location = new Point(16, 20),
                Size = new Size(width - 32, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted",
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblBadge);

            int btnHeight = 62;
            int btnTop = restingHeight - btnHeight - 24;

            int subHeight = 46;
            int subTop = btnTop - subHeight - 14;

            int titleHeight = 48;
            int titleTop = subTop - titleHeight - 4;

            int iconBoxTop = 60;
            int iconBoxH = Math.Max(156, titleTop - iconBoxTop - 18);

            var pnlIconBox = new Panel
            {
                Location = new Point(24, iconBoxTop),
                Size = new Size(width - 48, iconBoxH),
                Tag = "sidebar",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(pnlIconBox, 20);
            pnlIconBox.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                int minSide = Math.Min(pnlIconBox.Width, pnlIconBox.Height);
                int baseCircle = Math.Clamp((int)(minSide * 0.56), 116, 230);
                int circleSize = visual.IsHovered ? baseCircle + 16 : baseCircle;
                int cx = (pnlIconBox.Width - circleSize) / 2;
                int cy = (pnlIconBox.Height - circleSize) / 2;

                int fillAlpha = visual.IsHovered ? 46 : (visual.IsDimmed ? 14 : 26);
                int ringAlpha = visual.IsHovered ? 190 : (visual.IsDimmed ? 45 : 85);
                float ringWidth = visual.IsHovered ? 2.6f : 1.8f;

                using var circleBrush = new SolidBrush(Color.FromArgb(fillAlpha, ThemeManager.Primary));
                using var circlePen = new Pen(Color.FromArgb(ringAlpha, ThemeManager.Primary), ringWidth);
                e.Graphics.FillEllipse(circleBrush, cx, cy, circleSize, circleSize);
                e.Graphics.DrawEllipse(circlePen, cx, cy, circleSize, circleSize);

                float fontSize = Math.Clamp(circleSize * 0.45f, 44f, 102f);
                Color iconColor = visual.IsDimmed ? ThemeManager.TextMuted : ThemeManager.Primary;
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var brush = new SolidBrush(iconColor);
                using var font = new Font("Segoe UI Symbol", fontSize, FontStyle.Bold);
                e.Graphics.DrawString(iconSymbol, font, brush, new RectangleF(0, 0, pnlIconBox.Width, pnlIconBox.Height), sf);
            };
            card.Controls.Add(pnlIconBox);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 21f, FontStyle.Bold),
                Location = new Point(16, titleTop),
                Size = new Size(width - 32, titleHeight),
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblTitle);

            var lblSub = new Label
            {
                Text = subtitle,
                Font = new Font("Segoe UI", 12.5f),
                Location = new Point(18, subTop),
                Size = new Size(width - 36, subHeight),
                TextAlign = ContentAlignment.TopCenter,
                UseCompatibleTextRendering = true,
                Tag = "muted",
                Cursor = Cursors.Hand
            };
            card.Controls.Add(lblSub);

            var btnAction = new Button
            {
                Text = btnText,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                Location = new Point(24, btnTop),
                Size = new Size(width - 48, btnHeight),
                UseCompatibleTextRendering = true,
                Tag = null,
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btnAction, 16);
            btnAction.Click += (s, e) => onClick();
            card.Controls.Add(btnAction);

            visual.Card = card;
            visual.IconBox = pnlIconBox;
            visual.Badge = lblBadge;
            visual.Title = lblTitle;
            visual.Subtitle = lblSub;
            visual.ActionButton = btnAction;

            AttachHoverHandlers(card, index, onClick);
            return visual;
        }

        private void AttachHoverHandlers(Control root, int cardIndex, Action onClick)
        {
            void AttachRecursive(Control ctrl)
            {
                ctrl.MouseEnter += (s, e) => SetHoveredCard(cardIndex);
                ctrl.MouseLeave += (s, e) =>
                {
                    if (_hoveredCardIndex == cardIndex && !IsCursorInsideCard(cardIndex))
                    {
                        SetHoveredCard(-1);
                    }
                };

                if (ctrl is not Button)
                {
                    ctrl.Click += (s, e) => onClick();
                }

                foreach (Control child in ctrl.Controls)
                {
                    AttachRecursive(child);
                }
            }

            AttachRecursive(root);
        }

        private bool IsCursorInsideCard(int cardIndex)
        {
            if (cardIndex < 0 || cardIndex >= _modeCards.Count) return false;
            var card = _modeCards[cardIndex].Card;
            if (!card.IsHandleCreated) return false;
            Point localPos = card.PointToClient(Cursor.Position);
            return card.ClientRectangle.Contains(localPos);
        }

        private void SetHoveredCard(int hoveredIndex)
        {
            if (_hoveredCardIndex == hoveredIndex) return;
            _hoveredCardIndex = hoveredIndex;

            const int restingOffset = 16;
            bool anyHovered = hoveredIndex >= 0;

            pnlCardsGrid.SuspendLayout();

            foreach (var item in _modeCards)
            {
                bool isHovered = item.Index == hoveredIndex;
                bool isDimmed = anyHovered && !isHovered;

                if (item.IsHovered == isHovered && item.IsDimmed == isDimmed)
                    continue;

                item.IsHovered = isHovered;
                item.IsDimmed = isDimmed;

                int targetTop = isHovered ? 0 : restingOffset;
                int targetHeight = isHovered ? item.FullHeight : item.FullHeight - restingOffset;

                item.Card.Bounds = new Rectangle(item.BaseX, targetTop, item.CardWidth, targetHeight);
                item.Card.Tag = isHovered ? "card-high" : "card";
                item.Badge.Tag = isHovered ? "primary" : "muted";
                item.Title.Tag = isHovered ? "primary" : (isDimmed ? "muted" : null);

                int btnHeight = 62;
                int btnTop = targetHeight - btnHeight - 24;
                int subHeight = 46;
                int subTop = btnTop - subHeight - 14;
                int titleHeight = 48;
                int titleTop = subTop - titleHeight - 4;
                int iconBoxTop = 60;
                int iconBoxH = Math.Max(156, titleTop - iconBoxTop - 18);

                item.IconBox.Height = iconBoxH;
                item.Title.Top = titleTop;
                item.Subtitle.Top = subTop;
                item.ActionButton.Top = btnTop;

                ThemeManager.ApplyTheme(item.Card);
                item.Card.Invalidate();
                item.IconBox.Invalidate();
            }

            pnlCardsGrid.ResumeLayout(true);
        }

        private Button AddNavButton(Panel parent, string text, int top, bool isActive, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9.5f, isActive ? FontStyle.Bold : FontStyle.Regular),
                Location = new Point(14, top),
                Size = new Size(222, 42),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                UseCompatibleTextRendering = true,
                Tag = isActive ? null : "nav",
                Cursor = Cursors.Hand
            };
            SetRoundedRegion(btn, 16);
            btn.Click += (s, e) => onClick();
            parent.Controls.Add(btn);
            return btn;
        }

        private void LobbyView_Load(object sender, EventArgs e)
        {
        }
    }
}