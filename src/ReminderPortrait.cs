using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SuiGuang
{
    internal sealed class ReminderPortrait
    {
        private const float Scale = .56f;
        private const int PadX = 42, PadY = 34;
        private static readonly PointF Neck = new PointF(699, 820);
        private static readonly PointF Elbow = new PointF(1101, 918);
        internal static readonly PointF Grip = new PointF(1366, 768);
        private static readonly RectangleF Fist = RectangleF.FromLTRB(1254, 675, 1445, 863);
        private static readonly RectangleF NearEye = RectangleF.FromLTRB(466, 557, 651, 724);
        private static readonly RectangleF FarEye = RectangleF.FromLTRB(747, 523, 922, 690);
        private static readonly RectangleF Mouth = RectangleF.FromLTRB(648, 714, 784, 799);

        private struct Weights
        {
            internal byte Head, Hair, Sleeve, Chest;
        }

        private struct Turn
        {
            private readonly float x, y, cosine, sine;

            internal Turn(PointF pivot, float degrees)
            {
                x = pivot.X;
                y = pivot.Y;
                double radians = degrees * Math.PI / 180;
                cosine = (float)Math.Cos(radians) - 1;
                sine = (float)Math.Sin(radians);
            }

            internal void Offset(float px, float py, out float dx, out float dy)
            {
                float relativeX = px - x, relativeY = py - y;
                dx = cosine * relativeX - sine * relativeY;
                dy = sine * relativeX + cosine * relativeY;
            }

            internal PointF Apply(PointF point)
            {
                float dx, dy;
                Offset(point.X, point.Y, out dx, out dy);
                return new PointF(point.X + dx, point.Y + dy);
            }
        }

        private readonly int width, height;
        private readonly ReminderRaster frame;
        private readonly Weights[] weights;
        private readonly int[] original, smile, pixels, left, right;
        private Rectangle handPixels;
        private PointF grip;

        internal Size ArtworkSize { get; private set; }
        internal PointF HandPosition { get { return grip; } }

        internal ReminderPortrait(Bitmap resting, Bitmap expressive)
        {
            ArtworkSize = resting.Size;
            if (expressive.Size != resting.Size)
                throw new ArgumentException("大穗光的表情图需要与立绘对齐。");
            width = (int)Math.Ceiling(resting.Width * Scale) + 2 * PadX;
            height = (int)Math.Ceiling(resting.Height * Scale) + 2 * PadY;
            original = ReadArt(resting);
            smile = ReadArt(expressive);
            frame = new ReminderRaster(width, height);
            pixels = frame.Pixels;
            weights = new Weights[pixels.Length];
            left = new int[height];
            right = new int[height];
            PrepareWeights();
        }

        private void PrepareWeights()
        {
            int[] start = new int[height], end = new int[height];
            for (int y = 0; y < height; y++)
            {
                start[y] = width;
                float sourceY = (y - PadY) / Scale;
                for (int x = 0; x < width; x++)
                {
                    int offset = y * width + x;
                    if ((uint)original[offset] >> 24 >= 4)
                    {
                        start[y] = Math.Min(start[y], x);
                        end[y] = x + 1;
                    }
                    float sourceX = (x - PadX) / Scale;
                    float sleeve = ChibiMotion.Ease((sourceX - 876) / 338f) *
                        ChibiMotion.Ease((sourceY - 791 + Math.Max(0, sourceX - 970) * .59f) / 56f) *
                        (1 - ChibiMotion.Ease((sourceY - 1054 + Math.Max(0, sourceX - 1090) * .40f) / 76f));
                    float outerHair = (1 - ChibiMotion.Ease((sourceX - 175) / 267f)) *
                        ChibiMotion.Ease((sourceY - 370) / 198f);
                    if (sleeve > .001f && sourceX < 1235f)
                    {
                        uint px = (uint)original[offset];
                        uint a = px >> 24;
                        if (a > 40)
                        {
                            uint r = ((px >> 16) & 255) * 255 / a;
                            uint g = ((px >> 8) & 255) * 255 / a;
                            uint b = (px & 255) * 255 / a;
                            // Keep golden hair curls behind her lifted forearm flowing with hair instead of twisting with the cuff.
                            if (r > 175 && g > 125 && g > b + 36 && r > b + 56)
                            {
                                float hairiness = ChibiMotion.Ease((g - b - 36f) / 28f);
                                outerHair = Math.Max(outerHair, sleeve * hairiness);
                                sleeve *= 1f - hairiness;
                            }
                        }
                    }
                    float head = (1 - ChibiMotion.Ease((sourceY - 810) / 111f)) *
                        (1 - ChibiMotion.Ease((sourceX - 1000) / 223f)) * (1 - sleeve);
                    float crown = (1 - ChibiMotion.Ease((sourceY - 85) / 164f)) *
                        ChibiMotion.Ease((sourceX - 164) / 155f);
                    float chest = ChibiMotion.Ease((sourceY - 824) / 95f) *
                        (1 - ChibiMotion.Ease((sourceY - 1000) / 84f)) *
                        ChibiMotion.Ease((sourceX - 360) / 220f) * (1 - sleeve);
                    weights[offset] = new Weights {
                        Sleeve = (byte)(255 * sleeve), Head = (byte)(255 * head),
                        Hair = (byte)(255 * Math.Max(outerHair, .71f * crown)),
                        Chest = (byte)(255 * chest)
                    };
                }
            }
            for (int y = 0; y < height; y++)
            {
                int min = width, max = 0;
                for (int line = Math.Max(0, y - 35); line <= Math.Min(height - 1, y + 35); line++)
                {
                    min = Math.Min(min, start[line]);
                    max = Math.Max(max, end[line]);
                }
                left[y] = Math.Max(0, min - 40);
                right[y] = Math.Min(width, max + 40);
            }
        }

        internal void Render(ReminderPerformance pose)
        {
            Turn forearm = new Turn(Elbow, pose.ArmAngle);
            Turn inverseArm = new Turn(Elbow, -pose.ArmAngle);
            Turn inverseHead = new Turn(Neck, -pose.HeadAngle);
            grip = forearm.Apply(Grip);
            SetHandBounds(forearm);
            const float weight = Scale / 255;
            float faceLeft = PadX + 462 * Scale, faceRight = PadX + 925 * Scale;
            float faceTop = PadY + 461 * Scale, faceBottom = PadY + 806 * Scale;
            for (int y = 0; y < height; y++)
            {
                float materialY = (y - PadY) / Scale;
                int row = y * width;
                for (int x = left[y]; x < right[y]; x++)
                {
                    float materialX = (x - PadX) / Scale;
                    Weights joint = weights[row + x];
                    float armX, armY, headX, headY;
                    inverseArm.Offset(materialX, materialY, out armX, out armY);
                    inverseHead.Offset(materialX, materialY - pose.HeadDrop, out headX, out headY);
                    float sx = x + weight * (joint.Sleeve * armX + joint.Head * headX - joint.Hair * pose.HairShift);
                    float sy = y + weight * (joint.Sleeve * armY + joint.Head * (headY - pose.HeadDrop)
                        - joint.Hair * pose.HairLift - joint.Chest * pose.Breath);
                    pixels[row + x] = sx < faceLeft || sx > faceRight || sy < faceTop || sy > faceBottom
                        ? Sample(original, sx, sy) : RenderFace(sx, sy, pose);
                }
            }
        }

        private int RenderFace(float x, float y, ReminderPerformance pose)
        {
            float px = (x - PadX) / Scale, py = (y - PadY) / Scale;
            if (px > Mouth.Left && px < Mouth.Right && py > Mouth.Top && py < Mouth.Bottom)
            {
                float open = ChibiMotion.Ease(pose.Smile / .14f) * Fade(Mouth, px, py, 17);
                if (open > .001f)
                {
                    const float lip = 740;
                    float smileY = lip + (py - lip) / (.23f + .77f * pose.Smile);
                    smileY = Math.Max(719, Math.Min(793, smileY));
                    return SpriteDeformer.Mix(Sample(original, x, y),
                        Sample(smile, x, PadY + smileY * Scale), (int)(256 * open));
                }
            }

            bool near = px < 685;
            RectangleF eye = near ? NearEye : FarEye;
            if (px > eye.Left && px < eye.Right && py > eye.Top && py < eye.Bottom)
            {
                float cx = near ? 580 : 812;
                float cy = near ? 647 : 622;
                float nx = (px - cx) / (near ? 69f : 59f), ny = (py - cy) / 61f;
                float gaze = ChibiMotion.Ease((1 - nx * nx - ny * ny) / .69f);
                int visible = Sample(original, x - pose.LookX * Scale * gaze,
                    y - Scale * (pose.LookY + (py - cy) * pose.EyeOpen) * gaze);
                if (pose.Blink > .001f)
                {
                    float curve = eye.Top - 17 + (eye.Height + 26) * pose.Blink + 17 * nx * nx - nx * 8;
                    float close = ChibiMotion.Ease((curve - py + 5) / 11) * Fade(eye, px, py, 13);
                    if (close > .001f)
                        return SpriteDeformer.Mix(visible, Sample(smile, x, y), (int)(256 * close));
                }
                return visible;
            }

            float browX = (px - (near ? 563 : 806)) / 65f;
            float browY = (py - (near ? 504 : 481)) / 40f;
            float brow = ChibiMotion.Ease(1 - browX * browX - browY * browY);
            return Sample(original, x, y + Scale * pose.BrowLift * brow);
        }

        private static float Fade(RectangleF area, float x, float y, float margin)
        {
            return ChibiMotion.Ease(Math.Min(Math.Min(x - area.Left, area.Right - x),
                Math.Min(y - area.Top, area.Bottom - y)) / margin);
        }

        private void SetHandBounds(Turn arm)
        {
            PointF a = arm.Apply(new PointF(Fist.Left, Fist.Top));
            PointF b = arm.Apply(new PointF(Fist.Right, Fist.Top));
            PointF c = arm.Apply(new PointF(Fist.Left, Fist.Bottom));
            PointF d = arm.Apply(new PointF(Fist.Right, Fist.Bottom));
            float x = Math.Min(Math.Min(a.X, b.X), Math.Min(c.X, d.X));
            float y = Math.Min(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y));
            float endX = Math.Max(Math.Max(a.X, b.X), Math.Max(c.X, d.X));
            float endY = Math.Max(Math.Max(a.Y, b.Y), Math.Max(c.Y, d.Y));
            handPixels = Rectangle.FromLTRB(PadX + (int)Math.Floor(x * Scale), PadY + (int)Math.Floor(y * Scale),
                PadX + (int)Math.Ceiling(endX * Scale), PadY + (int)Math.Ceiling(endY * Scale));
            handPixels.Intersect(new Rectangle(0, 0, width, height));
        }

        internal void Draw(int[] canvas, Size screen, float left, float top, float zoom, bool fingers)
        {
            Rectangle region = fingers ? handPixels : new Rectangle(0, 0, width, height);
            float resample = zoom / Scale;
            frame.PaintScaled(canvas, screen, new PointF(left - PadX * resample, top - PadY * resample),
                resample, region, fingers);
        }

        private int Sample(int[] data, float x, float y)
        {
            if (x < 0 || x >= width - 1 || y < 0 || y >= height - 1) return 0;
            int top = (int)y, column = (int)x;
            int offset = top * width + column;
            int fx = (int)((x - column) * 256), fy = (int)((y - top) * 256);
            return SpriteDeformer.Mix(SpriteDeformer.Mix(data[offset], data[offset + 1], fx),
                SpriteDeformer.Mix(data[offset + width], data[offset + width + 1], fx), fy);
        }

        private int[] ReadArt(Bitmap source)
        {
            int[] data = new int[width * height];
            using (Bitmap copy = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics graphics = Graphics.FromImage(copy))
                {
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.DrawImage(source, new RectangleF(PadX, PadY, source.Width * Scale, source.Height * Scale));
                }
                ReminderRaster.Transfer(copy, data, false);
            }
            return data;
        }

    }
}
