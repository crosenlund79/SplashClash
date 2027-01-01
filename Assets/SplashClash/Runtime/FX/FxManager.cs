using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>All effects come from a few shared, capped particle systems plus a small pool of water domes. Nothing is instantiated per hit.</summary>
    public sealed partial class FxManager : MonoBehaviour
    {
        static FxManager s_i;
        /// <summary>0.4 on the performance preset, 1 otherwise.</summary>
        public static float Density = 1f;

        ParticleSystem _drops, _rings, _puffs, _stars, _shreds, _flash, _crowns;
        sealed class Dome { public GameObject go; public Material mat; public float age, life, radius; public Vector3 pos; }
        readonly List<Dome> _domes = new List<Dome>();
        struct Later { public float at; public Vector3 pos; public Color c; public float r; public int kind; }
        readonly List<Later> _later = new List<Later>();
        struct Orbit { public Participant p; public float until, next; }
        readonly List<Orbit> _orbits = new List<Orbit>();

        void Awake()
        {
            s_i = this;
            _drops = Make("Drops", 2, 1800, 1.6f, ParticleSystemRenderMode.Stretch);
            _rings = Make("Rings", 1, 120, 0f, ParticleSystemRenderMode.HorizontalBillboard);
            _puffs = Make("Puffs", 4, 400, -0.03f, ParticleSystemRenderMode.Billboard);
            _stars = Make("Stars", 3, 200, 0.1f, ParticleSystemRenderMode.Billboard);
            _shreds = Make("Shreds", 5, 250, 1.1f, ParticleSystemRenderMode.Billboard);
            _flash = Make("Flash", 0, 60, 0f, ParticleSystemRenderMode.Billboard);
            // Splash crowns animate in the shader, which needs the age and a random number of every particle.
            _crowns = Make("Crowns", 6, 160, 0f, ParticleSystemRenderMode.Billboard);
            { var c = _crowns.colorOverLifetime; c.enabled = false; var r = _crowns.GetComponent<ParticleSystemRenderer>(); r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX }); r.sortingFudge = -2f; }
            Grow(_rings, 0.25f, 1f); Grow(_puffs, 0.5f, 1.3f); Grow(_flash, 1f, 0.2f); Grow(_drops, 1f, 0.35f); Grow(_stars, 1f, 0.1f);
        }

        void OnDestroy() { if (s_i == this) s_i = null; }

        ParticleSystem Make(string name, int shape, int max, float gravity, ParticleSystemRenderMode mode)
        {
            var go = new GameObject("FX " + name); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity; m.playOnAwake = false; m.loop = true; m.startSpeed = 0f;
            var e = ps.emission; e.enabled = false;
            var s = ps.shape; s.enabled = false;
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MaterialLibrary.Particle(shape); r.renderMode = mode; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (mode == ParticleSystemRenderMode.Stretch) { r.velocityScale = 0.06f; r.lengthScale = 1f; }
            r.maxParticleSize = 3f;
            ps.Play();
            return ps;
        }

        static void Grow(ParticleSystem ps, float from, float to) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, from, 0f, 2f), new Keyframe(1f, to, 0f, 0f))); }

        static bool Off { get { return s_i == null || World.Headless; } }

        static void E(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c, float spin = 0f)
        {
            var p = new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c, rotation = ps == s_i._drops ? 0f : Random.value * 360f };
            if (spin != 0f) p.angularVelocity = spin;
            ps.Emit(p, 1);
        }

        static int N(float n) { return Mathf.Max(1, Mathf.RoundToInt(n * Density)); }
        /// <summary>Water with a hint of the side's colour, from clear to foamy.</summary>
        static Color Mix(Color c) { return Color.Lerp(Color.Lerp(c, Palette.Water, 0.35f), Color.white, Random.value * 0.6f); }
        static Color Clear(Color c, float a = 0.92f) { return Color.Lerp(Color.Lerp(c, Palette.Water, 0.5f), Color.white, 0.35f).Alpha(a); }
        /// <summary>A burst that tears open: diameter in metres.</summary>
        void Crown(Vector3 p, float size, float life, Color c) { E(_crowns, p, Vector3.zero, size, life, Clear(c)); }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _domes.Count - 1; i >= 0; i--)
            {
                var d = _domes[i];
                if (d.age >= d.life) continue;
                d.age += dt;
                float t = Mathf.Clamp01(d.age / d.life), e = 1f - Mathf.Pow(1f - t, 3f);
                d.go.transform.position = d.pos;
                d.go.transform.localScale = new Vector3(d.radius * e, d.radius * Mathf.Lerp(0.95f, 0.45f, t) * Mathf.Min(1f, e * 1.3f), d.radius * e);
                d.mat.SetFloat("_Break", Mathf.Clamp01(t * 1.15f));
                if (d.age >= d.life) d.go.SetActive(false);
            }
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                var l = _later[i];
                if (Time.time < l.at) continue;
                if (l.kind == 0) E(_rings, l.pos, Vector3.zero, l.r * 2f, 0.5f, l.c.Alpha(0.8f));
                else for (int k = 0; k < N(26); k++) { Vector2 o = Random.insideUnitCircle * l.r; E(_drops, l.pos + new Vector3(o.x, Random.Range(2.5f, 4.2f), o.y), new Vector3(o.x * 0.4f, -2f, o.y * 0.4f), Random.Range(0.08f, 0.17f), 0.75f, Mix(l.c)); }
                _later.RemoveAt(i);
            }
            for (int i = _orbits.Count - 1; i >= 0; i--)
            {
                var o = _orbits[i];
                if (o.p == null || Time.time > o.until || !o.p.InPlay) { _orbits.RemoveAt(i); continue; }
                if (Time.time < o.next) continue;
                o.next = Time.time + 0.09f; _orbits[i] = o;
                float a = Time.time * 7f;
                for (int k = 0; k < 2; k++) E(_stars, o.p.Head + new Vector3(Mathf.Cos(a + k * Mathf.PI) * 0.42f, 0.32f, Mathf.Sin(a + k * Mathf.PI) * 0.42f), Vector3.up * 0.2f, 0.2f, 0.45f, Palette.Sunny, 200f);
            }
        }

        void AddDome(Vector3 pos, float radius, float life, Color c)
        {
            Dome d = null;
            foreach (var x in _domes) if (x.age >= x.life) { d = x; break; }
            if (d == null)
            {
                if (_domes.Count >= 10) return;
                d = new Dome { mat = MaterialLibrary.NewBubble() };
                d.go = new MeshKit().Ball(Vector3.zero, Vector3.one * 2f, Color.white, 0f, Pattern.Plain, null, 28).Spawn("Dome", transform, d.mat, false);
                _domes.Add(d);
            }
            d.age = 0f; d.life = life; d.radius = radius; d.pos = pos;
            d.mat.SetColor("_Color", c.Alpha(0.75f)); d.mat.SetFloat("_Fill", 0.25f); d.mat.SetFloat("_Break", 0f);
            d.go.transform.localScale = Vector3.zero; d.go.SetActive(true);
        }

        void Crown(Vector3 p, Color c, int n, float ringSpeed, float up, float size, float life)
        {
            n = N(n * 1.7f); size *= 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = (i + Random.value * 0.6f) / n * Mathf.PI * 2f, k = Random.Range(0.75f, 1.15f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                E(_drops, p + d * 0.2f, d * ringSpeed * k + Vector3.up * up * k, size * Random.Range(0.6f, 1.3f), life * Random.Range(0.8f, 1.2f), Mix(c));
            }
        }

        void Shreds(Vector3 p, Color c, int n, float speed, float size)
        {
            for (int i = 0; i < N(n); i++) E(_shreds, p, (Random.onUnitSphere + Vector3.up * 0.7f) * speed * Random.Range(0.5f, 1f), size * Random.Range(0.7f, 1.3f), Random.Range(0.7f, 1.2f), Color.Lerp(c, Color.black, Random.value * 0.25f), Random.Range(-600f, 600f));
        }

        /// <summary>Each size is its own composition: a snap, a splash, a crown, and a full water dome with rain.</summary>
        public static void Burst(BalloonSize size, Vector3 p, Vector3 normal, Color c)
        {
            if (Off) return;
            // Rings lie on the ground, also when the balloon bursts on somebody's chest.
            RaycastHit floor; Vector3 flat = (Physics.Raycast(p + Vector3.up * 0.1f, Vector3.down, out floor, 4f, Layers.ArenaMask, QueryTriggerInteraction.Ignore) ? floor.point : p) + Vector3.up * 0.06f;
            switch (size)
            {
                case BalloonSize.Small:
                    E(s_i._flash, p, Vector3.zero, 0.5f, 0.07f, Color.white); s_i.Crown(p, 1.5f, 0.3f, c);
                    for (int i = 0; i < N(11); i++) E(s_i._drops, p, (normal * 0.9f + Random.insideUnitSphere * 0.8f) * Random.Range(4f, 7f), Random.Range(0.05f, 0.1f), 0.35f, Mix(c));
                    s_i.Shreds(p, c, 3, 4f, 0.1f);
                    E(s_i._rings, flat, Vector3.zero, 2f, 0.22f, c.Alpha(0.8f));
                    break;
                case BalloonSize.Medium:
                    E(s_i._flash, p, Vector3.zero, 0.8f, 0.08f, Color.white); s_i.Crown(p + Vector3.up * 0.15f, 2.9f, 0.42f, c);
                    s_i.Crown(p, c, 20, 3.8f, 4.2f, 0.14f, 0.6f);
                    for (int i = 0; i < N(4); i++) E(s_i._puffs, p, Random.insideUnitSphere * 1.6f, 1.2f, 0.45f, Color.Lerp(c, Color.white, 0.6f).Alpha(0.5f));
                    s_i.Shreds(p, c, 6, 5f, 0.14f);
                    E(s_i._rings, flat, Vector3.zero, 4f, 0.32f, c.Alpha(0.85f));
                    break;
                case BalloonSize.Large:
                    s_i.AddDome(p, 2.1f, 0.34f, Clear(c)); s_i.Crown(p + Vector3.up * 0.4f, 5f, 0.55f, c); s_i.Crown(p + Vector3.up * 0.9f, 3.2f, 0.7f, Color.white);
                    s_i.Crown(p, c, 30, 5.2f, 6.4f, 0.2f, 0.85f);
                    s_i.Crown(p, Color.Lerp(c, Color.white, 0.4f), 12, 1.6f, 8.5f, 0.17f, 0.95f);
                    for (int i = 0; i < N(8); i++) E(s_i._puffs, p + Random.insideUnitSphere * 0.5f, Random.insideUnitSphere * 2.4f, 2f, 0.55f, Color.Lerp(c, Color.white, 0.6f).Alpha(0.5f));
                    s_i.Shreds(p, c, 11, 6.5f, 0.2f);
                    E(s_i._rings, flat, Vector3.zero, 6.2f, 0.4f, c.Alpha(0.9f));
                    s_i._later.Add(new Later { at = Time.time + 0.08f, pos = flat, c = Color.white, r = 2.4f });
                    break;
                default:
                    s_i.AddDome(p, 4.3f, 0.5f, Clear(c)); s_i.Crown(p + Vector3.up * 0.9f, 9.5f, 0.75f, c); s_i.Crown(p + Vector3.up * 2f, 6.5f, 0.95f, Color.white); s_i.Crown(p + Vector3.up * 0.4f, 5.5f, 0.45f, c);
                    s_i.AddDome(p, 2.4f, 0.3f, Color.white);
                    s_i.Crown(p, c, 46, 7.4f, 8f, 0.3f, 1.05f);
                    s_i.Crown(p, Color.Lerp(c, Color.white, 0.45f), 22, 2.4f, 11f, 0.24f, 1.25f);
                    for (int i = 0; i < N(14); i++) E(s_i._puffs, p + Random.insideUnitSphere, Random.insideUnitSphere * 3.6f, 3.2f, 0.75f, Color.Lerp(c, Color.white, 0.65f).Alpha(0.5f));
                    s_i.Shreds(p, c, 22, 8.5f, 0.3f);
                    E(s_i._rings, flat, Vector3.zero, 9.6f, 0.5f, c.Alpha(0.95f));
                    s_i._later.Add(new Later { at = Time.time + 0.09f, pos = flat, c = Color.white, r = 3.8f });
                    s_i._later.Add(new Later { at = Time.time + 0.2f, pos = flat, c = c, r = 5.2f });
                    // What went up comes down.
                    s_i._later.Add(new Later { at = Time.time + 0.55f, pos = flat, c = c, r = 3.6f, kind = 1 });
                    break;
            }
        }

        public static void Splat(Vector3 p, Vector3 n, Color c, int count, float scale, bool crown = true)
        {
            if (Off) return;
            if (crown) s_i.Crown(p + n * 0.06f * scale, Random.Range(0.42f, 0.6f) * scale * scale, 0.24f * scale, c);
            for (int i = 0; i < N(count); i++) E(s_i._drops, p + n * 0.05f, (n + Random.insideUnitSphere * 0.9f) * Random.Range(1.5f, 3.6f) * scale, Random.Range(0.05f, 0.11f) * scale, 0.35f, Mix(c));
        }

        public static void Trail(Vector3 p, Vector3 v, Color c, float r, float charge)
        {
            if (Off) return;
            E(s_i._drops, p + Random.insideUnitSphere * r * 0.6f, v * 0.12f, 0.04f + r * 0.22f, 0.35f, c);
            if (charge > 0.85f) E(s_i._stars, p, v * 0.05f, 0.16f + r * 0.4f, 0.35f, Color.white, 300f);
        }

        public static void Mist(Vector3 p, Vector3 dir, Color c, int n = 1)
        {
            if (Off) return;
            for (int i = 0; i < n; i++) E(s_i._puffs, p, (dir + Random.insideUnitSphere * 0.35f) * Random.Range(1.5f, 4f), 0.4f, 0.25f, Color.Lerp(c, Color.white, 0.5f).Alpha(0.45f));
        }

        public static void Shockwave(Vector3 p, Vector3 dir, float range, Color c)
        {
            if (Off) return;
            for (int i = 0; i < N(36); i++)
            {
                Vector3 d = Quaternion.Euler(Random.Range(-8f, 14f), Random.Range(-60f, 60f), 0f) * Vector3.forward;
                d = Quaternion.LookRotation(dir) * d;
                if (i % 6 == 0) s_i.Crown(p + d * range * 0.35f, 1.7f, 0.34f, c);
                E(s_i._drops, p + d * 0.5f, d * range * Random.Range(2f, 3.4f), Random.Range(0.1f, 0.22f), 0.32f, Mix(c));
                if (i % 3 == 0) E(s_i._puffs, p + d * 0.7f, d * range * 1.8f, 1.3f, 0.35f, Color.Lerp(c, Color.white, 0.6f).Alpha(0.5f));
            }
            E(s_i._rings, p + Vector3.down * 0.5f, dir * 3f, range * 2f, 0.3f, Color.white.Alpha(0.8f));
        }

        public static void Ring(Vector3 p, float r, Color c) { if (!Off) { E(s_i._rings, p, Vector3.zero, r * 2f, 0.45f, c); for (int i = 0; i < N(10); i++) { Vector2 o = Random.insideUnitCircle.normalized * r * 0.4f; E(s_i._stars, p + new Vector3(o.x, 0.1f, o.y), new Vector3(o.x * 2f, 3f, o.y * 2f), 0.2f, 0.6f, Mix(c), 200f); } } }
        public static void Puff(Vector3 p, int n, Color c) { if (!Off) for (int i = 0; i < n; i++) { Vector2 o = Random.insideUnitCircle.normalized; E(s_i._puffs, p + Vector3.up * 0.08f, new Vector3(o.x * 1.6f, 0.4f, o.y * 1.6f), 0.45f, 0.3f, c.Alpha(0.5f)); } }
        public static void Drip(Vector3 p, Color c) { if (!Off) E(s_i._drops, p + Random.insideUnitSphere * 0.28f, Vector3.down * 0.5f, 0.06f, 0.5f, c); }
        public static void Refill(Vector3 p, Color c) { if (!Off) for (int i = 0; i < 2; i++) { Vector2 o = Random.insideUnitCircle * 0.6f; E(s_i._puffs, p + new Vector3(o.x, -0.7f, o.y), Vector3.up * 2.2f, 0.3f, 0.5f, c.Alpha(0.9f)); E(s_i._drops, p + new Vector3(o.x, -0.8f, o.y), Vector3.up * 4.4f, 0.1f, 0.4f, c); } }
        public static void BubblePop(Vector3 p, Color c) { if (Off) return; s_i.AddDome(p, 1.1f, 0.25f, c); for (int i = 0; i < N(14); i++) E(s_i._stars, p, Random.onUnitSphere * 3.4f, 0.22f, 0.5f, Mix(c), 300f); }
        public static void Headshot(Vector3 p) { if (Off) return; E(s_i._flash, p, Vector3.zero, 1.5f, 0.12f, Palette.Sunny); for (int i = 0; i < N(12); i++) E(s_i._stars, p, Random.onUnitSphere * Random.Range(3f, 6f), 0.3f, 0.55f, i % 2 == 0 ? Palette.Sunny : Color.white, 400f); }
        public static void Dizzy(Participant p, float seconds) { if (!Off) s_i._orbits.Add(new Orbit { p = p, until = Time.time + seconds }); }

        public static void Confetti(Vector3 p, Color c) { if (Off) return; for (int i = 0; i < N(40); i++) E(s_i._shreds, p + Random.insideUnitSphere, Vector3.up * Random.Range(5f, 10f) + Random.insideUnitSphere * 4f, 0.2f, 2f, i % 3 == 0 ? Palette.Sunny : i % 3 == 1 ? Color.white : c, Random.Range(-500f, 500f)); }
        public static int LiveParticles { get { return s_i == null ? 0 : s_i._drops.particleCount + s_i._puffs.particleCount + s_i._stars.particleCount + s_i._shreds.particleCount + s_i._rings.particleCount; } }
    }
}
