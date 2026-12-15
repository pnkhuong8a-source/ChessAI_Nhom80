using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ChessGame.Core.Arcade;
using ChessGame.Core.Enums;

namespace ChessGame.App.Views.Dialogs
{
    internal static class GameModalDialogs
    {
        public static void SetRoundedRegion(Control ctrl, int radius)
        {
            void UpdateRegion()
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

            UpdateRegion();
            ctrl.Resize += (s, e) => UpdateRegion();
        }

        public static PieceType? ShowPromotionChoiceDialog(
            IWin32Window? owner,
            PieceColor side,
            IReadOnlyDictionary<string, Image> pieceImages)
        {
            PieceType? selectedType = null;
            string prefix = side == PieceColor.White ? "w_" : "b_";
            string sideText = side == PieceColor.White ? "Quân Trắng" : "Quân Đen";

            var options = new (PieceType Type, string Label, string KeyHint, string ImageKey, string FallbackGlyph)[]
            {
                (PieceType.Queen,  "Hậu",   "Q", prefix + "queen",  side == PieceColor.White ? "♕" : "♛"),
                (PieceType.Rook,   "Xe",    "R", prefix + "rook",   side == PieceColor.White ? "♖" : "♜"),
                (PieceType.Bishop, "Tượng", "B", prefix + "bishop", side == PieceColor.White ? "♗" : "♝"),
                (PieceType.Knight, "Mã",    "N", prefix + "knight", side == PieceColor.White ? "♘" : "♞")
            };

            int dialogW = 540;
            int dialogH = 268;

            using var dialog = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Size = new Size(dialogW, dialogH),
                BackColor = Color.FromArgb(251, 247, 239),
                KeyPreview = true
            };
            SetRoundedRegion(dialog, 18);

            dialog.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var headerBrush = new SolidBrush(Color.FromArgb(244, 238, 224));
                e.Graphics.FillRectangle(headerBrush, 0, 0, dialog.Width, 54);

                using var divPen = new Pen(Color.FromArgb(65, ThemeManager.Primary), 1.2f);
                e.Graphics.DrawLine(divPen, 0, 54, dialog.Width, 54);

                using var borderPen = new Pen(ThemeManager.Primary, 2.2f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.Width - 3, dialog.Height - 3);
            };

            var lblTitle = new Label
            {
                Text = $"♛  PHONG CẤP QUÂN TỐT ({sideText.ToUpper()})",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Location = new Point(18, 11),
                Size = new Size(dialogW - 36, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = ThemeManager.Primary,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblTitle);

            int cardW = 112;
            int cardH = 134;
            int gap = 14;
            int startX = (dialogW - (cardW * 4 + gap * 3)) / 2;
            int startY = 68;

            for (int i = 0; i < options.Length; i++)
            {
                var opt = options[i];
                bool isHovered = false;
                pieceImages.TryGetValue(opt.ImageKey, out Image? pieceImg);

                var card = new Panel
                {
                    Bounds = new Rectangle(startX + i * (cardW + gap), startY, cardW, cardH),
                    BackColor = Color.White,
                    Cursor = Cursors.Hand
                };
                SetRoundedRegion(card, 14);

                card.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                    using var fill = new SolidBrush(isHovered ? Color.FromArgb(28, ThemeManager.Primary) : Color.White);
                    e.Graphics.FillRectangle(fill, 0, 0, card.Width, card.Height);

                    using var pen = new Pen(
                        isHovered ? ThemeManager.Primary : Color.FromArgb(85, ThemeManager.Primary),
                        isHovered ? 2.4f : 1.3f);
                    e.Graphics.DrawRectangle(pen, 1, 1, card.Width - 3, card.Height - 3);

                    if (pieceImg != null)
                    {
                        int imgSize = 68;
                        e.Graphics.DrawImage(pieceImg, new Rectangle((card.Width - imgSize) / 2, 12, imgSize, imgSize));
                    }
                    else
                    {
                        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        using var glyphFont = new Font("Segoe UI Symbol", 34f, FontStyle.Bold);
                        using var glyphBrush = new SolidBrush(Color.FromArgb(46, 38, 29));
                        e.Graphics.DrawString(opt.FallbackGlyph, glyphFont, glyphBrush, new RectangleF(0, 8, card.Width, 74), sf);
                    }

                    using var nameFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    using var nameFont = new Font("Segoe UI", 9.6f, FontStyle.Bold);
                    using var nameBrush = new SolidBrush(isHovered ? ThemeManager.Primary : Color.FromArgb(46, 38, 29));
                    e.Graphics.DrawString($"{opt.Label} ({opt.KeyHint})", nameFont, nameBrush, new RectangleF(4, 88, card.Width - 8, 32), nameFmt);
                };

                card.MouseEnter += (s, e) => { isHovered = true; card.Invalidate(); };
                card.MouseLeave += (s, e) => { isHovered = false; card.Invalidate(); };
                card.Click += (s, e) =>
                {
                    selectedType = opt.Type;
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                };

                dialog.Controls.Add(card);
            }

