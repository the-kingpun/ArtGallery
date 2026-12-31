using System.Collections.Generic;
using ArtGallery.Core;
using UnityEngine;

namespace ArtGallery
{
    /// <summary>
    /// Builds the models. The front is the -Z side. Frames are made for each ratio, not stretched, so the wood has the same
    /// width everywhere and the corners are cut at 45 degrees.
    /// </summary>
    internal static class FrameMesh
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh Body(FrameStyle style, Shape shape) => Get(style.ModelId + "/body/" + shape.Label, () => MakeBody(style, shape));

        /// <summary>The picture. Its texture coordinates go from 0 to 1.</summary>
        public static Mesh Picture(FrameStyle style, Shape shape) => Get(style.ModelId + "/picture/" + shape.Label, () =>
        {
            var m = new MeshData();
            m.Rect(shape.Width, shape.Height, PictureZ(style), Vector3.back, true);
            return m;
        });

        /// <summary>A picture without a panel behind it, for images with see-through parts. It has a front and a back.</summary>
        public static Mesh ClearPicture(FrameStyle style, Shape shape) => Get(style.ModelId + "/clear/" + shape.Label, () => MakeClearPicture(shape.Width, shape.Height));

        public static MeshData MakeClearPicture(float width, float height)
        {
            var m = new MeshData();
            m.Rect(width, height, -0.0005f, Vector3.back, true);
            m.Rect(width, height, 0.0005f, Vector3.forward, true);
            return m;
        }

        public static Mesh Bulbs(FrameStyle style, Shape shape) => Get(style.ModelId + "/bulbs/" + shape.Label, () => MarqueeMesh.Make(style, shape));

        public static Mesh Stand(FrameStyle style, Shape shape) => Get(style.ModelId + "/stand/" + shape.Label, () => MakeStand(style, shape));

        /// <summary>
        /// The stand: where its top is, as a part of the frame's height, the angle between it and an upright line in
        /// degrees, and its thickness.
        /// </summary>
        private const float HingeHeight = 0.72f, StandAngle = 20f, StandThickness = 0.014f;

        /// <summary>
        /// Where a desktop frame is: the place of its model, and the space it takes up. The bottom of that
        /// space is at the origin.
        /// </summary>
        public static void Desktop(FrameStyle style, Shape shape, out Vector3 position, out Vector3 size)
        {
            const float scale = FrameStyle.DesktopScale;
            float half = shape.Height / 2f + style.Border, cos = Mathf.Cos(FrameStyle.Lean * Mathf.Deg2Rad), sin = Mathf.Sin(FrameStyle.Lean * Mathf.Deg2Rad);
            float front = -half * sin - FrameStyle.Depth * cos;
            float back = Mathf.Max(half * sin, Foot(half) + StandThickness);
            position = new Vector3(0f, half * cos, -(front + back) / 2f) * scale;
            size = new Vector3(shape.Width + style.Border * 2f, half * 2f * cos + FrameStyle.Depth * sin, back - front) * scale;
        }

        /// <summary>The front of the stand on the table, measured from the middle of the frame.</summary>
        private static float Foot(float half)
        {
            float lean = FrameStyle.Lean * Mathf.Deg2Rad, hinge = half * (HingeHeight * 2f - 1f);
            return hinge * Mathf.Sin(lean) + (hinge + half) * Mathf.Cos(lean) * Mathf.Tan(StandAngle * Mathf.Deg2Rad);
        }

