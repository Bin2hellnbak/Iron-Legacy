using UnityEngine;

namespace Titanium.Trial
{
    // Dark instrument panel, ice-white glider, warm target against cool edge lights.
    internal static class Palette
    {
        public static readonly Color Ink = Hex("08111F"), Field = Hex("102137"), GridLine = Hex("25405B"),
            Ice = Hex("EEF9FF"), Cyan = Hex("50E6DB"), Slate = Hex("9EB6CF"), Amber = Hex("FFBB5B");

        static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color c);
            return c;
        }

        public static Color Fade(Color c, float alpha) => new(c.r, c.g, c.b, alpha);
    }
}
