using System;
using System.Drawing;

namespace SuiGuang
{
    internal sealed class FaceRig
    {
        private struct EyeSpec
        {
            internal float X, Y, HalfWidth, TopH, BotH, Slant, GazeX, GazeY;
            internal int WingSide; // -1 for left-pointing outer wing, +1 for right-pointing outer wing

            internal EyeSpec Mirrored()
            {
                return new EyeSpec {
                    X = SpriteDeformer.Width - 1 - X,
                    Y = Y,
                    HalfWidth = HalfWidth,
                    TopH = TopH,
                    BotH = BotH,
                    Slant = -Slant,
                    GazeX = GazeX,
                    GazeY = GazeY,
                    WingSide = -WingSide
                };
            }
        }

        private readonly int left, top, width, height;
        private readonly EyeSpec nearEye, farEye;
        private readonly bool hasSmile, hasEating;
        private readonly float[] eyesY, smileX, smileY;
        private readonly float[] gazeX, gazeY, cheeks;
        private readonly byte[] lidMask;
        private readonly int[] skinFill;

        private static readonly PointF[] SwingJaw = {
            new PointF(123, 148), new PointF(133, 156), new PointF(145, 173),
            new PointF(165, 176), new PointF(178, 174), new PointF(197, 166),
            new PointF(207, 155), new PointF(213, 140)
        };
        private static readonly PointF[] EatingJaw = {
            new PointF(126, 157), new PointF(136, 165), new PointF(146, 174),
            new PointF(156, 177), new PointF(173, 178), new PointF(184, 176),
            new PointF(196, 171), new PointF(207, 162), new PointF(214, 153)
        };

        private FaceRig(int[] pixels, EyeSpec near, EyeSpec far, PointF? mouth, float slant, bool eating, PointF[] jaw)
        {
            nearEye = near;
            farEye = far;
            hasSmile = mouth.HasValue && jaw != null;
            hasEating = eating;

            float minX = Math.Min(near.X - near.HalfWidth, far.X - far.HalfWidth) - 14f;
            float maxX = Math.Max(near.X + near.HalfWidth, far.X + far.HalfWidth) + 14f;
            float minY = Math.Min(near.Y - near.TopH, far.Y - far.TopH) - 16f;
            float maxY = Math.Max(near.Y + near.BotH, far.Y + far.BotH) + 16f;
            if (hasSmile)
            {
                minX = Math.Min(minX, 115f);
                maxX = Math.Max(maxX, 228f);
                minY = Math.Min(minY, 111f);
                maxY = Math.Max(maxY, 184f);
            }
            left = Math.Max(0, (int)Math.Floor(minX));
            top = Math.Max(0, (int)Math.Floor(minY));
            int right = Math.Min(SpriteDeformer.Width - 1, (int)Math.Ceiling(maxX));
            int bottom = Math.Min(SpriteDeformer.Height - 1, (int)Math.Ceiling(maxY));
            width = right - left + 1;
            height = bottom - top + 1;

            lidMask = new byte[width * height];
            skinFill = new int[width * height];
            BuildEyelidSkin(pixels);

            if (!hasSmile) return;

            eyesY = new float[width * height];
            smileX = new float[width * height];
            smileY = new float[width * height];
            if (eating)
            {
                gazeX = new float[width * height];
                gazeY = new float[width * height];
                cheeks = new float[width * height];
            }
            PointF mouthAt = mouth.Value;
            PointF nearPt = new PointF(near.X, near.Y);
            PointF farPt = new PointF(far.X, far.Y);
            float[] jawY = new float[width];
            for (int x = 0; x < width; x++) jawY[x] = BoundaryAt(jaw, left + x);
            for (int y = top; y < top + height; y++)
            {
                for (int x = left; x < left + width; x++)
                {
                    int pixel = (y - top) * width + x - left;
                    // Use the face interior so cheek and lip motion leave the chin ink and hairline in place.
                    float skin = ChibiMotion.Ease((jawY[x - left] - y - 3f) / 5f);
                    eyesY[pixel] = skin * (Squint(x, y, nearPt, slant, 12f)
                        + .81f * Squint(x, y, farPt, slant, 9.5f));

                    float dx = x - mouthAt.X;
                    float dy = y - mouthAt.Y - .70f * slant * dx;
                    float lips = Window(dx, 11f, 7f) * Window(dy, 5.3f, 7f);
                    float corners = ChibiMotion.Ease((Math.Abs(dx) - 2f) / 8f);
                    float lift = (dx < 0 ? 3.15f : 2.25f) * corners;
                    smileX[pixel] = -.16f * dx * lips * skin;
                    smileY[pixel] = skin * ((lift + (eating ? .24f : -.12f) * dy) * lips
                        + Cheek(x - nearPt.X + 2f, y - nearPt.Y - 12.3f)
                        + .74f * Cheek(x - farPt.X - 2f, y - farPt.Y - 11.5f));
                    if (!eating) continue;

                    PointF nearGaze = LowerEye(x, y, nearPt, slant, 16f, 1.4f);
                    PointF farGaze = LowerEye(x, y, farPt, slant, 12.5f, -1.15f);
                    gazeX[pixel] = skin * (nearGaze.X + farGaze.X);
                    gazeY[pixel] = skin * (nearGaze.Y + farGaze.Y);
                    cheeks[pixel] = skin * (Cheek(x - nearPt.X + 5f, y - nearPt.Y - 12.5f)
                        - Cheek(x - farPt.X - 3f, y - farPt.Y - 12f));
                }
            }
        }

