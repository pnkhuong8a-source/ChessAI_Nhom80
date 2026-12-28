using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ChessGame.App.UI;
using ChessGame.Core.AI;
using ChessGame.Core.Enums;
using ChessGame.Core.Interfaces;

namespace ChessGame.App.Views.Dialogs
{
    public class SavedMatchesDialog : Form
    {
        private readonly ISaveLibrary _saveLibrary;
        private readonly string _userSavesDirectory;
        private readonly bool _isDark;

        private readonly Color _bgColor;
        private readonly Color _cardColor;
        private readonly Color _titleColor;
        private readonly Color _textColor;
        private readonly Color _mutedColor;
        private readonly Color _dangerColor = ColorTranslator.FromHtml("#B83B3B");

        private FlowLayoutPanel _pnlList = null!;
        private Label _lblSubtitle = null!;
        private List<SavedMatchSummary> _items;

        public SavedMatchSummary? SelectedMatch { get; private set; }
        public bool HasChanges { get; private set; }

        public SavedMatchesDialog(
            ISaveLibrary saveLibrary,
            string userSavesDirectory,
            IReadOnlyList<SavedMatchSummary> initialMatches,
            bool isDark)
        {
            _saveLibrary = saveLibrary;
            _userSavesDirectory = userSavesDirectory;
            _items = initialMatches.ToList();
            _isDark = isDark;

            _bgColor = isDark ? ColorTranslator.FromHtml("#23201B") : ColorTranslator.FromHtml("#F4EFE6");
            _cardColor = isDark ? ColorTranslator.FromHtml("#2E2921") : ColorTranslator.FromHtml("#EAE2D3");
            _titleColor = isDark ? ColorTranslator.FromHtml("#F5EFE6") : ColorTranslator.FromHtml("#2B2317");
            _textColor = isDark ? ColorTranslator.FromHtml("#E6DEC8") : ColorTranslator.FromHtml("#3C3325");
            _mutedColor = isDark ? ColorTranslator.FromHtml("#B7AE97") : ColorTranslator.FromHtml("#6B5E49");

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(880, 620);
            this.BackColor = _bgColor;
            this.DoubleBuffered = true;
            this.ShowInTaskbar = false;

            BuildUI();
            PopulateRows();
            UiHelpers.SetRoundedRegion(this, 22);
        }

        private void BuildUI()
        {
            int dialogWidth = this.ClientSize.Width;

            var lblTitle = new Label
            {
                Text = "VÁN ĐANG DỞ",
                Font = new Font("Segoe UI", 17.5f, FontStyle.Bold),
                ForeColor = _titleColor,
                Location = new Point(36, 32),
                Size = new Size(dialogWidth - 72, 38),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };
            this.Controls.Add(lblTitle);

            _lblSubtitle = new Label
            {
                Font = new Font("Segoe UI", 10.2f, FontStyle.Regular),
                ForeColor = _mutedColor,
                Location = new Point(36, 72),
                Size = new Size(dialogWidth - 72, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                UseMnemonic = false
            };
            this.Controls.Add(_lblSubtitle);

            _pnlList = new FlowLayoutPanel
            {
                Location = new Point(32, 112),
                Size = new Size(dialogWidth - 64, 412),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 2)
            };
            this.Controls.Add(_pnlList);

            var btnClose = new Button
            {
                Text = "ĐÓNG",
                Font = new Font("Segoe UI", 11.2f, FontStyle.Bold),
                ForeColor = _isDark ? ColorTranslator.FromHtml("#F5EFE6") : ColorTranslator.FromHtml("#2B2317"),
                BackColor = _cardColor,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(200, 48),
                Location = new Point((dialogWidth - 200) / 2, 546),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel,
                UseCompatibleTextRendering = true
            };
            btnClose.FlatAppearance.BorderSize = 0;
            UiHelpers.SetRoundedRegion(btnClose, 12);
            this.Controls.Add(btnClose);

            this.CancelButton = btnClose;
        }

