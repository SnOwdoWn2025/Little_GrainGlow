using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SuiGuang
{
    internal sealed class PetMenuTheme : IDisposable
    {
        internal static readonly Color Ink = Color.FromArgb(40, 59, 85);
        internal static readonly Color Muted = Color.FromArgb(79, 104, 130);
        internal static readonly Color Leaf = Color.FromArgb(70, 133, 104);
        private static readonly Color Paper = Color.FromArgb(249, 252, 255);
        private static readonly Color Line = Color.FromArgb(210, 225, 241);
        private static readonly Color Dim = Color.FromArgb(115, 131, 149);
        private static readonly Color Blue = Color.FromArgb(53, 106, 170);
        private static readonly Color Rose = Color.FromArgb(151, 68, 86);
        private static readonly Color Gold = Color.FromArgb(153, 101, 28);
        internal readonly bool Styled;
        internal readonly ToolStripRenderer Renderer;
        internal Font Title { get; private set; }
        internal Font Body { get; private set; }
        internal Font Section { get; private set; }
        internal Font Small { get; private set; }
        internal float Scale { get; private set; }

        internal PetMenuTheme(bool styled)
        {
            Styled = styled;
            if (styled)
            {
                Renderer = new MenuRenderer(this);
                SetScale(1);
            }
        }

        internal void SetScale(float scale)
        {
            if (Math.Abs(Scale - scale) < .001f) return;
            Dispose();
            Scale = scale;
            Title = FontAt(20, FontStyle.Bold);
            Body = FontAt(13.5f, FontStyle.Regular);
            Section = FontAt(11.5f, FontStyle.Bold);
            Small = FontAt(11.5f, FontStyle.Regular);
        }

        private Font FontAt(float pixels, FontStyle weight)
        {
            return new Font("Microsoft YaHei UI", pixels * Scale, weight, GraphicsUnit.Pixel);
        }

        internal int Px(float value) { return (int)Math.Round(value * Scale); }

        internal static GraphicsPath Round(RectangleF area, float radius)
        {
            float d = Math.Min(Math.Min(area.Width, area.Height), radius * 2);
            GraphicsPath path = new GraphicsPath();
            path.AddArc(area.Left, area.Top, d, d, 180, 90);
            path.AddArc(area.Right - d, area.Top, d, d, 270, 90);
            path.AddArc(area.Right - d, area.Bottom - d, d, d, 0, 90);
            path.AddArc(area.Left, area.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        internal static void Fill(Graphics g, RectangleF area, float radius, Color color)
        {
            using (GraphicsPath path = Round(area, radius))
            using (SolidBrush brush = new SolidBrush(color)) g.FillPath(brush, path);
        }

        private const TextFormatFlags TextFlags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
            TextFormatFlags.PreserveGraphicsClipping;

        internal static void Write(Graphics g, string text, Font font, Rectangle area, Color color, TextFormatFlags alignment)
        {
            if (area.Width > 0 && area.Height > 0)
                TextRenderer.DrawText(g, text, font, area, color, TextFlags | alignment);
        }

        public void Dispose()
        {
            if (Title != null) Title.Dispose();
            if (Body != null) Body.Dispose();
            if (Section != null) Section.Dispose();
            if (Small != null) Small.Dispose();
        }

        private sealed class MenuRenderer : ToolStripRenderer
        {
            private readonly PetMenuTheme theme;
            internal MenuRenderer(PetMenuTheme theme) { this.theme = theme; }

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                Rectangle bounds = e.AffectedBounds;
                if (bounds.Width <= 0 || bounds.Height <= 0) return;
                using (LinearGradientBrush brush = new LinearGradientBrush(bounds,
                    Color.FromArgb(252, 253, 255), Color.FromArgb(247, 250, 254), LinearGradientMode.Vertical))
                    e.Graphics.FillRectangle(brush, bounds);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if (e.ToolStrip.Width < 4 || e.ToolStrip.Height < 4) return;
                Graphics g = e.Graphics;
                GraphicsState saved = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen inner = new Pen(Color.FromArgb(215, 255, 255, 255), theme.Scale))
                using (GraphicsPath innerRim = Round(new RectangleF(1.7f, 1.7f, e.ToolStrip.Width - 3.4f,
                    e.ToolStrip.Height - 3.4f), theme.Px(14)))
                    g.DrawPath(inner, innerRim);
                using (Pen border = new Pen(Color.FromArgb(196, 214, 234), theme.Scale))
                using (GraphicsPath rim = Round(new RectangleF(.65f, .65f, e.ToolStrip.Width - 1.3f,
                    e.ToolStrip.Height - 1.3f), theme.Px(15))) g.DrawPath(border, rim);
                g.Restore(saved);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int middle = e.Item.Height / 2;
                using (Pen pen = new Pen(Line, theme.Scale))
                    e.Graphics.DrawLine(pen, theme.Px(13), middle, e.Item.Width - theme.Px(13), middle);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (!(e.Item is PetMenuItem)) base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                if (!(e.Item is PetMenuItem)) base.OnRenderArrow(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                if (!(e.Item is PetMenuItem)) base.OnRenderItemCheck(e);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                PetMenuItem row = e.Item as PetMenuItem;
                if (row == null) { base.OnRenderMenuItemBackground(e); return; }
                Graphics g = e.Graphics;
                GraphicsState saved = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int width = row.Width, height = row.Height;
                int inset = theme.Px(8);
                bool danger = row.Glyph == MenuGlyph.Exit;
                bool active = row.Enabled && (row.Selected || row.Pressed);
                if (active)
                {
                    RectangleF hi = new RectangleF(inset, theme.Px(1), width - 2 * inset, height - theme.Px(2));
                    Fill(g, hi, theme.Px(9), danger ? Color.FromArgb(255, 234, 239) : Color.FromArgb(231, 243, 255));
                    using (GraphicsPath rimPath = Round(hi, theme.Px(9)))
                    using (Pen hiBorder = new Pen(danger ? Color.FromArgb(241, 194, 205) : Color.FromArgb(186, 214, 246), theme.Scale))
                        g.DrawPath(hiBorder, rimPath);
                }

                if (row.Glyph != MenuGlyph.None) DrawIcon(g, row, height);
                int right = width - theme.Px(16);
                if (row.HasDropDownItems)
                {
                    DrawArrow(g, right, height / 2, row.Enabled ? Blue : Dim);
                    right -= theme.Px(18);
                }
                if (row.Mark != MenuMark.None)
                {
                    DrawMark(g, row, right, height / 2);
                    right -= theme.Px(row.Mark == MenuMark.Switch ? 39 : 24);
                }

                if (!String.IsNullOrEmpty(row.Detail))
                {
                    int labelWidth = TextRenderer.MeasureText(g, row.Detail, theme.Small, Size.Empty,
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
                    int chipWidth = Math.Min(theme.Px(124), labelWidth + theme.Px(14));
                    int chipHeight = theme.Px(20);
                    Rectangle chip = new Rectangle(right - chipWidth, (height - chipHeight) / 2, chipWidth, chipHeight);
                    Color chipBg = Color.FromArgb(236, 243, 251);
                    Color chipFg = Muted;
                    if (row.Enabled)
                    {
                        if (row.Glyph == MenuGlyph.Focus || row.Glyph == MenuGlyph.CustomTime)
                        {
                            chipBg = Color.FromArgb(228, 241, 255);
                            chipFg = Blue;
                        }
                        else if (row.Glyph == MenuGlyph.Bell)
                        {
                            chipBg = Color.FromArgb(255, 243, 217);
                            chipFg = Gold;
                        }
                        else if (row.Glyph == MenuGlyph.Pantry)
                        {
                            chipBg = Color.FromArgb(255, 241, 224);
                            chipFg = Color.FromArgb(174, 96, 34);
                        }
                        else if (row.Glyph == MenuGlyph.Candy)
                        {
                            bool maxed = row.Detail.EndsWith("/5", StringComparison.Ordinal) && row.Detail.Contains("5/5");
                            chipBg = maxed ? Color.FromArgb(253, 234, 239) : Color.FromArgb(255, 244, 219);
                            chipFg = maxed ? Rose : Gold;
                        }
                    }
                    Fill(g, chip, theme.Px(8), chipBg);
                    Write(g, row.Detail, theme.Small, new Rectangle(chip.X + theme.Px(4), chip.Y,
                        chip.Width - theme.Px(8), chip.Height), row.Enabled ? chipFg : Dim, TextFormatFlags.HorizontalCenter);
                    right = chip.Left - theme.Px(9);
                }

                int x = theme.Px(row.Glyph == MenuGlyph.None ? 19 : 51);
                string text = row.Detail == null ? row.Text : row.Caption;
                Write(g, text, theme.Body, new Rectangle(x, 0, right - x, height),
                    row.Enabled ? (danger ? Rose : Ink) : Dim, TextFormatFlags.Left);
                g.Restore(saved);
            }

            private void DrawIcon(Graphics g, PetMenuItem row, int height)
            {
                Color tint = Blue, tile = Color.FromArgb(228, 240, 255);
                switch (row.Glyph)
                {
                    case MenuGlyph.Pat:
                    case MenuGlyph.Exit: tint = Rose; tile = Color.FromArgb(251, 231, 237); break;
                    case MenuGlyph.Candy:
                    case MenuGlyph.Bell: tint = Gold; tile = Color.FromArgb(255, 241, 211); break;
                    case MenuGlyph.Pantry: tint = Color.FromArgb(182, 98, 36); tile = Color.FromArgb(255, 238, 218); break;
                    case MenuGlyph.Book:
                    case MenuGlyph.Walk: tint = Leaf; tile = Color.FromArgb(227, 244, 233); break;
                }
                if (!row.Enabled) { tint = Dim; tile = Color.FromArgb(237, 242, 247); }
                int box = theme.Px(24), x = theme.Px(16), y = (height - box) / 2;
                Fill(g, new Rectangle(x, y, box, box), theme.Px(7), tile);
                GraphicsState glyph = g.Save();
                g.TranslateTransform(x + (box - 18 * theme.Scale) / 2, y + (box - 18 * theme.Scale) / 2);
                g.ScaleTransform(theme.Scale, theme.Scale);
                MenuIcons.Draw(g, row.Glyph, tint);
                g.Restore(glyph);
            }

            private void DrawArrow(Graphics g, int right, int center, Color color)
            {
                using (Pen pen = new Pen(color, theme.Px(1.5f)) { StartCap = LineCap.Round, EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round })
                {
                    int x = right - theme.Px(6);
                    g.DrawLines(pen, new[] { new Point(x, center - theme.Px(4)),
                        new Point(x + theme.Px(4), center), new Point(x, center + theme.Px(4)) });
                }
            }

            private void DrawMark(Graphics g, PetMenuItem row, int right, int center)
            {
                if (row.Mark == MenuMark.Choice)
                {
                    int diameter = theme.Px(13);
                    using (Pen pen = new Pen(row.Checked ? Blue : Line, theme.Scale))
                        g.DrawEllipse(pen, right - diameter, center - diameter / 2, diameter, diameter);
                    if (row.Checked)
                    {
                        using (SolidBrush ink = new SolidBrush(Blue))
                            g.FillEllipse(ink, right - theme.Px(10), center - theme.Px(3.5f), theme.Px(7), theme.Px(7));
                    }
                    return;
                }

                int width = theme.Px(32), height = theme.Px(17), gap = theme.Px(2.5f);
                int left = right - width, top = center - height / 2, knob = height - 2 * gap;
                Color track = row.Checked ? (row.Enabled ? Leaf : Color.FromArgb(155, 179, 168)) :
                    Color.FromArgb(182, 198, 215);
                Fill(g, new Rectangle(left, top, width, height), height / 2f, track);
                int kx = row.Checked ? right - gap - knob : left + gap;
                using (SolidBrush drop = new SolidBrush(Color.FromArgb(42, 32, 54, 84)))
                    g.FillEllipse(drop, kx, top + gap + theme.Px(.8f), knob, knob);
                using (SolidBrush brush = new SolidBrush(Color.White))
                    g.FillEllipse(brush, kx, top + gap, knob, knob);
            }
        }
    }
}
