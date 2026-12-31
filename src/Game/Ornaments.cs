using System;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>The ornaments of each carved frame. Sizes are in metres, for a picture with the given width and height.</summary>
    internal static class Ornaments
    {
        /// <summary>
        /// Calls an action for each side of the frame. X goes along the side, from its middle, and Y away from the picture.
        /// </summary>
        /// <param name="draw">Gets the drawing and half the length of the side of the picture.</param>
        private static void Sides(Carver carver, float width, float height, Action<Carver, float> draw)
        {
            float w = width / 2f, h = height / 2f;
            draw(carver.Axes(new Vector2(0f, h), Vector2.right, Vector2.up), w);
            draw(carver.Axes(new Vector2(0f, -h), Vector2.left, Vector2.down), w);
            draw(carver.Axes(new Vector2(w, 0f), Vector2.down, Vector2.right), h);
            draw(carver.Axes(new Vector2(-w, 0f), Vector2.up, Vector2.left), h);
        }

        /// <summary>Calls an action for both halves of each corner. X and Y go away from the picture, from its corner.</summary>
        private static void Corners(Carver carver, float width, float height, Action<Carver> whole, Action<Carver> half)
        {
            foreach (float x in new[] { -1f, 1f })
            foreach (float y in new[] { -1f, 1f })
            {
                Carver corner = carver.Axes(new Vector2(x * width / 2f, y * height / 2f), new Vector2(x, 0f), new Vector2(0f, y));
                whole?.Invoke(corner);
                if (half == null) continue;
                half(corner);
                half(corner.Swapped());
            }
        }

        /// <summary>Repeats something along a side, with about the given distance, up to the corners.</summary>
        private static void Row(float half, float distance, Action<float> draw)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(2f * half / distance));
            for (int i = 0; i < count; i++) draw((i + 0.5f) * 2f * half / count - half);
        }

        public static void Carved(Carver carver, float width, float height)
        {
            carver.Dark = 0.25f;
            carver.Bright = 0.85f;
            Sides(carver, width, height, (side, half) =>
            {
                Row(half + 0.006f, 0.022f, x => side.Dome(x, 0.017f, 0.0065f, 0.01f, 0f, 0.052f, 0.0075f, 6));
                Row(half + 0.092f, 0.05f, x =>
                {
                    side.Blade(x, 0.094f, 90f, 0.043f, 0.021f, 0f, 0.0615f, 0.0105f);
                    side.Blade(x + 0.006f, 0.095f, 52f, 0.034f, 0.011f, 55f, 0.0605f, 0.009f);
                    side.Blade(x - 0.006f, 0.095f, 128f, 0.034f, 0.011f, -55f, 0.0605f, 0.009f);
                    side.Dome(x + 0.025f, 0.099f, 0.005f, 0.005f, 0f, 0.061f, 0.007f, 6);
                });
            });
            Corners(carver, width, height, corner => corner.Blade(0.09f, 0.09f, 45f, 0.064f, 0.03f, 0f, 0.0615f, 0.012f), null);
        }

        public static void Gilded(Carver carver, float width, float height)
        {
            carver.Dark = 0.22f;
            Sides(carver, width, height, (side, half) =>
            {
                Row(half + 0.012f, 0.052f, x =>
                {
                    side.Dome(x, 0.039f, 0.0165f, 0.0165f, 0f, 0.05f, 0.013f);
                    side.Dome(x, 0.0185f, 0.013f, 0.005f, 0f, 0.05f, 0.008f, 6);
                    side.Dome(x, 0.0595f, 0.013f, 0.005f, 0f, 0.05f, 0.008f, 6);
                });
            });
            carver.Sides = true;
            Sides(carver, width, height, (side, half) =>
            {
                Fleur(side.At(0f, 0.112f), 0.05f);
                // Leaves along the outer edge, from the middle to the corners. As many as fit.
                float room = half - 0.13f;
                int count = Mathf.Max(1, Mathf.RoundToInt(room / 0.24f));
                float step = room / count;
                for (int i = 0; i < count; i++)
                    foreach (bool mirror in new[] { false, true })
                    {
                        Carver leaf = side.At(0f, 0f, 0f, 1f, mirror);
                        leaf.Acanthus(0.015f + i * step, 0.205f, 24f, step * 1.35f, 0.145f, -34f, 0.046f, 0.019f);
                    }
                side.Blade(0f, 0.195f, 90f, 0.12f, 0.07f, 0f, 0.05f, 0.02f);
            });
            Corners(carver, width, height,
                corner =>
                {
                    corner.Flower(0.232f, 0.232f, 0.085f, 7, 45f, 0.054f, 0.018f);
                    corner.Blade(0.12f, 0.12f, 45f, 0.1f, 0.055f, 0f, 0.048f, 0.018f);
                },
                half =>
                {
                    // Two snails beside each corner, with leaves that roll out of them along the side.
                    half.Scroll(0.055f, 0.225f, 0.083f, -20f, 560f, 0.034f, 0.052f, 0.024f);
                    half.Acanthus(-0.005f, 0.2f, 192f, 0.21f, 0.15f, -26f, 0.05f, 0.02f);
                    half.Blade(0.03f, 0.29f, 160f, 0.1f, 0.042f, 38f, 0.05f, 0.02f);
                    half.Blade(0.1f, 0.285f, 100f, 0.055f, 0.036f, -50f, 0.05f, 0.02f);
                    half.Blade(0.175f, 0.27f, 80f, 0.065f, 0.04f, 30f, 0.052f, 0.02f);
                    half.Blade(0.235f, 0.27f, 72f, 0.062f, 0.042f, -25f, 0.052f, 0.02f);
                    half.Scroll(-0.012f, 0.135f, 0.03f, 90f, -420f, 0.014f, 0.052f, 0.014f);
                });
        }

        /// <summary>A lily that points away from the picture.</summary>
        private static void Fleur(Carver c, float height)
        {
            c.Blade(0f, 0.015f, 90f, 0.085f, 0.036f, 0f, height, 0.02f);
            foreach (bool mirror in new[] { false, true })
            {
                Carver half = c.At(0f, 0f, 0f, 1f, mirror);
                half.Blade(0.004f, 0.015f, 62f, 0.075f, 0.024f, -95f, height, 0.016f);
                half.Scroll(0.043f, 0.043f, 0.015f, 110f, -330f, 0.01f, height, 0.013f);
                half.Scroll(0.014f, -0.004f, 0.013f, 100f, -330f, 0.009f, height, 0.012f);
            }
            c.Dome(0f, 0.018f, 0.017f, 0.007f, 0f, height + 0.006f, 0.016f);
        }

        /// <summary>Places on a side that have an ornament, from the middle outwards. The corners are not in it.</summary>
        private static float[] Stops(float half) => half > 0.95f ? new[] { -0.5f, 0f, 0.5f } : new[] { 0f };

        public static float BaroqueSwing(float half, float at)
        {
            float nearest = 1f - Mathf.Abs(at);
            float gap = half > 0.95f ? 0.25f : 0.5f;
            foreach (float stop in Stops(half)) nearest = Mathf.Min(nearest, Mathf.Abs(at - stop));
            float away = 1f - Mathf.Clamp01(nearest / gap);
            return 0.024f * away * away;
        }

        public static void Baroque(Carver carver, float width, float height)
        {
            carver.Dark = 0.12f;
            carver.Bright = 0.95f;
            Sides(carver, width, height, (side, half) => Row(half + 0.024f, 0.036f, x =>
            {
                side.Blade(x - 0.013f, 0.0315f, 22f, 0.031f, 0.0125f, -10f, 0.047f, 0.009f);
                side.Dome(x + 0.018f, 0.0435f, 0.004f, 0.004f, 0f, 0.047f, 0.007f, 6);
            }));
            carver.Sides = true;
            Sides(carver, width, height, (side, half) =>
            {
                foreach (float stop in Stops(half))
                {
                    // The moulding is wider at its ends than at the picture.
                    Carver c = side.At(stop * (half + 0.17f), 0.155f, 0f, 1.35f);
                    Shell(c, 0.062f);
                    foreach (bool mirror in new[] { false, true })
                    {
                        Carver h = c.At(0f, 0f, 0f, 1f, mirror);
                        h.Scroll(0.075f, 0.012f, 0.028f, 150f, -400f, 0.014f, 0.06f, 0.014f);
                        h.Blade(0.045f, 0.05f, 12f, 0.1f, 0.026f, -30f, 0.058f, 0.014f);
                        h.Blade(0.09f, 0.035f, 8f, 0.075f, 0.022f, 25f, 0.058f, 0.012f);
                        h.Blade(0.05f, -0.03f, -30f, 0.06f, 0.02f, 75f, 0.056f, 0.012f);
                        h.Scroll(0.098f, -0.022f, 0.013f, 200f, 330f, 0.009f, 0.054f, 0.011f);
                    }
                }
            });
            Corners(carver, width, height,
                corner => Shell(corner.At(0.165f, 0.165f, -45f, 1.4f), 0.066f),
                corner =>
                {
                    Carver half = corner.At(-0.047f, -0.05f, 0f, 1.27f);
                    half.Scroll(0.075f, 0.19f, 0.03f, 20f, 420f, 0.015f, 0.06f, 0.014f);
                    half.Blade(0.115f, 0.215f, 166f, 0.115f, 0.03f, 22f, 0.058f, 0.015f);
                    half.Blade(0.05f, 0.205f, 172f, 0.095f, 0.024f, -26f, 0.058f, 0.013f);
                    half.Blade(0.12f, 0.12f, 150f, 0.07f, 0.024f, -60f, 0.055f, 0.013f);
                    half.Blade(0.15f, 0.215f, 95f, 0.03f, 0.026f, 40f, 0.056f, 0.014f);
                });
        }

        /// <summary>A stone in a ring of small petals.</summary>
        private static void Shell(Carver c, float height)
        {
            for (int i = 0; i < 14; i++)
            {
                float a = i * 360f / 14f, r = a * Mathf.Deg2Rad;
                c.Blade(Mathf.Cos(r) * 0.024f, Mathf.Sin(r) * 0.026f, a, 0.032f, 0.0155f, 0f, height - 0.004f, 0.012f);
            }
            c.Dome(0f, 0f, 0.03f, 0.034f, 0f, height - 0.003f, 0.008f, 14);
            c.Dome(0f, 0f, 0.018f, 0.024f, 0f, height + 0.001f, 0.013f, 10, 3);
        }

        public static void Oval(Carver carver, float width, float height)
        {
            const float board = 0.054f;
            carver.Dark = 0.15f;
            Sides(carver, width, height, (side, half) => Row(half + 0.1f, 0.0195f, x => side.Dome(x, 0.1f, 0.0068f, 0.0068f, 0f, 0.051f, 0.0095f, 6)));

            float w = width / 2f, h = height / 2f;
            foreach (float x in new[] { -1f, 1f })
            foreach (float y in new[] { -1f, 1f })
            {
                Carver quarter = carver.Axes(Vector2.zero, new Vector2(x, 0f), new Vector2(0f, y));
                Vine(quarter, w, h, board);
                // The middle between the oval and the corner. In long frames it is farther from the oval, not from the corner.
                var corner = new Vector2(w + 0.09f, h + 0.09f);
                Roses(quarter.At(corner.x - 0.152f, corner.y - 0.152f, 0f, 1.22f), board, corner.y > corner.x * 1.01f, corner.x > corner.y * 1.01f);
            }
            Sides(carver, width, height, (side, half) =>
            {
                side.Flower(0f, 0.032f, 0.032f, 5, 90f, board + 0.004f, 0.012f);
                foreach (bool mirror in new[] { false, true })
                {
                    Carver leaf = side.At(0f, 0f, 0f, 1f, mirror);
                    leaf.Blade(0.02f, 0.045f, 38f, 0.045f, 0.018f, -20f, board, 0.01f);
                    leaf.Blade(0.028f, 0.036f, 12f, 0.055f, 0.018f, 25f, board, 0.01f);
                }
            });
        }

        /// <summary>A thin twig with leaves along a quarter of the oval.</summary>
        private static void Vine(Carver c, float w, float h, float board)
        {
            const float gap = 0.014f;
            int count = Mathf.Max(5, Mathf.RoundToInt((w + h) * 0.8f / 0.11f));
            var path = new Vector2[count * 6 + 1];
            for (int i = 0; i < path.Length; i++) path[i] = Edge(w, h, i / (path.Length - 1f), gap + 0.005f * Mathf.Sin(i * Mathf.PI / 3f));
            c.Stem(path, 0.0085f, 0.0085f, board, 0.008f);
            for (int i = 1; i < count; i++)
            {
                float t = i / (float)count;
                Vector2 at = Edge(w, h, t, gap), next = Edge(w, h, t + 0.01f, gap);
                float along = Mathf.Atan2(next.y - at.y, next.x - at.x) * Mathf.Rad2Deg;
                // From the flowers in the middle of the sides towards the roses in the corner.
                bool back = t > 0.5f;
                c.Blade(at.x, at.y, back ? along + 180f + 42f : along - 42f, 0.05f, 0.02f, back ? -25f : 25f, board, 0.01f);
                if (i % 2 == 0) c.Blade(at.x, at.y, back ? along + 180f + 8f : along - 8f, 0.045f, 0.017f, back ? 20f : -20f, board, 0.01f);
            }
        }

        /// <summary>A point beside a quarter of the oval, from its side (0) to its top (1).</summary>
        private static Vector2 Edge(float w, float h, float t, float gap)
        {
            float a = t * Mathf.PI / 2f;
            Vector2 normal = new Vector2(Mathf.Cos(a) / w, Mathf.Sin(a) / h).normalized;
            return new Vector2(Mathf.Cos(a) * w, Mathf.Sin(a) * h) + normal * gap;
        }

        private static void Roses(Carver c, float board, bool tall, bool wide)
        {
            foreach (bool swap in new[] { false, true })
            {
                Carver half = swap ? c.Swapped() : c;
                half.Blade(0.03f, 0.04f, 62f, 0.085f, 0.03f, 25f, board, 0.011f);
                half.Blade(0.045f, 0.045f, 48f, 0.085f, 0.028f, -14f, board, 0.011f);
                half.Blade(0.0f, 0.055f, 100f, 0.075f, 0.028f, 20f, board, 0.011f);
                half.Blade(-0.03f, 0.05f, 125f, 0.07f, 0.026f, 30f, board, 0.011f);
                half.Blade(-0.035f, 0.035f, 165f, 0.06f, 0.024f, -30f, board, 0.011f);
                // A bud on a stalk. The stalk is longer where a long frame has more room.
                bool longer = swap ? wide : tall;
                float reach = longer ? 0.13f : 0.085f;
                half.Stem(new[] { new Vector2(0.03f, -0.03f), new Vector2(0.055f, -0.03f - reach * 0.5f), new Vector2(0.06f, -0.03f - reach) }, 0.008f, 0.006f, board, 0.008f);
                half.Dome(0.06f, -0.038f - reach, 0.014f, 0.019f, 0f, board, 0.018f);
                half.Blade(0.052f, -0.022f - reach, -110f, 0.036f, 0.014f, 30f, board, 0.014f);
                half.Blade(0.068f, -0.022f - reach, -70f, 0.036f, 0.014f, -30f, board, 0.014f);
                half.Blade(0.05f, -0.03f - reach * 0.4f, -25f, 0.045f, 0.018f, 25f, board, 0.01f);
            }
            c.Rose(0.034f, -0.026f, 0.045f, 10f, board, 0.021f);
            c.Rose(-0.026f, 0.034f, 0.045f, 50f, board, 0.021f);
            c.Rose(0.044f, 0.044f, 0.047f, 30f, board + 0.002f, 0.022f);
        }
    }
}
