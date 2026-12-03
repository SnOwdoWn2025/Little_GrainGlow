using System;
using System.Drawing;

namespace SuiGuang
{
    internal enum Pose { Idle, Pat, Cheer, Pout, Dragged, Walking, Treat, Land, LookAround, Stretch, Yawn, Shy, Wave, HugIcon, SnackJoy, CandyRefusal, EatFood, HungryIdle, BegFood }

    internal enum EdgeDock { None, Left, Right, Top, Bottom }

    internal struct PetFrame
    {
        internal Pose Pose;
        internal EdgeDock Dock;
        internal double Time, PoseTime, DockTime, SwingPhase, QuietTime, CompanionTapTime, SeatTime, PageTurnTime, StudyTime;
        internal double SleepTime, ModeGuardTime, SwingRubTime;
        internal double SpeechAge, SpeechDuration;
        internal bool Still, ClipToDockArea, FocusPaused, FocusBreak, Hungry;
        internal string Speech, Status;
        internal float DragLean, DragHair, DragLegs, DragTuck, WalkStrength, StepPhase, WalkOffset, DockWeight;
        internal float VisibleLeft, VisibleRight;
        internal float SwingBoost, SwingCalm, FocusProgress;
        internal float LookX, LookY;
        internal float SleepAmount;
        internal NightPose? BedPose;
        internal RectangleF DockClip;
        internal Image HeldIcon;
        internal IconBiteFrame IconBite;
        internal float QuietWeight, StudyWeight;
        internal LandingSample Landing;
        internal PointF Grip;
        internal int Facing, ActionVariant, ModeGuardKind;
        internal FoodKind EatingFood;
        internal int EatingFoodIndex;

        internal FoodItem ResolvedFood()
        {
            return EatingFoodIndex > 0 ? FoodCatalog.GetByIndex(EatingFoodIndex) : FoodCatalog.Get(EatingFood);
        }
    }

    internal struct ChibiMotion
    {
        internal const double SnackJoyDuration = 1.24;
        internal float Lift, Tilt, StretchX, StretchY, Blink, HairMotion, LegLag, HandMotion, HandLift, SleeveMotion, LegCurl, HeadSlide;
        internal RefusalMotion Refusal;
        internal float WriteX, WriteY, IconLift;
        internal float SmileMouth, SmileSquint;
        internal float FoodGaze, FoodCheeks, FoodNod;
        internal float FoodHandX, FoodHandY, FoodHandCenterX, FoodHandCenterY;
        internal float FaceBlink, LookX, LookY, EyeOpen, ShyBlush, SwingSpeed;

