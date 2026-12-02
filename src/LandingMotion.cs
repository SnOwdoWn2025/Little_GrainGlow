using System;

namespace SuiGuang
{
    internal struct LandingSample
    {
        internal float OffsetY, Grounding, Compression, Stretch;
    }

    internal static class LandingMotion
    {
        internal const float DropDistance = 27f;
        internal const double Duration = .94;

        private const double Gravity = 1200;
        private const double ImpactTime = .089;
        private const double SecondImpactTime = .073;

        internal static LandingSample At(double age, float distance)
        {
            double elapsed = Math.Max(0, age);
            double fall = distance < 0 ? .16 : Math.Max(.062, Math.Min(.32, Math.Sqrt(2 * distance / Gravity)));
            if (elapsed < fall)
            {
                double phase = elapsed / fall;
                float growth = distance < 0 ? ChibiMotion.Ease(phase) : (float)(phase * phase);
                return new LandingSample {
                    OffsetY = -distance * (1 - growth),
                    Grounding = ChibiMotion.Ease(phase),
                    Stretch = Math.Min(1, Math.Abs(distance) / 25) * (float)Math.Sin(Math.PI * phase) * .70f
                };
            }

            elapsed -= fall;
            float force = .64f + .36f * Math.Min(1, Math.Abs(distance) / DropDistance);
            if (elapsed < ImpactTime) return Impact(elapsed / ImpactTime, force);

            elapsed -= ImpactTime;
            double height = 4.7 + 3.9 * Math.Min(1, Math.Abs(distance) / DropDistance);
            double flight = Math.Sqrt(8 * height / Gravity);
            if (elapsed < flight) return Bounce(elapsed / flight, height);

            elapsed -= flight;
            if (elapsed < SecondImpactTime) return Impact(elapsed / SecondImpactTime, force * .40f);

            elapsed -= SecondImpactTime;
            height *= .21;
            flight = Math.Sqrt(8 * height / Gravity);
            return elapsed < flight ? Bounce(elapsed / flight, height) : new LandingSample { Grounding = 1 };
        }

        internal static LandingSample TowardSwing(double age, float distance)
        {
            return new LandingSample {
                OffsetY = -distance * (1 - ChibiMotion.Ease(age / .66)),
                Grounding = ChibiMotion.Ease(age / .31)
            };
        }

        private static LandingSample Impact(double phase, float force)
        {
            return new LandingSample { Grounding = 1, Compression = force * (float)Math.Sin(Math.PI * phase) };
        }

        private static LandingSample Bounce(double phase, double height)
        {
            double arc = 4 * phase * (1 - phase);
            return new LandingSample { Grounding = 1, OffsetY = -(float)(height * arc), Stretch = (float)(.33 * arc) };
        }
    }
}
