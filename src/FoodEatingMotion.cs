using System;
using System.Drawing;

namespace SuiGuang
{
    // All coordinates are calibrated on the original 340 x 400 eating drawings.
    // Prop contacts and the hand warp share this placement, including the head nod.
    internal struct FoodPropPlacement
    {
        internal PointF Origin, Mouth, Grip;
        internal float Angle, Scale;

        internal PointF Transform(float x, float y)
        {
            double a = Angle * Math.PI / 180.0;
            return new PointF(Origin.X + Scale * (x * (float)Math.Cos(a) - y * (float)Math.Sin(a)),
                Origin.Y + Scale * (x * (float)Math.Sin(a) + y * (float)Math.Cos(a)));
        }

        internal void Contact(float x, float y, PointF target)
        {
            Origin = PointF.Empty;
            PointF offset = Transform(x, y);
            Origin = new PointF(target.X - offset.X, target.Y - offset.Y);
        }
    }

    internal static class FoodEatingMotion
    {
        internal static readonly float[] SkewerBites = { .24f, .42f, .60f, .72f };

        // A short hold at the lips gives a bite a readable contact before withdrawal.
        internal static float BiteContact(float p, float at)
        {
            return ChibiMotion.Ease((p - at + .085f) / .065f) *
                (1f - ChibiMotion.Ease((p - at - .018f) / .070f));
        }

        internal static float HandWeight(float x, float y, float centerX, float centerY)
        {
            float dx = (x - centerX) / 34f, dy = (y - centerY) / 39f;
            return (1f - ChibiMotion.Ease((dx * dx + dy * dy - .10f) / .90f)) *
                ChibiMotion.Ease((y - 169f) / 10f);
        }

        // Invert the same local displacement used by SpriteDeformer. Body rotation,
        // squash and breathing are already shared by the sprite and its props.
        internal static PointF SpritePoint(float sourceX, float sourceY, ChibiMotion motion)
        {
            float x = sourceX, y = sourceY;
            for (int i = 0; i < 4; i++)
            {
                float head = 1f - ChibiMotion.Ease((y - 169f) / 52f);
                float hair = ChibiMotion.Ease((y - 118f) / 113f) * (1f - ChibiMotion.Ease((y - 321f) / 55f));
                float edge = .31f + .69f * ChibiMotion.Ease(Math.Abs(x - 170f) / 105f);
                float icon = ChibiMotion.Ease((y - 181f) / 28f) * (1f - ChibiMotion.Ease((y - 244f) / 48f));
                float column = 1f - ChibiMotion.Ease((Math.Abs(x - 173f) - 43f) / 49f);
                x = sourceX + (hair * motion.HairMotion * edge + head * motion.HeadSlide) / SpriteDeformer.Scale;
                y = sourceY - icon * motion.IconLift * column + head * motion.FoodNod;
            }
            return new PointF((x - SpriteDeformer.Center) * SpriteDeformer.Scale,
                (y - SpriteDeformer.Floor) * SpriteDeformer.Scale);
        }