            var btnCancel = new Button
            {
                Text = "Hủy chọn nước đi (Esc)",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Size = new Size(196, 34),
                Location = new Point((dialogW - 196) / 2, dialogH - 48),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(238, 231, 216),
                ForeColor = Color.FromArgb(58, 48, 36),
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(190, 176, 150);
            btnCancel.FlatAppearance.BorderSize = 1;
            SetRoundedRegion(btnCancel, 10);
            dialog.Controls.Add(btnCancel);
            dialog.CancelButton = btnCancel;

            dialog.KeyDown += (s, e) =>
            {
                PieceType? keyPicked = e.KeyCode switch
                {
                    Keys.Q or Keys.D1 => PieceType.Queen,
                    Keys.R or Keys.D2 => PieceType.Rook,
                    Keys.B or Keys.D3 => PieceType.Bishop,
                    Keys.N or Keys.D4 => PieceType.Knight,
                    _ => null
                };
                if (keyPicked != null)
                {
                    selectedType = keyPicked;
                    dialog.DialogResult = DialogResult.OK;
                    dialog.Close();
                }
            };

            var res = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            return res == DialogResult.OK ? selectedType : null;
        }

        public static TacticalCard? ShowThreeCardDraftDialog(
            IWin32Window? owner,
            TacticalCard[] threeCards,
            int totalPlyMilestone,
            int tierLevel,
            string drawerLabel,
            string privacyHint,
            TacticalCard? existingHeldCard,
            bool requireRevealFirst = false)
        {
            int selectedIdx = 1;
            bool keepExisting = false;
            bool isRevealed = !requireRevealFirst;

            Color bgCream = Color.FromArgb(250, 245, 235);
            Color headerBg = Color.FromArgb(242, 234, 218);

            int dialogW = 920;
            int dialogH = 496;

            using var dialog = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Size = new Size(dialogW, dialogH),
                BackColor = bgCream,
                KeyPreview = true
            };
            SetRoundedRegion(dialog, 20);

            dialog.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var hBrush = new SolidBrush(headerBg);
                e.Graphics.FillRectangle(hBrush, 0, 0, dialog.Width, 72);

                using var divPen = new Pen(Color.FromArgb(75, ThemeManager.Primary), 1.4f);
                e.Graphics.DrawLine(divPen, 0, 72, dialog.Width, 72);

