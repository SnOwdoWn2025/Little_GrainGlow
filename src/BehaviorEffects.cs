using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SuiGuang
{
    internal static class BehaviorEffects
    {
        internal static void Draw(Graphics graphics, PetFrame frame, ChibiMotion motion, DockMotion dock)
        {
            double age = frame.PoseTime;
            GraphicsState placement = graphics.Save();
            try
            {
                if (frame.SleepAmount >= .96f && frame.SleepTime > .4)
                    DrawSleepZzz(graphics, frame.SleepTime);

                if (frame.Dock == EdgeDock.Top && dock.Weight > .7f && Math.Abs(motion.SwingSpeed) > .18f)
                    DrawSwingBreeze(graphics, dock, motion.SwingSpeed, frame.DockTime);

                if (frame.Dock == EdgeDock.Top && dock.Weight > .7f && frame.Hungry && frame.SwingRubTime >= 0)
                    DrawSwingBellyRub(graphics, dock, frame.SwingRubTime);

                if (motion.ShyBlush > .02f && frame.SleepAmount <= 0 && dock.Weight <= 0)
                    DrawSoftBlush(graphics, motion);

                if (frame.ModeGuardKind == 1 && frame.ModeGuardTime >= 0)
                    DrawQuietShushCue(graphics, frame.ModeGuardTime, frame.SeatTime > 0, motion);

                switch (frame.Pose)
                {
                    case Pose.Pat:
                        DrawPatVariantEffects(graphics, age, frame.ActionVariant, motion);
                        break;
                    case Pose.Treat:
                        DrawTreatVariantEffects(graphics, age, frame.ActionVariant, motion);
                        break;
                    case Pose.EatFood:
                        DrawEatFoodEffects(graphics, age, frame.ResolvedFood(), motion);
                        break;
                    case Pose.HungryIdle:
                        DrawHungryIdleEffects(graphics, age, motion);
                        break;
                    case Pose.BegFood:
                        DrawBegFoodEffects(graphics, age, frame.ActionVariant, motion);
                        break;
                    case Pose.Wave:
                        float strength = ChibiMotion.Envelope(age, 1.32, .26, .36);
                        if (strength <= .001f) break;
                        float waveSin = (float)Math.Sin(age * 14.0);
                        float rightPhase = ChibiMotion.Ease((waveSin - .15f) / .75f);
                        float leftPhase = ChibiMotion.Ease((-waveSin - .15f) / .75f);
                        float x = 231 + motion.HandMotion * .85f;
                        float y = 219 - motion.Lift - motion.HandLift * .75f;
                        if (rightPhase > .05f)
                        {
                            using (Pen line = new Pen(Color.FromArgb((int)(165 * strength * rightPhase), 98, 146, 206), 1.65f)
                                { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            {
                                graphics.DrawArc(line, x, y, 16, 22, -46, 76);
                                if (rightPhase > .45f) graphics.DrawArc(line, x + 6, y - 4, 20, 29, -42, 68);
                            }
                        }
                        if (leftPhase > .05f)
                        {
                            using (Pen line = new Pen(Color.FromArgb((int)(145 * strength * leftPhase), 98, 146, 206), 1.55f)
                                { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            {
                                graphics.DrawArc(line, x - 34, y + 2, 16, 22, 152, 74);
                            }
                        }
                        break;
                    case Pose.Yawn:
                        for (int i = 0; i < 3; i++)
                        {
                            double drift = (age - .46 - i * .15) / .82;
                            if (drift <= 0 || drift >= 1) continue;
                            float opacity = (float)Math.Sin(drift * Math.PI);
                            float radius = 2.0f + i * .85f + (float)drift * 2.4f;
                            float left = 216 + i * 7 + (float)drift * 22 + 2.5f * (float)Math.Sin(drift * 6.0 + i);
                            float top = 232 - i * 9 - (float)drift * 24;
                            using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(105 * opacity), 226, 245, 254)))
                            using (Pen rim = new Pen(Color.FromArgb((int)(136 * opacity), 131, 174, 211), 1.15f))
                            {
                                graphics.FillEllipse(fill, left, top, radius * 2, radius * 2);
                                graphics.DrawEllipse(rim, left, top, radius * 2, radius * 2);
                            }
                        }
                        break;
                }
            }
            finally { graphics.Restore(placement); }
        }

        private static void DrawSoftBlush(Graphics graphics, ChibiMotion motion)
        {
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(PetArt.AnchorX, PetArt.AnchorY - motion.Lift);
                graphics.RotateTransform(motion.Tilt);
                graphics.ScaleTransform(motion.StretchX, motion.StretchY);
                // Soft warm rose glow over left and right cheeks in anchor-relative logical coordinates.
                int alpha = Math.Min(78, (int)(74 * motion.ShyBlush));
                using (GraphicsPath leftCheek = new GraphicsPath())
                using (GraphicsPath rightCheek = new GraphicsPath())
                {
                    leftCheek.AddEllipse(-28f, -159f, 20f, 11f);
                    rightCheek.AddEllipse(17f, -167f, 18f, 10f);
                    PaintCheekGlow(graphics, leftCheek, alpha);
                    PaintCheekGlow(graphics, rightCheek, alpha);
                }
            }
            finally { graphics.Restore(state); }
        }

        private static void PaintCheekGlow(Graphics graphics, GraphicsPath area, int alpha)
        {
            using (PathGradientBrush brush = new PathGradientBrush(area))
            {
                brush.CenterColor = Color.FromArgb(alpha, 255, 134, 152);
                brush.SurroundColors = new[] { Color.FromArgb(0, 255, 134, 152) };
                graphics.FillPath(brush, area);
            }
        }

        private static void DrawSwingBreeze(Graphics graphics, DockMotion dock, float speed, double dockTime)
        {
            // speed > 0 means moving toward +X (forward/right), so breeze trails behind toward -X (back/left).
            float dir = speed > 0 ? 1f : -1f;
            float strength = Math.Min(1f, (Math.Abs(speed) - .18f) / .82f);
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(dock.Seat.X, dock.Seat.Y);
                graphics.RotateTransform(dock.SwingTilt);
                for (int i = 0; i < 3; i++)
                {
                    float flow = (float)(((dockTime * 2.1 + i * .34) % 1.0 + 1.0) % 1.0);
                    float pulse = .58f + .42f * (float)Math.Sin(flow * Math.PI);
                    int alpha = (int)((164 - i * 26) * strength * pulse);
                    if (alpha <= 4) continue;
                    float y = -86f + i * 40f + 2.5f * (float)Math.Sin(dockTime * 3.0 + i * 2.1);
                    float startX = -dir * (68f + i * 11f + flow * 18f);
                    float length = 34f + (1 - i * .16f) * 30f * strength;
                    using (Pen glow = new Pen(Color.FromArgb(alpha / 2, 255, 255, 255), 3.2f - i * .3f)
                        { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen pen = new Pen(Color.FromArgb(alpha, 126, 188, 240), 1.75f - i * .22f)
                        { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        graphics.DrawBezier(glow,
                            startX, y,
                            startX - dir * length * .35f, y - 3.5f,
                            startX - dir * length * .70f, y + 3.0f,
                            startX - dir * length, y - 1.0f);
                        graphics.DrawBezier(pen,
                            startX, y,
                            startX - dir * length * .35f, y - 3.5f,
                            startX - dir * length * .70f, y + 3.0f,
                            startX - dir * length, y - 1.0f);
                    }
                }
            }
            finally { graphics.Restore(state); }
        }

        private static void DrawSleepZzz(Graphics graphics, double sleepTime)
        {
            const double period = 3.6;
            for (int i = 0; i < 3; i++)
            {
                double t = ((sleepTime - .4 - i * 1.12) % period + period) % period;
                float p = (float)(t / period);
                if (p <= .02f || p >= .92f) continue;
                float opacity = ChibiMotion.Envelope(p, .92, .18, .32);
                int alpha = (int)(178 * opacity);
                if (alpha <= 4) continue;

                float x = PetArt.AnchorX - 42f - 10f * p + 6.5f * (float)Math.Sin(p * 5.2 + i * 1.4);
                float y = PetArt.AnchorY - 122f - 48f * p;
                float size = 5.4f + 3.4f * p;
                float tilt = -12f + 10f * (float)Math.Sin(p * 4.2 + i);
                GraphicsState zState = graphics.Save();
                try
                {
                    graphics.TranslateTransform(x, y);
                    graphics.RotateTransform(tilt);
                    using (Pen rim = new Pen(Color.FromArgb((int)(alpha * .55f), 255, 255, 255), 3.1f)
                        { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    using (Pen stroke = new Pen(Color.FromArgb(alpha, 108, 156, 214), 1.55f)
                        { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    {
                        PointF[] glyph = {
                            new PointF(-size * .5f, -size * .5f),
                            new PointF(size * .5f, -size * .5f),
                            new PointF(-size * .5f, size * .5f),
                            new PointF(size * .5f, size * .5f)
                        };
                        graphics.DrawLines(rim, glyph);
                        graphics.DrawLines(stroke, glyph);
                    }
                }
                finally { graphics.Restore(zState); }
            }
        }

        private static void DrawQuietShushCue(Graphics graphics, double age, bool seated, ChibiMotion motion)
        {
            float env = ChibiMotion.Envelope(age, ChibiMotion.QuietShushDuration, .22, .34);
            if (env <= .01f) return;
            float baseX = PetArt.AnchorX + (seated ? 38f : 42f) + motion.Tilt * 1.1f;
            float baseY = PetArt.AnchorY - (seated ? 148f : 186f) - motion.Lift * .7f;

            // Delicate hushed ripple arcs radiating softly from beside her fingertip.
            for (int i = 0; i < 2; i++)
            {
                double t = (age - .16 - i * .34) / 1.15;
                if (t <= 0 || t >= 1) continue;
                float p = (float)t;
                float fade = (float)Math.Sin(p * Math.PI) * env;
                int alpha = (int)(168 * fade);
                if (alpha <= 4) continue;
                float r = 9f + i * 7f + p * 12f;
                using (Pen arc = new Pen(Color.FromArgb(alpha, 108, 158, 212), 1.65f - i * .25f)
                    { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.DrawArc(arc, baseX - r * .35f + p * 12f, baseY - r * .65f - p * 8f, r, r * 1.15f, -44, 88);
                }
            }

            // Soft floating mini sparkle dust signaling calm quietness.
            for (int i = 0; i < 3; i++)
            {
                double t = (age - .12 - i * .22) / 1.35;
                if (t <= 0 || t >= 1) continue;
                float p = (float)t;
                float fade = ChibiMotion.Envelope(p, 1, .22, .38) * env;
                int alpha = (int)(175 * fade);
                if (alpha <= 4) continue;
                float sx = baseX + 10f + i * 11f + p * 14f;
                float sy = baseY - 6f - i * 9f - p * 18f;
                float sr = (2.8f + (i == 1 ? 1.4f : 0f)) * fade;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(alpha, i % 2 == 0 ? Color.FromArgb(148, 196, 242) : Color.FromArgb(245, 212, 128))))
                    graphics.FillEllipse(b, sx - sr, sy - sr, sr * 2, sr * 2);
            }
        }

        private static void DrawPatVariantEffects(Graphics graphics, double age, int variant, ChibiMotion motion)
        {
            if (variant == 1)
            {
                // Gentle golden headpat shimmer arcs above her crown + rising mini rose hearts.
                float env = ChibiMotion.Envelope(age, ChibiMotion.PatShyDuration, .16, .30);
                if (env > .01f)
                {
                    float sway = (float)Math.Sin(age * 8.2) * 9f;
                    float cx = PetArt.AnchorX + sway;
                    float cy = 152f - motion.Lift * .7f;
                    int alpha = (int)(185 * env);
                    using (Pen haloGlow = new Pen(Color.FromArgb(alpha / 2, 255, 248, 224), 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen halo = new Pen(Color.FromArgb(alpha, 248, 194, 88), 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        graphics.DrawArc(haloGlow, cx - 28f, cy, 56f, 22f, 205, 130);
                        graphics.DrawArc(halo, cx - 28f, cy, 56f, 22f, 205, 130);
                        graphics.DrawArc(halo, cx - 19f, cy - 8f, 38f, 16f, 212, 116);
                    }
                }
                for (int i = 0; i < 4; i++)
                {
                    double p = (age - .14 - i * .18) / .95;
                    if (p <= 0 || p >= 1) continue;
                    float pf = (float)p;
                    float op = ChibiMotion.Envelope(pf, 1, .20, .35);
                    float side = i % 2 == 0 ? -1f : 1f;
                    float x = PetArt.AnchorX + side * (56f + (i / 2) * 16f + pf * 22f);
                    float y = 178f - i * 10f - pf * 48f;
                    DrawMiniHeart(graphics, x, y, .62f + .22f * op, side * (10f + 16f * pf), op);
                }
            }
            else if (variant == 2)
            {
                // Joyful music notes & lucky mint-green leaves swirling around her celebratory hop!
                for (int i = 0; i < 4; i++)
                {
                    double p = (age - .18 - i * .16) / .95;
                    if (p <= 0 || p >= 1) continue;
                    float pf = (float)p;
                    float op = ChibiMotion.Envelope(pf, 1, .18, .34);
                    float side = i % 2 == 0 ? -1f : 1f;
                    float x = PetArt.AnchorX + side * (66f + (i / 2) * 14f + pf * 32f);
                    float y = 210f - (i % 3) * 20f - pf * 56f - motion.Lift * .5f;
                    if (i % 2 == 0) DrawMusicNote(graphics, x, y, 1f, side * (-12f + 18f * pf), op, i == 0);
                    else DrawLuckyLeaf(graphics, x, y, side * (22f + 38f * pf), op);
                }
            }
            else if (variant == 3)
            {
                // Cozy sunlit petals & floating warm light motes + gentle aura glow.
                float env = ChibiMotion.Envelope(age, ChibiMotion.PatCozyDuration, .22, .34);
                if (env > .02f)
                {
                    using (GraphicsPath aura = new GraphicsPath())
                    {
                        aura.AddEllipse(PetArt.AnchorX - 66f, 138f, 132f, 92f);
                        using (PathGradientBrush glow = new PathGradientBrush(aura))
                        {
                            glow.CenterColor = Color.FromArgb((int)(54 * env), 255, 224, 138);
                            glow.SurroundColors = new[] { Color.FromArgb(0, 255, 224, 138) };
                            graphics.FillPath(glow, aura);
                        }
                    }
                }
                for (int i = 0; i < 6; i++)
                {
                    double p = (age - .08 - i * .15) / 1.05;
                    if (p <= 0 || p >= 1) continue;
                    float pf = (float)p;
                    float op = ChibiMotion.Envelope(pf, 1, .20, .38);
                    float side = i % 2 == 0 ? -1f : 1f;
                    float x = PetArt.AnchorX + side * (48f + (i % 3) * 18f + pf * 24f) + 6f * (float)Math.Sin(pf * 5.2 + i);
                    float y = 224f - (i % 3) * 24f - pf * 54f;
                    DrawWarmPetal(graphics, x, y, side * (18f + 50f * pf), op, i % 2 == 0);
                }
            }
        }

        private static void DrawTreatVariantEffects(Graphics graphics, double age, int variant, ChibiMotion motion)
        {
            if (variant == 1)
            {
                // Joyful rainbow sugar-star burst around her hand-drawn catching-candy sprite!
                if (age >= .18)
                {
                    Color[] burstColors = {
                        Color.FromArgb(255, 152, 188), Color.FromArgb(255, 212, 102),
                        Color.FromArgb(128, 204, 252), Color.FromArgb(148, 224, 172),
                        Color.FromArgb(212, 170, 252), Color.FromArgb(255, 186, 134)
                    };
                    for (int i = 0; i < burstColors.Length; i++)
                    {
                        double p = (age - .20 - (i % 3) * .06) / .96;
                        if (p <= 0 || p >= 1) continue;
                        float pf = (float)p;
                        float op = ChibiMotion.Envelope(pf, 1, .14, .40);
                        double ang = -Math.PI * .90 + i * (Math.PI * .80 / (burstColors.Length - 1));
                        float dist = 48f + 64f * ChibiMotion.Ease(pf);
                        float x = PetArt.AnchorX + (float)Math.Cos(ang) * dist;
                        float y = 200f + (float)Math.Sin(ang) * dist * .78f - motion.Lift * .55f + 14f * pf * pf;
                        DrawStarCandy(graphics, x, y, (6.2f + (i % 2) * 2.0f) * (.7f + .3f * op), pf * 130f * (i % 2 == 0 ? 1 : -1), burstColors[i], op);
                    }
                }
            }
            else if (variant == 2)
            {
                // Flavor bubbles & cheerful music notes rising while munching her glossy lollipop!
                Color[] bubbleColors = {
                    Color.FromArgb(255, 198, 216), Color.FromArgb(255, 236, 162),
                    Color.FromArgb(182, 230, 255), Color.FromArgb(196, 242, 206)
                };
                for (int i = 0; i < 5; i++)
                {
                    double p = (age - .26 - i * .22) / 1.02;
                    if (p <= 0 || p >= 1) continue;
                    float pf = (float)p;
                    float op = ChibiMotion.Envelope(pf, 1, .18, .36);
                    float side = i % 2 == 0 ? 1f : -1f;
                    float x = PetArt.AnchorX + side * (56f + (i % 3) * 14f + pf * 22f) + 5f * (float)Math.Sin(pf * 6 + i);
                    float y = 228f - (i % 2) * 16f - pf * 58f;
                    if (i == 1 || i == 3)
                        DrawMusicNote(graphics, x, y, .92f, side * 14f, op, i == 1);
                    else
                    {
                        float r = 4.5f + (i % 3) * 1.4f + pf * 2f;
                        Color c = bubbleColors[i % bubbleColors.Length];
                        using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(150 * op), c)))
                        using (Pen rim = new Pen(Color.FromArgb((int)(205 * op), 160, 145, 185), 1.15f))
                        using (SolidBrush hi = new SolidBrush(Color.FromArgb((int)(220 * op), 255, 255, 255)))
                        {
                            graphics.FillEllipse(fill, x - r, y - r, r * 2, r * 2);
                            graphics.DrawEllipse(rim, x - r, y - r, r * 2, r * 2);
                            graphics.FillEllipse(hi, x - r * .45f, y - r * .5f, r * .48f, r * .48f);
                        }
                    }
                }
            }
            else if (variant == 3)
            {
                // Shimmering pastel star-candies (konpeito) swirling around her in delight!
                Color[] starColors = {
                    Color.FromArgb(255, 214, 108), Color.FromArgb(255, 162, 198),
                    Color.FromArgb(146, 210, 255), Color.FromArgb(164, 232, 182),
                    Color.FromArgb(220, 182, 255)
                };
                for (int i = 0; i < starColors.Length; i++)
                {
                    double p = (age - .10 - i * .14) / 1.06;
                    if (p <= 0 || p >= 1) continue;
                    float pf = (float)p;
                    float op = ChibiMotion.Envelope(pf, 1, .16, .34);
                    double orbit = i * (2 * Math.PI / starColors.Length) + pf * 2.4;
                    float rx = 68f + 22f * pf;
                    float ry = 42f + 16f * pf;
                    float x = PetArt.AnchorX + (float)Math.Cos(orbit) * rx;
                    float y = 216f + (float)Math.Sin(orbit) * ry * .55f - pf * 36f - motion.Lift * .6f;
                    DrawStarCandy(graphics, x, y, 6.2f + (i % 2) * 2.1f, pf * 150f, starColors[i], op);
                }
            }
        }

        private static void DrawMiniHeart(Graphics graphics, float x, float y, float scale, float angle, float opacity)
        {
            int alpha = (int)(245 * opacity);
            if (alpha <= 4) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(angle);
                graphics.ScaleTransform(scale, scale);
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 148, 174)))
                using (Pen edge = new Pen(Color.FromArgb((int)(210 * opacity), 185, 86, 120), 1.35f))
                using (GraphicsPath heart = new GraphicsPath())
                {
                    heart.AddBezier(0, 6, -15, -3, -6, -12, 0, -4.5f);
                    heart.AddBezier(0, -4.5f, 6, -12, 15, -3, 0, 6);
                    heart.CloseFigure();
                    graphics.FillPath(fill, heart);
                    graphics.DrawPath(edge, heart);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawMusicNote(Graphics graphics, float x, float y, float scale, float angle, float opacity, bool doubleNote)
        {
            int alpha = (int)(235 * opacity);
            if (alpha <= 4) return;
            Color main = doubleNote ? Color.FromArgb(alpha, 88, 156, 224) : Color.FromArgb(alpha, 244, 156, 78);
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(angle);
                graphics.ScaleTransform(scale, scale);
                using (SolidBrush head = new SolidBrush(main))
                using (Pen rim = new Pen(Color.FromArgb((int)(180 * opacity), 255, 255, 255), 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Pen stem = new Pen(main, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    if (doubleNote)
                    {
                        graphics.DrawLine(rim, -3, 4, -3, -8);
                        graphics.DrawLine(rim, 6, 2, 6, -10);
                        graphics.DrawLine(rim, -3, -8, 6, -10);
                        graphics.DrawLine(stem, -3, 4, -3, -8);
                        graphics.DrawLine(stem, 6, 2, 6, -10);
                        graphics.DrawLine(stem, -3, -8, 6, -10);
                        graphics.FillEllipse(head, -8, 1.5f, 6.2f, 4.8f);
                        graphics.FillEllipse(head, 1, -.5f, 6.2f, 4.8f);
                    }
                    else
                    {
                        graphics.DrawLine(rim, 1, 4, 1, -9);
                        graphics.DrawBezier(rim, 1, -9, 7, -8, 8, -3, 5, -1);
                        graphics.DrawLine(stem, 1, 4, 1, -9);
                        graphics.DrawBezier(stem, 1, -9, 7, -8, 8, -3, 5, -1);
                        graphics.FillEllipse(head, -4.5f, 1.5f, 6.6f, 5f);
                    }
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawLuckyLeaf(Graphics graphics, float x, float y, float angle, float opacity)
        {
            int alpha = (int)(240 * opacity);
            if (alpha <= 4) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(angle);
                using (GraphicsPath leaf = new GraphicsPath())
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 146, 212, 118)))
                using (Pen edge = new Pen(Color.FromArgb(alpha, 82, 138, 68), 1.25f))
                {
                    leaf.AddBezier(-8, 0, -3, -6.5f, 4, -6.5f, 9, 0);
                    leaf.AddBezier(9, 0, 4, 6.5f, -3, 6.5f, -8, 0);
                    leaf.CloseFigure();
                    graphics.FillPath(fill, leaf);
                    graphics.DrawPath(edge, leaf);
                    graphics.DrawLine(edge, -7, 0, 7, 0);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawWarmPetal(Graphics graphics, float x, float y, float angle, float opacity, bool gold)
        {
            int alpha = (int)(225 * opacity);
            if (alpha <= 4) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(angle);
                Color c = gold ? Color.FromArgb(alpha, 255, 224, 130) : Color.FromArgb(alpha, 255, 188, 206);
                Color r = gold ? Color.FromArgb((int)(160 * opacity), 218, 162, 62) : Color.FromArgb((int)(160 * opacity), 215, 126, 152);
                using (SolidBrush fill = new SolidBrush(c))
                using (Pen rim = new Pen(r, 1f))
                using (GraphicsPath petal = new GraphicsPath())
                {
                    petal.AddBezier(0, -6, 5, -2, 4, 4, 0, 6);
                    petal.AddBezier(0, 6, -4, 4, -5, -2, 0, -6);
                    petal.CloseFigure();
                    graphics.FillPath(fill, petal);
                    graphics.DrawPath(rim, petal);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawWrappedCandy(Graphics graphics, float x, float y, float angle, float size, Color color, float opacity)
        {
            int alpha = (int)(255 * opacity);
            if (alpha <= 4) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(angle);
                graphics.ScaleTransform(size, size);
                PointF[] wrap = {
                    new PointF(-4, -3), new PointF(-12, -6), new PointF(-11, 5), new PointF(-4, 2),
                    new PointF(4, 2), new PointF(11, 6), new PointF(12, -5), new PointF(4, -3)
                };
                using (SolidBrush paper = new SolidBrush(Color.FromArgb(alpha, color)))
                using (Pen edge = new Pen(Color.FromArgb(alpha, 122, 92, 134), 1.2f) { LineJoin = LineJoin.Round })
                using (Pen hi = new Pen(Color.FromArgb((int)(220 * opacity), Color.White), 1.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.FillPolygon(paper, wrap);
                    graphics.DrawPolygon(edge, wrap);
                    graphics.FillEllipse(paper, -6.5f, -6.5f, 13f, 13f);
                    graphics.DrawEllipse(edge, -6.5f, -6.5f, 13f, 13f);
                    graphics.DrawArc(hi, -4.2f, -4.2f, 8.4f, 8.4f, 205, 100);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawStarCandy(Graphics graphics, float x, float y, float radius, float angle, Color color, float opacity)
        {
            int alpha = (int)(248 * opacity);
            if (alpha <= 4 || radius <= .5f) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(angle);
                PointF[] pts = new PointF[10];
                for (int i = 0; i < 10; i++)
                {
                    double a = -Math.PI / 2 + i * Math.PI / 5;
                    float r = i % 2 == 0 ? radius : radius * .48f;
                    pts[i] = new PointF((float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r));
                }
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, color)))
                using (Pen rim = new Pen(Color.FromArgb((int)(200 * opacity), 146, 118, 140), 1.15f) { LineJoin = LineJoin.Round })
                using (SolidBrush dot = new SolidBrush(Color.FromArgb((int)(210 * opacity), Color.White)))
                {
                    graphics.FillPolygon(fill, pts);
                    graphics.DrawPolygon(rim, pts);
                    graphics.FillEllipse(dot, -radius * .22f, -radius * .25f, radius * .36f, radius * .36f);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawSwingBellyRub(Graphics graphics, DockMotion dock, double rubTime)
        {
            float env = ChibiMotion.Envelope(rubTime, ChibiMotion.SwingRubDuration, .18, .32);
            if (env <= .01f) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(dock.Seat.X, dock.Seat.Y);
                graphics.RotateTransform(dock.SwingTilt);
                DrawBellyRubArc(graphics, 0f, -46f, rubTime, env);
                DrawTummyRumble(graphics, 0f, -46f, rubTime, env, true);
                DrawThoughtCloud(graphics, 78f, -102f, FoodKind.Roujiamo, rubTime, env, false, -1f);
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawHungryIdleEffects(Graphics graphics, double age, ChibiMotion motion)
        {
            float env = ChibiMotion.Envelope(age, ChibiMotion.HungryIdleDuration, .24, .36);
            if (env <= .01f) return;

            float bx = PetArt.AnchorX + 2f + motion.Tilt * 1.0f;
            float by = 304f - motion.Lift;
            float rumblePulse = Math.Max(ChibiMotion.Pulse(age, .40, .50), ChibiMotion.Pulse(age, 1.24, .50));
            if (rumblePulse > .02f)
                DrawTummyRumble(graphics, bx, by, age, env * rumblePulse, false);

            // Delicate weary sweatdrop on left temple
            float dropP = (float)Math.Max(0, Math.Min(1, (age - .20) / 1.75));
            float dropOp = ChibiMotion.Envelope(age - .18, 1.80, .24, .38) * env;
            if (dropOp > .02f)
                DrawSweatDrop(graphics, PetArt.AnchorX - 49f + motion.Tilt * 1.1f, 182f + 12f * dropP - motion.Lift, dropOp);

            // Soft empty sigh puff drifting gently away
            for (int i = 0; i < 2; i++)
            {
                double t = (age - .72 - i * .32) / .95;
                if (t <= 0 || t >= 1) continue;
                float pf = (float)t;
                float op = (float)Math.Sin(pf * Math.PI) * env;
                float sx = PetArt.AnchorX - 42f - i * 8f - pf * 22f;
                float sy = 236f + i * 7f - pf * 14f - motion.Lift * .6f;
                DrawSighPuff(graphics, sx, sy, .85f + .25f * pf, op);
            }
        }

        private static void DrawBegFoodEffects(Graphics graphics, double age, int variant, ChibiMotion motion)
        {
            if (variant == 1)
            {
                // Eager starry-eye hops begging for food with two yummy food clouds!
                float env = ChibiMotion.Envelope(age, ChibiMotion.BegReachDuration, .16, .28);
                if (env <= .01f) return;

                DrawThoughtCloud(graphics, PetArt.AnchorX + 74f, 174f - motion.Lift * .6f, FoodKind.Tanghulu, age, env, true, -1f);
                DrawThoughtCloud(graphics, PetArt.AnchorX - 74f, 198f - motion.Lift * .5f, FoodKind.Baozi, age + .35, env * .92f, false, 1f);

                // Sparkles twinkling around her expectant expression
                for (int i = 0; i < 4; i++)
                {
                    double t = (age - .10 - i * .16) / .92;
                    if (t <= 0 || t >= 1) continue;
                    float pf = (float)t;
                    float op = ChibiMotion.Envelope(pf, 1, .18, .36) * env;
                    float side = i % 2 == 0 ? 1f : -1f;
                    float x = PetArt.AnchorX + side * (50f + (i / 2) * 14f + pf * 14f);
                    float y = 216f - (i / 2) * 20f - pf * 28f - motion.Lift * .5f;
                    DrawStarCandy(graphics, x, y, 5.0f * (.75f + .35f * op), pf * 90f,
                        i % 2 == 0 ? Color.FromArgb(255, 212, 92) : Color.FromArgb(255, 152, 168), op);
                }
            }
            else if (variant == 2)
            {
                // Low-battery starving wobble: blinking red empty battery + sigh puffs + tummy rumble
                float env = ChibiMotion.Envelope(age, ChibiMotion.BegDroopDuration, .22, .34);
                if (env <= .01f) return;

                DrawLowBatteryBadge(graphics, PetArt.AnchorX + 68f, 176f - motion.Lift * .5f, age, env);
                DrawTummyRumble(graphics, PetArt.AnchorX + 2f + motion.Tilt, 306f - motion.Lift, age, env * .85f, false);
                DrawSweatDrop(graphics, PetArt.AnchorX - 50f + motion.Tilt * 1.1f, 184f + (float)Math.Min(12, age * 6) - motion.Lift, env);
                for (int i = 0; i < 2; i++)
                {
                    double t = (age - .32 - i * .45) / 1.05;
                    if (t <= 0 || t >= 1) continue;
                    float pf = (float)t;
                    float op = (float)Math.Sin(pf * Math.PI) * env;
                    DrawSighPuff(graphics, PetArt.AnchorX - 48f - pf * 24f, 232f + i * 10f - pf * 16f, .92f + .2f * pf, op);
                }
            }
            else
            {
                // Variant 0: Belly-rub & tummy rumble whimper + craving thought cloud
                float env = ChibiMotion.Envelope(age, ChibiMotion.BegRubDuration, .18, .32);
                if (env <= .01f) return;

                float bx = PetArt.AnchorX + 2f + motion.Tilt;
                float by = 304f - motion.Lift;
                DrawBellyRubArc(graphics, bx, by, age, env);
                DrawTummyRumble(graphics, bx, by, age, env, true);
                DrawThoughtCloud(graphics, PetArt.AnchorX + 74f, 178f - motion.Lift * .6f, FoodKind.Baozi, age, env, false, -1f);
            }
        }

        private static void DrawEatFoodEffects(Graphics graphics, double age, FoodItem food, ChibiMotion motion)
        {
            if (food == null) return;
            double dur = food.EatDuration;
            float p = dur > .01 ? (float)Math.Max(0, Math.Min(1, age / dur)) : 0f;
            float env = ChibiMotion.Envelope(age, dur, .20, .30);
            if (env <= .01f) return;

            switch (food.ParticleStyle)
            {
                case FoodParticleStyle.Stars:
                {
                    Color[] sugarColors = {
                        Color.FromArgb(245, 86, 102), Color.FromArgb(255, 214, 104),
                        Color.FromArgb(255, 166, 186), Color.FromArgb(255, 240, 178)
                    };
                    for (int i = 0; i < 6; i++)
                    {
                        double t = (age - .36 - i * .26) / .88;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .16, .38) * env;
                        float side = i % 2 == 0 ? 1f : -1f;
                        float x = PetArt.AnchorX + side * (56f + (i % 3) * 14f + pf * 28f);
                        float y = 238f - (i % 2) * 20f - pf * 52f - motion.Lift * .5f;
                        DrawStarCandy(graphics, x, y, 5.4f + (i % 2) * 1.8f, pf * 140f * side, sugarColors[i % sugarColors.Length], op);
                    }
                    break;
                }
                case FoodParticleStyle.SavoryAura:
                {
                    DrawWarmFoodAura(graphics, Color.FromArgb(255, 208, 128), env * .85f);
                    for (int i = 0; i < 5; i++)
                    {
                        double t = (age - .38 - i * .32) / .95;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .16, .36) * env;
                        float side = i % 2 == 0 ? -1f : 1f;
                        float x = PetArt.AnchorX + side * (58f + (i % 3) * 14f + pf * 24f);
                        float y = 228f - (i % 2) * 18f - pf * 50f - motion.Lift * .5f;
                        if (i % 2 == 0) DrawMusicNote(graphics, x, y, .92f, side * 12f, op, i == 2);
                        else DrawStarCandy(graphics, x, y, 5.6f, pf * 110f, Color.FromArgb(255, 202, 92), op);
                    }
                    break;
                }
                case FoodParticleStyle.WarmSteamy:
                {
                    DrawWarmFoodAura(graphics, Color.FromArgb(255, 228, 166), env * .80f);
                    for (int i = 0; i < 4; i++)
                    {
                        double t = (age - .42 - i * .36) / 1.05;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .18, .38) * env;
                        float side = i % 2 == 0 ? 1f : -1f;
                        float x = PetArt.AnchorX + side * (56f + (i / 2) * 16f + pf * 22f);
                        float y = 232f - (i % 2) * 16f - pf * 48f;
                        if (i % 2 == 0) DrawWarmPetal(graphics, x, y, side * (16f + 35f * pf), op, true);
                        else DrawMusicNote(graphics, x, y, .88f, side * 10f, op, false);
                    }
                    break;
                }
                case FoodParticleStyle.SweetHearts:
                {
                    for (int i = 0; i < 5; i++)
                    {
                        double t = (age - .26 - i * .28) / .96;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .18, .36) * env;
                        float side = i % 2 == 0 ? -1f : 1f;
                        float x = PetArt.AnchorX + side * (58f + (i % 3) * 12f + pf * 24f);
                        float y = 222f - (i % 2) * 16f - pf * 54f - motion.Lift * .4f;
                        if (i % 2 == 0) DrawMiniHeart(graphics, x, y, .65f + .18f * op, side * (12f + 16f * pf), op);
                        else DrawWarmPetal(graphics, x, y, side * (22f + 42f * pf), op, true);
                    }
                    break;
                }
                case FoodParticleStyle.MintLeaves:
                {
                    for (int i = 0; i < 5; i++)
                    {
                        double t = (age - .28 - i * .28) / .92;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .18, .34) * env;
                        float side = i % 2 == 0 ? 1f : -1f;
                        float x = PetArt.AnchorX + side * (60f + (i % 3) * 14f + pf * 26f);
                        float y = 226f - (i % 2) * 18f - pf * 50f - motion.Lift * .5f;
                        if (i % 2 == 0) DrawLuckyLeaf(graphics, x, y, side * (18f + 38f * pf), op);
                        else DrawStarCandy(graphics, x, y, 5.2f, pf * 120f, Color.FromArgb(148, 224, 174), op);
                    }
                    break;
                }
                case FoodParticleStyle.BerryCelebration:
                {
                    // Gentle pink hearts during cream scoops, climaxing with a berry-pink celebration burst when eating the strawberry!
                    for (int i = 0; i < 5; i++)
                    {
                        double t = (age - .26 - i * .32) / 1.00;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .18, .36) * env;
                        float side = i % 2 == 0 ? -1f : 1f;
                        float x = PetArt.AnchorX + side * (56f + (i % 3) * 14f + pf * 26f);
                        float y = 224f - (i % 2) * 18f - pf * 52f - motion.Lift * .5f;
                        DrawMiniHeart(graphics, x, y, .64f + .24f * op, side * (10f + 16f * pf), op);
                    }
                    if (p >= .64f)
                    {
                        double burstAge = (p - .64f) / .34f;
                        if (burstAge > 0 && burstAge < 1)
                        {
                            float pf = (float)burstAge;
                            float op = ChibiMotion.Envelope(pf, 1, .14, .42);
                            for (int i = 0; i < 4; i++)
                            {
                                double ang = -Math.PI * .85 + i * (Math.PI * .70 / 3.0);
                                float dist = 48f + 56f * ChibiMotion.Ease(pf);
                                float x = PetArt.AnchorX + (float)Math.Cos(ang) * dist;
                                float y = 210f + (float)Math.Sin(ang) * dist * .78f - motion.Lift * .5f;
                                DrawStarCandy(graphics, x, y, 6.2f, pf * 130f,
                                    i % 2 == 0 ? Color.FromArgb(245, 92, 134) : Color.FromArgb(255, 224, 132), op);
                            }
                        }
                    }
                    break;
                }
                case FoodParticleStyle.NoodleNotes:
                {
                    DrawWarmFoodAura(graphics, Color.FromArgb(255, 206, 122), env * .92f);
                    for (int i = 0; i < 5; i++)
                    {
                        double t = (age - .42 - i * .36) / 1.05;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .18, .36) * env;
                        float side = i % 2 == 0 ? 1f : -1f;
                        float x = PetArt.AnchorX + side * (60f + (i % 3) * 13f + pf * 24f);
                        float y = 232f - (i % 2) * 20f - pf * 54f;
                        if (i % 2 == 0) DrawMusicNote(graphics, x, y, .96f, side * 12f, op, i == 0 || i == 4);
                        else DrawStarCandy(graphics, x, y, 5.4f, pf * 100f, Color.FromArgb(255, 204, 96), op);
                    }
                    break;
                }
                case FoodParticleStyle.BobaBubbles:
                {
                    Color[] bobaBubbles = {
                        Color.FromArgb(228, 192, 148), Color.FromArgb(255, 236, 194),
                        Color.FromArgb(148, 102, 68), Color.FromArgb(255, 212, 168)
                    };
                    for (int i = 0; i < 6; i++)
                    {
                        double t = (age - .28 - i * .30) / 1.02;
                        if (t <= 0 || t >= 1) continue;
                        float pf = (float)t;
                        float op = ChibiMotion.Envelope(pf, 1, .18, .36) * env;
                        float side = i % 2 == 0 ? 1f : -1f;
                        float x = PetArt.AnchorX + side * (56f + (i % 3) * 14f + pf * 22f) + 5f * (float)Math.Sin(pf * 6 + i);
                        float y = 232f - (i % 2) * 18f - pf * 56f;
                        if (i == 1 || i == 4)
                            DrawMusicNote(graphics, x, y, .90f, side * 12f, op, i == 4);
                        else
                        {
                            float r = 4.2f + (i % 3) * 1.3f + pf * 1.6f;
                            Color c = bobaBubbles[i % bobaBubbles.Length];
                            using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(168 * op), c)))
                            using (Pen rim = new Pen(Color.FromArgb((int)(205 * op), 118, 78, 52), 1.1f))
                            using (SolidBrush hi = new SolidBrush(Color.FromArgb((int)(225 * op), 255, 255, 255)))
                            {
                                graphics.FillEllipse(fill, x - r, y - r, r * 2, r * 2);
                                graphics.DrawEllipse(rim, x - r, y - r, r * 2, r * 2);
                                graphics.FillEllipse(hi, x - r * .44f, y - r * .48f, r * .46f, r * .46f);
                            }
                        }
                    }
                    break;
                }
            }
        }

        private static void DrawWarmFoodAura(Graphics graphics, Color tint, float opacity)
        {
            if (opacity <= .02f) return;
            using (GraphicsPath aura = new GraphicsPath())
            {
                aura.AddEllipse(PetArt.AnchorX - 72f, 152f, 144f, 112f);
                using (PathGradientBrush glow = new PathGradientBrush(aura))
                {
                    glow.CenterColor = Color.FromArgb((int)(56 * opacity), tint);
                    glow.SurroundColors = new[] { Color.FromArgb(0, tint) };
                    graphics.FillPath(glow, aura);
                }
            }
        }

        private static void DrawTummyRumble(Graphics graphics, float cx, float cy, double age, float opacity, bool continuous)
        {
            float pulse = continuous ? (.62f + .38f * (float)Math.Abs(Math.Sin(age * 4.8))) : 1f;
            float op = opacity * pulse;
            int alpha = (int)(238 * op);
            if (alpha <= 6) return;
            float jitter = (float)Math.Sin(age * 34.0) * 1.5f;
            using (Pen rim = new Pen(Color.FromArgb((int)(alpha * .82f), 255, 255, 255), 4.6f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen wave = new Pen(Color.FromArgb(alpha, 232, 92, 68), 2.35f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                for (int i = 0; i < 2; i++)
                {
                    float dx = 36f + i * 8.5f + jitter;
                    float h = 18f + i * 6f;
                    // Left rumble arc "("
                    graphics.DrawArc(rim, cx - dx - 6f, cy - h * .5f, 12f, h, 122, 116);
                    graphics.DrawArc(wave, cx - dx - 6f, cy - h * .5f, 12f, h, 122, 116);
                    // Right rumble arc ")"
                    graphics.DrawArc(rim, cx + dx - 6f, cy - h * .5f, 12f, h, -58, 116);
                    graphics.DrawArc(wave, cx + dx - 6f, cy - h * .5f, 12f, h, -58, 116);
                }
            }
        }

        private static void DrawBellyRubArc(Graphics graphics, float cx, float cy, double age, float opacity)
        {
            int alpha = (int)(242 * opacity);
            if (alpha <= 6) return;

            // Warm soft circular motion trail indicating circular tummy rubbing
            float spin = (float)(age * 420.0 % 360.0);
            using (Pen trailGlow = new Pen(Color.FromArgb((int)(185 * opacity), 255, 255, 255), 4.8f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen trail = new Pen(Color.FromArgb((int)(225 * opacity), 244, 128, 86), 2.35f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                graphics.DrawArc(trailGlow, cx - 17f, cy - 12f, 34f, 24f, spin, 215f);
                graphics.DrawArc(trail, cx - 17f, cy - 12f, 34f, 24f, spin, 215f);
            }

            // Cute chibi rubbing palm gliding along the circular path over her belly
            double rad = (spin + 215.0) * Math.PI / 180.0;
            float hx = cx + 12f * (float)Math.Cos(rad);
            float hy = cy + 8.0f * (float)Math.Sin(rad);
            GraphicsState hs = graphics.Save();
            try
            {
                graphics.TranslateTransform(hx, hy);
                graphics.RotateTransform(-18f + 12f * (float)Math.Sin(age * 6.0));
                using (SolidBrush skin = new SolidBrush(Color.FromArgb(alpha, 255, 232, 214)))
                using (SolidBrush cuff = new SolidBrush(Color.FromArgb(alpha, 252, 253, 255)))
                using (Pen outline = new Pen(Color.FromArgb(alpha, 134, 92, 74), 1.35f))
                {
                    graphics.FillEllipse(cuff, 4.0f, -4.0f, 8.2f, 9.0f);
                    graphics.DrawEllipse(outline, 4.0f, -4.0f, 8.2f, 9.0f);
                    graphics.FillEllipse(skin, -7.2f, -5.4f, 13.5f, 11.2f);
                    graphics.DrawEllipse(outline, -7.2f, -5.4f, 13.5f, 11.2f);
                    graphics.FillEllipse(skin, -9.2f, -2.4f, 4.6f, 4.2f);
                }
            }
            finally { graphics.Restore(hs); }
        }

        private static void DrawThoughtCloud(Graphics graphics, float cx, float cy, FoodKind food, double age, float opacity, bool withCutlery, float dir)
        {
            if (opacity <= .02f) return;
            float bob = 3.2f * (float)Math.Sin(age * 4.2);
            float scale = .80f + .20f * ChibiMotion.Ease(age / .22);
            int alpha = (int)(246 * opacity);
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(cx, cy + bob);
                graphics.ScaleTransform(scale, scale);

                // Trailing thought bubbles pointing toward Suiguang's head
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 255, 253, 248)))
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb((int)(36 * opacity), 58, 78, 114)))
                using (Pen rim = new Pen(Color.FromArgb((int)(225 * opacity), 184, 170, 154), 1.45f))
                using (Pen outerRim = new Pen(Color.FromArgb((int)(210 * opacity), 184, 170, 154), 2.8f))
                {
                    graphics.FillEllipse(fill, dir * 27f - 3.5f, 22f, 7f, 7f);
                    graphics.DrawEllipse(rim, dir * 27f - 3.5f, 22f, 7f, 7f);
                    graphics.FillEllipse(fill, dir * 19f - 5f, 14f, 10f, 10f);
                    graphics.DrawEllipse(rim, dir * 19f - 5f, 14f, 10f, 10f);

                    // Fluffy 5-lobe cloud: drop shadow -> outer strokes -> white fills so outer silhouette has clean border with zero internal seams!
                    RectangleF[] lobes = {
                        new RectangleF(-24f, -15f, 22f, 20f),
                        new RectangleF(-11f, -23f, 24f, 22f),
                        new RectangleF(4f, -15f, 21f, 20f),
                        new RectangleF(-18f, -5f, 24f, 18f),
                        new RectangleF(-3f, -5f, 23f, 18f)
                    };
                    GraphicsState sh = graphics.Save();
                    graphics.TranslateTransform(0, 2.2f);
                    for (int i = 0; i < lobes.Length; i++) graphics.FillEllipse(shadow, lobes[i]);
                    graphics.Restore(sh);
                    for (int i = 0; i < lobes.Length; i++) graphics.DrawEllipse(outerRim, lobes[i]);
                    for (int i = 0; i < lobes.Length; i++) graphics.FillEllipse(fill, lobes[i]);
                }

                // Miniature crisp food illustration inside the thought cloud!
                FoodArt.DrawIcon(graphics, food, new RectangleF(-14f, -17f, 28f, 28f), opacity);

                if (withCutlery)
                {
                    // Tiny crossed fork & spoon accent at bottom-right edge of cloud
                    using (Pen utensil = new Pen(Color.FromArgb(alpha, 124, 142, 168), 1.6f)
                        { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        graphics.DrawLine(utensil, 15f, -14f, 23f, -2f);
                        graphics.DrawLine(utensil, 23f, -14f, 15f, -2f);
                    }
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawLowBatteryBadge(Graphics graphics, float cx, float cy, double age, float opacity)
        {
            if (opacity <= .02f) return;
            float bob = 2.8f * (float)Math.Sin(age * 3.8);
            bool blinkOn = Math.Sin(age * 11.5) > -.25;
            int alpha = (int)(242 * opacity);
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(cx, cy + bob);
                using (GraphicsPath shell = PetMenuTheme.Round(new RectangleF(-17f, -10f, 31f, 20f), 4.5f))
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(alpha, 255, 251, 250)))
                using (SolidBrush tip = new SolidBrush(Color.FromArgb(alpha, 158, 122, 128)))
                using (Pen border = new Pen(Color.FromArgb(alpha, 178, 86, 98), 1.6f))
                {
                    graphics.FillPath(bg, shell);
                    graphics.DrawPath(border, shell);
                    graphics.FillRectangle(tip, 14.5f, -4.5f, 3.8f, 9f);
                }
                if (blinkOn)
                {
                    using (SolidBrush red = new SolidBrush(Color.FromArgb(alpha, 232, 74, 88)))
                        graphics.FillRectangle(red, -13.5f, -6.5f, 6.2f, 13f);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawSweatDrop(Graphics graphics, float x, float y, float opacity)
        {
            int alpha = (int)(225 * opacity);
            if (alpha <= 6) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                using (GraphicsPath drop = new GraphicsPath())
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, 168, 220, 255)))
                using (Pen rim = new Pen(Color.FromArgb(alpha, 92, 146, 198), 1.2f))
                using (SolidBrush hi = new SolidBrush(Color.FromArgb((int)(210 * opacity), 255, 255, 255)))
                {
                    drop.AddBezier(0, -8, 5, -1, 6, 4, 0, 7);
                    drop.AddBezier(0, 7, -6, 4, -5, -1, 0, -8);
                    drop.CloseFigure();
                    graphics.FillPath(fill, drop);
                    graphics.DrawPath(rim, drop);
                    graphics.FillEllipse(hi, -2.5f, 0f, 2.2f, 3.2f);
                }
            }
            finally { graphics.Restore(st); }
        }

        private static void DrawSighPuff(Graphics graphics, float x, float y, float scale, float opacity)
        {
            int alpha = (int)(185 * opacity);
            if (alpha <= 6) return;
            GraphicsState st = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.ScaleTransform(scale, scale);
                using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(145 * opacity), 232, 242, 252)))
                using (Pen rim = new Pen(Color.FromArgb(alpha, 138, 168, 202), 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.FillEllipse(fill, -8f, -5f, 11f, 9f);
                    graphics.FillEllipse(fill, -2f, -7f, 10f, 9f);
                    graphics.DrawArc(rim, -8f, -5f, 11f, 9f, 110, 170);
                    graphics.DrawArc(rim, -2f, -7f, 10f, 9f, 220, 180);
                }
            }
            finally { graphics.Restore(st); }
        }
    }
}