        private void BuildEyelidSkin(int[] pixels)
        {
            // Sample clean cheek/nose-bridge skin color from this exact sprite so the eyelid matches its watercolor palette.
            float sumR = 0, sumG = 0, sumB = 0, total = 0;
            for (int y = top; y < top + height; y++)
            {
                int row = y * SpriteDeformer.Width;
                for (int x = left; x < left + width; x++)
                {
                    if (InEyeSocket(x, y, nearEye, 1.05f) > .01f || InEyeSocket(x, y, farEye, 1.05f) > .01f) continue;
                    int px = pixels[row + x];
                    int a = (int)((uint)px >> 24);
                    if (a < 245) continue;
                    int r = (px >> 16) & 255, g = (px >> 8) & 255, b = px & 255;
                    if (IsSkin(r, g, b))
                    {
                        sumR += r; sumG += g; sumB += b; total += 1;
                    }
                }
            }
            float baseR = total > 8 ? sumR / total : 252f;
            float baseG = total > 8 ? sumG / total : 228f;
            float baseB = total > 8 ? sumB / total : 210f;

            // Diffuse surrounding painted skin smoothly across the eye sockets, preserving golden hair bangs in front.
            float[] red = new float[width * height];
            float[] green = new float[width * height];
            float[] blue = new float[width * height];
            bool[] fixedCell = new bool[width * height];

            for (int y = 0; y < height; y++)
            {
                int sy = top + y, row = sy * SpriteDeformer.Width;
                for (int x = 0; x < width; x++)
                {
                    int sx = left + x, idx = y * width + x;
                    int px = pixels[row + sx];
                    int a = (int)((uint)px >> 24);
                    int r = (px >> 16) & 255, g = (px >> 8) & 255, b = px & 255;

                    float socket = Math.Max(InEyeSocket(sx, sy, nearEye, 1.12f), InEyeSocket(sx, sy, farEye, 1.12f));
                    bool bangs = a > 120 && IsGoldenHair(r, g, b);
                    if (socket > .01f && !bangs && a > 40)
                    {
                        // Softly feather against bangs and socket rim so hair strands stay crisp in front of eyelids.
                        float hairFade = 1f - ChibiMotion.Ease((g - b - 24f) / 14f) * ChibiMotion.Ease((r - g - 12f) / 14f);
                        lidMask[idx] = (byte)Math.Round(255 * socket * hairFade);
                    }

                    if (lidMask[idx] < 16 && a >= 230 && IsSkin(r, g, b))
                    {
                        red[idx] = r; green[idx] = g; blue[idx] = b;
                        fixedCell[idx] = true;
                    }
                    else
                    {
                        red[idx] = baseR; green[idx] = baseG; blue[idx] = baseB;
                    }
                }
            }

            for (int pass = 0; pass < 42; pass++)
            {
                for (int y = 1; y < height - 1; y++)
                {
                    int row = y * width;
                    for (int x = 1; x < width - 1; x++)
                    {
                        int p = row + x;
                        if (fixedCell[p]) continue;
                        red[p] = .25f * (red[p - 1] + red[p + 1] + red[p - width] + red[p + width]);
                        green[p] = .25f * (green[p - 1] + green[p + 1] + green[p - width] + green[p + width]);
                        blue[p] = .25f * (blue[p - 1] + blue[p + 1] + blue[p - width] + blue[p + width]);
                    }
                }
            }

            for (int i = 0; i < skinFill.Length; i++)
            {
                int r = ClampByte(red[i]), g = ClampByte(green[i]), b = ClampByte(blue[i]);
                skinFill[i] = (255 << 24) | (r << 16) | (g << 8) | b;
            }
        }

