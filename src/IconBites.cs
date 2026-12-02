namespace SuiGuang
{
    internal sealed class IconBites
    {
        internal const int Total = 3;
        internal const double Contact = .34;
        private static readonly double[] Durations = { .99, .80, 1.55 };

        private int requested, completed;
        private double age;

        internal void Queue()
        {
            if (requested < Total) requested++;
        }

        internal bool Advance(double elapsed)
        {
            if (completed >= requested) return completed == Total;
            age += elapsed;
            while (completed < requested)
            {
                double duration = Durations[completed];
                if (age < duration) return false;
                age -= duration;
                completed++;
            }
            age = 0;
            return completed == Total;
        }

        internal IconBiteFrame Frame
        {
            get
            {
                if (completed >= requested) return new IconBiteFrame { Age = -1, Taken = completed };
                // Keep the landmarks in the gesture aligned while giving each bite its own pace.
                double motionAge = age * (completed == Total - 1 ? 1.48 : .86) / Durations[completed];
                return new IconBiteFrame {
                    Age = motionAge, Index = completed, Taken = completed + (motionAge >= Contact ? 1 : 0)
                };
            }
        }

        internal void Reset()
        {
            requested = completed = 0;
            age = 0;
        }
    }

    internal struct IconBiteFrame
    {
        internal int Taken, Index;
        internal double Age;

        internal float Raise
        {
            get { return ChibiMotion.Ease((Age - .11) / .23) * (1 - ChibiMotion.Ease((Age - IconBites.Contact - .02) / .21)); }
        }

        internal float MouthOpen
        {
            get { return ChibiMotion.Envelope(Age - .035, IconBites.Contact - .035, .12, .07); }
        }

        internal float Chew
        {
            get { return ChibiMotion.Envelope(Age - IconBites.Contact, .48, .05, .12); }
        }

        internal float ChewBeat
        {
            get
            {
                double elapsed = Age - IconBites.Contact;
                float first = ChibiMotion.Envelope(elapsed - .035, .17, .05, .11);
                float second = ChibiMotion.Envelope(elapsed - (Index == 1 ? .20 : .24), .155, .044, .105);
                return System.Math.Min(1f, first + (Index == 2 ? .48f : .74f) * second);
            }
        }

        internal float Swallow
        {
            get { return Taken == IconBites.Total ? ChibiMotion.Envelope(Age - .85, .23, .09, .12) : 0; }
        }

        internal float Smile
        {
            get { return Taken == IconBites.Total ? ChibiMotion.Envelope(Age - 1.12, .34, .10, .14) : 0; }
        }

        internal float EatingFace
        {
            get
            {
                if (Taken == IconBites.Total) return 1 - ChibiMotion.Ease((Age - 1.04) / .17);
                if (Age < .65) return 1;
                float savor = ChibiMotion.Envelope(Age - .65, .20, .07, .09);
                return 1 - (Index == 0 ? .91f : .71f) * savor;
            }
        }

        internal float LookAtFood
        {
            get { return (.21f + .79f * ChibiMotion.Envelope(Age, .86, .16, .20)) * EatingFace; }
        }

        internal float Delight
        {
            get
            {
                float expect = ChibiMotion.Envelope(Age - .012, .28, .08, .15);
                return (.48f + .52f * System.Math.Max(expect, .72f * Chew)) * (1 - Swallow) * EatingFace;
            }
        }

        internal float Hold
        {
            get { return Taken == IconBites.Total ? 1 - ChibiMotion.Ease((Age - 1.18) / .30) : 1; }
        }
    }
}
