using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SuiGuang
{
    internal struct StoolRest
    {
        internal const double Transition = 1.43;
        internal const double PageDuration = .82;
        internal float Reach, Seated, BodyX;
        internal StudyFurniture Study;
        internal FurniturePlacement Stool;
        private float pageProgress, pageOpacity;

        internal static StoolRest At(PetFrame frame, ref ChibiMotion motion)
        {
            double time = frame.SeatTime;
            if (time <= 0 || frame.ClipToDockArea)
                return new StoolRest();

            float seated = ChibiMotion.Ease((time - .78) / .65);
            if (frame.Pose == Pose.Dragged)
                return new StoolRest { Seated = seated, BodyX = 12 * ChibiMotion.Ease(frame.StudyWeight) * seated };
            if (frame.Pose != Pose.Idle) return new StoolRest();

            float reach = ChibiMotion.Envelope(time, .78, .24, .28);
            float pull = ChibiMotion.Ease((time - .12) / .38);
            float set = ChibiMotion.Ease((time - .47) / .34);
            float breath = (float)Math.Sin(frame.QuietTime * 1.72);
            float study = ChibiMotion.Ease(frame.StudyWeight);
            float page = ChibiMotion.Envelope(frame.PageTurnTime, PageDuration, .12, .14) * (1 - study);
            float tap = ChibiMotion.Envelope(frame.CompanionTapTime, .92, .38, .50);
            float settle = ChibiMotion.Envelope(time - 1.04, .39, .18, .20);
            double writingTime = frame.StudyTime;
            float guardActive = frame.ModeGuardKind != 0 && frame.ModeGuardTime >= 0
                ? ChibiMotion.Envelope(frame.ModeGuardTime,
                    frame.ModeGuardKind == 2 ? ChibiMotion.FocusAngryDuration : ChibiMotion.QuietShushDuration, .14, .30)
                : 0f;
            float writing = ChibiMotion.Envelope(writingTime % 3.35, 2.5, .24, .33) * seated * study * (1f - guardActive);
            float strokeX = (float)Math.Sin(writingTime * 15.5) * 2.55f + .55f * (float)Math.Sin(writingTime * 4.2);
            float strokeY = (float)Math.Sin(writingTime * 24.0 + .55) * .95f;
            motion.WriteX = strokeX * writing;
            motion.WriteY = strokeY * writing;

            // Crisp gaze & anticipation dip while pulling out the stool or desk (without crossfade ghosting).
            if (reach > .01f && seated < .5f)
            {
                float lookSide = study > .5f ? .55f : .72f;
                motion.LookX = motion.LookX * (1 - reach) + lookSide * reach;
                motion.LookY = motion.LookY * (1 - reach) + .35f * reach;
                motion.SleeveMotion += 2.6f * reach;
            }
            else if (seated > .5f && guardActive < .35f)
            {
                if (study > .5f)
                {
                    float lineScan = (float)Math.Sin(writingTime * 2.3) * .48f * writing;
                    motion.LookX = motion.LookX * .25f + lineScan;
                    motion.LookY = motion.LookY * .25f + .28f * seated;
                }
                else
                {
                    float pageGaze = page > .01f ? (.55f - 1.1f * ChibiMotion.Ease(frame.PageTurnTime / PageDuration)) * page : 0f;
                    motion.LookX = motion.LookX * .30f + pageGaze;
                    motion.LookY = motion.LookY * .30f + .22f * seated;
                }
            }

            float writeHeadBob = (.75f + .45f * (float)Math.Sin(writingTime * 5.2)) * writing;
            motion.Tilt = motion.Tilt * (1 - seated * (1 - guardActive)) - 3.6f * reach +
                (1.1f * tap - 1.25f * page) * seated * (1 - guardActive) + writeHeadBob;
            motion.HairMotion += (1.35f * breath * seated + 1.85f * reach + .45f * (float)Math.Sin(writingTime * 5.2 - .6) * writing) * (1 - .65f * guardActive);
            motion.StretchX = motion.StretchX * (1 - seated * (1 - guardActive)) + (1 + .011f * settle + .010f * reach * (1 - seated)) * seated * (1 - guardActive);
            motion.StretchY = motion.StretchY * (1 - seated * (1 - guardActive)) +
                (1 + .006f * breath - .008f * tap - .015f * settle) * seated * (1 - guardActive) - .014f * reach * (1 - seated);

            return new StoolRest {
                Reach = reach,
                Seated = seated,
                BodyX = 12 * study * seated,
                Stool = new FurniturePlacement {
                    Size = ChibiMotion.Ease((time - .15) / .24) * (1 - study),
                    X = (180 + 45 * pull) * (1 - set) + 146 * set,
                    Y = (309 + 4 * pull) * (1 - set) + 353 * set,
                    Angle = (-24 + 10 * pull) * (1 - set)
                },
                pageProgress = ChibiMotion.Ease(frame.PageTurnTime / PageDuration),
                pageOpacity = page * ChibiMotion.Ease((seated - .90f) / .10f),
                Study = StudyFurniture.At(time, study)
            };
        }

        internal void DrawPage(Graphics graphics)
        {
            if (pageOpacity <= 0) return;
            float arc = (float)Math.Sin(pageProgress * Math.PI);
            float edgeX = 202 - 38 * pageProgress;
            float edgeY = 263 + 5 * pageProgress - 12 * arc;
            float spineX = 184, spineY = 275;
            int alpha = (int)(245 * pageOpacity);
            GraphicsState state = graphics.Save();
            try
            {
                graphics.TranslateTransform(-SpriteDeformer.Center * SpriteDeformer.Scale, -SpriteDeformer.Floor * SpriteDeformer.Scale);
                graphics.ScaleTransform(SpriteDeformer.Scale, SpriteDeformer.Scale);
                using (GraphicsPath page = new GraphicsPath())
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb((int)(42 * pageOpacity * arc), 110, 92, 72)))
                using (SolidBrush paper = new SolidBrush(Color.FromArgb(alpha, 255, 241, 210)))
                using (Pen stroke = new Pen(Color.FromArgb(alpha * 2 / 3, 159, 118, 85), 1f))
                {
                    page.AddBezier(spineX, spineY, spineX + (edgeX - spineX) * .26f, edgeY - 2,
                        edgeX, edgeY - 3, edgeX, edgeY);
                    page.AddBezier(edgeX, edgeY, edgeX + 2, edgeY + 4, spineX - 1, spineY + 4, spineX, spineY + 3);
                    page.CloseFigure();
                    graphics.FillEllipse(shadow, spineX - 16, spineY - 3, 34, 8);
                    graphics.FillPath(paper, page);
                    graphics.DrawPath(stroke, page);
                }
            }
            finally { graphics.Restore(state); }
        }

    }
}