        private static bool IsSkin(int r, int g, int b)
        {
            return r >= 234 && r - g >= 10 && r - g <= 58 && g - b >= 4 && g - b <= 30;
        }

        internal static bool IsGoldenHair(int r, int g, int b)
        {
            return r > 180 && r - g >= 15 && g - b >= 28;
        }

        private static float InEyeSocket(float x, float y, EyeSpec eye, float expand)
        {
            float dx = x - eye.X;
            float dy = y - eye.Y - eye.Slant * dx;
            float rx = (eye.HalfWidth + 4.8f) * expand;
            float ry = (dy < 0 ? eye.TopH + 5.6f : eye.BotH + 3.8f) * expand;
            float d2 = (dx / rx) * (dx / rx) + (dy / ry) * (dy / ry);
            return ChibiMotion.Ease((1.08f - d2) / .34f);
        }

        internal static FaceRig ForSprite(string asset, int[] pixels, bool mirrored = false)
        {
            switch (asset)
            {
                case "idle":
                case "shush":
                    return Make(pixels,
                        new EyeSpec { X = 154.5f, Y = 152.5f, HalfWidth = 15.8f, TopH = 12.6f, BotH = 10.6f, Slant = -.27f, GazeX = 3.1f, GazeY = 2.1f, WingSide = -1 },
                        new EyeSpec { X = 199.5f, Y = 140.0f, HalfWidth = 12.8f, TopH = 12.4f, BotH = 10.0f, Slant = -.22f, GazeX = 2.5f, GazeY = 2.0f, WingSide = 1 },
                        mirrored);
                case "stroll-body":
                    return Make(pixels,
                        new EyeSpec { X = 155.0f, Y = 148.5f, HalfWidth = 15.4f, TopH = 12.8f, BotH = 10.5f, Slant = -.23f, GazeX = 2.6f, GazeY = 1.8f, WingSide = -1 },
                        new EyeSpec { X = 198.0f, Y = 138.5f, HalfWidth = 12.6f, TopH = 12.4f, BotH = 10.2f, Slant = -.18f, GazeX = 2.2f, GazeY = 1.8f, WingSide = 1 },
                        mirrored);
                case "seat-read":
                    return Make(pixels,
                        new EyeSpec { X = 152.0f, Y = 194.5f, HalfWidth = 15.8f, TopH = 7.8f, BotH = 8.4f, Slant = -.08f, GazeX = 2.0f, GazeY = 1.2f, WingSide = -1 },
                        new EyeSpec { X = 196.0f, Y = 185.5f, HalfWidth = 11.8f, TopH = 8.2f, BotH = 8.8f, Slant = -.46f, GazeX = 1.7f, GazeY = 1.1f, WingSide = 1 },
                        mirrored);
                case "seat-shush":
                    return Make(pixels,
                        new EyeSpec { X = 151.0f, Y = 189.5f, HalfWidth = 14.5f, TopH = 10.2f, BotH = 9.8f, Slant = -.20f, GazeX = 2.2f, GazeY = 1.4f, WingSide = -1 },
                        new EyeSpec { X = 195.5f, Y = 181.5f, HalfWidth = 11.5f, TopH = 10.6f, BotH = 9.8f, Slant = -.10f, GazeX = 1.9f, GazeY = 1.3f, WingSide = 1 },
                        mirrored);
                case "seat-study":
                    return Make(pixels,
                        new EyeSpec { X = 184.5f, Y = 212.5f, HalfWidth = 17.0f, TopH = 8.4f, BotH = 8.6f, Slant = .38f, GazeX = 2.1f, GazeY = 1.2f, WingSide = -1 },
                        new EyeSpec { X = 226.5f, Y = 216.5f, HalfWidth = 13.5f, TopH = 8.2f, BotH = 8.2f, Slant = -.46f, GazeX = 1.7f, GazeY = 1.1f, WingSide = 1 },
                        mirrored);
                case "seat-angry":
                    return Make(pixels,
                        new EyeSpec { X = 175.0f, Y = 207.0f, HalfWidth = 17.0f, TopH = 9.0f, BotH = 9.2f, Slant = .44f, GazeX = 2.2f, GazeY = 1.4f, WingSide = -1 },
                        new EyeSpec { X = 219.0f, Y = 212.5f, HalfWidth = 13.5f, TopH = 9.0f, BotH = 8.6f, Slant = -.44f, GazeX = 1.9f, GazeY = 1.3f, WingSide = 1 },
                        mirrored);
                case "side-peek":
                    return Make(pixels,
                        new EyeSpec { X = 197.0f, Y = 159.0f, HalfWidth = 14.5f, TopH = 11.2f, BotH = 10.4f, Slant = -.12f, GazeX = 2.9f, GazeY = 2.0f, WingSide = -1 },
                        new EyeSpec { X = 234.5f, Y = 154.5f, HalfWidth = 11.2f, TopH = 11.0f, BotH = 10.0f, Slant = -.10f, GazeX = 2.3f, GazeY = 1.9f, WingSide = 1 },
                        mirrored);
                case "shy":
                    return Make(pixels,
                        new EyeSpec { X = 139.0f, Y = 164.0f, HalfWidth = 14.5f, TopH = 7.2f, BotH = 7.8f, Slant = -.25f, GazeX = 2.3f, GazeY = 1.5f, WingSide = -1 },
                        new EyeSpec { X = 190.0f, Y = 151.0f, HalfWidth = 13.5f, TopH = 7.2f, BotH = 7.8f, Slant = -.22f, GazeX = 2.1f, GazeY = 1.5f, WingSide = 1 },
                        mirrored);
                case "top-swing":
                    return new FaceRig(pixels,
                        new EyeSpec { X = 146.5f, Y = 142.5f, HalfWidth = 15.8f, TopH = 12.0f, BotH = 11.2f, Slant = -.23f, GazeX = 3.0f, GazeY = 2.0f, WingSide = -1 },
                        new EyeSpec { X = 197.4f, Y = 133.7f, HalfWidth = 13.2f, TopH = 11.6f, BotH = 10.8f, Slant = -.20f, GazeX = 2.5f, GazeY = 1.9f, WingSide = 1 },
                        new PointF(177.5f, 161f), -.23f, false, SwingJaw);
                case "hungry-idle":
                    return Make(pixels,
                        new EyeSpec { X = 168, Y = 163, HalfWidth = 14, TopH = 5, BotH = 8, Slant = -.42f, GazeX = 1.5f, GazeY = 1, WingSide = -1 },
                        new EyeSpec { X = 209, Y = 152, HalfWidth = 11, TopH = 4, BotH = 8, Slant = -.18f, GazeX = 1.4f, GazeY = 1, WingSide = 1 }, mirrored);
                case "hungry-rub":
                    return Make(pixels,
                        new EyeSpec { X = 154, Y = 147, HalfWidth = 14, TopH = 12, BotH = 10, Slant = -.20f, GazeX = 2, GazeY = 1, WingSide = -1 },
                        new EyeSpec { X = 197, Y = 136, HalfWidth = 11, TopH = 11, BotH = 9, Slant = -.18f, GazeX = 2, GazeY = 1, WingSide = 1 }, mirrored);
                case "hungry-hopeful":
                    return Make(pixels,
                        new EyeSpec { X = 166, Y = 141, HalfWidth = 14, TopH = 12, BotH = 10, Slant = -.16f, GazeX = 2, GazeY = 1, WingSide = -1 },
                        new EyeSpec { X = 208, Y = 132, HalfWidth = 11, TopH = 12, BotH = 9, Slant = -.16f, GazeX = 2, GazeY = 1, WingSide = 1 }, mirrored);
                case "hungry-droop":
                    return Make(pixels,
                        new EyeSpec { X = 164, Y = 158, HalfWidth = 14, TopH = 5, BotH = 8, Slant = -.38f, GazeX = 1.4f, GazeY = 1, WingSide = -1 },
                        new EyeSpec { X = 203, Y = 148, HalfWidth = 11, TopH = 4, BotH = 8, Slant = -.20f, GazeX = 1.4f, GazeY = 1, WingSide = 1 }, mirrored);
                case "hug-icon":
                    return new FaceRig(pixels,
                        new EyeSpec { X = 151.0f, Y = 152.5f, HalfWidth = 15.5f, TopH = 9.0f, BotH = 9.2f, Slant = -.29f, GazeX = 2.5f, GazeY = 1.8f, WingSide = -1 },
                        new EyeSpec { X = 200.6f, Y = 139.0f, HalfWidth = 12.8f, TopH = 8.8f, BotH = 9.0f, Slant = -.26f, GazeX = 2.1f, GazeY = 1.7f, WingSide = 1 },
                        new PointF(181.6f, 166f), -.29f, true, EatingJaw);
                default:
                    return null;
            }
        }