        internal static ChibiMotion At(PetFrame frame)
        {
            double age = Math.Max(0, frame.PoseTime);
            double breathe = frame.Still ? 0 : Math.Sin(frame.Time * 2.48) + .16 * Math.Sin(frame.Time * 4.96 - .35);
            ChibiMotion motion = new ChibiMotion {
                Tilt = frame.Still ? 0 : (float)(1.15 * Math.Sin(frame.Time * 1.68) + .26 * Math.Sin(frame.Time * 3.15 + .55)),
                StretchX = 1 - .008f * (float)breathe,
                StretchY = 1 + .011f * (float)breathe,
                Blink = frame.Still ? 0 : Blinking(frame.Time),
                HairMotion = frame.Still ? 0 : (float)(1.65 * Math.Sin(frame.Time * 1.68 - .56) + .48 * Math.Sin(frame.Time * 3.36 - .92)),
                SleeveMotion = frame.Still ? 0 : (float)(.42 * Math.Sin(frame.Time * 2.48 - .45)),
                LookX = frame.LookX,
                LookY = frame.LookY
            };
            if (!frame.Still && frame.Pose == Pose.Idle && frame.Dock == EdgeDock.None)
            {
                motion.Tilt += 1.35f * frame.LookX;
                motion.HairMotion -= .75f * frame.LookX;
                if (frame.Hungry)
                {
                    // Gentle low-energy posture between hungry tummy-rumble actions.
                    float weary = (float)Math.Sin(frame.Time * 1.45);
                    motion.Tilt = motion.Tilt * .45f + 2.4f + .85f * weary;
                    motion.StretchY -= .015f - .004f * weary;
                    motion.StretchX += .010f;
                    motion.LookY = Math.Min(.4f, motion.LookY + .16f);
                }
            }

            switch (frame.Pose)
            {
                case Pose.Walking:
                    double phase = WalkPhase(frame);
                    // In local right-facing walk space, hair trails behind (-X) and bounces on each step.
                    motion.HairMotion = (float)((-2.6 + 3.2 * Math.Sin(2 * phase - .85)) * frame.WalkStrength)
                        + motion.HairMotion * (1 - frame.WalkStrength);
                    motion.FaceBlink = Blinking(frame.Time) * frame.WalkStrength;
                    motion.LookX *= .35f;
                    motion.LookY *= .35f;
                    break;
                case Pose.Dragged:
                case Pose.Land:
                    float suspended = 1 - frame.Landing.Grounding;
                    float held = Ease(frame.DragTuck) * suspended;
                    float dangleKick = held * (float)Math.Sin(age * 7.4) * (.9f + .16f * Math.Min(14f, Math.Abs(frame.DragLean)));
                    float startle = held * Math.Min(1f, Envelope(age, .70, .06, .35) * .65f + Math.Abs(frame.DragLean) / 28f);
                    motion.Tilt = frame.DragLean * (1 - .87f * frame.Landing.Grounding) + motion.Tilt * (1 - held);
                    motion.HairMotion = frame.DragHair * (1 - .55f * frame.Landing.Grounding) + motion.HairMotion * (1 - held);
                    motion.HairMotion += (2.8f * frame.Landing.Compression - 1.5f * frame.Landing.Stretch) *
                        (frame.DragLean >= 0 ? 1f : -1f);
                    motion.LegLag = (frame.DragLegs + dangleKick) * suspended;
                    motion.LegCurl = (8.1f * frame.DragTuck + .75f * (float)Math.Sin(age * 7.4 + .9) * held) * suspended;
                    motion.SleeveMotion = .24f * frame.DragLegs * suspended;
                    motion.Blink *= 1 - held;
                    motion.EyeOpen = .38f * startle;
                    motion.LookX *= 1 - .65f * startle;
                    motion.LookY = motion.LookY * (1 - held) - .25f * held;
                    motion.StretchX += .096f * frame.Landing.Compression - .017f * frame.Landing.Stretch;
                    motion.StretchY += .029f * frame.Landing.Stretch - .126f * frame.Landing.Compression;
                    break;
                case Pose.Cheer:
                    float crouch = Pulse(age, .0, .21) + .78f * Pulse(age, .88, .28);
                    float hop = Parabola(age, .17, .74);
                    motion.Lift = 42 * hop;
                    motion.StretchX += .068f * crouch - .022f * hop;
                    motion.StretchY += -.092f * crouch + .032f * hop;
                    motion.Tilt = (float)(3.5 * Math.Sin(age * 6.5)) * hop;
                    motion.HairMotion += 4.6f * (float)Math.Sin((age - .16) * 8.4) * (hop + .7f * crouch);
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.Pout:
                    float stompLeft = Pulse(age, .10, .29);
                    float stompRight = Pulse(age, .48, .29);
                    float impact = Pulse(age, .32, .16) + Pulse(age, .70, .18);
                    float tremor = (float)Math.Sin(age * 38) * impact;
                    motion.Lift = 5.6f * Math.Max(stompLeft, stompRight);
                    motion.StretchX += .046f * impact;
                    motion.StretchY -= .062f * impact;
                    motion.Tilt = 5.4f * (stompLeft - stompRight) + .75f * tremor;
                    motion.HairMotion -= 3.4f * (stompLeft - stompRight) - .8f * tremor;
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.Pat:
                    ApplyPatMotion(ref motion, age, frame.ActionVariant);
                    break;
                case Pose.Treat:
                    ApplyTreatMotion(ref motion, age, frame.ActionVariant);
                    break;
                case Pose.CandyRefusal:
                    float steady = Envelope(age, RefusalMotion.Duration, .12, .24);
                    motion.Refusal = RefusalMotion.At(age);
                    motion.Tilt = motion.Tilt * (1 - steady) - .095f * motion.Refusal.Yaw;
                    motion.StretchX += (1 - motion.StretchX) * .83f * steady;
                    motion.StretchY += (1 - motion.StretchY) * .83f * steady;
                    motion.HairMotion = motion.HairMotion * (1 - steady) - .20f * motion.Refusal.HairLag;
                    motion.Blink *= 1 - Envelope(age, RefusalMotion.Duration, .065, .23);
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.LookAround:
                    float peek = Envelope(age, 2.1, .32, .36);
                    float glance = (float)Math.Sin(age * 3.4 - .30) * peek;
                    motion.Tilt += (-2.2f + 4.4f * glance) * peek;
                    motion.HeadSlide = (-2.4f + 3.2f * glance) * peek;
                    motion.HairMotion -= 3.5f * (float)Math.Sin(age * 3.4 - .95) * peek;
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.Stretch:
                    float reachUp = Envelope(age, 1.38, .44, .34);
                    float exhale = Pulse(age, 1.24, .62);
                    float quiver = (float)Math.Sin(age * 24) * Envelope(age - .42, .62, .18, .22);
                    motion.Lift += 3.6f * reachUp;
                    motion.StretchY += (.058f + .007f * quiver) * reachUp - .026f * exhale;
                    motion.StretchX += -.028f * reachUp + .018f * exhale;
                    motion.Tilt += (-3.1f + .55f * quiver) * reachUp + 1.1f * exhale;
                    motion.HairMotion += 4.5f * reachUp - 1.5f * exhale;
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.Yawn:
                    float yawn = Envelope(age, 1.85, .32, .44);
                    float inhale = Pulse(age, .14, .76);
                    float sigh = Pulse(age, .82, .88);
                    motion.StretchY += .026f * inhale - .036f * sigh;
                    motion.StretchX += -.012f * inhale + .018f * sigh;
                    motion.Tilt += (3.8f * yawn + 1.3f * sigh);
                    motion.HairMotion += 2.8f * yawn;
                    motion.Blink = Math.Max(motion.Blink, yawn);
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.Shy:
                    float shy = Envelope(age, 1.45, .24, .36);
                    float fidget = (float)Math.Sin(age * 5.4) * shy;
                    motion.Tilt += (4.8f + 1.7f * fidget) * shy;
                    motion.StretchY -= (.028f + .006f * (float)Math.Abs(fidget)) * shy;
                    motion.StretchX += .014f * shy;
                    motion.HairMotion -= (3.6f + 1.2f * fidget) * shy;
                    motion.ShyBlush = shy * (.72f + .28f * (float)Math.Sin(age * 6.8));
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.Wave:
                    float wave = Envelope(age, 1.45, .24, .38);
                    float turn = (float)Math.Sin(age * 14.0);
                    motion.Tilt += (2.1f + 1.95f * turn) * wave;
                    motion.Lift += 2.8f * (float)(1 + Math.Sin(age * 9.7)) * wave;
                    motion.HairMotion -= (3.2f + 1.25f * turn) * wave;
                    motion.HandMotion = 5.4f * turn * wave;
                    motion.HandLift = 3.2f * (1 - turn * turn) * wave;
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.HugIcon:
                    float hug = Ease(age / .39) * frame.IconBite.Hold;
                    float raise = frame.IconBite.Raise * hug;
                    float munch = frame.IconBite.ChewBeat * hug;
                    float swallow = frame.IconBite.Swallow * hug;
                    motion.FoodGaze = frame.IconBite.LookAtFood * Ease(age / .39);
                    motion.FoodCheeks = munch;
                    int biteIndex = frame.IconBite.Index;
                    float contentment = frame.IconBite.Delight;
                    motion.FoodNod = 1.65f * motion.FoodGaze + (2.35f + 2.15f * biteIndex) * raise
                        + .8f * munch - 1.3f * swallow;
                    motion.SmileMouth = .42f * frame.IconBite.Smile;
                    motion.SmileSquint = .13f * Ease((frame.IconBite.Smile - .22f) / .78f) + .18f * contentment * munch;
                    if (frame.IconBite.Age < 0)
                    {
                        motion.FaceBlink = Blinking(frame.Time);
                        motion.LookX *= .45f;
                        motion.LookY = Math.Min(.35f, motion.LookY * .45f + .20f);
                    }
                    else
                    {
                        motion.LookX = motion.LookY = 0;
                        motion.ShyBlush = .52f * Math.Max(contentment * munch, frame.IconBite.Smile);
                    }
                    motion.Tilt += 3.1f * hug * (float)Math.Sin(age * 1.7);
                    motion.HairMotion -= 2.6f * hug * (float)Math.Sin(age * 1.7 - .42);
                    motion.Lift += 2f * hug * (float)Math.Sin(age * 2.1);
                    motion.IconLift = (19f + 2.6f * biteIndex) * raise;
                    motion.Tilt += .75f * motion.FoodGaze + (biteIndex == 1 ? -1.45f : 2.45f) * raise
                        + (biteIndex == 1 ? -1.15f : .95f) * munch - 3.2f * swallow;
                    motion.Lift += 6f * swallow - 2.1f * raise - 1.5f * munch;
                    motion.StretchX += .017f * munch;
                    motion.StretchY -= .024f * munch;
                    motion.HairMotion += 1.7f * munch;
                    break;
                case Pose.SnackJoy:
                    float gather = Pulse(age, .02, .26);
                    float jump = Parabola(age, .24, .48);
                    float landSettle = Pulse(age, .71, .22);
                    float tuck = Envelope(age, .99, .24, .26);
                    motion.SmileMouth = .58f * Envelope(age - .08, .92, .20, .30);
                    motion.SmileSquint = .22f * Envelope(age - .20, .72, .20, .27);
                    motion.ShyBlush = .62f * Envelope(age - .12, .85, .20, .30);
                    motion.Lift += 19f * jump - 2.2f * gather;
                    motion.StretchY += .032f * jump - .050f * gather - .042f * landSettle;
                    motion.StretchX += .032f * gather + .024f * landSettle;
                    motion.Tilt += 3.3f * Pulse(age, .18, .72);
                    motion.IconLift = 15 * tuck;
                    motion.SleeveMotion += 5 * tuck;
                    motion.HairMotion -= 3.1f * Pulse(age, .33, .55);
                    motion.LookX = motion.LookY = 0;
                    break;
                case Pose.EatFood:
                    ApplyEatFoodMotion(ref motion, age, frame.ResolvedFood());
                    break;
                case Pose.HungryIdle:
                    ApplyHungryIdleMotion(ref motion, age);
                    break;
                case Pose.BegFood:
                    ApplyBegFoodMotion(ref motion, age, frame.ActionVariant);
                    break;
            }

            float quiet = Ease(frame.QuietWeight);
            if (quiet > 0 && frame.Pose == Pose.Idle && frame.ModeGuardKind == 0)
            {
                float breath = (float)Math.Sin(frame.QuietTime * 1.48);
                float doze = Envelope(frame.QuietTime % 11, 5.1, 1.65, 1.25);
                float nod = Pulse(frame.CompanionTapTime, 0, .85);
                // Natural crisp reading blinks (avoid freezing eyelids half-open for 5s while reading).
                float quietBlink = Math.Max(Blinking(frame.QuietTime + .4), .96f * nod);
                motion.Blink += (Math.Max(doze, .96f * nod) - motion.Blink) * quiet;
                motion.FaceBlink = Math.Max(motion.FaceBlink, quietBlink * quiet);
                motion.StretchY += (.0055f * breath - .020f * doze - .031f * nod) * quiet;
                motion.StretchX += (.008f * doze + .011f * nod) * quiet;
                motion.Tilt += (2.8f * doze + 2.3f * nod) * quiet;
                motion.HairMotion += .95f * breath * quiet;
            }

            if (frame.ModeGuardKind != 0 && frame.ModeGuardTime >= 0)
                ApplyModeGuard(ref motion, frame.ModeGuardKind, frame.ModeGuardTime);

            return motion;
        }

