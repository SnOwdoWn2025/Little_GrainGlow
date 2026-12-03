using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SuiGuang
{
    internal enum MenuMark { None, Switch, Choice }

    internal sealed class PetMenuItem : ToolStripMenuItem
    {
        internal readonly string Caption;
        internal readonly MenuMark Mark;
        internal MenuGlyph Glyph;
        internal string Detail { get; private set; }

        internal PetMenuItem(string caption, MenuGlyph glyph, MenuMark mark = MenuMark.None) : base(caption)
        {
            Caption = caption;
            Glyph = glyph;
            Mark = mark;
        }

        internal void SetDetail(string detail)
        {
            if (Detail == detail) return;
            Detail = detail;
            // Keep the status in the native menu name for screen readers and high contrast.
            Text = String.IsNullOrEmpty(detail) ? Caption : Caption + "　" + detail;
            Invalidate();
        }
    }

    internal sealed class PetMenu : ContextMenuStrip
    {
        private readonly PetMenuTheme theme;
        private readonly Header header;
        private readonly SatietyStrip satietyStrip;
        private int panelWidth;

        internal PetMenu(Icon icon) : this(new PetMenuTheme(!SystemInformation.HighContrast), icon) { }

        private PetMenu(PetMenuTheme theme, Icon icon)
        {
            this.theme = theme;
            ShowImageMargin = false;
            ShowCheckMargin = !theme.Styled;
            if (theme.Styled)
            {
                Renderer = theme.Renderer;
                DoubleBuffered = true;
            }
            else RenderMode = ToolStripRenderMode.System;

            if (icon != null)
            {
                header = new Header(theme, icon);
                Items.Add(header);
                satietyStrip = new SatietyStrip(theme);
                Items.Add(satietyStrip);
            }
        }

        internal PetMenu Submenu() { return new PetMenu(theme, null); }

        internal void AddSection(string title) { Items.Add(new Section(theme, title)); }

        internal void SetStatus(string status) { header.SetStatus(status); }

        internal void SetSatiety(int value)
        {
            if (satietyStrip != null) satietyStrip.SetValue(value);
        }

        protected override void OnOpening(CancelEventArgs e)
        {
            if (header != null) Fit(Native.DpiScale(Cursor.Position));
            base.OnOpening(e);
        }

        internal void Fit(float scale)
        {
            if (!theme.Styled) return;
            theme.SetScale(scale);
            FitItems();
        }

        private void FitItems()
        {
            SuspendLayout();
            try
            {
                int pad = theme.Px(8);
                Padding = new Padding(pad);
                int contentWidth = theme.Px(header == null ? 238 : 278);
                panelWidth = contentWidth + 2 * pad;
                foreach (ToolStripItem item in Items)
                {
                    int height = item is Header ? 65 : item is SatietyStrip ? 45 : item is Section ? 24 : item is ToolStripSeparator ? 9 : 34;
                    item.AutoSize = false;
                    item.Margin = Padding.Empty;
                    item.Size = new Size(item is PetMenuItem ? panelWidth : panelWidth - pad, theme.Px(height));
                    PetMenuItem row = item as PetMenuItem;
                    if (row != null && row.HasDropDownItems)
                    {
                        PetMenu child = row.DropDown as PetMenu;
                        if (child != null) child.FitItems();
                    }
                }
            }
            finally { ResumeLayout(true); }
            FitCorners();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            Size preferred = base.GetPreferredSize(proposedSize);
            // WinForms otherwise measures drop-down width from native text without our icons and states.
            if (panelWidth > 0) preferred.Width = panelWidth;
            return preferred;
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            FitCorners();
        }

        private void FitCorners()
        {
            if (theme == null || !theme.Styled || Width < 2 || Height < 2) return;
            using (GraphicsPath outline = PetMenuTheme.Round(new RectangleF(0, 0, Width, Height), theme.Px(15)))
                Region = new Region(outline);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !IsDisposed)
            {
                // These submenus were supplied explicitly, so the owning menu disposes them.
                foreach (ToolStripItem item in Items)
                {
                    PetMenuItem row = item as PetMenuItem;
                    if (row != null && row.HasDropDownItems)
                    {
                        PetMenu child = row.DropDown as PetMenu;
                        if (child != null) child.Dispose();
                    }
                }
            }
            base.Dispose(disposing);
            if (disposing && header != null) theme.Dispose();
        }

        private sealed class Section : ToolStripLabel
        {
            private readonly PetMenuTheme theme;
            internal Section(PetMenuTheme theme, string text) : base(text) { this.theme = theme; }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (!theme.Styled) { base.OnPaint(e); return; }
                Graphics g = e.Graphics;
                int left = Math.Max(0, theme.Px(16) - Bounds.Left);
                int textW = TextRenderer.MeasureText(g, Text, theme.Section, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                PetMenuTheme.Write(g, Text, theme.Section,
                    new Rectangle(left, theme.Px(3), textW + theme.Px(4), Height - theme.Px(3)),
                    PetMenuTheme.Muted, TextFormatFlags.Left);
                int lineLeft = left + textW + theme.Px(10);
                int lineRight = Width - theme.Px(14);
                if (lineRight > lineLeft + theme.Px(12))
                {
                    int midY = theme.Px(3) + (Height - theme.Px(3)) / 2;
                    using (Pen rule = new Pen(Color.FromArgb(222, 233, 245), theme.Scale))
                        g.DrawLine(rule, lineLeft, midY, lineRight, midY);
                }
            }
        }

        private sealed class Header : ToolStripLabel
        {
            private readonly PetMenuTheme theme;
            private readonly Bitmap avatar;
            private string status;

            internal Header(PetMenuTheme theme, Icon icon)
            {
                this.theme = theme;
                if (theme.Styled)
                    using (Icon portrait = new Icon(icon, new Size(64, 64))) avatar = portrait.ToBitmap();
                SetStatus("陪伴中");
            }

            internal void SetStatus(string value)
            {
                if (status == value) return;
                status = value;
                Text = "穗光 · " + value;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (!theme.Styled) { base.OnPaint(e); return; }
                Graphics g = e.Graphics;
                GraphicsState saved = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int pad = theme.Px(8);
                int left = Math.Max(0, pad - Bounds.Left);
                int width = Math.Min(Width - left, Owner.Width - 2 * pad);
                RectangleF banner = new RectangleF(left, theme.Px(4), width, Height - theme.Px(7));
                using (GraphicsPath corners = PetMenuTheme.Round(banner, theme.Px(12)))
                using (LinearGradientBrush paper = new LinearGradientBrush(banner,
                    Color.FromArgb(222, 240, 255), Color.FromArgb(255, 244, 214), LinearGradientMode.Horizontal))
                {
                    g.FillPath(paper, corners);
                    GraphicsState innerClip = g.Save();
                    g.SetClip(corners, CombineMode.Intersect);
                    using (SolidBrush light = new SolidBrush(Color.FromArgb(115, 255, 255, 255)))
                        g.FillEllipse(light, banner.Right - theme.Px(104), -theme.Px(50), theme.Px(162), theme.Px(96));
                    g.Restore(innerClip);
                    using (Pen rimPen = new Pen(Color.FromArgb(196, 219, 242), theme.Scale))
                        g.DrawPath(rimPen, corners);
                }
                Rectangle face = new Rectangle(left + theme.Px(11), theme.Px(11), theme.Px(43), theme.Px(43));
                using (SolidBrush avatarShadow = new SolidBrush(Color.FromArgb(30, 42, 74, 122)))
                    g.FillEllipse(avatarShadow, face.X - theme.Px(2), face.Y - theme.Px(1), face.Width + theme.Px(4), face.Height + theme.Px(4));
                using (SolidBrush rim = new SolidBrush(Color.White))
                    g.FillEllipse(rim, face.X - theme.Px(2), face.Y - theme.Px(2), face.Width + theme.Px(4), face.Height + theme.Px(4));
                GraphicsState portraitClip = g.Save();
                using (GraphicsPath circle = new GraphicsPath())
                {
                    circle.AddEllipse(face);
                    g.SetClip(circle, CombineMode.Intersect);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(avatar, face, new Rectangle(Point.Empty, avatar.Size), GraphicsUnit.Pixel);
                }
                g.Restore(portraitClip);

                // Subtle version chip on top-right of banner
                string ver = "v1.41.2";
                int verW = TextRenderer.MeasureText(g, ver, theme.Small, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + theme.Px(12);
                Rectangle verPill = new Rectangle(left + width - verW - theme.Px(10), theme.Px(12), verW, theme.Px(18));
                PetMenuTheme.Fill(g, verPill, theme.Px(9), Color.FromArgb(150, 255, 255, 255));
                PetMenuTheme.Write(g, ver, theme.Small, verPill, PetMenuTheme.Muted, TextFormatFlags.HorizontalCenter);

                PetMenuTheme.Write(g, "穗光", theme.Title,
                    new Rectangle(left + theme.Px(64), theme.Px(8), width - verW - theme.Px(82), theme.Px(28)),
                    PetMenuTheme.Ink, TextFormatFlags.Left);

                // Dynamic color-coded status pill
                Color dotColor = PetMenuTheme.Leaf;
                Color pillBg = Color.FromArgb(175, 255, 255, 255);
                if (status == "正在专注") dotColor = Color.FromArgb(46, 114, 194);
                else if (status == "专注间休息") dotColor = Color.FromArgb(191, 126, 36);
                else if (status == "安静看书") dotColor = Color.FromArgb(95, 115, 168);
                else if (status == "休息中") dotColor = Color.FromArgb(115, 102, 174);
                else if (status == "饥肠辘辘") dotColor = Color.FromArgb(214, 78, 92);
                else if (status == "计时已暂停" || status == "已隐藏") dotColor = Color.FromArgb(120, 134, 152);

                int stW = TextRenderer.MeasureText(g, status, theme.Small, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                int pillW = Math.Min(width - theme.Px(76), stW + theme.Px(24));
                Rectangle statusPill = new Rectangle(left + theme.Px(63), theme.Px(37), pillW, theme.Px(20));
                PetMenuTheme.Fill(g, statusPill, theme.Px(10), pillBg);
                using (SolidBrush dot = new SolidBrush(dotColor))
                    g.FillEllipse(dot, statusPill.X + theme.Px(7), statusPill.Y + theme.Px(7), theme.Px(6), theme.Px(6));
                PetMenuTheme.Write(g, status, theme.Small,
                    new Rectangle(statusPill.X + theme.Px(17), statusPill.Y, statusPill.Width - theme.Px(22), statusPill.Height),
                    PetMenuTheme.Ink, TextFormatFlags.Left);
                g.Restore(saved);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing && avatar != null) avatar.Dispose();
                base.Dispose(disposing);
            }
        }

        private sealed class SatietyStrip : ToolStripLabel
        {
            private readonly PetMenuTheme theme;
            private int value = SatietySystem.DefaultSatiety;

            internal SatietyStrip(PetMenuTheme theme) : base("饱食度")
            {
                this.theme = theme;
                SetValue(SatietySystem.DefaultSatiety);
            }

            internal void SetValue(int next)
            {
                int clamped = SatietySystem.Clamp(next);
                value = clamped;
                Text = String.Format("饱食度 {0}/100 · {1}", clamped, SatietySystem.StatusLabel(clamped));
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (!theme.Styled) { base.OnPaint(e); return; }
                Graphics g = e.Graphics;
                GraphicsState saved = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int pad = theme.Px(8);
                int left = Math.Max(0, pad - Bounds.Left);
                int width = Math.Min(Width - left, Owner.Width - 2 * pad);
                RectangleF card = new RectangleF(left, theme.Px(2), width, Height - theme.Px(5));
                Color accent = SatietySystem.StatusColor(value);
                Color cardBg = value < SatietySystem.HungryThreshold
                    ? Color.FromArgb(255, 244, 245) : Color.FromArgb(245, 249, 254);
                Color cardBorder = value < SatietySystem.HungryThreshold
                    ? Color.FromArgb(242, 200, 206) : Color.FromArgb(215, 228, 243);

                using (GraphicsPath bgPath = PetMenuTheme.Round(card, theme.Px(10)))
                using (SolidBrush fill = new SolidBrush(cardBg))
                using (Pen rim = new Pen(cardBorder, theme.Scale))
                {
                    g.FillPath(fill, bgPath);
                    g.DrawPath(rim, bgPath);
                }

                // Top row: label + status chip + numeric readout
                int innerLeft = left + theme.Px(10);
                int innerRight = left + width - theme.Px(10);
                int topY = theme.Px(5);
                PetMenuTheme.Write(g, "饱食度", theme.Section,
                    new Rectangle(innerLeft, topY, theme.Px(46), theme.Px(17)), PetMenuTheme.Ink, TextFormatFlags.Left);

                string tag = SatietySystem.StatusLabel(value);
                int tagW = TextRenderer.MeasureText(g, tag, theme.Small, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + theme.Px(12);
                Rectangle tagRect = new Rectangle(innerLeft + theme.Px(46), topY + theme.Px(1), tagW, theme.Px(15));
                PetMenuTheme.Fill(g, tagRect, theme.Px(7), Color.FromArgb(30, accent));
                PetMenuTheme.Write(g, tag, theme.Small, tagRect, accent, TextFormatFlags.HorizontalCenter);

                string numText = value + " / 100";
                PetMenuTheme.Write(g, numText, theme.Section,
                    new Rectangle(innerRight - theme.Px(68), topY, theme.Px(68), theme.Px(17)),
                    accent, TextFormatFlags.Right);

                // Progress bar track + gradient fill + 30% hungry threshold tick
                int barY = theme.Px(26);
                int barH = theme.Px(8);
                int barW = Math.Max(20, innerRight - innerLeft);
                RectangleF track = new RectangleF(innerLeft, barY, barW, barH);
                PetMenuTheme.Fill(g, track, barH / 2f, Color.FromArgb(224, 233, 243));

                if (value > 0)
                {
                    float fillW = Math.Max(barH, barW * (value / 100f));
                    RectangleF barRect = new RectangleF(innerLeft, barY, Math.Min(barW, fillW), barH);
                    Color lightAccent = Color.FromArgb(
                        Math.Min(255, accent.R + 46), Math.Min(255, accent.G + 46), Math.Min(255, accent.B + 32));
                    using (GraphicsPath fillPath = PetMenuTheme.Round(barRect, barH / 2f))
                    using (LinearGradientBrush grad = new LinearGradientBrush(barRect, lightAccent, accent, LinearGradientMode.Horizontal))
                        g.FillPath(grad, fillPath);
                }

                // Subtle 30% hungry threshold marker
                float tickX = innerLeft + barW * (SatietySystem.HungryThreshold / 100f);
                Color tickColor = value >= SatietySystem.HungryThreshold
                    ? Color.FromArgb(165, 255, 255, 255)
                    : Color.FromArgb(155, 214, 112, 122);
                using (Pen tick = new Pen(tickColor, Math.Max(1f, theme.Scale * 1.2f)))
                    g.DrawLine(tick, tickX, barY + theme.Px(1), tickX, barY + barH - theme.Px(1));

                g.Restore(saved);
            }
        }
    }
}
