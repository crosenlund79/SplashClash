using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>Inflatable wall. Stops enemy water until its durability runs out; friendly water passes; balloons fly over it.</summary>
    public sealed class Barricade : MonoBehaviour, IWaterTarget
    {
        public int Team { get; private set; }
        float _life, _hp, _maxHp, _age, _wobble, _deflate = -1f;
        Transform _visual;
        const float Width = 3.4f, Height = 1.45f, Depth = 0.6f;

        public static bool FindSpot(Vector3 origin, Vector3 forward, out Vector3 spot)
        {
            Quaternion q = Quaternion.LookRotation(forward);
            foreach (float dist in new[] { 1.9f, 1.5f, 2.6f })
            {
                Vector3 p = origin + forward * dist;
                RaycastHit h;
                if (!Physics.Raycast(p + Vector3.up * 1.4f, Vector3.down, out h, 3f, Layers.ArenaMask) || h.normal.y < 0.85f) continue;
                spot = h.point;
                if (!Physics.CheckBox(spot + Vector3.up * (Height * 0.5f + 0.15f), new Vector3(Width * 0.36f, Height * 0.35f, Depth * 0.4f), q, Layers.SolidMask, QueryTriggerInteraction.Ignore)) return true;
            }
            spot = origin;
            return false;
        }

        public static Barricade Deploy(Vector3 at, Quaternion rot, Participant owner, AbilityStats a)
        {
            var go = new GameObject("Barricade") { layer = Layers.Barricade };
            go.transform.SetPositionAndRotation(at, rot);
            if (World.Arena) go.transform.SetParent(World.Arena.DynamicRoot, true);
            var b = go.AddComponent<Barricade>();
            b.Team = owner.Team; b._life = a.duration; b._hp = b._maxHp = a.durability;
            Color c = Palette.Team[owner.Team], l = Palette.TeamLight[owner.Team];
            var k = new MeshKit();
            for (int i = 0; i < 3; i++)
                k.Capsule(new Vector3(-Width * 0.5f + 0.27f, 0.27f + i * 0.45f, 0f), new Vector3(Width * 0.5f - 0.27f, 0.27f + i * 0.45f, 0f), 0.275f, 0.275f, i == 1 ? l : c, 0.85f, Pattern.Plain, 16);
            foreach (float x in new[] { -1f, 1f }) k.Capsule(new Vector3(x * (Width * 0.5f - 0.1f), 0.2f, 0f), new Vector3(x * (Width * 0.5f - 0.1f), Height, 0f), 0.24f, 0.22f, Palette.White, 0.85f, Pattern.Plain, 14);
            CharacterRig.Symbol(k, new Vector3(0f, 0.72f, 0.285f), owner.Team, Palette.White, 0.26f);
            b._visual = k.Spawn("Visual", go.transform, MaterialLibrary.Toy).transform;
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, Height * 0.5f, 0f); box.size = new Vector3(Width, Height, Depth);
            box.sharedMaterial = Arena.Bouncy;
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box; o.center = box.center; o.size = box.size; o.carving = true; o.carvingTimeToStationary = 0.05f; o.carveOnlyStationary = false;
            // Nudge anyone standing where it pops up, instead of trapping them inside.
            if (World.Match != null)
                foreach (var p in World.Match.Participants)
                {
                    Vector3 lp = go.transform.InverseTransformPoint(p.transform.position);
                    if (p.CanAct && Mathf.Abs(lp.x) < Width * 0.5f + 0.3f && Mathf.Abs(lp.z) < Depth * 0.5f + 0.4f && Mathf.Abs(lp.y) < 1.5f)
                        p.Motor.AddPush(go.transform.forward * (lp.z >= 0f ? 7f : -7f) + Vector3.up * 3f);
                }
            return b;
        }

        public bool PassThrough(int team) { return team == Team || _deflate >= 0f; }

        public void OnWater(Participant attacker, int team, float soak, Vector3 point, Vector3 velocity)
        {
            if (_deflate >= 0f) return;
            _hp -= soak; _wobble = Mathf.Min(1f, _wobble + soak * 0.03f);
            if (_hp <= 0f) Deflate();
        }

        public void Deflate()
        {
            if (_deflate >= 0f) return;
            _deflate = 0f;
            GetComponent<Collider>().enabled = false;
            GetComponent<NavMeshObstacle>().enabled = false;
            AudioManager.Play(Sfx.Deflate, transform.position, 0.7f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _age += dt; _life -= dt;
            _wobble = Mathf.MoveTowards(_wobble, 0f, dt * 2f);
            if (_deflate >= 0f)
            {
                _deflate += dt / 0.45f;
                float k = Mathf.Clamp01(1f - _deflate);
                _visual.localScale = new Vector3(Mathf.Lerp(1.1f, 1f, k), Mathf.Max(0.02f, k), Mathf.Lerp(1.5f, 1f, k));
                if (_deflate >= 1f) Destroy(gameObject);
                return;
            }
            // Inflates with an elastic overshoot, sags as it gets damaged.
            float t = Mathf.Clamp01(_age / 0.5f), grow = 1f + Mathf.Pow(2f, -9f * t) * Mathf.Sin((t * 8f - 0.75f) * 2.09f);
            float sag = Mathf.Lerp(0.72f, 1f, _hp / _maxHp) * (_life < 1.5f ? 0.96f + 0.04f * Mathf.Sin(_age * 25f) : 1f);
            float w = Mathf.Sin(_age * 30f) * _wobble * 0.08f;
            _visual.localScale = new Vector3(1f + w, Mathf.Max(0.05f, grow) * sag - w, 1f + w * 2f);
            if (_life <= 0f) Deflate();
        }
    }
}