        internal const double PatClassicDuration = 1.12;
        internal const double PatShyDuration = 1.55;
        internal const double PatJoyDuration = 1.55;
        internal const double PatCozyDuration = 1.65;

        internal const double TreatClassicDuration = 1.22;
        internal const double TreatCatchDuration = 1.65;
        internal const double TreatMunchDuration = 1.85;
        internal const double TreatStarDuration = 1.60;

        internal const double QuietShushDuration = 2.10;
        internal const double FocusAngryDuration = 2.15;
        internal const double HungryIdleDuration = 2.35;
        internal const double SwingRubDuration = 2.05;
        internal const double BegRubDuration = 1.95;
        internal const double BegReachDuration = 1.80;
        internal const double BegDroopDuration = 2.05;

        internal static double BegFoodDuration(int variant)
        {
            switch (variant)
            {
                case 1: return BegReachDuration;
                case 2: return BegDroopDuration;
                default: return BegRubDuration;
            }
        }

        internal static double PatDuration(int variant)
        {
            switch (variant)
            {
                case 1: return PatShyDuration;
                case 2: return PatJoyDuration;
                case 3: return PatCozyDuration;
                default: return PatClassicDuration;
            }
        }

        internal static double TreatDuration(int variant)
        {
            switch (variant)
            {
                case 1: return TreatCatchDuration;
                case 2: return TreatMunchDuration;
                case 3: return TreatStarDuration;
                default: return TreatClassicDuration;
            }
        }

