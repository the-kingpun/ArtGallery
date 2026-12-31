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

        public static Mesh Body(FrameStyle style, Shape shape) => Get(style.Id + "/body/" + shape.Label, m => MakeBody(m, style, shape));

        /// <summary>The picture. Its texture coordinates go from 0 to 1.</summary>
        public static Mesh Picture(FrameStyle style, Shape shape) => Get(style.Id + "/picture/" + shape.Label, m =>
            m.Rect(shape.Width, shape.Height, PictureZ(style), Vector3.back, true));

        /// <summary>How far a matte stands out from the picture, and how wide its slanted edge is, in metres.</summary>
        private const float MatteHeight = 0.005f, BevelWidth = 0.007f;

        private static float PictureZ(FrameStyle style) =>
            // A panel's picture is just above its front, so the two do not flicker.
            style.Behind - style.PictureHeight - (style.Profile == null ? 0.002f : 0f);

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

            var part = new Builder();
            part.Rect(inner.x * 2f, inner.y * 2f, z, Vector3.back, true);
            pictureMesh = part.ToMesh("ArtGallery/matte picture");
            part = new Builder();
            part.Ring(hole, front, opening, front, 0f, -1f);
            // The outside, for panels. In a frame it is hidden.
            part.Ring(opening, front, opening, style.Behind - FrameStyle.Depth, 1f, 0f);
            matteMesh = part.ToMesh("ArtGallery/matte");
            part = new Builder();
            part.Ring(inner, z, hole, front, -0.58f, -0.81f);
            bevelMesh = part.ToMesh("ArtGallery/bevel");
        }

        private static void MakeBody(Builder m, FrameStyle style, Shape shape)
        {
            float w = shape.Width, h = shape.Height, border = style.Border;
            m.Rect(w + border * 2f, h + border * 2f, style.Behind, Vector3.forward, false);
            Vector2[] profile = style.Profile;
            if (profile == null)
            {
                m.Rect(w, h, style.Behind - FrameStyle.Depth, Vector3.back, false);
                profile = new[] { new Vector2(0f, FrameStyle.Depth), new Vector2(0f, 0f) };
            }
            float across = 0f;
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                Vector2 a = profile[i], b = profile[i + 1], along = b - a;
                float length = along.magnitude;
                // The profile runs from the picture over the front to the outside, so its outer side is on the left.
                var outer = new Vector2(-along.y, along.x) / length;
                for (int side = 0; side < 4; side++) Strip(m, side, w / 2f, h / 2f, style.Behind, a, b, outer, across, across + length);
                across += length;
            }
        }

        private static void Strip(Builder m, int side, float halfWidth, float halfHeight, float back, Vector2 a, Vector2 b,
            Vector2 outer, float u0, float u1)
        {
            // Sides 0 and 2 are right and left, 1 and 3 top and bottom.
            bool upright = side % 2 == 0;
            float sign = side < 2 ? 1f : -1f, reach = upright ? halfWidth : halfHeight, half = upright ? halfHeight : halfWidth;
            Vector3 At(Vector2 p, float end)
            {
                float outwards = sign * (reach + p.x), run = end * (half + p.x);
                return upright ? new Vector3(outwards, run, back - p.y) : new Vector3(run, outwards, back - p.y);
            }
            Vector3 normal = upright ? new Vector3(sign * outer.x, 0f, -outer.y) : new Vector3(0f, sign * outer.x, -outer.y);
            // The grain runs along each side. The offset keeps the four sides from looking the same.
            float shift = side * 0.37f;
            Vector2 Uv(Vector2 p, float u, float end) => new Vector2(u + shift, end * (half + p.x) + shift);
            m.Quad(normal, new[] { At(a, -1f), At(b, -1f), At(b, 1f), At(a, 1f) },
                new[] { Uv(a, u0, -1f), Uv(b, u1, -1f), Uv(b, u1, 1f), Uv(a, u0, 1f) });
        }

        private static Mesh Get(string key, System.Action<Builder> make)
        {
            if (Cache.TryGetValue(key, out Mesh mesh) && mesh) return mesh;
            var builder = new Builder();
            make(builder);
            return Cache[key] = builder.ToMesh("ArtGallery/" + key);
        }

        private sealed class Builder
        {
            private readonly List<Vector3> _vertices = new List<Vector3>(), _normals = new List<Vector3>();
            private readonly List<Vector2> _uv = new List<Vector2>();
            private readonly List<int> _triangles = new List<int>();

            /// <summary>An upright rectangle around the origin. The texture is stretched over it, or repeats every metre.</summary>
            public void Rect(float width, float height, float z, Vector3 normal, bool stretch)
            {
                float x = width / 2f, y = height / 2f;
                Vector2 uv = stretch ? Vector2.one : new Vector2(width, height);
                Quad(normal, new[] { new Vector3(-x, -y, z), new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(-x, y, z) },
                    new[] { Vector2.zero, new Vector2(uv.x, 0f), uv, new Vector2(0f, uv.y) });
            }

            /// <summary>
            /// Four faces between two rectangles around the origin, given by half their size. The normal is given as its
            /// part away from the middle and its Z part.
            /// </summary>
            public void Ring(Vector2 a, float za, Vector2 b, float zb, float away, float z)
            {
                for (int side = 0; side < 4; side++)
                {
                    bool upright = side % 2 == 0;
                    // The sides have no width where the picture touches the frame.
                    if (za == zb && (upright ? b.x - a.x : b.y - a.y) < 0.0001f) continue;
                    float sign = side < 2 ? 1f : -1f;
                    Vector3 At(Vector2 half, float depth, float end) =>
                        upright ? new Vector3(sign * half.x, end * half.y, depth) : new Vector3(end * half.x, sign * half.y, depth);
                    Vector3 normal = upright ? new Vector3(sign * away, 0f, z) : new Vector3(0f, sign * away, z);
                    var points = new[] { At(a, za, -1f), At(b, zb, -1f), At(b, zb, 1f), At(a, za, 1f) };
                    var uv = new Vector2[4];
                    for (int i = 0; i < 4; i++) uv[i] = new Vector2(points[i].x, points[i].y);
                    Quad(normal, points, uv);
                }
            }

            public void Quad(Vector3 normal, Vector3[] points, Vector2[] uv)
            {
                int first = _vertices.Count;
                _vertices.AddRange(points);
                _uv.AddRange(uv);
                for (int i = 0; i < 4; i++) _normals.Add(normal);
                // Unity shows the side of a triangle that this product points to.
                bool turned = Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), normal) < 0f;
                foreach (int i in turned ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) _triangles.Add(first + i);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_vertices);
                mesh.SetNormals(_normals);
                mesh.SetUVs(0, _uv);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
