using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    public enum Pattern { Plain, Wood, Grass, Patio, Pool, Stripes, Foliage, Brick, Dirt, Shingle, Camo, Cloth, Hair, Skin, Tank, Siding, Bark, Planks, Rubber }

    /// <summary>
    /// Collects coloured primitives into one mesh. Colour lives in the vertices (alpha = gloss) and the surface pattern in uv.x,
    /// so whole props and arena sections render with a single material.
    /// </summary>
    public sealed partial class MeshKit
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Color> _c = new List<Color>();
        readonly List<Vector4> _uv = new List<Vector4>();
        readonly List<int> _t = new List<int>();
        public Matrix4x4 Root = Matrix4x4.identity;
        public int VertexCount { get { return _v.Count; } }

        Matrix4x4 _m, _nm; Color _col; float _pat;
        int _start;

        void Begin(Vector3 pos, Quaternion rot, Vector3 scale, Color color, float gloss, Pattern pattern)
        {
            _m = Root * Matrix4x4.TRS(pos, rot, scale); _nm = _m.inverse.transpose;
            _col = color.linear; _col.a = gloss; _pat = (float)pattern; _start = _v.Count;
        }

        int Vert(Vector3 p, Vector3 n, float u = 0f, float v = 0f)
        {
            _v.Add(_m.MultiplyPoint3x4(p));
            _n.Add(_nm.MultiplyVector(n).normalized);
            _c.Add(_col); _uv.Add(new Vector4(_pat, 0f, u, v));
            return _v.Count - 1;
        }

        void Tri(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Box with rounded edges, centred on pos.</summary>
        public MeshKit Box(Vector3 pos, Vector3 size, Color color, float round = 0.06f, float gloss = 0.35f, Pattern pattern = Pattern.Plain, Quaternion? rot = null)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            Vector3 h = size * 0.5f;
            float r = Mathf.Min(round, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
            int seg = r > 0.12f ? 4 : 2;
            var axes = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int n = seg * 2 + 2;
            foreach (var f in axes)
            {
                Vector3 u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(f, u);
                int first = _v.Count;
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        // Two arcs per axis: indices 0..seg on the low side and seg+1..end on the high side.
                        float ai = (i <= seg ? i - seg : i - seg - 1) / (float)seg * 45f * Mathf.Deg2Rad, aj = (j <= seg ? j - seg : j - seg - 1) / (float)seg * 45f * Mathf.Deg2Rad;
                        Vector3 dir = (f + u * Mathf.Tan(ai) + w * Mathf.Tan(aj)).normalized;
                        Vector3 inner = Vector3.Scale(f, h - Vector3.one * r) + u * ((i <= seg ? -1f : 1f) * (Mathf.Abs(Vector3.Dot(h, u)) - r)) + w * ((j <= seg ? -1f : 1f) * (Mathf.Abs(Vector3.Dot(h, w)) - r));
                        Vert(inner + dir * r, dir, i / (float)(n - 1), j / (float)(n - 1));
                    }
                for (int j = 0; j < n - 1; j++)
                    for (int i = 0; i < n - 1; i++)
                    {
                        int a = first + j * n + i;
                        Quad(a, a + 1, a + n + 1, a + n);
                    }
            }
            FixWinding();
            return this;
        }

        public MeshKit Ball(Vector3 pos, Vector3 diameter, Color color, float gloss = 0.35f, Pattern pattern = Pattern.Plain, Quaternion? rot = null, int seg = 16)
        {
            Begin(pos, rot ?? Quaternion.identity, diameter * 0.5f, color, gloss, pattern);
            int rings = Mathf.Max(6, seg * 2 / 3);
            for (int j = 0; j <= rings; j++)
            {
                float a = Mathf.PI * j / rings;
                for (int i = 0; i <= seg; i++)
                {
                    float b = 2f * Mathf.PI * i / seg;
                    var p = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    Vert(p, p, i / (float)seg * 6f, j / (float)rings);
                }
            }
            Grid(seg + 1, rings + 1);
            FixWinding();
            return this;
        }

        void Grid(int cols, int rows)
        {
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < cols - 1; i++)
                {
                    int a = _start + j * cols + i;
                    Quad(a, a + 1, a + cols + 1, a + cols);
                }
        }

        /// <summary>Surface of revolution around +Y. Profile points are (radius, height), bottom to top.</summary>
        public MeshKit Lathe(Vector3 pos, Vector2[] profile, Color color, float gloss = 0.35f, Pattern pattern = Pattern.Plain, Quaternion? rot = null, int seg = 20, bool smooth = false, float vScale = 1f)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            for (int k = 0; k < profile.Length - 1; k++)
            {
                Vector2 a = profile[k], b = profile[k + 1];
                Vector2 na = Normal(profile, k, smooth, true), nb = Normal(profile, k, smooth, false);
                int first = _v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float t = 2f * Mathf.PI * i / seg, c = Mathf.Cos(t), s = Mathf.Sin(t);
                    Vert(new Vector3(a.x * c, a.y, a.x * s), new Vector3(na.x * c, na.y, na.x * s), i / (float)seg, a.y * vScale);
                    Vert(new Vector3(b.x * c, b.y, b.x * s), new Vector3(nb.x * c, nb.y, nb.x * s), i / (float)seg, b.y * vScale);
                }
                for (int i = 0; i < seg; i++) { int q = first + i * 2; Quad(q, q + 1, q + 3, q + 2); }
            }
            FixWinding();
            return this;
        }

        static Vector2 SegNormal(Vector2 a, Vector2 b) { Vector2 d = b - a; return new Vector2(d.y, -d.x).normalized; }
        static Vector2 Normal(Vector2[] p, int k, bool smooth, bool atStart)
        {
            Vector2 n = SegNormal(p[k], p[k + 1]);
            if (!smooth) return n;
            if (atStart && k > 0) return (n + SegNormal(p[k - 1], p[k])).normalized;
            if (!atStart && k < p.Length - 2) return (n + SegNormal(p[k + 1], p[k + 2])).normalized;
            return n;
        }

        public MeshKit Cylinder(Vector3 pos, float radius, float height, Color color, float gloss = 0.35f, Pattern pattern = Pattern.Plain, Quaternion? rot = null, float topRadius = -1f, int seg = 18)
        {
            float rt = topRadius < 0f ? radius : topRadius, b = Mathf.Min(0.03f, height * 0.2f, Mathf.Min(radius, rt) * 0.5f), h = height * 0.5f;
            return Lathe(pos, new[] { new Vector2(0f, -h), new Vector2(radius - b, -h), new Vector2(radius, -h + b), new Vector2(rt, h - b), new Vector2(Mathf.Max(0f, rt - b), h), new Vector2(0f, h) }, color, gloss, pattern, rot, seg);
        }

        public MeshKit Capsule(Vector3 a, Vector3 b, float ra, float rb, Color color, float gloss = 0.35f, Pattern pattern = Pattern.Plain, int seg = 14)
        {
            Vector3 d = b - a; float len = d.magnitude;
            var p = new List<Vector2>();
            for (int i = 0; i <= 5; i++) { float t = -Mathf.PI * 0.5f + Mathf.PI * 0.5f * i / 5; p.Add(new Vector2(Mathf.Cos(t) * ra, Mathf.Sin(t) * ra)); }
            for (int i = 0; i <= 5; i++) { float t = Mathf.PI * 0.5f * i / 5; p.Add(new Vector2(Mathf.Cos(t) * rb, len + Mathf.Sin(t) * rb)); }
            return Lathe(a, p.ToArray(), color, gloss, pattern, Quaternion.FromToRotation(Vector3.up, d.normalized), seg, true);
        }

        /// <summary>Ring or arc lying in the XZ plane.</summary>
        public MeshKit Torus(Vector3 pos, float radius, float tube, Color color, float gloss = 0.6f, Pattern pattern = Pattern.Plain, Quaternion? rot = null, float fromDeg = 0f, float toDeg = 360f, int seg = 36, float stripes = 0f)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            const int ring = 12;
            for (int i = 0; i <= seg; i++)
            {
                float t = Mathf.Lerp(fromDeg, toDeg, i / (float)seg) * Mathf.Deg2Rad;
                Vector3 o = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t));
                for (int j = 0; j <= ring; j++)
                {
                    float p = 2f * Mathf.PI * j / ring;
                    Vector3 n = o * Mathf.Cos(p) + Vector3.up * Mathf.Sin(p);
                    Vert(o * radius + n * tube, n, j / (float)ring, i / (float)seg * stripes);
                }
            }
            Grid(ring + 1, seg + 1);
            FixWinding();
            if (Mathf.Abs(toDeg - fromDeg) < 359f)
                foreach (float deg in new[] { fromDeg, toDeg })
                {
                    float t = deg * Mathf.Deg2Rad;
                    Vector3 end = pos + (rot ?? Quaternion.identity) * (new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * radius);
                    Ball(end, Vector3.one * tube * 2f, color, gloss, Pattern.Plain, null, 12);
                }
            return this;
        }

        /// <summary>Extrudes a convex outline (XY, any order around) along Z, flat shaded.</summary>
        public MeshKit Prism(Vector3 pos, Vector2[] outline, float depth, Color color, float gloss = 0.35f, Pattern pattern = Pattern.Plain, Quaternion? rot = null)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            float h = depth * 0.5f;
            int n = outline.Length;
            Vector2 mid = Vector2.zero; foreach (var p in outline) mid += p; mid /= n;
            for (int side = -1; side <= 1; side += 2)
            {
                int c = Vert(new Vector3(mid.x, mid.y, h * side), Vector3.forward * side);
                int f = _v.Count;
                for (int i = 0; i < n; i++) Vert(new Vector3(outline[i].x, outline[i].y, h * side), Vector3.forward * side);
                for (int i = 0; i < n; i++) Tri(c, f + i, f + (i + 1) % n);
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % n], d = b - a;
                Vector2 nn = new Vector2(d.y, -d.x).normalized;
                if (Vector2.Dot(nn, (a + b) * 0.5f - mid) < 0f) nn = -nn;
                Vector3 nm = nn;
                int q0 = Vert(new Vector3(a.x, a.y, -h), nm), q1 = Vert(new Vector3(b.x, b.y, -h), nm), q2 = Vert(new Vector3(b.x, b.y, h), nm), q3 = Vert(new Vector3(a.x, a.y, h), nm);
                Quad(q0, q1, q2, q3);
            }
            FixWinding();
            return this;
        }

        /// <summary>Flat disc or ring facing up, for grounds.</summary>
        public MeshKit Disc(Vector3 pos, float inner, float outer, Color color, float gloss, Pattern pattern, int seg = 72, int rings = 1)
        {
            Begin(pos, Quaternion.identity, Vector3.one, color, gloss, pattern);
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float t = 2f * Mathf.PI * i / seg, r = Mathf.Lerp(inner, outer, j / (float)rings);
                    Vert(new Vector3(Mathf.Cos(t) * r, 0f, Mathf.Sin(t) * r), Vector3.up);
                }
            Grid(seg + 1, rings + 1);
            FixWinding();
            return this;
        }

        /// <summary>Orients the triangles added since Begin so they agree with the vertex normals, then lays out pattern coordinates.</summary>
        void FixWinding()
        {
            for (int i = _t.Count - 3; i >= 0 && _t[i] >= _start; i -= 3)
            {
                int a = _t[i], b = _t[i + 1], c = _t[i + 2];
                if (Vector3.Dot(Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]), _n[a] + _n[b] + _n[c]) < 0f) { _t[i + 1] = c; _t[i + 2] = b; }
            }
            PatternCoordinates();
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v); m.SetNormals(_n); m.SetColors(_c); m.SetUVs(0, _uv); m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }

        public GameObject Spawn(string name, Transform parent, Material mat, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