        /// <summary>A board that is fixed to the back of the frame at its top, and stands on the table behind it.</summary>
        public static MeshData MakeStand(FrameStyle style, Shape shape)
        {
            float half = shape.Height / 2f + style.Border, lean = FrameStyle.Lean * Mathf.Deg2Rad, cos = Mathf.Cos(lean), sin = Mathf.Sin(lean);
            float hinge = half * (HingeHeight * 2f - 1f), bottom = Mathf.Min(shape.Width * 0.22f, 0.3f), top = bottom * 0.55f;
            var m = new MeshData();
            // Upwards and backwards as seen on the table, turned into the directions of the leaning frame.
            Vector3 At(float x, float up, float away) => new Vector3(x, up * cos + away * sin, away * cos - up * sin);
            Vector3 Top(float x, float behind) => At(x * top, hinge * cos, hinge * sin + behind);
            Vector3 Bottom(float x, float behind) => At(x * bottom, -half * cos, Foot(half) + behind);
            float height = (hinge + half) * cos;
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outwards, bool wide)
            {
                Vector3 normal = Vector3.Cross(b - a, d - a).normalized;
                if (Vector3.Dot(normal, outwards) < 0f) normal = -normal;
                float u = wide ? 1f : 0.02f;
                m.Quad(normal, new[] { a, b, c, d }, new[] { new Vector2(-bottom * u, 0f), new Vector2(bottom * u, 0f), new Vector2(top * u, height), new Vector2(-top * u, height) });
            }
            const float t = StandThickness;
            Face(Bottom(-1f, t), Bottom(1f, t), Top(1f, t), Top(-1f, t), Vector3.forward, true);
            Face(Bottom(-1f, 0f), Bottom(1f, 0f), Top(1f, 0f), Top(-1f, 0f), Vector3.back, true);
            Face(Bottom(1f, 0f), Bottom(1f, t), Top(1f, t), Top(1f, 0f), Vector3.right, false);
            Face(Bottom(-1f, 0f), Bottom(-1f, t), Top(-1f, t), Top(-1f, 0f), Vector3.left, false);
            Face(Top(-1f, 0f), Top(1f, 0f), Top(1f, t), Top(-1f, t), Vector3.up, false);
            return m;
        }

        /// <summary>How far a matte stands out from the picture, and how wide its slanted edge is, in metres.</summary>
        private const float MatteHeight = 0.005f, BevelWidth = 0.007f;

        private static float PictureZ(FrameStyle style) =>
            // A panel's picture is just above its front, so the two do not flicker.
            style.Behind - style.PictureHeight - (style.Mouldings == null ? 0.002f : 0f);

        /// <summary>
        /// A picture with a matte around it. These are made for one piece, which has to destroy them.
        /// </summary>
        /// <param name="scale">The scale of the piece. The slanted edge stays equally wide on all sides.</param>
        /// <param name="picture">Size of the picture, in the units of the piece.</param>
        public static void MakeMatte(FrameStyle style, Shape shape, Vector3 scale, Vector2 picture,
            out Mesh pictureMesh, out Mesh matteMesh, out Mesh bevelMesh)
        {
            float z = PictureZ(style), front = z - MatteHeight;
            var opening = new Vector2(shape.Width / 2f, shape.Height / 2f);
            var inner = new Vector2(Mathf.Min(picture.x / 2f, opening.x), Mathf.Min(picture.y / 2f, opening.y));
            var hole = new Vector2(Mathf.Min(inner.x + BevelWidth / scale.x, opening.x), Mathf.Min(inner.y + BevelWidth / scale.y, opening.y));

            var part = new MeshData();
            part.Rect(inner.x * 2f, inner.y * 2f, z, Vector3.back, true);
            pictureMesh = part.ToMesh("ArtGallery/matte picture");
            part = new MeshData();
            part.Ring(hole, front, opening, front, 0f, -1f);
            // The outside, for panels. In a frame it is hidden.
            part.Ring(opening, front, opening, style.Behind - FrameStyle.Depth, 1f, 0f);
            matteMesh = part.ToMesh("ArtGallery/matte");
            part = new MeshData();
            part.Ring(inner, z, hole, front, -0.58f, -0.81f);
            bevelMesh = part.ToMesh("ArtGallery/bevel");
        }

        /// <summary>Everything but the picture. It has one part for each of the style's finishes.</summary>
        public static MeshData MakeBody(FrameStyle style, Shape shape)
        {
            Finish[] finishes = style.Finishes;
            var m = new MeshData(finishes.Length);
            float w = shape.Width, h = shape.Height;
            if (style.Mouldings == null)
            {
                m.Rect(w, h, style.Behind, Vector3.forward, false);
                m.Rect(w, h, style.Behind - FrameStyle.Depth, Vector3.back, false);
                var half = new Vector2(w / 2f, h / 2f);
                m.Ring(half, style.Behind - FrameStyle.Depth, half, style.Behind, 1f, 0f);
                return m;
            }
            if (style.Round > 0f)
            {
                MarqueeMesh.Body(m, style, shape);
                return m;
            }
            Moulding last = style.Mouldings[style.Mouldings.Length - 1];
            m.Part = System.Array.IndexOf(finishes, last.Finish);
            float edge = last.Points[last.Points.Length - 1].x;
            var back = new Vector2(w + edge * 2f, h + edge * 2f);
            if (last.Painted)
            {
                // Dark, whatever the texture shows elsewhere
                Vector3 At(float x, float y) => new Vector3(x * back.x / 2f, y * back.y / 2f, style.Behind);
                m.Quad(Vector3.forward, new[] { At(-1f, -1f), At(1f, -1f), At(1f, 1f), At(-1f, 1f) },
                    new[] { new Vector2(0.05f, 0f), new Vector2(0.05f, 0f), new Vector2(0.05f, back.y), new Vector2(0.05f, back.y) });
            }
            else m.Rect(back.x, back.y, style.Behind, Vector3.forward, false);

            foreach (Moulding moulding in style.Mouldings)
            {
                m.Part = System.Array.IndexOf(finishes, moulding.Finish);
                for (int side = 0; side < 4; side++) Strip(m, style, moulding, side, w / 2f, h / 2f);
            }
            if (style.OvalHeight > 0f) OvalBoard(m, style, w / 2f, h / 2f, style.Mouldings[0].Points[0].x);
            style.Carve?.Invoke(new Carver(m, style.Behind), w, h);
            return m;
        }

        /// <summary>One side of a moulding. It is cut at 45 degrees at both ends.</summary>
        private static void Strip(MeshData m, FrameStyle style, Moulding moulding, int side, float halfWidth, float halfHeight)
        {
            // Sides 0 and 2 are right and left, 1 and 3 top and bottom.
            bool upright = side % 2 == 0;
            float sign = side < 2 ? 1f : -1f, reach = upright ? halfWidth : halfHeight, half = upright ? halfHeight : halfWidth;
            Vector3[] points = moulding.Points;
            int rows = style.Swing == null ? 2 : Mathf.CeilToInt(half * 2f / 0.04f) + 1;
            // The grain runs along each side. The offset keeps the four sides from looking the same.
            float shift = side * 0.37f, across = 0f;

            Vector2 Outer(int i)
            {
                // The section runs from the picture over the front to the outside, so its outer side is on the left.
                Vector3 d = points[i + 1] - points[i];
                return new Vector2(-d.y, d.x).normalized;
            }
            for (int i = 0; i + 1 < points.Length; i++)
            {
                Vector2 normal = Outer(i), first = normal, second = normal;
                // Round over where the section only bends a little.
                if (moulding.Painted)
                {
                    if (i > 0 && Vector2.Dot(normal, Outer(i - 1)) > 0.8f) first = (normal + Outer(i - 1)).normalized;
                    if (i + 2 < points.Length && Vector2.Dot(normal, Outer(i + 1)) > 0.8f) second = (normal + Outer(i + 1)).normalized;
                }
                Vector3 step = points[i + 1] - points[i];
                float length = new Vector2(step.x, step.y).magnitude;
                var grid = new Vector3[rows, 2];
                var normals = new Vector3[rows, 2];
                var uv = new Vector2[rows, 2];
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < 2; c++)
                {
                    float end = r * 2f / (rows - 1f) - 1f;
                    Vector3 p = points[i + c];
                    // Only the outer half swings.
                    float x = p.x + (style.Swing == null ? 0f : style.Swing(half, end) * Mathf.Clamp01((p.x - 0.1f) / 0.09f));
                    float outwards = sign * (reach + x), run = end * (half + x);
                    Vector2 n = c == 0 ? first : second;
                    grid[r, c] = upright ? new Vector3(outwards, run, style.Behind - p.y) : new Vector3(run, outwards, style.Behind - p.y);
                    normals[r, c] = upright ? new Vector3(sign * n.x, 0f, -n.y) : new Vector3(0f, sign * n.x, -n.y);
                    uv[r, c] = new Vector2(moulding.Painted ? p.z : (across + c * length) * moulding.Repeat + shift, run + shift);
                }
                m.Grid(grid, uv, normals);
                across += length;
            }
        }

        /// <summary>A flat board with an oval hole that touches the sides of the picture.</summary>
        private static void OvalBoard(MeshData m, FrameStyle style, float w, float h, float margin)
        {
            const int perQuarter = 20;
            int count = perQuarter * 4;
            float front = style.Behind - style.OvalHeight, rim = style.Behind - style.PictureHeight + 0.004f;
            var board = new Vector3[count + 1, 2];
            var boardUv = new Vector2[count + 1, 2];
            var flat = new Vector3[count + 1, 2];
            var wall = new Vector3[count + 1, 3];
            var wallUv = new Vector2[count + 1, 3];
            var inwards = new Vector3[count + 1, 3];
            float outW = w + margin, outH = h + margin;
            for (int i = 0; i <= count; i++)
            {
                float a = i * 2f * Mathf.PI / count, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                // The slanted edge of the hole begins a little outside of it.
                const float bevel = 0.006f;
                var hole = new Vector2(cos * w, sin * h);
                var top = new Vector2(cos * (w + bevel), sin * (h + bevel));
                // Goes evenly along the sides of the board, so that every quarter ends exactly at a corner.
                float eighth = i % perQuarter / (float)perQuarter;
                Vector2 outer = i / perQuarter % 4 == 0 ? Along(new Vector2(outW, 0f), new Vector2(outW, outH), new Vector2(0f, outH), eighth)
                    : i / perQuarter % 4 == 1 ? Along(new Vector2(0f, outH), new Vector2(-outW, outH), new Vector2(-outW, 0f), eighth)
                    : i / perQuarter % 4 == 2 ? Along(new Vector2(-outW, 0f), new Vector2(-outW, -outH), new Vector2(0f, -outH), eighth)
                    : Along(new Vector2(0f, -outH), new Vector2(outW, -outH), new Vector2(outW, 0f), eighth);
                board[i, 0] = new Vector3(top.x, top.y, front);
                board[i, 1] = new Vector3(outer.x, outer.y, front);
                flat[i, 0] = flat[i, 1] = Vector3.back;
                boardUv[i, 0] = new Vector2(0.12f, (top.x + top.y) * 0.7f);
                boardUv[i, 1] = new Vector2(0.1f, (outer.x + outer.y) * 0.7f);
                wall[i, 0] = board[i, 0];
                wall[i, 1] = new Vector3(hole.x, hole.y, front + 0.004f);
                wall[i, 2] = new Vector3(hole.x, hole.y, rim);
                var n = new Vector3(-cos / w, -sin / h, 0f).normalized;
                inwards[i, 0] = new Vector3(n.x, n.y, -1f);
                inwards[i, 1] = new Vector3(n.x, n.y, -0.6f);
                inwards[i, 2] = n;
                wallUv[i, 0] = new Vector2(0.85f, a);
                wallUv[i, 1] = new Vector2(0.6f, a);
                wallUv[i, 2] = new Vector2(0.2f, a);
            }
            m.Grid(board, boardUv, flat);
            m.Grid(wall, wallUv, inwards);
        }

        private static Vector2 Along(Vector2 a, Vector2 corner, Vector2 b, float t) =>
            t < 0.5f ? Vector2.Lerp(a, corner, t * 2f) : Vector2.Lerp(corner, b, t * 2f - 1f);

        private static Mesh Get(string key, System.Func<MeshData> make)
        {
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh) return mesh;
            return Cache[key] = make().ToMesh("ArtGallery/" + key);
        }
    }
}