        private static FaceRig Make(int[] pixels, EyeSpec near, EyeSpec far, bool mirrored)
        {
            if (mirrored) return new FaceRig(pixels, far.Mirrored(), near.Mirrored(), null, 0, false, null);
            return new FaceRig(pixels, near, far, null, 0, false, null);
        }

        internal bool NeedsRender(ref ChibiMotion motion)
        {
            if (motion.FaceBlink > .001f || Math.Abs(motion.LookX) > .001f ||
                Math.Abs(motion.LookY) > .001f || Math.Abs(motion.EyeOpen) > .001f)
                return true;
            if (hasSmile && (motion.SmileMouth > .001f || motion.SmileSquint > .001f))
                return true;
            return hasEating && (motion.FoodGaze > .001f || motion.FoodCheeks > .001f);
        }

        internal void Apply(ref float sourceX, ref float sourceY, ref ChibiMotion motion)
        {
            float x = sourceX - left, y = sourceY - top;
            if (x < 0 || x >= width - 1 || y < 0 || y >= height - 1) return;

            if (hasSmile)
            {
                int col = (int)x, row = (int)y;
                int pixel = row * width + col;
                float fx = x - col, fy = y - row;
                if (motion.SmileMouth > .001f)
                {
                    sourceX += motion.SmileMouth * Interpolate(smileX, pixel, fx, fy);
                    sourceY += motion.SmileMouth * Interpolate(smileY, pixel, fx, fy);
                }
                if (motion.SmileSquint > .001f)
                    sourceY += motion.SmileSquint * Interpolate(eyesY, pixel, fx, fy);
                if (hasEating)
                {
                    if (motion.FoodGaze > .001f)
                    {
                        sourceX += motion.FoodGaze * Interpolate(gazeX, pixel, fx, fy);
                        sourceY += motion.FoodGaze * Interpolate(gazeY, pixel, fx, fy);
                    }
                    if (motion.FoodCheeks > .001f)
                    {
                        float puff = motion.FoodCheeks * Interpolate(cheeks, pixel, fx, fy);
                        sourceX += puff;
                        sourceY -= .5f * Math.Abs(puff);
                    }
                }
            }

            if (Math.Abs(motion.LookX) > .001f || Math.Abs(motion.LookY) > .001f || Math.Abs(motion.EyeOpen) > .001f)
            {
                float openMask = 1f - motion.FaceBlink;
                if (openMask > .05f)
                {
                    ApplyEyeGaze(ref sourceX, ref sourceY, nearEye, motion.LookX, motion.LookY, motion.EyeOpen, openMask);
                    ApplyEyeGaze(ref sourceX, ref sourceY, farEye, motion.LookX, motion.LookY, motion.EyeOpen, openMask);
                }
            }
        }