        private void PopulateRows()
        {
            _pnlList.SuspendLayout();
            while (_pnlList.Controls.Count > 0)
            {
                var ctrl = _pnlList.Controls[0];
                _pnlList.Controls.RemoveAt(0);
                ctrl.Dispose();
            }

            _lblSubtitle.Text = _items.Count > 0
                ? $"{_items.Count} bản lưu đang chờ tiếp tục"
                : "Không còn ván đấu nào đang dở";

            int reserveScroll = _items.Count >= 4 ? SystemInformation.VerticalScrollBarWidth + 8 : 8;
            int rowWidth = Math.Max(680, _pnlList.ClientSize.Width - reserveScroll);

            if (_items.Count == 0)
            {
                var lblEmpty = new Label
                {
                    Text = "Tất cả ván đang dở đã được xử lý.",
                    Font = new Font("Segoe UI", 11.5f, FontStyle.Italic),
                    ForeColor = _mutedColor,
                    Size = new Size(rowWidth, 140),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent,
                    UseMnemonic = false
                };
                _pnlList.Controls.Add(lblEmpty);
            }
            else
            {
                foreach (var item in _items)
                {
                    _pnlList.Controls.Add(CreateMatchRow(item, rowWidth));
                }
            }

            _pnlList.ResumeLayout(true);
        }

