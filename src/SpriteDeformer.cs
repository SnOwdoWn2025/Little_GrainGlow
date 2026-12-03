using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace SuiGuang
{
    internal sealed class SpriteDeformer : IDisposable
    {
        internal const int Width = 340;
        internal const int Height = 400;
        internal const int Center = 170;
        internal const int Floor = 382;
        internal const float Scale = .71f;

        internal sealed class Sprite : IDisposable
        {
            internal readonly Bitmap Bitmap;
            internal readonly int[] Pixels = new int[Width * Height];
            internal readonly SpriteRig Rig;
            internal readonly FaceRig Face;
            internal readonly Rectangle Bounds;
            internal readonly bool FocusedCrossfade;
            private readonly string name;

            private Sprite(Bitmap source, string asset, bool mirror)
            {
                name = asset;
                FocusedCrossfade = asset.StartsWith("seat-", StringComparison.Ordinal) || asset == "side-peek" ||
                    asset == "top-swing" || asset == "hug-icon" || asset == "look";
                Bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(Bitmap))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    if (mirror) { g.TranslateTransform(Width, 0); g.ScaleTransform(-1, 1); }
                    g.DrawImage(source, new Rectangle(0, 0, Width, Height), 0, 0, Width, Height, GraphicsUnit.Pixel);
                }
                Transfer(Bitmap, Pixels, false);
                Bounds = FindBounds(Pixels);
                Rig = new SpriteRig(asset, mirror);
                Face = FaceRig.ForSprite(asset, Pixels, mirror);
            }

            internal static Sprite Load(string asset)
            {
                string name = "SuiGuang.illust-" + asset + ".png";
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (stream == null) throw new InvalidDataException("缺少动作图 " + name);
                    using (Bitmap source = new Bitmap(stream))
                    {
                        if (source.Width != Width || source.Height != Height)
                            throw new InvalidDataException("动作图尺寸有误 " + name);
                        return new Sprite(source, asset, false);
                    }
                }
            }

            internal static Sprite LoadFromFile(string filePath, string asset)
            {
                if (String.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
                try
                {
                    byte[] bytes = File.ReadAllBytes(filePath);
                    using (MemoryStream ms = new MemoryStream(bytes))
                    using (Bitmap raw = new Bitmap(ms))
                    {
                        if (raw.Width == Width && raw.Height == Height)
                            return new Sprite(raw, asset, false);
                        using (Bitmap fitted = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
                        {
                            using (Graphics g = Graphics.FromImage(fitted))
                            {
                                g.Clear(Color.Transparent);
                                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                g.PixelOffsetMode = PixelOffsetMode.Half;
                                float sc = Math.Min((Width - 16f) / raw.Width, 351f / raw.Height);
                                float dw = raw.Width * sc;
                                float dh = raw.Height * sc;
                                float dx = (Width - dw) * .5f;
                                float dy = 381f - dh;
                                g.DrawImage(raw, new RectangleF(dx, dy, dw, dh));
                            }
                            return new Sprite(fitted, asset, false);
                        }
                    }
                }
                catch { return null; }
            }

            internal Sprite Mirror() { return new Sprite(Bitmap, name, true); }

            internal Sprite MaskLowerLegs()
            {
                Bitmap copy = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
                int[] copyPixels = new int[Width * Height];
                Array.Copy(Pixels, copyPixels, Pixels.Length);
                for (int y = 278; y < Height; y++)
                {
                    float fadeY = ChibiMotion.Ease((y - 278) / 8.0);
                    int row = y * Width;
                    for (int x = 132; x <= 212; x++)
                    {
                        float edgeX = Math.Min(ChibiMotion.Ease((x - 132) / 10.0), ChibiMotion.Ease((212 - x) / 10.0));
                        float keep = 1 - fadeY * edgeX;
                        if (keep >= .999f) continue;
                        if (keep <= .001f) { copyPixels[row + x] = 0; continue; }
                        copyPixels[row + x] = Mix(0, copyPixels[row + x], (int)Math.Round(keep * 256));
                    }
                }
                Transfer(copy, copyPixels, true);
                try { return new Sprite(copy, name, false); }
                finally { copy.Dispose(); }
            }

            private static Rectangle FindBounds(int[] values)
            {
                int left = Width, top = Height, right = 0, bottom = 0;
                for (int y = 0; y < Height; y++)
                    for (int x = 0; x < Width; x++)
                    {
                        if ((uint)values[y * Width + x] >> 24 < 3) continue;
                        left = Math.Min(x, left);
                        right = Math.Max(x + 1, right);
                        top = Math.Min(y, top);
                        bottom = Math.Max(y + 1, bottom);
                    }
                return Rectangle.FromLTRB(left, top, right, bottom);
            }

            public void Dispose() { Bitmap.Dispose(); }
        }

        private readonly Bitmap destination = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        private readonly int[] pixels = new int[Width * Height];
        private HeadTurn headTurn;
        private readonly float[] hairRows = new float[Height];
        private readonly float[] headRows = new float[Height];
        private readonly float[] legRows = new float[Height];
        private readonly float[] handRows = new float[Height];
        private readonly float[] sleeveRows = new float[Height];
        private readonly float[] writeRows = new float[Height];
        private readonly float[] iconRows = new float[Height];
        private readonly float[] edgeWeight = new float[Width];
        private readonly float[] rightHand = new float[Width];
        private readonly float[] sleeveSides = new float[Width];
        private readonly float[] writeColumns = new float[Width];
        private readonly float[] iconColumns = new float[Width];

        internal SpriteDeformer()
        {
            for (int y = 0; y < Height; y++)
            {
                hairRows[y] = ChibiMotion.Ease((y - 118) / 113.0) * (1 - ChibiMotion.Ease((y - 321) / 55.0));
                headRows[y] = 1 - ChibiMotion.Ease((y - 169) / 52.0);
                legRows[y] = ChibiMotion.Ease((y - 245) / 133.0);
                handRows[y] = ChibiMotion.Ease((y - 117) / 34.0) * (1 - ChibiMotion.Ease((y - 171) / 58.0));
                sleeveRows[y] = ChibiMotion.Ease((y - 195) / 49.0) * (1 - ChibiMotion.Ease((y - 259) / 40.0));
                writeRows[y] = 1 - ChibiMotion.Ease(Math.Abs(y - 263) / 35.0);
                iconRows[y] = ChibiMotion.Ease((y - 181) / 28.0) * (1 - ChibiMotion.Ease((y - 244) / 48.0));
            }
            for (int x = 0; x < Width; x++)
            {
                edgeWeight[x] = .31f + .69f * ChibiMotion.Ease(Math.Abs(x - Center) / 105.0);
                rightHand[x] = ChibiMotion.Ease((x - 208) / 40.0);
                sleeveSides[x] = (1 - ChibiMotion.Ease(Math.Abs(x - 125) / 38.0)) -
                    (1 - ChibiMotion.Ease(Math.Abs(x - 231) / 38.0));
                writeColumns[x] = 1 - ChibiMotion.Ease(Math.Abs(x - 203) / 45.0);
                iconColumns[x] = 1 - ChibiMotion.Ease((Math.Abs(x - 173) - 43) / 49.0);
            }
        }

        internal Bitmap Render(Sprite first, Sprite second, float between, Sprite rest, float activity,
            ChibiMotion motion, PointF grip, float gripAmount)
        {
            int blend = (int)Math.Round(Clamp(between, 0, 1) * 256);
            int active = (int)Math.Round(Clamp(activity, 0, 1) * 256);
            if (blend == 0) second = first;
            if (blend == 256) { first = second; blend = 0; }
            if (active == 0) { first = second = rest; active = 256; blend = 0; }
            if (ReferenceEquals(first, second)) blend = 0;
            if (ReferenceEquals(first, rest) && blend == 0) active = 256;
            if (motion.Refusal.HasMovement && active == 256 && blend == 0)
            {
                if (headTurn == null) headTurn = new HeadTurn();
                headTurn.Draw(first.Pixels, pixels, motion.Refusal);
                Transfer(destination, pixels, true);
                return destination;
            }

            FaceRig face = first.Face != null && first.Face.NeedsRender(ref motion) ? first.Face : null;
            FaceRig secondFace = second.Face != null && second.Face.NeedsRender(ref motion) ? second.Face : null;
            FaceRig restFace = rest.Face != null && rest.Face.NeedsRender(ref motion) ? rest.Face : null;
            if (active == 256 && blend == 0 && Math.Abs(motion.HairMotion) < .08f && Math.Abs(motion.LegLag) < .08f &&
                Math.Abs(motion.HandMotion) < .08f && Math.Abs(motion.HandLift) < .08f &&
                Math.Abs(motion.SleeveMotion) < .08f && motion.LegCurl < .08f &&
                Math.Abs(motion.HeadSlide) < .08f && Math.Abs(motion.WriteX) < .08f && Math.Abs(motion.WriteY) < .08f &&
                motion.IconLift < .08f && Math.Abs(motion.FoodNod) < .08f &&
                Math.Abs(motion.FoodHandX) < .08f && Math.Abs(motion.FoodHandY) < .08f && face == null)
                return first.Bitmap;

            float hair = Clamp(motion.HairMotion / Scale, -22, 22);
            float head = motion.HeadSlide / Scale;
            float writeX = motion.WriteX / Scale, writeY = motion.WriteY / Scale;
            float legs = Clamp(motion.LegLag / Scale, -24, 24);
            float hand = motion.HandMotion / Scale;
            float handLift = motion.HandLift / Scale;
            float sleeve = motion.SleeveMotion / Scale;
            float curl = motion.LegCurl / Scale;
            bool hasFoodHand = Math.Abs(motion.FoodHandX) > .001f || Math.Abs(motion.FoodHandY) > .001f;
            float foodHandX = motion.FoodHandX / Scale, foodHandY = motion.FoodHandY / Scale;
            float foodHandCenterX = motion.FoodHandCenterX, foodHandCenterY = motion.FoodHandCenterY;
            float foodHandLeft = foodHandCenterX - 34f, foodHandRight = foodHandCenterX + 34f;
            float foodHandTop = Math.Max(169f, foodHandCenterY - 39f), foodHandBottom = foodHandCenterY + 39f;
            int gripY = (int)Clamp(Floor + grip.Y / Scale, 0, Height - 1);
            int gripX = (int)Clamp(Center + grip.X / Scale, 0, Width - 1);
            float gripShift = gripAmount * (hairRows[gripY] * hair * edgeWeight[gripX] + legRows[gripY] * legs +
                sleeveRows[gripY] * sleeve * sleeveSides[gripX]);
            float gripLift = gripAmount * legRows[gripY] * curl * (.55f + .45f * rightHand[gripX]);

            int secondWeight = (active * blend + 128) >> 8;
            int firstWeight = active - secondWeight;
            int restWeight = 256 - active;
            float firstFactor = firstWeight / 256f;
            float secondFactor = secondWeight / 256f;
            float[] ax = first.Rig.X, ay = first.Rig.Y, bx = second.Rig.X, by = second.Rig.Y;
            // Hold a single texture through most of the deformation to keep the two silhouettes crisp.
            double cut = first.FocusedCrossfade ? .43 : .16;
            int restFade = (int)Math.Round(256 * ChibiMotion.Ease((active / 256.0 - cut) / (1 - 2 * cut)));
            bool single = active == 256 && blend == 0;
            Rectangle bounds = first.Bounds;
            if (secondWeight > 0) bounds = Rectangle.Union(bounds, second.Bounds);
            if (restWeight > 0) bounds = Rectangle.Union(bounds, rest.Bounds);
            int pad = 12 + (int)Math.Ceiling(Math.Abs(hair) + Math.Abs(legs) + Math.Abs(hand) + Math.Abs(sleeve) + Math.Abs(gripShift) + Math.Abs(head));
            bounds.Inflate(pad, 12 + (int)Math.Ceiling(Math.Abs(curl) + motion.IconLift + Math.Abs(handLift)));
            bounds.Intersect(new Rectangle(0, 0, Width, Height));
            Array.Clear(pixels, 0, pixels.Length);
            for (int y = bounds.Top; y < bounds.Bottom; y++)
            {
                float rowHair = hairRows[y] * hair;
                float rowLeg = legRows[y] * legs - gripShift + headRows[y] * head;
                float rowHand = handRows[y] * hand;
                float rowHandLift = handRows[y] * handLift;
                float rowSleeve = sleeveRows[y] * sleeve;
                float rowCurl = legRows[y] * curl;
                float rowWriteX = writeRows[y] * writeX, rowWriteY = writeRows[y] * writeY;
                float rowIcon = iconRows[y] * motion.IconLift;
                float rowNod = headRows[y] * motion.FoodNod;
                int row = y * Width;
                for (int x = bounds.Left; x < bounds.Right; x++)
                {
                    float at = x - rowLeg - rowHair * edgeWeight[x] - rowHand * rightHand[x] -
                        rowSleeve * sleeveSides[x] - rowWriteX * writeColumns[x];
                    float sampleY = y + rowCurl * (.55f + .45f * rightHand[x]) - gripLift - rowWriteY * writeColumns[x] +
                        rowIcon * iconColumns[x] + rowHandLift * rightHand[x] - rowNod;
                    if (hasFoodHand && at > foodHandLeft && at < foodHandRight &&
                        sampleY > foodHandTop && sampleY < foodHandBottom)
                    {
                        // Outside this material-space box HandWeight is exactly zero,
                        // so all four inverse iterations would return the original point.
                        // Evaluate in material space so a lifted fist does not shear away
                        // from its sleeve or lose its grip on a mouth-anchored food prop.
                        float sourceX = at, sourceY = sampleY;
                        for (int step = 0; step < 4; step++)
                        {
                            float weight = FoodEatingMotion.HandWeight(sourceX, sourceY,
                                foodHandCenterX, foodHandCenterY);
                            sourceX = at - foodHandX * weight;
                            sourceY = sampleY - foodHandY * weight;
                        }
                        at = sourceX;
                        sampleY = sourceY;
                    }
                    if (single)
                    {
                        float sx = at, sy = sampleY;
                        if (face != null) face.Apply(ref sx, ref sy, ref motion);
                        int sampled = sy == y ? SampleRow(first.Pixels, row, sx) : Sample(first.Pixels, sx, sy);
                        if (face != null && motion.FaceBlink > .005f)
                            sampled = face.ShadeBlink(sampled, sx, sy, motion.FaceBlink);
                        pixels[row + x] = sampled;
                        continue;
                    }

                    // Find a common material point, then sample the corresponding point on each drawing.
                    int index = PixelIndex(at, sampleY);
                    float mx = at - ax[index] * firstFactor - bx[index] * secondFactor;
                    float my = sampleY - ay[index] * firstFactor - by[index] * secondFactor;
                    index = PixelIndex(mx, my);
                    mx = at - ax[index] * firstFactor - bx[index] * secondFactor;
                    my = sampleY - ay[index] * firstFactor - by[index] * secondFactor;
                    int from = 0;
                    if (firstWeight > 0 && restFade > 0)
                    {
                        float sourceX = mx + ax[index], sourceY = my + ay[index];
                        if (face != null) face.Apply(ref sourceX, ref sourceY, ref motion);
                        from = Sample(first.Pixels, sourceX, sourceY);
                        if (face != null && motion.FaceBlink > .005f)
                            from = face.ShadeBlink(from, sourceX, sourceY, motion.FaceBlink);
                    }
                    if (secondWeight > 0 && restFade > 0)
                    {
                        float sourceX = mx + bx[index], sourceY = my + by[index];
                        if (secondFace != null) secondFace.Apply(ref sourceX, ref sourceY, ref motion);
                        int to = Sample(second.Pixels, sourceX, sourceY);
                        if (secondFace != null && motion.FaceBlink > .005f)
                            to = secondFace.ShadeBlink(to, sourceX, sourceY, motion.FaceBlink);
                        from = firstWeight > 0 ? Mix(from, to, blend) : to;
                    }
                    if (restFade < 256)
                    {
                        float rx = mx, ry = my;
                        if (restFace != null) restFace.Apply(ref rx, ref ry, ref motion);
                        int basePx = Sample(rest.Pixels, rx, ry);
                        if (restFace != null && motion.FaceBlink > .005f)
                            basePx = restFace.ShadeBlink(basePx, rx, ry, motion.FaceBlink);
                        from = Mix(basePx, from, restFade);
                    }
                    pixels[row + x] = from;
                }
            }
            Transfer(destination, pixels, true);
            return destination;
        }

        private static int PixelIndex(float x, float y)
        {
            int column = (int)x, row = (int)y;
            if (column < 0) column = 0;
            else if (column >= Width) column = Width - 1;
            if (row < 0) row = 0;
            else if (row >= Height) row = Height - 1;
            return row * Width + column;
        }

        internal static int Sample(int[] values, float x, float y)
        {
            if (x < 0 || x >= Width - 1 || y < 0 || y >= Height - 1) return 0;
            int top = (int)y;
            int a = SampleRow(values, top * Width, x);
            int b = SampleRow(values, (top + 1) * Width, x);
            return Mix(a, b, (int)((y - top) * 256));
        }

        private static int SampleRow(int[] values, int row, float x)
        {
            if (x < 0 || x >= Width - 1) return 0;
            int baseX = (int)x;
            int pixel = values[row + baseX];
            int next = values[row + baseX + 1];
            if (pixel == next) return pixel;
            return Mix(pixel, next, (int)((x - baseX) * 256));
        }

        internal static int Mix(int from, int to, int weight)
        {
            if (from == to || weight == 0) return from;
            if (weight == 256) return to;
            uint a = (uint)from, b = (uint)to;
            uint w = (uint)weight, iw = 256 - w;
            const uint pairs = 0x00ff00ff;
            uint rb = ((((a & pairs) * iw + (b & pairs) * w) >> 8) & pairs);
            uint ag = (((((a >> 8) & pairs) * iw + ((b >> 8) & pairs) * w) >> 8) & pairs);
            return (int)(rb | (ag << 8));
        }

        private static float Clamp(float value, float low, float high)
        {
            return Math.Max(low, Math.Min(high, value));
        }

        internal static void Transfer(Bitmap bitmap, int[] data, bool write)
        {
            Rectangle area = new Rectangle(0, 0, Width, Height);
            BitmapData map = bitmap.LockBits(area, write ? ImageLockMode.WriteOnly : ImageLockMode.ReadOnly,
                PixelFormat.Format32bppPArgb);
            try
            {
                if (map.Stride == Width * 4)
                {
                    if (write) Marshal.Copy(data, 0, map.Scan0, data.Length);
                    else Marshal.Copy(map.Scan0, data, 0, data.Length);
                }
                else
                {
                    for (int y = 0; y < Height; y++)
                    {
                        IntPtr row = IntPtr.Add(map.Scan0, map.Stride * y);
                        if (write) Marshal.Copy(data, y * Width, row, Width);
                        else Marshal.Copy(row, data, y * Width, Width);
                    }
                }
            }
            finally { bitmap.UnlockBits(map); }
        }

        public void Dispose() { destination.Dispose(); }
    }
}
