using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>How water looks in flight. Every gun has its own.</summary>
    public enum WaterStyle { Stream, Dart, Pellet, Lance, Slug, Sheet, Drops }

    /// <summary>
    /// All sprays and slugs as a flat array of ballistic bolts. What is drawn is built from the same points that are tested for hits:
    /// a stream is a ribbon through its bolts, starts at the live nozzle and ends where its foremost water really landed.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class WaterBoltSystem : MonoBehaviour
    {
        /// <summary>One point of a visible strand. It outlives its bolt for a moment so the stream reaches the surface it hit.</summary>
        sealed class Node { public Vector3 pos, vel; public float age, size, along, dead; public bool alive, cut; }
        sealed class Strand
        {
            public Participant owner; public int team; public bool sheet, surge; public float last, interval, speed, seed;
            public readonly List<Node> nodes = new List<Node>(64);
        }
        struct Bolt
        {
            public Participant owner;
            public WeaponStats w;
            public Vector3 pos, vel;
            public float age, size, paint, drip, seed;
            public int team;
            public WaterStyle style;
            public bool fresh;
            public Node node;
            public bool Solid { get { return style == WaterStyle.Lance || style == WaterStyle.Slug; } }
        }

        const int Max = 900, Batch = 450;
        /// <summary>Streams are as thick as they look: a body within this distance of the centre line is hit.</summary>
        const float Thickness = 0.055f;
        readonly Bolt[] _b = new Bolt[Max];
        int _count;
        Mesh _blob;
        readonly Matrix4x4[] _mtx = new Matrix4x4[Batch];
        readonly Vector4[] _col = new Vector4[Batch];
        MaterialPropertyBlock _mpb;
        static readonly int IdColor = Shader.PropertyToID("_Color");
        readonly Dictionary<Participant, Strand> _streams = new Dictionary<Participant, Strand>();
        readonly List<Strand> _strands = new List<Strand>(); readonly Stack<Strand> _freeStrands = new Stack<Strand>(); readonly Stack<Node> _freeNodes = new Stack<Node>();
        Strand _sheet; int _sheetFrame = -1; Participant _sheetOwner;
        public int LiveCount { get { return _count; } }

        void Awake()
        {
            _blob = new MeshKit().Ball(Vector3.zero, Vector3.one * 2f, Color.white, 1f, Pattern.Plain, null, 8).Build("Water blob");
            _mpb = new MaterialPropertyBlock();
            if (!World.Headless) MakeRibbon();
        }

        public void Fire(Participant owner, WeaponStats w, Vector3 from, Vector3 vel, float size, float paintScale, WaterStyle style = WaterStyle.Stream)
        {
            if (_count >= Max) return;
            owner.Stats.projectiles++;
            var b = new Bolt { owner = owner, w = w, pos = from, vel = vel, size = size * Random.Range(0.9f, 1.12f), paint = paintScale, team = owner.Team, style = style, drip = w.dripSpacing * Random.value, fresh = true, seed = Random.value * 50f };
            if (!World.Headless && (style == WaterStyle.Stream || style == WaterStyle.Sheet)) b.node = Attach(owner, w, b);
            _b[_count++] = b;
        }

        /// <summary>Water from the arena itself (sprinkler), credited to nobody or to whoever switched it on.</summary>
        public void Fire(Participant owner, int team, WeaponStats w, Vector3 from, Vector3 vel, float size)
        {
            if (_count >= Max) return;
            _b[_count++] = new Bolt { owner = owner, w = w, pos = from, vel = vel, size = size, paint = 1f, team = team, style = WaterStyle.Drops, seed = Random.value * 50f };
        }

        Node Attach(Participant owner, WeaponStats w, in Bolt b)
        {
            Strand s; float now = Time.time; bool sheet = b.style == WaterStyle.Sheet;
            if (sheet)
            {
                if (_sheetFrame != Time.frameCount || _sheetOwner != owner) { _sheet = NewStrand(owner, true); _sheetFrame = Time.frameCount; _sheetOwner = owner; }
                s = _sheet;
            }
            else if (!_streams.TryGetValue(owner, out s) || s.team != owner.Team) { s = NewStrand(owner, false); _streams[owner] = s; }
            var n = _freeNodes.Count > 0 ? _freeNodes.Pop() : new Node();
            n.pos = b.pos; n.vel = b.vel; n.age = 0f; n.size = b.size; n.alive = true; n.dead = 0f; n.along = now * w.speed;
            n.cut = !sheet && now - s.last > Mathf.Max(0.16f, w.interval * 2.2f);
            s.last = now; s.interval = w.interval; s.speed = w.speed; s.nodes.Add(n);
            return n;
        }

        Strand NewStrand(Participant owner, bool sheet)
        {
            var s = _freeStrands.Count > 0 ? _freeStrands.Pop() : new Strand();
            s.owner = owner; s.team = owner.Team; s.sheet = sheet; s.last = -9f; s.seed = Random.value * 40f; s.nodes.Clear(); _strands.Add(s); return s;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _count - 1; i >= 0; i--)
            {
                bool gone = Step(ref _b[i], dt);
                var n = _b[i].node;
                if (n != null) { n.pos = _b[i].pos; n.vel = _b[i].vel; n.age = _b[i].age; if (gone) n.alive = false; }
                if (gone) { _b[i] = _b[--_count]; _b[_count].node = null; }
            }
        }

        bool Step(ref Bolt b, float dt)
        {
            b.age += dt;
            if (b.age > b.w.lifetime || b.pos.y < -4f) return true;
            if (b.fresh) { b.fresh = false; if (PointBlank(ref b)) return true; }
            Vector3 from = b.pos;
            Ballistics.Step(ref b.pos, ref b.vel, b.w.gravityScale, dt);
            Vector3 d = b.pos - from; float len = d.magnitude;
            if (len < 1e-5f) return false;
            Vector3 dir = d / len, start = from; float left = len;
            for (int tries = 0; tries < 4 && left > 0f; tries++)
            {
                RaycastHit h;
                bool hit;
                if (b.Solid) hit = Physics.SphereCast(start, b.size * 0.8f, dir, out h, left, Layers.WaterMask, QueryTriggerInteraction.Ignore);
                else
                {
                    hit = Physics.Raycast(start, dir, out h, left, Layers.WaterMask, QueryTriggerInteraction.Ignore);
                    RaycastHit body;
                    if (b.style != WaterStyle.Drops && Physics.SphereCast(start, Thickness, dir, out body, hit ? h.distance : left, Layers.HitboxMask | Layers.RagdollMask, QueryTriggerInteraction.Ignore)) { h = body; hit = true; }
                }
                if (!hit) break;
                var tag = h.collider.GetComponent<HitRegionTag>();
                bool pass = false;
                if (tag != null) pass = tag.owner.Team == b.team || !tag.owner.InPlay;
                else { var wt = h.collider.GetComponentInParent<IWaterTarget>(); pass = wt != null && wt.PassThrough(b.team); }
                if (pass) { float adv = h.distance + 0.12f; start += dir * adv; left -= adv; continue; }
                b.pos = h.point;
                Impact(ref b, h, tag);
                return true;
            }
            if (b.w.dripRadius > 0f && World.Territory != null)
            {
                b.drip -= new Vector2(d.x, d.z).magnitude;
                if (b.drip <= 0f)
                {
                    b.drip = b.w.dripSpacing;
                    World.Credit(b.owner, World.Territory.PaintBelow(b.pos, b.w.dripRadius * b.paint, b.w.paintStrength * 0.8f, b.team, 3f));
                }
            }
            return false;
        }

        /// <summary>Somebody standing between the shooter's chest and the nozzle is hit as well, instead of being inside the barrel.</summary>
        bool PointBlank(ref Bolt b)
        {
            if (b.owner == null) return false;
            Vector3 chest = b.owner.transform.position + Vector3.up * CharacterRig.ChestHeight, d = b.pos - chest; float len = d.magnitude; if (len < 0.05f) return false;
            Vector3 dir = d / len, start = chest; float left = len;
            for (int i = 0; i < 6 && left > 0f; i++)
            {
                RaycastHit h; if (!Physics.Raycast(start, dir, out h, left, Layers.HitboxMask | Layers.RagdollMask, QueryTriggerInteraction.Ignore)) return false;
                var tag = h.collider.GetComponent<HitRegionTag>();
                if (tag != null && tag.owner.Team != b.team && tag.owner.InPlay) { b.pos = h.point; Impact(ref b, h, tag); return true; }
                float adv = h.distance + 0.05f; start += dir * adv; left -= adv;
            }
            return false;
        }

        void Impact(ref Bolt b, in RaycastHit h, HitRegionTag tag)
        {
            var w = b.w;
            Color c = Palette.Team[b.team];
            if (tag != null)
            {
                Vector3 push = b.vel.normalized * w.knockback; push.y = Mathf.Max(0f, push.y) * 0.3f;
                bool sent = b.owner != null && b.owner.Team == b.team;
                if (sent && tag.owner.CanBeHit) b.owner.Stats.projectileHits++;
                tag.owner.ReceiveHit(new HitInfo
                {
                    kind = b.Solid ? HitKind.Slug : HitKind.Stream, normal = h.normal, attacker = b.owner != null && b.owner.Team == b.team ? b.owner : null, point = h.point, velocity = b.vel, soak = w.soak, region = tag.region, body = tag.body, directness = 1f,
                    mass = w.impactMass, reactionModifier = 1f, headshotModifier = 1f, impulseModifier = 1f, cap = (ReactionLevel)w.maxReaction, push = push
                });
                World.Credit(b.owner, World.Territory.PaintBelow(h.point, w.paintRadius * 0.7f, w.paintStrength, b.team, 2.5f));
                return;
            }
            var target = h.collider.GetComponentInParent<IWaterTarget>();
            if (target != null) target.OnWater(b.owner, b.team, w.soak, h.point, b.vel);
            if (h.normal.y > 0.5f)
            {
                float r = w.paintRadius * b.paint;
                Vector3 flat = new Vector3(b.vel.x, 0f, b.vel.z).normalized;
                // Water keeps running in the direction it was fired.
                World.Credit(b.owner, World.Territory.PaintStreak(h.point, h.point + flat * r * (b.Solid ? 1.6f : 0.7f), r, w.paintStrength, b.team));
            }
            else World.Credit(b.owner, World.Territory.PaintBelow(h.point + h.normal * 0.25f, w.paintRadius * 0.7f, w.paintStrength, b.team, 3f));
            FxManager.Splat(h.point, h.normal, c, b.Solid ? 14 : b.style == WaterStyle.Drops ? 1 : 3, b.Solid ? 1.7f : 1f, b.style != WaterStyle.Drops);
            if (b.Solid) AudioManager.Play(Sfx.SlugHit, h.point, 0.7f);
            else if ((_count & 3) == 0) AudioManager.Play(Sfx.Patter, h.point, 0.16f);
        }

        // ------------------------------------------------------------------ drawing

        Mesh _ribbon; readonly List<Vector3> _pos = new List<Vector3>(8192), _side = new List<Vector3>(8192); readonly List<Color> _tint = new List<Color>(8192); readonly List<Vector4> _uv = new List<Vector4>(8192); readonly List<int> _tri = new List<int>(16384);
        Vector3 _eye;

        void MakeRibbon()
        {
            _ribbon = new Mesh { name = "Water streams" }; _ribbon.MarkDynamic();
            var go = new GameObject("Water streams"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = _ribbon;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = MaterialLibrary.Stream; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }

        /// <summary>Runs after characters and camera have moved, so a stream leaves the nozzle that is on screen.</summary>
        void LateUpdate()
        {
            if (World.Headless || _ribbon == null) return;
            var cam = Camera.main; if (cam == null) return;
            _eye = cam.transform.position;
            _pos.Clear(); _side.Clear(); _tint.Clear(); _uv.Clear(); _tri.Clear();
            float dt = Time.deltaTime;
            for (int i = _strands.Count - 1; i >= 0; i--)
            {
                var s = _strands[i]; Trim(s, dt);
                if (s.nodes.Count == 0 && (s.sheet || Time.time - s.last > 1f)) { Strand cur; if (!s.sheet && _streams.TryGetValue(s.owner, out cur) && cur == s) _streams.Remove(s.owner); _strands.RemoveAt(i); _freeStrands.Push(s); continue; }
                if (s.sheet) DrawSheet(s); else DrawStream(s);
            }
            int n = 0;
            for (int i = 0; i < _count; i++) Shape(ref _b[i], ref n);
            if (n > 0) Flush(n);
            _ribbon.Clear();
            if (_pos.Count > 0) { _ribbon.SetVertices(_pos); _ribbon.SetNormals(_side); _ribbon.SetColors(_tint); _ribbon.SetUVs(0, _uv); _ribbon.SetTriangles(_tri, 0, false); _ribbon.bounds = new Bounds(Vector3.zero, Vector3.one * 200f); }
        }

        /// <summary>Forgets landed points as soon as the water behind them has caught up.</summary>
        void Trim(Strand s, float dt)
        {
            for (int i = 0; i < s.nodes.Count; i++) if (!s.nodes[i].alive) s.nodes[i].dead += dt;
            if (s.sheet) { bool any = false; foreach (var n in s.nodes) any |= n.alive; if (!any) { foreach (var n in s.nodes) _freeNodes.Push(n); s.nodes.Clear(); } return; }
            for (int i = s.nodes.Count - 1; i >= 0; i--)
            {
                var n = s.nodes[i]; if (n.alive) continue;
                bool last = i == s.nodes.Count - 1, next = !last && s.nodes[i + 1].alive && !s.nodes[i + 1].cut;
                if (n.dead < 0.13f && (next || (last && Time.time - s.last < s.interval * 1.6f))) continue;
                if (!last && i == 0) { }
                else if (!last) s.nodes[i + 1].cut = true;
                _freeNodes.Push(n); s.nodes.RemoveAt(i);
            }
        }

        static Color Tint(int team, float white) { return Color.Lerp(Color.Lerp(Palette.Team[team], Palette.Water, 0.42f), Color.white, white).linear; }

        void DrawStream(Strand s)
        {
            int c = s.nodes.Count; if (c == 0) return;
            bool live = s.owner != null && s.owner.CanAct && Time.time - s.last < s.interval * 1.5f + 0.02f;
            Color tint = Tint(s.team, 0.12f);
            // Newest to oldest: nozzle, then every bolt on its way, then the point of impact.
            Vector3 p1; Vector3 v1; float w1, a1, t1;
            int i = c - 1; bool open = false; int first = _pos.Count;
            if (live) { var m = s.owner.Rig.Muzzle; p1 = m.position; v1 = m.forward * s.speed; w1 = s.nodes[i].size * 0.55f; a1 = Time.time * s.speed; t1 = 0f; open = true; Cross(p1, v1, w1, a1, t1, s.seed, tint, false); }
            else { p1 = v1 = Vector3.zero; w1 = a1 = t1 = 0f; }
            for (; i >= 0; i--)
            {
                var n = s.nodes[i]; float tear = Mathf.Clamp01((n.age - 0.1f) * 1.05f), width = n.size * (0.62f + Mathf.Min(1.5f, n.age * 1.7f));
                if (!open) { Cross(n.pos + n.vel * 0.03f, n.vel, width * 0.15f, n.along + 0.3f, tear, s.seed, tint, false); open = true; p1 = n.pos; v1 = n.vel; w1 = width; a1 = n.along; t1 = tear; Cross(p1, v1, w1, a1, t1, s.seed, tint, true); }
                else
                {
                    Vector3 p0 = p1, d = n.pos - p0; float len = d.magnitude; if (len > 5.5f) { open = false; i++; if (len > 30f) return; p1 = n.pos; continue; }
                    // Water towards the older point: velocities give a smooth curve without extra physics.
                    Vector3 m0 = v1.normalized * len, m1 = n.vel.normalized * len; int steps = Mathf.Clamp(Mathf.CeilToInt(len / 0.3f), 1, (p0 - _eye).sqrMagnitude > 400f ? 2 : 6);
                    for (int k = 1; k <= steps; k++)
                    {
                        float t = k / (float)steps, t2 = t * t, t3 = t2 * t;
                        Vector3 p = (2f * t3 - 3f * t2 + 1f) * p0 + (t3 - 2f * t2 + t) * m0 + (3f * t2 - 2f * t3) * n.pos + (t3 - t2) * m1;
                        Cross(p, Vector3.Lerp(v1, n.vel, t), Mathf.Lerp(w1, width, t), Mathf.Lerp(a1, n.along, t), Mathf.Lerp(t1, tear, t), s.seed, tint, true);
                    }
                    p1 = n.pos; v1 = n.vel; w1 = width; a1 = n.along; t1 = tear;
                }
                if (n.cut) { Cross(p1 + v1.normalized * 0.3f, v1, w1 * 0.2f, a1 - 0.3f, 1f, s.seed, tint, true); open = false; }
            }
        }

        /// <summary>One cross-section facing the camera.</summary>
        void Cross(Vector3 p, Vector3 dir, float w, float along, float tear, float seed, Color c, bool join)
        {
            Vector3 side = Vector3.Cross(dir, _eye - p); float m = side.magnitude; side = m > 1e-4f ? side / m : Vector3.right;
            // Far streams stay at least a couple of pixels wide.
            w = Mathf.Max(w, Vector3.Distance(p, _eye) * 0.0022f);
            Section(p, side * w, side, along, tear, seed, c, join);
        }

        void Section(Vector3 p, Vector3 half, Vector3 side, float along, float tear, float seed, Color c, bool join)
        {
            int f = _pos.Count; along = Mathf.Repeat(along, 4000f);
            _pos.Add(p - half); _pos.Add(p + half); _side.Add(side); _side.Add(side); _tint.Add(c); _tint.Add(c); _uv.Add(new Vector4(-1f, along, tear, seed)); _uv.Add(new Vector4(1f, along, tear, seed));
            if (!join || f < 2) return;
            _tri.Add(f - 2); _tri.Add(f - 1); _tri.Add(f + 1); _tri.Add(f - 2); _tri.Add(f + 1); _tri.Add(f);
        }

        /// <summary>A thrown wall of water: neighbouring bolts are joined by a skin that tears as it spreads.</summary>
        void DrawSheet(Strand s)
        {
            Color c = Tint(s.team, 0.2f); Node prev = null;
            foreach (var n in s.nodes)
            {
                if (!n.alive) { prev = null; continue; }
                Vector3 along = n.vel.normalized * Mathf.Min(0.8f, 0.2f + n.age * 2.4f) * 0.5f; float tear = Mathf.Clamp01(0.08f + n.age * 1.7f);
                if (prev != null && (prev.pos - n.pos).sqrMagnitude < 4f)
                {
                    Vector3 across = (n.pos - prev.pos).normalized;
                    Section(prev.pos, prev.vel.normalized * along.magnitude, along.normalized, prev.along, tear, s.seed, c, false);
                    Section(Vector3.Lerp(prev.pos, n.pos, 0.5f) + Vector3.up * 0.03f, along, along.normalized, prev.along + (n.pos - prev.pos).magnitude * 0.5f, tear + 0.06f, s.seed, c, true);
                    Section(n.pos, along, along.normalized, prev.along + (n.pos - prev.pos).magnitude, tear, s.seed, c, true);
                    n.along = prev.along + across.magnitude * (n.pos - prev.pos).magnitude;
                }
                prev = n;
            }
        }

        /// <summary>Single shots: a body with a round nose and a thinning tail, plus loose drops that fly along.</summary>
        void Shape(ref Bolt b, ref int n)
        {
            float speed = b.vel.magnitude; if (speed < 0.01f) return;
            Vector3 dir = b.vel / speed; float s = b.size; Color c = Tint(b.team, 0.1f);
            switch (b.style)
            {
                case WaterStyle.Dart: Streak(b, dir, 0.85f, s * 1.25f, c, 0.12f); break;
                case WaterStyle.Pellet: Streak(b, dir, 0.4f, s * 1.5f, c, 0.05f); break;
                case WaterStyle.Lance: Streak(b, dir, Mathf.Lerp(1.6f, 4.2f, Mathf.InverseLerp(0.08f, 0.14f, s)), s * 1.7f, c, 0.1f); break;
                case WaterStyle.Slug: Streak(b, dir, 1.5f, s * 1.5f, c, 0.28f); break;
                case WaterStyle.Sheet: Streak(b, dir, 0.55f, s * 1.1f, c, 0.3f); break;
            }
            int drops = b.style == WaterStyle.Drops ? 1 : b.style == WaterStyle.Slug ? 7 : b.style == WaterStyle.Lance ? 4 : b.style == WaterStyle.Sheet ? 3 : 2;
            if (FxManager.Density < 0.5f) drops = Mathf.Max(1, drops / 2);
            Vector3 side = Vector3.Cross(dir, Vector3.up); if (side.sqrMagnitude < 0.01f) side = Vector3.right; side.Normalize(); Vector3 up = Vector3.Cross(side, dir);
            float open = Mathf.Min(1f, b.age * 3.2f);
            for (int i = 0; i < drops; i++)
            {
                float h = Mathf.Repeat(b.seed * (1.7f + i * 0.61f), 1f), a = b.seed + i * 2.4f, r = s * (0.9f + h * 1.6f) * open; Vector3 p = b.pos + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r - dir * (h * (b.Solid ? 1.3f : 0.7f) * open) + Vector3.down * (open * h * 0.08f);
                float d = b.style == WaterStyle.Drops ? s * 0.62f : s * Mathf.Lerp(0.2f, 0.42f, h) * (b.style == WaterStyle.Slug ? 0.62f : 1f);
                _mtx[n] = Matrix4x4.TRS(p, Quaternion.LookRotation(dir), new Vector3(d, d, d * (1f + speed * 0.05f))); _col[n++] = Color.Lerp(Tint(b.team, 0.25f), Color.white, h * 0.3f);
                if (n == Batch) { Flush(n); n = 0; }
            }
        }

        void Streak(in Bolt b, Vector3 dir, float length, float width, Color c, float tear)
        {
            // Never longer than the way travelled, so nothing sticks out behind the nozzle.
            length = Mathf.Min(length, b.age * b.vel.magnitude + 0.12f); float along = b.seed * 7f;
            for (int k = 0; k <= 6; k++)
            {
                float t = k / 6f, w = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(1f - Mathf.Min(1f, t * 4.5f), 2f))) * Mathf.Pow(1f - t, 0.65f);
                Cross(b.pos + dir * (width * 0.6f) - dir * (length * t), dir, width * Mathf.Max(0.03f, w), along - length * t, Mathf.Clamp01(tear + t * t * 0.75f + b.age * 0.12f), b.seed, c, k > 0);
            }
        }

        void Flush(int n)
        {
            if (!SystemInfo.supportsInstancing) return;
            _mpb.SetVectorArray(IdColor, _col);
            var rp = new RenderParams(MaterialLibrary.Water) { matProps = _mpb, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(rp, _blob, 0, _mtx, n);
        }

        void OnDestroy() { if (_ribbon) Destroy(_ribbon); }

        public void Clear()
        {
            for (int i = 0; i < _count; i++) _b[i].node = null;
            _count = 0; _streams.Clear(); foreach (var s in _strands) { s.nodes.Clear(); _freeStrands.Push(s); } _strands.Clear(); _sheetFrame = -1;
        }
    }
}
