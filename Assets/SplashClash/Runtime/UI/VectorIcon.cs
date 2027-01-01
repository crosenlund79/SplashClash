using UnityEngine;
using UnityEngine.UIElements;

namespace SplashClash
{
    /// <summary>All HUD and menu icons, drawn as vectors so they stay crisp and always use palette colours.</summary>
    public sealed class VectorIcon : VisualElement
    {
        string _name; Color _color = Color.white, _back = Color.clear; float _ring = -1f; Color _ringColor = Color.white; bool _dim;
        public VectorIcon(string name, float size, Color color) { _name = name; _color = color; style.width = size; style.height = size; style.flexShrink = 0f; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

        public string Icon { set { if (_name != value) { _name = value; MarkDirtyRepaint(); } } }
        public Color Color { set { if (_color != value) { _color = value; MarkDirtyRepaint(); } } }
        /// <summary>Round badge behind the icon.</summary>
        public VectorIcon Badge(Color c) { _back = c; MarkDirtyRepaint(); return this; }
        /// <summary>Clockwise progress ring, 0..1; negative hides it.</summary>
        public void SetRing(float v, Color c) { if (Mathf.Abs(v - _ring) < 0.004f && c == _ringColor) return; _ring = v; _ringColor = c; MarkDirtyRepaint(); }
        public bool Dim { set { if (_dim != value) { _dim = value; MarkDirtyRepaint(); } } }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; float s = Mathf.Min(contentRect.width, contentRect.height); if (s < 2f) return;
            Vector2 c = contentRect.center; float r = s * 0.5f;
            if (_back.a > 0f) { p.fillColor = _back; Circle(p, c, r * 0.92f); }
            if (_ring >= 0f)
            {
                p.lineWidth = r * 0.17f; p.strokeColor = new Color(1f, 1f, 1f, 0.22f); p.BeginPath(); p.Arc(c, r * 0.9f, 0f, 360f); p.Stroke();
                p.strokeColor = _ringColor; p.lineCap = LineCap.Round; p.BeginPath(); p.Arc(c, r * 0.9f, -90f, -90f + 359.9f * Mathf.Clamp01(_ring)); p.Stroke();
            }
            Shape(p, _name, c, r * (_back.a > 0f || _ring >= 0f ? 0.56f : 0.94f), _dim ? _color.Alpha(0.4f) : _color);
        }

