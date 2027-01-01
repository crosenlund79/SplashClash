using System;
using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>Organic and crafted shapes: sculpted blobs, lofted bodies, swept straps and hoses, bevelled plastic plates and leaf cards.</summary>
    public sealed partial class MeshKit
    {
        /// <summary>One cross-section of a loft, lying in the XZ plane.</summary>
        public struct Ring { public Vector3 c; public float x, z; public Ring(float y, float x, float z, float oz = 0f, float ox = 0f) { c = new Vector3(ox, y, oz); this.x = x; this.z = z; } }

        /// <summary>
        /// Wood runs along the longest side of each part, broad parts become planks, and tanks know how high each point sits.
        /// Stored per vertex, so grain and water level follow moving props.
        /// </summary>
        void PatternCoordinates()
        {
            int k = (int)_pat;
            if (k != (int)Pattern.Wood && k != (int)Pattern.Bark && k != (int)Pattern.Tank) return;
            if (k == (int)Pattern.Tank)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = _start; i < _v.Count; i++) { lo = Mathf.Min(lo, _v[i].y); hi = Mathf.Max(hi, _v[i].y); }
                for (int i = _start; i < _v.Count; i++) { var u = _uv[i]; u.y = Mathf.InverseLerp(lo, hi, _v[i].y); _uv[i] = u; }
                return;
            }
            Matrix4x4 inv = _m.inverse; Vector3 scale = new Vector3(_m.GetColumn(0).magnitude, _m.GetColumn(1).magnitude, _m.GetColumn(2).magnitude), min = Vector3.one * 1e9f, max = -min;
            for (int i = _start; i < _v.Count; i++) { Vector3 p = Vector3.Scale(inv.MultiplyPoint3x4(_v[i]), scale); min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            Vector3 e = max - min; int a = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2, b = (a + 1) % 3, c = (a + 2) % 3;
            if (e[c] > e[b]) { int t = b; b = c; c = t; }
            bool planks = k == (int)Pattern.Wood && e[b] > 0.62f; float seed = Mathf.Repeat(_start * 0.0137f, 7f);
            for (int i = _start; i < _v.Count; i++)
            {
                Vector3 p = Vector3.Scale(inv.MultiplyPoint3x4(_v[i]), scale);
                _uv[i] = new Vector4(planks ? (float)Pattern.Planks : k, p[a] + seed * 3.1f, p[b] - min[b] + (planks ? 0f : seed), p[c] + seed);
            }
        }

        /// <summary>Smooth skin over a grid of points whose first and last column coincide (closed) or not (open).</summary>
        void Skin(Vector3[] p, int cols, int rows, bool closed, Func<int, int, Vector3> outward)
        {
            int f = _v.Count;
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int l = i - 1, r = i + 1;
                    if (closed) { if (l < 0) l = cols - 2; if (r >= cols) r = 1; } else { l = Mathf.Max(0, l); r = Mathf.Min(cols - 1, r); }
                    int d = Mathf.Max(0, j - 1), u = Mathf.Min(rows - 1, j + 1);
                    Vector3 du = p[j * cols + r] - p[j * cols + l], dv = p[u * cols + i] - p[d * cols + i], o = outward(i, j);
                    if (du.sqrMagnitude < 1e-9f) { int near = j == 0 ? 1 : j == rows - 1 ? rows - 2 : j; du = p[near * cols + r] - p[near * cols + l]; }
                    Vector3 n = Vector3.Cross(du, dv);
                    if (n.sqrMagnitude < 1e-12f) n = o; else n.Normalize();
                    if (Vector3.Dot(n, o) < 0f) n = -n;
                    Vert(p[j * cols + i], n, i / (float)(cols - 1), j / (float)(rows - 1));
                }
            for (int j = 0; j < rows - 1; j++) for (int i = 0; i < cols - 1; i++) { int a = f + j * cols + i; Quad(a, a + 1, a + cols + 1, a + cols); }
        }

        /// <summary>Sphere pushed into shape by a function from unit direction to point.</summary>
        public MeshKit Blob(Vector3 pos, Func<Vector3, Vector3> shape, Color color, float gloss = 0.2f, Pattern pattern = Pattern.Plain, Quaternion? rot = null, int seg = 18)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            int rows = Mathf.Max(7, seg * 2 / 3) + 1, cols = seg + 1; var p = new Vector3[rows * cols]; var d = new Vector3[rows * cols];
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    float a = Mathf.PI * j / (rows - 1), b = 2f * Mathf.PI * (i % seg) / seg;
                    var v = d[j * cols + i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)); p[j * cols + i] = shape(v);
                }
            Skin(p, cols, rows, true, (i, j) => d[j * cols + i]);
            FixWinding(); return this;
        }

        /// <summary>
        /// Body through a stack of elliptical sections. <paramref name="square"/> above 2 makes them boxier; an arc below 360 degrees leaves
        /// a gap, for open vests. Angle 90 is the front (+Z).
        /// </summary>
        public MeshKit Loft(Vector3 pos, Ring[] rings, Color color, float gloss = 0.2f, Pattern pattern = Pattern.Plain, Quaternion? rot = null, int seg = 16, float square = 2f, float from = 0f, float to = 360f, bool cap = true)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            bool closed = to - from > 359f; cap &= closed; int n = rings.Length, rows = n + (cap ? 2 : 0), cols = seg + 1; var p = new Vector3[rows * cols];
            for (int j = 0; j < rows; j++)
            {
                int k = cap ? Mathf.Clamp(j - 1, 0, n - 1) : j; float s = cap && (j == 0 || j == rows - 1) ? 0f : 1f; Ring r = rings[k];
                for (int i = 0; i < cols; i++)
                {
                    float a = Mathf.Lerp(from, to, closed && i == seg ? 0f : i / (float)seg) * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a);
                    if (square != 2f) { float e = 2f / square; c = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e); q = Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), e); }
                    p[j * cols + i] = r.c + new Vector3(c * r.x, 0f, q * r.z) * s;
                }
            }
            Skin(p, cols, rows, closed, (i, j) =>
            {
                if (cap && j == 0) return Vector3.down; if (cap && j == rows - 1) return Vector3.up;
                Vector3 c = rings[cap ? j - 1 : j].c; return p[j * cols + i] - c;
            });
            FixWinding(); return this;
        }

        /// <summary>Sweeps a flat or round section along a path: straps, hoses, hair strands, ribbons. Radii are across and out.</summary>
        public MeshKit Sweep(Vector3[] path, Func<float, Vector2> radius, Vector3 outHint, Color color, float gloss = 0.2f, Pattern pattern = Pattern.Plain, int seg = 8, int steps = 0)
        {
            Begin(Vector3.zero, Quaternion.identity, Vector3.one, color, gloss, pattern);
            int m = steps > 0 ? steps : Mathf.Max(2, (path.Length - 1) * 3), rows = m + 3, cols = seg + 1; var p = new Vector3[rows * cols]; var mid = new Vector3[rows];
            for (int j = 0; j < rows; j++)
            {
                float t = Mathf.Clamp01((j - 1) / (float)m); Vector3 c = Spline(path, t), dir = (Spline(path, Mathf.Min(1f, t + 0.02f)) - Spline(path, Mathf.Max(0f, t - 0.02f))).normalized;
                Vector3 side = Vector3.Cross(dir, outHint); if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(dir, Vector3.forward); if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(dir, Vector3.right);
                side.Normalize(); Vector3 up = Vector3.Cross(side, dir); Vector2 r = j == 0 || j == rows - 1 ? Vector2.zero : radius(t); mid[j] = c;
                for (int i = 0; i < cols; i++) { float a = 2f * Mathf.PI * (i % seg) / seg; p[j * cols + i] = c + side * Mathf.Cos(a) * r.x + up * Mathf.Sin(a) * r.y; }
            }
            Vector3 start = mid[0] - mid[2], end = mid[rows - 1] - mid[rows - 3];
            Skin(p, cols, rows, true, (i, j) => j == 0 ? start : j == rows - 1 ? end : p[j * cols + i] - mid[j]);
            FixWinding(); return this;
        }

        public MeshKit Sweep(Vector3[] path, float across, float thick, Vector3 outHint, Color color, float gloss = 0.2f, Pattern pattern = Pattern.Plain, int seg = 8, int steps = 0) { var r = new Vector2(across, thick); return Sweep(path, t => r, outHint, color, gloss, pattern, seg, steps); }

        /// <summary>Catmull-Rom through all points.</summary>
        public static Vector3 Spline(Vector3[] p, float t)
        {
            if (p.Length == 1) return p[0];
            float f = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min((int)f, p.Length - 2); f -= i;
            Vector3 b = p[i], c = p[i + 1], a = i > 0 ? p[i - 1] : b * 2f - c, d = i + 2 < p.Length ? p[i + 2] : c * 2f - b;
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }

        /// <summary>Convex outline (XY) with bevelled edges: the moulded plastic look of toys.</summary>
        public MeshKit Plate(Vector3 pos, Vector2[] o, float depth, float bevel, Color color, float gloss = 0.6f, Pattern pattern = Pattern.Plain, Quaternion? rot = null)
        {
            Begin(pos, rot ?? Quaternion.identity, Vector3.one, color, gloss, pattern);
            int n = o.Length; float h = depth * 0.5f; bevel = Mathf.Min(bevel, h * 0.9f); Vector2 mid = Vector2.zero; foreach (var q in o) mid += q; mid /= n;
            var inner = new Vector2[n]; var en = new Vector2[n];
            for (int i = 0; i < n; i++) { Vector2 d = o[(i + 1) % n] - o[i], m = new Vector2(d.y, -d.x).normalized; if (Vector2.Dot(m, (o[i] + o[(i + 1) % n]) * 0.5f - mid) < 0f) m = -m; en[i] = m; }
            for (int i = 0; i < n; i++) { Vector2 m = en[i] + en[(i + n - 1) % n]; inner[i] = o[i] - m / Mathf.Max(0.5f, 0.5f * m.sqrMagnitude) * bevel; }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 fn = Vector3.forward * s; int c = Vert(new Vector3(mid.x, mid.y, h * s), fn), f = _v.Count;
                for (int i = 0; i < n; i++) Vert(new Vector3(inner[i].x, inner[i].y, h * s), fn);
                for (int i = 0; i < n; i++) Tri(c, f + i, f + (i + 1) % n);
                for (int i = 0; i < n; i++)
                {
                    int k = (i + 1) % n; Vector3 e = en[i];
                    Quad(Vert(new Vector3(inner[i].x, inner[i].y, h * s), fn), Vert(new Vector3(inner[k].x, inner[k].y, h * s), fn), Vert(new Vector3(o[k].x, o[k].y, (h - bevel) * s), e), Vert(new Vector3(o[i].x, o[i].y, (h - bevel) * s), e));
                }
            }
            for (int i = 0; i < n; i++)
            {
                int k = (i + 1) % n; Vector3 e = en[i]; float z = h - bevel;
                Quad(Vert(new Vector3(o[i].x, o[i].y, -z), e), Vert(new Vector3(o[k].x, o[k].y, -z), e), Vert(new Vector3(o[k].x, o[k].y, z), e), Vert(new Vector3(o[i].x, o[i].y, z), e));
            }
            FixWinding(); return this;
        }

        /// <summary>A filled water balloon hanging from its knot.</summary>
        public MeshKit WaterBalloon(Vector3 knot, float r, Color c, Color dark, Quaternion? rot = null, int seg = 12)
        {
            Lathe(knot, new[] { new Vector2(0f, -2.25f * r), new Vector2(0.58f * r, -2.08f * r), new Vector2(0.95f * r, -1.55f * r), new Vector2(0.97f * r, -1.1f * r), new Vector2(0.68f * r, -0.55f * r), new Vector2(0.26f * r, -0.16f * r), new Vector2(0.13f * r, 0f), new Vector2(0.24f * r, 0.16f * r), new Vector2(0f, 0.12f * r) }, c, 0.95f, Pattern.Rubber, rot, seg, true);
            return Torus(knot, 0.14f * r, 0.08f * r, dark, 0.5f, Pattern.Plain, rot, 0f, 360f, 8);
        }

        /// <summary>Leaf cards scattered over an ellipsoid, for the foliage material. Normals point away from the centre, so a crown shades as one soft volume.</summary>
        public MeshKit Leaves(Vector3 center, Vector3 diameter, int count, float size, Color color, int kind, System.Random rnd)
        {
            Begin(center, Quaternion.identity, Vector3.one, color, 0f, Pattern.Plain); Color baseCol = _col; Vector3 r = diameter * 0.5f;
            Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count, a = i * 2.39996f + R(-0.3f, 0.3f), s = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var d = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                if (y < -0.55f && (i & 1) == 0) continue;
                Vector3 p = Vector3.Scale(d, r) * R(0.86f, 1.06f), n = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized, look = (n + new Vector3(R(-1f, 1f), R(-0.6f, 1f), R(-1f, 1f)) * 0.55f).normalized;
                Quaternion q = Quaternion.LookRotation(look, Vector3.up) * Quaternion.Euler(0f, 0f, R(0f, 360f)); float h = size * R(0.38f, 0.64f); n = (n + Vector3.up * 0.25f).normalized;
                float shade = R(0.82f, 1.14f) * Mathf.Lerp(0.66f, 1.08f, d.y * 0.5f + 0.5f); _col = new Color(baseCol.r * shade * R(0.92f, 1.12f), baseCol.g * shade, baseCol.b * shade * R(0.8f, 1.05f), R(0f, 1f)); _pat = kind;
                Quad(Vert(p + q * new Vector3(-h, -h, 0f), n, 0f, 0f), Vert(p + q * new Vector3(h, -h, 0f), n, 1f, 0f), Vert(p + q * new Vector3(h, h, 0f), n, 1f, 1f), Vert(p + q * new Vector3(-h, h, 0f), n, 0f, 1f));
            }
            return this;
        }

        /// <summary>Two-sided triangle of cloth.</summary>
        public MeshKit Panel(Vector3 a, Vector3 b, Vector3 c, Color color, Pattern pattern)
        {
            Begin(Vector3.zero, Quaternion.identity, Vector3.one, color, 0f, pattern); Vector3 n = Vector3.Cross(b - a, c - a).normalized, t = n * 0.012f;
            Tri(Vert(a + t, n), Vert(b + t, n), Vert(c + t, n)); Tri(Vert(a - t, -n), Vert(b - t, -n), Vert(c - t, -n)); FixWinding(); return this;
        }

        /// <summary>Single leaf card facing roughly along n.</summary>
        public MeshKit Leaf(Vector3 at, Vector3 n, float size, Color color, int kind, float shade, System.Random rnd)
        {
            Begin(Vector3.zero, Quaternion.identity, Vector3.one, color, 0f, Pattern.Plain); Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a); _pat = kind; shade *= R(0.84f, 1.14f); _col = new Color(_col.r * shade * R(0.92f, 1.12f), _col.g * shade, _col.b * shade * R(0.8f, 1.05f), R(0f, 1f));
            Vector3 look = (n + new Vector3(R(-1f, 1f), R(-0.5f, 1f), R(-1f, 1f)) * 0.5f).normalized; Quaternion q = Quaternion.LookRotation(look, Mathf.Abs(look.y) > 0.95f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0f, 0f, R(0f, 360f)); float h = size * 0.5f; n = (n + Vector3.up * 0.25f).normalized;
            Quad(Vert(at + q * new Vector3(-h, -h, 0f), n, 0f, 0f), Vert(at + q * new Vector3(h, -h, 0f), n, 1f, 0f), Vert(at + q * new Vector3(h, h, 0f), n, 1f, 1f), Vert(at + q * new Vector3(-h, h, 0f), n, 0f, 1f)); return this;
        }

        /// <summary>Card hanging down and out from a point: conifer branches.</summary>
        public MeshKit Bough(Vector3 at, Quaternion q, float size, Color color, int kind, System.Random rnd)
        {
            Begin(Vector3.zero, Quaternion.identity, Vector3.one, color, 0f, Pattern.Plain); _pat = kind; _col.a = (float)rnd.NextDouble(); Vector3 d = q * Vector3.forward, s = q * Vector3.right * size * 0.62f, n = (Vector3.ProjectOnPlane(d, Vector3.up) + Vector3.up * 0.7f).normalized; Vector3 foot = at - d * size * 0.15f, tip = at + d * size * 1.1f;
            Quad(Vert(tip - s, n, 0f, 0f), Vert(tip + s, n, 1f, 0f), Vert(foot + s, n, 1f, 1f), Vert(foot - s, n, 0f, 1f)); return this;
        }

        /// <summary>One upright card, for tufts, ferns and flower heads.</summary>
        public MeshKit Card(Vector3 foot, float width, float height, float yaw, Color color, int kind, float lean = 0f)
        {
            Begin(foot, Quaternion.Euler(lean, yaw, 0f), Vector3.one, color, 0.5f, Pattern.Plain); _pat = kind; float w = width * 0.5f; Vector3 n = Quaternion.Inverse(Quaternion.Euler(lean, yaw, 0f)) * Vector3.up;
            Quad(Vert(new Vector3(-w, 0f, 0f), n, 0f, 0f), Vert(new Vector3(w, 0f, 0f), n, 1f, 0f), Vert(new Vector3(w, height, 0f), n, 1f, 1f), Vert(new Vector3(-w, height, 0f), n, 0f, 1f));
            return this;
        }

        /// <summary>Short pointed blade; uv.y holds the height share so the shader can bend, tint and fade it.</summary>
        public MeshKit Blade(Vector3 foot, float height, float width, float yaw, float lean, float tone)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f); Vector3 s = q * new Vector3(width * 0.5f, 0f, 0f), tip = foot + q * new Vector3(0f, height, lean); var c = new Color(tone, tone, tone, 1f); int f = _v.Count;
            foreach (int k in new[] { 0, 1, 2 }) { _v.Add(k == 0 ? foot - s : k == 1 ? foot + s : tip); _n.Add(Vector3.up); _c.Add(c); _uv.Add(new Vector4(foot.x, k == 2 ? height : 0f, foot.y, foot.z)); }
            Tri(f, f + 1, f + 2); return this;
        }
    }
}
