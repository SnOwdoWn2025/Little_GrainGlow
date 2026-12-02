using System;
using System.Drawing;

namespace SuiGuang
{
    internal enum ReminderPart { Offscreen, Leaving, Peek, Returning, Finished }

    internal struct ReminderFrame
    {
        internal ReminderPart Part;
        internal Rectangle Bounds;
        internal double PeekAge;
        internal float Leap, Direction, StretchX, StretchY, TurnScale, Tilt;
        internal bool UseNeutralIdle;
        internal int FromPose, ToPose;
        internal float Blend;
    }

    internal sealed class ReminderScene
    {
        private const double Gap = .12;
        private const double ContactTime = .095;
        private readonly Rectangle display;
        private readonly Size smallSize;
        private readonly Point home;
        private readonly float outsideX, edgeY, hopStride;
        private readonly int side, hops;
        private readonly double leaveTakeoff, returnLanding, airTime, jumpTime, peekStart, returnStart;
        private readonly float smallScale;

        internal readonly double RetreatAt;
        internal const double RetreatDuration = .62;
        internal const double ReadableAt = .96;

        internal ReminderScene(Rectangle display, Point home, float smallScale, string note)
        {
            this.display = display;
            this.home = home;
            this.smallScale = smallScale;
            side = home.X - display.Left <= display.Right - home.X ? -1 : 1;
            float edge = side < 0 ? display.Left : display.Right;
            outsideX = edge + 166 * smallScale * side;
            edgeY = Math.Max(home.Y, Math.Min(display.Bottom - 2 * smallScale,
                display.Top + 317 * smallScale));
            smallSize = new Size(Math.Max(1, (int)Math.Round(PetArt.Width * smallScale)),
                Math.Max(1, (int)Math.Round(PetArt.Height * smallScale)));
            float distance = Math.Abs(outsideX - home.X) / smallScale;
            hops = Math.Max(1, Math.Min(4, (int)Math.Ceiling(distance / 260)));
            hopStride = distance / hops;
            airTime = .36 + .09 * Math.Min(1f, hopStride / 260f);
            jumpTime = hops * airTime + (hops - 1) * ContactTime;
            leaveTakeoff = .17;
            returnLanding = .30;
            peekStart = leaveTakeoff + jumpTime + Gap;
            RetreatAt = 5.35 + Math.Min(4.25, note.Length * .036);
            returnStart = peekStart + RetreatAt + RetreatDuration + Gap;
        }

        internal double Length { get { return returnStart + jumpTime + returnLanding; } }
        internal double SignAt { get { return peekStart + ReadableAt; } }

        internal ReminderFrame At(double elapsed)
        {
            if (elapsed < leaveTakeoff + jumpTime)
                return Small(elapsed - leaveTakeoff, false);
            if (elapsed >= peekStart && elapsed < returnStart - Gap)
                return new ReminderFrame { Part = ReminderPart.Peek, Bounds = display, PeekAge = elapsed - peekStart };
            if (elapsed >= returnStart && elapsed < Length)
                return Small(elapsed - returnStart, true);
            return new ReminderFrame { Part = elapsed < Length ? ReminderPart.Offscreen : ReminderPart.Finished };
        }