        private Panel CreateMatchRow(SavedMatchSummary item, int rowWidth)
        {
            string titleText = item.IsCorrupted
                ? "File lưu bị hỏng"
                : BuildMatchDisplayTitle(item);

            string timeControl = string.IsNullOrWhiteSpace(item.TimeControlText) ? "Tự do" : item.TimeControlText;
            string detailText = item.IsCorrupted
                ? $"{item.MatchId}.json  •  Không thể đọc dữ liệu"
                : $"Lưu lúc {item.SavedAt:dd/MM/yyyy HH:mm}  •  {item.MovesCount} nước  •  {timeControl}";

            int textMaxW = rowWidth - 266;
            using var titleFont = new Font("Segoe UI", 12.2f, FontStyle.Bold);
            using var detailFont = new Font("Segoe UI", 9.8f, FontStyle.Regular);

            Size measuredTitle = TextRenderer.MeasureText(
                titleText, titleFont, new Size(textMaxW, 0), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            Size measuredDetail = TextRenderer.MeasureText(
                detailText, detailFont, new Size(textMaxW, 0), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);

            int titleH = Math.Max(28, measuredTitle.Height + 6);
            int detailH = Math.Max(24, measuredDetail.Height + 4);
            int rowHeight = Math.Max(98, 18 + titleH + 6 + detailH + 18);

            var row = new Panel
            {
                Size = new Size(rowWidth, rowHeight),
                Margin = new Padding(0, 0, 0, 12),
                BackColor = _cardColor
            };
            UiHelpers.SetRoundedRegion(row, 16);

            row.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color borderColor = item.IsCorrupted
                    ? Color.FromArgb(140, _dangerColor)
                    : Color.FromArgb(95, ThemeManager.Primary);
                using var pen = new Pen(borderColor, 1.4f);
                e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
            };

            var lblMode = new Label
            {
                Text = titleText,
                Font = new Font("Segoe UI", 12.2f, FontStyle.Bold),
                ForeColor = item.IsCorrupted ? _dangerColor : _textColor,
                Location = new Point(22, 16),
                Size = new Size(textMaxW, titleH),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            row.Controls.Add(lblMode);

            var lblDetail = new Label
            {
                Text = detailText,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Regular),
                ForeColor = _mutedColor,
                Location = new Point(22, lblMode.Bottom + 4),
                Size = new Size(textMaxW, detailH),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            row.Controls.Add(lblDetail);

            int btnY = (rowHeight - 42) / 2;

            var btnDelete = new Button
            {
                Text = "Xóa",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = _dangerColor,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(86, 42),
                Location = new Point(rowWidth - 104, btnY),
                Cursor = Cursors.Hand,
                UseCompatibleTextRendering = true
            };
            btnDelete.FlatAppearance.BorderSize = 0;
            UiHelpers.SetRoundedRegion(btnDelete, 10);
            btnDelete.Click += (s, e) => ConfirmAndDelete(item);
            row.Controls.Add(btnDelete);

            var btnResume = new Button
            {
                Text = "Chơi tiếp",
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                ForeColor = ThemeManager.OnPrimary,
                BackColor = item.IsCorrupted ? Color.Gray : ThemeManager.Primary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(116, 42),
                Location = new Point(rowWidth - 230, btnY),
                Cursor = item.IsCorrupted ? Cursors.Default : Cursors.Hand,
                Enabled = !item.IsCorrupted,
                UseCompatibleTextRendering = true
            };
            btnResume.FlatAppearance.BorderSize = 0;
            UiHelpers.SetRoundedRegion(btnResume, 10);
            btnResume.Click += (s, e) =>
            {
                SelectedMatch = item;
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            row.Controls.Add(btnResume);

            return row;
        }

        private void ConfirmAndDelete(SavedMatchSummary item)
        {
            string label = item.IsCorrupted
                ? $"file lưu bị hỏng '{item.MatchId}.json'"
                : $"ván {BuildMatchDisplayTitle(item)} lưu lúc {item.SavedAt:dd/MM/yyyy HH:mm}";

            bool confirmed = GameModalDialogs.ShowGameDialog(
                this,
                "Xóa ván đang dở",
                $"Bạn có chắc chắn muốn xóa {label}?\nThao tác này không thể hoàn tác.",
                isConfirm: true,
                confirmText: "Xóa",
                cancelText: "Hủy bỏ",
                isDanger: true);

            if (!confirmed) return;

            _saveLibrary.DeleteGame(item.FilePath);
            HasChanges = true;
            _items = _saveLibrary.ListGames(_userSavesDirectory).ToList();
            PopulateRows();
        }

        public static string BuildMatchDisplayTitle(SavedMatchSummary item)
        {
            switch (item.Mode)
            {
                case GameMode.PracticeVsBot:
                {
                    int level = Math.Clamp(item.BotLevel, 1, 10);
                    string tier = BotMoveSelector.GetPracticeTierTitle(level);
                    return $"Đấu Luyện AI • Cấp {level:D2} ({tier})";
                }
                case GameMode.ArcadeQuickBot:
                {
                    string diff = item.Difficulty switch
                    {
                        BotDifficulty.Easy => "Dễ",
                        BotDifficulty.Hard => "Khó",
                        _ => "Trung bình"
                    };
                    return $"Đấu Giải Trí (Vs Bot) • Độ khó: {diff}";
                }
                case GameMode.StandardLocalPvP:
                {
                    string white = string.IsNullOrWhiteSpace(item.WhitePlayerName) ? "Người chơi 1" : item.WhitePlayerName.Trim();
                    string black = string.IsNullOrWhiteSpace(item.BlackPlayerName) ? "Người chơi 2" : item.BlackPlayerName.Trim();
                    return $"Đấu Thường 1vs1 • {white} vs {black}";
                }
                case GameMode.ArcadeLocalRoom:
                {
                    string white = string.IsNullOrWhiteSpace(item.WhitePlayerName) ? "Người chơi 1" : item.WhitePlayerName.Trim();
                    string black = string.IsNullOrWhiteSpace(item.BlackPlayerName) ? "Người chơi 2" : item.BlackPlayerName.Trim();
                    return $"Đấu Giải Trí 1vs1 • {white} vs {black}";
                }
                default:
                    return item.Mode.ToString();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using var borderPath = CreateRoundedPath(new Rectangle(1, 1, this.Width - 3, this.Height - 3), 21);
            using var borderPen = new Pen(Color.FromArgb(150, ThemeManager.Primary), 1.8f);
            e.Graphics.DrawPath(borderPen, borderPath);

            using var topAccentPen = new Pen(ThemeManager.Primary, 3f);
            e.Graphics.DrawLine(topAccentPen, (this.Width / 2) - 75, 18, (this.Width / 2) + 75, 18);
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
    }
}
