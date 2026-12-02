using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Sprite = SuiGuang.SpriteDeformer.Sprite;

namespace SuiGuang
{
    internal sealed class GaitArt : IDisposable
    {
        private const float FarDepth = 3.2f;
        private const float TurnPortion = .46f;
        private const float NearHipWalkX = 165f;
        private const float FarHipWalkX = 171f;
        private const float NearFootInward = -1.5f;
        private const float FarFootInward = 1.5f;
        private const float HipBaseY = 281f;

        private readonly Sprite body;
        private Sprite idleUpper, idleUpperSource;
        private readonly WalkLegMesh far, near;
        private readonly Bitmap legs = new Bitmap(SpriteDeformer.Width, SpriteDeformer.Height, PixelFormat.Format32bppPArgb);
        private readonly Bitmap composite = new Bitmap(SpriteDeformer.Width, SpriteDeformer.Height, PixelFormat.Format32bppPArgb);
        private readonly int[] pixels = new int[SpriteDeformer.Width * SpriteDeformer.Height];

        internal GaitArt()
        {
            try
            {
                body = Sprite.Load("stroll-body");
                PointF hip = new PointF(169, 277), knee = new PointF(162, 316), ankle = new PointF(163, 354);
                far = new WalkLegMesh("far", hip, knee, ankle, 0, .935f);
                near = new WalkLegMesh("near", hip, knee, ankle, 0, 1f);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Draw(Graphics graphics, PetFrame frame, ChibiMotion motion, Sprite neutral, SpriteDeformer deformer)
        {
            int facing = frame.Facing < 0 ? -1 : 1;
            float strength = Math.Max(0, Math.Min(1, frame.WalkStrength));

            // For left-facing walks, use a clean 2D chibi pivot turn instead of cross-fading
            // right-facing idle into mirrored art (which would double-expose eyes and hairclips).
            if (facing < 0 && strength < TurnPortion)
            {
                float turn = strength / TurnPortion;
                float turnBounce = 3.2f * (float)Math.Sin(Math.PI * turn);
                float turnWidth = Math.Max(.14f, (float)Math.Abs(Math.Cos(Math.PI * turn)));
                ChibiMotion turnMotion = motion;
                turnMotion.FaceBlink = 0;
                if (turn < .5f)
                {
                    Bitmap idleSprite = deformer.Render(neutral, neutral, 0, neutral, 1, turnMotion, PointF.Empty, 0);
                    DrawSprite(graphics, idleSprite, frame.WalkOffset, turnBounce, turnWidth, 1f + .018f * (1 - turnWidth), false);
                }
                else
                {
                    RenderStrollComposite(composite, frame, motion, 0f, 1f, null, deformer);
                    DrawSprite(graphics, composite, frame.WalkOffset, turnBounce, turnWidth, 1f + .018f * (1 - turnWidth), true);
                }
                return;
            }

            if (facing > 0 && strength <= .005f)
            {
                ChibiMotion stopMotion = motion;
                stopMotion.FaceBlink = 0;
                Bitmap idleSprite = deformer.Render(neutral, neutral, 0, neutral, 1, stopMotion, PointF.Empty, 0);
                DrawSprite(graphics, idleSprite, frame.WalkOffset, 0, 1f, 1f, false);
                return;
            }

            float strideWeight = facing < 0
                ? ChibiMotion.Ease((strength - TurnPortion) / (1 - TurnPortion))
                : strength;
            float bodyMorph = facing > 0 ? ChibiMotion.Ease(strength / .42) : 1f;
            Sprite restUpper = null;
            if (bodyMorph < .999f)
            {
                if (!ReferenceEquals(idleUpperSource, neutral))
                {
                    if (idleUpper != null) idleUpper.Dispose();
                    idleUpper = neutral.MaskLowerLegs();
                    idleUpperSource = neutral;
                }
                restUpper = idleUpper;
            }

            RenderStrollComposite(composite, frame, motion, strideWeight, bodyMorph, restUpper, deformer);
            DrawSprite(graphics, composite, frame.WalkOffset, 0, 1f, 1f, facing < 0);
        }

        private void RenderStrollComposite(Bitmap target, PetFrame frame, ChibiMotion motion,
            float strideWeight, float bodyMorph, Sprite restUpper, SpriteDeformer deformer)
        {
            float distance = (float)(ChibiMotion.WalkPhase(frame) * WalkGait.StepLength / Math.PI);
            WalkSample gait = WalkGait.At(distance, strideWeight);

            // Smoothly bridge leg stance from idle's slightly wider standing feet into the stroll track.
            float nearHipX = 158f + (NearHipWalkX - 158f) * bodyMorph;
            float farHipX = 180f + (FarHipWalkX - 180f) * bodyMorph;
            float nearInward = -10f + (NearFootInward + 10f) * bodyMorph;
            float farInward = 10f + (FarFootInward - 10f) * bodyMorph;
            float nearHipY = HipBaseY;
            float farHipY = HipBaseY - FarDepth;

            PointF farAnkle = far.FootAt(gait.Far, farInward, FarDepth);
            PointF nearAnkle = near.FootAt(gait.Near, nearInward, 0);

            float rise = (2.1f * strideWeight - gait.HipLift / SpriteDeformer.Scale);
            float reach = Math.Max(far.ReachY(farHipX, farAnkle) - farHipY,
                near.ReachY(nearHipX, nearAnkle) - nearHipY);
            float hipY = Math.Max(rise, reach);

            using (Graphics g = Graphics.FromImage(target))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                DrawLeg(g, far, new PointF(farHipX, farHipY + hipY), farAnkle, gait.Far.Pitch);
                DrawLeg(g, near, new PointF(nearHipX, nearHipY + hipY), nearAnkle, gait.Near.Pitch);

                ChibiMotion localMotion = motion;
                localMotion.SleeveMotion = 4.5f * gait.ArmSwing;
                localMotion.HeadSlide = -1.1f * gait.StepBounce;
                Sprite rest = restUpper ?? body;
                Bitmap torso = deformer.Render(body, body, 0, rest, bodyMorph, localMotion, PointF.Empty, 0);

                float sx = 1 - .011f * gait.StepBounce;
                float sy = 1 + .014f * gait.StepBounce;
                GraphicsState bodyState = g.Save();
                g.TranslateTransform(SpriteDeformer.Center, HipBaseY + hipY);
                g.RotateTransform(gait.HipLean);
                g.ScaleTransform(sx, sy);
                g.TranslateTransform(-SpriteDeformer.Center, -HipBaseY);
                g.DrawImage(torso, new RectangleF(0, 0, SpriteDeformer.Width, SpriteDeformer.Height));
                g.Restore(bodyState);
            }
        }

        private static void DrawSprite(Graphics graphics, Bitmap sprite, float walkOffset, float lift,
            float scaleX, float scaleY, bool mirror)
        {
            GraphicsState placement = graphics.Save();
            try
            {
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.TranslateTransform(PetArt.AnchorX + walkOffset, PetArt.AnchorY - lift);
                graphics.ScaleTransform((mirror ? -1f : 1f) * scaleX, scaleY);
                RectangleF destination = new RectangleF(
                    -SpriteDeformer.Center * SpriteDeformer.Scale,
                    -SpriteDeformer.Floor * SpriteDeformer.Scale,
                    SpriteDeformer.Width * SpriteDeformer.Scale,
                    SpriteDeformer.Height * SpriteDeformer.Scale);
                graphics.DrawImage(sprite, destination);
            }
            finally { graphics.Restore(placement); }
        }

        private void DrawLeg(Graphics graphics, WalkLegMesh leg, PointF hip, PointF ankle, float pitch)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Rectangle bounds = leg.Draw(pixels, hip, ankle, pitch);
            if (bounds.IsEmpty) return;
            SpriteDeformer.Transfer(legs, pixels, true);
            graphics.DrawImage(legs, bounds, bounds.X, bounds.Y, bounds.Width, bounds.Height, GraphicsUnit.Pixel);
        }

        public void Dispose()
        {
            if (body != null) body.Dispose();
            if (idleUpper != null) idleUpper.Dispose();
            legs.Dispose();
            composite.Dispose();
        }
    }
}