        private static void ApplyPatMotion(ref ChibiMotion motion, double age, int variant)
        {
            motion.LookX = motion.LookY = 0;
            switch (variant)
            {
                case 1: // Bashful cheek-cup wiggle under headpat
                {
                    float env = Envelope(age, PatShyDuration, .20, .34);
                    float press = Pulse(age, .04, .44) + .55f * Pulse(age, .52, .38);
                    float wiggle = (float)Math.Sin(age * 6.8) * env;
                    motion.Lift = -1.6f * press;
                    motion.StretchX += .034f * press + .012f * env;
                    motion.StretchY -= .046f * press + .020f * env;
                    motion.Tilt = (3.4f + 3.2f * wiggle) * env;
                    motion.HairMotion -= (2.6f + 2.4f * wiggle) * env;
                    motion.ShyBlush = env * (.78f + .22f * (float)Math.Sin(age * 7.5));
                    break;
                }
                case 2: // Blissful soak-in then joyful celebratory bounce
                {
                    float env = Envelope(age, PatJoyDuration, .18, .30);
                    float soak = Pulse(age, .02, .42);
                    float jump = Parabola(age, .44, .54);
                    float secondHop = .45f * Parabola(age, 1.00, .36);
                    float settle = Pulse(age, .95, .16) + .55f * Pulse(age, 1.32, .18);
                    motion.Lift = -1.8f * soak + 30f * jump + 16f * secondHop;
                    motion.StretchX += .044f * soak - .022f * (jump + secondHop) + .046f * settle;
                    motion.StretchY += -.058f * soak + .032f * (jump + secondHop) - .062f * settle;
                    motion.Tilt = (float)(-2.8f * soak + 4.2 * Math.Sin((age - .42) * 7.2) * (jump + secondHop));
                    motion.HairMotion += (4.8f * (float)Math.Sin((age - .38) * 8.0)) * env;
                    motion.ShyBlush = .55f * env;
                    break;
                }
                case 3: // Cozy purr head-tilt figure-8 sway
                {
                    float env = Envelope(age, PatCozyDuration, .22, .34);
                    float sway = (float)Math.Sin(age * 4.4) * env;
                    float purr = (float)Math.Sin(age * 16.5) * env;
                    motion.Lift = -1.4f * env + .9f * (float)Math.Abs(sway);
                    motion.StretchX += (.024f + .007f * purr) * env;
                    motion.StretchY += (-.032f - .007f * purr) * env;
                    motion.Tilt = (-4.2f + 4.8f * sway) * env;
                    motion.HeadSlide = 2.6f * sway;
                    motion.HairMotion += (3.2f - 2.8f * sway) * env;
                    motion.ShyBlush = .82f * env;
                    break;
                }
                default: // Classic warm nuzzle
                {
                    float nuzzle = Envelope(age, PatClassicDuration, .16, .28);
                    float stroke = (float)Math.Sin(age * 11.4) * nuzzle;
                    motion.Lift = -1.2f * nuzzle;
                    motion.StretchX += .028f * nuzzle;
                    motion.StretchY -= .038f * nuzzle - .008f * stroke;
                    motion.Tilt = (-3.8f + 2.6f * stroke) * nuzzle;
                    motion.HairMotion += (2.8f - 1.6f * stroke) * nuzzle;
                    motion.ShyBlush = .68f * nuzzle;
                    break;
                }
            }
        }

