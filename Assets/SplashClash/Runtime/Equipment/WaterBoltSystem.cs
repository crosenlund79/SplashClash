using UnityEngine;

namespace SplashClash
{
    /// <summary>All sprays and slugs as a flat array of ballistic blobs drawn with instancing. No GameObjects per drop.</summary>
    public sealed class WaterBoltSystem : MonoBehaviour
    {
        struct Bolt
        {
            public Participant owner;
            public WeaponStats w;
            public Vector3 pos, vel;
            public float age, size, paint, drip;
            public int team;
            public bool slug;
        }

        const int Max = 900, Batch = 450;
        readonly Bolt[] _b = new Bolt[Max];
        int _count;
        Mesh _blob;
        readonly Matrix4x4[] _mtx = new Matrix4x4[Batch];
        readonly Vector4[] _col = new Vector4[Batch];
        MaterialPropertyBlock _mpb;
        static readonly int IdColor = Shader.PropertyToID("_Color");
        public int LiveCount { get { return _count; } }

        void Awake()
        {
            _blob = new MeshKit().Ball(Vector3.zero, Vector3.one * 2f, Color.white, 1f, Pattern.Plain, null, 10).Build("Water blob");
            _mpb = new MaterialPropertyBlock();
        }

        public void Fire(Participant owner, WeaponStats w, Vector3 from, Vector3 vel, float size, float paintScale, bool slug = false)
        {
            if (_count >= Max) return;
            owner.Stats.projectiles++;
            _b[_count++] = new Bolt { owner = owner, w = w, pos = from, vel = vel, size = size * Random.Range(0.85f, 1.2f), paint = paintScale, team = owner.Team, slug = slug, drip = w.dripSpacing * Random.value };
        }

        /// <summary>Water from the arena itself (sprinkler), credited to nobody or to whoever switched it on.</summary>
        public void Fire(Participant owner, int team, WeaponStats w, Vector3 from, Vector3 vel, float size)
        {
            if (_count >= Max) return;
            _b[_count++] = new Bolt { owner = owner, w = w, pos = from, vel = vel, size = size, paint = 1f, team = team };
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _count - 1; i >= 0; i--)
                if (Step(ref _b[i], dt)) _b[i] = _b[--_count];
            if (!World.Headless && SystemInfo.supportsInstancing) Draw();
        }

        bool Step(ref Bolt b, float dt)
        {
            b.age += dt;
            if (b.age > b.w.lifetime || b.pos.y < -4f) return true;
            Vector3 from = b.pos;
            Ballistics.Step(ref b.pos, ref b.vel, b.w.gravityScale, dt);
            Vector3 d = b.pos - from; float len = d.magnitude;
            if (len < 1e-5f) return false;
            Vector3 dir = d / len, start = from; float left = len;
            for (int tries = 0; tries < 4 && left > 0f; tries++)
            {
                RaycastHit h;
                bool hit = b.slug ? Physics.SphereCast(start, b.size * 0.8f, dir, out h, left, Layers.WaterMask, QueryTriggerInteraction.Ignore)
                                  : Physics.Raycast(start, dir, out h, left, Layers.WaterMask, QueryTriggerInteraction.Ignore);
                if (!hit) break;
                var tag = h.collider.GetComponent<HitRegionTag>();
                bool pass = false;
                if (tag != null) pass = tag.owner.Team == b.team || !tag.owner.InPlay;
                else { var wt = h.collider.GetComponentInParent<IWaterTarget>(); pass = wt != null && wt.PassThrough(b.team); }
                if (pass) { float adv = h.distance + 0.12f; start += dir * adv; left -= adv; continue; }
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
                    kind = b.slug ? HitKind.Slug : HitKind.Stream, normal = h.normal, attacker = b.owner != null && b.owner.Team == b.team ? b.owner : null, point = h.point, velocity = b.vel, soak = w.soak, region = tag.region, body = tag.body, directness = 1f,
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
                World.Credit(b.owner, World.Territory.PaintStreak(h.point, h.point + flat * r * (b.slug ? 1.6f : 0.7f), r, w.paintStrength, b.team));
            }
            else World.Credit(b.owner, World.Territory.PaintBelow(h.point + h.normal * 0.25f, w.paintRadius * 0.7f, w.paintStrength, b.team, 3f));
            FxManager.Splat(h.point, h.normal, c, b.slug ? 14 : 2, b.slug ? 1.6f : 1f);
            if (b.slug) AudioManager.Play(Sfx.SlugHit, h.point, 0.7f);
            else if ((_count & 3) == 0) AudioManager.Play(Sfx.Patter, h.point, 0.16f);
        }

        void Draw()
        {
            if (_count == 0) return;
            int n = 0;
            for (int i = 0; i < _count; i++)
            {
                Vector3 v = _b[i].vel; float speed = v.magnitude;
                if (speed < 0.01f) continue;
                Quaternion q = Quaternion.LookRotation(v);
                float s = _b[i].size * Mathf.Clamp01(_b[i].age * 14f + 0.35f), stretch = _b[i].slug ? 1.5f : 1f + speed * 0.13f;
                _mtx[n] = Matrix4x4.TRS(_b[i].pos, q, new Vector3(s, s, s * stretch));
                _col[n++] = Color.Lerp(Palette.Team[_b[i].team], Palette.TeamLight[_b[i].team], (i & 3) * 0.2f).linear;
                if (n < Batch) continue;
                Flush(n); n = 0;
            }
            if (n > 0) Flush(n);
        }

        void Flush(int n)
        {
            _mpb.SetVectorArray(IdColor, _col);
            var rp = new RenderParams(MaterialLibrary.Water) { matProps = _mpb, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(rp, _blob, 0, _mtx, n);
        }

        public void Clear() { _count = 0; }
    }
}
