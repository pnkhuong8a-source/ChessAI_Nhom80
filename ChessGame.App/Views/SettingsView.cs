using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public partial class SettingsView : UserControl
    {
        private readonly UserControl _returnView;

        private Panel pnlHeader = null!;
        private Panel pnlLeftAudio = null!;
        private Panel pnlRightVisuals = null!;
        private Panel pnlBottomBar = null!;

        private TrackBar trkMaster = null!;
        private Label lblMasterVal = null!;
        private TrackBar trkBgm = null!;
        private Label lblBgmVal = null!;

        private string _selectedSoundPack = "Gỗ Cổ Điển";
        private readonly Button[] _soundButtons = new Button[4];

        private string _selectedBoardTheme = "Gỗ Sồi Trắng";
        private readonly Panel[] _themeCards = new Panel[4];
        private Panel pnlMiniPreview = null!;

        private string _selectedPieceSet = "Neo Classic";
        private readonly Button[] _pieceButtons = new Button[4];

        private CheckBox chkCheckAlert = null!;
        private CheckBox chkLowTime = null!;
        private CheckBox chkCapture = null!;
        private CheckBox chkResultSound = null!;

        private CheckBox chkCoords = null!;
        private CheckBox chkLastMove = null!;
        private CheckBox chkHints = null!;
        private CheckBox chkAutoFlip = null!;
        private CheckBox chkDarkTheme = null!;

        public SettingsView(UserControl? returnView = null)
        {
            _returnView = returnView ?? new LobbyView();
            InitializeComponent();
            this.DoubleBuffered = true;
            BuildSettingsUI();

            this.Resize += (s, e) => LayoutUI();
            LayoutUI();
        }

        private void BuildSettingsUI()
        {
            // 1. HEADER BAR
            pnlHeader = new Panel
            {
                Height = 56,
                Tag = "card"
            };
            pnlHeader.Paint += (s, e) => ApplyRoundedCorners(pnlHeader, 16);
            this.Controls.Add(pnlHeader);

            var btnBack = new Button
            {
                Text = "← QUAY LẠI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(125, 36),
                Location = new Point(14, 10),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnBack.Paint += (s, e) => ApplyRoundedCorners(btnBack, 12);
            btnBack.Click += (s, e) => GoBack();
            pnlHeader.Controls.Add(btnBack);

            var lblTitle = new Label
            {
                Text = "CÀI ĐẶT TRÒ CHƠI   •   CHESS GO v3.4",
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                Location = new Point(155, 14),
                AutoSize = true
            };
            pnlHeader.Controls.Add(lblTitle);

            var lblCloudStatus = new Label
            {
                Name = "lblCloudStatus",
                Text = "● CẤU HÌNH TỰ ĐỘNG ĐỒNG BỘ",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlHeader.Controls.Add(lblCloudStatus);

            // 2. CỘT TRÁI: CÀI ĐẶT ÂM THANH
            pnlLeftAudio = new Panel
            {
                Tag = "card"
            };
            pnlLeftAudio.Paint += (s, e) => ApplyRoundedCorners(pnlLeftAudio, 18);
            this.Controls.Add(pnlLeftAudio);

            BuildAudioColumn();

            // 3. CỘT PHẢI: CÀI ĐẶT BÀN CỜ & QUÂN CỜ
            pnlRightVisuals = new Panel
            {
                Tag = "card"
            };
            pnlRightVisuals.Paint += (s, e) => ApplyRoundedCorners(pnlRightVisuals, 18);
            this.Controls.Add(pnlRightVisuals);

            BuildVisualsColumn();

            // 4. THANH HÀNH ĐỘNG DƯỚI ĐÁY
            pnlBottomBar = new Panel
            {
                Height = 54,
                Tag = "card"
            };
            pnlBottomBar.Paint += (s, e) => ApplyRoundedCorners(pnlBottomBar, 16);
            this.Controls.Add(pnlBottomBar);

            var lblInfo = new Label
            {
                Text = "ℹ Cài đặt sẽ tự động lưu vào cấu hình kỳ thủ trên máy.",
                Font = new Font("Segoe UI", 9f),
                Location = new Point(18, 17),
                AutoSize = true,
                Tag = "muted"
            };
            pnlBottomBar.Controls.Add(lblInfo);

            var btnReset = new Button
            {
                Name = "btnReset",
                Text = "Khôi phục mặc định",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(165, 36),
                Tag = "nav",
                Cursor = Cursors.Hand
            };
            btnReset.Paint += (s, e) => ApplyRoundedCorners(btnReset, 12);
            btnReset.Click += (s, e) => ResetDefaults();
            pnlBottomBar.Controls.Add(btnReset);

            var btnSave = new Button
            {
                Name = "btnSave",
                Text = "💾 LƯU THAY ĐỔI",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Size = new Size(175, 36),
                Cursor = Cursors.Hand
            };
            btnSave.Paint += (s, e) => ApplyRoundedCorners(btnSave, 12);
            btnSave.Click += (s, e) =>
            {
                AudioManager.IsMuted = trkMaster.Value == 0;
                MessageBox.Show("Đã lưu cấu hình âm thanh và giao diện bàn cờ!", "CHESS GO");
                GoBack();
            };
            pnlBottomBar.Controls.Add(btnSave);
        }

        private void BuildAudioColumn()
        {
            var lblHeader = new Label
            {
                Text = "🎵  Cài Đặt Âm Thanh",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(20, 16),
                AutoSize = true
            };
            pnlLeftAudio.Controls.Add(lblHeader);

            var lblVer = new Label
            {
                Name = "lblAudioVer",
                Text = "Audio v2.8",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlLeftAudio.Controls.Add(lblVer);

            // Master Volume Box
            var pnlMaster = new Panel
            {
                Name = "pnlMaster",
                Location = new Point(20, 50),
                Height = 76,
                Tag = "sidebar"
            };
            pnlMaster.Paint += (s, e) => ApplyRoundedCorners(pnlMaster, 14);
            pnlLeftAudio.Controls.Add(pnlMaster);

            var lblMaster = new Label
            {
                Text = "🔊 Âm lượng tổng thể (Master Volume)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(14, 10),
                AutoSize = true
            };
            pnlMaster.Controls.Add(lblMaster);

            lblMasterVal = new Label
            {
                Name = "lblMasterVal",
                Text = AudioManager.IsMuted ? "0%" : "80%",
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlMaster.Controls.Add(lblMasterVal);

            trkMaster = new TrackBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = AudioManager.IsMuted ? 0 : 80,
                TickStyle = TickStyle.None,
                Location = new Point(12, 36),
                Height = 30
            };
            trkMaster.ValueChanged += (s, e) =>
            {
                lblMasterVal.Text = $"{trkMaster.Value}%";
                AudioManager.IsMuted = trkMaster.Value == 0;
            };
            pnlMaster.Controls.Add(trkMaster);

            // Soundpack Selector (2x2)
            var lblPack = new Label
            {
                Text = "Gói âm thanh nước cờ (Move Sounds)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(20, 136),
                AutoSize = true
            };
            pnlLeftAudio.Controls.Add(lblPack);

            string[] packs = { "🌲 Gỗ Cổ Điển", "💎 Đá Marble", "⚡ Điện tử (Modern)", "🔇 Tắt tiếng" };
            for (int i = 0; i < 4; i++)
            {
                string pName = packs[i];
                var btn = new Button
                {
                    Text = pName,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Height = 34,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 0, 0),
                    Cursor = Cursors.Hand
                };
                btn.Paint += (s, e) => ApplyRoundedCorners(btn, 10);
                btn.Click += (s, e) =>
                {
                    _selectedSoundPack = pName;
                    if (pName.Contains("Tắt")) trkMaster.Value = 0;
                    else if (trkMaster.Value == 0) trkMaster.Value = 80;
                    UpdateSoundPackVisual();
                };
                _soundButtons[i] = btn;
                pnlLeftAudio.Controls.Add(btn);
            }
            UpdateSoundPackVisual();

            // Switches Collection
            chkCheckAlert = CreateToggleCheck("🔔 Tiếng chuông khi Chiếu tướng (Check)", 246, true);
            chkLowTime = CreateToggleCheck("⏱ Cảnh báo đồng hồ sắp hết (<30s)", 276, true);
            chkCapture = CreateToggleCheck("⚔ Âm thanh khi Ăn quân (Capture Sound)", 306, true);
            chkResultSound = CreateToggleCheck("🏅 Âm thanh Thắng / Thua trận", 336, true);

            pnlLeftAudio.Controls.Add(chkCheckAlert);
            pnlLeftAudio.Controls.Add(chkLowTime);
            pnlLeftAudio.Controls.Add(chkCapture);
            pnlLeftAudio.Controls.Add(chkResultSound);

            // BGM Ambient Box
            var pnlBgm = new Panel
            {
                Name = "pnlBgm",
                Location = new Point(20, 372),
                Height = 76,
                Tag = "sidebar"
            };
            pnlBgm.Paint += (s, e) => ApplyRoundedCorners(pnlBgm, 14);
            pnlLeftAudio.Controls.Add(pnlBgm);

            var lblBgm = new Label
            {
                Text = "📻 Nhạc nền phòng đấu (Lofi Chess Focus)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(14, 10),
                AutoSize = true
            };
            pnlBgm.Controls.Add(lblBgm);

            lblBgmVal = new Label
            {
                Name = "lblBgmVal",
                Text = "40%",
                Font = new Font("Consolas", 9.5f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlBgm.Controls.Add(lblBgmVal);

            trkBgm = new TrackBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = 40,
                TickStyle = TickStyle.None,
                Location = new Point(12, 36),
                Height = 30
            };
            trkBgm.ValueChanged += (s, e) => lblBgmVal.Text = $"{trkBgm.Value}%";
            pnlBgm.Controls.Add(trkBgm);
        }

        private void BuildVisualsColumn()
        {
            var lblHeader = new Label
            {
                Text = "🎨  Cài Đặt Bàn Cờ & Quân Cờ",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(20, 16),
                AutoSize = true
            };
            pnlRightVisuals.Controls.Add(lblHeader);

            var lblVisVer = new Label
            {
                Name = "lblVisVer",
                Text = "Visuals 4K",
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                AutoSize = true,
                Tag = "primary"
            };
            pnlRightVisuals.Controls.Add(lblVisVer);

            var lblThemeTitle = new Label
            {
                Text = "Bộ chủ đề Bàn Cờ (Board Themes)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(20, 48),
                AutoSize = true
            };
            pnlRightVisuals.Controls.Add(lblThemeTitle);

            var themes = new (string Name, Color LightSq, Color DarkSq)[]
            {
                ("Gỗ Sồi Trắng", ColorTranslator.FromHtml("#FFF8F0"), ColorTranslator.FromHtml("#D4AF37")),
                ("Gỗ Óc Chó", ColorTranslator.FromHtml("#F0E6D2"), ColorTranslator.FromHtml("#B88B4A")),
                ("Xanh FIDE", ColorTranslator.FromHtml("#FFFFFE"), ColorTranslator.FromHtml("#779952")),
                ("Đá Tối Giản", ColorTranslator.FromHtml("#FFFFFF"), ColorTranslator.FromHtml("#8CA2AD"))
            };

            for (int i = 0; i < 4; i++)
            {
                var t = themes[i];
                var card = new Panel
                {
                    Height = 86,
                    Cursor = Cursors.Hand,
                    Tag = "sidebar"
                };
                card.Paint += (s, e) =>
                {
                    ApplyRoundedCorners(card, 12);
                    int sq = 16;
                    int startX = (card.Width - sq * 3) / 2;
                    for (int r = 0; r < 3; r++)
                    {
                        for (int c = 0; c < 3; c++)
                        {
                            using var b = new SolidBrush((r + c) % 2 == 0 ? t.LightSq : t.DarkSq);
                            e.Graphics.FillRectangle(b, startX + c * sq, 8 + r * sq, sq, sq);
                        }
                    }
                    if (_selectedBoardTheme == t.Name)
                    {
                        using var pen = new Pen(ThemeManager.Primary, 2.5f);
                        e.Graphics.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);
                    }
                };

                var lblTName = new Label
                {
                    Text = t.Name,
                    Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                    Dock = DockStyle.Bottom,
                    Height = 22,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                card.Controls.Add(lblTName);

                void SelectTheme(object? s, EventArgs e)
                {
                    _selectedBoardTheme = t.Name;
                    foreach (var cPanel in _themeCards) cPanel.Invalidate();
                    pnlMiniPreview?.Invalidate();
                }

                card.Click += SelectTheme;
                lblTName.Click += SelectTheme;

                _themeCards[i] = card;
                pnlRightVisuals.Controls.Add(card);
            }

            // Piece Sets Selector (2x2)
            var lblPieces = new Label
            {
                Text = "Chọn kiểu Quân Cờ (Piece Sets)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(20, 168),
                AutoSize = true
            };
            pnlRightVisuals.Controls.Add(lblPieces);

            string[] pieces = { "♞ Neo Classic", "♛ Staunton Chuẩn", "♜ Minimalist Vector", "♚ Gỗ Khắc Tinh Xảo" };
            for (int i = 0; i < 4; i++)
            {
                string pieceName = pieces[i];
                var btn = new Button
                {
                    Text = pieceName,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    Height = 34,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 0, 0),
                    Cursor = Cursors.Hand
                };
                btn.Paint += (s, e) => ApplyRoundedCorners(btn, 10);
                btn.Click += (s, e) =>
                {
                    _selectedPieceSet = pieceName;
                    UpdatePieceSetVisual();
                };
                _pieceButtons[i] = btn;
                pnlRightVisuals.Controls.Add(btn);
            }
            UpdatePieceSetVisual();

            // Display Toggles + Mini Live Board Preview
            chkCoords = CreateToggleCheck("Hiển thị tọa độ hàng & cột (1-8, a-h)", 276, true);
            chkLastMove = CreateToggleCheck("Đánh dấu nước đi vừa đi (Last Move)", 306, true);
            chkHints = CreateToggleCheck("Chấm tròn gợi ý nước đi hợp lệ", 336, true);
            chkAutoFlip = CreateToggleCheck("Tự động xoay bàn cờ theo phe", 366, false);
            chkDarkTheme = CreateToggleCheck("Chế độ Tối toàn ứng dụng (Dark Mode)", 396, ThemeManager.IsDarkMode);
            chkDarkTheme.CheckedChanged += (s, e) =>
            {
                if (ThemeManager.IsDarkMode != chkDarkTheme.Checked)
                {
                    ThemeManager.IsDarkMode = chkDarkTheme.Checked;
                    ThemeManager.ApplyTheme(this.FindForm() ?? (Control)this);
                }
            };

            pnlRightVisuals.Controls.Add(chkCoords);
            pnlRightVisuals.Controls.Add(chkLastMove);
            pnlRightVisuals.Controls.Add(chkHints);
            pnlRightVisuals.Controls.Add(chkAutoFlip);
            pnlRightVisuals.Controls.Add(chkDarkTheme);

            // Mini Board Preview 4x4 góc dưới phải
            pnlMiniPreview = new Panel
            {
                Name = "pnlMiniPreview",
                Size = new Size(108, 108),
                Tag = "sidebar"
            };
            pnlMiniPreview.Paint += (s, e) =>
            {
                ApplyRoundedCorners(pnlMiniPreview, 12);
                var (light, dark) = GetSelectedBoardColors();
                int sq = 23;
                int offset = 8;
                string[,] sample =
                {
                    { "♜", "♞", "♝", "♛" },
                    { "", "", "●", "" },
                    { "", "", "", "" },
                    { "♖", "♘", "♗", "♔" }
                };
                using var font = new Font("Segoe UI Symbol", 11f, FontStyle.Bold);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                for (int r = 0; r < 4; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        var rect = new Rectangle(offset + c * sq, offset + r * sq, sq, sq);
                        using var b = new SolidBrush((r + c) % 2 == 0 ? light : dark);
                        e.Graphics.FillRectangle(b, rect);
                        if (!string.IsNullOrEmpty(sample[r, c]))
                        {
                            using var tb = new SolidBrush(r == 3 ? ThemeManager.Primary : Color.FromArgb(31, 27, 19));
                            e.Graphics.DrawString(sample[r, c], font, tb, rect, sf);
                        }
                    }
                }
            };
            pnlRightVisuals.Controls.Add(pnlMiniPreview);
        }

        private (Color Light, Color Dark) GetSelectedBoardColors()
        {
            return _selectedBoardTheme switch
            {
                "Gỗ Óc Chó" => (ColorTranslator.FromHtml("#F0E6D2"), ColorTranslator.FromHtml("#B88B4A")),
                "Xanh FIDE" => (ColorTranslator.FromHtml("#FFFFFE"), ColorTranslator.FromHtml("#779952")),
                "Đá Tối Giản" => (ColorTranslator.FromHtml("#FFFFFF"), ColorTranslator.FromHtml("#8CA2AD")),
                _ => (ColorTranslator.FromHtml("#FFF8F0"), ColorTranslator.FromHtml("#D4AF37"))
            };
        }

        private void LayoutUI()
        {
            if (pnlHeader == null || pnlLeftAudio == null || pnlRightVisuals == null || pnlBottomBar == null) return;

            int marginX = 24;
            int contentW = Math.Max(960, this.ClientSize.Width - marginX * 2);

            pnlHeader.Location = new Point(marginX, 10);
            pnlHeader.Width = contentW;
            var lblCloud = pnlHeader.Controls["lblCloudStatus"];
            if (lblCloud != null)
                lblCloud.Location = new Point(contentW - lblCloud.Width - 18, 20);

            pnlBottomBar.Location = new Point(marginX, Math.Max(555, this.ClientSize.Height - 66));
            pnlBottomBar.Width = contentW;
            var btnSave = pnlBottomBar.Controls["btnSave"];
            var btnReset = pnlBottomBar.Controls["btnReset"];
            if (btnSave != null) btnSave.Location = new Point(contentW - btnSave.Width - 16, 9);
            if (btnReset != null && btnSave != null) btnReset.Location = new Point(btnSave.Left - btnReset.Width - 10, 9);

            int colsTop = pnlHeader.Bottom + 12;
            int colsH = Math.Max(460, pnlBottomBar.Top - colsTop - 12);
            int gap = 18;
            int colW = (contentW - gap) / 2;

            pnlLeftAudio.Location = new Point(marginX, colsTop);
            pnlLeftAudio.Size = new Size(colW, colsH);

            pnlRightVisuals.Location = new Point(marginX + colW + gap, colsTop);
            pnlRightVisuals.Size = new Size(colW, colsH);

            // Căn chỉnh bên trong cột Trái
            var lblAudioVer = pnlLeftAudio.Controls["lblAudioVer"];
            if (lblAudioVer != null) lblAudioVer.Location = new Point(colW - lblAudioVer.Width - 20, 20);

            var pnlMaster = pnlLeftAudio.Controls["pnlMaster"];
            if (pnlMaster != null)
            {
                pnlMaster.Width = colW - 40;
                lblMasterVal.Location = new Point(pnlMaster.Width - lblMasterVal.Width - 14, 10);
                trkMaster.Width = pnlMaster.Width - 24;
            }

            int btn2W = (colW - 40 - 10) / 2;
            for (int i = 0; i < 4; i++)
            {
                int r = i / 2;
                int c = i % 2;
                _soundButtons[i].Location = new Point(20 + c * (btn2W + 10), 160 + r * 40);
                _soundButtons[i].Width = btn2W;
            }

            var pnlBgm = pnlLeftAudio.Controls["pnlBgm"];
            if (pnlBgm != null)
            {
                pnlBgm.Width = colW - 40;
                lblBgmVal.Location = new Point(pnlBgm.Width - lblBgmVal.Width - 14, 10);
                trkBgm.Width = pnlBgm.Width - 24;
            }

            // Căn chỉnh bên trong cột Phải
            var lblVisVer = pnlRightVisuals.Controls["lblVisVer"];
            if (lblVisVer != null) lblVisVer.Location = new Point(colW - lblVisVer.Width - 20, 20);

            int themeGap = 8;
            int themeW = (colW - 40 - themeGap * 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                _themeCards[i].Location = new Point(20 + i * (themeW + themeGap), 72);
                _themeCards[i].Width = themeW;
            }

            for (int i = 0; i < 4; i++)
            {
                int r = i / 2;
                int c = i % 2;
                _pieceButtons[i].Location = new Point(20 + c * (btn2W + 10), 192 + r * 40);
                _pieceButtons[i].Width = btn2W;
            }

            pnlMiniPreview.Location = new Point(colW - pnlMiniPreview.Width - 20, 300);
        }

        private CheckBox CreateToggleCheck(string text, int top, bool isChecked)
        {
            return new CheckBox
            {
                Text = text,
                Checked = isChecked,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(22, top),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
        }

        private void UpdateSoundPackVisual()
        {
            for (int i = 0; i < _soundButtons.Length; i++)
            {
                bool active = _soundButtons[i].Text.Contains(_selectedSoundPack) ||
                              (_selectedSoundPack.Contains("Gỗ") && i == 0);
                _soundButtons[i].Tag = active ? null : "nav";
            }
            ThemeManager.ApplyTheme(this);
        }

        private void UpdatePieceSetVisual()
        {
            for (int i = 0; i < _pieceButtons.Length; i++)
            {
                bool active = _pieceButtons[i].Text.Contains(_selectedPieceSet) ||
                              (_selectedPieceSet.Contains("Neo") && i == 0);
                _pieceButtons[i].Tag = active ? null : "nav";
            }
            ThemeManager.ApplyTheme(this);
        }

        private void ResetDefaults()
        {
            trkMaster.Value = 80;
            trkBgm.Value = 40;
            _selectedSoundPack = "Gỗ Cổ Điển";
            _selectedBoardTheme = "Gỗ Sồi Trắng";
            _selectedPieceSet = "Neo Classic";
            chkCheckAlert.Checked = true;
            chkLowTime.Checked = true;
            chkCapture.Checked = true;
            chkResultSound.Checked = true;
            chkCoords.Checked = true;
            chkLastMove.Checked = true;
            chkHints.Checked = true;
            chkAutoFlip.Checked = false;

            UpdateSoundPackVisual();
            UpdatePieceSetVisual();
            foreach (var c in _themeCards) c.Invalidate();
            pnlMiniPreview.Invalidate();
        }

        private void GoBack()
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.NavigateTo(_returnView);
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