        private static void ApplyTreatMotion(ref ChibiMotion motion, double age, int variant)
        {
            motion.LookX = motion.LookY = 0;
            switch (variant)
            {
                case 1: // Candy toss & joyful catch!
                {
                    float env = Envelope(age, TreatCatchDuration, .14, .28);
                    float track = Envelope(age, .52, .10, .12);
                    float crouch = Pulse(age, .34, .20);
                    float catchJump = Parabola(age, .48, .58);
                    float land = Pulse(age, 1.03, .24);
                    float joyWiggle = Envelope(age - 1.02, .58, .12, .22) * (float)Math.Sin((age - 1.02) * 10.5);
                    motion.LookX = -.55f * track;
                    motion.LookY = -.75f * track;
                    motion.Lift = -1.5f * crouch + 34f * catchJump + 3.2f * Math.Abs(joyWiggle);
                    motion.StretchX += .054f * crouch - .024f * catchJump + .062f * land;
                    motion.StretchY += -.070f * crouch + .036f * catchJump - .080f * land;
                    motion.Tilt = (-3.6f * track + 4.4f * (float)Math.Sin((age - .48) * 6.5) * catchJump + 3.6f * joyWiggle) * env;
                    motion.HairMotion += (3.8f * (float)Math.Sin((age - .45) * 7.8)) * env;
                    motion.ShyBlush = .62f * Envelope(age - .52, 1.05, .14, .28);
                    break;
                }
                case 2: // Happy lollipop munching (brand-new illust-treat-munch.png)
                {
                    float env = Envelope(age, TreatMunchDuration, .20, .30);
                    float nibble1 = Pulse(age, .34, .28);
                    float nibble2 = Pulse(age, .76, .28);
                    float munch = Math.Max(nibble1, nibble2);
                    float bliss = Envelope(age - 1.02, .74, .18, .28);
                    motion.FoodNod = 2.6f * munch + 1.0f * (float)Math.Sin(age * 5.2) * bliss;
                    motion.IconLift = 3.2f * munch;
                    motion.Tilt = (2.6f * munch + 4.0f * (float)Math.Sin(age * 4.8) * bliss) * env;
                    motion.Lift = 2.2f * bliss * (float)(1 + Math.Sin(age * 7.5)) - 1.2f * munch;
                    motion.StretchX += .020f * munch;
                    motion.StretchY -= .024f * munch;
                    motion.HairMotion += 2.6f * (float)Math.Sin(age * 4.8 - .6) * env;
                    motion.ShyBlush = .52f * env;
                    break;
                }
                case 3: // Cradling glowing konpeito star candies (brand-new illust-treat-star.png)
                {
                    float env = Envelope(age, TreatStarDuration, .18, .28);
                    float hop = Parabola(age, .68, .44);
                    float sway = (float)Math.Sin(age * 5.8) * env;
                    motion.Lift = 2.4f * Math.Abs(sway) + 17f * hop;
                    motion.Tilt = (4.6f * sway) * env;
                    motion.StretchX += -.014f * hop + .026f * Pulse(age, 1.10, .18);
                    motion.StretchY += .022f * hop - .034f * Pulse(age, 1.10, .18);
                    motion.HairMotion += (3.4f * (float)Math.Sin(age * 5.8 - .5)) * env;
                    motion.ShyBlush = .50f * env;
                    break;
                }
                default: // Classic candy pop
                {
                    float bounce = Parabola(age, .04, .58) + .42f * Parabola(age, .62, .42);
                    float settle = Pulse(age, .58, .16) + .55f * Pulse(age, 1.00, .15);
                    motion.Lift += 18 * bounce;
                    motion.StretchX += .034f * settle - .014f * bounce;
                    motion.StretchY += .022f * bounce - .044f * settle;
                    motion.Tilt += (float)(5.6 * Math.Sin(age * 5.8)) * Math.Max(bounce, Envelope(age, TreatClassicDuration, .15, .25));
                    motion.HairMotion += 3.6f * (float)Math.Sin(age * 5.8 - .65) * Envelope(age, TreatClassicDuration, .14, .24);
                    motion.ShyBlush = .45f * Envelope(age, TreatClassicDuration, .18, .28);
                    break;
                }
            }
        }

