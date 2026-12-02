using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SuiGuang
{
    internal sealed class MouthSkin : IDisposable
    {
        private readonly Rectangle bounds;
        private readonly Bitmap texture;

        internal MouthSkin(Bitmap sprite, PointF[] outline, Point[] samples)
        {
            using (GraphicsPath contour = new GraphicsPath())
            {
                contour.AddClosedCurve(outline, .35f);
                RectangleF extent = contour.GetBounds();
                extent.Inflate(5, 5);
                bounds = Rectangle.FromLTRB((int)Math.Floor(extent.Left), (int)Math.Floor(extent.Top),
                    (int)Math.Ceiling(extent.Right), (int)Math.Ceiling(extent.Bottom));
                texture = Reconstruct(sprite, bounds, FeatheredMask(contour, bounds), samples);
            }
        }

        private static byte[] FeatheredMask(GraphicsPath contour, Rectangle bounds)
        {
            int width = bounds.Width, height = bounds.Height;
            byte[] mask = new byte[width * height];
            using (Bitmap matte = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            using (Graphics graphics = Graphics.FromImage(matte))
            using (Pen outer = new Pen(Color.FromArgb(45, Color.White), 5.6f) { LineJoin = LineJoin.Round })
            using (Pen inner = new Pen(Color.FromArgb(118, Color.White), 3.7f) { LineJoin = LineJoin.Round })
            using (Pen core = new Pen(Color.White, 2.0f) { LineJoin = LineJoin.Round })
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TranslateTransform(-bounds.X, -bounds.Y);
                graphics.DrawPath(outer, contour);
                graphics.DrawPath(inner, contour);
                graphics.DrawPath(core, contour);
                graphics.FillPath(Brushes.White, contour);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                        mask[y * width + x] = matte.GetPixel(x, y).A;
            }
            return mask;
        }

        private static Bitmap Reconstruct(Bitmap sprite, Rectangle bounds, byte[] mask, Point[] samples)
        {
            int width = bounds.Width, height = bounds.Height;
            float[] red = new float[mask.Length], green = new float[mask.Length], blue = new float[mask.Length];
            Color[] colors = new Color[samples.Length];
            for (int i = 0; i < colors.Length; i++) colors[i] = sprite.GetPixel(samples[i].X, samples[i].Y);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int offset = y * width + x;
                    int spriteX = bounds.X + x, spriteY = bounds.Y + y;
                    Color original = sprite.GetPixel(spriteX, spriteY);
                    bool skinTone = original.R >= 245 && original.R - original.G >= 12 && original.R - original.G <= 87 &&
                        original.G - original.B >= 7 && original.G - original.B <= 24;
                    Color basis = skinTone ? original : LocalTone(samples, colors, spriteX, spriteY);
                    red[offset] = basis.R;
                    green[offset] = basis.G;
                    blue[offset] = basis.B;
                }
            }

            // Diffuse the original skin tones into the lip area while keeping the perimeter fixed.
            for (int pass = 0; pass < 220; pass++)
            {
                for (int y = 1; y < height - 1; y++)
                {
                    for (int x = 1; x < width - 1; x++)
                    {
                        int p = y * width + x;
                        if (mask[p] == 0) continue;
                        red[p] += .41f * (red[p - 1] + red[p + 1] + red[p - width] + red[p + width] - 4 * red[p]);
                        green[p] += .41f * (green[p - 1] + green[p + 1] + green[p - width] + green[p + width] - 4 * green[p]);
                        blue[p] += .41f * (blue[p - 1] + blue[p + 1] + blue[p - width] + blue[p + width] - 4 * blue[p]);
                    }
                }
            }

            Bitmap skin = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int p = y * width + x;
                    if (mask[p] == 0) continue;
                    int alpha = mask[p];
                    if (alpha < 250)
                    {
                        Color original = sprite.GetPixel(bounds.X + x, bounds.Y + y);
                        // In the feathered fringe, keep strands whose gold has more blue contrast than skin.
                        alpha = (int)(alpha * (1 - .82f * ChibiMotion.Ease((original.G - original.B - 24) / 17.0)));
                    }
                    skin.SetPixel(x, y, Color.FromArgb(alpha, ToByte(red[p]), ToByte(green[p]), ToByte(blue[p])));
                }
            }
            return skin;
        }

        private static Color LocalTone(Point[] samples, Color[] colors, int x, int y)
        {
            double total = 0, red = 0, green = 0, blue = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                int dx = x - samples[i].X, dy = y - samples[i].Y;
                double distance = 12 + dx * dx + dy * dy;
                double weight = 1 / (distance * distance);
                total += weight;
                red += weight * colors[i].R;
                green += weight * colors[i].G;
                blue += weight * colors[i].B;
            }
            return Color.FromArgb((int)Math.Round(red / total), (int)Math.Round(green / total), (int)Math.Round(blue / total));
        }

        private static int ToByte(float value)
        {
            return Math.Max(0, Math.Min(255, (int)Math.Round(value)));
        }

        internal void Draw(Graphics graphics, float opacity)
        {
            if (opacity >= 1)
            {
                graphics.DrawImage(texture, bounds, 0, 0, texture.Width, texture.Height, GraphicsUnit.Pixel);
                return;
            }
            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                graphics.DrawImage(texture, bounds, 0, 0, texture.Width, texture.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        public void Dispose() { texture.Dispose(); }
    }
}
