using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArtGallery
{
    /// <summary>Collects faces for a model. It has one part per material.</summary>
    internal sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<List<int>> Parts = new List<List<int>>();

        public MeshData(int parts = 1)
        {
            for (int i = 0; i < parts; i++) Parts.Add(new List<int>());
        }

        /// <summary>The part that new faces go to.</summary>
        public int Part;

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
            int first = Vertices.Count;
            Vertices.AddRange(points);
            Uv.AddRange(uv);
            for (int i = 0; i < 4; i++) Normals.Add(normal);
            Triangle(first, first + 1, first + 2);
            Triangle(first, first + 2, first + 3);
        }

        /// <summary>A bent surface. Rows and columns of points become faces between them.</summary>
        /// <param name="normals">Null to work them out from the points. The surface then faces the front.</param>
        public void Grid(Vector3[,] points, Vector2[,] uv, Vector3[,] normals = null)
        {
            int rows = points.GetLength(0), columns = points.GetLength(1), first = Vertices.Count;
            if (normals == null)
            {
                normals = new Vector3[rows, columns];
                for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < columns; c++)
                {
                    Vector3 face = Vector3.Cross(points[r + 1, c + 1] - points[r, c], points[r, c + 1] - points[r + 1, c]);
                    if (face.z > 0f) face = -face;
                    normals[r, c] += face;
                    normals[r + 1, c] += face;
                    normals[r, c + 1] += face;
                    normals[r + 1, c + 1] += face;
                }
            }
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                Vertices.Add(points[r, c]);
                Vector3 n = normals[r, c];
                float length = n.magnitude;
                Normals.Add(length > 1e-9f ? n / length : Vector3.back);
                Uv.Add(uv[r, c]);
            }
            for (int r = 0; r + 1 < rows; r++)
            for (int c = 0; c + 1 < columns; c++)
            {
                int i = first + r * columns + c;
                Triangle(i, i + 1, i + columns + 1);
                Triangle(i, i + columns + 1, i + columns);
            }
        }

        /// <summary>Unity shows a triangle from one side only. This picks the side that the normals are on.</summary>
        private void Triangle(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(Vertices[b] - Vertices[a], Vertices[c] - Vertices[a]);
            if (face.sqrMagnitude < 1e-16f) return;
            bool turned = Vector3.Dot(face, Normals[a] + Normals[b] + Normals[c]) < 0f;
            List<int> part = Parts[Part];
            part.Add(a);
            part.Add(turned ? c : b);
            part.Add(turned ? b : c);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (Vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(Vertices);
            mesh.SetNormals(Normals);
            mesh.SetUVs(0, Uv);
            mesh.subMeshCount = Parts.Count;
            for (int i = 0; i < Parts.Count; i++) mesh.SetTriangles(Parts[i], i);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
