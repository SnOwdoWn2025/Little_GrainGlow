using System;
using System.Drawing;

namespace SuiGuang
{
    internal struct DockMotion
    {
        internal const float SwingSeatX = 168;
        internal const float SwingSeatY = 294;
        internal float Weight, X, Y, SwingTilt;
        internal PointF Seat;

        internal static DockMotion At(PetFrame frame, ref ChibiMotion motion)
        {
            float weight = ChibiMotion.Ease(frame.DockWeight);
            if (frame.Pose == Pose.Land && frame.Dock != EdgeDock.Top)
                weight *= ChibiMotion.Ease((frame.PoseTime - .13) / .47);
            if (frame.Pose != Pose.Idle && frame.Pose != Pose.Land && frame.Pose != Pose.Dragged)
                weight = 0;
            if (weight <= 0 || frame.Dock == EdgeDock.None || frame.DockClip.IsEmpty)
                return new DockMotion();

            RectangleF clip = frame.DockClip;
            float calm = ChibiMotion.Ease(frame.QuietWeight);
            double clock = frame.DockTime;
            float peek = ChibiMotion.Envelope(clock % 8.6, 3.7, .94, 1.03);
            float nod = ChibiMotion.Envelope(frame.CompanionTapTime, .85, .35, .45);
            if (frame.Dock == EdgeDock.Top) return Swing(frame, weight, calm, ref motion);

            bool side = IsSide(frame.Dock);
            float direction = frame.Dock == EdgeDock.Right ? -1 : 1;
            float sign = frame.Dock == EdgeDock.Bottom ? -1 : 1;
            float tilt = side ? direction * (2.2f + (3.9f - 1.4f * calm) * peek + 2.3f * nod) :
                (1.45f - .7f * calm) * (float)Math.Sin(clock * 1.25) + 1.1f * nod * sign;
            motion.Tilt += (tilt - motion.Tilt) * weight;
            motion.StretchX += (.998f - motion.StretchX) * weight;
            motion.StretchY += (1f - motion.StretchY - .022f * nod) * weight;
            motion.HairMotion += (1.25f * peek * (side ? -direction : sign) - motion.HairMotion) * weight;
            motion.LookX *= .75f;
            motion.LookY *= .75f;
            if (side)
            {
                motion.HeadSlide = direction * (-3.5f + (6.8f - 1.8f * calm) * peek + 4f * nod) * weight;
                motion.LegLag -= direction * 17f * weight;
            }

            PointF grip = side ? new PointF(direction > 0 ? 140f : 199f, 217f) : new PointF(171f, 181f);
            PointF delta = TransformGrip(grip, motion);

            if (side)
            {
                float line = frame.Dock == EdgeDock.Left ? clip.Left : clip.Right;
                return new DockMotion {
                    Weight = weight,
                    X = (line + direction - (PetArt.AnchorX + delta.X)) * weight,
                    Y = (259 - (PetArt.AnchorY - motion.Lift + delta.Y)) * weight
                };
            }

            return new DockMotion {
                Weight = weight,
                Y = (clip.Bottom - 12 - (PetArt.AnchorY - motion.Lift + delta.Y) + sign * 6f * peek) * weight
            };
        }

