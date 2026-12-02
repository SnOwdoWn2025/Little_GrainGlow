using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;

namespace SuiGuang
{
    internal sealed class FurnitureArt : IDisposable
    {
        // The furniture sheets contain four image pixels per logical pixel at these origins.
        private static readonly Rectangle DeskBounds = new Rectangle(-59, -22, 122, 97);
        private static readonly Rectangle ChairBounds = new Rectangle(-56, -60, 99, 112);
        private static readonly Rectangle StoolBounds = new Rectangle(-48, -14, 98, 62);
        private readonly Bitmap deskBack, deskFront, chair, stool;

        internal FurnitureArt()
        {
            try
            {
                deskBack = Load("desk-back", DeskBounds.Size);
                deskFront = Load("desk-front", DeskBounds.Size);
                chair = Load("chair", ChairBounds.Size);
                stool = Load("stool", StoolBounds.Size);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private static Bitmap Load(string part, Size size)
        {
            string resource = "SuiGuang.furniture-" + part + ".png";
            using (Stream source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            {
                if (source == null) throw new InvalidDataException("缺少家具图 " + resource);
                using (Bitmap image = new Bitmap(source))
                {
                    if (image.Width != size.Width * 4 || image.Height != size.Height * 4)
                        throw new InvalidDataException("家具图尺寸有误 " + resource);
                    return new Bitmap(image);
                }
            }
        }

        internal void DrawBehind(Graphics graphics, StoolRest rest, double studyTime = 0)
        {
            DrawAt(graphics, stool, StoolBounds, rest.Stool, false, 0);
            DrawAt(graphics, chair, ChairBounds, rest.Study.Chair, false, 0);
            DrawAt(graphics, deskBack, DeskBounds, rest.Study.Desk, true, studyTime);
        }

        internal void DrawInFront(Graphics graphics, StoolRest rest)
        {
            DrawAt(graphics, deskFront, DeskBounds, rest.Study.Desk, false, 0);
        }

        private static void DrawAt(Graphics graphics, Bitmap image, Rectangle bounds, FurniturePlacement pose,
            bool paper, double studyTime)
        {
            if (pose.Size < .012f) return;
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(pose.X, pose.Y);
                graphics.RotateTransform(pose.Angle);
                graphics.ScaleTransform(pose.Size, pose.Size);
                graphics.DrawImage(image, bounds, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
                if (paper) DrawPaper(graphics, studyTime);
            }
            finally { graphics.Restore(state); }
        }

        private static void DrawPaper(Graphics graphics, double studyTime)
        {
            PointF[] edges = { new PointF(-41, -11), new PointF(-10, -12), new PointF(7, 1), new PointF(-23, 4) };
            using (GraphicsPath outline = new GraphicsPath())
            using (SolidBrush shade = new SolidBrush(Color.FromArgb(58, 126, 82, 48)))
            using (SolidBrush sheet = new SolidBrush(Color.FromArgb(255, 248, 229)))
            using (Pen border = new Pen(Color.FromArgb(212, 169, 121), .65f) { LineJoin = LineJoin.Round })
            using (Pen ink = new Pen(Color.FromArgb(132, 159, 179), .68f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                outline.AddPolygon(edges);
                GraphicsState offset = graphics.Save();
                graphics.TranslateTransform(.15f, 1.05f);
                graphics.FillPath(shade, outline);
                graphics.Restore(offset);
                graphics.FillPath(sheet, outline);
                graphics.DrawPath(border, outline);
                graphics.DrawBezier(ink, -32, -7, -28, -7.6f, -18, -7.3f, -10, -8);
                graphics.DrawBezier(ink, -28, -3.6f, -21, -4.1f, -12, -4.6f, -7, -4.8f);
                // Gently progress the active handwritten line as studyTime advances.
                float progress = studyTime <= .05 ? 1f : ChibiMotion.Ease(((studyTime % 6.7) / 5.4));
                float xEnd = -23f + 20f * progress;
                float yEnd = -.2f - 1.6f * progress;
                if (progress > .08f)
                    graphics.DrawBezier(ink, -23, -.2f, -23 + 6 * progress, -.2f - .6f * progress,
                        -23 + 14 * progress, -.2f - 1.2f * progress, xEnd, yEnd);
            }
        }

        public void Dispose()
        {
            if (deskBack != null) deskBack.Dispose();
            if (deskFront != null) deskFront.Dispose();
            if (chair != null) chair.Dispose();
            if (stool != null) stool.Dispose();
        }
    }
}
