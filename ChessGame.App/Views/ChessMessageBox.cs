using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ChessGame.App.Views
{
    public enum ChessMsgType
    {
        Info,
        Success,
        Warning,
        Error
    }

    public class ChessMessageBox : Form
    {
        private readonly Color _bgColor;
        private readonly Color _titleColor;
        private readonly Color _textColor;
        private readonly Color _accentColor;
        private readonly Color _btnColor;
        private readonly Color _btnHoverColor;
        private readonly string _badgeSymbol;

        private ChessMessageBox(string message, string title, ChessMsgType type, bool isDark)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.Size = new Size(410, 240);
            this.DoubleBuffered = true;
            this.ShowInTaskbar = false;

            // Bảng màu đồng bộ với Light Mode & Dark Mode của CHESS GO
            _bgColor = isDark
                ? ColorTranslator.FromHtml("#23201B")
                : ColorTranslator.FromHtml("#F4EFE6");
            _titleColor = isDark
                ? ColorTranslator.FromHtml("#F5EFE6")
                : ColorTranslator.FromHtml("#2B2317");
            _textColor = isDark
                ? ColorTranslator.FromHtml("#C8BFA8")
                : ColorTranslator.FromHtml("#574C3A");

            switch (type)
            {
                case ChessMsgType.Success:
                    _accentColor = ColorTranslator.FromHtml("#2E7D32");
                    _badgeSymbol = "✓";
                    break;
                case ChessMsgType.Warning:
                    _accentColor = ColorTranslator.FromHtml("#B8860B");
                    _badgeSymbol = "!";
                    break;
                case ChessMsgType.Error:
                    _accentColor = ColorTranslator.FromHtml("#B9382C");
                    _badgeSymbol = "✕";
                    break;
                default:
                    _accentColor = ThemeManager.Primary;
                    _badgeSymbol = "♞";
                    break;
            }

            _btnColor = isDark
                ? ThemeManager.Primary
                : ColorTranslator.FromHtml("#7C5E08");
            _btnHoverColor = isDark
                ? ColorTranslator.FromHtml("#D9AF36")
                : ColorTranslator.FromHtml("#96720A");

            this.BackColor = _bgColor;
            BuildContent(title, message);
        }

        private void BuildContent(string title, string message)
        {
            // Vòng tròn biểu tượng trạng thái phía trên
            var pnlBadge = new Panel
            {
                Size = new Size(48, 48),
                Location = new Point((this.Width - 48) / 2, 24),
                BackColor = Color.Transparent
            };
            pnlBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var fillBrush = new SolidBrush(Color.FromArgb(32, _accentColor));
                using var borderPen = new Pen(_accentColor, 1.8f);
                e.Graphics.FillEllipse(fillBrush, 2, 2, 43, 43);
                e.Graphics.DrawEllipse(borderPen, 2, 2, 43, 43);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var textBrush = new SolidBrush(_accentColor);
                using var font = new Font("Segoe UI Symbol", 16f, FontStyle.Bold);
                e.Graphics.DrawString(_badgeSymbol, font, textBrush, new RectangleF(0, 0, 48, 48), sf);
            };
            this.Controls.Add(pnlBadge);

            // Tiêu đề hộp thoại
            var lblTitle = new Label
            {
                Text = title.ToUpperInvariant(),
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = _titleColor,
                Location = new Point(24, 80),
                Size = new Size(this.Width - 48, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblTitle);

            // Nội dung thông báo
            var lblMessage = new Label
            {
                Text = message,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Regular),
                ForeColor = _textColor,
                Location = new Point(28, 110),
                Size = new Size(this.Width - 56, 56),
                TextAlign = ContentAlignment.TopCenter,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblMessage);

            // Nút xác nhận bo góc đồng bộ nút ĐĂNG NHẬP
            var btnOk = new Button
            {
                Text = "ĐÃ HIỂU",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = _btnColor,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(148, 38),
                Location = new Point((this.Width - 148) / 2, 178),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.MouseEnter += (s, e) => btnOk.BackColor = _btnHoverColor;
            btnOk.MouseLeave += (s, e) => btnOk.BackColor = _btnColor;
            btnOk.Paint += (s, e) =>
            {
                using var path = CreateRoundedPath(new Rectangle(0, 0, btnOk.Width, btnOk.Height), 10);
                btnOk.Region = new Region(path);
            };
            this.Controls.Add(btnOk);

            this.AcceptButton = btnOk;
            this.CancelButton = btnOk;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // Bo góc toàn bộ form
            using var clipPath = CreateRoundedPath(new Rectangle(0, 0, this.Width, this.Height), 18);
            this.Region = new Region(clipPath);

            // Viền vàng mảnh bao quanh hộp thoại
            using var borderPath = CreateRoundedPath(new Rectangle(1, 1, this.Width - 3, this.Height - 3), 17);
            using var borderPen = new Pen(Color.FromArgb(150, ThemeManager.Primary), 1.5f);
            e.Graphics.DrawPath(borderPen, borderPath);

            // Thanh điểm nhấn vàng trên đỉnh giống thẻ LoginView
            using var topAccentPen = new Pen(ThemeManager.Primary, 2.5f);
            e.Graphics.DrawLine(topAccentPen, (this.Width / 2) - 50, 10, (this.Width / 2) + 50, 10);
        }

        private static GraphicsPath CreateRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Show(Control? owner, string message, string title = "CHESS GO", ChessMsgType type = ChessMsgType.Info)
        {
            Form? parentForm = owner?.FindForm();
            bool isDark = parentForm != null && parentForm.BackColor.GetBrightness() < 0.5f;

            using var dialog = new ChessMessageBox(message, title, type, isDark);
            if (parentForm != null)
                dialog.ShowDialog(parentForm);
            else
                dialog.ShowDialog();
        }
    }
}