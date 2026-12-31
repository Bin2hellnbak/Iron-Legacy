using System;
using UnityEngine;

namespace Titanium.Harbor
{
    // Seconds and degrees. Keep the clock independent of Unity's random stream.
    internal sealed class EyeMotion
    {
        readonly System.Random random;
        Vector2 from, to, glance;
        float hold, progress, travel, delay, elapsed, close, pause, reopen;
        float elapsedTime, steering;
        bool blinking, repeat;

        public float Lid { get; private set; }
        public Vector2 Gaze { get; private set; }

        public EyeMotion(int seed)
        {
            random = new System.Random(seed);
            delay = Range(1.5f, 3.7f);
            hold = Range(.45f, 1.35f);
        }

        float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        public void Step(float dt, float yawSpeed)
        {
            if (dt <= 0) return;
            elapsedTime += dt;
            if (!blinking && (delay -= dt) <= 0)
            {
                blinking = true;
                elapsed = -delay;
                close = Range(.063f, .088f);
                pause = Range(.025f, .045f);
                reopen = Range(.119f, .166f);
            }
            else if (blinking) elapsed += dt;

            if (blinking)
            {
                // A quick downstroke, brief contact and softer release.
                Lid = elapsed < close ? Mathf.SmoothStep(0, 1, elapsed / close)
                    : Mathf.SmoothStep(1, 0, (elapsed - close - pause) / reopen);
                if (elapsed >= close + pause + reopen)
                {
                    blinking = false;
                    Lid = 0;
                    repeat = !repeat && random.NextDouble() < .065;
                    delay = repeat ? Range(.19f, .33f) : Range(2.05f, 6.3f);
                }
            }

            // Fixate between small saccades. Frequently return to the path ahead.
            if ((hold -= dt) <= 0 && Lid < .25f)
            {
                from = glance;
                bool centre = to.sqrMagnitude > 38 || random.NextDouble() < .32;
                to = centre ? new Vector2(Range(-2,2), Range(-2,1))
                    : new Vector2(Range(-13,13), Range(-6,4));
                progress = 0;
                travel = .045f + .0024f * Vector2.Distance(from, to);
                hold = Range(.62f, 2.28f);
            }
            if (travel > 0)
            {
                progress = Mathf.Min(1, progress + dt / travel);
                glance = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, progress));
            }
            steering = Mathf.Lerp(steering, Mathf.Clamp(yawSpeed * .038f, -14, 14), 1 - Mathf.Exp(-19 * dt));
            float x = glance.x + steering + .28f * Mathf.Sin(4.5f * elapsedTime);
            float y = glance.y + .19f * Mathf.Sin(3.3f * elapsedTime);
            Gaze = new Vector2(Mathf.Clamp(x, -18, 18), y);
        }
    }
}