                using var borderPen = new Pen(ThemeManager.Primary, 2.4f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.Width - 3, dialog.Height - 3);
            };

            var lblHeader = new Label
            {
                Text = $"🎴  MỐC {totalPlyMilestone} NƯỚC — {drawerLabel}",
                Font = new Font("Segoe UI", 12.2f, FontStyle.Bold),
                Location = new Point(22, 10),
                Size = new Size(dialogW - 44, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = ThemeManager.Primary,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblHeader);

            string revealedSubText = existingHeldCard != null
                ? $"Đang giữ thẻ [{existingHeldCard.Name}] chưa dùng. Chọn 1 thẻ Cấp {tierLevel} mới để thay thế hoặc giữ thẻ cũ:"
                : (requireRevealFirst ? $"Chọn 1 trong 3 Thẻ Chiến Thuật Cấp {tierLevel} bên dưới:" : privacyHint);

            var lblSub = new Label
            {
                Text = isRevealed ? revealedSubText : privacyHint,
                Font = new Font("Segoe UI", 9.2f),
                Location = new Point(22, 42),
                Size = new Size(dialogW - 44, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(78, 66, 50),
                AutoEllipsis = false,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblSub);

            var cardPanels = new Panel[threeCards.Length];
            int cardW = 276;
            int cardH = 314;
            int gap = 22;
            int startX = (dialogW - (cardW * threeCards.Length + gap * (threeCards.Length - 1))) / 2;
            int startY = 90;

            for (int i = 0; i < threeCards.Length; i++)
            {
                int idx = i;
                var card = threeCards[idx];
                Color accent = ColorTranslator.FromHtml(card.AccentHex);

                var pnl = new Panel
                {
                    Bounds = new Rectangle(startX + idx * (cardW + gap), startY, cardW, cardH),
                    BackColor = Color.White,
                    Cursor = isRevealed ? Cursors.Hand : Cursors.Default
                };
                SetRoundedRegion(pnl, 16);

                pnl.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                    using var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                    if (!isRevealed)
                    {
                        Color backFill = Color.FromArgb(46, 38, 30);
                        Color goldAccent = Color.FromArgb(212, 175, 95);

                        using var bgBrush = new SolidBrush(backFill);
                        e.Graphics.FillRectangle(bgBrush, 0, 0, pnl.Width, pnl.Height);

                        using var outerPen = new Pen(goldAccent, 2.2f);
                        e.Graphics.DrawRectangle(outerPen, 1, 1, pnl.Width - 3, pnl.Height - 3);

                        using var innerPen = new Pen(Color.FromArgb(95, goldAccent), 1.2f);
                        e.Graphics.DrawRectangle(innerPen, 10, 10, pnl.Width - 21, pnl.Height - 21);

                        int circleD = 78;
                        int cx = (pnl.Width - circleD) / 2;
                        int cy = 84;
                        using var cFill = new SolidBrush(Color.FromArgb(36, goldAccent));
                        using var cPen = new Pen(goldAccent, 1.8f);
                        e.Graphics.FillEllipse(cFill, cx, cy, circleD, circleD);
                        e.Graphics.DrawEllipse(cPen, cx, cy, circleD, circleD);

                        using var symFont = new Font("Segoe UI Symbol", 28f, FontStyle.Bold);
                        using var goldBrush = new SolidBrush(goldAccent);
                        e.Graphics.DrawString("♛", symFont, goldBrush, new RectangleF(cx, cy + 1, circleD, circleD), sfCenter);

                        using var titleFont = new Font("Consolas", 9.6f, FontStyle.Bold);
                        e.Graphics.DrawString($"THẺ CHIẾN THUẬT • CẤP {card.Tier}", titleFont, goldBrush, new RectangleF(12, 178, pnl.Width - 24, 26), sfCenter);

                        using var subBackFont = new Font("Segoe UI", 8.8f);
                        using var mutedLight = new SolidBrush(Color.FromArgb(198, 186, 165));
                        e.Graphics.DrawString($"Lá bài số {idx + 1} • Đang úp", subBackFont, mutedLight, new RectangleF(12, 208, pnl.Width - 24, 24), sfCenter);
                        return;
                    }

                    bool isSel = (selectedIdx == idx);
                    using var fill = new SolidBrush(isSel ? Color.FromArgb(22, accent) : Color.White);
                    e.Graphics.FillRectangle(fill, 0, 0, pnl.Width, pnl.Height);

                    using var pen = new Pen(isSel ? accent : Color.FromArgb(80, accent), isSel ? 3f : 1.4f);
                    e.Graphics.DrawRectangle(pen, 1, 1, pnl.Width - 3, pnl.Height - 3);

                    using var tierFont = new Font("Consolas", 9.2f, FontStyle.Bold);
                    using var tierBrush = new SolidBrush(accent);
                    e.Graphics.DrawString(card.TierName, tierFont, tierBrush, new RectangleF(10, 12, pnl.Width - 20, 22), sfCenter);

                    int iconD = 68;
                    int ix = (pnl.Width - iconD) / 2;
                    int iy = 44;
                    using var iconFill = new SolidBrush(Color.FromArgb(28, accent));
                    using var iconPen = new Pen(accent, 1.8f);
                    e.Graphics.FillEllipse(iconFill, ix, iy, iconD, iconD);
                    e.Graphics.DrawEllipse(iconPen, ix, iy, iconD, iconD);

                    using var iconFont = new Font("Segoe UI Symbol", 26f, FontStyle.Bold);
                    e.Graphics.DrawString(card.Symbol, iconFont, tierBrush, new RectangleF(ix, iy + 1, iconD, iconD), sfCenter);

                    using var nameFont = new Font("Segoe UI", 10.6f, FontStyle.Bold);
                    using var nameBrush = new SolidBrush(Color.FromArgb(40, 32, 24));
                    e.Graphics.DrawString(card.Name, nameFont, nameBrush, new RectangleF(10, 122, pnl.Width - 20, 30), sfCenter);

                    using var descFont = new Font("Segoe UI", 9f);
                    using var descBrush = new SolidBrush(Color.FromArgb(76, 66, 54));
                    using var descFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
                    e.Graphics.DrawString(card.Description, descFont, descBrush, new RectangleF(14, 158, pnl.Width - 28, 104), descFmt);

                    string foot = isSel ? "✔ ĐANG CHỌN LÁ NÀY" : "Nhấn để chọn";
                    using var footFont = new Font("Segoe UI", 8.8f, FontStyle.Bold);
                    e.Graphics.DrawString(foot, footFont, isSel ? tierBrush : descBrush, new RectangleF(12, pnl.Height - 36, pnl.Width - 24, 24), sfCenter);
                };

                pnl.Click += (s, e) =>
                {
                    if (!isRevealed) return;
                    selectedIdx = idx;
                    foreach (var p in cardPanels) p.Invalidate();
                };

                cardPanels[idx] = pnl;
                dialog.Controls.Add(pnl);
            }

            int btnY = dialogH - 64;
            var btnPick = new Button
            {
                Text = "✦ Xác nhận nhận thẻ này",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Size = new Size(276, 44),
                Location = new Point(existingHeldCard != null ? (dialogW / 2 + 12) : (dialogW - 276) / 2, btnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK,
                Visible = isRevealed
            };
            btnPick.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnPick, 12);
            dialog.Controls.Add(btnPick);

            Button? btnKeepOld = null;
            if (existingHeldCard != null)
            {
                btnKeepOld = new Button
                {
                    Text = $"Giữ lại thẻ [{existingHeldCard.Name}]",
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Size = new Size(276, 44),
                    Location = new Point(dialogW / 2 - 288, btnY),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(236, 228, 212),
                    ForeColor = Color.FromArgb(52, 42, 32),
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseVisualStyleBackColor = false,
                    AutoEllipsis = false,
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand,
                    DialogResult = DialogResult.Cancel,
                    Visible = isRevealed
                };
                btnKeepOld.FlatAppearance.BorderColor = Color.FromArgb(185, 170, 145);
                btnKeepOld.FlatAppearance.BorderSize = 1;
                btnKeepOld.Click += (s, e) => keepExisting = true;
                SetRoundedRegion(btnKeepOld, 12);
                dialog.Controls.Add(btnKeepOld);
            }

            var btnReveal = new Button
            {
                Text = "👁  Lật 3 thẻ bài",
                Font = new Font("Segoe UI", 10.2f, FontStyle.Bold),
                Size = new Size(260, 44),
                Location = new Point((dialogW - 260) / 2, btnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = ThemeManager.Primary,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false,
                AutoEllipsis = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                Visible = !isRevealed
            };
            btnReveal.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnReveal, 12);
            btnReveal.Click += (s, e) =>
            {
                isRevealed = true;
                btnReveal.Visible = false;
                btnPick.Visible = true;
                if (btnKeepOld != null) btnKeepOld.Visible = true;
                lblSub.Text = revealedSubText;
                dialog.AcceptButton = btnPick;

                foreach (var p in cardPanels)
                {
                    p.Cursor = Cursors.Hand;
                    p.Invalidate();
                }
            };
            dialog.Controls.Add(btnReveal);

            dialog.AcceptButton = isRevealed ? btnPick : btnReveal;

            var res = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            if (keepExisting && res != DialogResult.OK)
                return null;

            return threeCards[selectedIdx];
        }

        public static bool ShowGameDialog(
            IWin32Window? owner,
            string title,
            string message,
            bool isConfirm,
            string confirmText = "Xác nhận",
            string cancelText = "Hủy bỏ",
            bool isDanger = false)
        {
            Color accentColor = isDanger ? Color.FromArgb(195, 55, 55) : ThemeManager.Primary;
            Color cardBg = Color.FromArgb(251, 247, 239);
            Color headerBg = Color.FromArgb(244, 238, 224);
            Color textDark = Color.FromArgb(46, 38, 29);

            using var btnFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var msgFont = new Font("Segoe UI", 9.8f, FontStyle.Regular);

            int confirmTextW = TextRenderer.MeasureText(confirmText, btnFont, Size.Empty, TextFormatFlags.SingleLine).Width;
            int confirmW = Math.Max(136, confirmTextW + 42);

            int cancelW = 0;
            if (isConfirm)
            {
                int cancelTextW = TextRenderer.MeasureText(cancelText, btnFont, Size.Empty, TextFormatFlags.SingleLine).Width;
                cancelW = Math.Max(136, cancelTextW + 42);
            }

            int dialogWidth = Math.Max(510, confirmW + cancelW + 84);
            int msgAvailW = dialogWidth - 48;
            int measuredMsgH = TextRenderer.MeasureText(
                message,
                msgFont,
                new Size(msgAvailW, 0),
                TextFormatFlags.WordBreak
            ).Height;
            int msgBoxH = Math.Max(78, measuredMsgH + 22);
            int dialogHeight = 54 + 16 + msgBoxH + 18 + 44 + 20;

            using var dialog = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Size = new Size(dialogWidth, dialogHeight),
                BackColor = cardBg,
                KeyPreview = true
            };
            SetRoundedRegion(dialog, 18);

            dialog.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var headerBrush = new SolidBrush(headerBg);
                e.Graphics.FillRectangle(headerBrush, 0, 0, dialog.Width, 54);

                using var dividerPen = new Pen(Color.FromArgb(65, accentColor), 1.2f);
                e.Graphics.DrawLine(dividerPen, 0, 54, dialog.Width, 54);

                using var borderPen = new Pen(accentColor, 2.2f);
                e.Graphics.DrawRectangle(borderPen, 1, 1, dialog.Width - 3, dialog.Height - 3);
            };

            string badgeSymbol = isDanger ? "⚠" : (isConfirm ? "?" : "♛");
            var lblIcon = new Label
            {
                Text = badgeSymbol,
                Font = new Font("Segoe UI Symbol", 13f, FontStyle.Bold),
                Location = new Point(18, 12),
                Size = new Size(32, 32),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                ForeColor = accentColor,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblIcon);

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(54, 12),
                Size = new Size(dialogWidth - 76, 32),
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent,
                ForeColor = accentColor,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblTitle);

            var lblMessage = new Label
            {
                Text = message,
                Font = msgFont,
                Location = new Point(24, 70),
                Size = new Size(msgAvailW, msgBoxH),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent,
                ForeColor = textDark,
                UseCompatibleTextRendering = true
            };
            dialog.Controls.Add(lblMessage);

            int btnY = dialogHeight - 64;
            var btnConfirm = new Button
            {
                Text = confirmText,
                Font = btnFont,
                Size = new Size(confirmW, 44),
                Location = new Point(dialogWidth - confirmW - 24, btnY),
                FlatStyle = FlatStyle.Flat,
                BackColor = accentColor,
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                UseVisualStyleBackColor = false,
                UseCompatibleTextRendering = true,
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Yes
            };
            btnConfirm.FlatAppearance.BorderSize = 0;
            SetRoundedRegion(btnConfirm, 12);
            dialog.Controls.Add(btnConfirm);
            dialog.AcceptButton = btnConfirm;

            if (isConfirm)
            {
                var btnCancel = new Button
                {
                    Text = cancelText,
                    Font = btnFont,
                    Size = new Size(cancelW, 44),
                    Location = new Point(btnConfirm.Left - cancelW - 14, btnY),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(238, 231, 216),
                    ForeColor = textDark,
                    TextAlign = ContentAlignment.MiddleCenter,
                    UseVisualStyleBackColor = false,
                    UseCompatibleTextRendering = true,
                    Cursor = Cursors.Hand,
                    DialogResult = DialogResult.No
                };
                btnCancel.FlatAppearance.BorderColor = Color.FromArgb(195, 182, 156);
                btnCancel.FlatAppearance.BorderSize = 1;
                SetRoundedRegion(btnCancel, 12);
                dialog.Controls.Add(btnCancel);
                dialog.CancelButton = btnCancel;
            }
            else
            {
                dialog.CancelButton = btnConfirm;
            }

            var result = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            return result == DialogResult.Yes;
        }
    }
}