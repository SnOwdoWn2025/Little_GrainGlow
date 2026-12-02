using System;

namespace SuiGuang
{
    internal sealed class HeadTurn
    {
        private const int Width = SpriteDeformer.Width;
        private const int Height = SpriteDeformer.Height;
        private const int Top = 22, Collar = 199, HairBottom = 368;
        private readonly float[] depth = new float[(Collar - Top) * Width];
        private readonly float[] axes = new float[Collar - Top];
        private readonly float[] weights = new float[Collar - Top];
        private readonly float[] lowerHairRows = new float[Height];
        private readonly float[] hairEdges = new float[Width];

        internal HeadTurn()
        {
            for (int y = Top; y < Collar; y++)
            {
                int row = y - Top;
                float axis = 169 + .12f * (y - 120);
                float faceDepth = 8 + 39 * ChibiMotion.Ease((y - 63) / 80.0);
                axes[row] = axis;
                weights[row] = 1 - ChibiMotion.Ease((y - 164) / 34.0);
                for (int x = 0; x < Width; x++)
                {
                    float distance = (x - axis) / 96;
                    float roundness = Math.Max(0, 1 - distance * distance);
                    depth[row * Width + x] = faceDepth * roundness * roundness;
                }
            }
            for (int y = Collar; y < HairBottom; y++)
                lowerHairRows[y] = ChibiMotion.Ease((y - Collar + 18) / 48.0) * (1 - ChibiMotion.Ease((y - 318) / 50.0));
            for (int x = 0; x < Width; x++)
                hairEdges[x] = ChibiMotion.Ease((Math.Abs(x - SpriteDeformer.Center) - 42) / 58.0);
        }

        internal void Draw(int[] source, int[] target, RefusalMotion motion)
        {
            Array.Copy(source, target, source.Length);
            double angle = motion.Yaw * Math.PI / 180;
            float sine = (float)Math.Sin(angle);
            float foreshorten = (float)Math.Cos(angle) - 1;
            float pitch = (float)Math.Sin(motion.Pitch * Math.PI / 180);
            for (int y = Top; y < Collar; y++)
            {
                int row = y - Top;
                float inside = weights[row];
                float axis = axes[row];
                float scale = 1 + .25f * foreshorten * inside;
                float origin = axis * (1 - scale);
                float yaw = sine * inside;
                int texture = y * Width;
                int surface = row * Width;

                // The forehead, fringe, and cheeks sit at different distances from the
                // neck. Project their depth, keeping the collar tied to the standing pose.
                int from = 0;
                float left = origin + yaw * depth[surface];
                float right = scale + origin + yaw * depth[surface + 1];
                for (int x = 0; x < Width; x++)
                {
                    while (x > right && from < Width - 2)
                    {
                        from++;
                        left = right;
                        right = (from + 1) * scale + origin + yaw * depth[surface + from + 1];
                    }
                    if (x < left || x > right)
                    {
                        target[texture + x] = 0;
                        continue;
                    }
                    float fraction = (x - left) / (right - left);
                    float sourceX = from + fraction;
                    float front = depth[surface + from] + fraction * (depth[surface + from + 1] - depth[surface + from]);
                    float towardViewer = front * foreshorten - (sourceX - axis) * sine;
                    float sourceY = y - inside * (front * pitch + (y - 127) * towardViewer / 700);
                    MoveEyes(ref sourceX, ref sourceY, motion);
                    target[texture + x] = SpriteDeformer.Sample(source, sourceX, sourceY);
                }
            }

            // Let the long ponytail below the collar trail gently behind the head shake.
            float hairSway = -.36f * motion.HairLag;
            if (Math.Abs(hairSway) > .06f)
            {
                for (int y = Collar; y < HairBottom; y++)
                {
                    float rowWeight = lowerHairRows[y] * hairSway;
                    if (Math.Abs(rowWeight) < .03f) continue;
                    int texture = y * Width;
                    for (int x = 0; x < Width; x++)
                    {
                        float edge = hairEdges[x];
                        if (edge <= .001f) continue;
                        target[texture + x] = SpriteDeformer.Sample(source, x - rowWeight * edge, y);
                    }
                }
            }
        }

        private static void MoveEyes(ref float x, ref float y, RefusalMotion motion)
        {
            if (y < 127 || y > 173 || x < 132 || x > 215) return;
            bool near = x < 175;
            float dx = x - (near ? 155.8f : 199f);
            float dy = y - (near ? 154.5f : 143.8f) + (near ? .23f : .10f) * dx;
            float across = dx / (near ? 15f : 12f);
            float down = dy / (near ? 13.5f : 13f);
            float inside = ChibiMotion.Ease((1 - across * across - down * down) / .66f);
            x -= motion.EyeX * inside;
            y += (dy * motion.Squint - motion.EyeY) * inside;
        }
    }
}