        internal int ShadeBlink(int pixel, float sourceX, float sourceY, float blink)
        {
            if (blink <= .005f) return pixel;
            float lx = sourceX - left, ly = sourceY - top;
            if (lx < 0 || lx >= width - 1 || ly < 0 || ly >= height - 1) return pixel;
            int idx = (int)ly * width + (int)lx;
            int mask = lidMask[idx];
            if (mask == 0) return pixel;

            int shaded = ShadeEyeLid(pixel, sourceX, sourceY, nearEye, blink, skinFill[idx], mask);
            return ShadeEyeLid(shaded, sourceX, sourceY, farEye, blink, skinFill[idx], mask);
        }

        internal static int ShadeEyeLid(int pixel, float sx, float sy, float cx, float cy, float hw,
            float topH, float botH, float slant, int wingSide, float blink, int skinColor, int mask)
        {
            EyeSpec eye = new EyeSpec {
                X = cx, Y = cy, HalfWidth = hw, TopH = topH, BotH = botH, Slant = slant, WingSide = wingSide
            };
            return ShadeEyeLid(pixel, sx, sy, eye, blink, skinColor, mask);
        }

        private static int ShadeEyeLid(int pixel, float sx, float sy, EyeSpec eye, float blink, int skinColor, int mask)
        {
            float dx = sx - eye.X;
            if (Math.Abs(dx) > eye.HalfWidth + 6.5f) return pixel;
            float dy = sy - eye.Y - eye.Slant * dx;
            if (dy < -(eye.TopH + 6.5f) || dy > eye.BotH + 5.5f) return pixel;

            float u = dx / eye.HalfWidth;
            if (Math.Abs(u) > 1.36f) return pixel;

            // Sweep eyelid smoothly downward from the actual painted upper lash line so original upper lashes never double up.
            float u2 = Math.Min(1.45f, u * u);
            float openArch = -eye.TopH * .92f + 1.2f * u2;
            float closeCurve = eye.BotH * .40f - 2.1f * u2 - .6f * (u * eye.WingSide > .62f ? (u * eye.WingSide - .62f) * 2.4f : 0f);
            float lidY = openArch + (closeCurve - openArch) * blink;
            float lowY = (eye.BotH - 1.2f * u2) - ((eye.BotH - 1.2f * u2) - closeCurve) * blink * .82f;

            float maskF = mask / 255f;
            float coverEdge = 1f - ChibiMotion.Ease((Math.Abs(u) - 1.02f) / .28f);
            float lashEdge = 1f - ChibiMotion.Ease((Math.Abs(u) - .88f) / .26f);
            if (coverEdge <= .001f) return pixel;

            // Smooth eyelid skin covers the entire swept region above lidY (erasing the original upper lash cleanly).
            float upperCover = ChibiMotion.Ease((lidY - dy + .9f) / 1.8f);
            float lowerCover = blink > .22f ? ChibiMotion.Ease((dy - lowY + .7f) / 1.8f) * ChibiMotion.Ease((blink - .22f) / .42f) : 0f;
            float cover = Math.Max(upperCover, lowerCover) * maskF * coverEdge;

            // Blend pixel toward reconstructed eyelid skin (with subtle warm crease above the closed lash).
            int result = pixel;
            if (cover > .005f)
            {
                float creaseDist = Math.Abs(dy - (lidY - 4.4f));
                float crease = (1f - ChibiMotion.Ease(creaseDist / 1.4f)) * ChibiMotion.Ease((blink - .40f) / .45f) *
                    (1f - ChibiMotion.Ease((Math.Abs(u) - .55f) / .35f)) * .24f;
                int lidTone = crease > .01f ? SpriteDeformer.Mix(skinColor, unchecked((int)0xFFBE846E), (int)(256 * crease)) : skinColor;
                result = SpriteDeformer.Mix(result, lidTone, (int)Math.Round(256 * cover));
            }

            // Crisp curved warm dark-chestnut eyelash strictly along the moving lidY edge.
            float lashVisibility = ChibiMotion.Ease((blink - .06f) / .22f);
            if (lashVisibility > .01f && lashEdge > .001f)
            {
                float halfThick = (1.10f + .50f * (1f - Math.Min(1f, u2)) + .32f * Math.Max(0f, u * eye.WingSide)) *
                    (.84f + .24f * blink);
                float dist = Math.Abs(dy - lidY);
                float lashAlpha = (1f - ChibiMotion.Ease((dist - halfThick * .42f) / (halfThick * .95f))) *
                    lashVisibility * lashEdge * maskF;
                if (lashAlpha > .01f)
                {
                    const int lashInk = unchecked((int)0xFF4F2F24);
                    result = SpriteDeformer.Mix(result, lashInk, (int)Math.Round(256 * lashAlpha));
                }
            }
            return result;
        }

