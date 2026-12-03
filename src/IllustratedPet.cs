using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using Sprite = SuiGuang.SpriteDeformer.Sprite;

namespace SuiGuang
{
    internal sealed class IllustratedPet : IDisposable
    {
        private readonly SpriteDeformer deformer = new SpriteDeformer();
        private readonly Sprite idle, blink;
        private readonly Sprite happy, angry, treat, shush;
        private readonly Sprite patShy, patJoy, patCozy;
        private readonly Sprite treatCatch, treatMunch, treatStar;
        private readonly Sprite eatHandheld, eatSkewer, eatUtensil, eatBowl, eatDrink;
        private readonly Sprite hungryIdle, hungryRub, hungryHopeful, hungryDroop;
        private readonly Dictionary<string, Sprite> customPoses = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private readonly Sprite look, stretch, yawn, shy, wave, peek, peekMirrored, swing, hugIcon, seatRead, seatStudy, seatShush, seatAngry;
        private readonly NightArt night;
        private readonly FaceArt faceArt;
        private readonly GaitArt gait;

        internal IllustratedPet()
        {
            try
            {
                idle = Sprite.Load("idle");
                blink = Sprite.Load("blink");
                happy = Sprite.Load("happy");
                angry = Sprite.Load("angry");
                treat = Sprite.Load("treat");
                shush = Sprite.Load("shush");
                patShy = Sprite.Load("pat-shy");
                patJoy = Sprite.Load("pat-joy");
                patCozy = Sprite.Load("pat-cozy");
                treatCatch = Sprite.Load("treat-catch");
                treatMunch = Sprite.Load("treat-munch");
                treatStar = Sprite.Load("treat-star");
                eatHandheld = LoadEatPose(FoodEatStyle.Handheld, "eat-handheld");
                eatSkewer = LoadEatPose(FoodEatStyle.Skewer, "eat-skewer");
                eatUtensil = LoadEatPose(FoodEatStyle.Utensil, "eat-utensil");
                eatBowl = LoadEatPose(FoodEatStyle.Bowl, "eat-bowl");
                eatDrink = LoadEatPose(FoodEatStyle.Drink, "eat-drink");
                hungryIdle = Sprite.Load("hungry-idle");
                hungryRub = Sprite.Load("hungry-rub");
                hungryHopeful = Sprite.Load("hungry-hopeful");
                hungryDroop = Sprite.Load("hungry-droop");
                look = Sprite.Load("look");
                stretch = Sprite.Load("stretch");
                yawn = Sprite.Load("yawn");
                shy = Sprite.Load("shy");
                wave = Sprite.Load("wave");
                peek = Sprite.Load("side-peek");
                peekMirrored = peek.Mirror();
                swing = Sprite.Load("top-swing");
                hugIcon = Sprite.Load("hug-icon");
                faceArt = new FaceArt(hugIcon.Bitmap);
                seatRead = Sprite.Load("seat-read");
                seatStudy = Sprite.Load("seat-study");
                seatShush = Sprite.Load("seat-shush");
                seatAngry = Sprite.Load("seat-angry");
                using (Sprite sleepSit = Sprite.Load("night-sit"))
                using (Sprite sleep = Sprite.Load("night-sleep"))
                    night = new NightArt(idle.Bitmap, blink.Bitmap, sleepSit.Bitmap, sleep.Bitmap);
                gait = new GaitArt();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private static Sprite LoadEatPose(FoodEatStyle style, string assetName)
        {
            string overridePath = CustomFoodLoader.GlobalPoseOverridePath(style);
            if (overridePath != null)
            {
                Sprite custom = Sprite.LoadFromFile(overridePath, assetName);
                if (custom != null) return custom;
            }
            return Sprite.Load(assetName);
        }

        private Sprite EatPoseFor(FoodItem food)
        {
            if (BuildFeatures.CustomFoodsEnabled && food != null && !String.IsNullOrEmpty(food.CustomPosePath))
            {
                Sprite custom = GetCustomPose(food.CustomPosePath, "eat-custom-" + food.Id);
                if (custom != null) return custom;
            }
            FoodEatStyle style = food != null ? food.EatStyle : FoodEatStyle.Handheld;
            switch (style)
            {
                case FoodEatStyle.Skewer: return eatSkewer;
                case FoodEatStyle.Utensil: return eatUtensil;
                case FoodEatStyle.Bowl: return eatBowl;
                case FoodEatStyle.Drink: return eatDrink;
                default: return eatHandheld;
            }
        }

        private Sprite EatFinaleFor(FoodItem food)
        {
            if (BuildFeatures.CustomFoodsEnabled && food != null && !String.IsNullOrEmpty(food.CustomFinalePath))
            {
                Sprite custom = GetCustomPose(food.CustomFinalePath, "eat-finale-" + food.Id);
                if (custom != null) return custom;
            }
            return food != null && food.HappyFinale ? happy : treat;
        }

        private Sprite GetCustomPose(string path, string key)
        {
            Sprite cached;
            if (customPoses.TryGetValue(path, out cached)) return cached;
            Sprite loaded = Sprite.LoadFromFile(path, key);
            customPoses[path] = loaded;
            return loaded;
        }

        internal void Draw(Graphics graphics, PetFrame frame, ChibiMotion motion, DockMotion dock, StoolRest rest)
        {
            if (frame.SleepAmount > 0)
            {
                DrawSleep(graphics, frame, motion);
                return;
            }
            if (frame.Pose == Pose.Walking)
            {
                gait.Draw(graphics, frame, motion, idle, deformer);
                return;
            }
            double age = Math.Max(0, frame.PoseTime);
            Sprite first = idle, second = blink;
            float between = motion.Blink, activity = 1, pivotAmount = 0;
            switch (frame.Pose)
            {
                case Pose.Dragged:
                case Pose.Land:
                    pivotAmount = ChibiMotion.Ease(frame.DragTuck / .62f) * (1 - frame.Landing.Grounding);
                    break;
                case Pose.Cheer:
                    first = second = happy;
                    activity = ChibiMotion.Envelope(age, 1.45, .29, .33);
                    break;
                case Pose.Pout:
                    first = second = angry;
                    activity = ChibiMotion.Envelope(age, 1.50, .23, .30);
                    break;
                case Pose.Treat:
                    if (frame.ActionVariant == 1)
                    {
                        first = second = treatCatch;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.TreatCatchDuration, .16, .26);
                    }
                    else if (frame.ActionVariant == 2)
                    {
                        first = second = treatMunch;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.TreatMunchDuration, .20, .30);
                    }
                    else if (frame.ActionVariant == 3)
                    {
                        first = second = treatStar;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.TreatStarDuration, .18, .28);
                    }
                    else
                    {
                        first = second = treat;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.TreatClassicDuration, .22, .28);
                    }
                    break;
                case Pose.Pat:
                    if (frame.ActionVariant == 1)
                    {
                        first = second = patShy;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.PatShyDuration, .20, .30);
                    }
                    else if (frame.ActionVariant == 2)
                    {
                        first = second = patJoy;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.PatJoyDuration, .18, .28);
                    }
                    else if (frame.ActionVariant == 3)
                    {
                        first = second = patCozy;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.PatCozyDuration, .22, .32);
                    }
                    else
                    {
                        first = second = treat;
                        between = 0;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.PatClassicDuration, .20, .28);
                    }
                    break;
                case Pose.Shy:
                    first = second = shy;
                    activity = ChibiMotion.Envelope(age, 1.45, .24, .36);
                    break;
                case Pose.Wave:
                    first = second = wave;
                    activity = ChibiMotion.Envelope(age, 1.45, .29, .35);
                    break;
                case Pose.LookAround:
                    first = second = look;
                    activity = ChibiMotion.Envelope(age, 2.1, .34, .38);
                    break;
                case Pose.Stretch:
                    first = second = stretch;
                    activity = ChibiMotion.Envelope(age, 1.9, .46, .47);
                    break;
                case Pose.Yawn:
                    between = 0;
                    first = second = yawn;
                    activity = ChibiMotion.Envelope(age, 1.85, .36, .48);
                    break;
                case Pose.HugIcon:
                    first = second = hugIcon;
                    activity = ChibiMotion.Ease(age / .39);
                    break;
                case Pose.SnackJoy:
                    first = second = hugIcon;
                    activity = ChibiMotion.Ease((ChibiMotion.SnackJoyDuration - age) / .32);
                    break;
                case Pose.EatFood:
                {
                    FoodItem food = frame.ResolvedFood();
                    double dur = food.EatDuration;
                    float p = dur > .01 ? (float)Math.Max(0, Math.Min(1, age / dur)) : 0f;
                    first = EatPoseFor(food);
                    second = EatFinaleFor(food);
                    between = ChibiMotion.Ease((p - .80f) / .06f);
                    activity = ChibiMotion.Envelope(age, dur, .22, .26);
                    break;
                }
                case Pose.HungryIdle:
                {
                    first = second = hungryIdle;
                    activity = ChibiMotion.Envelope(age, ChibiMotion.HungryIdleDuration, .32, .42);
                    break;
                }
                case Pose.BegFood:
                {
                    if (frame.ActionVariant == 1)
                    {
                        first = second = hungryHopeful;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.BegReachDuration, .20, .34);
                    }
                    else if (frame.ActionVariant == 2)
                    {
                        first = second = hungryDroop;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.BegDroopDuration, .30, .42);
                    }
                    else
                    {
                        first = second = hungryRub;
                        activity = ChibiMotion.Envelope(age, ChibiMotion.BegRubDuration, .26, .38);
                    }
                    break;
                }
            }
            float guardBlend = 0f;
            if (frame.ModeGuardKind != 0 && frame.ModeGuardTime >= 0)
            {
                double gDur = frame.ModeGuardKind == 2 ? ChibiMotion.FocusAngryDuration : ChibiMotion.QuietShushDuration;
                guardBlend = ChibiMotion.Envelope(frame.ModeGuardTime, gDur, frame.ModeGuardKind == 2 ? .14 : .18, .32);
            }

            if (dock.Weight > 0)
            {
                activity = dock.Weight;
                first = second = frame.Dock == EdgeDock.Left ? peek :
                    frame.Dock == EdgeDock.Right ? peekMirrored : frame.Dock == EdgeDock.Top ? swing : shy;
                between = 0;
                if (guardBlend > .01f && frame.Dock == EdgeDock.Bottom)
                {
                    second = frame.ModeGuardKind == 1 ? shush : angry;
                    between = guardBlend;
                }
                if (dock.Weight > .65f)
                {
                    float blinkScale = 1 - ChibiMotion.Ease((motion.SmileSquint - .15f) / .35f);
                    motion.FaceBlink = Math.Max(motion.FaceBlink, ChibiMotion.Blinking(frame.Time) * blinkScale * dock.Weight);
                }
                else motion.FaceBlink = 0;
            }
            else if (rest.Seated > 0)
            {
                if (guardBlend > .01f && frame.ModeGuardKind == 1 && frame.StudyWeight < .5f)
                {
                    first = seatRead;
                    second = seatShush;
                    activity = rest.Seated;
                    between = guardBlend;
                }
                else if (guardBlend > .01f && frame.ModeGuardKind == 2 && frame.StudyWeight >= .5f)
                {
                    first = seatStudy;
                    second = seatAngry;
                    activity = rest.Seated;
                    between = guardBlend;
                }
                else
                {
                    first = seatRead;
                    second = seatStudy;
                    activity = rest.Seated;
                    between = ChibiMotion.Ease(frame.StudyWeight);
                }
                if (rest.Seated > .65f)
                {
                    if (frame.StudyWeight > .5f || guardBlend > .35f)
                        motion.FaceBlink = ChibiMotion.Blinking(frame.Time) * rest.Seated;
                    else motion.FaceBlink *= rest.Seated;
                }
                else motion.FaceBlink = 0;
            }
            else if (guardBlend > .01f && frame.Pose == Pose.Idle)
            {
                first = second = frame.ModeGuardKind == 1 ? shush : angry;
                activity = guardBlend;
                between = 0;
                motion.FaceBlink = 0;
            }
            else if (frame.Pose != Pose.HugIcon && frame.Pose != Pose.EatFood &&
                !(frame.Pose == Pose.Treat && frame.ActionVariant == 2) &&
                frame.Pose != Pose.HungryIdle && frame.Pose != Pose.BegFood)
            {
                // Idle uses the dedicated hand-painted blink sprite; keep procedural FaceBlink off to avoid double-blinking.
                motion.FaceBlink = 0;
            }

            PointF localGrip = frame.Grip;
            Bitmap sprite = deformer.Render(first, second, between, idle, activity, motion, localGrip, pivotAmount);
            float pivotX = localGrip.X * pivotAmount;
            float pivotY = localGrip.Y * pivotAmount;
            GraphicsState placement = graphics.Save();
            try
            {
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.TranslateTransform(PetArt.AnchorX + dock.X + rest.BodyX, PetArt.AnchorY - motion.Lift + dock.Y);
                graphics.TranslateTransform(pivotX, pivotY);
                graphics.RotateTransform(motion.Tilt);
                graphics.ScaleTransform(motion.StretchX, motion.StretchY);
                graphics.TranslateTransform(-pivotX, -pivotY);
                RectangleF destination = new RectangleF(-SpriteDeformer.Center * SpriteDeformer.Scale,
                    -SpriteDeformer.Floor * SpriteDeformer.Scale,
                    SpriteDeformer.Width * SpriteDeformer.Scale, SpriteDeformer.Height * SpriteDeformer.Scale);
                graphics.DrawImage(sprite, destination);
                if (frame.Pose == Pose.HugIcon && frame.HeldIcon != null)
                {
                    faceArt.DrawEating(graphics, destination, frame.IconBite, activity, motion.FoodNod);
                    HeldIconArt.Draw(graphics, frame.HeldIcon, sprite, destination, age, frame.IconBite, motion.IconLift, motion.FoodNod);
                }
                else if (frame.Pose == Pose.EatFood)
                {
                    FoodItem food = frame.ResolvedFood();
                    FoodArt.DrawEatingProp(graphics, food, age, food.EatDuration, activity, motion);
                }
                rest.DrawPage(graphics);
            }
            finally { graphics.Restore(placement); }
        }

        private void DrawSleep(Graphics graphics, PetFrame frame, ChibiMotion motion)
        {
            NightPose pose = frame.BedPose ?? NightPose.LieDown(new NightPose(), frame.SleepAmount);
            float offset = 0;
            if (frame.VisibleRight > frame.VisibleLeft)
            {
                const float halfWidth = SpriteDeformer.Center * SpriteDeformer.Scale;
                float min = frame.VisibleLeft + halfWidth, max = frame.VisibleRight - halfWidth;
                float center = min <= max ? Math.Max(min, Math.Min(max, PetArt.AnchorX)) : (min + max) * .5f;
                offset = center - PetArt.AnchorX;
            }
            float anchorX = PetArt.AnchorX + offset * ChibiMotion.Ease(pose.WidthWeight / .66f);
            night.Draw(graphics, frame, motion, pose, anchorX);
        }

        public void Dispose()
        {
            if (gait != null) gait.Dispose();
            if (night != null) night.Dispose();
            if (faceArt != null) faceArt.Dispose();
            foreach (Sprite sprite in new[] {
                idle, blink, happy, angry, treat, shush,
                patShy, patJoy, patCozy, treatCatch, treatMunch, treatStar,
                eatHandheld, eatSkewer, eatUtensil, eatBowl, eatDrink,
                hungryIdle, hungryRub, hungryHopeful, hungryDroop,
                look, stretch, yawn, shy, wave, peek, peekMirrored, swing, hugIcon,
                seatRead, seatStudy, seatShush, seatAngry
            })
                if (sprite != null) sprite.Dispose();
            foreach (Sprite custom in customPoses.Values)
                if (custom != null) custom.Dispose();
            customPoses.Clear();
            deformer.Dispose();
        }
    }
}