        public static void Circle(Painter2D p, Vector2 c, float r) { p.BeginPath(); p.Arc(c, r, 0f, 360f); p.ClosePath(); p.Fill(); }
        static void Poly(Painter2D p, Vector2 c, float r, params float[] xy) { p.BeginPath(); for (int i = 0; i < xy.Length; i += 2) { var v = c + new Vector2(xy[i], xy[i + 1]) * r; if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.ClosePath(); p.Fill(); }
        static void Line(Painter2D p, Vector2 c, float r, float w, params float[] xy) { p.lineWidth = w * r; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); for (int i = 0; i < xy.Length; i += 2) { var v = c + new Vector2(xy[i], xy[i + 1]) * r; if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.Stroke(); }

        static void Drop(Painter2D p, Vector2 c, float r)
        {
            p.BeginPath(); p.MoveTo(c + new Vector2(0f, -1f) * r);
            p.BezierCurveTo(c + new Vector2(0.18f, -0.55f) * r, c + new Vector2(0.72f, -0.1f) * r, c + new Vector2(0.72f, 0.3f) * r);
            p.BezierCurveTo(c + new Vector2(0.72f, 0.72f) * r, c + new Vector2(0.4f, 1f) * r, c + new Vector2(0f, 1f) * r);
            p.BezierCurveTo(c + new Vector2(-0.4f, 1f) * r, c + new Vector2(-0.72f, 0.72f) * r, c + new Vector2(-0.72f, 0.3f) * r);
            p.BezierCurveTo(c + new Vector2(-0.72f, -0.1f) * r, c + new Vector2(-0.18f, -0.55f) * r, c + new Vector2(0f, -1f) * r);
            p.ClosePath(); p.Fill();
        }

        static void Balloon(Painter2D p, Vector2 c, float r, Color col, int kind)
        {
            p.fillColor = col; p.strokeColor = col;
            p.BeginPath(); p.MoveTo(c + new Vector2(0f, 0.86f) * r);
            p.BezierCurveTo(c + new Vector2(0.95f, 0.8f) * r, c + new Vector2(1.05f, -0.35f) * r, c + new Vector2(0.14f, -0.72f) * r);
            p.LineTo(c + new Vector2(0.24f, -0.96f) * r); p.LineTo(c + new Vector2(-0.24f, -0.96f) * r); p.LineTo(c + new Vector2(-0.14f, -0.72f) * r);
            p.BezierCurveTo(c + new Vector2(-1.05f, -0.35f) * r, c + new Vector2(-0.95f, 0.8f) * r, c + new Vector2(0f, 0.86f) * r);
            p.ClosePath(); p.Fill();
            Color w = Color.white.Alpha(col.a);
            if (kind == 2) { p.strokeColor = w; Line(p, c, r, 0.13f, -0.68f, 0.12f, 0f, 0.26f, 0.68f, 0.12f); }
            if (kind == 3)
            {
                p.fillColor = w; Circle(p, c + new Vector2(-0.27f, -0.05f) * r, 0.21f * r); Circle(p, c + new Vector2(0.27f, -0.05f) * r, 0.21f * r);
                p.fillColor = Palette.Ink.Alpha(col.a); Circle(p, c + new Vector2(-0.23f, -0.03f) * r, 0.1f * r); Circle(p, c + new Vector2(0.23f, -0.03f) * r, 0.1f * r); Circle(p, c + new Vector2(0f, 0.4f) * r, 0.14f * r);
            }
            else { p.fillColor = w.Alpha(0.75f * col.a); Circle(p, c + new Vector2(-0.36f, -0.22f) * r, 0.13f * r); }
        }

        public static void Shape(Painter2D p, string name, Vector2 c, float r, Color col)
        {
            p.fillColor = col; p.strokeColor = col;
            switch (name)
            {
                case "drop": Drop(p, c, r); break;
                case "sun":
                    Circle(p, c, r * 0.52f);
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f, x = Mathf.Cos(a), y = Mathf.Sin(a); Line(p, c, r, 0.2f, x * 0.76f, y * 0.76f, x * 0.92f, y * 0.92f); }
                    break;
                case "star":
                    p.BeginPath();
                    for (int i = 0; i < 10; i++) { float a = -Mathf.PI / 2f + i * Mathf.PI / 5f, k = i % 2 == 0 ? 1f : 0.45f; var v = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * k; if (i == 0) p.MoveTo(v); else p.LineTo(v); }
                    p.ClosePath(); p.Fill(); break;
                case "diamond": Poly(p, c, r, 0f, -1f, 0.72f, 0f, 0f, 1f, -0.72f, 0f); break;
                case "triangle": Poly(p, c, r, 0f, -0.85f, 0.92f, 0.72f, -0.92f, 0.72f); break;
                case "clover": for (int i = 0; i < 3; i++) { float a = -Mathf.PI / 2f + i * Mathf.PI * 2f / 3f; Circle(p, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.46f, r * 0.43f); } Line(p, c, r, 0.2f, 0f, 0.1f, 0.1f, 0.9f); break;
                case "crown": Poly(p, c, r, -0.85f, 0.68f, -0.95f, -0.45f, -0.45f, 0.02f, 0f, -0.75f, 0.45f, 0.02f, 0.95f, -0.45f, 0.85f, 0.68f); Circle(p, c + new Vector2(0f, -0.8f) * r, r * 0.15f); Circle(p, c + new Vector2(-0.93f, -0.5f) * r, r * 0.13f); Circle(p, c + new Vector2(0.93f, -0.5f) * r, r * 0.13f); break;
                case "gun0": Poly(p, c, r, -0.55f, -0.42f, 0.5f, -0.42f, 0.5f, -0.02f, -0.02f, 0.02f, -0.18f, 0.75f, -0.62f, 0.75f, -0.48f, 0f, -0.6f, -0.1f); Circle(p, c + new Vector2(0.68f, -0.22f) * r, r * 0.15f); break;
                case "gun1": Poly(p, c, r, -0.95f, -0.4f, 0.35f, -0.4f, 0.35f, 0.06f, -0.4f, 0.06f, -0.5f, 0.62f, -0.82f, 0.62f, -0.72f, 0.06f, -0.95f, 0.06f); Circle(p, c + new Vector2(0.02f, 0.3f) * r, r * 0.34f); foreach (float y in new[] { -0.34f, -0.17f, 0f }) Line(p, c, r, 0.1f, 0.4f, y, 0.9f, y); break;
                case "gun2": p.lineWidth = r * 0.46f; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(c + new Vector2(-0.55f, -0.42f) * r); p.LineTo(c + new Vector2(0.18f, -0.42f) * r); p.Stroke(); Poly(p, c, r, -0.98f, -0.1f, 0.5f, -0.1f, 0.5f, 0.2f, -0.35f, 0.2f, -0.46f, 0.7f, -0.76f, 0.7f, -0.66f, 0.2f, -0.98f, 0.36f); Line(p, c, r, 0.13f, 0.5f, 0.05f, 0.95f, 0.05f); break;
                case "gun3": Poly(p, c, r, -1f, -0.08f, -0.1f, -0.12f, -0.1f, 0.12f, -0.4f, 0.14f, -0.5f, 0.6f, -0.72f, 0.6f, -0.64f, 0.16f, -1f, 0.34f); Line(p, c, r, 0.12f, -0.1f, 0f, 0.9f, 0f); Line(p, c, r, 0.16f, -0.5f, -0.36f, -0.05f, -0.36f); Circle(p, c + new Vector2(0.02f, 0.28f) * r, r * 0.22f); Circle(p, c + new Vector2(0.92f, 0f) * r, r * 0.13f); break;
                case "gun4": Poly(p, c, r, -0.85f, -0.3f, 0.05f, -0.3f, 0.75f, -0.72f, 0.75f, 0.72f, 0.05f, 0.3f, -0.3f, 0.3f, -0.4f, 0.78f, -0.68f, 0.78f, -0.6f, 0.3f, -0.85f, 0.3f); Line(p, c, r, 0.12f, 0.88f, -0.6f, 0.88f, 0.6f); break;
                case "clock": p.lineWidth = r * 0.2f; p.BeginPath(); p.Arc(c, r * 0.8f, 0f, 360f); p.Stroke(); Line(p, c, r, 0.18f, 0f, -0.42f, 0f, 0.05f, 0.32f, 0.22f); break;
                case "people": foreach (float x in new[] { -0.45f, 0.45f }) { Circle(p, c + new Vector2(x, -0.36f) * r, r * 0.27f); p.BeginPath(); p.Arc(c + new Vector2(x, 0.62f) * r, r * 0.42f, 180f, 360f); p.ClosePath(); p.Fill(); } break;
                case "balloon0": Balloon(p, c, r * 0.5f, col, 0); break;
                case "balloon1": Balloon(p, c, r * 0.66f, col, 1); break;
                case "balloon2": Balloon(p, c, r * 0.84f, col, 2); break;
                case "balloon3": Balloon(p, c, r * 1.02f, col, 3); break;
                case "sprayer":
                    Poly(p, c, r, -0.9f, -0.3f, 0.2f, -0.3f, 0.2f, 0.12f, -0.35f, 0.12f, -0.5f, 0.75f, -0.85f, 0.75f, -0.72f, 0.12f, -0.9f, 0.12f);
                    Poly(p, c, r, 0.26f, -0.22f, 0.5f, -0.36f, 0.5f, 0.16f, 0.26f, 0.04f); Circle(p, c + new Vector2(-0.35f, -0.52f) * r, r * 0.24f);
                    foreach (float y in new[] { -0.36f, -0.1f, 0.16f }) Line(p, c, r, 0.12f, 0.68f, y, 0.92f, y * 1.7f + 0.08f);
                    break;
                case "bomber": Balloon(p, c, r * 0.95f, col, 1); break;
                case "defender": case "shield":
                    p.BeginPath(); p.MoveTo(c + new Vector2(0f, -0.95f) * r); p.BezierCurveTo(c + new Vector2(0.3f, -0.72f) * r, c + new Vector2(0.6f, -0.64f) * r, c + new Vector2(0.82f, -0.64f) * r);
                    p.BezierCurveTo(c + new Vector2(0.86f, 0.2f) * r, c + new Vector2(0.55f, 0.72f) * r, c + new Vector2(0f, 0.97f) * r); p.BezierCurveTo(c + new Vector2(-0.55f, 0.72f) * r, c + new Vector2(-0.86f, 0.2f) * r, c + new Vector2(-0.82f, -0.64f) * r);
                    p.BezierCurveTo(c + new Vector2(-0.6f, -0.64f) * r, c + new Vector2(-0.3f, -0.72f) * r, c + new Vector2(0f, -0.95f) * r); p.ClosePath(); p.Fill(); break;
                case "burst": for (int i = 0; i < 5; i++) { float a = (-36f + i * 18f) * Mathf.Deg2Rad; Line(p, c + new Vector2(-0.8f, 0f) * r, r, 0.17f, Mathf.Cos(a) * 0.45f, Mathf.Sin(a) * 0.45f, Mathf.Cos(a) * 1.6f, Mathf.Sin(a) * 1.6f); } break;
                case "surge": Poly(p, c, r, 0.15f, -1f, -0.6f, 0.15f, -0.08f, 0.15f, -0.2f, 1f, 0.62f, -0.25f, 0.08f, -0.25f); break;
                case "party": Balloon(p, c + new Vector2(-0.52f, 0.2f) * r, r * 0.44f, col, 1); Balloon(p, c + new Vector2(0.52f, 0.2f) * r, r * 0.44f, col, 1); Balloon(p, c + new Vector2(0f, -0.42f) * r, r * 0.5f, col, 1); break;
                case "barricade": foreach (float y in new[] { -0.5f, 0f, 0.5f }) Line(p, c, r, 0.4f, -0.72f, y, 0.72f, y); break;
                case "blast": foreach (float k in new[] { 0.4f, 0.75f, 1.1f }) { p.lineWidth = r * 0.17f; p.lineCap = LineCap.Round; p.BeginPath(); p.Arc(c + new Vector2(-0.55f, 0f) * r, r * k * 1.15f, -48f, 48f); p.Stroke(); } break;
                case "charge": Line(p, c, r, 0.17f, -0.8f, 0.7f, -0.35f, -0.2f, 0.2f, -0.45f, 0.7f, 0f); Circle(p, c + new Vector2(0.72f, 0.12f) * r, r * 0.26f); break;
                case "area": Circle(p, c, r * 0.5f); Circle(p, c + new Vector2(0.62f, -0.42f) * r, r * 0.22f); Circle(p, c + new Vector2(-0.68f, 0.3f) * r, r * 0.18f); Circle(p, c + new Vector2(0.35f, 0.72f) * r, r * 0.15f); break;
                case "cannon": Poly(p, c, r, -0.85f, -0.3f, 0.45f, -0.3f, 0.85f, -0.52f, 0.85f, 0.52f, 0.45f, 0.3f, -0.85f, 0.3f); break;
                case "face":
                    Drop(p, c, r); p.fillColor = Palette.Ink.Alpha(col.a); Circle(p, c + new Vector2(-0.24f, 0.22f) * r, r * 0.1f); Circle(p, c + new Vector2(0.24f, 0.22f) * r, r * 0.1f); Circle(p, c + new Vector2(0f, 0.55f) * r, r * 0.13f); break;
            }
        }
    }

