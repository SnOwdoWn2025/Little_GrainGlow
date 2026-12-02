using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SuiGuang
{
    internal static class HeldIconArt
    {
        internal static void Draw(Graphics graphics, Image icon, Image sprite, RectangleF artwork, double age,
            IconBiteFrame bite, float lift, float headDip)
        {
            float opacity = ChibiMotion.Ease(age / .46) * ChibiMotion.Ease((age - .22) / .25);
            if (opacity <= 0) return;
            if (bite.Taken < IconBites.Total)
            {
                DrawTile(graphics, icon, sprite, artwork, opacity, bite.Taken, lift, bite);
            }
            else if (bite.Age >= IconBites.Contact && bite.Age < IconBites.Contact + .085)
            {
                // Briefly tuck the final small corner into her mouth instead of popping out in a single frame.
                float vanish = 1f - ChibiMotion.Ease((bite.Age - IconBites.Contact) / .085);
                if (vanish > .02f) DrawTile(graphics, icon, sprite, artwork, opacity * vanish, IconBites.Total - 1, lift + 8f * (1 - vanish), bite, .55f + .45f * vanish);
            }
            DrawCrumbs(graphics, artwork, bite.Age, headDip, bite.Taken == IconBites.Total);
        }

        private static void DrawTile(Graphics graphics, Image icon, Image sprite, RectangleF artwork,
            float opacity, int bites, float lift, IconBiteFrame bite, float tileScale = 1f)
        {
            const float scale = SpriteDeformer.Scale;
            float x = artwork.X, y = artwork.Y;
            float crunch = ChibiMotion.Pulse(bite.Age, IconBites.Contact - .02, .12);
            float diameter = 60 * scale * (.83f + .17f * opacity) * tileScale;
            float centerX = x + 174 * scale;
            float centerY = y + (211 - lift) * scale;
            RectangleF tile = new RectangleF(centerX - diameter * .5f, centerY - diameter * .5f, diameter, diameter);
            float tilt = (bite.Index == 1 ? -4.5f : 5.2f) * bite.Raise + (bite.Index == 1 ? 2.5f : -2.5f) * crunch;
            int alpha = (int)(242 * opacity);

            GraphicsState tileState = graphics.Save();
            try
            {
                graphics.TranslateTransform(centerX, centerY);
                graphics.RotateTransform(tilt);
                graphics.ScaleTransform(1f + .05f * crunch, 1f - .06f * crunch);
                graphics.TranslateTransform(-centerX, -centerY);

                using (GraphicsPath shape = TileOutline(tile, bites))
                using (SolidBrush paper = new SolidBrush(Color.FromArgb(alpha, 224, 237, 251)))
                using (Pen edge = new Pen(Color.FromArgb(alpha, 117, 154, 197), 1.2f))
                using (ImageAttributes tint = new ImageAttributes())
                {
                    graphics.FillPath(paper, shape);
                    graphics.DrawPath(edge, shape);
                    RectangleF inset = RectangleF.Inflate(tile, -4.1f * tileScale, -4.1f * tileScale);
                    float size = Math.Min(inset.Width / icon.Width, inset.Height / icon.Height);
                    var target = Rectangle.Round(new RectangleF(inset.Left + (inset.Width - icon.Width * size) * .5f,
                        inset.Top + (inset.Height - icon.Height * size) * .5f, icon.Width * size, icon.Height * size));
                    var fade = new ColorMatrix { Matrix33 = opacity };
                    tint.SetColorMatrix(fade);
                    GraphicsState mask = graphics.Save();
                    try
                    {
                        if (bites > 0) graphics.SetClip(shape, CombineMode.Intersect);
                        graphics.DrawImage(icon, target, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, tint);
                    }
                    finally { graphics.Restore(mask); }
                }
            }
            finally { graphics.Restore(tileState); }

            // Paint the fingertips over the square, using the matching areas of the sprite.
            GraphicsState crop = graphics.Save();
            try
            {
                using (GraphicsPath fingers = new GraphicsPath())
                {
                    fingers.AddEllipse(x + 131 * scale, y + (221 - lift) * scale, 22 * scale, 20 * scale);
                    fingers.AddEllipse(x + 195 * scale, y + (219 - lift) * scale, 22 * scale, 21 * scale);
                    graphics.SetClip(fingers, CombineMode.Intersect);
                    graphics.DrawImage(sprite, artwork);
                }
            }
            finally { graphics.Restore(crop); }
        }

        private static GraphicsPath TileOutline(RectangleF tile, int bites)
        {
            const float corner = 12f;
            GraphicsPath shape = new GraphicsPath();
            if (bites == 0)
            {
                shape.AddArc(tile.Left, tile.Top, corner, corner, 180, 90);
                shape.AddArc(tile.Right - corner, tile.Top, corner, corner, 270, 90);
            }
            else if (bites == 1)
            {
                shape.AddArc(tile.Left, tile.Top, corner, corner, 180, 90);
                Curve(shape, tile, .37f, 0, .32f, .15f, .42f, .28f, .53f, .27f);
                Curve(shape, tile, .53f, .27f, .54f, .37f, .69f, .42f, .75f, .31f);
                Curve(shape, tile, .75f, .31f, .86f, .34f, .88f, .19f, .85f, .15f);
                Curve(shape, tile, .85f, .15f, .93f, .17f, .98f, .19f, 1, .24f);
            }
            else
            {
                Curve(shape, tile, 0, .49f, .08f, .49f, .14f, .60f, .25f, .58f);
                Curve(shape, tile, .25f, .58f, .37f, .71f, .53f, .52f, .53f, .39f);
                Curve(shape, tile, .53f, .39f, .51f, .29f, .58f, .22f, .65f, .25f);
                Curve(shape, tile, .65f, .25f, .69f, .42f, .82f, .49f, .87f, .44f);
                Curve(shape, tile, .87f, .44f, .91f, .47f, .96f, .53f, 1, .50f);
            }
            shape.AddArc(tile.Right - corner, tile.Bottom - corner, corner, corner, 0, 90);
            shape.AddArc(tile.Left, tile.Bottom - corner, corner, corner, 90, 90);
            shape.CloseFigure();
            return shape;
        }

        private static void Curve(GraphicsPath path, RectangleF tile, float x0, float y0, float x1, float y1,
            float x2, float y2, float x3, float y3)
        {
            float w = tile.Width, h = tile.Height;
            path.AddBezier(tile.X + x0 * w, tile.Y + y0 * h, tile.X + x1 * w, tile.Y + y1 * h,
                tile.X + x2 * w, tile.Y + y2 * h, tile.X + x3 * w, tile.Y + y3 * h);
        }

        private static void DrawCrumbs(Graphics graphics, RectangleF artwork, double age, float headDip, bool finalBite)
        {
            double progress = (age - IconBites.Contact) / (finalBite ? .34 : .28);
            if (progress <= 0 || progress >= 1) return;
            const float scale = SpriteDeformer.Scale;
            float p = (float)progress, spread = ChibiMotion.Ease(progress);
            float mouthX = artwork.X + 181 * scale, mouthY = artwork.Y + (169 + headDip) * scale;
            int alpha = (int)(255 * Math.Min(1, p * 8) * (1 - p));
            int count = finalBite ? 6 : 4;
            using (SolidBrush crumb = new SolidBrush(Color.FromArgb(alpha, 255, 220, 138)))
            using (Pen rim = new Pen(Color.FromArgb(alpha, 146, 111, 80), .8f))
            {
                for (int i = 0; i < count; i++)
                {
                    float direction = (i - (count - 1) * .5f) * 1.85f;
                    float x = mouthX + direction * (3.2f + 6.4f * spread);
                    float y = mouthY + (i % 2 * 4.5f - 8f) * spread + 16 * p * p;
                    float r = (i % 2 == 0 ? 2.25f : 1.7f) * (1 - .35f * p);
                    graphics.FillEllipse(crumb, x - r, y - r, 2 * r, 2 * r);
                    graphics.DrawEllipse(rim, x - r, y - r, 2 * r, 2 * r);
                }
            }
        }
    }
}