        private ReminderFrame Small(double age, bool returning)
        {
            float direction = returning ? -side : side;
            double strideTime = airTime + ContactTime;
            float progress;
            float sky = 0f;
            float stretchX = 1f, stretchY = 1f, turnScale = 1f, tilt = 0f, extraRise = 0f;
            bool useNeutral = false;
            int fromPose = 0, toPose = 0;
            float poseBlend = 0f;

            if (age < 0)
            {
                // Crisp anticipation crouch firmly planted at home before leaping.
                progress = 0f;
                float u = (float)Math.Max(0, Math.Min(1, (age + leaveTakeoff) / leaveTakeoff));
                float crouch = (float)Math.Sin(Math.PI * Math.Min(1f, u * .90f));
                stretchX = 1f + .038f * crouch;
                stretchY = 1f - .050f * crouch;
                tilt = direction * 2.2f * ChibiMotion.Ease(u);
                if (u < .24f)
                {
                    useNeutral = true;
                }
                else
                {
                    fromPose = 1;
                    toPose = 1;
                }
            }
            else if (age >= jumpTime)
            {
                // Firmly planted landing recovery at home (zero sliding, zero cardboard flip).
                progress = 1f;
                float recovery = (float)Math.Max(0, Math.Min(1, (age - jumpTime) / returnLanding));
                float squash = ChibiMotion.Pulse(recovery, 0, .44);
                float rebound = ChibiMotion.Pulse(recovery, .42, .42);
                stretchX = 1f + .048f * squash - .016f * rebound;
                stretchY = 1f - .062f * squash + .020f * rebound;
                extraRise = 3.4f * rebound;
                tilt = direction * 1.6f * (1f - ChibiMotion.Ease(recovery / .48f));

                if (recovery < .48f)
                {
                    fromPose = 4;
                    toPose = 4;
                }
                else
                {
                    useNeutral = true;
                }
            }
            else
            {
                int hop = Math.Min(hops - 1, (int)(age / strideTime));
                double inHop = age - hop * strideTime;
                bool hasNextContact = hop < hops - 1;

                if (inHop < airTime || !hasNextContact)
                {
                    // Pure ballistic airborne travel along a clean parabolic arc.
                    float u = (float)Math.Max(0, Math.Min(1, inHop / airTime));
                    sky = 4f * u * (1f - u);
                    progress = (hop + u) / hops;

                    float launch = ChibiMotion.Pulse(u, 0, .24);
                    stretchX = 1f - .026f * launch;
                    stretchY = 1f + .038f * launch;
                    tilt = direction * (3.2f * (1f - ChibiMotion.Ease(u / .45f)) - 1.4f * ChibiMotion.Ease((u - .68f) / .32f));

                    // Crisp cel pose beats synchronized cleanly with jump physics:
                    // Ascent (0..0.36): Pose 2 | Apex float (0.36..0.72): Pose 3 | Descent (0.72..1.0): Pose 4
                    int cel = u < .36f ? 2 : (u < .72f ? 3 : 4);
                    fromPose = cel;
                    toPose = cel;
                }
                else
                {
                    // Planted ground contact between hops (ZERO horizontal foot-sliding!).
                    float c = (float)Math.Max(0, Math.Min(1, (inHop - airTime) / ContactTime));
                    sky = 0f;
                    progress = (hop + 1f) / hops;

                    float squash = (float)Math.Sin(c * Math.PI);
                    stretchX = 1f + .046f * squash;
                    stretchY = 1f - .058f * squash;
                    tilt = direction * (-1.0f + 3.2f * ChibiMotion.Ease(c));

                    // Touchdown absorb in Pose 4, then coil into Pose 1 for the next spring.
                    int cel = c < .50f ? 4 : 1;
                    fromPose = cel;
                    toPose = cel;
                }
            }

            if (returning) progress = 1f - progress;
            float floor = home.Y + (edgeY - home.Y) * progress;
            float headroom = Math.Max(22, (floor - display.Top) / smallScale - 245);
            float targetArc = Math.Max(54f, Math.Min(86f, hopStride * .34f));
            float rise = Math.Min(headroom, targetArc) * sky + extraRise;

            float x = home.X + (outsideX - home.X) * progress;
            Rectangle bounds = new Rectangle(
                (int)Math.Round(x) - (int)Math.Round(PetArt.AnchorX * smallScale),
                (int)Math.Round(floor - (PetArt.AnchorY + rise) * smallScale),
                smallSize.Width, smallSize.Height);
            Rectangle visible = Rectangle.Intersect(bounds, display);
            if (visible.Width <= 0 || visible.Height <= 0)
                return new ReminderFrame { Part = ReminderPart.Offscreen };
            return new ReminderFrame {
                Part = returning ? ReminderPart.Returning : ReminderPart.Leaving,
                Bounds = bounds,
                Leap = sky,
                Direction = direction,
                StretchX = stretchX,
                StretchY = stretchY,
                TurnScale = turnScale,
                Tilt = tilt,
                UseNeutralIdle = useNeutral,
                FromPose = fromPose,
                ToPose = toPose,
                Blend = poseBlend
            };
        }

        internal void Draw(Bitmap bitmap, ReminderFrame frame, ReminderArt art)
        {
            if (frame.Part == ReminderPart.Peek)
            {
                art.Draw(bitmap, frame.PeekAge, RetreatAt);
                return;
            }
            Rectangle clip = Rectangle.Intersect(frame.Bounds, display);
            clip.Offset(-frame.Bounds.X, -frame.Bounds.Y);
            using (Graphics graphics = Graphics.FromImage(bitmap)) art.DrawSmall(graphics, frame, smallScale, clip);
        }
    }
}
