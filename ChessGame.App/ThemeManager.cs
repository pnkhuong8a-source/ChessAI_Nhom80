using System.Drawing;
using System.Windows.Forms;

namespace ChessGame.App
{
    public static class ThemeManager
    {
        public static bool IsDarkMode { get; set; } = false;

        // 1. Nền & Khung thẻ (Rút chính xác từ cấu hình Tailwind Stitch của bạn)
        public static Color Background => IsDarkMode ? ColorTranslator.FromHtml("#121316") : ColorTranslator.FromHtml("#FFF8F0");
        public static Color SurfaceSidebar => IsDarkMode ? ColorTranslator.FromHtml("#18191E") : ColorTranslator.FromHtml("#FBF3E5");
        public static Color SurfaceCard => IsDarkMode ? ColorTranslator.FromHtml("#1E2026") : ColorTranslator.FromHtml("#F5EDDF");
        public static Color SurfaceCardHigh => IsDarkMode ? ColorTranslator.FromHtml("#252830") : ColorTranslator.FromHtml("#EFE7DA");
        public static Color SurfaceBorder => IsDarkMode ? ColorTranslator.FromHtml("#2A2C34") : ColorTranslator.FromHtml("#D0C5AF");

        // 2. Màu điểm nhấn Vàng đồng / Vàng ánh kim & Chữ
        public static Color Primary => IsDarkMode ? ColorTranslator.FromHtml("#D4AF37") : ColorTranslator.FromHtml("#735C00");
        public static Color PrimaryContainer => ColorTranslator.FromHtml("#D4AF37");
        public static Color OnPrimary => IsDarkMode ? ColorTranslator.FromHtml("#121316") : ColorTranslator.FromHtml("#FFFFFF");
        public static Color TextPrimary => IsDarkMode ? ColorTranslator.FromHtml("#F3F4F6") : ColorTranslator.FromHtml("#1F1B13");
        public static Color TextMuted => IsDarkMode ? ColorTranslator.FromHtml("#9CA3AF") : ColorTranslator.FromHtml("#4D4635");
        public static Color Secondary => IsDarkMode ? ColorTranslator.FromHtml("#9CA3AF") : ColorTranslator.FromHtml("#6D5D2F");
        public static Color Danger => ColorTranslator.FromHtml("#B83B3B");

        // 3. Màu 2 ô bàn cờ đồng bộ với giao diện Sáng / Tối
        public static Color BoardLight => IsDarkMode ? ColorTranslator.FromHtml("#D6D3D1") : ColorTranslator.FromHtml("#F0D9B5");
        public static Color BoardDark => IsDarkMode ? ColorTranslator.FromHtml("#57534E") : ColorTranslator.FromHtml("#B58863");

        /// <summary>
        /// Áp dụng bảng màu hiện tại cho toàn bộ Control con bên trong Form hoặc UserControl
        /// </summary>
        public static void ApplyTheme(Control container)
        {
            container.BackColor = Background;
            ApplyToChildren(container);
        }

        private static void ApplyToChildren(Control parent)
        {
            foreach (Control ctrl in parent.Controls)
            {
                if (ctrl is Panel pnl)
                {
                    if (pnl.Name == "pnlHeader")
                        pnl.BackColor = SurfaceSidebar;
                    else if (pnl.Tag?.ToString() == "sidebar")
                        pnl.BackColor = SurfaceSidebar;
                    else if (pnl.Tag?.ToString() == "card")
                        pnl.BackColor = SurfaceCard;
                    else if (pnl.Tag?.ToString() == "card-high")
                        pnl.BackColor = SurfaceCardHigh;
                }
                else if (ctrl is Label lbl)
                {
                    if (lbl.Tag?.ToString() == "primary")
                        lbl.ForeColor = Primary;
                    else if (lbl.Tag?.ToString() == "muted")
                        lbl.ForeColor = TextMuted;
                    else
                        lbl.ForeColor = TextPrimary;
                }
                else if (ctrl is CheckBox chk)
                {
                    chk.ForeColor = TextPrimary;
                }
                else if (ctrl is TextBox txt)
                {
                    txt.BackColor = SurfaceCardHigh;
                    txt.ForeColor = TextPrimary;
                    txt.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (ctrl is Button btn && btn.Tag is not ChessGame.Core.Entities.Position)
                {
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 0;

                    if (btn.Tag?.ToString() == "nav")
                    {
                        btn.BackColor = Color.Transparent;
                        btn.ForeColor = TextPrimary;
                    }
                    else if (btn.Tag?.ToString() == "danger")
                    {
                        btn.BackColor = Danger;
                        btn.ForeColor = Color.White;
                    }
                    else
                    {
                        btn.BackColor = Primary;
                        btn.ForeColor = OnPrimary;
                    }
                }

                if (ctrl.HasChildren)
                {
                    ApplyToChildren(ctrl);
                }
            }
        }
    }
}