        internal static FoodPropPlacement Placement(FoodItem food, float p, double age, ChibiMotion motion)
        {
            FoodPropPlacement pose = new FoodPropPlacement { Scale = .80f };
            PointF mouth;
            if (food.Kind == FoodKind.Tanghulu)
            {
                mouth = SpritePoint(185f, 159f, motion);
                float consumed = 0f, contact = 0f;
                for (int i = 0; i < SkewerBites.Length; i++)
                {
                    // Advance to the next berry only after the previous contact.
                    if (i < 3) consumed += ChibiMotion.Ease((p - SkewerBites[i] - .025f) / .075f);
                    contact = Math.Max(contact, BiteContact(p, SkewerBites[i]));
                }
                pose.Angle = 67f - 4f * (1f - contact);
                pose.Scale = .72f;
                PointF target = new PointF(mouth.X - 3f * (1f - contact), mouth.Y + 6f * (1f - contact));
                pose.Contact(0f, -23.5f + consumed * 9.5f, target);
                pose.Grip = pose.Transform(0f, 25f);
            }
            else if (food.Kind == FoodKind.MilkTea)
            {
                mouth = SpritePoint(182f, 159.5f, motion);
                float sip = ChibiMotion.Ease((p - .035f) / .09f) * (1f - ChibiMotion.Ease((p - .71f) / .07f));
                pose.Scale = .84f;
                pose.Angle = 1.2f * (float)Math.Sin(age * 4.4) * (1f - sip);
                pose.Contact(1.5f, -26f, new PointF(mouth.X, mouth.Y + 7f * (1f - sip)));
                pose.Grip = pose.Transform(0f, 6f);
            }
            else if (food.Kind == FoodKind.Noodles)
            {
                mouth = SpritePoint(179f, 161f, motion);
                float soup = ChibiMotion.Envelope(p - .53f, .21f, .075f, .055f);
                PointF palm = SpritePoint(187f, 209f, motion);
                pose.Scale = .80f;
                pose.Angle = -8f * soup;
                pose.Origin = new PointF(palm.X, palm.Y - 19f * pose.Scale);
                PointF rim = pose.Transform(-2f, -5f);
                pose.Origin.X += (mouth.X - rim.X) * soup;
                pose.Origin.Y += (mouth.Y - rim.Y) * soup;
                pose.Grip = pose.Transform(0f, 19f);
            }
            else if (food.Kind == FoodKind.StrawberryCake)
            {
                mouth = SpritePoint(179f, 164f, motion);
                PointF palm = SpritePoint(185f, 218f, motion);
                pose.Scale = .78f;
                pose.Origin = new PointF(palm.X, palm.Y - 15f * pose.Scale);
                pose.Grip = palm;
            }
            else
            {
                mouth = SpritePoint(193f, 171f, motion);
                float first = food.Kind == FoodKind.Baozi ? .32f : food.Kind == FoodKind.Dorayaki ? .28f : .26f;
                float second = food.Kind == FoodKind.Baozi ? .58f : food.Kind == FoodKind.Dorayaki ? .56f : .54f;
                float contact = Math.Max(BiteContact(p, first), BiteContact(p, second));
                float next = ChibiMotion.Ease((p - first - .09f) / .08f);
                bool rice = food.Kind == FoodKind.Onigiri;
                float biteX = rice ? 0f : 9f - 7f * next;
                float biteY = rice ? -17f + 5f * next : -12f + 3f * next;
                pose.Angle = -3f * (1f - contact) + 2f * next;
                pose.Contact(biteX, biteY, new PointF(mouth.X, mouth.Y + 7f * (1f - contact)));
                pose.Grip = pose.Transform(2f, 7f);
            }
            pose.Mouth = mouth;
            return pose;
        }

        internal static void ApplyHands(ref ChibiMotion motion, FoodItem food, float p, double age)
        {
            if (food.IsCustom || !String.IsNullOrEmpty(CustomFoodLoader.GlobalPoseOverridePath(food.EatStyle))) return;
            FoodPropPlacement pose = Placement(food, p, age, motion);
            float x, y;
            switch (food.EatStyle)
            {
                case FoodEatStyle.Skewer: x = 142f; y = 180f; break;
                case FoodEatStyle.Bowl: x = 187f; y = 209f; break;
                case FoodEatStyle.Drink: x = 179f; y = 195f; break;
                case FoodEatStyle.Handheld: x = 192f; y = 198f; break;
                default: return;
            }
            PointF hand = SpritePoint(x, y, motion);
            float env = ChibiMotion.Envelope(age, food.EatDuration, .22, .26) *
                (1f - ChibiMotion.Ease((p - .76f) / .05f));
            motion.FoodHandCenterX = x;
            motion.FoodHandCenterY = y;
            motion.FoodHandX = (pose.Grip.X - hand.X) * env;
            motion.FoodHandY = (pose.Grip.Y - hand.Y) * env;
        }
    }
}
