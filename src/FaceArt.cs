using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SuiGuang
{
    internal sealed class FaceArt : IDisposable
    {
        private static readonly PointF[] MouthContour = {
            new PointF(173.5f, 165.9f), new PointF(179, 165), new PointF(185, 163.2f),
            new PointF(189.4f, 161.3f), new PointF(189.7f, 165.4f), new PointF(187.6f, 168.5f),
            new PointF(184.2f, 170.5f), new PointF(179.7f, 171.3f), new PointF(175.8f, 169.7f),
            new PointF(173.5f, 167.2f)
        };
        private static readonly Point[] SkinSamples = {
            new Point(171, 161), new Point(176, 158), new Point(183, 159),
            new Point(191, 158), new Point(193, 163), new Point(194, 166),
            new Point(189, 171), new Point(182, 173), new Point(175, 173), new Point(169, 169)
        };
        private readonly MouthSkin mouthSkin;

        internal FaceArt(Bitmap eating)
        {
            mouthSkin = new MouthSkin(eating, MouthContour, SkinSamples);
        }

        internal void DrawEating(Graphics graphics, RectangleF artwork, IconBiteFrame bite, float weight, float headDip)
        {
            float opacity = bite.EatingFace * ChibiMotion.Ease((weight - .34f) / .40f);
            if (opacity <= .001f) return;
            GraphicsState face = graphics.Save();
            try
            {
                graphics.TranslateTransform(artwork.X, artwork.Y + headDip * SpriteDeformer.Scale);
                graphics.ScaleTransform(SpriteDeformer.Scale, SpriteDeformer.Scale);
                mouthSkin.Draw(graphics, opacity);
                graphics.TranslateTransform(182, 166.2f);
                graphics.RotateTransform(-15);
                DrawMouth(graphics, bite, opacity * bite.EatingFace);
            }
            finally { graphics.Restore(face); }
        }

        private static void DrawMouth(Graphics graphics, IconBiteFrame bite, float opacity)
        {
            float open = bite.MouthOpen, chew = bite.Chew, beat = bite.ChewBeat, swallow = bite.Swallow;
            float halfWidth = 4.3f + 3.9f * open - .7f * chew + .68f * beat - 1.05f * swallow;
            float upper = .52f + 6.6f * open + .28f * beat + 1.38f * swallow;
            float lower = .45f + 4.3f * open + .84f * beat + 1.28f * swallow;
            float center = .36f * beat - .38f * swallow;
            float smile = bite.Delight * (1 - .91f * open);
            PointF left = new PointF(-halfWidth, center + .20f * beat - 2.0f * smile);
            PointF right = new PointF(halfWidth, center - .25f - .24f * beat - 1.62f * smile);
            PointF upperLeft = new PointF(-halfWidth * .63f, center - upper + 1.10f * smile);
            PointF upperRight = new PointF(halfWidth * .69f, center - upper * .81f + .93f * smile);
            int alpha = (int)(opacity * 255);

            using (GraphicsPath lips = new GraphicsPath())
            {
                lips.AddBezier(left, upperLeft, upperRight, right);
                lips.AddBezier(right, new PointF(halfWidth * .58f, center + lower * .87f + .92f * smile),
                    new PointF(-halfWidth * .55f, center + lower + 1.17f * smile), left);
                lips.CloseFigure();

                RectangleF bounds = new RectangleF(-halfWidth, center - upper - 1, 2 * halfWidth, upper + lower + 2);
                using (LinearGradientBrush tint = new LinearGradientBrush(bounds,
                    Color.FromArgb(alpha, 137, 75, 69), Color.FromArgb(alpha, 213, 139, 124), LinearGradientMode.Vertical))
                    graphics.FillPath(tint, lips);

                using (Pen edge = new Pen(Color.FromArgb(alpha, 161, 97, 84), .86f + .27f * open)
                    { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    graphics.DrawBezier(edge, left, upperLeft, upperRight, right);

                float tongue = ChibiMotion.Ease((open - .14f) / .61f);
                if (tongue <= .001f) return;
                GraphicsState inside = graphics.Save();
                try
                {
                    graphics.SetClip(lips, CombineMode.Intersect);
                    using (SolidBrush rose = new SolidBrush(Color.FromArgb((int)(alpha * tongue * .67f), 244, 151, 137)))
                        graphics.FillEllipse(rose, -halfWidth * .50f, center + .13f * lower, halfWidth, lower * .82f);
                }
                finally { graphics.Restore(inside); }
            }
        }

        public void Dispose() { mouthSkin.Dispose(); }
    }
}
