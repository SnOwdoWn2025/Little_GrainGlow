using System;

namespace SuiGuang
{
    internal enum FocusPhase { Off, Focus, Break }

    internal sealed class FocusTimer
    {
        internal const int MinFocusMinutes = 1;
        internal const int MaxFocusMinutes = 12 * 60;
        private const int BreakMinutes = 5;
        private DateTime deadline;
        private TimeSpan? pausedRemaining;

        internal FocusPhase Phase { get; private set; }
        internal TimeSpan TotalDuration { get; private set; }
        internal bool Paused { get { return pausedRemaining.HasValue; } }

        internal void Start(int focusMinutes, DateTime now)
        {
            if (focusMinutes < MinFocusMinutes || focusMinutes > MaxFocusMinutes)
                throw new ArgumentOutOfRangeException("focusMinutes");
            TotalDuration = TimeSpan.FromMinutes(focusMinutes);
            deadline = now.Add(TotalDuration);
            Phase = FocusPhase.Focus;
            pausedRemaining = null;
        }

        internal void TogglePause(DateTime now)
        {
            if (Phase == FocusPhase.Off) return;
            if (Paused)
            {
                deadline = now.Add(pausedRemaining.Value);
                pausedRemaining = null;
            }
            else if (now < deadline)
            {
                pausedRemaining = deadline - now;
            }
        }

        internal void Stop()
        {
            Phase = FocusPhase.Off;
            TotalDuration = TimeSpan.Zero;
            pausedRemaining = null;
        }

        internal FocusPhase Advance(DateTime now)
        {
            if (Phase == FocusPhase.Off || Paused || now < deadline) return FocusPhase.Off;

            FocusPhase ended = Phase;
            if (ended == FocusPhase.Focus)
            {
                // After a late wake, give the user a full break from this reminder.
                TotalDuration = TimeSpan.FromMinutes(BreakMinutes);
                deadline = now.Add(TotalDuration);
                Phase = FocusPhase.Break;
            }
            else
            {
                Stop();
            }
            return ended;
        }

        internal TimeSpan Remaining(DateTime now)
        {
            if (Phase == FocusPhase.Off) return TimeSpan.Zero;
            if (Paused) return pausedRemaining.Value;
            return now < deadline ? deadline - now : TimeSpan.Zero;
        }

        internal float Progress(DateTime now)
        {
            if (Phase == FocusPhase.Off || TotalDuration.TotalSeconds <= 0) return 0f;
            double remaining = Remaining(now).TotalSeconds;
            double elapsed = Math.Max(0, TotalDuration.TotalSeconds - remaining);
            return (float)Math.Max(0, Math.Min(1, elapsed / TotalDuration.TotalSeconds));
        }

        internal static string FormatDuration(int totalMinutes)
        {
            int hours = totalMinutes / 60;
            int mins = totalMinutes % 60;
            if (hours <= 0) return mins + " 分钟";
            if (mins == 0) return hours + " 小时";
            return hours + " 小时 " + mins + " 分钟";
        }
    }
}
