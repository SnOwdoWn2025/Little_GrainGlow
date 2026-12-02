using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;

namespace SuiGuang
{
    internal sealed class PetArt : IDisposable
    {
        internal const int Width = 320;
        internal const int Height = 423;
        internal const int HangingHeight = 510;
        internal const int AnchorX = 160;
        internal const int AnchorY = 398;

        private static readonly Color[] CandyColors = {
            Color.FromArgb(251, 167, 200), Color.FromArgb(151, 203, 250), Color.FromArgb(255, 218, 120)
        };
        private static readonly PointF[] CandyWrapper = {
            new PointF(-4, -3), new PointF(-12, -6), new PointF(-11, 5), new PointF(-4, 2),
            new PointF(4, 2), new PointF(11, 6), new PointF(12, -5), new PointF(4, -3)
        };

        private readonly IllustratedPet illustration = new IllustratedPet();
        private readonly FurnitureArt furniture = new FurnitureArt();
        private readonly Bitmap speechBadge = LoadSpeechBadge();
        private readonly Font nameFont = new Font("Microsoft YaHei", 10, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font speechFont = new Font("Microsoft YaHei", 13, FontStyle.Regular, GraphicsUnit.Pixel);
        private readonly Font statusFont = new Font("Microsoft YaHei", 13, FontStyle.Bold, GraphicsUnit.Pixel);

        internal static Icon LoadIcon()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SuiGuang.pet.ico"))
            {
                if (stream == null) throw new InvalidOperationException("缺少穗光的托盘图标。");
                using (Icon icon = new Icon(stream)) return (Icon)icon.Clone();
            }
        }

