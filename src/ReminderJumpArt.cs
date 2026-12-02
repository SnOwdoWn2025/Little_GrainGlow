using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SuiGuang
{
    internal sealed class ReminderJumpArt : IDisposable
    {
        private const int Width = SpriteDeformer.Width, Height = SpriteDeformer.Height;
        private const float UniformScale = .705f;
        private readonly Bitmap[] poses = new Bitmap[5];
        private readonly Bitmap[] leftPoses = new Bitmap[5];

        internal ReminderJumpArt(Bitmap idle, Bitmap sheet)
        {
            try
            {
                poses[0] = idle.Clone(new Rectangle(0, 0, Width, Height), PixelFormat.Format32bppPArgb);
                // Uniform, distortion-free cel registration aligned cleanly to idle's head size, body center, and continuous head arc.
                poses[1] = RegisterUniform(sheet, Rectangle.FromLTRB(126, 40, 512, 552), 348f, 539f, 170f, 381f);
                poses[2] = RegisterUniform(sheet, Rectangle.FromLTRB(734, 16, 1114, 552), 946f, 539f, 170f, 381f);
                poses[3] = RegisterUniform(sheet, Rectangle.FromLTRB(94, 580, 540, 1084), 344f, 1070f, 170f, 353f);
                poses[4] = RegisterUniform(sheet, Rectangle.FromLTRB(738, 630, 1134, 1160), 954f, 1148f, 170f, 381f);
                for (int i = 0; i < poses.Length; i++) leftPoses[i] = ReflectBitmap(poses[i]);
            }
            catch { Dispose(); throw; }
        }

        private static Bitmap ReflectBitmap(Bitmap source)
        {
            Bitmap flipped = source.Clone(new Rectangle(0, 0, Width, Height), PixelFormat.Format32bppPArgb);
            try
            {
                flipped.RotateFlip(RotateFlipType.RotateNoneFlipX);
                return flipped;
            }
            catch { flipped.Dispose(); throw; }
        }

        private static Bitmap RegisterUniform(Bitmap sheet, Rectangle cell,
            float srcAnchorX, float srcBottomY, float dstAnchorX, float dstBottomY)
        {
            Bitmap cut = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            try
            {
                float dstX = dstAnchorX - (srcAnchorX - cell.Left) * UniformScale;
                float dstY = dstBottomY - (srcBottomY - cell.Top) * UniformScale;
                float dstW = cell.Width * UniformScale;
                float dstH = cell.Height * UniformScale;
                using (Graphics graphics = Graphics.FromImage(cut))
                {
                    graphics.Clear(Color.Transparent);
                    graphics.PixelOffsetMode = PixelOffsetMode.Half;
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.DrawImage(sheet, new RectangleF(dstX, dstY, dstW, dstH), cell, GraphicsUnit.Pixel);
                }
                int[] pixels = new int[Width * Height];
                SpriteDeformer.Transfer(cut, pixels, false);
                for (int i = 0; i < pixels.Length; i++)
                {
                    uint alpha = (uint)pixels[i] >> 24;
                    if (alpha < 96)
                        pixels[i] = SpriteDeformer.Mix(0, pixels[i], (int)(256 * ChibiMotion.Ease((alpha - 24d) / 72)));
                }
                SpriteDeformer.Transfer(cut, pixels, true);
                return cut;
            }
            catch { cut.Dispose(); throw; }
        }

        internal void Draw(Graphics graphics, ReminderFrame frame, float scale, Rectangle clip)
        {
            Bitmap[] drawings = frame.Direction < 0 ? leftPoses : poses;
            float sx = (frame.StretchX > 0 ? frame.StretchX : 1f) * (frame.TurnScale > 0 ? frame.TurnScale : 1f);
            float sy = frame.StretchY > 0 ? frame.StretchY : 1f;
            float tilt = frame.Tilt;
            float pivotY = -105f * frame.Leap;

            graphics.Clear(Color.Transparent);
            graphics.SetClip(clip);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            graphics.ScaleTransform(scale, scale);
            graphics.TranslateTransform(PetArt.AnchorX, PetArt.AnchorY);
            graphics.TranslateTransform(0, pivotY);
            graphics.RotateTransform(tilt);
            graphics.TranslateTransform(0, -pivotY);
            graphics.ScaleTransform(sx, sy);

            RectangleF dest = new RectangleF(-SpriteDeformer.Center * SpriteDeformer.Scale,
                -SpriteDeformer.Floor * SpriteDeformer.Scale, Width * SpriteDeformer.Scale, Height * SpriteDeformer.Scale);

            // Crisp cel animation: always render a single razor-sharp hand-drawn keyframe (zero double-limb ghosting or rubber warping).
            Bitmap sprite = frame.UseNeutralIdle ? poses[0]
                : drawings[frame.Blend >= .5f ? frame.ToPose : frame.FromPose];
            graphics.DrawImage(sprite, dest);
        }

        public void Dispose()
        {
            foreach (Bitmap pose in poses)
                if (pose != null) pose.Dispose();
            foreach (Bitmap pose in leftPoses)
                if (pose != null) pose.Dispose();
        }
    }
}
