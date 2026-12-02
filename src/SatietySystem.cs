using System;
using System.Drawing;

namespace SuiGuang
{
    internal sealed class SatietySystem
    {
        internal const int MaxSatiety = 100;
        internal const int DefaultSatiety = 85;
        internal const int HungryThreshold = 30;
        internal const int FileEatGain = 5;
        internal const int CandyEatGain = 3;
        internal const double DecayIntervalSeconds = 360.0; // Every 6 minutes deducts 1 satiety point.

        private double decayAccumulator;

        internal int Value { get; private set; }
        internal bool IsHungry { get { return Value < HungryThreshold; } }
        internal double SecondsUntilNextDecay { get { return Math.Max(0, DecayIntervalSeconds - decayAccumulator); } }

        internal SatietySystem(int initialValue)
        {
            Value = Clamp(initialValue);
        }

        internal bool Advance(double elapsedSeconds)
        {
            if (elapsedSeconds <= 0) return false;
            decayAccumulator += elapsedSeconds;
            if (decayAccumulator < DecayIntervalSeconds) return false;

            int drops = (int)(decayAccumulator / DecayIntervalSeconds);
            decayAccumulator -= drops * DecayIntervalSeconds;
            int next = Math.Max(0, Value - drops);
            if (next == Value) return false;
            Value = next;
            return true;
        }

        internal int Feed(int gain)
        {
            int before = Value;
            Value = Clamp(Value + Math.Max(0, gain));
            return Value - before;
        }

        internal static int Clamp(int value)
        {
            return Math.Max(0, Math.Min(MaxSatiety, value));
        }

        internal static string StatusLabel(int value)
        {
            if (value >= 80) return "元气满满";
            if (value >= 50) return "状态不错";
            if (value >= HungryThreshold) return "微微饿了";
            return "饥肠辘辘";
        }

        internal static Color StatusColor(int value)
        {
            if (value >= 80) return Color.FromArgb(62, 152, 108);
            if (value >= 50) return Color.FromArgb(56, 134, 190);
            if (value >= HungryThreshold) return Color.FromArgb(218, 148, 42);
            return Color.FromArgb(214, 78, 92);
        }
    }
}
