using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SuiGuang
{
    internal static class HangingSwing
    {
        internal const int RopeLength = 298;
        internal const int AnchorDrop = RopeLength + 43;
        internal const int SideClearance = 316;
        private const float Left = -44f, Right = 43f;

        internal static PointF SeatAt(float edge, float tilt)
        {
            double r = tilt * Math.PI / 180;
            return new PointF(PetArt.AnchorX - RopeLength * (float)Math.Sin(r), edge + RopeLength * (float)Math.Cos(r));
        }

        internal static float FitAmplitude(float amplitude, float workAreaWidth)
        {
            if (workAreaWidth >= 2 * SideClearance) return amplitude;
            // Reserve room for the seated sprite as well as the seat's sideways travel.
            const double bodyHalfWidth = 120;
            double outerRadius = Math.Sqrt(RopeLength * RopeLength + bodyHalfWidth * bodyHalfWidth);
            double limit = Math.Asin(workAreaWidth / (2 * outerRadius)) - Math.Atan2(bodyHalfWidth, RopeLength);
            return Math.Min(amplitude, (float)Math.Max(0, limit * 180 / Math.PI));
        }

        internal static PointF HandAt(DockMotion motion, bool right)
        {
            return FromSeat(motion, right ? Right : Left, right ? -73.8f : -72.4f);
        }

        private static PointF FromSeat(DockMotion motion, float x, float y)
        {
            double r = motion.SwingTilt * Math.PI / 180;
            return new PointF(motion.Seat.X + (float)(x * Math.Cos(r) - y * Math.Sin(r)),
                motion.Seat.Y + (float)(x * Math.Sin(r) + y * Math.Cos(r)));
        }

        internal static void Draw(Graphics graphics, PetFrame frame, DockMotion motion, bool front)
        {
            if (!frame.ClipToDockArea || frame.Dock != EdgeDock.Top) return;
            int alpha = (int)(255 * ChibiMotion.Ease((motion.Weight - .12f) / .53f));
            if (alpha == 0) return;
            float edge = frame.DockClip.Top;
            if (!front) DrawSeat(graphics, motion, alpha);
            DrawRope(graphics, edge, motion, false, front, alpha);
            DrawRope(graphics, edge, motion, true, front, alpha);
        }

        private static void DrawRope(Graphics graphics, float edge, DockMotion motion, bool right, bool front, int alpha)
        {
            float x = right ? Right : Left;
            PointF top = new PointF(PetArt.AnchorX + x, edge - 3);
            PointF grip = HandAt(motion, right);
            PointF board = FromSeat(motion, x + (right ? 6 : -6), 4.4f);
            using (Pen shade = new Pen(Color.FromArgb(alpha, 115, 81, 51), 4.5f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (Pen rope = new Pen(Color.FromArgb(alpha, 211, 170, 105), 2.65f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (Pen gleam = new Pen(Color.FromArgb(alpha, 248, 219, 159), .75f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (front)
                {
                    float dx = grip.X - top.X, dy = grip.Y - top.Y;
                    float length = (float)Math.Sqrt(dx * dx + dy * dy);
                    float t = length > 5.5f ? Math.Max(0, 1 - 5.1f / length) : 0f;
                    PointF lip = new PointF(top.X + dx * t, top.Y + dy * t);
                    graphics.DrawLine(shade, top, lip);
                    graphics.DrawLine(rope, top, lip);
                    graphics.DrawLine(gleam, top.X - .4f, top.Y, lip.X - .4f, lip.Y);
                }
                else
                {
                    graphics.DrawLines(shade, new[] { top, grip, board });
                    graphics.DrawLines(rope, new[] { top, grip, board });
                    using (SolidBrush knot = new SolidBrush(Color.FromArgb(alpha, 189, 146, 86)))
                    using (Pen knotRim = new Pen(Color.FromArgb(alpha, 115, 81, 51), 1.0f))
                    {
                        graphics.FillEllipse(knot, board.X - 3.2f, board.Y - 2.6f, 6.4f, 5.2f);
                        graphics.DrawEllipse(knotRim, board.X - 3.2f, board.Y - 2.6f, 6.4f, 5.2f);
                    }
                }
            }
        }

        private static void DrawSeat(Graphics graphics, DockMotion motion, int alpha)
        {
            GraphicsState before = graphics.Save();
            try
            {
                graphics.TranslateTransform(motion.Seat.X, motion.Seat.Y);
                graphics.RotateTransform(motion.SwingTilt);
                using (GraphicsPath plank = new GraphicsPath())
                using (GraphicsPath front = new GraphicsPath())
                using (Pen edge = new Pen(Color.FromArgb(alpha, 125, 79, 50), 1.35f))
                using (Pen grain = new Pen(Color.FromArgb(alpha * 3 / 4, 194, 131, 73), .76f))
                using (SolidBrush lip = new SolidBrush(Color.FromArgb(alpha, 197, 130, 70)))
                using (LinearGradientBrush wood = new LinearGradientBrush(new RectangleF(-56, -9, 112, 18),
                    Color.FromArgb(alpha, 255, 223, 160), Color.FromArgb(alpha, 218, 153, 84), LinearGradientMode.Vertical))
                {
                    front.AddBezier(-55, 2, -55, 6, -51, 9, -45, 9);
                    front.AddLine(-45, 9, 44, 9);
                    front.AddBezier(44, 9, 49, 9, 54, 6, 55, 2);
                    front.CloseFigure();
                    graphics.FillPath(lip, front);
                    graphics.DrawPath(edge, front);
                    plank.AddBezier(-55, 2, -58, -1, -50, -7.5f, -46, -7.5f);
                    plank.AddLine(-46, -7.5f, 47, -7.5f);
                    plank.AddBezier(47, -7.5f, 51, -7.5f, 57, -2, 55, 2);
                    plank.AddBezier(55, 2, 54, 5, -53, 5, -55, 2);
                    plank.CloseFigure();
                    graphics.FillPath(wood, plank);
                    graphics.DrawPath(edge, plank);
                    graphics.DrawBezier(grain, -50, -.1f, -33, 1.2f, 25, -2, 51, -.3f);
                    graphics.DrawBezier(grain, -43, -4.2f, -20, -4.9f, 24, -2.9f, 46, -4.2f);
                }
            }
            finally { graphics.Restore(before); }
        }
    }
}
