namespace SuiGuang
{
    internal struct FurniturePlacement
    {
        internal float X, Y, Size, Angle;
    }

    internal struct StudyFurniture
    {
        internal FurniturePlacement Chair, Desk;

        internal static StudyFurniture At(double time, float study)
        {
            float chair = ChibiMotion.Ease((time - .10) / .24);
            float chairPull = ChibiMotion.Ease((time - .06) / .29);
            float chairSet = ChibiMotion.Ease((time - .43) / .32);
            float desk = ChibiMotion.Ease((time - .30) / .23);
            float deskSet = ChibiMotion.Ease((time - .51) / .30);
            return new StudyFurniture {
                Chair = new FurniturePlacement {
                    Size = chair * study,
                    X = (137 - 75 * chairPull) * (1 - chairSet) + 125 * chairSet,
                    Y = 327 + 18 * chairPull + 5 * chairSet
                },
                Desk = new FurniturePlacement {
                    Size = desk * study,
                    X = 247 - 15 * deskSet,
                    Y = 313 + 15 * deskSet,
                    Angle = -12 * (1 - deskSet)
                }
            };
        }
    }
}
