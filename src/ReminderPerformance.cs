using System;

namespace SuiGuang
{
    internal struct ReminderPerformance
    {
        internal float HeadAngle, HeadDrop, HairShift, HairLift, Breath, ArmAngle, SignAngle;
        internal float LookX, LookY, EyeOpen, BrowLift, Smile, Blink;

        internal static ReminderPerformance At(double age, double retreatAt, float reveal, float retreat)
        {
            double waveAge = age - .68;
            float wave = ChibiMotion.Envelope(waveAge, 1.27, .19, .34) * (float)Math.Sin(waveAge * 9.6);
            float hairWave = ChibiMotion.Envelope(waveAge - .12, 1.25, .20, .34) * (float)Math.Sin((waveAge - .12) * 9.6);
            // Gentle playful second nudge on longer reminders so she stays lively while the user reads.
            double secondWaveAge = age - 4.05;
            float hasSecond = retreatAt > 5.75 ? 1f : 0f;
            float wave2 = hasSecond * .48f * ChibiMotion.Envelope(secondWaveAge, 1.05, .20, .36) * (float)Math.Sin(secondWaveAge * 8.2);
            float hairWave2 = hasSecond * .48f * ChibiMotion.Envelope(secondWaveAge - .12, 1.05, .22, .36) * (float)Math.Sin((secondWaveAge - .12) * 8.2);
            float totalWave = wave + wave2;
            float totalHairWave = hairWave + hairWave2;

            float notice = ChibiMotion.Envelope(age - .44, .67, .18, .28);
            float follow = ChibiMotion.Envelope(age - .83, 1.03, .28, .37)
                + hasSecond * .52f * ChibiMotion.Envelope(age - 4.10, .92, .24, .34);
            float hello = ChibiMotion.Envelope(age - .70, 1.67, .26, .49);
            float lastSmile = ChibiMotion.Envelope(age - 3.32, Math.Max(1.22, retreatAt - 3.55), .36, .58);
            float preRetreat = ChibiMotion.Pulse(age, retreatAt - .22, .26);
            float breath = reveal * (float)Math.Sin((age - .4) * 2.35);
            float relax = 1 - .82f * retreat;

            float blink = BlinkAt(age - 2.34);
            if (retreatAt > 5.5) blink = Math.Max(blink, BlinkAt(age - 5.20));
            if (retreatAt > 7.6) blink = Math.Max(blink, BlinkAt(age - 7.70));

            return new ReminderPerformance {
                HeadAngle = 1.65f * follow - 1.35f * notice + .62f * totalWave - .34f * breath - 1.1f * preRetreat,
                HeadDrop = 10 * (1 - reveal) - 7.5f * notice + 4.6f * hello + 2.8f * breath + 5.5f * preRetreat,
                HairShift = 13 * totalHairWave - 7 * notice + 4.2f * breath,
                HairLift = -12 * totalHairWave + 11 * (1 - reveal) - 4.2f * breath,
                Breath = 5.3f * breath - 2.4f * totalWave,
                ArmAngle = (-3.4f * ChibiMotion.Ease((age - .35) / .50) + 8.4f * totalWave + 1.04f * breath) * relax,
                SignAngle = 7.4f * totalWave + 5 * (1 - reveal) + .91f * breath,
                LookX = 20 * follow - 3.7f * notice + 3.1f * breath,
                LookY = 10 * (1 - reveal) - 9 * notice + 4 * follow + 8 * retreat,
                EyeOpen = .14f * notice - .11f * hello,
                BrowLift = 7.5f * notice - 2 * follow,
                Smile = (.20f * reveal + .78f * hello + .35f * lastSmile) * relax,
                Blink = blink
            };
        }

        private static float BlinkAt(double age)
        {
            return ChibiMotion.Envelope(age, .19, .077, .096);
        }
    }
}