        private static void ApplyModeGuard(ref ChibiMotion motion, int kind, double age)
        {
            if (kind == 1) // Quiet mode shush
            {
                float env = Envelope(age, QuietShushDuration, .22, .36);
                if (env <= .001f) return;
                float hushNod = Pulse(age, .16, .48);
                motion.Tilt = motion.Tilt * (1 - env) + (-2.4f + 1.5f * (float)Math.Sin(age * 2.6)) * env;
                motion.StretchX += .012f * hushNod;
                motion.StretchY -= .016f * hushNod;
                motion.HairMotion += 1.4f * (float)Math.Sin(age * 2.6 - .5) * env;
                motion.LookX = motion.LookX * (1 - .75f * env);
                motion.LookY = motion.LookY * (1 - .75f * env);
                motion.ShyBlush = Math.Max(motion.ShyBlush, .32f * env);
            }
            else if (kind == 2) // Focus mode angry glare
            {
                float env = Envelope(age, FocusAngryDuration, .14, .32);
                if (env <= .001f) return;
                float huff1 = Pulse(age, .06, .30);
                float huff2 = Pulse(age, .42, .30);
                float shake = (float)Math.Sin(age * 28.0) * Pulse(age, .08, .44);
                motion.Lift += 3.4f * Math.Max(huff1, huff2);
                motion.StretchX += .030f * Math.Max(huff1, huff2);
                motion.StretchY -= .040f * Math.Max(huff1, huff2);
                motion.Tilt = motion.Tilt * (1 - env) + (3.6f * (huff1 - huff2) + 1.15f * shake) * env;
                motion.HairMotion -= (2.8f * (huff1 - huff2) + .9f * shake) * env;
                motion.LookX = motion.LookY = 0;
                motion.ShyBlush = Math.Max(motion.ShyBlush, .45f * env);
            }
        }

