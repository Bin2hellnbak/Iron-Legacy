using UnityEngine;
using UnityEngine.UI;
using static Titanium.Trial.Palette;

namespace Titanium.Trial
{
    public sealed class TrackGraphic : MaskableGraphic
    {
        public Course Course { get; set; }
        VertexHelper mesh;
        static Vector2 At(float degrees) => new(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        void Tri(Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
        }

        void Line(Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 n = Vector2.Perpendicular((b - a).normalized) * (width * 0.5f);
            Tri(a + n, b + n, b - n, tint);
            Tri(a + n, b - n, a - n, tint);
        }

        void Bar(float x, float y, float length, float height, Color tint)
            => Line(new Vector2(x, y), new Vector2(x + length, y), height, tint);

        void Ring(Vector2 p, float radius, float width, Color tint, float angle = 0, int count = 60)
        {
            for (int i = 0; i < count; ++i)
                Line(p + At(angle + i * 6) * radius, p + At(angle + (i + 1) * 6) * radius, width, tint);
        }

        void Route(Vector2 start, Vector2 end, Color color)
        {
            var d = (end - start).normalized;
            for (float i = 54; i < Vector2.Distance(start, end) - 59; i += 17)
                Line(start + d * i, start + d * (i + 8), 2.5f, color);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Course == null) return;
            mesh = vh;
            float t = Time.unscaledTime;
            Bar(-640, 0, 1280, 720, Ink);
            Bar(-572, -5, 1144, 438, Field);
            for (int x = -540; x <= 540; x += 60)
                Line(new(x, -221), new(x, 211), 1, Fade(GridLine, 0.56f));
            for (int y = -180; y <= 180; y += 60)
                Bar(-569, y, 1138, 1, Fade(GridLine, 0.56f));
            for (int x = -540; x <= 540; x += 120)
                for (int y = -180; y <= 180; y += 120)
                    Bar(x - 2, y, 4, 4, GridLine);

            for (int i = -1; i <= 1; i += 2)
            {
                float edge = -5 + 218 * i;
                Bar(-572, edge, 1144, 2, GridLine);
                for (int j = -1; j <= 1; j += 2)
                {
                    Vector2 p = new(j * 571, edge);
                    Line(p, p + Vector2.left * (j * 23), 3, Slate);
                    Line(p, p + Vector2.down * (i * 23), 3, Slate);
                }
            }
            // Twin slashes mark the start of the instrument strip.
            for (int i = 0; i < 3; i++)
                Line(new(-566 + i * 13, 272), new(-551 + i * 13, 304), 8, i == 0 ? Ice : Cyan);
            Bar(-572, -246, 1144, 5, GridLine);
            Bar(-572, -246, Mathf.Max(0, 1144 * (1 - Course.Elapsed / Course.Limit)), 5,
                Course.Elapsed > 9 ? Amber : Cyan);
            for (int i = 0; i < Course.Gates.Length; i++)
            {
                Vector2 p = Course.Gates[i];
                bool active = i == Course.Passed;
                Color c = active ? Amber : i < Course.Passed ? Cyan : Slate;
                Route(i == 0 ? Course.Start : Course.Gates[i - 1], p, Fade(c, active ? 0.74f : 0.38f));
                Ring(p, 32, 2, Fade(c, 0.33f));
                Ring(p, 37, active ? 5 : 2, c);
                if (!active) continue;
                Ring(p, 40, 14, Fade(c, 0.08f));
                Ring(p, 50 + Mathf.Sin(4 * t) * 3, 2, Fade(c, 0.42f));
                for (int j = 0; j < 4; j++) Ring(p, 45, 3, c, t * 36 + j * 90, 4);
            }

            if (Course.Pulse > 0)
            {
                float f = Course.Pulse / 0.44f;
                Ring(Course.LastGate, 102 - f * 64, 4 * f, Fade(Cyan, f));
                for (int i = 0; i < 14; ++i)
                {
                    Vector2 d = At(i * 360f / 14);
                    Vector2 p = Course.LastGate + d * (115 - 68 * f);
                    Line(p, p + d * (14 * f), 2, Fade(Ice, f));
                }
            }

            Vector2 ship = Course.Position, forward = Course.Facing, side = Vector2.Perpendicular(forward);
            float jet = Course.State == Phase.Running ? 49 + 7 * Mathf.Sin(25 * t) : 27;
            Vector2 tail = ship - forward * 9;
            Tri(tail + side * 8, ship - forward * jet, tail - side * 8, Fade(Cyan, 0.4f));
            Tri(tail + side * 4, ship - forward * (jet * 0.8f), tail - side * 4, Cyan);
            Tri(ship + forward * 23, tail, ship - forward * 15 + side * 16, Ice);
            Tri(ship + forward * 23, tail, ship - forward * 15 - side * 16, Cyan);
            if (Course.State == Phase.Ready) Ring(ship, 32 + 2 * Mathf.Sin(4 * t), 2, Fade(Cyan, 0.4f));
            if (Course.State is Phase.Paused or Phase.Expired or Phase.Finished)
            {
                Bar(-572, -5, 1144, 435, Fade(Ink, 0.86f));
                Bar(-25, 85, 50, 4, Course.State == Phase.Expired ? Amber : Cyan);
            }
        }
    }
}
