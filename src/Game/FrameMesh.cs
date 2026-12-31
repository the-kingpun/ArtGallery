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
        {
            // A panel's picture is just above its front, so the two do not flicker.
            float z = style.Behind - style.PictureHeight - (style.Profile == null ? 0.002f : 0f);
            m.Rect(shape.Width, shape.Height, z, Vector3.back, true);
        });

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
