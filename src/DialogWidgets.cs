using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SuiGuang
{
    internal enum ButtonTone { Primary, Secondary, Danger, Chip }

    internal static class DialogPalette
    {
        internal static readonly Color Canvas = Color.FromArgb(250, 248, 242);
        internal static readonly Color Card = Color.White;
        internal static readonly Color CardBorder = Color.FromArgb(215, 228, 242);
        internal static readonly Color FocusBorder = Color.FromArgb(88, 146, 219);
        internal static readonly Color Ink = Color.FromArgb(35, 54, 79);
        internal static readonly Color Muted = Color.FromArgb(95, 117, 142);
        internal static readonly Color Hint = Color.FromArgb(148, 164, 184);
        internal static readonly Color Accent = Color.FromArgb(49, 107, 184);
        internal static readonly Color AccentSoft = Color.FromArgb(232, 243, 255);
        internal static readonly Color PreviewBg = Color.FromArgb(240, 247, 255);
        internal static readonly Color PreviewBorder = Color.FromArgb(199, 221, 246);
        internal static readonly Color DangerText = Color.FromArgb(168, 61, 82);
        internal static readonly Color DangerBg = Color.FromArgb(255, 241, 244);
        internal static readonly Color DangerBorder = Color.FromArgb(241, 194, 205);
        internal static readonly Color WarmBg = Color.FromArgb(255, 246, 224);
        internal static readonly Color WarmText = Color.FromArgb(145, 95, 26);

        internal static void DrawRoundedRect(Graphics g, RectangleF rect, float radius, Color fill, Color border, float borderWidth = 1f)
        {
            using (GraphicsPath path = PetMenuTheme.Round(rect, radius))
            {
                using (SolidBrush brush = new SolidBrush(fill)) g.FillPath(brush, path);
                if (border.A > 0 && borderWidth > 0)
                    using (Pen pen = new Pen(border, borderWidth)) g.DrawPath(pen, path);
            }
        }
    }

    internal sealed class DialogBanner : Control
    {
        private readonly Bitmap avatar;
        private readonly string title, subtitle, badge;
        private readonly Color badgeBg, badgeFg;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 14.5f, FontStyle.Bold);
        private readonly Font subFont = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Regular);
        private readonly Font badgeFont = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Bold);

        internal DialogBanner(Icon icon, string title, string subtitle, string badge, Color badgeBg, Color badgeFg)
        {
            this.title = title;
            this.subtitle = subtitle;
            this.badge = badge;
            this.badgeBg = badgeBg;
            this.badgeFg = badgeFg;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
            if (icon != null && !SystemInformation.HighContrast)
                using (Icon portrait = new Icon(icon, new Size(64, 64))) avatar = portrait.ToBitmap();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            if (SystemInformation.HighContrast)
            {
                g.Clear(SystemColors.Control);
                TextRenderer.DrawText(g, title, titleFont, new Rectangle(18, 12, Width - 36, 28), SystemColors.ControlText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, subtitle, subFont, new Rectangle(18, 42, Width - 36, 20), SystemColors.GrayText, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0, 0, Width, Height);
            using (LinearGradientBrush bg = new LinearGradientBrush(rect,
                Color.FromArgb(224, 241, 255), Color.FromArgb(255, 245, 218), LinearGradientMode.Horizontal))
                g.FillRectangle(bg, rect);

            // Soft sunlit decorative highlights
            using (SolidBrush orb1 = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
            using (SolidBrush orb2 = new SolidBrush(Color.FromArgb(60, 165, 208, 252)))
            {
                g.FillEllipse(orb1, Width - 140, -56, 190, 124);
                g.FillEllipse(orb2, -32, Height - 44, 120, 80);
            }

            // Bottom subtle divider line
            using (Pen divider = new Pen(Color.FromArgb(207, 224, 241), 1f))
                g.DrawLine(divider, 0, Height - 1, Width, Height - 1);

            int padX = Math.Max(16, Height / 4);
            int avatarSize = Math.Max(42, Height - 26);
            int avatarY = (Height - avatarSize) / 2;
            if (avatar != null)
            {
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(30, 42, 74, 122)))
                    g.FillEllipse(shadow, padX - 2, avatarY, avatarSize + 4, avatarSize + 4);
                using (SolidBrush rim = new SolidBrush(Color.White))
                    g.FillEllipse(rim, padX - 2, avatarY - 2, avatarSize + 4, avatarSize + 4);
                GraphicsState saved = g.Save();
                using (GraphicsPath circle = new GraphicsPath())
                {
                    circle.AddEllipse(padX, avatarY, avatarSize, avatarSize);
                    g.SetClip(circle, CombineMode.Intersect);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(avatar, new Rectangle(padX, avatarY, avatarSize, avatarSize));
                }
                g.Restore(saved);
            }

            int textX = padX + avatarSize + 14;
            int badgeReserve = 0;
            if (!String.IsNullOrEmpty(badge))
            {
                Size bs = TextRenderer.MeasureText(g, badge, badgeFont, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                int bw = bs.Width + 18;
                int bh = Math.Max(22, bs.Height + 6);
                Rectangle pill = new Rectangle(Width - padX - bw, avatarY + 2, bw, bh);
                DialogPalette.DrawRoundedRect(g, pill, bh / 2f, badgeBg, Color.FromArgb(65, badgeFg), 1f);
                TextRenderer.DrawText(g, badge, badgeFont, pill, badgeFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                badgeReserve = bw + 10;
            }

            TextRenderer.DrawText(g, title, titleFont,
                new Rectangle(textX, avatarY - 1, Math.Max(40, Width - textX - padX - badgeReserve), avatarSize / 2 + 6),
                DialogPalette.Ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, subtitle, subFont,
                new Rectangle(textX, avatarY + avatarSize / 2 + 4, Math.Max(40, Width - textX - padX), avatarSize / 2),
                DialogPalette.Muted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (avatar != null) avatar.Dispose();
                titleFont.Dispose();
                subFont.Dispose();
                badgeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class RoundedCard : Panel
    {
        private bool highlighted;

        internal bool Highlighted
        {
            get { return highlighted; }
            set { if (highlighted != value) { highlighted = value; Invalidate(); } }
        }

        internal RoundedCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = SystemInformation.HighContrast ? SystemColors.Window : DialogPalette.Card;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast) { base.OnPaintBackground(e); return; }
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : DialogPalette.Canvas);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF bounds = new RectangleF(.5f, .5f, Width - 1.5f, Height - 1.5f);
            DialogPalette.DrawRoundedRect(g, bounds, 12f, DialogPalette.Card,
                highlighted ? DialogPalette.FocusBorder : DialogPalette.CardBorder, highlighted ? 1.5f : 1f);
        }
    }

    internal sealed class PillButton : Button
    {
        private readonly ButtonTone tone;
        private bool hovered, pressed, active;

        internal bool Active
        {
            get { return active; }
            set { if (active != value) { active = value; Invalidate(); } }
        }

        internal PillButton(string text, ButtonTone tone)
        {
            this.tone = tone;
            Text = text;
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = SystemInformation.HighContrast;
            if (!SystemInformation.HighContrast)
            {
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs mevent) { base.OnMouseDown(mevent); if (mevent.Button == MouseButtons.Left) { pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs mevent) { base.OnMouseUp(mevent); pressed = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
            Graphics g = e.Graphics;
            Color clearColor = (Parent != null && Parent.BackColor.A == 255) ? Parent.BackColor : DialogPalette.Card;
            g.Clear(clearColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(1f, 1f, Width - 2.5f, Height - 2.5f);
            float radius = tone == ButtonTone.Chip ? Math.Min(Height / 2f - 1f, 13f) : 9f;

            Color bg, border, fg;
            if (!Enabled)
            {
                bg = Color.FromArgb(236, 240, 245);
                border = Color.FromArgb(215, 223, 232);
                fg = Color.FromArgb(148, 160, 175);
            }
            else if (tone == ButtonTone.Primary)
            {
                bg = pressed ? Color.FromArgb(35, 84, 152) : hovered ? Color.FromArgb(63, 126, 206) : Color.FromArgb(46, 104, 180);
                border = Color.FromArgb(38, 90, 160);
                fg = Color.White;
            }
            else if (tone == ButtonTone.Danger)
            {
                bg = pressed ? Color.FromArgb(248, 212, 220) : hovered ? Color.FromArgb(255, 227, 233) : DialogPalette.DangerBg;
                border = DialogPalette.DangerBorder;
                fg = DialogPalette.DangerText;
            }
            else if (tone == ButtonTone.Chip)
            {
                if (active)
                {
                    bg = pressed ? Color.FromArgb(202, 226, 255) : Color.FromArgb(222, 238, 255);
                    border = Color.FromArgb(88, 145, 218);
                    fg = Color.FromArgb(32, 84, 154);
                }
                else
                {
                    bg = pressed ? Color.FromArgb(228, 238, 250) : hovered ? Color.FromArgb(238, 245, 254) : Color.FromArgb(245, 248, 252);
                    border = hovered ? Color.FromArgb(165, 198, 235) : Color.FromArgb(214, 226, 240);
                    fg = DialogPalette.Ink;
                }
            }
            else
            {
                bg = pressed ? Color.FromArgb(226, 235, 246) : hovered ? Color.FromArgb(238, 245, 253) : Color.FromArgb(246, 249, 253);
                border = Color.FromArgb(204, 219, 236);
                fg = DialogPalette.Ink;
            }

            if (tone == ButtonTone.Primary && Enabled && !pressed)
            {
                using (GraphicsPath path = PetMenuTheme.Round(rect, radius))
                using (LinearGradientBrush grad = new LinearGradientBrush(rect,
                    hovered ? Color.FromArgb(74, 138, 218) : Color.FromArgb(56, 118, 198),
                    hovered ? Color.FromArgb(48, 106, 186) : Color.FromArgb(39, 93, 168),
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(grad, path);
                    using (Pen pen = new Pen(border, 1f)) g.DrawPath(pen, path);
                }
            }
            else
            {
                DialogPalette.DrawRoundedRect(g, rect, radius, bg, border, active && tone == ButtonTone.Chip ? 1.3f : 1f);
            }

            if (Focused && ShowFocusCues)
            {
                RectangleF inner = RectangleF.Inflate(rect, -2.5f, -2.5f);
                using (GraphicsPath focusPath = PetMenuTheme.Round(inner, Math.Max(4f, radius - 2f)))
                using (Pen focusPen = new Pen(tone == ButtonTone.Primary ? Color.FromArgb(190, 255, 255, 255) : DialogPalette.FocusBorder, 1f) { DashStyle = DashStyle.Dot })
                    g.DrawPath(focusPen, focusPath);
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
