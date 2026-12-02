using System;

namespace SuiGuang
{
    internal sealed class NightSleep
    {
        private static readonly TimeSpan Bedtime = new TimeSpan(23, 30, 0);
        private static readonly TimeSpan Morning = new TimeSpan(7, 0, 0);
        private const double AwakeSeconds = 90;
        internal const double LieDownSeconds = 2.38;
        internal const double GetUpSeconds = 2.17;
        private double awakeUntil;
        private double motionTime;
        private float startAmount;
        private bool goingToSleep;
        private NightPose startPose;

        internal float Amount { get; private set; }
        internal double Time { get; private set; }
        internal NightPose Pose { get; private set; }

        internal static bool IsNight(DateTime localTime)
        {
            TimeSpan time = localTime.TimeOfDay;
            return time >= Bedtime || time < Morning;
        }

        internal bool ReadyToSleep(double now) { return now >= awakeUntil; }

        internal void Wake(double now)
        {
            awakeUntil = now + AwakeSeconds;
        }

        internal void Advance(bool sleeping, double elapsed)
        {
            if (sleeping != goingToSleep)
            {
                goingToSleep = sleeping;
                startPose = Pose;
                startAmount = Amount;
                motionTime = 0;
            }
            if ((goingToSleep && Amount < 1) || (!goingToSleep && Amount > 0))
            {
                motionTime += elapsed;
                double duration = goingToSleep ? Math.Max(.34, (1 - startAmount) * LieDownSeconds)
                    : Math.Max(.38, Math.Sqrt(startAmount) * GetUpSeconds);
                float progress = (float)Math.Min(1, motionTime / duration);
                Pose = goingToSleep ? NightPose.LieDown(startPose, progress) : NightPose.GetUp(startPose, progress);
                Amount = goingToSleep ? startAmount + (1 - startAmount) * progress : startAmount * (1 - progress);
            }
            Time = Amount > 0 ? Time + elapsed : 0;
        }
    }
}
