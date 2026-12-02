using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;

namespace SuiGuang
{
    internal sealed class WalkLegMesh
    {
        private const int Width = SpriteDeformer.Width;
        private const int Height = SpriteDeformer.Height;
        private const int Spacing = 5;

        private struct Vertex
        {
            internal PointF Source;
            internal float Shin, Shoe;
        }

        private struct Turn
        {
            private float a, b, x, y;

            internal static Turn At(PointF source, PointF destination, double angle, float scale)
            {
                float a = (float)(Math.Cos(angle) * scale), b = (float)(Math.Sin(angle) * scale);
                return new Turn {
                    a = a,
                    b = b,
                    x = destination.X - a * source.X + b * source.Y,
                    y = destination.Y - b * source.X - a * source.Y
                };
            }

            internal PointF Apply(PointF p) { return new PointF(a * p.X - b * p.Y + x, b * p.X + a * p.Y + y); }
        }

        private readonly PointF hip, knee, ankle;
        private readonly float upper, lower, restLength;
        private readonly double sourcePitch;
        private readonly int columns, rows;
        private readonly int[] texture;
        private readonly Vertex[] mesh;
        private readonly PointF[] points;
        private readonly PointF[] sole = new PointF[49];

        internal WalkLegMesh(string name, PointF hip, PointF knee, PointF ankle, float paintedPitch, float shade)
            : this(Load(name, shade), hip, knee, ankle, paintedPitch)
        {
        }

        internal WalkLegMesh(Bitmap layer, PointF hip, PointF knee, PointF ankle)
            : this(ReadLayer(layer), hip, knee, ankle, 0)
        {
        }

        private WalkLegMesh(int[] pixels, PointF hip, PointF knee, PointF ankle, float paintedPitch)
        {
            this.hip = hip;
            this.knee = knee;
            this.ankle = ankle;
            sourcePitch = paintedPitch * Math.PI / 180;
            upper = Length(Subtract(knee, hip));
            lower = Length(Subtract(ankle, knee));
            restLength = upper + lower;
            texture = pixels;
            Rectangle bounds = Bounds(texture);
            bounds.Inflate(4, 4);
            columns = (bounds.Width + Spacing - 1) / Spacing + 1;
            rows = (bounds.Height + Spacing - 1) / Spacing + 1;
            mesh = new Vertex[columns * rows];
            points = new PointF[mesh.Length];
            PointF thighAxis = Unit(Subtract(knee, hip)), shinAxis = Unit(Subtract(ankle, knee));
            PointF kneeAxis = Unit(new PointF(thighAxis.X + shinAxis.X, thighAxis.Y + shinAxis.Y));
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    PointF p = new PointF(bounds.Left + x * Spacing, bounds.Top + y * Spacing);
                    mesh[y * columns + x] = new Vertex {
                        Source = p,
                        Shin = ChibiMotion.Ease((Dot(Subtract(p, knee), kneeAxis) + 14) / 28),
                        Shoe = ChibiMotion.Ease((Dot(Subtract(p, ankle), shinAxis) + 8) / 16)
                    };
                }
            TraceSole(bounds);
        }

        internal PointF FootAt(WalkFoot foot, float inward, float groundBias)
        {
            float z = Math.Max(0, Math.Min(47.999f, foot.Pitch + 24));
            int lowerIndex = (int)z;
            PointF contact = Mix(sole[lowerIndex], sole[lowerIndex + 1], z - lowerIndex);
            return new PointF(SpriteDeformer.Center + inward + foot.X / SpriteDeformer.Scale - contact.X,
                SpriteDeformer.Floor - groundBias + foot.Y / SpriteDeformer.Scale - contact.Y);
        }

        internal float ReachY(float hipX, PointF targetAnkle)
        {
            float dx = targetAnkle.X - hipX;
            float reach = restLength - .35f;
            return targetAnkle.Y - (float)Math.Sqrt(Math.Max(1, reach * reach - dx * dx));
        }

