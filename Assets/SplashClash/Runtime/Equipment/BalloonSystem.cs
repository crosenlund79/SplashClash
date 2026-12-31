using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>Pooled balloon projectiles. Every step is swept, so even a full-speed small balloon cannot skip through a head or a fence.</summary>
    public sealed class BalloonSystem : MonoBehaviour
    {
        sealed class Shot
        {
            public GameObject go;
            public BalloonDefinition def;
            public Participant owner;
            public int team;
            public Vector3 pos, vel, start;
            public float age, charge, paintScale, spin, trail;
            public Vector3 axis;
        }

        readonly List<Shot> _live = new List<Shot>();
        readonly Dictionary<int, Stack<GameObject>> _pool = new Dictionary<int, Stack<GameObject>>();
        static readonly RaycastHit[] s_hits = new RaycastHit[24];
        static readonly Collider[] s_near = new Collider[48];
        public int LiveCount { get { return _live.Count; } }

        /// <summary>Is an enemy balloon about to land near this participant? Gives the direction to get away and the time left.</summary>
        public bool Threat(Participant p, out Vector3 away, out float time)
        {
            away = Vector3.zero; time = 99f;
            foreach (var s in _live)
            {
                if (s.team == p.Team || s.age < 0.12f) continue;
                Vector3 d = p.Position + Vector3.up * 0.8f - s.pos; float flat = new Vector2(s.vel.x, s.vel.z).magnitude, dist = new Vector2(d.x, d.z).magnitude;
                if (dist > 14f || flat < 1f) continue;
                float t = dist / flat; if (t > 1f || t > time) continue;
                Vector3 land = s.pos + s.vel * t; land.y = p.Position.y; Vector3 off = p.Position - land; off.y = 0f;
                if (off.magnitude > s.def.splashRadius + 0.5f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, new Vector3(s.vel.x, 0f, s.vel.z).normalized);
                away = off.sqrMagnitude > 0.2f ? (off.normalized + side * Mathf.Sign(Vector3.Dot(side, off) + 0.001f)).normalized : side; time = t;
            }
            return time < 90f;
        }

        public void Launch(Participant owner, BalloonDefinition def, Vector3 from, Vector3 velocity, float charge, float paintScale = 1f)
        {
            int team = owner.Team, key = (int)def.size * Teams.Max + team;
            Stack<GameObject> stack;
            GameObject go = _pool.TryGetValue(key, out stack) && stack.Count > 0 ? stack.Pop() : BalloonVisuals.Create(def.size, team, transform);
            go.SetActive(true);
            go.transform.position = from; go.transform.localScale = Vector3.one * def.visualRadius;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            owner.Stats.projectiles++;
            _live.Add(new Shot { go = go, def = def, owner = owner, team = team, pos = from, start = from, vel = velocity, charge = charge, paintScale = paintScale,
                axis = flat.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, flat.normalized) : Vector3.right, spin = def.size == BalloonSize.XXL ? 160f : 420f });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var s = _live[i];
                s.age += dt;
                if (Step(s, dt) || s.age > 6f || s.pos.y < -5f)
                {
                    s.go.SetActive(false);
                    int key = (int)s.def.size * Teams.Max + s.team;
                    Stack<GameObject> stack;
                    if (!_pool.TryGetValue(key, out stack)) _pool[key] = stack = new Stack<GameObject>();
                    stack.Push(s.go);
                    _live.RemoveAt(i);
                }
            }
        }

        /// <summary>Returns true once the balloon has burst.</summary>
        bool Step(Shot s, float dt)
        {
            Vector3 from = s.pos;
            Ballistics.Step(ref s.pos, ref s.vel, s.def.gravityScale, dt);
            Vector3 d = s.pos - from; float len = d.magnitude;
            if (len > 1e-5f)
            {
                float r = s.def.visualRadius * 0.8f;
                int n = Physics.SphereCastNonAlloc(from, r, d / len, s_hits, len, Layers.WaterMask, QueryTriggerInteraction.Ignore);
                int best = -1; float bestDist = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    if (s_hits[i].distance >= bestDist) continue;
                    var tag = s_hits[i].collider.GetComponent<HitRegionTag>();
                    if (tag != null) { if (tag.owner == s.owner || tag.owner.Team == s.team || !tag.owner.InPlay) continue; }
                    else
                    {
                        var wt = s_hits[i].collider.GetComponentInParent<IWaterTarget>();
                        if (wt != null && wt.PassThrough(s.team)) continue;
                        // Overlaps at the very start report no surface; ignore the ledge the thrower stands beside.
                        if (s_hits[i].distance <= 0f && s.age < 0.05f) continue;
                    }
                    best = i; bestDist = s_hits[i].distance;
                }
                if (best >= 0)
                {
                    var h = s_hits[best];
                    Vector3 center = from + d / len * h.distance;
                    if (h.distance <= 0f) { h.point = center; h.normal = -d / len; }
                    Burst(s, center, h.point, h.normal, h.collider);
                    return true;
                }
            }
            if (!World.Headless)
            {
                // Jelly: stretches with speed and wobbles around the flight axis.
                float jig = Mathf.Sin(s.age * (s.def.size == BalloonSize.XXL ? 14f : 26f)) * (0.07f + 0.05f * (int)s.def.size) * Mathf.Exp(-s.age * 0.8f), stretch = Mathf.Clamp(s.vel.magnitude * 0.006f, 0f, 0.2f);
                s.go.transform.position = s.pos;
                s.go.transform.rotation = Quaternion.AngleAxis(s.age * s.spin, s.axis) * Quaternion.LookRotation(Vector3.Cross(s.axis, Vector3.up).sqrMagnitude > 0.1f ? Vector3.Cross(s.axis, Vector3.up) : Vector3.forward);
                s.go.transform.localScale = new Vector3(1f - jig, 1f + jig + stretch, 1f - jig) * s.def.visualRadius;
                s.trail -= dt;
                if (s.trail <= 0f) { s.trail = 0.035f; FxManager.Trail(s.pos, s.vel, Palette.TeamLight[s.team], s.def.visualRadius, s.charge); }
            }
            return false;
        }

        void Burst(Shot s, Vector3 center, Vector3 point, Vector3 normal, Collider col)
        {
            var def = s.def;
            var tag = col.GetComponent<HitRegionTag>();
            Participant direct = null;
            float travelled = Vector3.Distance(s.start, point);
            if (tag != null)
            {
                direct = tag.owner;
                float combined = def.visualRadius + (tag.region == HitRegion.Head ? 0.25f : 0.17f);
                direct.ReceiveHit(new HitInfo
                {
                    kind = HitKind.Balloon, size = def.size, normal = normal, attacker = s.owner, point = point, velocity = s.vel, soak = def.soakDirect, region = tag.region, body = tag.body,
                    directness = ImpactResolver.Directness(center, s.vel - direct.Velocity, col.bounds.center, combined), mass = def.mass,
                    reactionModifier = def.reactionModifier, headshotModifier = def.headshotModifier, impulseModifier = def.impactImpulse, cap = ReactionLevel.Ragdoll,
                    directBalloon = true, travelled = travelled
                });
                s.owner.Stats.projectileHits++;
            }
            float reach = def.splashRadius * 1.1f + 0.35f;
            Vector3 eye = center + normal * 0.25f;
            if (World.Match != null)
                foreach (var p in World.Match.Participants)
                {
                    if (p == direct || p.Team == s.team || !p.CanBeHit) continue;
                    Vector3 d = p.Chest - center;
                    float dist = Mathf.Max(0f, d.magnitude - 0.4f);
                    if (dist > reach || !World.Clear(eye, p.Chest)) continue;
                    float fall = 1f - dist / reach;
                    p.ReceiveHit(new HitInfo
                    {
                        kind = HitKind.Splash, size = def.size, normal = -d.normalized, attacker = s.owner, point = p.Chest - d.normalized * 0.28f, velocity = d.normalized * def.splashReaction * Mathf.Lerp(0.3f, 1f, fall) + p.Velocity, soak = def.soakSplash * Mathf.Lerp(0.35f, 1f, fall),
                        region = HitRegion.Torso, body = p.Rig.Bodies[1], directness = 1f, mass = 1f, reactionModifier = 1f, headshotModifier = 1f, impulseModifier = 1.3f,
                        cap = def.size == BalloonSize.XXL ? ReactionLevel.Knockdown : ReactionLevel.Stagger
                    });
                }
            if (World.Territory != null)
                World.Credit(s.owner, World.Territory.PaintBelowSplash(center + normal * 0.1f, def.splashRadius * s.paintScale * (direct != null ? 0.9f : 1f), s.team, def.coverageStrength, 3.5f));
            int n = Physics.OverlapSphereNonAlloc(center, reach, s_near, Layers.PropMask | Layers.BarricadeMask | Layers.RagdollMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var target = s_near[i].GetComponentInParent<IWaterTarget>();
                if (target != null && !target.PassThrough(s.team)) target.OnWater(s.owner, s.team, s_near[i] == col ? def.soakDirect : def.soakSplash, center, s.vel);
                else if (s_near[i].attachedRigidbody && !s_near[i].attachedRigidbody.isKinematic && s_near[i].gameObject.layer == Layers.Prop)
                    s_near[i].attachedRigidbody.AddExplosionForce(def.mass * 5f + 3f, center + Vector3.down * 0.3f, reach + 1f, 0.6f, ForceMode.VelocityChange);
            }
            FxManager.Burst(def.size, center, normal, Palette.Team[s.team]);
            AudioManager.Play(Sfx.BurstSmall + (int)def.size, center, 0.75f + 0.1f * (int)def.size);
            if (GameEvents.Shake != null && def.size >= BalloonSize.Large) GameEvents.Shake(center, def.size == BalloonSize.XXL ? 0.75f : 0.35f);
        }

        public void Clear()
        {
            foreach (var s in _live) Destroy(s.go);
            _live.Clear();
        }
    }
}
