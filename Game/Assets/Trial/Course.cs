using UnityEngine;

namespace Titanium.Trial
{
    public enum Phase { Ready, Running, Paused, Finished, Expired }

    // The temporary playtest course uses a fixed 1280 x 720 coordinate space.
    public sealed class Course
    {
        public const float Limit = 12f;
        public static readonly Vector2 Start = new(-460, -88);
        public static readonly Vector2[] Gates = { new(-218, 108), new(82, -120), new(408, 76) };
        public Phase State { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Facing { get; private set; }
        public int Passed { get; private set; }
        public float Elapsed { get; private set; }
        public float Pulse { get; private set; }
        public Vector2 LastGate { get; private set; }

        public Course() => Reset();

        public void Reset()
        {
            State = Phase.Ready;
            Position = Start;
            Facing = (Gates[0] - Start).normalized;
            Passed = 0;
            Elapsed = Pulse = 0;
        }

        public void Pause()
        {
            if (State == Phase.Running) State = Phase.Paused;
            else if (State == Phase.Paused) State = Phase.Running;
        }

        public void Step(Vector2 direction, float seconds)
        {
            if (State == Phase.Paused) return;
            Pulse = Mathf.Max(0, Pulse - seconds);
            bool moving = direction.sqrMagnitude > 0.01f;
            if (State == Phase.Ready && moving) State = Phase.Running;
            if (State != Phase.Running) return;

            // Limit the integration step so a dropped frame cannot skip a gate.
            while (seconds > 0 && State == Phase.Running)
            {
                float dt = Mathf.Min(1f / 60, seconds);
                seconds -= dt;
                Elapsed += dt;
                if (Elapsed >= Limit)
                {
                    Elapsed = Limit;
                    State = Phase.Expired;
                    return;
                }
                if (moving)
                {
                    Facing = direction.normalized;
                    Vector2 next = Position + Facing * (278 * dt);
                    Position = new Vector2(Mathf.Clamp(next.x, -542, 542), Mathf.Clamp(next.y, -184, 174));
                }
                if ((Position - Gates[Passed]).sqrMagnitude <= 35 * 35)
                {
                    Pulse = 0.44f;
                    LastGate = Gates[Passed++];
                    if (Passed == Gates.Length) State = Phase.Finished;
                }
            }
        }
    }
}
