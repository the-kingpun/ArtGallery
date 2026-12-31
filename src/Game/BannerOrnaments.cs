using System;
using System.Linq;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>The metal parts of the banners. Sizes are in metres.</summary>
    internal static class BannerOrnaments
    {
        /// <summary>Adds a round body to the end of the rod. The points are the distance from the end and the thickness.</summary>
        private static void Turned(BannerMesh m, Vector3 end, float side, params Vector2[] points) =>
            m.Tube(Finish.Gold, points.Select(p => end + new Vector3(side * p.x, 0f, 0f)).ToArray(), points.Select(p => p.y).ToArray(), 14, 0.9f);

        private static Vector2 P(float x, float radius) => new Vector2(x, radius);

        public static void Knob(BannerMesh m, Vector3 end, float side) => Turned(m, end, side,
            P(-0.02f, 0.028f), P(-0.02f, 0.036f), P(-0.004f, 0.036f), P(0f, 0.026f), P(0.006f, 0.034f), P(0.02f, 0.047f), P(0.04f, 0.052f), P(0.06f, 0.047f), P(0.076f, 0.03f), P(0.082f, 0f));

        public static void Spear(BannerMesh m, Vector3 end, float side) => Turned(m, end, side,
            P(-0.03f, 0.024f), P(-0.03f, 0.036f), P(-0.016f, 0.04f), P(-0.01f, 0.028f), P(0.005f, 0.026f), P(0.01f, 0.044f), P(0.024f, 0.046f), P(0.03f, 0.026f),
            P(0.045f, 0.022f), P(0.055f, 0.034f), P(0.075f, 0.041f), P(0.11f, 0.034f), P(0.2f, 0.012f), P(0.245f, 0f));

        /// <summary>Four bent fingers around a bead.</summary>
        public static void Claw(BannerMesh m, Vector3 end, float side)
        {
            Turned(m, end, side, P(-0.03f, 0.024f), P(-0.03f, 0.034f), P(-0.014f, 0.036f), P(-0.008f, 0.027f), P(0.008f, 0.027f), P(0.016f, 0.04f), P(0.034f, 0.046f), P(0.05f, 0.036f), P(0.062f, 0f));
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 At(float x, float away) => end + new Vector3(side * x, Mathf.Sin(a) * away, Mathf.Cos(a) * away);
                m.Tube(Finish.Gold, new[] { At(0.025f, 0.02f), At(0.045f, 0.042f), At(0.07f, 0.056f), At(0.098f, 0.056f), At(0.122f, 0.043f), At(0.14f, 0.022f) },
                    new[] { 0.014f, 0.017f, 0.016f, 0.0125f, 0.008f, 0.001f }, 8, 0.95f);
            }
        }

        /// <summary>A pointed shield between two pairs of curved wings.</summary>
        public static void Wings(BannerMesh m, Vector3 at)
        {
            m.Tube(Finish.Gold, new[] { at, at + Vector3.up * 0.012f, at + Vector3.up * 0.03f }, new[] { 0.04f, 0.036f, 0.02f }, 12);
            m.Relief(at + Vector3.up * 0.02f, c =>
            {
                foreach (bool mirror in new[] { false, true })
                {
                    Carver half = c.At(0f, 0f, 0f, 1f, mirror);
                    half.Blade(0.02f, 0.06f, 20f, 0.17f, 0.062f, 75f, 0f, 0.014f);
                    half.Blade(0.02f, 0.045f, -12f, 0.135f, 0.05f, 95f, 0f, 0.013f);
                    half.Blade(0.012f, 0.1f, 48f, 0.105f, 0.045f, 60f, 0f, 0.013f);
                    half.Scroll(0.034f, 0.024f, 0.022f, 100f, -400f, 0.012f, 0.002f, 0.013f);
                }
                c.Blade(0f, 0.01f, 90f, 0.205f, 0.075f, 0f, 0.004f, 0.02f);
                c.Dome(0f, 0.085f, 0.03f, 0.04f, 0f, 0.012f, 0.018f, 12, 3);
                c.Dome(0f, 0.15f, 0.013f, 0.013f, 0f, 0.012f, 0.014f, 10);
            });
        }

        /// <summary>A low gable with scrolls, and two pairs of horns.</summary>
        public static void Horns(BannerMesh m, Vector3 at)
        {
            m.Relief(at, c =>
            {
                foreach (bool mirror in new[] { false, true })
                {
                    Carver half = c.At(0f, 0f, 0f, 1f, mirror);
                    // Strips from the foot to the slanted top make up the gable.
                    for (int i = 0; i < 6; i++)
                    {
                        float x = 0.012f + i * 0.026f, top = 0.165f - x * 0.78f;
                        half.Stem(new[] { new Vector2(x, 0.02f), new Vector2(x, top * 0.6f), new Vector2(x, top) }, 0.034f, 0.034f, 0f, 0.012f);
                    }
                    half.Stem(new[] { new Vector2(0f, 0.178f), new Vector2(0.05f, 0.142f), new Vector2(0.11f, 0.094f), new Vector2(0.165f, 0.05f), new Vector2(0.172f, 0.018f) }, 0.024f, 0.02f, 0.004f, 0.018f);
                    half.Stem(new[] { new Vector2(0f, 0.014f), new Vector2(0.09f, 0.01f), new Vector2(0.172f, 0.018f) }, 0.024f, 0.02f, 0.004f, 0.018f);
                    half.Scroll(0.042f, 0.06f, 0.026f, 90f, -420f, 0.012f, 0.011f, 0.012f);
                    half.Scroll(0.097f, 0.048f, 0.019f, 110f, -420f, 0.01f, 0.011f, 0.011f);
                    half.Blade(0.01f, 0.1f, 65f, 0.05f, 0.022f, -50f, 0.011f, 0.012f);
                }
                c.Dome(0f, 0.115f, 0.012f, 0.018f, 0f, 0.012f, 0.014f, 10);
            });
            foreach (float side in new[] { -1f, 1f })
            foreach (float size in new[] { 1f, 0.72f })
            {
                Vector3 At(float x, float y) => at + new Vector3(side * (0.13f + x * size + (1f - size) * -0.03f), 0.035f + y * size + (1f - size) * 0.075f, 0f);
                m.Tube(Finish.Gold, new[] { At(-0.02f, 0f), At(0.045f, 0.004f), At(0.092f, 0.035f), At(0.115f, 0.085f), At(0.108f, 0.14f), At(0.08f, 0.19f) },
                    new[] { 0.02f * size, 0.02f * size, 0.0175f * size, 0.0135f * size, 0.008f * size, 0.0005f }, 10, 0.95f);
            }
        }

        /// <summary>Two rings of four arcs with a square stud, near the upper corners.</summary>
        public static void Clasps(Carver carver, float width)
        {
            carver.Sides = true;
            foreach (float side in new[] { -1f, 1f })
            {
                Carver c = carver.At(side * width * 0.31f, -0.29f);
                var path = new Vector2[49];
                for (int i = 0; i < path.Length; i++)
                {
                    float a = i * 2f * Mathf.PI / (path.Length - 1f), r = 0.062f + 0.02f * Mathf.Cos(4f * a) + 0.008f * Mathf.Cos(8f * a);
                    path[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                }
                c.Stem(path, 0.016f, 0.016f, 0f, 0.012f);
                c.Dome(0f, 0f, 0.026f, 0.026f, 0f, 0f, 0.02f, 4, 1);
            }
        }
    }
}