        internal Rectangle Draw(int[] destination, PointF top, PointF end, float pitch, bool keepLength = false,
            float bendSide = 1)
        {
            PointF axis = Subtract(end, top);
            float length = Math.Max(1, Length(axis));

            // Absorb part of swing-leg shortening as gentle 3/4 foreshortening so the chibi knee
            // bends softly instead of collapsing into an acute mechanical zigzag.
            float limbScale = 1f;
            float shortening = restLength - length;
            if (!keepLength && shortening > 0)
            {
                float bendMargin = Math.Min(shortening, .28f + .26f * shortening);
                limbScale = Math.Max(.91f, (length + bendMargin) / restLength);
            }
            float effUpper = upper * limbScale;
            float effLower = lower * limbScale;
            float reach = Math.Max(Math.Abs(effUpper - effLower) + .05f, Math.Min(length, effUpper + effLower - .05f));
            float along = (reach * reach + effUpper * effUpper - effLower * effLower) / (2 * reach);
            float bend = bendSide * (float)Math.Sqrt(Math.Max(0, effUpper * effUpper - along * along));
            PointF fold = new PointF(top.X + (axis.X * along + axis.Y * bend) / length,
                top.Y + (axis.Y * along - axis.X * bend) / length);

            double thighAngle = Angle(Subtract(fold, top)) - Angle(Subtract(knee, hip));
            double shinAngle = Angle(Subtract(end, fold)) - Angle(Subtract(ankle, knee));
            double shoeAngle = pitch * Math.PI / 180 - sourcePitch;
            Turn thigh = Turn.At(knee, fold, thighAngle, limbScale);
            Turn shin = Turn.At(ankle, end, shinAngle, limbScale);
            Turn shoe = Turn.At(ankle, end, shoeAngle, 1f);
            float left = Width, right = 0, topEdge = Height, bottom = 0;
            for (int i = 0; i < mesh.Length; i++)
            {
                Vertex v = mesh[i];
                Turn turn;
                if (v.Shoe >= .999f) turn = shoe;
                else if (v.Shoe > .001f)
                    turn = Turn.At(ankle, end, BlendAngle(shinAngle, shoeAngle, v.Shoe), limbScale + (1 - limbScale) * v.Shoe);
                else if (v.Shin >= .999f) turn = shin;
                else if (v.Shin > .001f)
                    turn = Turn.At(knee, fold, BlendAngle(thighAngle, shinAngle, v.Shin), limbScale);
                else turn = thigh;
                PointF p = turn.Apply(v.Source);
                points[i] = p;
                left = Math.Min(left, p.X);
                right = Math.Max(right, p.X);
                topEdge = Math.Min(topEdge, p.Y);
                bottom = Math.Max(bottom, p.Y);
            }

            for (int y = 0; y < rows - 1; y++)
                for (int x = 0; x < columns - 1; x++)
                {
                    int a = y * columns + x, b = a + 1, c = a + columns, d = c + 1;
                    Paint(destination, a, b, c);
                    Paint(destination, b, d, c);
                }
            return Rectangle.Intersect(new Rectangle(0, 0, Width, Height), Rectangle.FromLTRB(
                (int)Math.Floor(left) - 2, (int)Math.Floor(topEdge) - 2,
                (int)Math.Ceiling(right) + 2, (int)Math.Ceiling(bottom) + 2));
        }

        private void TraceSole(Rectangle bounds)
        {
            for (int i = 0; i < sole.Length; i++)
            {
                double angle = (i - 24) * Math.PI / 180;
                Turn turn = Turn.At(ankle, PointF.Empty, angle - sourcePitch, 1f);
                Turn flat = Turn.At(ankle, PointF.Empty, -sourcePitch, 1f);
                float bottom = float.MinValue, slide = 0;
                for (int x = Math.Max(0, bounds.Left); x < Math.Min(Width, bounds.Right); x++)
                    for (int y = Math.Min(Height - 1, bounds.Bottom - 1); y > ankle.Y + 2; y--)
                    {
                        if ((uint)texture[y * Width + x] >> 24 < 100) continue;
                        PointF source = new PointF(x + .5f, y + .5f);
                        PointF p = turn.Apply(source);
                        if (p.Y > bottom)
                        {
                            bottom = p.Y;
                            slide = p.X - flat.Apply(source).X;
                        }
                        break;
                    }
                if (bottom == float.MinValue) throw new InvalidDataException("步行动作图的鞋底未对齐。");
                sole[i] = new PointF(slide, bottom);
            }
        }

