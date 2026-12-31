using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>Builds the models of banners. The front is the -Z side, as for frames.</summary>
    internal sealed class BannerMesh
    {
        /// <summary>Thickness of the pole, and how far the rod is from the wall. The game's own beam is as far.</summary>
        public const float Pole = 0.038f, Wall = 0.1f;
        /// <summary>The parts of the model, in order.</summary>
        public static readonly Finish[] Finishes = { Finish.Gold, Finish.Dark };

        public readonly MeshData Data = new MeshData(Finishes.Length);

        public static float PoleHeight(BannerStyle style) => 0.3f - style.Bottom;

        /// <summary>The middle of the rod, measured from the origin of the piece: the rod itself, or the foot of the pole.</summary>
        public static Vector3 RodAt(BannerStyle style, bool pole) =>
            pole ? new Vector3(0f, PoleHeight(style), -Pole - (style.Rod > 0f ? style.Rod + 0.025f : 0.1f)) : Vector3.zero;

        /// <summary>Everything but the cloth and the game's own beam.</summary>
        public static MeshData Body(BannerStyle style, bool pole)
        {
            var m = new BannerMesh();
            Vector3 rod = RodAt(style, pole);
            if (style.Rod > 0f)
            {
                var end = new Vector3(style.Reach, 0f, 0f);
                m.Tube(style.RodFinish, new[] { rod - end, rod + end }, new[] { style.Rod, style.Rod }, 12, 0.75f);
                foreach (float side in new[] { -1f, 1f })
                {
                    style.Tip(m, rod + end * side, side);
                    if (pole) continue;
                    // Holds the rod on the wall, beside the cloth.
                    Vector3 at = rod + new Vector3(side * (style.Width / 2f + 0.045f), 0f, 0f), wall = at + new Vector3(0f, 0f, Wall);
                    m.Tube(Finish.Dark, new[] { at, wall }, new[] { 0.013f, 0.013f }, 8);
                    m.Tube(Finish.Dark, new[] { wall - Vector3.forward * 0.012f, wall - Vector3.forward * 0.012f, wall }, new[] { 0f, 0.034f, 0.038f }, 10);
                    m.Tube(style.RodFinish, new[] { at - Vector3.right * 0.013f, at - Vector3.right * 0.013f, at + Vector3.right * 0.013f, at + Vector3.right * 0.013f },
                        new[] { style.Rod, style.Rod + 0.008f, style.Rod + 0.008f, style.Rod }, 12, 0.6f);
                }
            }
            if (pole)
            {
                float top = rod.y + 0.05f;
                m.Tube(Finish.Dark, new[] { new Vector3(0f, -0.05f, 0f), new Vector3(0f, top, 0f) }, new[] { Pole, Pole * 0.9f }, 12);
                // A band where the rod is tied on, and a cap
                foreach (float y in new[] { rod.y - 0.075f, rod.y + 0.03f })
                    m.Ring(new Vector3(0f, y, 0f), Vector3.up, 0.018f, Pole + 0.007f);
                m.Tube(Finish.Gold, new[] { new Vector3(0f, top - 0.01f, 0f), new Vector3(0f, top + 0.005f, 0f), new Vector3(0f, top + 0.02f, 0f), new Vector3(0f, top + 0.02f, 0f) },
                    new[] { Pole + 0.004f, Pole + 0.008f, Pole * 0.6f, 0f }, 12);
                m.Tube(Finish.Dark, new[] { new Vector3(0f, rod.y, 0f), new Vector3(0f, rod.y, rod.z) }, new[] { 0.018f, 0.018f }, 8);
                if (style.Crest != null) style.Crest(m, new Vector3(0f, top + 0.01f, 0f));
                else m.Ball(new Vector3(0f, top + 0.05f, 0f), 0.042f);
            }
            else style.Crest?.Invoke(m, rod + new Vector3(0f, style.Rod * 0.5f, 0f));
            return m.Data;
        }

        /// <summary>
        /// The cloth, measured from the middle of the rod. The game's shader moves it in the wind and pushes it away from
        /// players, and keeps the distance of each point to the origin, so the origin has to be where the cloth hangs.
        /// </summary>
        public static MeshData Cloth(BannerStyle style)
        {
            const int columns = 9;
            float arc = style.Rod > 0f ? Mathf.PI * style.Front : 0f;
            var along = new List<float>();
            if (arc > 0f) for (int i = 0; i < 6; i++) along.Add(arc * i / 6f);
            // Metal on the cloth holds it still and needs it to follow closely.
            for (float held = 0f; held < style.Held; held += 0.1f) along.Add(arc + held);
            // As far apart as in the game's banners. The shader's waves are short, and with more rows the cloth would shiver
            // in small zigzags where the game's banners swing.
            float rest = style.Length - arc - style.Held;
            int rows = Mathf.RoundToInt(rest / 0.45f);
            for (int i = 0; i <= rows; i++) along.Add(arc + style.Held + rest * i / rows);

            var points = new Vector3[along.Count, columns];
            var normals = new Vector3[along.Count, columns];
            var uv = new Vector2[along.Count, columns];
            for (int r = 0; r < along.Count; r++)
            {
                float s = along[r], turn = arc > 0f ? Mathf.Min(s / style.Front, Mathf.PI) : Mathf.PI;
                // From behind the rod over its top to its front, then down
                float y = s < arc ? Mathf.Sin(turn) * style.Front : style.Rod > 0f ? arc - s : style.Top - s, z = Mathf.Cos(turn) * style.Front;
                for (int c = 0; c < columns; c++)
                {
                    float u = c / (columns - 1f), wave = 0.014f * Hang(style, y);
                    points[r, c] = new Vector3((u - 0.5f) * style.Width, y, z - wave * Mathf.Sin(u * 15f + 0.8f));
                    normals[r, c] = s < arc ? new Vector3(0f, Mathf.Sin(turn), Mathf.Cos(turn)) : new Vector3(wave * 15f / style.Width * Mathf.Cos(u * 15f + 0.8f), 0f, -1f);
                    uv[r, c] = new Vector2(u, 1f - s / style.Length);
                }
            }
            var m = new MeshData();
            m.Grid(points, uv, normals);
            return m;
        }

        public static MeshData Clasps(BannerStyle style)
        {
            var m = new MeshData();
            style.Clasps?.Invoke(new Carver(m, -style.Front - 0.004f), style.Width);
            return m;
        }

        /// <summary>How freely the cloth moves: 0 on the rod, and 1 a little below it. The shader reads it from the second texture coordinates.</summary>
        public static float Hang(BannerStyle style, float y) => Mathf.SmoothStep(0f, 1f, (-y - style.Held) / 0.45f);

        // Round shapes

        /// <summary>A round body along a path, with a thickness for each point.</summary>
        /// <param name="color">For painted finishes: the brightness, from 0 to 1.</param>
        public void Tube(Finish finish, Vector3[] path, float[] radius, int around = 10, float color = 0.8f)
        {
            Data.Part = Array.IndexOf(Finishes, finish);
            int rows = path.Length;
            var points = new Vector3[rows, around + 1];
            var normals = new Vector3[rows, around + 1];
            var uv = new Vector2[rows, around + 1];
            float length = 0f, thickest = Mathf.Max(radius);
            Vector3 side = Vector3.zero;
            for (int r = 0; r < rows; r++)
            {
                int a = Math.Max(r - 1, 0), b = Math.Min(r + 1, rows - 1);
                while ((path[b] - path[a]).sqrMagnitude < 1e-10f)
                {
                    a = Math.Max(a - 1, 0);
                    b = Math.Min(b + 1, rows - 1);
                }
                Vector3 step = path[b] - path[a], forward = step / step.magnitude;
                // Carries the same side along, so that the body is not twisted.
                side = side == Vector3.zero ? Vector3.Cross(forward, Mathf.Abs(forward.y) < 0.9f ? Vector3.up : Vector3.right) : side - forward * Vector3.Dot(side, forward);
                side /= side.magnitude;
                Vector3 up = Vector3.Cross(side, forward);
                int before = Math.Max(r - 1, 0), after = Math.Min(r + 1, rows - 1);
                float run = Vector3.Dot(path[after] - path[before], forward), rise = radius[after] - radius[before];
                if (r > 0) length += (path[r] - path[r - 1]).magnitude;
                for (int c = 0; c <= around; c++)
                {
                    float angle = c * 2f * Mathf.PI / around;
                    Vector3 away = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    points[r, c] = path[r] + away * radius[r];
                    normals[r, c] = away * Mathf.Max(run, 0.0005f) - forward * rise;
                    uv[r, c] = finish == Finish.Dark ? new Vector2(angle / 6.2832f * 0.5f, length * 1.5f)
                        : new Vector2(color * Mathf.Lerp(0.55f, 1f, radius[r] / thickest), length * 3f + angle * 0.1f);
                }
            }
            Data.Grid(points, uv, normals);
        }

        /// <summary>A golden band.</summary>
        public void Ring(Vector3 middle, Vector3 along, float width, float radius)
        {
            Vector3 half = along * (width / 2f);
            Tube(Finish.Gold, new[] { middle - half, middle - half * 0.9f, middle, middle + half * 0.9f, middle + half }, new[] { radius * 0.8f, radius, radius * 1.08f, radius, radius * 0.8f }, 14);
        }

        public void Ball(Vector3 middle, float radius)
        {
            const int steps = 8;
            var path = new Vector3[steps + 1];
            var thick = new float[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = i * Mathf.PI / steps;
                path[i] = middle + Vector3.up * (-Mathf.Cos(a) * radius);
                thick[i] = Mathf.Sin(a) * radius;
            }
            Tube(Finish.Gold, path, thick, 14);
        }

        /// <summary>Draws a golden ornament with the same front and back, around the plane at the given place.</summary>
        public void Relief(Vector3 at, Action<Carver> draw)
        {
            Data.Part = Array.IndexOf(Finishes, Finish.Gold);
            List<int> part = Data.Parts[Data.Part];
            int vertex = Data.Vertices.Count, corner = part.Count;
            draw(new Carver(Data, at.z) { Sides = true, Dark = 0.3f }.At(at.x, at.y));
            int count = Data.Vertices.Count - vertex, corners = part.Count - corner;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = Data.Vertices[vertex + i], n = Data.Normals[vertex + i];
                Data.Vertices.Add(new Vector3(p.x, p.y, 2f * at.z - p.z));
                Data.Normals.Add(new Vector3(n.x, n.y, -n.z));
                Data.Uv.Add(Data.Uv[vertex + i]);
            }
            for (int i = 0; i < corners; i += 3)
            {
                part.Add(part[corner + i] + count);
                part.Add(part[corner + i + 2] + count);
                part.Add(part[corner + i + 1] + count);
            }
        }
    }
}
