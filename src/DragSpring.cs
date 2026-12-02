using System;

namespace SuiGuang
{
    internal sealed class DragSpring
    {
        private struct Spring
        {
            internal double value, velocity;

            internal void Step(double target, double stiffness, double damping, double dt)
            {
                velocity += ((target - value) * stiffness - velocity * damping) * dt;
                value += velocity * dt;
            }

            internal void Bound(double limit)
            {
                if (Math.Abs(value) <= limit) return;
                value = Clamp(value, limit);
                velocity = 0;
            }
        }

        private Spring torso, hair, legs, tuck;
        private double velocityX, velocityY;

        internal float Angle { get { return (float)torso.value; } }
        internal float Hair { get { return (float)hair.value; } }
        internal float Legs { get { return (float)legs.value; } }
        internal float Tuck { get { return (float)Math.Max(0, tuck.value); } }

        internal void Reset()
        {
            torso = hair = legs = tuck = new Spring();
            velocityX = velocityY = 0;
        }

        internal void Advance(float displacement, double seconds, bool held)
        {
            Step(displacement, 0, seconds, held);
        }

        internal void Step(float x, float y, double seconds, bool held)
        {
            if (seconds <= 0) return;
            double sample = Math.Max(.008, seconds);
            double speedX = held ? Clamp(x / sample, 1650) : 0;
            double speedY = held ? Clamp(y / sample, 1650) : 0;
            double time = Math.Min(.10, seconds);
            int steps = (int)Math.Ceiling(time * 180);
            double dt = time / steps;
            double response = 1 - Math.Exp(-24 * dt);
            for (int i = 0; i < steps; i++)
            {
                velocityX += (speedX - velocityX) * response;
                velocityY += (speedY - velocityY) * response;
                torso.Step(held ? Clamp(velocityX * .016, 20) : 0, 182, held ? 13 : 15, dt);
                hair.Step(held ? Clamp(-velocityX * .007 + torso.value * .16, 9) : torso.value * .12, 94, 11, dt);
                legs.Step(held ? Clamp(-velocityX * .008 + torso.value * .11, 10) : torso.value * .08, 115, 13, dt);
                tuck.Step(held ? 1 + Clamp(-velocityY / 1850, .28) : 0, 103, 18, dt);
            }
            torso.Bound(23);
            hair.Bound(12);
            legs.Bound(13);
            tuck.Bound(1.4);
        }

        private static double Clamp(double value, double magnitude)
        {
            return Math.Max(-magnitude, Math.Min(magnitude, value));
        }
    }
}
