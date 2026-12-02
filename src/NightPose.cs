using System;

namespace SuiGuang
{
    internal struct NightPose
    {
        internal float Seat, Recline, Pillow, Fold, Cover, Closed, Brace, NearFoot, FarFoot, HeadLift;

        internal float WidthWeight
        {
            get { return Math.Max(Math.Max(Pillow, Fold), Math.Max(Seat, Recline)); }
        }

        internal static NightPose LieDown(NightPose start, float elapsed)
        {
            // Gently droop eyelids drowsily while sitting down, then close softly on the pillow.
            float drowsy = .38f * Phase(elapsed, .12f, .44f);
            float sleepClose = .62f * Phase(elapsed, .54f, .90f);
            float targetClosed = Math.Min(1f, drowsy + sleepClose);
            return new NightPose {
                Seat = Move(start.Seat, 1, elapsed, .04f, .46f),
                Recline = Move(start.Recline, 1, elapsed, .44f, .86f),
                Pillow = Move(start.Pillow, 1, elapsed, .06f, .38f),
                Fold = Move(start.Fold, 1, elapsed, .14f, .44f),
                Cover = Move(start.Cover, 1, elapsed, .48f, .96f),
                Closed = Math.Max(start.Closed * (1 - Phase(elapsed, 0f, .20f)), start.Closed + (1 - start.Closed) * targetClosed),
                Brace = Move(start.Brace, 1, elapsed, .44f, .76f),
                NearFoot = Move(start.NearFoot, 1, elapsed, .14f, .44f),
                FarFoot = Move(start.FarFoot, 1, elapsed, .08f, .38f),
                HeadLift = Move(start.HeadLift, 0, elapsed, 0, .18f)
            };
        }

        internal static NightPose GetUp(NightPose start, float elapsed)
        {
            // Wake gently on the pillow, push quilt back while sitting up into night-sit, then stand cleanly.
            float baseOpen = Move(start.Closed, 0, elapsed, .05f, .55f);
            float wakeBlink = .42f * start.Closed * ChibiMotion.Pulse(elapsed, .26, .12);
            return new NightPose {
                Seat = Move(start.Seat, 0, elapsed, .58f, .98f),
                Recline = Move(start.Recline, 0, elapsed, .16f, .58f),
                Pillow = Move(start.Pillow, 0, elapsed, .64f, .94f),
                Fold = Move(start.Fold, 0, elapsed, .58f, .88f),
                Cover = Move(start.Cover, 0, elapsed, .06f, .50f),
                Closed = Math.Min(1f, baseOpen + wakeBlink),
                Brace = Move(start.Brace, 0, elapsed, .42f, .68f),
                NearFoot = Move(start.NearFoot, 0, elapsed, .56f, .84f),
                FarFoot = Move(start.FarFoot, 0, elapsed, .62f, .90f),
                HeadLift = Move(start.HeadLift, 0, elapsed, .12f, .28f) +
                    5.5f * start.Recline * Phase(elapsed, .04f, .20f) * (1 - Phase(elapsed, .32f, .52f))
            };
        }

        internal static float Phase(float time, float begin, float end)
        {
            return ChibiMotion.Ease((time - begin) / (end - begin));
        }

        private static float Move(float from, float to, float time, float begin, float end)
        {
            return from + (to - from) * Phase(time, begin, end);
        }
    }
}