        private static DockMotion Swing(PetFrame frame, float weight, float calm, ref ChibiMotion motion)
        {
            bool sitting = frame.Pose == Pose.Land;
            float approach = sitting ? ChibiMotion.Ease((frame.PoseTime - .10) / .61) : weight;
            float latch = sitting ? ChibiMotion.Ease((frame.PoseTime - .47) / .28) : weight;
            double phase = frame.SwingPhase;
            float activeSwing = frame.SwingCalm > 0 ? Math.Max(0f, 1f - frame.SwingCalm) : 1f;
            float amplitude = (SwingMotion.RestAngle - 2.8f * calm) * activeSwing + frame.SwingBoost;
            amplitude = HangingSwing.FitAmplitude(amplitude, frame.DockClip.Width);
            float wave = (float)Math.Sin(phase);
            float tilt = amplitude * latch * wave;
            float ampRatio = Math.Min(1f, Math.Max(0f, (amplitude - SwingMotion.RestAngle) / (55f - SwingMotion.RestAngle)));
            float highSwing = ChibiMotion.Ease((frame.SwingBoost - 18) / 21)
                * ChibiMotion.Ease(amplitude / 18) * latch * weight * activeSwing;
            float crest = Math.Abs(wave);
            float peak = highSwing * ChibiMotion.Ease((crest - .84f) / .155f);
            motion.SmileMouth = highSwing * ChibiMotion.Ease((crest - .76f) / .235f);
            motion.SmileSquint = highSwing * ChibiMotion.Ease((crest - .86f) / .135f);
            // Seat.X = AnchorX - RopeLength * Sin(tilt), so local +X travel velocity has sign -Cos(phase).
            motion.SwingSpeed = -ampRatio * (float)Math.Cos(phase) * latch * weight * activeSwing;
            motion.LookX *= (1 - .75f * highSwing);
            motion.LookY *= (1 - .75f * highSwing);

            // When hungry on the swing, sit quietly still; clicking triggers a tummy-rubbing refusal!
            float rubEnv = frame.Hungry && frame.SwingRubTime >= 0
                ? ChibiMotion.Envelope(frame.SwingRubTime, ChibiMotion.SwingRubDuration, .18, .32) * latch * weight
                : 0f;
            float bodyTilt = tilt;
            if (rubEnv > .005f)
            {
                float rubSway = (float)Math.Sin(frame.SwingRubTime * 5.6);
                float rumble = (float)Math.Sin(frame.SwingRubTime * 32.0) * ChibiMotion.Pulse(frame.SwingRubTime, .35, .42);
                bodyTilt += (2.8f * rubSway + .6f * rumble) * rubEnv;
                motion.StretchX += .022f * rubEnv;
                motion.StretchY -= .030f * rubEnv;
                motion.SleeveMotion += 5.2f * (float)Math.Sin(frame.SwingRubTime * 9.5) * rubEnv;
                motion.LookX *= (1 - .7f * rubEnv);
                motion.LookY = motion.LookY * (1 - rubEnv) + .36f * rubEnv;
                motion.FaceBlink = Math.Max(motion.FaceBlink, .34f * rubEnv);
                motion.ShyBlush = Math.Max(motion.ShyBlush, .32f * rubEnv);
            }
            else if (frame.Hungry && activeSwing < .5f)
            {
                // Quiet listless sitting on the swing when hungry
                motion.LookY = Math.Min(.4f, motion.LookY + .20f * (1 - activeSwing));
                motion.FaceBlink = Math.Max(motion.FaceBlink, .24f * (1 - activeSwing));
            }

            motion.Tilt += (bodyTilt - motion.Tilt) * weight;
            motion.StretchX += (1 - motion.StretchX) * weight * (1 - rubEnv);
            motion.StretchY += (1 - motion.StretchY) * weight * (1 - rubEnv);
            // Scale hair trailing & leg momentum opposite to swing travel direction so wind flows naturally behind her.
            float hairAmp = (2.2f + 9.2f * ampRatio) * activeSwing;
            float legAmp = (2.2f + 4.4f * ampRatio) * activeSwing;
            motion.HairMotion += (hairAmp * (float)Math.Cos(phase - .26) - motion.HairMotion) * weight;
            motion.LegLag += legAmp * (float)Math.Cos(phase - .12) * latch;
            motion.LegCurl += 11.2f * peak;

            PointF delta = TransformGrip(new PointF(SwingSeatX, SwingSeatY), motion);
            PointF seat = HangingSwing.SeatAt(frame.DockClip.Top, tilt);
            float beforeSitting = sitting ? 13f * (1 - latch) : 0f;
            return new DockMotion {
                Weight = weight,
                SwingTilt = tilt,
                Seat = seat,
                X = (seat.X - (PetArt.AnchorX + delta.X)) * approach,
                Y = (seat.Y - beforeSitting - (PetArt.AnchorY - motion.Lift + delta.Y)) * approach
            };
        }

        private static PointF TransformGrip(PointF source, ChibiMotion motion)
        {
            float x = (source.X - SpriteDeformer.Center) * SpriteDeformer.Scale * motion.StretchX;
            float y = (source.Y - SpriteDeformer.Floor) * SpriteDeformer.Scale * motion.StretchY;
            double angle = motion.Tilt * Math.PI / 180;
            return new PointF((float)(x * Math.Cos(angle) - y * Math.Sin(angle)),
                (float)(x * Math.Sin(angle) + y * Math.Cos(angle)));
        }

        internal static bool IsSide(EdgeDock edge)
        {
            return edge == EdgeDock.Left || edge == EdgeDock.Right;
        }
    }
}
