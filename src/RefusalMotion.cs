using System;

namespace SuiGuang
{
    internal struct RefusalMotion
    {
        internal const double Duration = 1.30;
        internal const double ReplyAt = .19;
        internal float Yaw, Pitch, EyeX, EyeY, Squint, HairLag;

        internal bool HasMovement
        {
            get { return Math.Abs(Yaw) + Math.Abs(Pitch) + Math.Abs(EyeX) + Math.Abs(EyeY) + Squint + Math.Abs(HairLag) > .001f; }
        }

        internal static RefusalMotion At(double age)
        {
            return new RefusalMotion {
                // One shake, with a smaller turn back and a soft settle through center.
                Yaw = ShakeAt(age),
                HairLag = ShakeAt(age - .075),
                Pitch = 2.35f * ChibiMotion.Envelope(age - .085, .65, .22, .28),
                EyeX = -2.65f * ChibiMotion.Envelope(age - .10, .34, .11, .15)
                    + 1.65f * ChibiMotion.Envelope(age - .40, .34, .10, .16),
                EyeY = 2.4f * ChibiMotion.Envelope(age - .065, .51, .095, .22),
                Squint = .13f * ChibiMotion.Envelope(age - .13, .57, .19, .19)
            };
        }

        private static float ShakeAt(double age)
        {
            return -15 * Change(age, .17, .38) + 24 * Change(age, .38, .61)
                - 10.6f * Change(age, .61, .84) + 1.6f * Change(age, .84, 1.05);
        }

        private static float Change(double age, double start, double end)
        {
            return ChibiMotion.Ease((age - start) / (end - start));
        }
    }
}
