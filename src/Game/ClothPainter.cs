using UnityEngine;

namespace ArtGallery
{
    /// <summary>Puts an image on cloth. This runs beside the game, so it uses nothing that belongs to it.</summary>
    internal static class ClothPainter
    {
        /// <param name="folds">Shading in red (128 changes nothing) and the outline in alpha. See tools/make_banners.py.</param>
        /// <param name="times">How many times finer the result is than the folds.</param>
        /// <param name="trim">Painted on the cloth, or null.</param>
        /// <param name="picture">The image in its place, in the size of the result, or null.</param>
        /// <param name="scale">With the offset: turns a place on the cloth into one on the image. The image covers only what is between 0 and 1.</param>
        public static Color32[] Paint(Color32[] folds, int width, int height, int times, Color32 cloth, Color32[] trim, Color32[] picture, Vector2 scale, Vector2 offset)
        {
            int wide = width * times, tall = height * times;
            var result = new Color32[wide * tall];
            for (int y = 0; y < tall; y++)
            {
                float v = (y + 0.5f) / tall * scale.y + offset.y;
                bool row = picture != null && v >= 0f && v <= 1f;
                // Between two rows and columns of the folds
                float fy = Mathf.Clamp((y + 0.5f) / times - 0.5f, 0f, height - 1f);
                int y0 = (int)fy, y1 = y0 + 1 < height ? y0 + 1 : y0;
                fy -= y0;
                for (int x = 0; x < wide; x++)
                {
                    int i = y * wide + x;
                    float shade, alpha;
                    if (times == 1)
                    {
                        shade = folds[i].r;
                        alpha = folds[i].a;
                    }
                    else
                    {
                        float fx = Mathf.Clamp((x + 0.5f) / times - 0.5f, 0f, width - 1f);
                        int x0 = (int)fx, x1 = x0 + 1 < width ? x0 + 1 : x0;
                        fx -= x0;
                        Color32 a = folds[y0 * width + x0], b = folds[y0 * width + x1], c = folds[y1 * width + x0], d = folds[y1 * width + x1];
                        shade = (a.r + (b.r - a.r) * fx) * (1f - fy) + (c.r + (d.r - c.r) * fx) * fy;
                        alpha = (a.a + (b.a - a.a) * fx) * (1f - fy) + (c.a + (d.a - c.a) * fx) * fy;
                    }
                    float red = cloth.r, green = cloth.g, blue = cloth.b;
                    if (trim != null) Cover(trim[times == 1 ? i : y / times * width + x / times], ref red, ref green, ref blue);
                    float u = (x + 0.5f) / wide * scale.x + offset.x;
                    if (row && u >= 0f && u <= 1f) Cover(picture[i], ref red, ref green, ref blue);
                    shade /= 128f;
                    result[i] = new Color32(Limit(red * shade), Limit(green * shade), Limit(blue * shade), Limit(alpha));
                }
            }
            return result;
        }

        private static void Cover(Color32 over, ref float red, ref float green, ref float blue)
        {
            float a = over.a / 255f;
            red += (over.r - red) * a;
            green += (over.g - green) * a;
            blue += (over.b - blue) * a;
        }

        private static byte Limit(float value) => value <= 0f ? (byte)0 : value >= 255f ? (byte)255 : (byte)(value + 0.5f);

        /// <summary>The form of normal map that the game's shader reads: X times alpha, and Y.</summary>
        public static Color32[] Slant(Color32[] folds)
        {
            var result = new Color32[folds.Length];
            for (int i = 0; i < result.Length; i++) result[i] = new Color32(folds[i].g, folds[i].b, 255, 255);
            return result;
        }
    }
}
