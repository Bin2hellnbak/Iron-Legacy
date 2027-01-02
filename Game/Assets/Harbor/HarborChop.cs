using UnityEngine;

namespace Titanium.Harbor
{
    // Periodic spatial noise, filtered more strongly across the wind to make
    // broken crests. Bake slopes once so distant wave energy can mip to flat.
    static class HarborChop
    {
        const int Size = 256;
        const int Mask = Size - 1;
        static Texture2D slopes;

        public static Texture2D Get()
        {
            if (slopes) return slopes;
            var random = new System.Random(54203);
            var field = new float[Size * Size];
            var temp = new float[field.Length];
            for (int i = 0; i < field.Length; i++)
                field[i] = (float)random.NextDouble() - .5f;
            // Wrapped binomial blur. Step 2 adds broader structure without
            // giving the texture a preferred wavelength.
            foreach (int step in new[] { 1, 1, 2 })
            {
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int row = y * Size;
                    temp[row+x] = .25f * (field[row+((x-step)&Mask)] + 2*field[row+x] + field[row+((x+step)&Mask)]);
                }
                int offset = (step == 2 ? 3 : 1) * Size;
                for (int i = 0; i < field.Length; i++)
                {
                    field[i] = .25f * (temp[(i-offset)&(field.Length-1)] + 2*temp[i] + temp[(i+offset)&(field.Length-1)]);
                }
            }

            var data = new byte[2 * field.Length];
            const float gain = 3.3f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = y * Size + x;
                float dx = field[y*Size+((x+1)&Mask)] - field[y*Size+((x-1)&Mask)];
                float dy = field[(i+Size)&(field.Length-1)] - field[(i-Size)&(field.Length-1)];
                data[2*i] = Encode(dx * gain);
                data[2*i+1] = Encode(dy * gain);
            }
            slopes = new Texture2D(Size, Size, TextureFormat.RG16, true, true)
            {
                name = "Harbour wave slopes", wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            slopes.SetPixelData(data, 0);
            slopes.Apply(true, true);
            return slopes;
        }

        static byte Encode(float value) => (byte)Mathf.Clamp(Mathf.RoundToInt(128 + value*255), 0, 255);
    }
}
