using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace ChessGame.App.UI
{
    public static class AssetLoader
    {
        public static Image? LoadLogoImage()
        {
            return LoadAssetImage(new[] { "logo.png", "logo.jpg", "logo.jpeg" });
        }

        public static Image? LoadBackgroundImage()
        {
            return LoadAssetImage(new[] { "bg_login.png", "bg_login.jpg", "bg_login.jpeg", "background.png", "background.jpg" });
        }

        private static Image? LoadAssetImage(string[] candidates)
        {
            string assetsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            foreach (string fileName in candidates)
            {
                string fullPath = Path.Combine(assetsDir, fileName);
                if (File.Exists(fullPath))
                {
                    try
                    {
                        byte[] bytes = File.ReadAllBytes(fullPath);
                        using var ms = new MemoryStream(bytes);
                        return Image.FromStream(ms);
                    }

                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[AssetLoader] Không đọc được ảnh '{fileName}': {ex.Message}");
                        return null;
                    }

                    {
                        return null;
                    }
                }
            }
            return null;
        }

        public static void DrawCoverBackground(Graphics g, Rectangle bounds, Image bgImage)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;

            float scaleX = (float)bounds.Width / bgImage.Width;
            float scaleY = (float)bounds.Height / bgImage.Height;
            float scale = Math.Max(scaleX, scaleY);

            int drawWidth = (int)Math.Ceiling(bgImage.Width * scale);
            int drawHeight = (int)Math.Ceiling(bgImage.Height * scale);
            int offsetX = (bounds.Width - drawWidth) / 2;
            int offsetY = (bounds.Height - drawHeight) / 2;

            g.DrawImage(bgImage, new Rectangle(offsetX, offsetY, drawWidth, drawHeight));
        }
    }
}