        private static void ApplyEyeGaze(ref float sx, ref float sy, EyeSpec eye,
            float lookX, float lookY, float eyeOpen, float openMask)
        {
            float dx = sx - eye.X;
            if (Math.Abs(dx) > eye.HalfWidth + 6f) return;
            float dy = sy - eye.Y - eye.Slant * dx;
            if (dy < -(eye.TopH + 7f) || dy > eye.BotH + 7f) return;

            // Keep gaze warp cleanly inside the iris opening so thick upper eyelashes never smear.
            float nx = dx / (eye.HalfWidth * .78f);
            float irisCy = (eye.BotH - eye.TopH) * .22f;
            float ny = (dy - irisCy) / ((eye.TopH + eye.BotH) * .36f);
            float r2 = nx * nx + ny * ny;
            if (r2 < 1f)
            {
                float iris = ChibiMotion.Ease((1f - r2) / .68f) * openMask;
                sx -= lookX * eye.GazeX * iris;
                sy -= lookY * eye.GazeY * iris;
            }
            if (Math.Abs(eyeOpen) > .001f)
            {
                float lidWin = Window(dx, eye.HalfWidth * .76f, 6f) * Window(dy, (eye.TopH + eye.BotH) * .48f, 6f);
                sy -= dy * eyeOpen * .24f * lidWin * openMask;
            }
        }

