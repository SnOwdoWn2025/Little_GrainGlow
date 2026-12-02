using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SuiGuang
{
    internal sealed class NightArt : IDisposable
    {
        private const int Width = SpriteDeformer.Width;
        private const int Height = SpriteDeformer.Height;
        private const int Floor = SpriteDeformer.Floor;
        private const float Scale = SpriteDeformer.Scale;
        private const int Step = 5;
        private const int Cols = (Width + Step - 1) / Step + 1;
        private const int Rows = (Height + Step - 1) / Step + 1;

        private static readonly Rectangle PillowBounds = Rectangle.FromLTRB(18, 318, 124, 384);
        private static readonly Rectangle FoldQuiltBounds = Rectangle.FromLTRB(204, 300, 333, 384);
        private static readonly Rectangle FullQuiltBounds = Rectangle.FromLTRB(104, 266, 334, 384);
        private static readonly Rectangle SitHandBounds = Rectangle.FromLTRB(204, 298, 230, 323);
        private static readonly Rectangle SleepHandBounds = Rectangle.FromLTRB(114, 310, 140, 333);

        // Paired landmarks across Stage 1: Standing (idle) <-> Sitting (night-sit body without bedding).
        private static readonly PointF[] IdleStage1 = MakePoints(
            164, 64,   164, 38,   116, 134,  216, 110,  // crown, top, leaf, lightning
            154, 153,  200, 140,  184, 167,  176, 186,  // left eye, right eye, mouth, chin
            186, 204,  170, 254,  214, 262,             // collar, waist bow, rosette
            146, 206,  126, 232,  122, 250,             // left shoulder, elbow, wrist
            206, 206,  222, 230,  218, 246,             // right shoulder, elbow, wrist
            120, 280,  218, 280,                        // skirt left, skirt right
            153, 321,  187, 321,                        // knees
            158, 366,  187, 366,                        // shoes
            76, 276,   246, 260,  94, 326,   236, 312   // outer long hair curls
        );

        private static readonly PointF[] SitStage1 = MakePoints(
            132, 174,  136, 148,  88, 248,   170, 224,  // crown, top, leaf, lightning
            126, 268,  164, 252,  152, 278,  148, 290,  // left eye, right eye, mouth, chin
            160, 296,  156, 326,  190, 322,             // collar, waist bow, rosette
            128, 302,  112, 326,  95, 340,              // left shoulder, elbow, wrist (on pillow)
            186, 292,  204, 306,  216, 314,             // right shoulder, elbow, wrist (on quilt)
            118, 344,  196, 346,                        // skirt left, skirt right
            130, 362,  156, 364,                        // tucked knees
            186, 366,  206, 366,                        // tucked shoes
            42, 316,   234, 296,  26, 356,   220, 304   // outer long hair curls
        );

        // Paired landmarks across Stage 2: Sitting (with pillow, without folded quilt) <-> Sleeping (with pillow, without full quilt).
        private static readonly PointF[] SitStage2 = MakePoints(
            132, 174,  136, 148,  88, 248,   170, 224,  // crown, top, leaf, lightning
            126, 268,  164, 252,  152, 278,  148, 290,  // left eye, right eye, mouth, chin
            160, 296,  156, 326,  190, 322,             // collar, waist, rosette
            128, 302,  95, 340,   186, 292,             // left shoulder, left hand, right shoulder
            64, 348,   34, 362,   100, 360,             // pillow center, left bow, right rim
            42, 316,   234, 296,  26, 356,   196, 346,  // hair curls & right torso edge
            130, 362,  186, 366                         // knees & tucked shoe
        );

        private static readonly PointF[] SleepStage2 = MakePoints(
            104, 212,  108, 184,  66, 286,   147, 254,  // crown, top, leaf, lightning
            102, 308,  141, 288,  128, 314,  125, 324,  // closed left eye, right eye, mouth, chin
            150, 318,  168, 338,  182, 332,             // collar, tucked waist/body
            116, 326,  92, 344,   174, 310,             // left shoulder, tucked pillow area, right shoulder
            72, 340,   52, 354,   106, 348,             // pillow center, left bow, right rim
            36, 334,   202, 274,  34, 366,   192, 336,  // hair curls & upper back under quilt
            136, 360,  188, 362                         // tucked legs behind quilt
        );

        private readonly Bitmap standing, sleeping;
        private readonly Bitmap pillow, sitHand, sleepHand;
        private readonly int[] standingPixels = new int[Width * Height];
        private readonly int[] standingDrowsyPixels = new int[Width * Height];
        private readonly int[] sitBodyPixels = new int[Width * Height];
        private readonly int[] sitWithPillowPixels = new int[Width * Height];
        private readonly int[] sleepBackPixels = new int[Width * Height];
        private readonly int[] foldQuiltPixels = new int[Width * Height];
        private readonly int[] fullQuiltPixels = new int[Width * Height];
        private readonly int[] morphPixels = new int[Width * Height];
        private readonly int[] clothPixels = new int[Width * Height];
        private readonly float[] shiftX = new float[Cols * Rows];
        private readonly float[] shiftY = new float[Cols * Rows];
        private readonly Bitmap morphCanvas = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        private readonly Bitmap clothCanvas = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        private readonly FaceRig idleFace;

        internal NightArt(Bitmap standing, Bitmap closedEyes, Bitmap seated, Bitmap sleeping)
        {
            this.standing = standing;
            try
            {
                SpriteDeformer.Transfer(standing, standingPixels, false);
                idleFace = FaceRig.ForSprite("idle", standingPixels, false);

                int[] seatedRaw = new int[Width * Height];
                int[] sleepRaw = new int[Width * Height];
                SpriteDeformer.Transfer(seated, seatedRaw, false);
                SpriteDeformer.Transfer(sleeping, sleepRaw, false);
                this.sleeping = MakeBitmap(sleepRaw);

                using (GraphicsPath pillowShape = Outline(20, 364, 21, 344, 30, 328, 48, 321,
                    70, 319, 86, 323, 102, 329, 113, 339, 121, 354, 122, 372, 114, 381, 78, 383, 44, 382, 23, 372))
                using (GraphicsPath sitQuiltShape = Outline(205, 322, 212, 319, 227, 315, 229, 307,
                    250, 302, 276, 309, 302, 326, 328, 352, 332, 366, 318, 376, 250, 382, 228, 380,
                    219, 372, 215, 354, 207, 338))
                using (GraphicsPath fullQuiltShape = Outline(106, 366, 108, 348, 115, 327, 134, 324,
                    155, 326, 172, 316, 184, 295, 201, 274, 226, 268, 256, 274, 286, 294, 314, 320,
                    332, 352, 332, 368, 314, 378, 230, 383, 138, 381, 111, 373))
                using (GraphicsPath sitHandShape = Outline(206, 302, 220, 301, 227, 309, 227, 317,
                    221, 321, 212, 320, 206, 314))
                using (GraphicsPath sleepHandShape = Outline(116, 314, 128, 312, 136, 318, 137, 327,
                    128, 331, 118, 327, 115, 320))
                {
                    // 1. Clean blue pillow layer (in-painted under her palm where palm overlaps).
                    int[] pillowPx = new int[Width * Height];
                    ExtractBlueLayer(seatedRaw, pillowPx, pillowShape, PillowBounds, false);
                    pillow = MakeBitmap(pillowPx);
                    using (Graphics g = Graphics.FromImage(pillow))
                    using (GraphicsPath palm = Outline(84, 333, 103, 333, 113, 339, 113, 349, 100, 349, 82, 342))
                    {
                        g.SetClip(palm);
                        g.DrawImage(seated, new Rectangle(82, 331, 32, 19), 54, 332, 32, 19, GraphicsUnit.Pixel);
                    }

                    // 2. Folded quilt from night-sit (only cool/blue fabric, never her hand, shoe, or golden hair).
                    ExtractBlueLayer(seatedRaw, foldQuiltPixels, sitQuiltShape, FoldQuiltBounds, false);

                    // 3. Full quilt from night-sleep (only cool/blue fabric, never her chin hand or golden hair).
                    ExtractBlueLayer(sleepRaw, fullQuiltPixels, fullQuiltShape, FullQuiltBounds, false);

                    // 4. Sitting character WITHOUT folded quilt (with pillow for Stage 2, and without pillow for Stage 1).
                    Array.Copy(seatedRaw, sitWithPillowPixels, seatedRaw.Length);
                    SubtractLayer(sitWithPillowPixels, foldQuiltPixels);

                    Array.Copy(sitWithPillowPixels, sitBodyPixels, sitWithPillowPixels.Length);
                    SubtractLayer(sitBodyPixels, pillowPx);

                    // 5. Sleeping background (pillow + curled sleeping head/hair/collar WITHOUT full quilt).
                    // Backfill the under-quilt body area with the softly curled sitting body so there is never a gap
                    // while the quilt is partially pulled over or pushed back!
                    int[] sleepTop = new int[Width * Height];
                    Array.Copy(sleepRaw, sleepTop, sleepRaw.Length);
                    SubtractLayer(sleepTop, fullQuiltPixels);
                    WarpPixels(sitWithPillowPixels, sleepBackPixels, SitStage2, SleepStage2, 1f);
                    for (int y = 0; y < Height; y++)
                    {
                        int row = y * Width;
                        for (int x = 0; x < Width; x++)
                        {
                            int idx = row + x;
                            // Clip any backfilled body pixels strictly inside the quilt/body silhouette so nothing pokes above the blanket.
                            bool inQuiltArea = fullQuiltShape.IsVisible(x + .5f, y + .5f);
                            int under = inQuiltArea ? sleepBackPixels[idx] : 0;
                            sleepBackPixels[idx] = CompositeOver(sleepTop[idx], under);
                        }
                    }

                    // 6. Isolated warm-toned hands gripping the quilt edge.
                    int[] sitHandPx = new int[Width * Height];
                    int[] sleepHandPx = new int[Width * Height];
                    ExtractWarmHand(seatedRaw, sitHandPx, sitHandShape, SitHandBounds);
                    ExtractWarmHand(sleepRaw, sleepHandPx, sleepHandShape, SleepHandBounds);
                    sitHand = MakeBitmap(sitHandPx);
                    sleepHand = MakeBitmap(sleepHandPx);
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Draw(Graphics graphics, PetFrame frame, ChibiMotion motion, NightPose pose, float anchorX)
        {
            GraphicsState state = graphics.Save();
            try
            {
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.TranslateTransform(anchorX, PetArt.AnchorY);
                graphics.ScaleTransform(Scale, Scale);
                graphics.TranslateTransform(-SpriteDeformer.Center, -Floor);

                if (pose.WidthWeight < .0005f)
                {
                    GraphicsState standingState = graphics.Save();
                    graphics.TranslateTransform(SpriteDeformer.Center, Floor);
                    graphics.RotateTransform(motion.Tilt);
                    graphics.ScaleTransform(motion.StretchX, motion.StretchY);
                    graphics.TranslateTransform(-SpriteDeformer.Center, -Floor);
                    graphics.DrawImage(standing, new Rectangle(0, 0, Width, Height));
                    graphics.Restore(standingState);
                    return;
                }

                bool fullyAsleep = pose.Seat >= .999f && pose.Recline >= .999f && pose.Cover >= .999f &&
                    pose.Pillow >= .999f && pose.Fold >= .999f && pose.HeadLift <= .05f;
                float sleepBreath = pose.Cover > .5f ? (float)Math.Sin(frame.SleepTime * 1.72) : 0f;

                if (fullyAsleep)
                {
                    DrawRestingSleep(graphics, sleepBreath);
                    return;
                }

                // Stage 1: Standing <-> Sitting beside pillow & folded quilt.
                if (pose.Recline <= .001f && pose.Cover <= .001f)
                {
                    DrawStage1(graphics, motion, pose);
                    return;
                }

                // Stage 2: Sitting <-> Curled asleep under unfurling quilt.
                DrawStage2(graphics, pose, sleepBreath);
            }
            finally { graphics.Restore(state); }
        }

        private void DrawRestingSleep(Graphics graphics, float breath)
        {
            // Render the original hand-painted sleeping artwork with subtle, cozy breathing motion.
            GraphicsState breathState = graphics.Save();
            try
            {
                // Gentle head/pillow settling breath.
                graphics.TranslateTransform(120f, 340f - .95f * breath);
                graphics.RotateTransform(.32f * breath);
                graphics.TranslateTransform(-120f, -340f);
                graphics.DrawImage(sleeping, new Rectangle(0, 0, Width, Height));
            }
            finally { graphics.Restore(breathState); }

            // Soft rhythmic breathing rise across the top of the quilt.
            if (Math.Abs(breath) > .01f)
            {
                float stretch = 1f + .018f * breath;
                GraphicsState quiltState = graphics.Save();
                try
                {
                    graphics.TranslateTransform(220f, 381f);
                    graphics.ScaleTransform(1f, stretch);
                    graphics.TranslateTransform(-220f, -381f);
                    // Only overlay a tiny translucent breath highlight on the quilt dome.
                    RenderUnfurledQuilt(1f, 0f, breath);
                    graphics.DrawImage(clothCanvas, FullQuiltBounds, FullQuiltBounds, GraphicsUnit.Pixel);
                    graphics.DrawImage(sleepHand, SleepHandBounds, SleepHandBounds, GraphicsUnit.Pixel);
                }
                finally { graphics.Restore(quiltState); }
            }
        }

        private void DrawStage1(Graphics graphics, ChibiMotion motion, NightPose pose)
        {
            float seat = pose.Seat;
            // 1. Pillow slides in softly from left, behind her kneeling body and left palm.
            if (pose.Pillow > .001f)
            {
                float pAlpha = NightPose.Phase(pose.Pillow, .04f, .52f);
                float slideX = -22f * (1f - pose.Pillow);
                float slideY = 4f * (1f - pose.Pillow);
                DrawFaded(graphics, pillow, PillowBounds,
                    new RectangleF(PillowBounds.X + slideX, PillowBounds.Y + slideY, PillowBounds.Width, PillowBounds.Height),
                    pAlpha);
            }

            // 2. Character smoothly landmark-warps from standing idle (with gentle drowsy eyelids) to sitting body.
            int[] startPx = PrepareStandingDrowsy(pose.Closed);
            Bitmap bodyFrame = MorphSprites(startPx, sitBodyPixels, IdleStage1, SitStage1, seat, .42f, .58f);
            float crouchDip = 5.5f * (float)Math.Sin(seat * Math.PI);
            float bodyTilt = motion.Tilt * (1f - seat);
            GraphicsState bodyState = graphics.Save();
            try
            {
                graphics.TranslateTransform(SpriteDeformer.Center, Floor + crouchDip * .35f);
                graphics.RotateTransform(bodyTilt);
                graphics.ScaleTransform(1f + .020f * (float)Math.Sin(seat * Math.PI), 1f - .026f * (float)Math.Sin(seat * Math.PI));
                graphics.TranslateTransform(-SpriteDeformer.Center, -Floor);
                graphics.DrawImage(bodyFrame, new Rectangle(0, 0, Width, Height));
            }
            finally { graphics.Restore(bodyState); }

            // 3. Folded quilt slides gently onto the right floor, with her right fingers resting cleanly on top.
            if (pose.Fold > .001f)
            {
                float qAlpha = NightPose.Phase(pose.Fold, .08f, .55f);
                float slideX = 28f * (1f - pose.Fold);
                RenderUnfurledQuilt(0f, slideX, 0f);
                DrawFaded(graphics, clothCanvas, FoldQuiltBounds,
                    new RectangleF(FoldQuiltBounds.X, FoldQuiltBounds.Y, FoldQuiltBounds.Width, FoldQuiltBounds.Height),
                    qAlpha);

                // Keep her right fingertips cleanly above the folded quilt corner once seated.
                float handAlpha = NightPose.Phase(seat, .62f, .94f) * qAlpha;
                if (handAlpha > .01f)
                    DrawFaded(graphics, sitHand, SitHandBounds, SitHandBounds, handAlpha);
            }
        }

        private void DrawStage2(Graphics graphics, NightPose pose, float breath)
        {
            float recline = pose.Recline;
            float cover = pose.Cover;

            // 1. Back layer: Character + pillow smoothly morphing from sitting to curled sleeping on the pillow.
            // Everything lower than her chin/collar is naturally tucked behind Layer 2 (the quilt) so zero clipping occurs.
            Bitmap backFrame = MorphSprites(sitWithPillowPixels, sleepBackPixels, SitStage2, SleepStage2, recline, .42f, .58f);
            GraphicsState backState = graphics.Save();
            try
            {
                if (pose.HeadLift > .05f)
                {
                    graphics.TranslateTransform(132f, 320f - pose.HeadLift * .65f);
                    graphics.RotateTransform(pose.HeadLift * .45f);
                    graphics.TranslateTransform(-132f, -320f);
                }
                graphics.DrawImage(backFrame, new Rectangle(0, 0, Width, Height));
            }
            finally { graphics.Restore(backState); }

            // 2. Front layer: Sky-blue quilt smoothly unfurling leftward over her tucked knees & body.
            // Because the quilt sits cleanly in front of Layer 1, legs & shoes tuck smoothly underneath with ZERO poke-through!
            if (pose.Fold > .001f)
            {
                float qAlpha = NightPose.Phase(pose.Fold, .08f, .55f);
                RenderUnfurledQuilt(cover, 0f, breath);
                DrawFaded(graphics, clothCanvas, FullQuiltBounds, FullQuiltBounds, qAlpha);

                // 3. Topmost layer: Tiny hand gripping the leading edge of the quilt as she pulls/pushes it.
                DrawQuiltEdgeHand(graphics, cover, qAlpha);
            }
        }

        private void DrawQuiltEdgeHand(Graphics graphics, float cover, float alpha)
        {
            // Leading edge of quilt travels cleanly from sit-hand (216, 312) to sleep-hand (126, 321) with a soft pull arc.
            float u = ChibiMotion.Ease(cover);
            float arcLift = 9.5f * (float)Math.Sin(u * Math.PI);
            float x = 216f + (126f - 216f) * u;
            float y = 312f + (321f - 312f) * u - arcLift;
            float sitWeight = 1f - ChibiMotion.Ease((u - .25f) / .50f);
            float sleepWeight = 1f - sitWeight;

            if (sitWeight > .01f)
            {
                GraphicsState st = graphics.Save();
                try
                {
                    graphics.TranslateTransform(x, y);
                    graphics.RotateTransform(-12f * u);
                    graphics.TranslateTransform(-216f, -312f);
                    DrawFaded(graphics, sitHand, SitHandBounds, SitHandBounds, alpha * sitWeight);
                }
                finally { graphics.Restore(st); }
            }
            if (sleepWeight > .01f)
            {
                GraphicsState st = graphics.Save();
                try
                {
                    graphics.TranslateTransform(x, y);
                    graphics.RotateTransform(10f * (1f - u));
                    graphics.TranslateTransform(-126f, -321f);
                    DrawFaded(graphics, sleepHand, SleepHandBounds, SleepHandBounds, alpha * sleepWeight);
                }
                finally { graphics.Restore(st); }
            }
        }

        private void RenderUnfurledQuilt(float cover, float slideX, float breath)
        {
            Array.Clear(clothPixels, 0, clothPixels.Length);
            float u = ChibiMotion.Ease(cover);
            float rightEdge = 331f + slideX;
            float foldedLeft = 205f + slideX;
            float fullLeft = 107f + slideX;
            float currentLeft = foldedLeft + (fullLeft - foldedLeft) * u;
            float currentWidth = Math.Max(20f, rightEdge - currentLeft);
            float floorY = 381f;
            float loft = 9.5f * (float)Math.Sin(u * Math.PI);
            float breathePx = 1.65f * breath * NightPose.Phase(cover, .85f, 1f);

            // Switch cleanly from folded quilt texture to unfurling full quilt texture in a tight band so quilting lines never double.
            int texBlend = (int)Math.Round(256 * ChibiMotion.Ease((u - .04f) / .14f));
            int minX = Math.Max(0, (int)Math.Floor(currentLeft) - 2);
            int maxX = Math.Min(Width - 1, (int)Math.Ceiling(rightEdge) + 2);
            int minY = Math.Max(0, FullQuiltBounds.Top - 10);
            int maxY = Math.Min(Height - 1, FullQuiltBounds.Bottom);

            for (int x = minX; x <= maxX; x++)
            {
                float col = (x - currentLeft) / currentWidth;
                if (col < -.02f || col > 1.02f) continue;
                float clampedCol = Math.Max(0f, Math.Min(1f, col));

                // Map column back into both source quilts with gentle fabric bunching near the leading edge.
                float foldSrcX = 205f + (331f - 205f) * clampedCol;
                float fullFabric = clampedCol * (1f - .22f * (1f - u) * (1f - clampedCol));
                float fullSrcX = 107f + (331f - 107f) * fullFabric;

                // Soft dome lift near the pulled edge while keeping the bottom hem grounded at floorY.
                float heightScale = 1f + (loft * (1f - clampedCol * .72f) + breathePx * (1f - Math.Abs(clampedCol - .45f))) / 112f;
                // Match the folded quilt dome height cleanly at u=0 so the transition is invisible.
                float foldYScale = heightScale;
                float fullYScale = 1f - (1f - u) * (.24f + .05f * clampedCol) + (loft * (1f - clampedCol * .75f) + breathePx) / 114f;

                for (int y = minY; y <= maxY; y++)
                {
                    int pxA = 0, pxB = 0;
                    if (texBlend < 256)
                    {
                        float syA = floorY - (floorY - y) / foldYScale;
                        pxA = SpriteDeformer.Sample(foldQuiltPixels, foldSrcX, syA);
                    }
                    if (texBlend > 0)
                    {
                        float syB = floorY - (floorY - y) / fullYScale;
                        pxB = SpriteDeformer.Sample(fullQuiltPixels, fullSrcX, syB);
                    }
                    int combined = texBlend == 0 ? pxA : texBlend == 256 ? pxB : SpriteDeformer.Mix(pxA, pxB, texBlend);
                    if (combined != 0) clothPixels[y * Width + x] = combined;
                }
            }
            SpriteDeformer.Transfer(clothCanvas, clothPixels, true);
        }

        private void WarpPixels(int[] source, int[] dest, PointF[] fromJoints, PointF[] toJoints, float fraction)
        {
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Cols; column++)
                {
                    float total = .000000004f, xMove = 0, yMove = 0;
                    for (int i = 0; i < fromJoints.Length; i++)
                    {
                        PointF a = fromJoints[i], b = toJoints[i];
                        float dx = b.X - a.X, dy = b.Y - a.Y;
                        float x = column * Step - a.X - dx * fraction;
                        float y = row * Step - a.Y - dy * fraction;
                        float squared = 26f + x * x + y * y;
                        float influence = 1f / (squared * squared);
                        xMove += influence * dx;
                        yMove += influence * dy;
                        total += influence;
                    }
                    int at = row * Cols + column;
                    shiftX[at] = xMove / total;
                    shiftY[at] = yMove / total;
                }

            for (int y = 0; y < Height; y++)
            {
                int strip = y / Step * Cols;
                float sy = (y % Step) / (float)Step;
                int rowOff = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int at = strip + x / Step;
                    float sx = (x % Step) / (float)Step;
                    float dx = Across(shiftX, at, sx, sy), dy = Across(shiftY, at, sx, sy);
                    dest[rowOff + x] = SpriteDeformer.Sample(source, x - fraction * dx, y - fraction * dy);
                }
            }
        }

        private static int CompositeOver(int src, int dst)
        {
            uint sa = (uint)src >> 24;
            if (sa == 0) return dst;
            if (sa == 255 || dst == 0) return src;
            uint inv = 255 - sa;
            uint s = (uint)src, d = (uint)dst;
            uint b = Math.Min(255u, (s & 0xff) + (((d & 0xff) * inv + 127) / 255));
            uint g = Math.Min(255u, ((s >> 8) & 0xff) + ((((d >> 8) & 0xff) * inv + 127) / 255));
            uint r = Math.Min(255u, ((s >> 16) & 0xff) + ((((d >> 16) & 0xff) * inv + 127) / 255));
            uint a = Math.Min(255u, sa + (((d >> 24) * inv + 127) / 255));
            return (int)((a << 24) | (r << 16) | (g << 8) | b);
        }

        private int[] PrepareStandingDrowsy(float closed)
        {
            if (closed <= .005f || idleFace == null) return standingPixels;
            Array.Copy(standingPixels, standingDrowsyPixels, standingPixels.Length);
            float droop = Math.Min(.68f, closed * 1.15f);
            for (int y = 116; y < 182; y++)
            {
                int row = y * Width;
                for (int x = 122; x < 222; x++)
                    standingDrowsyPixels[row + x] = idleFace.ShadeBlink(standingPixels[row + x], x, y, droop);
            }
            return standingDrowsyPixels;
        }

        private Bitmap MorphSprites(int[] fromPixels, int[] toPixels, PointF[] fromJoints, PointF[] toJoints,
            float fraction, float fadeStart, float fadeEnd)
        {
            if (fraction <= .001f)
            {
                SpriteDeformer.Transfer(morphCanvas, fromPixels, true);
                return morphCanvas;
            }
            if (fraction >= .999f)
            {
                SpriteDeformer.Transfer(morphCanvas, toPixels, true);
                return morphCanvas;
            }

            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Cols; column++)
                {
                    float total = .000000004f, xMove = 0, yMove = 0;
                    for (int i = 0; i < fromJoints.Length; i++)
                    {
                        PointF a = fromJoints[i], b = toJoints[i];
                        float dx = b.X - a.X, dy = b.Y - a.Y;
                        float x = column * Step - a.X - dx * fraction;
                        float y = row * Step - a.Y - dy * fraction;
                        float squared = 26f + x * x + y * y;
                        float influence = 1f / (squared * squared);
                        xMove += influence * dx;
                        yMove += influence * dy;
                        total += influence;
                    }
                    int at = row * Cols + column;
                    shiftX[at] = xMove / total;
                    shiftY[at] = yMove / total;
                }

            int edgeBlend = (int)Math.Round(256 * ChibiMotion.Ease((fraction - fadeStart) / (fadeEnd - fadeStart)));
            int interiorBlend = (int)Math.Round(256 * ChibiMotion.Ease((fraction - .18f) / .64f));
            for (int y = 0; y < Height; y++)
            {
                int strip = y / Step * Cols;
                float sy = (y % Step) / (float)Step;
                int rowOff = y * Width;
                for (int x = 0; x < Width; x++)
                {
                    int at = strip + x / Step;
                    float sx = (x % Step) / (float)Step;
                    float dx = Across(shiftX, at, sx, sy), dy = Across(shiftY, at, sx, sy);
                    int a = SpriteDeformer.Sample(fromPixels, x - fraction * dx, y - fraction * dy);
                    int b = SpriteDeformer.Sample(toPixels, x + (1f - fraction) * dx, y + (1f - fraction) * dy);
                    uint alphaA = (uint)a >> 24, alphaB = (uint)b >> 24;
                    if (alphaA == 0 && alphaB == 0) { morphPixels[rowOff + x] = 0; continue; }
                    morphPixels[rowOff + x] = alphaA > 235 && alphaB > 235 && SimilarColor(a, b)
                        ? SpriteDeformer.Mix(a, b, interiorBlend)
                        : SpriteDeformer.Mix(a, b, edgeBlend);
                }
            }
            SpriteDeformer.Transfer(morphCanvas, morphPixels, true);
            return morphCanvas;
        }

        private static float Across(float[] values, int at, float x, float y)
        {
            float near = values[at] + (values[at + 1] - values[at]) * x;
            float far = values[at + Cols] + (values[at + Cols + 1] - values[at + Cols]) * x;
            return near + (far - near) * y;
        }

        private static bool SimilarColor(int first, int second)
        {
            return Math.Abs((first & 255) - (second & 255)) < 48 &&
                Math.Abs(((first >> 8) & 255) - ((second >> 8) & 255)) < 48 &&
                Math.Abs(((first >> 16) & 255) - ((second >> 16) & 255)) < 48;
        }

        private static void ExtractBlueLayer(int[] source, int[] target, GraphicsPath shape, Rectangle bounds, bool keepAll)
        {
            int minX = Math.Max(0, bounds.Left), maxX = Math.Min(Width, bounds.Right);
            int minY = Math.Max(0, bounds.Top), maxY = Math.Min(Height, bounds.Bottom);
            for (int y = minY; y < maxY; y++)
            {
                int row = y * Width;
                for (int x = minX; x < maxX; x++)
                {
                    if (!shape.IsVisible(x + .5f, y + .5f)) continue;
                    int px = source[row + x];
                    uint a = (uint)px >> 24;
                    if (a == 0) continue;
                    if (!keepAll)
                    {
                        // Un-premultiply roughly to distinguish cool blue fabric from warm skin/hair/gold shoe.
                        int r = (px >> 16) & 255, g = (px >> 8) & 255, b = px & 255;
                        int nr = a > 16 ? Math.Min(255, r * 255 / (int)a) : r;
                        int nb = a > 16 ? Math.Min(255, b * 255 / (int)a) : b;
                        if (nr > nb + 16) continue;
                    }
                    target[row + x] = px;
                }
            }
        }

        private static void ExtractWarmHand(int[] source, int[] target, GraphicsPath shape, Rectangle bounds)
        {
            int minX = Math.Max(0, bounds.Left), maxX = Math.Min(Width, bounds.Right);
            int minY = Math.Max(0, bounds.Top), maxY = Math.Min(Height, bounds.Bottom);
            for (int y = minY; y < maxY; y++)
            {
                int row = y * Width;
                for (int x = minX; x < maxX; x++)
                {
                    if (!shape.IsVisible(x + .5f, y + .5f)) continue;
                    int px = source[row + x];
                    uint a = (uint)px >> 24;
                    if (a == 0) continue;
                    int r = (px >> 16) & 255, b = px & 255;
                    int nr = a > 16 ? Math.Min(255, r * 255 / (int)a) : r;
                    int nb = a > 16 ? Math.Min(255, b * 255 / (int)a) : b;
                    if (nb > nr + 10) continue;
                    target[row + x] = px;
                }
            }
        }

        private static void SubtractLayer(int[] target, int[] mask)
        {
            for (int i = 0; i < target.Length; i++)
                if (((uint)mask[i] >> 24) > 20) target[i] = 0;
        }

        private static Bitmap MakeBitmap(int[] pixels)
        {
            Bitmap bmp = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            SpriteDeformer.Transfer(bmp, pixels, true);
            return bmp;
        }

        private static PointF[] MakePoints(params int[] coords)
        {
            PointF[] pts = new PointF[coords.Length / 2];
            for (int i = 0; i < pts.Length; i++)
                pts[i] = new PointF(coords[i * 2], coords[i * 2 + 1]);
            return pts;
        }

        private static void DrawFaded(Graphics graphics, Bitmap image, Rectangle source, RectangleF dest, float alpha)
        {
            if (alpha <= .001f) return;
            if (alpha >= .999f) { graphics.DrawImage(image, dest, source, GraphicsUnit.Pixel); return; }
            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
                PointF[] points = { new PointF(dest.Left, dest.Top), new PointF(dest.Right, dest.Top),
                    new PointF(dest.Left, dest.Bottom) };
                graphics.DrawImage(image, points, source, GraphicsUnit.Pixel, attributes);
            }
        }

        private static GraphicsPath Outline(params int[] pairs)
        {
            Point[] points = new Point[pairs.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Point(pairs[i * 2], pairs[i * 2 + 1]);
            GraphicsPath shape = new GraphicsPath();
            shape.AddPolygon(points);
            return shape;
        }

        public void Dispose()
        {
            foreach (Bitmap layer in new[] { sleeping, pillow, sitHand, sleepHand, morphCanvas, clothCanvas })
                if (layer != null) layer.Dispose();
        }
    }
}
