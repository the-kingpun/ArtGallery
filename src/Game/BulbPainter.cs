using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Draws the textures of the light bulbs. They have three parts side by side, of which only the first is lit. The lower
    /// half is the glass of a bulb seen from the front, the upper half is the light that it throws on the sign.
    /// </summary>
    internal static class BulbPainter
    {
        public const int Part = 64, Width = Part * MarqueeMesh.Every, Height = Part * 2;
        /// <summary>The middle of assets/marquee.png, which the glow has to blend with.</summary>
        private static readonly Color32 Band = new Color32(232, 134, 18, 255);

        /// <summary>The distance from the middle of a part, where 1 is the edge of the model.</summary>
        private static float Distance(int x, int y) =>
            new Vector2((x % Part + 0.5f - Part / 2f) / (Part * 0.46f), (y % Part + 0.5f - Part / 2f) / (Part * 0.46f)).magnitude;

        /// <summary>What the bulbs look like in daylight.</summary>
        public static Color32[] Surface()
        {
            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float r = Distance(x, y);
                // On the band, a dark ring where the bulb is screwed in
                pixels[y * Width + x] = y < Part ? Mix(new Color32(238, 230, 212, 255), new Color32(150, 128, 98, 255), Mathf.Clamp01(r * r * r))
                    : Mix(new Color32(96, 40, 10, 255), Band, Mathf.Clamp01((r - 0.7f) / 0.12f));
            }
            return pixels;
        }

        /// <summary>The light itself, in the given color.</summary>
        public static Color32[] Light(string hex)
        {
            HexColor.Split(hex, out byte red, out byte green, out byte blue);
            Color32 color = new Color32(red, green, blue, 255), black = new Color32(0, 0, 0, 255);
            float most = Mathf.Max(red, Mathf.Max(green, blue)) / 255f;
            // The middle of a bulb is almost white, unless the color is so dark that the light is nearly off.
            var white = new Color32((byte)(255 * most), (byte)(255 * most), (byte)(255 * most), 255);
            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float r = Distance(x, y);
                Color32 c;
                if (y < Part) c = x < Part ? Mix(Mix(color, white, 0.7f), color, Mathf.Clamp01(r * 1.15f)) : Mix(black, color, 0.12f);
                else
                {
                    float fade = Mathf.Clamp01(1f - (r - 0.55f) / 0.45f);
                    c = x < Part ? Mix(black, color, 0.75f * fade) : black;
                }
                pixels[y * Width + x] = c;
            }
            return pixels;
        }

        private static Color32 Mix(Color32 a, Color32 b, float t) =>
            new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);
    }
}
