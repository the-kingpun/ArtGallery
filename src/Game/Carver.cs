using System;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Carves ornaments out of a few simple shapes. It works on a flat drawing: X and Y are in the plane of the frame, and
    /// heights are measured from its back. The color comes from the height within each shape, dark at the bottom and bright
    /// at the top, like worn gold leaf.
    /// </summary>
    internal sealed class Carver
    {
        /// <summary>Across a shape, from -1 to 1, and how high it is there, from 0 to 1.</summary>
        private static readonly Vector2[] Round =
            { new Vector2(-1f, 0f), new Vector2(-0.65f, 0.76f), new Vector2(0f, 1f), new Vector2(0.65f, 0.76f), new Vector2(1f, 0f) };
        private static readonly Vector2[] Leaf =
            { new Vector2(-1f, 0f), new Vector2(-0.55f, 1f), new Vector2(0f, 0.45f), new Vector2(0.55f, 1f), new Vector2(1f, 0f) };

        private readonly MeshData _mesh;
        private readonly float _back;
        private readonly Vector2 _origin, _x, _y;

        public Carver(MeshData mesh, float back) : this(mesh, back, Vector2.zero, Vector2.right, Vector2.up) { }

        private Carver(MeshData mesh, float back, Vector2 origin, Vector2 x, Vector2 y)
        {
            _mesh = mesh;
            _back = back;
            _origin = origin;
            _x = x;
            _y = y;
        }

        /// <summary>How deep the shapes reach. Ornaments that stick out over the edge need sides down to the back.</summary>
        public bool Sides;

        /// <summary>The lowest and highest color of the shapes, from 0 to 1.</summary>
        public float Dark = 0.3f, Bright = 1f;

        /// <summary>A drawing inside the drawing.</summary>
        /// <param name="angle">Counterclockwise, in degrees.</param>
        public Carver At(float x, float y, float angle = 0f, float scale = 1f, bool mirror = false)
        {
            float a = angle * Mathf.Deg2Rad, cos = Mathf.Cos(a) * scale, sin = Mathf.Sin(a) * scale;
            Vector2 right = _x * cos + _y * sin, up = _y * cos - _x * sin;
            return With(_origin + _x * x + _y * y, mirror ? -right : right, up);
        }

        /// <summary>A drawing with X and Y exchanged, for the other half of a corner.</summary>
        public Carver Swapped() => With(_origin, _y, _x);

        /// <summary>A drawing with its own axes.</summary>
        public Carver Axes(Vector2 origin, Vector2 x, Vector2 y) =>
            With(_origin + _x * origin.x + _y * origin.y, _x * x.x + _y * x.y, _x * y.x + _y * y.y);

        private Carver With(Vector2 origin, Vector2 x, Vector2 y) =>
            new Carver(_mesh, _back, origin, x, y) { Sides = Sides, Dark = Dark, Bright = Bright };

        private Vector3 Point(Vector2 p, float height)
        {
            Vector2 q = _origin + _x * p.x + _y * p.y;
            return new Vector3(q.x, q.y, _back - height);
        }

        private Vector2 Color(float level, Vector2 p) => new Vector2(Mathf.Lerp(Dark, Bright, level), (p.x + p.y) * 2f);

        /// <summary>Pulls a cross section along a path.</summary>
        /// <param name="half">Half the width at each point of the path.</param>
        /// <param name="rise">The height above the base at each point.</param>
        private void Sweep(Vector2[] path, float[] half, float[] rise, float height, Vector2[] section)
        {
            int rows = path.Length, columns = section.Length;
            var points = new Vector3[rows, columns];
            var uv = new Vector2[rows, columns];
            for (int r = 0; r < rows; r++)
            {
                Vector2 along = path[Math.Min(r + 1, rows - 1)] - path[Math.Max(r - 1, 0)];
                var across = new Vector2(-along.y, along.x) / Mathf.Max(along.magnitude, 1e-6f);
                for (int c = 0; c < columns; c++)
                {
                    Vector2 p = path[r] + across * (section[c].x * half[r]);
                    points[r, c] = Point(p, height + section[c].y * rise[r]);
                    uv[r, c] = Color(section[c].y, p);
                }
            }
            _mesh.Grid(points, uv);
            if (!Sides) return;
            foreach (int edge in new[] { 0, columns - 1 })
            {
                var side = new Vector3[rows, 2];
                var normals = new Vector3[rows, 2];
                var shade = new Vector2[rows, 2];
                for (int r = 0; r < rows; r++)
                {
                    side[r, 0] = points[r, edge];
                    side[r, 1] = new Vector3(points[r, edge].x, points[r, edge].y, _back);
                    Vector3 away = points[r, edge] - points[r, columns / 2];
                    normals[r, 0] = normals[r, 1] = new Vector3(away.x, away.y, 0f);
                    shade[r, 0] = new Vector2(Dark, r * 0.1f);
                    shade[r, 1] = new Vector2(Dark * 0.5f, r * 0.1f);
                }
                _mesh.Grid(side, shade, normals);
            }
        }

        private static Vector2[] Arc(Vector2 start, float angle, float length, float bend, int points)
        {
            var path = new Vector2[points];
            path[0] = start;
            for (int i = 1; i < points; i++)
            {
                float a = (angle + bend * (i - 0.5f) / (points - 1)) * Mathf.Deg2Rad;
                path[i] = path[i - 1] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (length / (points - 1));
            }
            return path;
        }

        private static readonly float[] BladeWidth = { 0.35f, 0.85f, 1f, 0.72f, 0.06f }, BladeRise = { 0.5f, 0.9f, 1f, 0.9f, 0.45f };

        /// <summary>A pointed leaf.</summary>
        /// <param name="bend">How far it turns from its foot to its tip, in degrees.</param>
        public void Blade(float x, float y, float angle, float length, float width, float bend, float height, float rise)
        {
            var half = new float[5];
            var up = new float[5];
            for (int i = 0; i < 5; i++)
            {
                half[i] = BladeWidth[i] * width / 2f;
                up[i] = BladeRise[i] * rise;
            }
            Sweep(Arc(new Vector2(x, y), angle, length, bend, 5), half, up, height, Leaf);
        }

        /// <summary>A round stem that gets thinner towards its end.</summary>
        public void Stem(Vector2[] path, float thick, float thin, float height, float rise)
        {
            var half = new float[path.Length];
            var up = new float[path.Length];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / (path.Length - 1f);
                half[i] = Mathf.Lerp(thick, thin, t) / 2f;
                up[i] = rise * Mathf.Lerp(1f, 0.6f, t);
            }
            Sweep(path, half, up, height, Round);
        }

        /// <summary>A feathered leaf: blades on both sides of a bent line, and one at its end.</summary>
        public void Acanthus(float x, float y, float angle, float length, float width, float bend, float height, float rise, int pairs = 3)
        {
            Vector2[] spine = Arc(new Vector2(x, y), angle, length * 0.72f, bend, pairs + 2);
            for (int i = 0; i <= pairs; i++)
            {
                Vector2 at = spine[i];
                float along = angle + bend * i / (pairs + 1f), size = 1f - 0.45f * i / (pairs + 1f);
                float reach = width * 0.75f * size;
                // Later blades lie over earlier ones.
                float level = height + rise * 0.12f * i;
                Blade(at.x, at.y, along + 34f, reach, reach * 0.6f, 40f, level, rise * 0.85f);
                Blade(at.x, at.y, along - 34f, reach, reach * 0.6f, -40f, level, rise * 0.85f);
            }
            Vector2 last = spine[pairs];
            Blade(last.x, last.y, angle + bend * pairs / (pairs + 1f), length * 0.42f, width * 0.44f, bend * 0.5f, height + rise * 0.4f, rise * 0.85f);
        }

        /// <summary>A stem rolled up into a snail, with a bead in its middle.</summary>
        /// <param name="start">Where on the circle it starts, in degrees.</param>
        /// <param name="turn">How far it goes around, in degrees. Negative for clockwise.</param>
        public void Scroll(float x, float y, float radius, float start, float turn, float thick, float height, float rise)
        {
            int points = Math.Max(8, (int)(Mathf.Abs(turn) / 28f));
            var path = new Vector2[points];
            for (int i = 0; i < points; i++)
            {
                float t = i / (points - 1f), a = (start + turn * t) * Mathf.Deg2Rad, r = radius * Mathf.Lerp(1f, 0.26f, Mathf.Pow(t, 0.8f));
                path[i] = new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r);
            }
            Stem(path, thick, thick * 0.55f, height, rise);
            Dome(x, y, radius * 0.27f, radius * 0.27f, 0f, height, rise * 1.1f);
        }

        /// <summary>A bead or a stone.</summary>
        public void Dome(float x, float y, float width, float tall, float angle, float height, float rise, int around = 8, int rings = 2)
        {
            var points = new Vector3[rings + 1, around + 1];
            var normals = new Vector3[rings + 1, around + 1];
            var uv = new Vector2[rings + 1, around + 1];
            float turn = angle * Mathf.Deg2Rad;
            for (int r = 0; r <= rings; r++)
            for (int c = 0; c <= around; c++)
            {
                float up = r * Mathf.PI / 2f / rings, a = c * 2f * Mathf.PI / around;
                var p = new Vector2(Mathf.Cos(a) * width * Mathf.Cos(up), Mathf.Sin(a) * tall * Mathf.Cos(up));
                p = new Vector2(x + p.x * Mathf.Cos(turn) - p.y * Mathf.Sin(turn), y + p.x * Mathf.Sin(turn) + p.y * Mathf.Cos(turn));
                points[r, c] = Point(p, height + rise * Mathf.Sin(up));
                Vector3 middle = Point(new Vector2(x, y), height);
                Vector3 n = points[r, c] - middle;
                normals[r, c] = r == rings ? Vector3.back : new Vector3(n.x, n.y, n.z - rise * 0.35f);
                uv[r, c] = Color(0.25f + 0.75f * Mathf.Sin(up), p);
            }
            _mesh.Grid(points, uv, normals);
        }

        /// <summary>Petals around a bead.</summary>
        public void Flower(float x, float y, float radius, int petals, float angle, float height, float rise)
        {
            for (int i = 0; i < petals; i++)
            {
                float a = angle + 360f * i / petals, r = a * Mathf.Deg2Rad;
                Blade(x + Mathf.Cos(r) * radius * 0.15f, y + Mathf.Sin(r) * radius * 0.15f, a, radius * 0.85f,
                    radius * 5.2f / petals, 0f, height, rise);
            }
            Dome(x, y, radius * 0.24f, radius * 0.24f, 0f, height + rise * 0.4f, rise * 0.9f);
        }

        /// <summary>An open rose. Each ring of petals stands higher and closer to the middle.</summary>
        public void Rose(float x, float y, float radius, float angle, float height, float rise)
        {
            for (int ring = 0; ring < 3; ring++)
            {
                int petals = 5 - ring;
                float distance = radius * (0.62f - 0.24f * ring), size = radius * (0.5f - 0.09f * ring);
                for (int i = 0; i < petals; i++)
                {
                    float a = angle + ring * 40f + 360f * i / petals, r = a * Mathf.Deg2Rad;
                    // A petal is a bent roll across the way out, like the rim of a cup.
                    var path = new Vector2[5];
                    for (int k = 0; k < 5; k++)
                    {
                        float b = r + (k / 4f - 0.5f) * 2f * Mathf.PI / petals * 1.15f;
                        path[k] = new Vector2(x + Mathf.Cos(b) * distance, y + Mathf.Sin(b) * distance);
                    }
                    var half = new[] { size * 0.3f, size * 0.62f, size * 0.72f, size * 0.62f, size * 0.3f };
                    var up = new[] { rise * 0.3f, rise * 0.42f, rise * 0.46f, rise * 0.42f, rise * 0.3f };
                    Sweep(path, half, up, height + rise * (0.2f * ring + 0.04f * (i % 2)), Round);
                }
            }
            Dome(x, y, radius * 0.17f, radius * 0.17f, 0f, height + rise * 0.6f, rise * 0.45f, 6);
        }
    }
}