        private static int ClampByte(float value)
        {
            return Math.Max(0, Math.Min(255, (int)Math.Round(value)));
        }

        private static PointF LowerEye(float x, float y, PointF eye, float slant, float halfWidth, float inward)
        {
            float dx = x - eye.X;
            float dy = y - eye.Y - slant * dx;
            // Keep the painted lash line together and reserve the extra motion for the iris interior.
            float eyeRegion = Window(dx, halfWidth, 7f) * Window(dy, 9.4f, 7f);
            float iris = Window(dx - inward, 4.8f, 5.4f) * ChibiMotion.Ease((dy + 2f) / 3.3f)
                * (1 - ChibiMotion.Ease((dy - 5.0f) / 3.4f));
            return new PointF(-.42f * inward * iris, -1.36f * eyeRegion - .87f * iris);
        }

        private static float Squint(float x, float y, PointF eye, float slant, float halfWidth)
        {
            float dx = x - eye.X;
            float dy = y - eye.Y - slant * dx;
            // The lower lid rises with the cheek while the upper lid only relaxes a little.
            float displacement = dy * (dy > 0 ? .63f : .19f);
            return displacement * Window(dx, halfWidth, 9f) * Window(dy, 8f, 10f);
        }

        private static float Cheek(float x, float y)
        {
            return 1.35f * Window(x, 4f, 10f) * Window(y, 1.4f, 7.5f);
        }

        private static float Window(float distance, float core, float feather)
        {
            return 1 - ChibiMotion.Ease((Math.Abs(distance) - core) / feather);
        }

        private static float BoundaryAt(PointF[] curve, int x)
        {
            for (int i = 1; i < curve.Length; i++)
            {
                if (x > curve[i].X) continue;
                PointF from = curve[i - 1], to = curve[i];
                float fraction = Math.Max(0, (x - from.X) / (to.X - from.X));
                return from.Y + (to.Y - from.Y) * fraction;
            }
            return curve[curve.Length - 1].Y;
        }

        private float Interpolate(float[] values, int i, float x, float y)
        {
            float upper = values[i] + (values[i + 1] - values[i]) * x;
            float lower = values[i + width] + (values[i + width + 1] - values[i + width]) * x;
            return upper + (lower - upper) * y;
        }
    }
}
