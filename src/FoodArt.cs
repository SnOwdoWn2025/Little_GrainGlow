using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace SuiGuang
{
    internal static class FoodArt
    {
        private static readonly Dictionary<string, Bitmap> customImageCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        private static Bitmap LoadCustomImage(string path)
        {
            if (!BuildFeatures.CustomFoodsEnabled || String.IsNullOrEmpty(path)) return null;
            Bitmap cached;
            if (customImageCache.TryGetValue(path, out cached)) return cached;
            Bitmap loaded = null;
            try
            {
                if (File.Exists(path))
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    using (Bitmap raw = new Bitmap(ms))
                    {
                        loaded = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppPArgb);
                        using (Graphics g = Graphics.FromImage(loaded))
                        {
                            g.CompositingMode = CompositingMode.SourceCopy;
                            g.DrawImage(raw, new Rectangle(0, 0, raw.Width, raw.Height), 0, 0, raw.Width, raw.Height, GraphicsUnit.Pixel);
                        }
                    }
                }
            }
            catch { loaded = null; }
            customImageCache[path] = loaded;
            return loaded;
        }

        /// <summary>Draws a centered, crisp gourmet icon inside the target square bounds (for Pantry UI and thought bubbles).</summary>
        internal static void DrawIcon(Graphics g, FoodKind kind, RectangleF bounds, float opacity = 1f)
        {
            DrawIcon(g, FoodCatalog.Get(kind), bounds, opacity);
        }

        internal static void DrawIcon(Graphics g, FoodItem item, RectangleF bounds, float opacity = 1f)
        {
            if (item == null || opacity <= .01f) return;
            if (item.IsCustom)
            {
                Bitmap custom = LoadCustomImage(item.CustomIconPath);
                if (custom != null)
                {
                    DrawFittedBitmap(g, custom, bounds, opacity);
                    return;
                }
                DrawCustomDishBadge(g, item, bounds, opacity);
                return;
            }

            float size = Math.Min(bounds.Width, bounds.Height);
            float cx = bounds.X + bounds.Width * .5f;
            float cy = bounds.Y + bounds.Height * .5f;
            GraphicsState st = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                float s = size / 56f;
                g.ScaleTransform(s, s);
                DrawFoodVector(g, item.Kind, 0f, 0.0, opacity, false);
            }
            finally { g.Restore(st); }
        }

        /// <summary>Draws the live animated food prop positioned to match Suiguang's categorized eating pose.</summary>
        internal static void DrawEatingProp(Graphics g, FoodItem item, double age, double duration, float activity, ChibiMotion motion)
        {
            if (item == null || !item.DrawProp) return;
            float p = duration > .01 ? (float)Math.Max(0, Math.Min(1, age / duration)) : 0f;
            float propFade = 1f - ChibiMotion.Ease((p - .74f) / .07f);
            float env = ChibiMotion.Envelope(age, duration, .18, .22) * activity * propFade;
            if (env <= .01f) return;

            float pop = .88f + .12f * ChibiMotion.Ease(age / .20);
            if (item.IsCustom)
            {
                float cx = item.PropAnchorX;
                float cy = item.PropAnchorY - motion.IconLift * .45f;
                float wobble = 4.5f * (float)Math.Sin(age * 5.6);
                GraphicsState st = g.Save();
                try
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TranslateTransform(cx, cy);
                    g.RotateTransform(wobble);
                    float s = pop * item.PropScale;
                    g.ScaleTransform(s, s);
                    Bitmap custom = LoadCustomImage(item.CustomPropPath);
                    if (custom != null) DrawFittedBitmap(g, custom, new RectangleF(-22f, -22f, 44f, 44f), env);
                    else DrawCustomDishBadge(g, item, new RectangleF(-20f, -20f, 40f, 40f), env);
                }
                finally { g.Restore(st); }
                return;
            }

            FoodKind kind = item.Kind;
            FoodPropPlacement pose = FoodEatingMotion.Placement(item, p, age, motion);

            GraphicsState pst = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(pose.Origin.X, pose.Origin.Y);
                g.RotateTransform(pose.Angle);
                g.ScaleTransform(pose.Scale, pose.Scale);
                DrawFoodVector(g, kind, p, age, env, true);
            }
            finally { g.Restore(pst); }
            if (kind == FoodKind.Noodles) DrawNoodleContact(g, pose, p, age, env);
            else if (kind == FoodKind.StrawberryCake) DrawDessertContact(g, pose, p, env, motion);
        }

        private static void DrawFittedBitmap(Graphics g, Bitmap bmp, RectangleF bounds, float opacity)
        {
            float scale = Math.Min(bounds.Width / bmp.Width, bounds.Height / bmp.Height);
            float w = bmp.Width * scale, h = bmp.Height * scale;
            float x = bounds.X + (bounds.Width - w) * .5f;
            float y = bounds.Y + (bounds.Height - h) * .5f;
            using (ImageAttributes attrs = new ImageAttributes())
            {
                if (opacity < .999f) attrs.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                PointF[] pts = { new PointF(x, y), new PointF(x + w, y), new PointF(x, y + h) };
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(bmp, pts, new RectangleF(0, 0, bmp.Width, bmp.Height), GraphicsUnit.Pixel, attrs);
            }
        }

        private static void DrawCustomDishBadge(Graphics g, FoodItem item, RectangleF bounds, float opacity)
        {
            float size = Math.Min(bounds.Width, bounds.Height);
            float cx = bounds.X + bounds.Width * .5f, cy = bounds.Y + bounds.Height * .5f;
            GraphicsState st = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(cx, cy);
                float s = size / 56f;
                g.ScaleTransform(s, s);
                int a = A(opacity);
                using (SolidBrush plate = new SolidBrush(Color.FromArgb(a, 255, 252, 246)))
                using (SolidBrush dome = new SolidBrush(Color.FromArgb(a, item.Accent)))
                using (SolidBrush sheen = new SolidBrush(Color.FromArgb(A(opacity, 180), 255, 255, 255)))
                using (Pen rim = new Pen(Color.FromArgb(a, 118, 92, 82), 1.4f))
                {
                    g.FillEllipse(plate, -21, 5, 42, 11);
                    g.DrawEllipse(rim, -21, 5, 42, 11);
                    g.FillPie(dome, -16, -12, 32, 34, 180, 180);
                    g.DrawArc(rim, -16, -12, 32, 34, 180, 180);
                    g.DrawLine(rim, -16, 5, 16, 5);
                    g.FillEllipse(dome, -3.5f, -16.5f, 7f, 6f);
                    g.DrawEllipse(rim, -3.5f, -16.5f, 7f, 6f);
                    g.FillEllipse(sheen, -10, -7, 7, 4.5f);
                }
            }
            finally { g.Restore(st); }
        }

        private static void DrawFoodVector(Graphics g, FoodKind kind, float p, double age, float op, bool animated)
        {
            switch (kind)
            {
                case FoodKind.Tanghulu: DrawTanghulu(g, p, age, op, animated); break;
                case FoodKind.Roujiamo: DrawRoujiamo(g, p, age, op, animated); break;
                case FoodKind.Baozi: DrawBaozi(g, p, age, op, animated); break;
                case FoodKind.Dorayaki: DrawDorayaki(g, p, age, op, animated); break;
                case FoodKind.Onigiri: DrawOnigiri(g, p, age, op, animated); break;
                case FoodKind.StrawberryCake: DrawStrawberryCake(g, p, age, op, animated); break;
                case FoodKind.Noodles: DrawNoodles(g, p, age, op, animated); break;
                case FoodKind.MilkTea: DrawMilkTea(g, p, age, op, animated); break;
            }
        }

        private static int A(float op, int baseAlpha = 255)
        {
            return Math.Max(0, Math.Min(255, (int)(baseAlpha * op)));
        }

        private static void DrawTanghulu(Graphics g, float p, double age, float op, bool animated)
        {
            int remaining = 4;
            if (animated)
                for (int i = 0; i < FoodEatingMotion.SkewerBites.Length; i++)
                    if (p >= FoodEatingMotion.SkewerBites[i]) remaining--;
            GraphicsState st = g.Save();
            try
            {
                if (!animated) g.RotateTransform(28f);
                // Bamboo skewer
                using (Pen stickEdge = new Pen(Color.FromArgb(A(op), 146, 108, 62), 3.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Pen stick = new Pen(Color.FromArgb(A(op), 236, 202, 138), 2.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    // Slide the bare tip through the fist as each berry is eaten;
                    // it must never protrude through the lips toward the eyes.
                    float tip = animated ? 8.5f - Math.Max(0, remaining - 1) * 9.5f - 4.5f : -24f;
                    g.DrawLine(stickEdge, 0, tip, 0, 25);
                    g.DrawLine(stick, 0, tip, 0, 25);
                }
                // Cute red paper collar near grip
                using (SolidBrush collar = new SolidBrush(Color.FromArgb(A(op), 232, 82, 92)))
                using (Pen collarRim = new Pen(Color.FromArgb(A(op), 148, 42, 54), 1f))
                {
                    PointF[] cuff = { new PointF(-4.5f, 15), new PointF(4.5f, 15), new PointF(2.5f, 20), new PointF(-2.5f, 20) };
                    g.FillPolygon(collar, cuff);
                    g.DrawPolygon(collarRim, cuff);
                }

                // Draw hawthorns bottom to top (index 0 = lowest, index 3 = topmost)
                float[] ys = { 8.5f, -1.0f, -10.5f, -20.0f };
                for (int i = 0; i < remaining; i++)
                {
                    float y = ys[i];
                    RectangleF berry = new RectangleF(-6.2f, y - 5.4f, 12.4f, 10.8f);
                    using (LinearGradientBrush red = new LinearGradientBrush(berry,
                        Color.FromArgb(A(op), 252, 96, 98), Color.FromArgb(A(op), 186, 28, 44), LinearGradientMode.ForwardDiagonal))
                    using (Pen glazeRim = new Pen(Color.FromArgb(A(op), 255, 224, 178), 1.8f))
                    using (Pen ink = new Pen(Color.FromArgb(A(op), 132, 34, 44), 1.15f))
                    using (SolidBrush shine = new SolidBrush(Color.FromArgb(A(op, 230), 255, 255, 255)))
                    using (SolidBrush sesame = new SolidBrush(Color.FromArgb(A(op, 220), 255, 244, 210)))
                    {
                        g.FillEllipse(red, berry);
                        g.DrawEllipse(glazeRim, berry.X - .4f, berry.Y - .4f, berry.Width + .8f, berry.Height + .8f);
                        g.DrawEllipse(ink, berry);
                        g.FillEllipse(shine, -3.6f, y - 3.6f, 3.6f, 2.4f);
                        g.FillEllipse(sesame, 1.4f, y - 1.5f, 1.6f, 1.0f);
                        g.FillEllipse(sesame, -1.2f, y + 1.4f, 1.5f, 1.0f);
                    }
                }

                // Sugar crystal crunch burst right when each hawthorn is bitten off!
                if (animated)
                {
                    float[] biteStarts = FoodEatingMotion.SkewerBites;
                    for (int b = 0; b < biteStarts.Length; b++)
                    {
                        float bp = (p - biteStarts[b]) / .16f;
                        if (bp <= 0f || bp >= 1f) continue;
                        float by = ys[3 - b];
                        float bop = (1f - bp) * op;
                        using (SolidBrush crystal = new SolidBrush(Color.FromArgb(A(bop, 235), 255, 244, 214)))
                        using (Pen crRim = new Pen(Color.FromArgb(A(bop, 190), 226, 158, 84), .9f))
                        {
                            for (int k = 0; k < 4; k++)
                            {
                                double ang = -Math.PI * .85 + k * .62;
                                float dist = 6f + 16f * bp;
                                float sx = (float)Math.Cos(ang) * dist;
                                float sy = by + (float)Math.Sin(ang) * dist + 7f * bp * bp;
                                g.FillPolygon(crystal, new[] {
                                    new PointF(sx, sy - 2.6f), new PointF(sx + 2.4f, sy),
                                    new PointF(sx, sy + 2.6f), new PointF(sx - 2.4f, sy)
                                });
                                g.DrawPolygon(crRim, new[] {
                                    new PointF(sx, sy - 2.6f), new PointF(sx + 2.4f, sy),
                                    new PointF(sx, sy + 2.6f), new PointF(sx - 2.4f, sy)
                                });
                            }
                        }
                    }
                }
            }
            finally { g.Restore(st); }
        }

        private static void DrawRoujiamo(Graphics g, float p, double age, float op, bool animated)
        {
            float eatFade = animated && p > .80f ? 1f - ChibiMotion.Ease((p - .80f) / .14f) : 1f;
            float a = op * eatFade;
            if (a <= .01f) return;

            int bites = !animated ? 0 : p < .26f ? 0 : p < .54f ? 1 : 2;
            GraphicsState clipState = g.Save();
            try
            {
                if (bites >= 1)
                {
                    using (Region mask = new Region(new RectangleF(-32, -32, 64, 64)))
                    {
                        using (GraphicsPath b1 = new GraphicsPath()) { b1.AddEllipse(4, -22, 22, 22); mask.Exclude(b1); }
                        if (bites >= 2)
                            using (GraphicsPath b2 = new GraphicsPath()) { b2.AddEllipse(-6, -24, 28, 28); mask.Exclude(b2); }
                        g.SetClip(mask, CombineMode.Intersect);
                    }
                }

                // Back golden crispy bun half
                RectangleF backBun = new RectangleF(-19, -15, 38, 28);
                using (LinearGradientBrush crust = new LinearGradientBrush(backBun,
                    Color.FromArgb(A(a), 248, 212, 138), Color.FromArgb(A(a), 214, 152, 74), LinearGradientMode.Vertical))
                using (Pen outline = new Pen(Color.FromArgb(A(a), 140, 86, 38), 1.4f))
                {
                    g.FillEllipse(crust, backBun);
                    g.DrawEllipse(outline, backBun);
                }

                // Juicy braised meat filling spilling out along the split pocket
                using (SolidBrush meat = new SolidBrush(Color.FromArgb(A(a), 146, 72, 34)))
                using (SolidBrush meatLight = new SolidBrush(Color.FromArgb(A(a), 184, 102, 52)))
                using (SolidBrush greenPepper = new SolidBrush(Color.FromArgb(A(a), 108, 168, 76)))
                {
                    g.FillEllipse(meat, -15, -13, 30, 12);
                    g.FillEllipse(meatLight, -11, -12, 9, 6);
                    g.FillEllipse(meatLight, 1, -11, 10, 6);
                    g.FillEllipse(greenPepper, -4, -10, 4.2f, 3.2f);
                    g.FillEllipse(greenPepper, 7, -9, 3.8f, 3.0f);
                }

                // Front toasted bun with authentic golden tiger-stripe grill marks
                RectangleF frontBun = new RectangleF(-19, -7, 38, 24);
                using (LinearGradientBrush frontGrad = new LinearGradientBrush(frontBun,
                    Color.FromArgb(A(a), 254, 226, 162), Color.FromArgb(A(a), 226, 168, 92), LinearGradientMode.Vertical))
                using (Pen outline = new Pen(Color.FromArgb(A(a), 140, 86, 38), 1.4f))
                using (Pen sear = new Pen(Color.FromArgb(A(a, 185), 178, 106, 44), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.FillEllipse(frontGrad, frontBun);
                    g.DrawArc(sear, -12, -3, 14, 11, 200, 130);
                    g.DrawArc(sear, -2, -2, 14, 11, 210, 120);
                    g.DrawEllipse(outline, frontBun);
                }

                // Warm kraft paper holder sleeve at bottom
                using (SolidBrush paper = new SolidBrush(Color.FromArgb(A(a), 246, 232, 206)))
                using (Pen paperRim = new Pen(Color.FromArgb(A(a), 172, 138, 96), 1.2f) { LineJoin = LineJoin.Round })
                {
                    PointF[] wrap = {
                        new PointF(-18, 4), new PointF(0, 8), new PointF(18, 4),
                        new PointF(14, 19), new PointF(-14, 19)
                    };
                    g.FillPolygon(paper, wrap);
                    g.DrawPolygon(paperRim, wrap);
                }
            }
            finally { g.Restore(clipState); }

            // Savory steam & falling crispy golden crumbs!
            if (animated)
            {
                DrawSteamWisps(g, age, op * (1f - .5f * p), 0f, -16f, 2);
                DrawFallingCrumbs(g, p, .26f, op, Color.FromArgb(228, 172, 86), 8f, -6f);
                DrawFallingCrumbs(g, p, .54f, op, Color.FromArgb(218, 148, 72), 4f, -8f);
            }
        }

        private static void DrawBaozi(Graphics g, float p, double age, float op, bool animated)
        {
            float eatFade = animated && p > .82f ? 1f - ChibiMotion.Ease((p - .82f) / .14f) : 1f;
            float a = op * eatFade;
            if (a <= .01f) return;

            int bites = !animated ? 0 : p < .32f ? 0 : p < .58f ? 1 : 2;
            float squish = animated ? .06f * (ChibiMotion.Pulse(p, .30, .14) + ChibiMotion.Pulse(p, .56, .14)) : 0f;

            GraphicsState st = g.Save();
            try
            {
                g.ScaleTransform(1f + squish, 1f - squish);
                GraphicsState clip = g.Save();
                if (bites >= 1)
                {
                    using (Region mask = new Region(new RectangleF(-32, -32, 64, 64)))
                    {
                        using (GraphicsPath b1 = new GraphicsPath()) { b1.AddEllipse(5, -20, 20, 20); mask.Exclude(b1); }
                        if (bites >= 2)
                            using (GraphicsPath b2 = new GraphicsPath()) { b2.AddEllipse(-5, -22, 26, 26); mask.Exclude(b2); }
                        g.SetClip(mask, CombineMode.Intersect);
                    }
                }

                // Plump steamed white bun body
                using (GraphicsPath bun = new GraphicsPath())
                {
                    bun.AddBezier(-19, 8, -21, -8, -10, -17, 0, -17);
                    bun.AddBezier(0, -17, 10, -17, 21, -8, 19, 8);
                    bun.AddBezier(19, 8, 18, 15, -18, 15, -19, 8);
                    bun.CloseFigure();
                    using (LinearGradientBrush dough = new LinearGradientBrush(new RectangleF(-20, -18, 40, 34),
                        Color.FromArgb(A(a), 255, 253, 247), Color.FromArgb(A(a), 238, 226, 206), LinearGradientMode.Vertical))
                    using (Pen rim = new Pen(Color.FromArgb(A(a), 166, 146, 122), 1.35f))
                    using (Pen pleat = new Pen(Color.FromArgb(A(a, 185), 196, 174, 148), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.FillPath(dough, bun);
                        // Delicate radial pleats swirling around the pinched top crown!
                        g.DrawBezier(pleat, 0, -15, -6, -12, -11, -8, -13, -3);
                        g.DrawBezier(pleat, 0, -15, -3, -10, -4, -6, -5, -2);
                        g.DrawBezier(pleat, 0, -15, 4, -11, 8, -7, 11, -2);
                        g.DrawBezier(pleat, 0, -15, 2, -10, 3, -5, 3, -1);
                        g.DrawPath(rim, bun);
                    }
                }

                // Reveal juicy amber meat filling inside the bite cutout!
                if (bites >= 1)
                {
                    using (SolidBrush filling = new SolidBrush(Color.FromArgb(A(a), 178, 96, 46)))
                    using (SolidBrush juice = new SolidBrush(Color.FromArgb(A(a, 200), 226, 156, 74)))
                    using (Pen biteRim = new Pen(Color.FromArgb(A(a, 185), 166, 146, 122), 1.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.FillEllipse(filling, bites == 1 ? 1 : -5, -10, 12, 11);
                        g.FillEllipse(juice, bites == 1 ? 3 : -3, -8, 5, 4);
                        if (bites == 1) g.DrawArc(biteRim, 5, -20, 20, 20, 118, 86);
                        else g.DrawArc(biteRim, -5, -22, 26, 26, 110, 96);
                    }
                }
                g.Restore(clip);
            }
            finally { g.Restore(st); }

            // Steaming wisps & cute cooling breath ("呼——") during first phase!
            if (animated)
            {
                DrawSteamWisps(g, age, op * (1f - .65f * p), 0f, -18f, 3);
                if (p < .34f)
                {
                    float blow = ChibiMotion.Pulse(p, .04, .28);
                    int ba = A(op * blow, 175);
                    if (ba > 4)
                    {
                        using (Pen puff = new Pen(Color.FromArgb(ba, 166, 214, 248), 1.55f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        {
                            g.DrawBezier(puff, -14, -27, -6, -24, 2, -23, 12, -25);
                            g.DrawBezier(puff, -10, -23, -2, -21, 5, -20, 14, -21);
                        }
                    }
                }
            }
        }

        private static void DrawDorayaki(Graphics g, float p, double age, float op, bool animated)
        {
            float eatFade = animated && p > .82f ? 1f - ChibiMotion.Ease((p - .82f) / .14f) : 1f;
            float a = op * eatFade;
            if (a <= .01f) return;
            int bites = !animated ? 0 : p < .28f ? 0 : p < .56f ? 1 : 2;

            GraphicsState clip = g.Save();
            try
            {
                if (bites >= 1)
                {
                    using (Region mask = new Region(new RectangleF(-32, -32, 64, 64)))
                    {
                        using (GraphicsPath b1 = new GraphicsPath()) { b1.AddEllipse(5, -20, 20, 20); mask.Exclude(b1); }
                        if (bites >= 2)
                            using (GraphicsPath b2 = new GraphicsPath()) { b2.AddEllipse(-5, -22, 26, 26); mask.Exclude(b2); }
                        g.SetClip(mask, CombineMode.Intersect);
                    }
                }
                // Lower pancake
                using (SolidBrush lower = new SolidBrush(Color.FromArgb(A(a), 208, 128, 56)))
                using (Pen outline = new Pen(Color.FromArgb(A(a), 124, 66, 30), 1.35f))
                {
                    g.FillEllipse(lower, -19, -4, 38, 20);
                    g.DrawEllipse(outline, -19, -4, 38, 20);
                }
                // Thick adzuki red bean filling
                using (SolidBrush bean = new SolidBrush(Color.FromArgb(A(a), 126, 48, 52)))
                using (SolidBrush beanHi = new SolidBrush(Color.FromArgb(A(a), 158, 72, 74)))
                {
                    g.FillEllipse(bean, -18, -7, 36, 16);
                    g.FillEllipse(beanHi, -9, -1, 5, 3.2f);
                    g.FillEllipse(beanHi, 3, 0, 5, 3.2f);
                }
                // Top glossy honey-brown pancake
                RectangleF top = new RectangleF(-19, -15, 38, 22);
                using (LinearGradientBrush cake = new LinearGradientBrush(top,
                    Color.FromArgb(A(a), 240, 166, 82), Color.FromArgb(A(a), 196, 110, 44), LinearGradientMode.Vertical))
                using (Pen outline = new Pen(Color.FromArgb(A(a), 124, 66, 30), 1.35f))
                using (Pen rim = new Pen(Color.FromArgb(A(a, 195), 255, 228, 174), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.FillEllipse(cake, top);
                    g.DrawArc(rim, -13, -11, 20, 10, 200, 125);
                    g.DrawEllipse(outline, top);
                }
            }
            finally { g.Restore(clip); }
        }

        private static void DrawOnigiri(Graphics g, float p, double age, float op, bool animated)
        {
            float eatFade = animated && p > .80f ? 1f - ChibiMotion.Ease((p - .80f) / .14f) : 1f;
            float a = op * eatFade;
            if (a <= .01f) return;
            int bites = !animated ? 0 : p < .26f ? 0 : p < .54f ? 1 : 2;

            GraphicsState clip = g.Save();
            try
            {
                if (bites >= 1)
                {
                    using (Region mask = new Region(new RectangleF(-32, -32, 64, 64)))
                    {
                        using (GraphicsPath b1 = new GraphicsPath()) { b1.AddEllipse(-9, -27, 20, 18); mask.Exclude(b1); }
                        if (bites >= 2)
                            using (GraphicsPath b2 = new GraphicsPath()) { b2.AddEllipse(-12, -22, 26, 24); mask.Exclude(b2); }
                        g.SetClip(mask, CombineMode.Intersect);
                    }
                }
                // Rounded-triangle plump rice ball
                using (GraphicsPath tri = new GraphicsPath())
                {
                    tri.AddBezier(0, -18, 9, -18, 20, 4, 18, 12);
                    tri.AddBezier(18, 12, 16, 17, -16, 17, -18, 12);
                    tri.AddBezier(-18, 12, -20, 4, -9, -18, 0, -18);
                    tri.CloseFigure();
                    using (LinearGradientBrush rice = new LinearGradientBrush(new RectangleF(-20, -18, 40, 36),
                        Color.FromArgb(A(a), 255, 255, 253), Color.FromArgb(A(a), 236, 238, 242), LinearGradientMode.Vertical))
                    using (Pen outline = new Pen(Color.FromArgb(A(a), 132, 140, 152), 1.35f))
                    {
                        g.FillPath(rice, tri);
                        if (bites >= 1)
                        {
                            // Savory pink salmon center exposed!
                            using (SolidBrush salmon = new SolidBrush(Color.FromArgb(A(a), 246, 142, 124)))
                                g.FillEllipse(salmon, -5, -10, 10, 8);
                        }
                        // Crisp dark green nori wrap at bottom
                        using (SolidBrush nori = new SolidBrush(Color.FromArgb(A(a), 42, 68, 52)))
                        using (Pen noriHi = new Pen(Color.FromArgb(A(a, 120), 86, 128, 98), 1f))
                        {
                            RectangleF noriBox = new RectangleF(-11, 2, 22, 14.5f);
                            g.FillRectangle(nori, noriBox);
                            g.DrawLine(noriHi, -8, 5, 8, 5);
                        }
                        // Tiny decorative salmon/ume jewel near crown
                        if (bites == 0)
                            using (SolidBrush gem = new SolidBrush(Color.FromArgb(A(a), 242, 114, 112)))
                                g.FillEllipse(gem, -3.2f, -12f, 6.4f, 4.6f);
                        g.DrawPath(outline, tri);
                    }
                }
            }
            finally { g.Restore(clip); }

            // Cute tiny white rice grains tumbling off on Bite 1!
            if (animated) DrawFallingCrumbs(g, p, .26f, op, Color.White, 2f, -12f);
        }

        private static void DrawStrawberryCake(Graphics g, float p, double age, float op, bool animated)
        {
            float eatFade = animated && p > .82f ? 1f - ChibiMotion.Ease((p - .82f) / .14f) : 1f;
            float a = op * eatFade;
            if (a <= .01f) return;

            bool tipEaten = animated && p >= .24f;
            bool midEaten = animated && p >= .48f;
            bool berryTaken = animated && p >= .52f;

            // Delicate white lace paper plate under cake
            using (SolidBrush plate = new SolidBrush(Color.FromArgb(A(a), 255, 252, 248)))
            using (Pen plateRim = new Pen(Color.FromArgb(A(a), 192, 174, 186), 1.15f))
            {
                g.FillEllipse(plate, -22, 9, 44, 10);
                g.DrawEllipse(plateRim, -22, 9, 44, 10);
            }

            // Cake slice body (left half remains until midEaten; front right tip eaten first!)
            float rightX = midEaten ? 2f : tipEaten ? 10f : 18f;
            using (SolidBrush sponge = new SolidBrush(Color.FromArgb(A(a), 255, 232, 166)))
            using (SolidBrush cream = new SolidBrush(Color.FromArgb(A(a), 255, 250, 246)))
            using (SolidBrush jam = new SolidBrush(Color.FromArgb(A(a), 248, 126, 152)))
            using (Pen outline = new Pen(Color.FromArgb(A(a), 156, 110, 118), 1.3f) { LineJoin = LineJoin.Round })
            {
                // Side face of sponge cake
                RectangleF body = new RectangleF(-16, -5, rightX + 16f, 18f);
                g.FillRectangle(sponge, body);
                // Fluffy middle cream + strawberry jam layer
                g.FillRectangle(cream, -16, 1, rightX + 16f, 5f);
                g.FillRectangle(jam, -16, 3.2f, rightX + 16f, 2.2f);
                // Top whipped cream frosting
                PointF[] topCream = {
                    new PointF(-17, -5), new PointF(-12, -13), new PointF(rightX, -10), new PointF(rightX, -4)
                };
                g.FillPolygon(cream, topCream);
                g.DrawRectangle(outline, body.X, body.Y, body.Width, body.Height);
                g.DrawPolygon(outline, topCream);
                // Cute whipped cream rosette dollop
                g.FillEllipse(cream, -13, -15, 11, 8);
                g.DrawEllipse(outline, -13, -15, 11, 8);
            }

            // Precious glossy red strawberry (stays on top until the grand finale bite!)
            if (!animated || !berryTaken)
            {
                DrawStrawberry(g, -7.5f, -18f, a);
            }

        }

        private static void DrawNoodleContact(Graphics g, FoodPropPlacement pose, float p, double age, float op)
        {
            if (p < .07f || p > .53f) return;
            float lift = ChibiMotion.Ease((p - .07f) / .12f);
            float slurp = ChibiMotion.Ease((p - .24f) / .27f);
            PointF bowl = pose.Transform(-4f, -3f);
            PointF top = new PointF(bowl.X + (pose.Mouth.X - bowl.X) * lift,
                bowl.Y + (pose.Mouth.Y + 1.2f - bowl.Y) * lift);
            PointF bottom = new PointF(bowl.X + (top.X - bowl.X) * slurp,
                bowl.Y + (top.Y - bowl.Y) * slurp);
            float opacity = op * ChibiMotion.Ease((p - .07f) / .035f) * (1f - ChibiMotion.Ease((p - .49f) / .04f));
            float dx = bottom.X - top.X, dy = bottom.Y - top.Y;
            // GDI+ can fail to flatten a near-zero round-capped Bezier. Once the
            // remaining strand is below half a pixel it has already reached the lips.
            if (opacity <= .01f || dx * dx + dy * dy < .25f) return;
            using (Pen edge = new Pen(Color.FromArgb(A(opacity), 192, 144, 58), 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen noodle = new Pen(Color.FromArgb(A(opacity), 255, 224, 118), 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                for (int i = -1; i <= 1; i++)
                {
                    float offset = i * 1.6f * (1f - slurp);
                    float wave = (float)Math.Sin(age * 16f + i) * 1.4f * (1f - slurp);
                    PointF start = new PointF(top.X + i * .65f, top.Y);
                    PointF end = new PointF(bottom.X + offset, bottom.Y);
                    PointF c1 = new PointF(start.X + wave, start.Y + (end.Y - start.Y) * .35f);
                    PointF c2 = new PointF(end.X - wave, start.Y + (end.Y - start.Y) * .72f);
                    g.DrawBezier(edge, start, c1, c2, end);
                    g.DrawBezier(noodle, start, c1, c2, end);
                }
            }
        }

        private static void DrawDessertContact(Graphics g, FoodPropPlacement pose, float p, float op, ChibiMotion motion)
        {
            if (p >= .75f) return;
            float contact = Math.Max(FoodEatingMotion.BiteContact(p, .24f), FoodEatingMotion.BiteContact(p, .48f));
            bool berry = p >= .52f;
            if (berry) contact = ChibiMotion.Ease((p - .52f) / .18f);
            PointF scoop = pose.Transform(6f, -13f);
            PointF tip = new PointF(scoop.X + (pose.Mouth.X - scoop.X) * contact,
                scoop.Y + (pose.Mouth.Y + 1f - scoop.Y) * contact);
            PointF hand = FoodEatingMotion.SpritePoint(148f, 186f, motion);
            using (Pen edge = new Pen(Color.FromArgb(A(op), 98, 114, 138), 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen silver = new Pen(Color.FromArgb(A(op), 216, 225, 238), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(edge, hand, tip);
                g.DrawLine(silver, hand, tip);
                for (int i = -1; i <= 1; i++)
                    g.DrawLine(silver, tip.X - 3f, tip.Y + i * 1.3f, tip.X + 1.5f, tip.Y + i * 1.3f);
            }
            if (berry && p < .73f) DrawStrawberry(g, tip.X, tip.Y - 1f, op);
            else if (!berry)
            {
                float gone = 1f - Math.Max(ChibiMotion.Ease((p - .24f) / .025f) * (1f - ChibiMotion.Ease((p - .33f) / .025f)),
                    ChibiMotion.Ease((p - .48f) / .025f));
                using (SolidBrush cream = new SolidBrush(Color.FromArgb(A(op * gone), 255, 250, 242)))
                    g.FillEllipse(cream, tip.X - 2.5f, tip.Y - 2.5f, 5f, 4f);
            }
        }

        private static void DrawStrawberry(Graphics g, float x, float y, float op)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(x, y);
            using (GraphicsPath berry = new GraphicsPath())
            using (SolidBrush red = new SolidBrush(Color.FromArgb(A(op), 236, 56, 78)))
            using (Pen rim = new Pen(Color.FromArgb(A(op), 146, 28, 46), 1.1f))
            using (SolidBrush leaf = new SolidBrush(Color.FromArgb(A(op), 86, 174, 82)))
            using (SolidBrush seed = new SolidBrush(Color.FromArgb(A(op, 220), 255, 228, 162)))
            {
                berry.AddBezier(0, -6, 6, -6, 6, 3, 0, 6);
                berry.AddBezier(0, 6, -6, 3, -6, -6, 0, -6);
                berry.CloseFigure();
                g.FillPath(red, berry);
                g.DrawPath(rim, berry);
                g.FillEllipse(seed, -2.5f, -1.5f, 1.3f, 1.3f);
                g.FillEllipse(seed, 1.2f, -1.0f, 1.3f, 1.3f);
                g.FillEllipse(seed, -.5f, 1.8f, 1.3f, 1.3f);
                PointF[] cap = { new PointF(-4.5f, -4.5f), new PointF(0, -7.5f), new PointF(4.5f, -4.5f), new PointF(0, -3.5f) };
                g.FillPolygon(leaf, cap);
            }
            g.Restore(st);
        }

        private static void DrawNoodles(Graphics g, float p, double age, float opacity, bool animated)
        {
            // The rim and foot stay at the animation's existing mouth and palm anchors.
            RectangleF opening = new RectangleF(-21f, -8f, 42f, 15f);
            if (!animated) DrawRamenIconDetails(g, opacity);
            using (GraphicsPath bowl = new GraphicsPath())
            using (SolidBrush foot = new SolidBrush(Color.FromArgb(A(opacity), 115, 154, 186)))
            using (LinearGradientBrush porcelain = new LinearGradientBrush(new RectangleF(-22, -1, 44, 22),
                Color.FromArgb(A(opacity), 251, 249, 240), Color.FromArgb(A(opacity), 168, 200, 223), LinearGradientMode.Vertical))
            using (Pen glaze = new Pen(Color.FromArgb(A(opacity), 73, 126, 174), 1.65f))
            using (Pen outline = new Pen(Color.FromArgb(A(opacity), 50, 79, 110), 1.25f))
            using (Pen highlight = new Pen(Color.FromArgb(A(opacity, 210), 255, 252, 240), 1.25f))
            using (SolidBrush well = new SolidBrush(Color.FromArgb(A(opacity), 162, 109, 72)))
            {
                bowl.AddBezier(-21, 0, -19.5f, 12, -12, 18.5f, 0, 18.5f);
                bowl.AddBezier(0, 18.5f, 12, 18.5f, 19.5f, 12, 21, 0);
                bowl.CloseFigure();
                g.FillEllipse(foot, -9, 16, 18, 5);
                g.DrawArc(outline, -9, 16, 18, 5, 0, 180);
                g.FillPath(porcelain, bowl);
                g.DrawPath(outline, bowl);
                g.DrawBezier(glaze, -16.5f, 9, -8, 16, 8, 16, 16.5f, 9);
                g.DrawBezier(highlight, -12, 9, -9, 11, -5, 12, -2, 12);

                g.FillEllipse(well, opening);
                float soup = animated ? ChibiMotion.Ease((p - .55f) / .20f) : 0f;
                RectangleF surface = new RectangleF(-18.8f + 5f * soup, -6.4f + 5.2f * soup,
                    37.6f - 10f * soup, 11.1f - 3.8f * soup);
                using (LinearGradientBrush broth = new LinearGradientBrush(surface,
                    Color.FromArgb(A(opacity), 187, 99, 43), Color.FromArgb(A(opacity), 245, 170, 79), LinearGradientMode.Vertical))
                    g.FillEllipse(broth, surface);

                float noodles = animated ? 1f - ChibiMotion.Ease((p - .24f) / .29f) : 1f;
                float toppings = animated ? 1f - ChibiMotion.Ease((p - .41f) / .13f) : 1f;
                DrawRamenToppings(g, opacity * noodles, opacity * toppings);
                g.DrawEllipse(outline, opening);
                g.DrawArc(highlight, -20, -7, 40, 13, 10, 160);
            }

            // Fade steam as the bowl lifts, keeping the sipping face unobstructed.
            if (animated) DrawSteamWisps(g, age, opacity * .48f * (1f - ChibiMotion.Ease((p - .40f) / .15f)), 0f, -12f, 2);
        }

        private static void DrawRamenIconDetails(Graphics g, float opacity)
        {
            using (Pen stick = new Pen(Color.FromArgb(A(opacity), 127, 74, 50), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen steam = new Pen(Color.FromArgb(A(opacity, 200), 137, 112, 96), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(stick, 4.5f, 0, 22, -21);
                g.DrawLine(stick, 7.5f, 1, 25, -17.5f);
                g.DrawBezier(steam, -12, -10, -18, -14, -8, -16, -13, -21);
                g.DrawBezier(steam, -5, -11, -10, -15, -1, -17, -5, -23);
            }
        }

        private static void DrawRamenToppings(Graphics g, float noodles, float toppings)
        {
            if (noodles > .01f)
            {
                using (Pen strand = new Pen(Color.FromArgb(A(noodles), 255, 221, 131), 1.25f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawBezier(strand, -12, 1.5f, -9, -3, -1, 4.5f, 9, 1);
                    g.DrawBezier(strand, -8, 3, -3, -.5f, 2, 5.2f, 12, 2);
                    g.DrawBezier(strand, -6, -2.4f, -2, -4.5f, 2, 1.7f, 7, -1.5f);
                }
            }

            if (toppings <= .01f) return;
            using (SolidBrush nori = new SolidBrush(Color.FromArgb(A(toppings), 46, 83, 63)))
            using (SolidBrush pork = new SolidBrush(Color.FromArgb(A(toppings), 158, 82, 52)))
            using (Pen fat = new Pen(Color.FromArgb(A(toppings), 242, 181, 131), .95f))
            using (SolidBrush egg = new SolidBrush(Color.FromArgb(A(toppings), 255, 248, 222)))
            using (SolidBrush yolk = new SolidBrush(Color.FromArgb(A(toppings), 237, 133, 44)))
            using (SolidBrush green = new SolidBrush(Color.FromArgb(A(toppings), 81, 132, 74)))
            {
                g.FillPolygon(nori, new[] { new PointF(-7, -5.2f), new PointF(-4, -10),
                    new PointF(3, -8.8f), new PointF(2, -4.6f) });
                g.FillEllipse(pork, -15, -4.8f, 11, 6.3f);
                g.DrawArc(fat, -13.5f, -3.6f, 7.8f, 3.8f, 25, 275);
                g.FillEllipse(egg, 5, -5.6f, 10.8f, 7.2f);
                g.FillEllipse(yolk, 8, -4.3f, 5.5f, 4.4f);
                g.FillEllipse(green, -2.5f, -.9f, 2.8f, 1.8f);
                g.FillEllipse(green, 1, .5f, 2.8f, 1.6f);
                g.FillEllipse(green, 1.8f, -2.9f, 2.3f, 1.6f);
            }
        }

        private static void DrawMilkTea(Graphics g, float p, double age, float op, bool animated)
        {
            float eatFade = animated && p > .84f ? 1f - ChibiMotion.Ease((p - .84f) / .13f) : 1f;
            float a = op * eatFade;
            if (a <= .01f) return;

            float sip = !animated ? 0f : ChibiMotion.Ease((p - .16f) / .66f);
            float liquidTop = -7f + 16f * sip;

            // Wide slanted boba straw
            using (Pen strawRim = new Pen(Color.FromArgb(A(a), 118, 96, 134), 5.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen strawBody = new Pen(Color.FromArgb(A(a, 215), 255, 224, 232), 3.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(strawRim, 1.5f, -26f, -1f, 14f);
                g.DrawLine(strawBody, 1.5f, -26f, -1f, 14f);
            }

            // Pearls visibly sliding UPWARD inside the straw while sipping!
            if (animated && p >= .16f && p <= .82f)
            {
                using (SolidBrush pearl = new SolidBrush(Color.FromArgb(A(op), 62, 34, 24)))
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float t = (float)(((age * 1.45 + k * .33) % 1.0 + 1.0) % 1.0);
                        float px = -1f + 2.5f * t;
                        float py = 12f - 36f * t;
                        g.FillEllipse(pearl, px - 2.1f, py - 2.1f, 4.2f, 4.2f);
                    }
                }
            }

            // Cup silhouette clip
            using (GraphicsPath cup = new GraphicsPath())
            {
                cup.AddLine(-14, -10, 14, -10);
                cup.AddBezier(14, -10, 13, 12, 10, 18, 0, 18);
                cup.AddBezier(0, 18, -10, 18, -13, 12, -14, -10);
                cup.CloseFigure();

                GraphicsState cupClip = g.Save();
                g.SetClip(cup, CombineMode.Intersect);
                // Translucent cup backing
                using (SolidBrush glass = new SolidBrush(Color.FromArgb(A(a, 140), 255, 250, 242)))
                    g.FillPath(glass, cup);
                // Creamy milk tea liquid (level drops as she drinks!)
                RectangleF liqRect = new RectangleF(-16, liquidTop, 32, 26 - liquidTop);
                if (liqRect.Height > 1f)
                {
                    using (LinearGradientBrush tea = new LinearGradientBrush(liqRect,
                        Color.FromArgb(A(a), 244, 212, 166), Color.FromArgb(A(a), 198, 132, 76), LinearGradientMode.Vertical))
                        g.FillRectangle(tea, liqRect);
                    // White cheese foam cap on top of tea
                    using (SolidBrush foam = new SolidBrush(Color.FromArgb(A(a), 255, 252, 244)))
                        g.FillRectangle(foam, -16, liquidTop - 3f, 32, 4.5f);
                }
                // Glossy brown-sugar tapioca pearls sitting at bottom
                int pearlCount = Math.Max(2, (int)Math.Round(7 * (1f - sip * .72f)));
                PointF[] pearlPts = {
                    new PointF(-8, 13), new PointF(-3, 14.5f), new PointF(2.5f, 14),
                    new PointF(7.5f, 12.5f), new PointF(-5.5f, 9.5f), new PointF(0, 10), new PointF(5, 9.5f)
                };
                using (SolidBrush boba = new SolidBrush(Color.FromArgb(A(a), 66, 36, 26)))
                using (SolidBrush bobaHi = new SolidBrush(Color.FromArgb(A(a, 190), 178, 134, 110)))
                {
                    for (int i = 0; i < pearlCount; i++)
                    {
                        PointF pt = pearlPts[i];
                        g.FillEllipse(boba, pt.X - 2.6f, pt.Y - 2.6f, 5.2f, 5.2f);
                        g.FillEllipse(bobaHi, pt.X - 1.3f, pt.Y - 1.5f, 1.5f, 1.2f);
                    }
                }
                g.Restore(cupClip);

                // Cup outline, dome lid, & specular highlight
                using (Pen outline = new Pen(Color.FromArgb(A(a), 142, 114, 98), 1.35f))
                using (Pen rim = new Pen(Color.FromArgb(A(a), 118, 92, 78), 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Pen shine = new Pen(Color.FromArgb(A(a, 195), 255, 255, 255), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawPath(outline, cup);
                    g.DrawArc(outline, -14, -16, 28, 12, 180, 180);
                    g.DrawLine(rim, -15, -10, 15, -10);
                    g.DrawBezier(shine, -10, -5, -10, 3, -8, 9, -6, 12);
                }
            }
        }

        private static void DrawSteamWisps(Graphics g, double age, float op, float cx, float topY, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (float)(((age * .85 + i * .34) % 1.0 + 1.0) % 1.0);
                float fade = (float)Math.Sin(t * Math.PI) * op;
                int a = A(fade, 165);
                if (a <= 4) continue;
                float x = cx + (i - (count - 1) * .5f) * 9f;
                float y = topY - t * 14f;
                float sway = 3.2f * (float)Math.Sin(t * 6.2 + i);
                using (Pen steam = new Pen(Color.FromArgb(a, 255, 255, 255), 2.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawBezier(steam, x, y, x + sway, y - 4, x - sway, y - 9, x + sway * .5f, y - 13);
            }
        }

        private static void DrawFallingCrumbs(Graphics g, float p, float startP, float op, Color color, float originX, float originY)
        {
            float u = (p - startP) / .20f;
            if (u <= 0f || u >= 1f) return;
            float fade = (1f - u) * op;
            int a = A(fade, 240);
            if (a <= 4) return;
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(a, color)))
            using (Pen rim = new Pen(Color.FromArgb(A(fade, 160), 152, 114, 72), .8f))
            {
                for (int i = 0; i < 3; i++)
                {
                    float cx = originX + (i - 1) * 5f + (i - .5f) * 8f * u;
                    float cy = originY + 18f * u * u + i * 2.5f;
                    float r = 1.9f - i * .25f;
                    g.FillEllipse(fill, cx - r, cy - r, r * 2, r * 2);
                    g.DrawEllipse(rim, cx - r, cy - r, r * 2, r * 2);
                }
            }
        }
    }
}
