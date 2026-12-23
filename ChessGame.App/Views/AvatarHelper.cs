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
    internal static partial class AvatarHelper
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

            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Avatar] Không đọc được ảnh '{fileName}': {ex.Message}");
                return null;
            }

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

    }
}
