using ChessGame.Core.Helpers;
using ChessGame.Core.Models;
using ChessGame.App.Navigation;
using ChessGame.App.UI;
using ChessGame.App.Services;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    internal static class AvatarHelper
    {
        private static readonly (string Id, string Label, string Symbol)[] Presets =
        {
            ("pawn",   "Tốt",   "♟"),
            ("knight", "Mã",    "♞"),
            ("bishop", "Tượng", "♝"),
            ("rook",   "Xe",    "♜"),
            ("queen",  "Hậu",   "♛"),
            ("king",   "Vua",   "♚")
        };

        private static readonly Dictionary<string, (DateTime WriteTime, Image Img)> _imageCache = new();

        public static void DrawAvatar(Graphics g, Rectangle bounds, UserAccountRecord? account, bool isDark)
        {
            if (bounds.Width <= 4 || bounds.Height <= 4) return;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            string avatarId = string.IsNullOrWhiteSpace(account?.AvatarId) ? "knight" : account.AvatarId;
            Color ringColor = ThemeManager.Primary;
            Color innerBg = isDark
                ? ColorTranslator.FromHtml("#2E2921")
                : ColorTranslator.FromHtml("#EAE2D3");

            // Vòng tròn viền ngoài và nền trong
            Rectangle outerRect = new Rectangle(bounds.X + 1, bounds.Y + 1, bounds.Width - 3, bounds.Height - 3);
            int inset = Math.Max(4, bounds.Width / 16);
            Rectangle innerRect = new Rectangle(
                outerRect.X + inset,
                outerRect.Y + inset,
                outerRect.Width - inset * 2,
                outerRect.Height - inset * 2);

            using (var outerFill = new SolidBrush(Color.FromArgb(28, ringColor)))
            using (var outerPen = new Pen(ringColor, Math.Max(1.8f, bounds.Width / 42f)))
            {
                g.FillEllipse(outerFill, outerRect);
                g.DrawEllipse(outerPen, outerRect);
            }

            using (var innerFill = new SolidBrush(innerBg))
            {
                g.FillEllipse(innerFill, innerRect);
            }

            // Nếu là ảnh người dùng tải lên
            if (avatarId.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
            {
                string fileName = avatarId.Substring("custom:".Length);
                Image? customImg = LoadCustomAvatar(fileName);
                if (customImg != null)
                {
                    GraphicsState state = g.Save();
                    using (var clipPath = new GraphicsPath())
                    {
                        clipPath.AddEllipse(innerRect);
                        g.SetClip(clipPath);
                        DrawCoverImage(g, innerRect, customImg);
                    }
                    g.Restore(state);

                    using var innerPen = new Pen(Color.FromArgb(140, ringColor), 1.4f);
                    g.DrawEllipse(innerPen, innerRect);
                    return;
                }
            }

            // Vẽ biểu tượng quân cờ mặc định
            string symbol = GetSymbol(avatarId);
            float fontSize = Math.Max(14f, innerRect.Width * 0.48f);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var glyphBrush = new SolidBrush(ringColor);
            using var glyphFont = new Font("Segoe UI Symbol", fontSize, FontStyle.Bold);
            using var innerBorderPen = new Pen(Color.FromArgb(120, ringColor), 1.2f);

            g.DrawEllipse(innerBorderPen, innerRect);
            g.DrawString(symbol, glyphFont, glyphBrush, innerRect, sf);
        }

        public static bool ShowAvatarPicker(Control? owner, UserAccountRecord account)
        {
            Form? parentForm = owner?.FindForm();
            bool isDark = parentForm != null && parentForm.BackColor.GetBrightness() < 0.5f;

            using var dialog = new AvatarPickerDialog(account, isDark);
            DialogResult result = parentForm != null
                ? dialog.ShowDialog(parentForm)
                : dialog.ShowDialog();

            if (result == DialogResult.OK)
            {
                account.AvatarId = dialog.SelectedAvatarId;
                AppServices.Accounts.UpdateAccount(account);
                return true;
            }
            return false;
        }

        private static string GetSymbol(string avatarId)
        {
            foreach (var p in Presets)
            {
                if (p.Id.Equals(avatarId, StringComparison.OrdinalIgnoreCase))
                    return p.Symbol;
            }
            return "♞";
        }

        private static Image? LoadCustomAvatar(string fileName)
        {
            string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Avatars", fileName);
            if (!File.Exists(fullPath)) return null;

            try
            {
                DateTime lastWrite = File.GetLastWriteTimeUtc(fullPath);
                if (_imageCache.TryGetValue(fullPath, out var cached) && cached.WriteTime == lastWrite)
                {
                    return cached.Img;
                }

                byte[] bytes = File.ReadAllBytes(fullPath);
                using var ms = new MemoryStream(bytes);
                Image img = Image.FromStream(ms);
                _imageCache[fullPath] = (lastWrite, img);
                return img;
            }
            catch
            {
                return null;
            }
        }

        private static void DrawCoverImage(Graphics g, Rectangle bounds, Image img)
        {
            float scale = Math.Max((float)bounds.Width / img.Width, (float)bounds.Height / img.Height);
            int w = (int)Math.Ceiling(img.Width * scale);
            int h = (int)Math.Ceiling(img.Height * scale);
            int x = bounds.X + (bounds.Width - w) / 2;
            int y = bounds.Y + (bounds.Height - h) / 2;
            g.DrawImage(img, new Rectangle(x, y, w, h));
        }

        private sealed class AvatarPickerDialog : Form
        {
            private readonly UserAccountRecord _account;
            private readonly bool _isDark;
            private readonly Color _bgColor;
            private readonly Color _cardColor;
            private readonly Color _titleColor;
            private readonly Color _mutedColor;
            private Panel _pnlPreview = null!;

            public string SelectedAvatarId { get; private set; }

            public AvatarPickerDialog(UserAccountRecord account, bool isDark)
            {
                _account = account;
                _isDark = isDark;
                SelectedAvatarId = string.IsNullOrWhiteSpace(account.AvatarId) ? "knight" : account.AvatarId;

                _bgColor = isDark ? ColorTranslator.FromHtml("#23201B") : ColorTranslator.FromHtml("#F4EFE6");
                _cardColor = isDark ? ColorTranslator.FromHtml("#2E2921") : ColorTranslator.FromHtml("#EAE2D3");
                _titleColor = isDark ? ColorTranslator.FromHtml("#F5EFE6") : ColorTranslator.FromHtml("#2B2317");
                _mutedColor = isDark ? ColorTranslator.FromHtml("#C8BFA8") : ColorTranslator.FromHtml("#6B5E49");

                this.FormBorderStyle = FormBorderStyle.None;
                this.StartPosition = FormStartPosition.CenterParent;
                this.ClientSize = new Size(620, 560);
                this.BackColor = _bgColor;
                this.DoubleBuffered = true;
                this.ShowInTaskbar = false;

                BuildUI();
                ApplyRoundedRegion(this, 24);
            }

            private void BuildUI()
            {
                var lblTitle = new Label
                {
                    Text = "CHỌN AVATAR KỲ THỦ",
                    Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                    ForeColor = _titleColor,
                    Location = new Point(30, 26),
                    Size = new Size(560, 36),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                this.Controls.Add(lblTitle);

                // Vòng tròn xem trước Avatar hiện tại
                _pnlPreview = new Panel
                {
                    Size = new Size(116, 116),
                    Location = new Point((this.ClientSize.Width - 116) / 2, 72),
                    BackColor = Color.Transparent
                };
                _pnlPreview.Paint += (s, e) =>
                {
                    var temp = new UserAccountRecord { AvatarId = SelectedAvatarId };
                    DrawAvatar(e.Graphics, new Rectangle(0, 0, _pnlPreview.Width, _pnlPreview.Height), temp, _isDark);
                };
                this.Controls.Add(_pnlPreview);

                // Lưới 6 quân cờ mặc định (3 cột x 2 hàng)
                int startX = 48;
                int startY = 206;
                int cellW = 166;
                int cellH = 84;
                int gapX = 13;
                int gapY = 12;

                for (int i = 0; i < Presets.Length; i++)
                {
                    var preset = Presets[i];
                    int col = i % 3;
                    int row = i / 3;

                    var pnlItem = new Panel
                    {
                        Location = new Point(startX + col * (cellW + gapX), startY + row * (cellH + gapY)),
                        Size = new Size(cellW, cellH),
                        BackColor = _cardColor,
                        Cursor = Cursors.Hand
                    };
                    ApplyRoundedRegion(pnlItem, 14);

                    pnlItem.Paint += (s, e) =>
                    {
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        bool active = SelectedAvatarId.Equals(preset.Id, StringComparison.OrdinalIgnoreCase);

                        if (active)
                        {
                            using var pen = new Pen(ThemeManager.Primary, 2.5f);
                            e.Graphics.DrawRectangle(pen, 1, 1, pnlItem.Width - 3, pnlItem.Height - 3);
                        }

                        using var symFont = new Font("Segoe UI Symbol", 22f, FontStyle.Bold);
                        using var txtFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                        using var symBrush = new SolidBrush(ThemeManager.Primary);
                        using var txtBrush = new SolidBrush(active ? _titleColor : _mutedColor);
                        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                        e.Graphics.DrawString(preset.Symbol, symFont, symBrush, new RectangleF(0, 8, pnlItem.Width, 42), sf);
                        e.Graphics.DrawString(preset.Label, txtFont, txtBrush, new RectangleF(0, 50, pnlItem.Width, 26), sf);
                    };

                    pnlItem.Click += (s, e) =>
                    {
                        SelectedAvatarId = preset.Id;
                        _pnlPreview.Invalidate();
                        this.Invalidate(true);
                    };

                    this.Controls.Add(pnlItem);
                }

                // Nút tải ảnh cá nhân từ máy
                var btnUpload = new Button
                {
                    Text = "📁  Tải ảnh từ máy tính...",
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    ForeColor = _titleColor,
                    BackColor = _cardColor,
                    FlatStyle = FlatStyle.Flat,
                    Location = new Point(48, 404),
                    Size = new Size(524, 48),
                    Cursor = Cursors.Hand
                };
                btnUpload.FlatAppearance.BorderSize = 0;
                ApplyRoundedRegion(btnUpload, 12);
                btnUpload.Click += BtnUpload_Click;
                this.Controls.Add(btnUpload);

                // Nút Hủy và Lưu Avatar
                var btnCancel = new Button
                {
                    Text = "HỦY",
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                    ForeColor = _mutedColor,
                    BackColor = _cardColor,
                    FlatStyle = FlatStyle.Flat,
                    Location = new Point(48, 474),
                    Size = new Size(252, 52),
                    DialogResult = DialogResult.Cancel,
                    Cursor = Cursors.Hand
                };
                btnCancel.FlatAppearance.BorderSize = 0;
                ApplyRoundedRegion(btnCancel, 14);
                this.Controls.Add(btnCancel);

                var btnSave = new Button
                {
                    Text = "LƯU AVATAR  ✓",
                    Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = _isDark ? ThemeManager.Primary : ColorTranslator.FromHtml("#7C5E08"),
                    FlatStyle = FlatStyle.Flat,
                    Location = new Point(320, 474),
                    Size = new Size(252, 52),
                    DialogResult = DialogResult.OK,
                    Cursor = Cursors.Hand
                };
                btnSave.FlatAppearance.BorderSize = 0;
                ApplyRoundedRegion(btnSave, 14);
                this.Controls.Add(btnSave);

                this.AcceptButton = btnSave;
                this.CancelButton = btnCancel;
            }

            private void BtnUpload_Click(object? sender, EventArgs e)
            {
                using var ofd = new OpenFileDialog
                {
                    Title = "Chọn ảnh đại diện kỳ thủ",
                    Filter = "Tệp hình ảnh (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
                };

                if (ofd.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    string avatarDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Avatars");
                    Directory.CreateDirectory(avatarDir);

                    string ext = Path.GetExtension(ofd.FileName);
                    string safeUser = string.IsNullOrWhiteSpace(_account.Username) ? "player" : _account.Username;
                    string destFileName = $"{safeUser}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
                    string destPath = Path.Combine(avatarDir, destFileName);

                    File.Copy(ofd.FileName, destPath, true);
                    SelectedAvatarId = $"custom:{destFileName}";
                    _pnlPreview.Invalidate();
                    this.Invalidate(true);
                }
                catch (Exception ex)
                {
                    ChessMessageBox.Show(this,
                        $"Không thể tải ảnh lên: {ex.Message}",
                        "Lỗi tải ảnh",
                        ChessMsgType.Error);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = new GraphicsPath();
                int d = 46;
                path.AddArc(1, 1, d, d, 180, 90);
                path.AddArc(this.Width - d - 2, 1, d, d, 270, 90);
                path.AddArc(this.Width - d - 2, this.Height - d - 2, d, d, 0, 90);
                path.AddArc(1, this.Height - d - 2, d, d, 90, 90);
                path.CloseFigure();

                using var borderPen = new Pen(Color.FromArgb(160, ThemeManager.Primary), 2f);
                e.Graphics.DrawPath(borderPen, path);
            }

            private static void ApplyRoundedRegion(Control ctrl, int radius)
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
        }
    }
}