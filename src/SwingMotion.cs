using System;

namespace SuiGuang
{
    internal sealed class SwingMotion
    {
        internal const double RestSpeed = 1.9;
        internal const float RestAngle = 6.3f;
        private const float MaximumAngle = 55f;
        private const float ClickBoost = 24f;
        private const double RampSeconds = .23;
        private const double DecaySeconds = 5.8;
        private const double FullTurn = 2 * Math.PI;

        private double requestedBoost;

        internal double Phase { get; private set; }
        internal double Boost { get; private set; }
        internal float Activity { get; private set; }

        internal SwingMotion()
        {
            Activity = 1f;
        }

        internal void Push()
        {
            requestedBoost = Math.Min(MaximumAngle - RestAngle, Math.Max(requestedBoost, Boost) + ClickBoost);
        }

        internal void SeedFromDrag(float dragAngle)
        {
            float magnitude = Math.Min(18f, Math.Abs(dragAngle) * .72f);
            if (magnitude < 2.2f) return;
            Phase = dragAngle >= 0 ? Math.PI * .35 : Math.PI * 1.35;
            requestedBoost = Math.Max(requestedBoost, magnitude);
            Boost = Math.Max(Boost, magnitude * .55);
        }

        internal void Advance(double elapsed, double restFactor, bool hungry = false)
        {
            if (hungry)
            {
                requestedBoost = 0;
                Boost *= Math.Exp(-elapsed / .45);
                Activity = (float)Math.Max(0.0, Activity - elapsed * 1.45);
                if (Activity > .005f || Boost > .05)
                    Phase = (Phase + RestSpeed * restFactor * Math.Max(.25, Activity) * elapsed) % FullTurn;
                return;
            }
            Activity = (float)Math.Min(1.0, Activity + elapsed * 1.45);
            requestedBoost *= Math.Exp(-elapsed / DecaySeconds);
            Boost += (requestedBoost - Boost) * (1 - Math.Exp(-elapsed / RampSeconds));
            // Subtle gravity feel: slightly brisker through the bottom, brief floaty hangtime near high crests.
            double ampNorm = Math.Min(1.0, Boost / (MaximumAngle - RestAngle));
            double gravityMod = 1.0 + .16 * ampNorm * Math.Cos(2 * Phase);
            Phase = (Phase + RestSpeed * restFactor * gravityMod * elapsed) % FullTurn;
        }

        internal void Reset()
        {
            Phase = requestedBoost = Boost = 0;
            Activity = 1f;
        }

        internal void SettleQuietly()
        {
            Phase = requestedBoost = Boost = 0;
            Activity = 0f;
        }
    }
}