        private static void ApplyEatFoodMotion(ref ChibiMotion motion, double age, FoodItem food)
        {
            double dur = food.EatDuration;
            float p = dur > .01 ? (float)Math.Max(0, Math.Min(1, age / dur)) : 0f;
            float env = Envelope(age, dur, .20, .30);
            motion.LookX = motion.LookY = 0;

            switch (food.MotionProfile)
            {
                case FoodMotionProfile.Crunch:
                {
                    float bite1 = Pulse(p, .20, .14), bite2 = Pulse(p, .40, .14), bite3 = Pulse(p, .60, .14), bite4 = Pulse(p, .74, .12);
                    float crunch = Math.Max(Math.Max(bite1, bite2), Math.Max(bite3, bite4));
                    float tartShiver = Pulse(p, .44, .18) * (float)Math.Sin(age * 36.0);
                    float finaleHop = Parabola(p, .80, .18);
                    motion.FoodNod = 3.2f * crunch;
                    motion.IconLift = 3.6f * crunch;
                    motion.Lift = 15f * finaleHop - 1.2f * crunch;
                    motion.Tilt = (-2.4f * crunch + 1.8f * tartShiver + 3.2f * (float)Math.Sin(age * 5.2) * finaleHop) * env;
                    motion.StretchX += .024f * crunch - .014f * finaleHop;
                    motion.StretchY += -.030f * crunch + .022f * finaleHop;
                    motion.HairMotion += (2.5f * (float)Math.Sin(age * 5.2) + 1.4f * tartShiver) * env;
                    motion.ShyBlush = .50f * env;
                    break;
                }
                case FoodMotionProfile.BigBite:
                {
                    float sniff = Pulse(p, .04, .20);
                    float chomp = Math.Max(Pulse(p, .24, .22), Pulse(p, .52, .22));
                    float chew = (Pulse(p, .34, .20) + Pulse(p, .62, .20)) * (float)Math.Abs(Math.Sin(age * 16.0));
                    float happyBounce = Parabola(p, .80, .18);
                    motion.FoodNod = 4.0f * chomp + 1.2f * chew - 1.4f * sniff;
                    motion.IconLift = 4.2f * chomp;
                    motion.Lift = 15f * happyBounce - 1.6f * chomp;
                    motion.Tilt = (3.2f * chomp + 3.4f * (float)Math.Sin(age * 4.8) * Envelope(p - .58, .40, .10, .14)) * env;
                    motion.StretchX += .028f * chomp;
                    motion.StretchY += -.034f * chomp + .022f * happyBounce;
                    motion.HairMotion += 2.8f * (float)Math.Sin(age * 4.8 - .5) * env;
                    motion.ShyBlush = .48f * env;
                    break;
                }
                case FoodMotionProfile.BlowBite:
                {
                    float blow = Pulse(p, .04, .13) + Pulse(p, .18, .13);
                    float bite = Math.Max(Pulse(p, .30, .20), Pulse(p, .56, .20));
                    float warmSway = (float)Math.Sin(age * 4.2) * Envelope(p - .52, .46, .12, .16);
                    motion.FoodNod = 2.4f * blow + 3.6f * bite;
                    motion.IconLift = 3.5f * bite;
                    motion.Tilt = (2.6f * blow + 2.2f * bite + 3.8f * warmSway) * env;
                    motion.StretchY += .020f * blow - .026f * bite;
                    motion.StretchX += -.012f * blow + .022f * bite;
                    motion.HairMotion += (2.2f * blow + 2.8f * warmSway) * env;
                    motion.ShyBlush = .54f * env;
                    break;
                }
                case FoodMotionProfile.SoftMunch:
                {
                    float bite = Math.Max(Pulse(p, .26, .20), Pulse(p, .54, .20));
                    float sweetSway = (float)Math.Sin(age * 5.0) * env;
                    motion.FoodNod = 3.0f * bite;
                    motion.IconLift = 3.2f * bite;
                    motion.Tilt = (4.4f * sweetSway) * env;
                    motion.Lift = 2.4f * Math.Abs(sweetSway) - 1.0f * bite;
                    motion.StretchX += .020f * bite;
                    motion.StretchY -= .024f * bite;
                    motion.HairMotion -= 3.0f * sweetSway;
                    motion.ShyBlush = .54f * env;
                    break;
                }
                case FoodMotionProfile.PepBite:
                {
                    float chomp = Math.Max(Pulse(p, .24, .20), Pulse(p, .52, .20));
                    float pepHop = Parabola(p, .80, .18);
                    motion.FoodNod = 3.6f * chomp;
                    motion.IconLift = 3.8f * chomp;
                    motion.Lift = 19f * pepHop - 1.4f * chomp;
                    motion.Tilt = (2.8f * chomp + 3.6f * (float)Math.Sin(age * 6.4) * pepHop) * env;
                    motion.StretchX += .024f * chomp - .016f * pepHop;
                    motion.StretchY += -.030f * chomp + .026f * pepHop;
                    motion.HairMotion += 3.0f * (float)Math.Sin(age * 6.4 - .5) * env;
                    motion.ShyBlush = .46f * env;
                    break;
                }
                case FoodMotionProfile.ForkScoop:
                {
                    float scoop = Math.Max(Pulse(p, .20, .18), Pulse(p, .46, .18));
                    float berryBite = Pulse(p, .62, .16);
                    float blissJump = Parabola(p, .80, .18);
                    motion.FoodNod = 2.6f * scoop + 3.8f * berryBite;
                    motion.IconLift = 3.0f * berryBite;
                    motion.Lift = 21f * blissJump - 1.0f * scoop;
                    motion.Tilt = (3.4f * (float)Math.Sin(age * 5.6) * Envelope(p - .18, .78, .10, .14)) * env;
                    motion.StretchX += .018f * scoop - .018f * blissJump;
                    motion.StretchY += -.024f * scoop + .028f * blissJump;
                    motion.HairMotion += 3.6f * (float)Math.Sin(age * 6.5 - .5) * env;
                    motion.ShyBlush = .58f * env;
                    break;
                }
                case FoodMotionProfile.SlurpSip:
                {
                    float slurpEnv = Envelope(p - .18, .34, .08, .10);
                    float slurpBob = slurpEnv * (float)Math.Sin(age * 18.0);
                    float sipSoup = Envelope(p - .50, .24, .08, .08);
                    motion.FoodNod = -2.0f * slurpEnv + 1.0f * slurpBob - 3.2f * sipSoup;
                    motion.IconLift = 3.8f * sipSoup;
                    motion.Tilt = (-2.2f * slurpEnv - 3.8f * sipSoup + 1.0f * slurpBob) * env;
                    motion.StretchY += .016f * sipSoup - .012f * slurpEnv;
                    motion.HairMotion += (2.6f * sipSoup + 1.4f * slurpBob) * env;
                    motion.ShyBlush = .52f * env;
                    break;
                }
                case FoodMotionProfile.StrawSip:
                {
                    float sipEnv = Envelope(p - .14, .60, .10, .12);
                    float sipCycle = (float)Math.Sin(age * 7.2);
                    float chew = sipEnv * Math.Max(0f, -sipCycle);
                    float pull = sipEnv * Math.Max(0f, sipCycle);
                    motion.FoodNod = 2.2f * pull + 1.0f * chew;
                    motion.IconLift = 2.4f * pull;
                    motion.Tilt = (3.2f * (float)Math.Sin(age * 4.4)) * env;
                    motion.StretchX += .018f * chew;
                    motion.StretchY -= .022f * chew;
                    motion.HairMotion += 2.2f * (float)Math.Sin(age * 4.4 - .5) * env;
                    motion.ShyBlush = .50f * env;
                    break;
                }
            }
            FoodEatingMotion.ApplyHands(ref motion, food, p, age);
        }

