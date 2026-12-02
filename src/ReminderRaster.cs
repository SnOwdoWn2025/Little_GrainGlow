using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace SuiGuang
{
    internal sealed class ReminderRaster
    {
        internal readonly int[] Pixels;
        internal readonly int Width, Height;

        internal ReminderRaster(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new int[width * height];
        }

        internal ReminderRaster(Bitmap bitmap) : this(bitmap.Width, bitmap.Height)
        {
            Transfer(bitmap, Pixels, false);
        }

        internal void PaintScaled(int[] canvas, Size screen, PointF origin, float zoom, Rectangle region, bool over)
        {
            int left = Math.Max(0, (int)Math.Ceiling(origin.X + region.Left * zoom - .5f));
            int top = Math.Max(0, (int)Math.Ceiling(origin.Y + region.Top * zoom - .5f));
            int right = Math.Min(screen.Width, (int)Math.Ceiling(origin.X + region.Right * zoom - .5f));
            int bottom = Math.Min(screen.Height, (int)Math.Ceiling(origin.Y + region.Bottom * zoom - .5f));
            if (left >= right || top >= bottom) return;

            float inverse = 1 / zoom;
            const int Fixed = 65536;
            int startX = (int)Math.Round(((left + .5f - origin.X) * inverse - .5f) * Fixed);
            int step = (int)Math.Round(inverse * Fixed);
            for (int y = top; y < bottom; y++)
            {
                float v = (y + .5f - origin.Y) * inverse - .5f;
                if (v < 0 || v >= Height - 1) continue;
                int line = (int)v;
                int sourceRow = line * Width;
                int fy = (int)((v - line) * 256);
                int dest = y * screen.Width + left, u = startX;
                for (int x = left; x < right; x++, u += step, dest++)
                {
                    int column = u >> 16;
                    if (column < 0 || column >= Width - 1) continue;
                    int source = sourceRow + column, fx = (u >> 8) & 255;
                    int a = Pixels[source], b = Pixels[source + 1];
                    int c = Pixels[source + Width], d = Pixels[source + Width + 1];
                    if ((a | b | c | d) == 0) continue;
                    int value = SpriteDeformer.Mix(SpriteDeformer.Mix(a, b, fx), SpriteDeformer.Mix(c, d, fx), fy);
                    canvas[dest] = over ? Over(value, canvas[dest]) : value;
                }
            }
        }

        internal void PaintTurned(int[] canvas, Size screen, PointF pivot, RectangleF prop,
            float scale, float cosine, float sine)
        {
            PointF a = Project(pivot, prop.Left, prop.Top, scale, cosine, sine);
            PointF b = Project(pivot, prop.Right, prop.Top, scale, cosine, sine);
            PointF c = Project(pivot, prop.Left, prop.Bottom, scale, cosine, sine);
            PointF d = Project(pivot, prop.Right, prop.Bottom, scale, cosine, sine);
            int left = Math.Max(0, (int)Math.Floor(Math.Min(Math.Min(a.X, b.X), Math.Min(c.X, d.X))));
            int top = Math.Max(0, (int)Math.Floor(Math.Min(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y))));
            int right = Math.Min(screen.Width, (int)Math.Ceiling(Math.Max(Math.Max(a.X, b.X), Math.Max(c.X, d.X))));
            int bottom = Math.Min(screen.Height, (int)Math.Ceiling(Math.Max(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y))));
            float sx = Width / (prop.Width * scale), sy = Height / (prop.Height * scale);
            float cutX = prop.Left * Width / prop.Width + .5f, cutY = prop.Top * Height / prop.Height + .5f;
            float advanceX = cosine * sx, advanceY = -sine * sy;
            float start = left + .5f - pivot.X;
            for (int y = top; y < bottom; y++)
            {
                float offset = y + .5f - pivot.Y;
                float u = (start * cosine + offset * sine) * sx - cutX;
                float v = (offset * cosine - start * sine) * sy - cutY;
                int index = y * screen.Width + left;
                for (int x = left; x < right; x++, index++, u += advanceX, v += advanceY)
                {
                    if (u < 0 || v < 0 || u >= Width - 1 || v >= Height - 1) continue;
                    int value = Sample(u, v);
                    if (value != 0) canvas[index] = Over(value, canvas[index]);
                }
            }
        }

        private static PointF Project(PointF origin, float x, float y, float scale, float cosine, float sine)
        {
            return new PointF(origin.X + scale * (x * cosine - y * sine),
                origin.Y + scale * (x * sine + y * cosine));
        }

        private int Sample(float x, float y)
        {
            int column = (int)x, row = (int)y, at = row * Width + column;
            int fx = (int)((x - column) * 256), fy = (int)((y - row) * 256);
            return SpriteDeformer.Mix(SpriteDeformer.Mix(Pixels[at], Pixels[at + 1], fx),
                SpriteDeformer.Mix(Pixels[at + Width], Pixels[at + Width + 1], fx), fy);
        }

        private static int Over(int source, int backdrop)
        {
            uint ink = (uint)source, baseColor = (uint)backdrop, opacity = ink >> 24;
            if (opacity == 255 || backdrop == 0) return source;
            if (opacity == 0) return backdrop;
            const uint pairs = 0x00ff00ff;
            uint remainder = 256 - opacity;
            uint rb = (ink & pairs) + ((((baseColor & pairs) * remainder) >> 8) & pairs);
            uint ag = ((ink >> 8) & pairs) + (((((baseColor >> 8) & pairs) * remainder) >> 8) & pairs);
            return (int)(rb | (ag << 8));
        }

        internal static void Transfer(Bitmap bitmap, int[] pixels, bool write)
        {
            int width = bitmap.Width, height = bitmap.Height;
            BitmapData map = bitmap.LockBits(new Rectangle(0, 0, width, height),
                write ? ImageLockMode.WriteOnly : ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                if (map.Stride == width * 4)
                {
                    if (write) Marshal.Copy(pixels, 0, map.Scan0, pixels.Length);
                    else Marshal.Copy(map.Scan0, pixels, 0, pixels.Length);
                }
                else for (int y = 0; y < height; y++)
                {
                    IntPtr scan = IntPtr.Add(map.Scan0, y * map.Stride);
                    if (write) Marshal.Copy(pixels, y * width, scan, width);
                    else Marshal.Copy(scan, pixels, y * width, width);
                }
            }
            finally { bitmap.UnlockBits(map); }
        }
    }
}
