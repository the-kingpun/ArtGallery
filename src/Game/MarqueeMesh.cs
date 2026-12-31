using System;
using System.Collections.Generic;
using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>The light bulbs around a theatre sign. All of them are one model with one texture.</summary>
    internal static class MarqueeMesh
    {
        /// <summary>How many bulbs there are for each one that is lit.</summary>
        public const int Every = 3;
        /// <summary>From the picture to the middle of the bulbs, and the height of the band that they are on, in metres.</summary>
        private const float Middle = 0.105f, Band = 0.056f;
        private const float Spacing = 0.1f, Radius = 0.033f, Height = 0.03f, Glow = 0.045f;

        /// <summary>
        /// Where the bulbs are, clockwise as seen from the front, from the upper left corner. There is one in each corner,
        /// and the number can be divided by three, so that the lights go round without a gap.
        /// </summary>
        public static List<Vector2> Places(Shape shape)
        {
            float x = shape.Width / 2f + Middle, y = shape.Height / 2f + Middle, best = float.MaxValue;
            int across = 0, down = 0;
            for (int a = Mathf.FloorToInt(x * 2f / Spacing) - 1; a <= Mathf.CeilToInt(x * 2f / Spacing) + 1; a++)
            for (int d = Mathf.FloorToInt(y * 2f / Spacing) - 1; d <= Mathf.CeilToInt(y * 2f / Spacing) + 1; d++)
            {
                if ((a + d) % Every != 0) continue;
                float first = x * 2f / a, second = y * 2f / d;
                // Equally far apart on all sides comes first.
                float wrong = Mathf.Abs(first - second) * 2f + Mathf.Abs(first - Spacing) + Mathf.Abs(second - Spacing);
                if (wrong >= best) continue;
                best = wrong;
                across = a;
                down = d;
            }
            var places = new List<Vector2>();
            for (int i = 0; i < across; i++) places.Add(new Vector2(-x + x * 2f * i / across, y));
            for (int i = 0; i < down; i++) places.Add(new Vector2(x, y - y * 2f * i / down));
            for (int i = 0; i < across; i++) places.Add(new Vector2(x - x * 2f * i / across, -y));
            for (int i = 0; i < down; i++) places.Add(new Vector2(-x, -y + y * 2f * i / down));
            return places;
        }

        /// <summary>
        /// The part of the texture that a bulb shows. Only part 0 is lit. Each step moves the texture on by one part,
        /// which lights the next bulb clockwise.
        /// </summary>
        public static int Part(int bulb) => (Every - bulb % Every) % Every;

        public static MeshData Make(FrameStyle style, Shape shape)
        {
            const int around = 10;
            // From the rim of the bulb to its tip
            float[] steps = { 0f, 40f, 70f, 90f };
            var m = new MeshData();
            List<Vector2> places = Places(shape);
            float back = style.Behind - Band;
            for (int i = 0; i < places.Count; i++)
            {
                Vector2 at = places[i];
                float left = Part(i) / (float)Every;
                // Coordinates inside the part, from -1 to 1. The lower half of the texture is the glass, the upper half the glow.
                Vector2 Uv(float x, float y, bool glow) => new Vector2(left + (0.5f + x * 0.46f) / Every, (glow ? 0.75f : 0.25f) + y * 0.23f);

                m.Quad(Vector3.back, new[]
                {
                    new Vector3(at.x - Glow, at.y - Glow, back - 0.0008f), new Vector3(at.x + Glow, at.y - Glow, back - 0.0008f),
                    new Vector3(at.x + Glow, at.y + Glow, back - 0.0008f), new Vector3(at.x - Glow, at.y + Glow, back - 0.0008f)
                }, new[] { Uv(-1f, -1f, true), Uv(1f, -1f, true), Uv(1f, 1f, true), Uv(-1f, 1f, true) });

                var points = new Vector3[steps.Length, around + 1];
                var normals = new Vector3[steps.Length, around + 1];
                var uv = new Vector2[steps.Length, around + 1];
                for (int r = 0; r < steps.Length; r++)
                for (int c = 0; c <= around; c++)
                {
                    float up = steps[r] * Mathf.Deg2Rad, turn = c * 2f * Mathf.PI / around;
                    float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), wide = Mathf.Cos(up), high = Mathf.Sin(up);
                    points[r, c] = new Vector3(at.x + cos * wide * Radius, at.y + sin * wide * Radius, back - high * Height);
                    normals[r, c] = new Vector3(cos * wide, sin * wide, -high);
                    uv[r, c] = Uv(cos * wide, sin * wide, false);
                }
                m.Grid(points, uv, normals);
            }
            return m;
        }

        /// <summary>
        /// The frame: the mouldings go around in one piece, with round outer corners. Corners stay sharp near the picture.
        /// </summary>
        public static void Body(MeshData m, FrameStyle style, Shape shape)
        {
            const int steps = 6;
            float flat = style.Border - style.Round, w = shape.Width / 2f, h = shape.Height / 2f;
            int rows = 4 * (steps + 1) + 1;
            Vector2 Direction(int row)
            {
                row %= rows - 1;
                float a = (row / (steps + 1) * 90f + row % (steps + 1) * 90f / steps) * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            }
            Vector2 At(int row, float distance)
            {
                int corner = row % (rows - 1) / (steps + 1);
                var sign = new Vector2(corner == 0 || corner == 3 ? 1f : -1f, corner < 2 ? 1f : -1f);
                float straight = Mathf.Min(distance, flat);
                return new Vector2(sign.x * (w + straight), sign.y * (h + straight)) + Direction(row) * Mathf.Max(distance - flat, 0f);
            }

            foreach (Moulding moulding in style.Mouldings)
            {
                m.Part = Array.IndexOf(style.Finishes, moulding.Finish);
                for (int i = 0; i + 1 < moulding.Points.Length; i++)
                {
                    Vector3 a = moulding.Points[i], b = moulding.Points[i + 1];
                    Vector2 normal = new Vector2(a.y - b.y, b.x - a.x).normalized;
                    var points = new Vector3[rows, 2];
                    var normals = new Vector3[rows, 2];
                    var uv = new Vector2[rows, 2];
                    float run = 0f;
                    for (int r = 0; r < rows; r++)
                    {
                        if (r > 0) run += (At(r, flat) - At(r - 1, flat)).magnitude + 0.02f;
                        Vector2 outwards = Direction(r);
                        for (int c = 0; c < 2; c++)
                        {
                            Vector3 p = c == 0 ? a : b;
                            Vector2 at = At(r, p.x);
                            points[r, c] = new Vector3(at.x, at.y, style.Behind - p.y);
                            normals[r, c] = new Vector3(outwards.x * normal.x, outwards.y * normal.x, -normal.y);
                            uv[r, c] = new Vector2(p.z, run);
                        }
                    }
                    m.Grid(points, uv, normals);
                }
            }
            var back = new Vector3[rows, 2];
            var flatNormals = new Vector3[rows, 2];
            var dark = new Vector2[rows, 2];
            for (int r = 0; r < rows; r++)
            {
                Vector2 edge = At(r, style.Border);
                back[r, 0] = new Vector3(0f, 0f, style.Behind);
                back[r, 1] = new Vector3(edge.x, edge.y, style.Behind);
                flatNormals[r, 0] = flatNormals[r, 1] = Vector3.forward;
                dark[r, 0] = dark[r, 1] = new Vector2(0.05f, r * 0.1f);
            }
            m.Grid(back, dark, flatNormals);
        }
    }
}