        private static void ApplyHungryIdleMotion(ref ChibiMotion motion, double age)
        {
            float env = Envelope(age, HungryIdleDuration, .26, .38);
            float rumble1 = Pulse(age, .45, .44);
            float rumble2 = Pulse(age, 1.28, .44);
            float quiver = (float)Math.Sin(age * 36.0) * Math.Max(rumble1, rumble2);
            float sigh = Pulse(age, .85, .95);
            motion.Lift = -1.6f * env;
            motion.StretchX += (.024f + .012f * sigh) * env;
            motion.StretchY -= (.034f + .016f * sigh) * env;
            motion.Tilt = (4.2f + 2.2f * (float)Math.Sin(age * 2.5) + .85f * quiver) * env;
            motion.HairMotion -= (2.8f + .9f * quiver) * env;
            motion.LookX = 0;
            motion.LookY = .32f * env;
            motion.FaceBlink = Math.Max(motion.FaceBlink, .34f * env);
            motion.ShyBlush = .32f * env;
        }

        private static void ApplyBegFoodMotion(ref ChibiMotion motion, double age, int variant)
        {
            motion.LookX = motion.LookY = 0;
            switch (variant)
            {
                case 1: // Eager puppy-eye reach & little hops begging for food!
                {
                    float env = Envelope(age, BegReachDuration, .16, .30);
                    float hop1 = Parabola(age, .16, .42);
                    float hop2 = .78f * Parabola(age, .68, .42);
                    float wave = (float)Math.Sin(age * 13.0) * env;
                    motion.Lift = 15f * hop1 + 12f * hop2;
                    motion.StretchX += -.016f * (hop1 + hop2) + .026f * Pulse(age, .56, .16);
                    motion.StretchY += .024f * (hop1 + hop2) - .034f * Pulse(age, .56, .16);
                    motion.Tilt = (3.4f * (float)Math.Sin(age * 6.5)) * env;
                    motion.HandMotion = 5.4f * wave;
                    motion.HandLift = 3.0f * (1 - wave * wave) * env;
                    motion.HairMotion -= 3.2f * (float)Math.Sin(age * 6.5 - .5) * env;
                    motion.LookY = -.28f * env;
                    motion.ShyBlush = .52f * env;
                    break;
                }
                case 2: // Exhausted low-battery wobble & droopy sigh
                {
                    float env = Envelope(age, BegDroopDuration, .24, .36);
                    float wobble = (float)Math.Sin(age * 3.8) * env;
                    float droop = Pulse(age, .22, 1.35);
                    motion.Lift = -2.0f * droop;
                    motion.StretchX += .034f * droop;
                    motion.StretchY -= .048f * droop;
                    motion.Tilt = (5.2f * wobble + 2.4f * droop) * env;
                    motion.HairMotion -= 3.4f * wobble;
                    motion.LookY = .36f * env;
                    motion.FaceBlink = Math.Max(motion.FaceBlink, .42f * env);
                    motion.ShyBlush = .36f * env;
                    break;
                }
                default: // Variant 0: Belly-rub & tummy rumble whimper
                {
                    float env = Envelope(age, BegRubDuration, .20, .34);
                    float rubSway = (float)Math.Sin(age * 6.2) * env;
                    float rumble = (float)Math.Sin(age * 34.0) * Pulse(age, .32, .48);
                    motion.Lift = -1.6f * env;
                    motion.StretchX += .028f * env;
                    motion.StretchY -= .038f * env;
                    motion.Tilt = (3.8f * rubSway + .9f * rumble) * env;
                    motion.SleeveMotion = 5.0f * (float)Math.Sin(age * 10.0) * env;
                    motion.HairMotion -= (2.8f * rubSway + .8f * rumble);
                    motion.LookY = -.18f * env;
                    motion.ShyBlush = .56f * env;
                    break;
                }
            }
        }

        internal static double WalkPhase(PetFrame frame)
        {
            return Math.Max(0, frame.StepPhase);
        }

        internal static float Ease(double value)
        {
            double p = Math.Max(0, Math.Min(1, value));
            return (float)(p * p * (3 - 2 * p));
        }

        internal static float Envelope(double age, double duration, double enter, double exit)
        {
            return Math.Min(Ease(age / enter), Ease((duration - age) / exit));
        }

        internal static float Pulse(double age, double start, double length)
        {
            double phase = (age - start) / length;
            return phase > 0 && phase < 1 ? (float)Math.Sin(phase * Math.PI) : 0;
        }

        internal static float Parabola(double age, double start, double length)
        {
            double phase = (age - start) / length;
            return phase > 0 && phase < 1 ? (float)(4 * phase * (1 - phase)) : 0;
        }

        internal static float Blinking(double time)
        {
            double cycle = (time + .75) % 12.6;
            if (cycle < 0) cycle += 12.6;
            float first = Pulse(cycle, 3.48, .21);
            float second = Pulse(cycle, 7.18, .20);
            float doubleBlink = Pulse(cycle, 7.49, .18);
            float third = Pulse(cycle, 10.92, .22);
            return Math.Min(1f, 1.32f * Math.Max(Math.Max(first, third), Math.Max(second, doubleBlink)));
        }
    }
}
