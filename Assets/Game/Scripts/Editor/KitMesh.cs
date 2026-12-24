using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ArmorRush.EditorTools
{
    /// <summary>
    /// Builds low-poly meshes out of simple shapes, each painted with one colour of <see cref="KitPalette"/>.
    /// Submesh 0 is the painted one; <see cref="Plane"/> adds submeshes with their own tiled texture.
    /// </summary>
    internal class KitMesh
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<List<int>> _triangles = new List<List<int>> { new List<int>() };
        private readonly Func<string, Vector2> _uv;
        private Matrix4x4 _matrix = Matrix4x4.identity;

        /// <summary>The colour names are of <see cref="KitPalette"/> unless another palette is given.</summary>
        public KitMesh(Func<string, Vector2> uv = null) => _uv = uv ?? KitPalette.Uv;

        /// <summary>Everything drawn inside is moved, turned and scaled together.</summary>
        public KitMesh At(Vector3 position, float yaw, Action<KitMesh> draw, float scale = 1f) =>
            At(position, new Vector3(0f, yaw, 0f), draw, scale);

        public KitMesh At(Vector3 position, Vector3 angles, Action<KitMesh> draw, float scale = 1f)
        {
            var before = _matrix;
            _matrix = before * Matrix4x4.TRS(position, Quaternion.Euler(angles), Vector3.one * scale);
            draw(this);
            _matrix = before;
            return this;
        }

        /// <summary>A box; the top can be narrower than the bottom.</summary>
        public KitMesh Box(Vector3 center, Vector3 size, string color, Vector3 angles = default, float top = 1f)
        {
            var turn = Quaternion.Euler(angles);
            var half = size * 0.5f;
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float width = (i & 2) != 0 ? top : 1f;
                c[i] = center + turn * new Vector3((i & 1) != 0 ? half.x * width : -half.x * width,
                    (i & 2) != 0 ? half.y : -half.y, (i & 4) != 0 ? half.z * width : -half.z * width);
            }

            Quad(c[0], c[1], c[3], c[2], center, color);
            Quad(c[4], c[5], c[7], c[6], center, color);
            Quad(c[0], c[4], c[6], c[2], center, color);
            Quad(c[1], c[5], c[7], c[3], center, color);
            Quad(c[2], c[3], c[7], c[6], center, color);
            Quad(c[0], c[1], c[5], c[4], center, color);
            return this;
        }

        /// <summary>A cylinder along y, or a cone when the top radius is 0.</summary>
        public KitMesh Tube(Vector3 center, float radius, float height, string color, int sides = 8, float top = -1f,
            Vector3 angles = default)
        {
            if (top < 0f) top = radius;
            var turn = Quaternion.Euler(angles);
            Vector3 up = turn * Vector3.up * (height * 0.5f);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 da = turn * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 db = turn * new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 a0 = center - up + da * radius, b0 = center - up + db * radius;
                Vector3 a1 = center + up + da * top, b1 = center + up + db * top;
                if (radius > 0f)
                {
                    Triangle(a0, b0, top > 0f ? b1 : center + up, center, color);
                    Triangle(center - up, a0, b0, center, color);
                }

                if (top <= 0f) continue;
                Triangle(a0, b1, a1, center, color);
                Triangle(center + up, a1, b1, center, color);
            }

            return this;
        }

        /// <summary>A faceted ball squeezed to the size.</summary>
        public KitMesh Ball(Vector3 center, Vector3 size, string color, int sides = 8)
        {
            int rings = Mathf.Max(3, sides / 2);
            Vector3 Point(int ring, int side)
            {
                float v = ring * Mathf.PI / rings, u = side * Mathf.PI * 2f / sides;
                return center + Vector3.Scale(size * 0.5f,
                    new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)));
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    if (r > 0) Triangle(Point(r, s), Point(r, s + 1), Point(r + 1, s), center, color);
                    if (r < rings - 1) Triangle(Point(r, s + 1), Point(r + 1, s + 1), Point(r + 1, s), center, color);
                }
            }

            return this;
        }

        /// <summary>A flat painted patch on the road, seen from above.</summary>
        public KitMesh Flat(float x, float z, float width, float length, string color, float yaw = 0f, float y = 0.03f)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var center = new Vector3(x, y, z);
            Vector3 r = turn * new Vector3(width * 0.5f, 0f, 0f), f = turn * new Vector3(0f, 0f, length * 0.5f);
            Quad(center - r - f, center + r - f, center + r + f, center - r + f, center + Vector3.down, color);
            return this;
        }

        /// <summary>A flat round or many-cornered patch.</summary>
        public KitMesh Disc(float x, float z, float radius, string color, int sides = 9, float y = 0.03f, float squeeze = 1f)
        {
            var center = new Vector3(x, y, z);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, b = (i + 1) * Mathf.PI * 2f / sides;
                Triangle(center, center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) * squeeze) * radius,
                    center + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b) * squeeze) * radius, center + Vector3.down, color);
            }

            return this;
        }

        /// <summary>A flat strip with a tiled texture in its own submesh; one tile of the texture covers the period.</summary>
        public KitMesh Plane(int submesh, float xMin, float xMax, float zMin, float zMax, float y, float period)
        {
            while (_triangles.Count <= submesh) _triangles.Add(new List<int>());

            int first = _vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3((i & 1) != 0 ? xMax : xMin, y, (i & 2) != 0 ? zMax : zMin);
                _vertices.Add(p);
                _normals.Add(Vector3.up);
                _uvs.Add(new Vector2(p.x / period, p.z / period));
            }

            _triangles[submesh].AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 });
            return this;
        }

        public Mesh Save(string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.subMeshCount = _triangles.Count;
            for (int i = 0; i < _triangles.Count; i++) mesh.SetTriangles(_triangles[i], i);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, string color)
        {
            Triangle(a, b, c, inside, color);
            Triangle(a, c, d, inside, color);
        }

        // Turned to look away from the inside of the shape, so the order of the corners does not matter.
        private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, string color)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-10f) return;
            if (Vector3.Dot(normal, a - inside) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }

            normal = _matrix.MultiplyVector(normal).normalized;
            var uv = _uv(color);
            foreach (var corner in new[] { a, b, c })
            {
                _triangles[0].Add(_vertices.Count);
                _vertices.Add(_matrix.MultiplyPoint3x4(corner));
                _normals.Add(normal);
                _uvs.Add(uv);
            }
        }
    }
}
