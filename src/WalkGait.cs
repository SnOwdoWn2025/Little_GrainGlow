using System;

namespace SuiGuang
{
    internal struct WalkFoot
    {
        internal float X, Y, Pitch;
    }

    internal struct WalkSample
    {
        internal float HipLift, HipLean, ArmSwing, StepBounce;
        internal WalkFoot Far, Near;
    }

    internal static class WalkGait
    {
        internal const float StepLength = 21f;
        internal const float TravelSpeed = 48f;
        internal const double Stance = .58;
        internal const double NeutralPhase = Stance * Math.PI;

        private const double CycleLength = 2 * StepLength;
        private const double HalfStride = Stance * StepLength;
        private const double HeelDown = -6;
        private const double ToeDown = 10;

        internal static WalkSample At(float distance, float strength)
        {
            double cycle = distance / CycleLength;
            double nearPhase = Fraction(cycle);
            double farPhase = Fraction(cycle + .5);
            float weight = Math.Max(0, Math.Min(1, strength));

            // Inverted-pendulum vertical bob: lowest at wide stride contact, highest at mid-stance passing.
            double bobPhase = 4 * Math.PI * (nearPhase - Stance * .5 + .25);
            double stridePhase = 2 * Math.PI * nearPhase;
            float lift = (float)(1 - Math.Cos(bobPhase));

            return new WalkSample {
                Near = Foot(nearPhase, weight),
                Far = Foot(farPhase, weight),
                HipLift = weight * 1.9f * lift,
                HipLean = weight * (float)(1.5 + 1.85 * Math.Sin(stridePhase)),
                ArmSwing = -weight * (float)Math.Cos(stridePhase),
                StepBounce = weight * (float)Math.Sin(bobPhase)
            };
        }

        private static WalkFoot Foot(double phase, float strength)
        {
            double x, y, pitch;
            if (phase < Stance)
            {
                // On the floor, adding the pelvis's forward travel cancels this motion exactly.
                x = HalfStride - CycleLength * phase;
                y = 0;
                pitch = HeelDown * (1 - Ease(phase / .14)) + ToeDown * Ease((phase - .40) / .18);
            }
            else
            {
                double swing = (phase - Stance) / (1 - Stance);
                double tangent = -CycleLength * (1 - Stance);
                double mid = Ease(swing);
                // Match the stance velocity at toe-off and at the following heel strike.
                x = -HalfStride + 2 * HalfStride * mid + tangent * swing * (1 - swing) * (1 - 2 * swing);
                double arc = Math.Sin(Math.PI * swing);
                y = -5.5 * Math.Pow(Math.Max(0, arc), 1.15);
                pitch = ToeDown * (1 - Ease(swing / .36)) + HeelDown * Ease((swing - .52) / .48);
            }

            return new WalkFoot {
                X = (float)(strength * x),
                Y = (float)(strength * y),
                Pitch = (float)(strength * pitch)
            };
        }

        private static double Ease(double value)
        {
            double t = Math.Max(0, Math.Min(1, value));
            return t * t * (3 - 2 * t);
        }

        private static double Fraction(double value) { return value - Math.Floor(value); }
    }
}
