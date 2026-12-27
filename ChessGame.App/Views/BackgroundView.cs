using System;
using System.Drawing;
using System.Windows.Forms;
using ChessGame.App.UI;

namespace ChessGame.App.Views
{
    // Lớp cha của mọi màn hình: lo việc vẽ ảnh nền phủ kín màn hình.
    // Mỗi màn hình chỉ cần kế thừa, không phải chép lại đoạn vẽ nền.
    public class BackgroundView : UserControl
    {
        private readonly Image? _bgImage = AssetLoader.LoadBackgroundImage();
        private Bitmap? _cachedBgBitmap;   // nền đã vẽ sẵn, chỉ vẽ lại khi cửa sổ đổi kích thước

        // Độ đậm của lớp phủ màu kem trên ảnh nền (0 = không phủ, 255 = che kín)
        protected virtual int VeilOpacity => 165;

        public BackgroundView()
        {
            this.DoubleBuffered = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (_bgImage == null || this.ClientSize.Width <= 0 || this.ClientSize.Height <= 0)
            {
                base.OnPaintBackground(e);
                return;
            }

            if (_cachedBgBitmap == null || _cachedBgBitmap.Size != this.ClientSize)
            {
                _cachedBgBitmap?.Dispose();
                _cachedBgBitmap = DrawBackground(_bgImage, this.ClientSize);
            }
            e.Graphics.DrawImageUnscaled(_cachedBgBitmap, 0, 0);
        }

        private Bitmap DrawBackground(Image image, Size size)
        {
            var bitmap = new Bitmap(size.Width, size.Height);
            var area = new Rectangle(Point.Empty, size);

            using var g = Graphics.FromImage(bitmap);
            AssetLoader.DrawCoverBackground(g, area, image);
            using var veil = new SolidBrush(Color.FromArgb(VeilOpacity, 248, 244, 236));
            g.FillRectangle(veil, area);
            return bitmap;
        }

        // Bo tròn góc, màn hình nào cũng dùng
        protected static void SetRoundedRegion(Control ctrl, int radius) => UiHelpers.SetRoundedRegion(ctrl, radius);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _cachedBgBitmap?.Dispose();
                _bgImage?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