        private void Paint(int[] destination, int first, int second, int third)
        {
            PointF a = points[first], b = points[second], c = points[third];
            PointF du = Subtract(b, a), dv = Subtract(c, a);
            float area = du.X * dv.Y - du.Y * dv.X;
            if (Math.Abs(area) < .03f) return;
            float inv = 1 / area;
            int minX = Math.Max(0, (int)Math.Floor(Math.Min(a.X, Math.Min(b.X, c.X))));
            int maxX = Math.Min(Width - 1, (int)Math.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X))));
            int minY = Math.Max(0, (int)Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y))));
            int maxY = Math.Min(Height - 1, (int)Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y))));
            PointF uv = mesh[first].Source;
            PointF vu = Subtract(mesh[second].Source, uv), vv = Subtract(mesh[third].Source, uv);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x - a.X, py = y - a.Y;
                    float u = (px * dv.Y - py * dv.X) * inv;
                    float v = (du.X * py - du.Y * px) * inv;
                    if (u < -.0002f || v < -.0002f || u + v > 1.0002f) continue;
                    int color = Sample(uv.X + vu.X * u + vv.X * v, uv.Y + vu.Y * u + vv.Y * v);
                    uint srcA = (uint)color >> 24;
                    if (srcA == 0) continue;
                    int idx = y * Width + x;
                    int existing = destination[idx];
                    if (existing == 0 || srcA == 255) destination[idx] = color;
                    else destination[idx] = Over(color, existing);
                }
        }

        private static int Over(int src, int dst)
        {
            uint s = (uint)src, d = (uint)dst;
            uint invA = 255 - (s >> 24);
            if (invA == 0) return src;
            uint b = Math.Min(255u, (s & 0xff) + (((d & 0xff) * invA + 127) / 255));
            uint g = Math.Min(255u, ((s >> 8) & 0xff) + ((((d >> 8) & 0xff) * invA + 127) / 255));
            uint r = Math.Min(255u, ((s >> 16) & 0xff) + ((((d >> 16) & 0xff) * invA + 127) / 255));
            uint a = Math.Min(255u, (s >> 24) + (((d >> 24) * invA + 127) / 255));
            return (int)((a << 24) | (r << 16) | (g << 8) | b);
        }

        private int Sample(float x, float y)
        {
            if (x < 0 || y < 0 || x >= Width - 1 || y >= Height - 1) return 0;
            int column = (int)x, row = (int)y;
            int offset = row * Width + column;
            int px = (int)((x - column) * 256), py = (int)((y - row) * 256);
            return SpriteDeformer.Mix(SpriteDeformer.Mix(texture[offset], texture[offset + 1], px),
                SpriteDeformer.Mix(texture[offset + Width], texture[offset + Width + 1], px), py);
        }

        private static int[] Load(string name, float shade)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SuiGuang.illust-stroll-" + name + ".png"))
            {
                if (stream == null) throw new InvalidDataException("缺少步行动作图 " + name);
                using (Bitmap source = new Bitmap(stream))
                using (Bitmap image = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
                {
                    if (source.Width != Width || source.Height != Height) throw new InvalidDataException("步行动作图未对齐 " + name);
                    using (Graphics graphics = Graphics.FromImage(image))
                    {
                        if (shade < .999f)
                        {
                            using (ImageAttributes tint = new ImageAttributes())
                            {
                                tint.SetColorMatrix(new ColorMatrix {
                                    Matrix00 = shade, Matrix11 = shade, Matrix22 = Math.Min(1f, shade + .015f), Matrix33 = 1f, Matrix44 = 1f
                                });
                                graphics.DrawImage(source, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel, tint);
                            }
                        }
                        else
                        {
                            graphics.DrawImage(source, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel);
                        }
                    }
                    return ReadLayer(image);
                }
            }
        }

        private static int[] ReadLayer(Bitmap layer)
        {
            int[] data = new int[Width * Height];
            SpriteDeformer.Transfer(layer, data, false);
            return data;
        }

        private static Rectangle Bounds(int[] pixels)
        {
            int left = Width, top = Height, right = 0, bottom = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if ((uint)pixels[y * Width + x] >> 24 < 3) continue;
                    left = Math.Min(x, left); top = Math.Min(y, top);
                    right = Math.Max(x + 1, right); bottom = Math.Max(y + 1, bottom);
                }
            if (right <= left || bottom <= top) throw new InvalidDataException("步行动作图为空。");
            return Rectangle.FromLTRB(left, top, right, bottom);
        }

        private static PointF Subtract(PointF a, PointF b) { return new PointF(a.X - b.X, a.Y - b.Y); }
        private static float Dot(PointF a, PointF b) { return a.X * b.X + a.Y * b.Y; }
        private static float Length(PointF p) { return (float)Math.Sqrt(Dot(p, p)); }
        private static PointF Unit(PointF p) { float d = Length(p); return new PointF(p.X / d, p.Y / d); }
        private static double Angle(PointF p) { return Math.Atan2(p.Y, p.X); }
        private static double BlendAngle(double a, double b, float n)
        {
            double delta = b - a;
            return a + Math.Atan2(Math.Sin(delta), Math.Cos(delta)) * n;
        }
        private static PointF Mix(PointF a, PointF b, float n) { return new PointF(a.X + n * (b.X - a.X), a.Y + n * (b.Y - a.Y)); }
    }
}
