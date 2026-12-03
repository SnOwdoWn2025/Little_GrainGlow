using System;

namespace SuiGuang
{
    internal sealed class SpriteRig
    {
        // Crown, eyes, mouth, collar, waist, wrists, knees and shoe soles, in source pixels.
        private static readonly int[] neutral = { 164,64, 154,153, 200,140, 184,167, 186,204, 169,254,
            124,249, 218,246, 153,321, 187,321, 160,365, 187,364 };
        // The swing pose also registers the shoulder and elbow of the near arm.
        private static readonly int[] neutralReach = { 164,64, 154,153, 200,140, 184,167, 186,204, 169,254,
            124,249, 218,246, 153,321, 187,321, 160,365, 187,364, 141,208, 125,233 };

        private const int Grid = 12;
        internal readonly float[] X = new float[SpriteDeformer.Width * SpriteDeformer.Height];
        internal readonly float[] Y = new float[SpriteDeformer.Width * SpriteDeformer.Height];

        internal SpriteRig(string name, bool mirrored)
        {
            int[] pose = Landmarks(name);
            if (mirrored)
            {
                for (int p = 0; p < pose.Length; p += 2) pose[p] = SpriteDeformer.Width - 1 - pose[p];
                Swap(pose, 1, 2);
                Swap(pose, 6, 7);
                Swap(pose, 8, 9);
                Swap(pose, 10, 11);
            }
            if (ReferenceEquals(pose, neutral)) return;
            int[] origin = pose.Length > neutral.Length ? neutralReach : neutral;

            int columns = (SpriteDeformer.Width + Grid - 1) / Grid + 1;
            int rows = (SpriteDeformer.Height + Grid - 1) / Grid + 1;
            float[,] gx = new float[rows, columns];
            float[,] gy = new float[rows, columns];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    double span = y * Grid;
                    double sum = 0.00000003, dx = 0, dy = 0;
                    for (int i = 0; i < origin.Length; i += 2)
                    {
                        double kx = x * Grid - origin[i], ky = span - origin[i + 1];
                        double distance = 148 + kx * kx + ky * ky;
                        double weight = 1 / (distance * distance);
                        sum += weight;
                        dx += weight * (pose[i] - origin[i]);
                        dy += weight * (pose[i + 1] - origin[i + 1]);
                    }
                    gx[y, x] = (float)(dx / sum);
                    gy[y, x] = (float)(dy / sum);
                }

            for (int y = 0; y < SpriteDeformer.Height; y++)
                for (int x = 0; x < SpriteDeformer.Width; x++)
                {
                    int row = y / Grid, column = x / Grid;
                    float fx = (x % Grid) / (float)Grid, fy = (y % Grid) / (float)Grid;
                    int offset = y * SpriteDeformer.Width + x;
                    X[offset] = Bilinear(gx, row, column, fx, fy);
                    Y[offset] = Bilinear(gy, row, column, fx, fy);
                }
        }

        private static float Bilinear(float[,] grid, int y, int x, float fx, float fy)
        {
            float upper = grid[y, x] + fx * (grid[y, x + 1] - grid[y, x]);
            float lower = grid[y + 1, x] + fx * (grid[y + 1, x + 1] - grid[y + 1, x]);
            return upper + fy * (lower - upper);
        }

        private static void Swap(int[] coords, int first, int second)
        {
            for (int axis = 0; axis <= 1; axis++)
            {
                int a = 2 * first + axis, b = 2 * second + axis;
                int value = coords[a];
                coords[a] = coords[b];
                coords[b] = value;
            }
        }

        private static int[] Landmarks(string name)
        {
            switch (name)
            {
                case "stroll-body": return new[] { 154,65, 155,148, 198,139, 184,159, 182,193, 166,244,
                    120,261, 243,247, 153,321, 187,321, 160,365, 187,364 };
                case "happy": return new[] { 166,86, 165,171, 213,157, 196,187, 197,223, 168,259,
                    98,181, 272,166, 131,325, 225,326, 111,355, 259,362 };
                case "angry": return new[] { 174,54, 159,156, 214,145, 195,175, 188,210, 157,245,
                    110,241, 242,226, 141,313, 207,283, 146,358, 205,322 };
                case "treat": return new[] { 153,61, 150,157, 197,142, 182,163, 181,204, 155,250,
                    149,183, 244,253, 149,319, 185,319, 160,364, 193,364 };
                case "wave": return new[] { 156,60, 145,143, 193,134, 174,163, 178,193, 154,249,
                    113,263, 243,168, 153,320, 186,320, 158,363, 188,363 };
                case "look": return new[] { 152,60, 125,146, 164,132, 151,162, 171,200, 162,245,
                    163,194, 239,267, 149,321, 189,319, 154,364, 187,363 };
                case "stretch": return new[] { 155,61, 151,145, 194,132, 181,153, 185,202, 160,249,
                    102,139, 240,119, 152,320, 185,320, 161,364, 189,364 };
                case "shy": return new[] { 151,63, 139,163, 190,150, 176,177, 176,207, 158,253,
                    141,186, 202,182, 145,322, 181,322, 157,364, 190,364 };
                case "yawn": return new[] { 151,61, 150,153, 196,141, 175,167, 177,204, 155,249,
                    170,174, 235,260, 150,320, 185,320, 158,364, 186,364 };
                case "hungry-idle": return new[] { 165,66, 168,163, 209,152, 194,174, 182,194, 172,252,
                    134,273, 198,231, 155,322, 181,321, 160,369, 189,368 };
                case "hungry-rub": return new[] { 158,63, 154,147, 197,136, 186,161, 177,186, 168,247,
                    174,227, 197,228, 158,317, 183,316, 157,370, 188,369 };
                case "hungry-hopeful": return new[] { 164,63, 166,141, 208,132, 196,156, 182,177, 174,240,
                    165,189, 205,184, 162,314, 184,316, 161,370, 183,370 };
                case "hungry-droop": return new[] { 160,66, 164,158, 203,148, 190,167, 177,186, 165,251,
                    136,273, 187,234, 159,315, 181,317, 158,370, 187,369 };
                case "seat-read":
                case "seat-shush": return new[] { 159,107, 156,195, 194,188, 181,206, 172,228, 157,284,
                    154,281, 201,279, 172,311, 198,311, 174,376, 205,375 };
                case "seat-study": return new[] { 196,106, 191,215, 222,217, 202,230, 173,238, 117,276,
                    188,268, 245,268, 155,300, 190,301, 151,377, 201,377 };
                case "seat-angry": return new[] { 184,104, 175,207, 219,212, 196,227, 170,238, 122,276,
                    108,214, 244,274, 156,302, 189,302, 152,377, 196,375 };
                case "shush": return new[] { 164,64, 154,153, 200,140, 184,167, 186,204, 169,254,
                    124,249, 196,184, 153,321, 187,321, 160,365, 187,364 };
                case "side-peek": return new[] { 194,77, 197,159, 235,155, 220,179, 183,207, 127,251,
                    142,195, 141,240, 103,314, 124,316, 89,378, 118,376 };
                case "top-swing": return new[] { 148,49, 149,144, 193,135, 176,161, 168,188, 161,241,
                    106,204, 228,201, 157,303, 192,291, 155,375, 227,347, 134,200, 109,228 };
                case "hug-icon": return new[] { 157,57, 156,156, 197,142, 181,167, 177,188, 159,246,
                    137,228, 210,227, 149,307, 179,307, 151,371, 184,364 };
                default: return neutral;
            }
        }
    }
}