    /// <summary>Drop-shaped gauge that fills from the bottom: soak on the left, water tank on the right.</summary>
    public sealed class LiquidGauge : VisualElement
    {
        float _v, _shown, _pulse; readonly bool _tank; Color _c; string _icon;
        public LiquidGauge(bool tank, float w, float h, Color c, string icon) { _tank = tank; _c = c; _icon = icon; style.width = w; style.height = h; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public void Set(float v, Color c, float dt, bool pulse)
        {
            _v = v; _c = c; _shown = Mathf.Lerp(_shown, _v, 1f - Mathf.Exp(-12f * dt)); _pulse = pulse ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f) : 0f; MarkDirtyRepaint();
        }
        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; Rect r = contentRect; if (r.width < 4f) return;
            float rad = Mathf.Min(r.width, r.height) * (_tank ? 0.3f : 0.5f);
            Rounded(p, r, rad, Color.Lerp(Palette.Ink, Palette.Danger, _pulse * 0.6f).Alpha(0.78f));
            var inner = new Rect(r.x + 7f, r.y + 7f, r.width - 14f, r.height - 14f);
            float h = inner.height * Mathf.Clamp01(_shown);
            if (h > 1f)
            {
                // Wavy surface, clipped to the rounded container by keeping the corners inside.
                float ir = rad - 5f, top = inner.yMax - h, t = Time.unscaledTime * 3f;
                p.fillColor = _c; p.BeginPath();
                const int n = 18;
                for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(inner.xMin, inner.xMax, i / (float)n), y = top + Mathf.Sin(i * 0.8f + t) * 2.5f * (_shown < 0.98f ? 1f : 0f); float lim = Edge(inner, ir, x); y = Mathf.Clamp(y, inner.yMin + lim, inner.yMax - lim); if (i == 0) p.MoveTo(new Vector2(x, y)); else p.LineTo(new Vector2(x, y)); }
                for (int i = n; i >= 0; i--) { float x = Mathf.Lerp(inner.xMin, inner.xMax, i / (float)n); p.LineTo(new Vector2(x, inner.yMax - Edge(inner, ir, x))); }
                p.ClosePath(); p.Fill();
            }
            VectorIcon.Shape(p, _icon, r.center, Mathf.Min(r.width, r.height) * 0.27f, Color.white);
        }
        static float Edge(Rect r, float rad, float x) { float d = Mathf.Min(x - r.xMin, r.xMax - x); if (d >= rad) return 0f; float k = rad - d; return rad - Mathf.Sqrt(Mathf.Max(0f, rad * rad - k * k)); }
        static void Rounded(Painter2D p, Rect r, float rad, Color c)
        {
            p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(r.xMin + rad, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), rad); p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), rad);
            p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), rad); p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), rad); p.ClosePath(); p.Fill();
        }
    }

    /// <summary>
    /// Crosshair with everything that must be read without looking away: ammo arc, reload and charge ring, incoming direction and
    /// a hit marker with its own form per tier. Stream = dots, splash = rounded brackets, direct = cross, power = gold burst.
    /// </summary>
    public sealed class Crosshair : VisualElement
    {
        public float Charge, Reload, Ammo = -1f, GunReload = -1f, Heat, Spread; public bool OnEnemy, InRange = true; public Color Team = Color.white;
        public readonly float[] From = new float[4]; public readonly float[] FromLife = new float[4]; public Color[] FromColor = new Color[4];
        HitTier _tier; float _life, _soaked, _target, _targetShown, _targetLife, _bump, _tick;
        /// <summary>Where the shot would stop when something stands between the nozzle and the crosshair, in panel space.</summary>
        public Vector2 Blocked; public bool IsBlocked;
        public Crosshair() { style.position = Position.Absolute; style.left = 0; style.right = 0; style.top = 0; style.bottom = 0; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

        /// <param name="wet">How soaked the target is now, 0..1. Shown next to the crosshair in the same frame.</param>
        public void Mark(HitTier t, float heat, bool soaked, float wet)
        {
            _target = wet; if (_targetLife <= 0f) _targetShown = Mathf.Max(0f, wet - 0.1f); _targetLife = 2.4f; _bump = Mathf.Max(_bump, t == HitTier.Light ? 0.35f : 1f); _tick = 1f;
            // A weaker hit never hides a stronger marker that is still on screen.
            if (soaked) _soaked = 1f;
            if (t < _tier && _life > 0.35f) return;
            _tier = t; _life = 1f; Heat = heat;
        }

        public void Step(float dt) { _targetLife = Mathf.Max(0f, _targetLife - dt); _targetShown = Mathf.Lerp(_targetShown, _target, 1f - Mathf.Exp(-16f * dt)); _bump = Mathf.Max(0f, _bump - dt * 5f); _tick = Mathf.Max(0f, _tick - dt * 9f); _life = Mathf.Max(0f, _life - dt * (_tier == HitTier.Power ? 1.9f : _tier == HitTier.Light ? 5f : 3.2f)); _soaked = Mathf.Max(0f, _soaked - dt * 1.6f); if (_life <= 0f) Heat = Mathf.MoveTowards(Heat, 0f, dt * 2f); }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; Vector2 c = contentRect.center;
            Color main = OnEnemy ? Palette.Danger : InRange ? Color.white : Color.white.Alpha(0.45f);
            for (int pass = 0; pass < 2; pass++)
            {
                p.strokeColor = pass == 0 ? Palette.Ink.Alpha(0.55f) : main; p.lineWidth = pass == 0 ? 7f : 3.5f; p.lineCap = LineCap.Round;
                float gap = 13f + Reload * 9f + Spread;
                for (int i = 0; i < 4; i++) { Vector2 d = new Vector2(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0); p.BeginPath(); p.MoveTo(c + d * gap); p.LineTo(c + d * (gap + 9f)); p.Stroke(); }
                p.fillColor = pass == 0 ? Palette.Ink.Alpha(0.55f) : main; VectorIcon.Circle(p, c, pass == 0 ? 4.5f : 2.7f);
            }
            if (Ammo >= 0f)
            {
                // Water left in the gun: a short arc on the right that runs down.
                bool low = Ammo < 0.25f; Arc(p, c, 62f, -34f, 34f, 9f, Palette.Ink.Alpha(0.5f));
                if (GunReload >= 0f) Arc(p, c, 62f, 34f - 68f * GunReload, 34f, 5.5f, Palette.Sunny);
                else if (Ammo > 0.01f) Arc(p, c, 62f, 34f - 68f * Ammo, 34f, 5.5f, low ? Palette.Danger : Color.Lerp(Team, Color.white, 0.35f));
            }
            if (Charge > 0f)
            {
                Arc(p, c, 46f, 0f, 360f, 11f, Palette.Ink.Alpha(0.5f));
                Arc(p, c, 46f, -90f, -90f + 359.9f * Charge, 7f, Charge >= 1f ? (Mathf.Sin(Time.unscaledTime * 24f) > 0f ? Color.white : Palette.Sunny) : Color.Lerp(Team, Palette.Sunny, Charge));
            }
            if (IsBlocked)
            {
                // A crossed-out drop where the water would really end up.
                for (int pass = 0; pass < 2; pass++) { p.strokeColor = pass == 0 ? Palette.Ink.Alpha(0.6f) : Palette.Danger; p.lineWidth = pass == 0 ? 7f : 3.5f; p.BeginPath(); p.Arc(Blocked, 11f, 0f, 360f); p.Stroke(); p.BeginPath(); p.MoveTo(Blocked + new Vector2(-7.5f, 7.5f)); p.LineTo(Blocked + new Vector2(7.5f, -7.5f)); p.Stroke(); }
            }
            if (_targetLife > 0f)
            {
                // Wetness of whoever was hit last, mirrored to the ammo arc.
                float a = Mathf.Clamp01(_targetLife * 2f), r = 62f + _bump * 5f; Color wet = Color.Lerp(Color.Lerp(Palette.Water, Palette.Sunny, Mathf.Clamp01(_targetShown * 2f)), Palette.Danger, Mathf.Clamp01(_targetShown * 2f - 1f));
                Arc(p, c, r, 146f, 214f, 10f + _bump * 3f, Palette.Ink.Alpha(0.5f * a)); if (_targetShown > 0.01f) Arc(p, c, r, 146f, 146f + 68f * Mathf.Clamp01(_targetShown), 6.5f + _bump * 3f, Color.Lerp(wet, Color.white, _bump * 0.6f).Alpha(a));
            }
            if (_life > 0f) Marker(p, c);
            if (_soaked > 0f) { float k = 1f - _soaked; p.lineWidth = 6f * _soaked + 1f; p.strokeColor = Palette.Sunny.Alpha(_soaked); p.BeginPath(); p.Arc(c, 34f + 60f * (1f - (1f - k) * (1f - k)), 0f, 360f); p.Stroke(); }
            for (int i = 0; i < 4; i++) if (FromLife[i] > 0f) Arc(p, c, 170f, From[i] - 90f - 16f, From[i] - 90f + 16f, 14f, FromColor[i].Alpha(Mathf.Clamp01(FromLife[i])));
        }

        void Marker(Painter2D p, Vector2 c)
        {
            float a = Mathf.Clamp01(_life * 2f), open = 1f - _life;
            switch (_tier)
            {
                case HitTier.Light:
                    // Dots that close into a ring while the stream stays on target.
                    for (int pass = 0; pass < 2; pass++) { p.fillColor = pass == 0 ? Palette.Ink.Alpha(0.5f * a) : Color.white.Alpha(a); for (int i = 0; i < 4; i++) { float t = (45f + i * 90f) * Mathf.Deg2Rad; VectorIcon.Circle(p, c + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * (23f + open * 4f + _tick * 4f), (pass == 0 ? 2f : 0f) + 4f + 1.8f * Heat + _tick * 2f); } }
                    if (Heat > 0.15f) Arc(p, c, 34f, -90f, -90f + 359.9f * Heat, 4.5f, Palette.Water.Alpha(0.9f * a)); break;
                case HitTier.Indirect:
                    for (int pass = 0; pass < 2; pass++) for (int i = 0; i < 4; i++) Arc(p, c, 27f + open * 10f, 45f + i * 90f - 20f, 45f + i * 90f + 20f, pass == 0 ? 9f : 5.5f, pass == 0 ? Palette.Ink.Alpha(0.45f * a) : Palette.Water.Alpha(a)); break;
                case HitTier.Direct: Cross(p, c, 17f + open * 12f, 17f, 10f, Palette.Ink.Alpha(0.5f * a)); Cross(p, c, 17f + open * 12f, 17f, 6.5f, Color.white.Alpha(a)); break;
                default:
                    Cross(p, c, 22f + open * 16f, 20f, 9.5f, Palette.Ink.Alpha(0.5f * a)); Cross(p, c, 22f + open * 16f, 20f, 7f, Palette.Sunny.Alpha(a));
                    for (int i = 0; i < 4; i++) { float t = i * 90f * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(t), Mathf.Sin(t)); p.strokeColor = Color.white.Alpha(a); p.lineWidth = 4.5f; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(c + d * (38f + open * 22f)); p.LineTo(c + d * (47f + open * 26f)); p.Stroke(); } break;
            }
        }

        static void Cross(Painter2D p, Vector2 c, float from, float length, float width, Color col)
        {
            p.strokeColor = col; p.lineWidth = width; p.lineCap = LineCap.Round;
            for (int i = 0; i < 4; i++) { var d = new Vector2(i < 2 ? 1 : -1, i % 2 == 0 ? 1 : -1) * 0.707f; p.BeginPath(); p.MoveTo(c + d * from); p.LineTo(c + d * (from + length)); p.Stroke(); }
        }
        static void Arc(Painter2D p, Vector2 c, float r, float a, float b, float w, Color col) { p.lineCap = LineCap.Round; p.lineWidth = w; p.strokeColor = col; p.BeginPath(); p.Arc(c, r, a, b); p.Stroke(); }
    }

    /// <summary>Water on the lens after a hit on the player: a few drops near the edge that slide down and fade.</summary>
    public sealed class LensDrops : VisualElement
    {
        struct D { public Vector2 p; public float r, life, speed; }
        readonly D[] _d = new D[22]; int _next; bool _any;
        public LensDrops() { style.position = Position.Absolute; style.left = 0; style.right = 0; style.top = 0; style.bottom = 0; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        public void Add(int n, float size)
        {
            for (int i = 0; i < n; i++)
            {
                // Outer third only, so the crosshair stays clean.
                float a = Random.value * Mathf.PI * 2f, k = Random.Range(0.33f, 0.5f);
                _d[_next] = new D { p = new Vector2(0.5f + Mathf.Cos(a) * k, 0.5f + Mathf.Sin(a) * k), r = size * Random.Range(0.5f, 1.2f), life = Random.Range(0.8f, 1.4f), speed = Random.Range(0.02f, 0.09f) }; _next = (_next + 1) % _d.Length;
            }
            _any = true;
        }
        public void Step(float dt)
        {
            if (!_any) return; _any = false;
            for (int i = 0; i < _d.Length; i++) if (_d[i].life > 0f) { _d[i].life -= dt; _d[i].p.y += _d[i].speed * dt * (1.6f - Mathf.Min(1.4f, _d[i].life)); _any = true; }
            MarkDirtyRepaint();
        }
        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; Rect r = contentRect;
            for (int i = 0; i < _d.Length; i++)
            {
                if (_d[i].life <= 0f) continue; float a = Mathf.Clamp01(_d[i].life * 1.6f); Vector2 c = new Vector2(_d[i].p.x * r.width, _d[i].p.y * r.height);
                p.fillColor = new Color(0.78f, 0.94f, 1f, 0.3f * a); VectorIcon.Circle(p, c, _d[i].r); p.fillColor = new Color(1f, 1f, 1f, 0.6f * a); VectorIcon.Circle(p, c + new Vector2(-0.32f, -0.34f) * _d[i].r, _d[i].r * 0.2f);
                p.strokeColor = new Color(0.2f, 0.5f, 0.7f, 0.22f * a); p.lineWidth = 2f; p.BeginPath(); p.Arc(c, _d[i].r, 20f, 160f); p.Stroke();
            }
        }
    }
}
