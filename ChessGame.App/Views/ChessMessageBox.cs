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
            this.ClientSize = new Size(560, 310);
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
            this.SizeChanged += (s, e) => ApplyRoundedRegion(this, 22);

            BuildContent(title, message);
            ApplyRoundedRegion(this, 22);
        }

        private void BuildContent(string title, string message)
        {
            int dialogWidth = 560;

            // Vòng tròn biểu tượng trạng thái phía trên
            var pnlBadge = new Panel
            {
                Size = new Size(68, 68),
                Location = new Point((dialogWidth - 68) / 2, 32),
                BackColor = Color.Transparent
            };
            pnlBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var fillBrush = new SolidBrush(Color.FromArgb(32, _accentColor));
                using var borderPen = new Pen(_accentColor, 2.2f);
                e.Graphics.FillEllipse(fillBrush, 2, 2, 63, 63);
                e.Graphics.DrawEllipse(borderPen, 2, 2, 63, 63);

                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                using var textBrush = new SolidBrush(_accentColor);
                using var font = new Font("Segoe UI Symbol", 22f, FontStyle.Bold);
                e.Graphics.DrawString(_badgeSymbol, font, textBrush, new RectangleF(0, 0, 68, 68), sf);
            };
            this.Controls.Add(pnlBadge);

            // Tiêu đề hộp thoại
            var lblTitle = new Label
            {
                Text = title.ToUpperInvariant(),
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = _titleColor,
                Location = new Point(32, 112),
                Size = new Size(dialogWidth - 64, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblTitle);

            // Đo chiều cao thực tế của nội dung để tự giãn, tránh cắt mất chữ
            var msgFont = new Font("Segoe UI", 12.5f, FontStyle.Regular);
            int msgWidth = dialogWidth - 72;
            Size measuredSize = TextRenderer.MeasureText(
                message,
                msgFont,
                new Size(msgWidth, 0),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl
            );
            int msgHeight = Math.Max(64, measuredSize.Height + 16);

            var lblMessage = new Label
            {
                Text = message,
                Font = msgFont,
                ForeColor = _textColor,
                Location = new Point(36, 154),
                Size = new Size(msgWidth, msgHeight),
                TextAlign = ContentAlignment.TopCenter,
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblMessage);

            // Nút xác nhận bo góc đồng bộ nút ĐĂNG NHẬP
            var btnOk = new Button
            {
                Text = "ĐÃ HIỂU",
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = _btnColor,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(196, 48),
                Location = new Point((dialogWidth - 196) / 2, lblMessage.Bottom + 24),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            btnOk.FlatAppearance.BorderSize = 0;
            btnOk.MouseEnter += (s, e) => btnOk.BackColor = _btnHoverColor;
            btnOk.MouseLeave += (s, e) => btnOk.BackColor = _btnColor;
            ApplyRoundedRegion(btnOk, 12);
            this.Controls.Add(btnOk);

            // Cập nhật chiều cao hộp thoại khớp với vị trí nút bên dưới
            this.ClientSize = new Size(dialogWidth, btnOk.Bottom + 32);

            this.AcceptButton = btnOk;
            this.CancelButton = btnOk;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // Viền vàng mảnh bao quanh hộp thoại
            using var borderPath = CreateRoundedPath(new Rectangle(1, 1, this.Width - 3, this.Height - 3), 21);
            using var borderPen = new Pen(Color.FromArgb(150, ThemeManager.Primary), 1.8f);
            e.Graphics.DrawPath(borderPen, borderPath);

            // Thanh điểm nhấn vàng trên đỉnh giống thẻ LoginView
            using var topAccentPen = new Pen(ThemeManager.Primary, 3f);
            e.Graphics.DrawLine(topAccentPen, (this.Width / 2) - 65, 14, (this.Width / 2) + 65, 14);
        }

        private static void ApplyRoundedRegion(Control ctrl, int radius)
        {
            if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
            using var path = CreateRoundedPath(new Rectangle(0, 0, ctrl.Width, ctrl.Height), radius);
            ctrl.Region?.Dispose();
            ctrl.Region = new Region(path);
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