        private static Bitmap LoadSpeechBadge()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("SuiGuang.speech-club-logo.png"))
            {
                if (stream == null) throw new InvalidOperationException("缺少对话气泡的社团图标。");
                using (Bitmap logo = new Bitmap(stream)) return logo.Clone(new Rectangle(Point.Empty, logo.Size), PixelFormat.Format32bppArgb);
            }
        }

        internal void Draw(Graphics graphics, float scale, PetFrame frame)
        {
            graphics.Clear(Color.Transparent);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.ScaleTransform(scale, scale);
            if (frame.ClipToDockArea) graphics.SetClip(frame.DockClip);

            ChibiMotion motion = ChibiMotion.At(frame);
            DockMotion dock = DockMotion.At(frame, ref motion);
            StoolRest rest = StoolRest.At(frame, ref motion);
            furniture.DrawBehind(graphics, rest, frame.StudyTime);
            HangingSwing.Draw(graphics, frame, dock, false);
            illustration.Draw(graphics, frame, motion, dock, rest);
            HangingSwing.Draw(graphics, frame, dock, true);
            furniture.DrawInFront(graphics, rest);

            if (frame.Pose == Pose.Cheer || (frame.Pose == Pose.Pat && frame.ActionVariant == 0))
                DrawSparkles(graphics, frame.PoseTime, frame.Pose == Pose.Cheer);
            if (frame.Pose == Pose.Cheer || (frame.Pose == Pose.Pat && (frame.ActionVariant == 0 || frame.ActionVariant == 3)))
                DrawHearts(graphics, frame.PoseTime, frame.Pose == Pose.Cheer ? 3 : 2);
            if (frame.Pose == Pose.Pout) DrawAnnoyance(graphics, frame.PoseTime, motion, false);
            else if (frame.ModeGuardKind == 2 && frame.ModeGuardTime >= 0)
                DrawAnnoyance(graphics, frame.ModeGuardTime, motion, rest.Seated > .4f);
            if (frame.Pose == Pose.Treat && frame.ActionVariant == 0) DrawCandies(graphics, frame.PoseTime);
            if (frame.Pose == Pose.SnackJoy) DrawSnackJoy(graphics, frame.PoseTime, motion.Lift);
            BehaviorEffects.Draw(graphics, frame, motion, dock);

            float minX = frame.VisibleRight > frame.VisibleLeft ? Math.Max(4f, frame.VisibleLeft) : 4f;
            float maxX = frame.VisibleRight > frame.VisibleLeft ? Math.Min(Width - 4f, frame.VisibleRight) : Width - 4f;
            float spriteTop = AnchorY - motion.Lift - 260 * motion.StretchY + (37f - 10f * frame.StudyWeight) * rest.Seated;
            bool hanging = frame.ClipToDockArea && frame.Dock == EdgeDock.Top && dock.Weight > 0;
            if (hanging)
                spriteTop = Math.Min(Height - 24, Math.Max(spriteTop, frame.DockClip.Top + 224));
            if (!String.IsNullOrEmpty(frame.Speech))
            {
                float bubbleOffset = hanging ? Math.Max(4f, frame.DockClip.Top + 6f) : Math.Max(0, spriteTop - 96);
                int bubbleMood = frame.ModeGuardKind != 0 ? frame.ModeGuardKind
                    : (frame.Pose == Pose.BegFood || (frame.Dock == EdgeDock.Top && frame.Hungry && frame.SwingRubTime >= 0) ? 3 : 0);
                DrawSpeech(graphics, frame.Speech, bubbleOffset, minX, maxX, frame.SpeechAge, frame.SpeechDuration, bubbleMood);
            }
            else if (!String.IsNullOrEmpty(frame.Status) && frame.Pose != Pose.Dragged)
            {
                float pillWidth = MeasureStatusWidth(graphics, frame.Status);
                if (hanging)
                {
                    const float clearGrip = PetArt.AnchorX + 50;
                    if (maxX - clearGrip >= pillWidth) minX = clearGrip;
                    else maxX = Math.Min(maxX, PetArt.AnchorX - 50);
                    DrawStatus(graphics, frame.Status, pillWidth, Math.Max(9, frame.DockClip.Top + 8), minX, maxX, frame);
                }
                else DrawStatus(graphics, frame.Status, pillWidth, Math.Max(9, spriteTop - 40), minX, maxX, frame);
            }
        }

        private static void DrawHearts(Graphics graphics, double time, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double age = (time - .10 - i * .13) / .78;
                if (age <= 0 || age >= 1) continue;
                double opacity = Math.Min(1, Math.Min(age * 7, (1 - age) * 4));
                float side = i == 1 ? 1 : -1;
                float x = AnchorX + side * (78 + i * 5 + (float)age * 24);
                float y = 148 + i * 28 - (float)age * 46;
                float pop = .75f + .25f * ChibiMotion.Ease(age / .22);
                GraphicsState offset = graphics.Save();
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(side * (12 + 22 * (float)age));
                graphics.ScaleTransform(pop, pop);
                using (SolidBrush fill = new SolidBrush(Color.FromArgb((int)(255 * opacity), 255, 145, 166)))
                using (Pen edge = new Pen(Color.FromArgb((int)(215 * opacity), 183, 85, 119), 1.3f))
                using (GraphicsPath heart = new GraphicsPath())
                {
                    heart.AddBezier(0, 7, -19, -4, -8, -15, 0, -6);
                    heart.AddBezier(0, -6, 8, -15, 19, -4, 0, 7);
                    heart.CloseFigure();
                    graphics.FillPath(fill, heart);
                    graphics.DrawPath(edge, heart);
                }
                graphics.Restore(offset);
            }
        }

        private static void DrawAnnoyance(Graphics graphics, double time, ChibiMotion motion, bool seated)
        {
            double duration = seated ? ChibiMotion.FocusAngryDuration : 1.48;
            float env = ChibiMotion.Envelope(time, duration, .13, .28);
            if (env <= .01f) return;
            float pop = .72f + .28f * ChibiMotion.Ease(time / .14) + .12f * (float)Math.Abs(Math.Sin(time * 9.5));
            float lift = (float)(3.2 * Math.Abs(Math.Sin(time * 10)));
            float x = (seated ? 236f : 244f) + motion.Tilt * 1.5f;
            float y = (seated ? 196f : 163f) - lift - motion.Lift * .75f;
            int alpha = (int)(255 * env);
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(motion.Tilt * .6f);
                graphics.ScaleTransform(pop, pop);
                using (Pen outline = new Pen(Color.FromArgb(alpha, 178, 74, 99), 5.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Pen accent = new Pen(Color.FromArgb(alpha, 255, 134, 142), 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (GraphicsPath paths = new GraphicsPath())
                {
                    for (int i = 0; i < 4; i++)
                    {
                        using (Matrix turn = new Matrix())
                        using (GraphicsPath corner = new GraphicsPath())
                        {
                            corner.AddBezier(-10, -5, -4, -3, -3, -4, -5, -10);
                            turn.RotateAt(i * 90 + 18, PointF.Empty);
                            corner.Transform(turn);
                            paths.AddPath(corner, false);
                        }
                    }
                    graphics.DrawPath(outline, paths);
                    graphics.DrawPath(accent, paths);
                }
            }
            finally { graphics.Restore(state); }
        }

        private static void DrawSparkles(Graphics graphics, double time, bool cheerPose)
        {
            if (time > 0.92) return;
            for (int i = 0; i < (cheerPose ? 5 : 3); i++)
            {
                double age = time - i * .055;
                if (age < 0 || age > .78) continue;
                float x = AnchorX + (i % 2 == 0 ? -1 : 1) * (73 + (i / 2) * 12 + (float)age * 29);
                float y = AnchorY - 206 + (i % 3) * 22 - (float)age * 48;
                float radius = (i % 3 == 0 ? 9 : 5.5f) * (float)Math.Sin(Math.PI * age / .78);
                int alpha = Math.Min(245, (int)(320 * Math.Sin(Math.PI * age / .78)));
                Color color = i % 2 == 0 ? Color.FromArgb(alpha, 247, 185, 66) : Color.FromArgb(alpha, 87, 164, 226);
                DrawSparkle(graphics, x, y, radius, color);
            }
        }

        private static void DrawSparkle(Graphics graphics, float x, float y, float radius, Color color)
        {
            float inner = radius * .24f;
            using (SolidBrush brush = new SolidBrush(color))
                graphics.FillPolygon(brush, new[] {
                    new PointF(x, y - radius), new PointF(x + inner, y - inner),
                    new PointF(x + radius, y), new PointF(x + inner, y + inner),
                    new PointF(x, y + radius), new PointF(x - inner, y + inner),
                    new PointF(x - radius, y), new PointF(x - inner, y - inner)
                });
        }

        private static void DrawSnackJoy(Graphics graphics, double age, float lift)
        {
            for (int i = 0; i < 4; i++)
            {
                double progress = (age - .20 - .085 * i) / .60;
                if (progress <= 0 || progress >= 1) continue;
                float p = (float)progress;
                float glow = ChibiMotion.Envelope(p, 1, .18, .50);
                int alpha = (int)(244 * glow);
                float side = i % 2 == 0 ? -1f : 1f;
                float x = AnchorX + side * (72 + (i / 2) * 16 + 26 * p);
                float y = AnchorY - 196 - 32 * p - (i % 3) * 12 - .8f * lift;
                Color color = i % 2 == 0 ? Color.FromArgb(alpha, 254, 204, 98) : Color.FromArgb(alpha, 139, 209, 247);
                DrawSparkle(graphics, x, y, (i < 2 ? 8.8f : 6.0f) * glow, color);
            }
        }

        private static void DrawCandies(Graphics graphics, double time)
        {
            for (int i = 0; i < CandyColors.Length; i++)
            {
                float progress = (float)((time - .04 - i * .11) / .82);
                if (progress <= 0 || progress >= 1) continue;

                float opacity = Math.Min(1, Math.Min(progress * 8, (1 - progress) * 4));
                int alpha = (int)(255 * opacity);
                int side = i == 1 ? 1 : -1;
                float x = AnchorX + side * (82 + progress * 24 + i * 3);
                float y = AnchorY - 196 + i * 34 - progress * 52;
                GraphicsState placement = graphics.Save();
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(side * (-25 + progress * 80));
                float size = .70f + .30f * opacity;
                graphics.ScaleTransform(size, size);

                using (SolidBrush paper = new SolidBrush(Color.FromArgb(alpha, CandyColors[i])))
                using (Pen edge = new Pen(Color.FromArgb(alpha, 115, 95, 133), 1.15f) { LineJoin = LineJoin.Round })
                using (Pen highlight = new Pen(Color.FromArgb((int)(210 * opacity), Color.White), 1.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.FillPolygon(paper, CandyWrapper);
                    graphics.DrawPolygon(edge, CandyWrapper);
                    graphics.FillEllipse(paper, -6, -6, 12, 12);
                    graphics.DrawEllipse(edge, -6, -6, 12, 12);
                    graphics.DrawArc(highlight, -4, -4, 8, 8, 205, 102);
                    graphics.DrawLine(highlight, -10, -3, -7, -1);
                    graphics.DrawLine(highlight, 7, 1, 10, 3);
                }

                graphics.Restore(placement);
                DrawSparkle(graphics, x - side * 10, y - 15, 4 * opacity, Color.FromArgb(alpha, 247, 188, 70));
            }
        }

        private float MeasureStatusWidth(Graphics graphics, string status)
        {
            float textW = graphics.MeasureString(status, statusFont, 240, StringFormat.GenericTypographic).Width;
            return Math.Max(118f, Math.Min(196f, textW + 46f));
        }

        private void DrawStatus(Graphics graphics, string status, float pillWidth, float top, float minX, float maxX, PetFrame frame)
        {
            float left = Math.Max(minX, Math.Min(maxX - pillWidth, AnchorX - pillWidth * .5f));
            bool isBreak = frame.FocusBreak || status.StartsWith("休息", StringComparison.Ordinal);
            bool isPaused = frame.FocusPaused || status.StartsWith("暂停", StringComparison.Ordinal);
            Color bgTop = isBreak ? Color.FromArgb(255, 250, 238) : isPaused ? Color.FromArgb(245, 248, 253) : Color.FromArgb(242, 251, 247);
            Color bgBot = isBreak ? Color.FromArgb(252, 240, 218) : isPaused ? Color.FromArgb(232, 238, 248) : Color.FromArgb(226, 245, 239);
            Color rim = isBreak ? Color.FromArgb(215, 182, 128) : isPaused ? Color.FromArgb(164, 180, 204) : Color.FromArgb(132, 182, 178);
            Color fg = isBreak ? Color.FromArgb(110, 74, 34) : isPaused ? Color.FromArgb(66, 82, 106) : Color.FromArgb(32, 66, 82);
            Color accent = isBreak ? Color.FromArgb(214, 146, 48) : isPaused ? Color.FromArgb(116, 134, 162) : Color.FromArgb(52, 136, 152);
            const float h = 30f;

            GraphicsState placement = graphics.Save();
            graphics.TranslateTransform(left, top);
            using (GraphicsPath pill = PetMenuTheme.Round(new RectangleF(0, 0, pillWidth, h), h * .5f))
            using (GraphicsPath inner = PetMenuTheme.Round(new RectangleF(1f, 1f, pillWidth - 2f, h - 2f), h * .5f - 1f))
            using (LinearGradientBrush background = new LinearGradientBrush(new RectangleF(0, 0, pillWidth, h), bgTop, bgBot, LinearGradientMode.Vertical))
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(38, 38, 68, 114)))
            using (SolidBrush ink = new SolidBrush(fg))
            using (Pen gleam = new Pen(Color.FromArgb(170, 255, 255, 255), 1.0f))
            using (Pen border = new Pen(rim, 1.2f))
            using (Pen trackRing = new Pen(Color.FromArgb(72, accent), 2.0f))
            using (Pen progressRing = new Pen(accent, 2.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen clock = new Pen(fg, 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                GraphicsState shadowPlacement = graphics.Save();
                graphics.TranslateTransform(0, 2.2f);
                graphics.FillPath(shadow, pill);
                graphics.Restore(shadowPlacement);

                graphics.FillPath(background, pill);
                graphics.DrawPath(gleam, inner);
                graphics.DrawPath(border, pill);

                // Miniature dial with live circular focus progress arc
                const float dialX = 11f, dialY = 7.5f, dialD = 15f;
                graphics.DrawEllipse(trackRing, dialX, dialY, dialD, dialD);
                float progress = Math.Max(0f, Math.Min(1f, frame.FocusProgress));
                if (progress > .01f)
                    graphics.DrawArc(progressRing, dialX, dialY, dialD, dialD, -90f, 360f * progress);
                float cx = dialX + dialD * .5f, cy = dialY + dialD * .5f;
                double handAngle = isPaused ? 0 : (frame.Time * Math.PI / 6.0);
                float hx = cx + 3.4f * (float)Math.Sin(handAngle);
                float hy = cy - 3.4f * (float)Math.Cos(handAngle);
                graphics.DrawLine(clock, cx, cy, hx, hy);
                graphics.DrawLine(clock, cx, cy, cx + 2.6f, cy);

                graphics.DrawString(status, statusFont, ink, 32f, 6.5f, StringFormat.GenericTypographic);
            }
            graphics.Restore(placement);
        }

        private void DrawSpeech(Graphics graphics, string speech, float offset, float minX, float maxX,
            double speechAge, double speechDuration, int moodKind)
        {
            float alphaFactor = 1f, popScale = 1f, riseY = 0f;
            if (speechDuration > .01)
            {
                float enter = ChibiMotion.Ease(speechAge / .16);
                float exit = ChibiMotion.Ease((speechDuration - speechAge) / .22);
                alphaFactor = Math.Min(enter, exit);
                if (alphaFactor <= .01f) return;
                // Gentle spring pop-in on entry
                float overshoot = ChibiMotion.Pulse(speechAge, .08, .18) * .035f;
                popScale = .92f + .08f * enter + overshoot;
                riseY = 6.5f * (1 - enter) - 3.5f * (1 - exit);
            }

            float textWidth = graphics.MeasureString(speech, speechFont, 240, StringFormat.GenericTypographic).Width;
            float available = Math.Max(156f, maxX - minX);
            float bubbleWidth = Math.Min(available, Math.Max(170f, Math.Min(256f, textWidth + 72f)));
            float textBoxWidth = Math.Max(72f, bubbleWidth - 58f);
            float textHeight = graphics.MeasureString(speech, speechFont, (int)Math.Ceiling(textBoxWidth),
                StringFormat.GenericTypographic).Height;
            float extraH = Math.Max(0f, Math.Min(42f, textHeight - 17f));
            float left = Math.Max(minX, Math.Min(maxX - bubbleWidth, AnchorX - bubbleWidth * .5f));
            float tailX = Math.Max(left + 28f, Math.Min(left + bubbleWidth - 28f, AnchorX));
            int a255 = (int)(255 * alphaFactor);

            Color topTone = moodKind == 2 ? Color.FromArgb(a255, 255, 249, 250)
                : moodKind == 1 ? Color.FromArgb(a255, 247, 251, 255)
                : moodKind == 3 ? Color.FromArgb(a255, 255, 250, 243)
                : Color.FromArgb(a255, 255, 253, 247);
            Color botTone = moodKind == 2 ? Color.FromArgb(a255, 255, 238, 241)
                : moodKind == 1 ? Color.FromArgb(a255, 236, 244, 254)
                : moodKind == 3 ? Color.FromArgb(a255, 255, 238, 224)
                : Color.FromArgb(a255, 255, 246, 228);
            Color borderTone = moodKind == 2 ? Color.FromArgb(a255, 224, 166, 178)
                : moodKind == 1 ? Color.FromArgb(a255, 164, 191, 222)
                : moodKind == 3 ? Color.FromArgb(a255, 228, 176, 136)
                : Color.FromArgb(a255, 178, 198, 224);
            Color nameTone = moodKind == 2 ? Color.FromArgb(a255, 174, 66, 88)
                : moodKind == 1 ? Color.FromArgb(a255, 62, 102, 158)
                : moodKind == 3 ? Color.FromArgb(a255, 184, 92, 46)
                : Color.FromArgb(a255, 45, 99, 174);
            Color dotTone = moodKind == 2 ? Color.FromArgb(a255, 238, 112, 128)
                : moodKind == 1 ? Color.FromArgb(a255, 114, 164, 218)
                : moodKind == 3 ? Color.FromArgb(a255, 232, 112, 92)
                : Color.FromArgb(a255, 242, 184, 72);

            GraphicsState placement = graphics.Save();
            graphics.TranslateTransform(tailX, offset + 81 + extraH + riseY);
            graphics.ScaleTransform(popScale, popScale);
            graphics.TranslateTransform(-tailX, -(81 + extraH));
            RectangleF gradBox = new RectangleF(left, 12, bubbleWidth, 68 + extraH);
            using (GraphicsPath bubble = SpeechOutline(left, bubbleWidth, tailX, extraH))
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb((int)(38 * alphaFactor), 40, 70, 118)))
            using (LinearGradientBrush background = new LinearGradientBrush(gradBox, topTone, botTone, LinearGradientMode.Vertical))
            using (SolidBrush badgeHalo = new SolidBrush(Color.FromArgb((int)(210 * alphaFactor), 255, 255, 255)))
            using (Pen badgeRim = new Pen(Color.FromArgb((int)(140 * alphaFactor), borderTone), 1.0f))
            using (SolidBrush nameInk = new SolidBrush(nameTone))
            using (SolidBrush dotBrush = new SolidBrush(dotTone))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(a255, 29, 48, 77)))
            using (Pen gleam = new Pen(Color.FromArgb((int)(185 * alphaFactor), 255, 255, 255), 1.15f))
            using (Pen border = new Pen(borderTone, 1.25f))
            {
                GraphicsState transform = graphics.Save();
                graphics.TranslateTransform(0, 3.2f);
                graphics.FillPath(shadow, bubble);
                graphics.Restore(transform);
                graphics.FillPath(background, bubble);
                graphics.DrawLine(gleam, left + 16f, 14.5f, left + bubbleWidth - 16f, 14.5f);
                graphics.DrawPath(border, bubble);

                float badgeY = 24f + extraH * .5f;
                graphics.FillEllipse(badgeHalo, left + 8.5f, badgeY - .5f, 32f, 32f);
                graphics.DrawEllipse(badgeRim, left + 8.5f, badgeY - .5f, 32f, 32f);
                DrawSpeechBadge(graphics, left + 9f, badgeY, alphaFactor);

                graphics.FillEllipse(dotBrush, left + 47f, 25.5f, 5f, 5f);
                graphics.DrawString("穗光", nameFont, nameInk, left + 55f, 21f);
                RectangleF textArea = new RectangleF(left + 47f, 38f, textBoxWidth, 26f + extraH);
                graphics.DrawString(speech, speechFont, ink, textArea, StringFormat.GenericTypographic);
            }
            graphics.Restore(placement);
        }

        private void DrawSpeechBadge(Graphics graphics, float x, float y, float opacity)
        {
            const float size = 31f;
            float side = Math.Min(speechBadge.Width, speechBadge.Height);
            RectangleF source = new RectangleF((speechBadge.Width - side) * .5f, (speechBadge.Height - side) * .5f, side, side);
            PointF[] corners = { new PointF(x, y), new PointF(x + size, y), new PointF(x, y + size) };
            using (ImageAttributes style = new ImageAttributes())
            {
                // The supplied image has a flat gray background outside the gear.
                Color backdrop = Color.FromArgb(245, 245, 245);
                style.SetColorKey(backdrop, backdrop);
                if (opacity < 1f) style.SetColorMatrix(new ColorMatrix { Matrix33 = opacity });
                graphics.DrawImage(speechBadge, corners, source, GraphicsUnit.Pixel, style);
            }
        }

        private static GraphicsPath SpeechOutline(float left, float width, float tailX, float extraH)
        {
            float right = left + width;
            float bottom = 70 + extraH;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(left, 13, 30, 30, 180, 90);
            path.AddArc(right - 30, 13, 30, 30, 270, 90);
            path.AddArc(right - 30, bottom - 30, 30, 30, 0, 90);
            path.AddLine(right - 15, bottom, tailX + 12, bottom);
            path.AddBezier(tailX + 12, bottom, tailX + 7, bottom + 3, tailX + 4, bottom + 7, tailX, bottom + 10);
            path.AddBezier(tailX, bottom + 10, tailX - 3, bottom + 7, tailX - 6, bottom + 3, tailX - 10, bottom);
            path.AddLine(tailX - 10, bottom, left + 15, bottom);
            path.AddArc(left, bottom - 30, 30, 30, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void Dispose()
        {
            illustration.Dispose();
            furniture.Dispose();
            speechBadge.Dispose();
            nameFont.Dispose();
            speechFont.Dispose();
            statusFont.Dispose();
        }
    }
}
