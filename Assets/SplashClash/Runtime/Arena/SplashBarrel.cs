using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>Water barrel that bursts in the colour of whoever finishes it, then grows back.</summary>
    public sealed class SplashBarrel : MonoBehaviour, IWaterTarget
    {
        public bool Ready { get { return _regen <= 0f && _pop >= 1f; } }
        public Transform Visual;
        public Collider Body;
        public NavMeshObstacle Obstacle;
        float _damage, _regen, _pop = 1f, _shake;

        MatchConfig Cfg { get { return GameConfig.Active.match; } }
        public bool PassThrough(int team) { return _regen > 0f; }

        public void ResetBarrel() { _damage = 0f; _regen = 0f; _pop = 1f; Show(true); Visual.localScale = Vector3.one; }
        void Show(bool on) { Visual.gameObject.SetActive(on); Body.enabled = on; Obstacle.enabled = on; }

        public void OnWater(Participant attacker, int team, float soak, Vector3 point, Vector3 velocity)
        {
            if (_regen > 0f) return;
            _damage += soak; _shake = 1f;
            if (_damage >= Cfg.barrelDurability) Burst(attacker, team);
        }

        void Burst(Participant by, int team)
        {
            _regen = Cfg.barrelRegenerate; _damage = 0f; _pop = 0f;
            Show(false);
            Vector3 c = transform.position + Vector3.up * 0.6f;
            if (by != null) by.Stats.barrels++;
            World.Credit(by, World.Territory.PaintSplash(transform.position, Cfg.barrelRadius, 1f, team, 6));
            float reach = Cfg.barrelRadius + 0.6f;
            foreach (var p in World.Match.Participants)
            {
                if (p.Team == team || !p.CanBeHit) continue;
                Vector3 d = p.Chest - c; float dist = d.magnitude;
                if (dist > reach || !World.Clear(c + Vector3.up * 0.4f, p.Chest)) continue;
                float fall = 1f - 0.7f * dist / reach;
                Vector3 dir = new Vector3(d.x, 0.3f, d.z).normalized;
                p.ReceiveHit(new HitInfo { kind = HitKind.Splash, size = BalloonSize.XXL, attacker = by, point = p.Chest - dir * 0.28f, normal = -dir, velocity = dir * (Cfg.barrelReactionSpeed * fall), soak = Cfg.barrelSoak * fall, region = HitRegion.Torso, body = p.Rig.Bodies[1], directness = 1f,
                    mass = Cfg.barrelReactionMass, reactionModifier = 1.2f, headshotModifier = 1f, impulseModifier = 1.4f, cap = ReactionLevel.Ragdoll });
            }
            foreach (var t in World.Arena.Toys) t.AddExplosionForce(9f, c, reach + 1f, 0.8f, ForceMode.VelocityChange);
            FxManager.Burst(BalloonSize.XXL, c, Vector3.up, Palette.Team[team]);
            AudioManager.Play(Sfx.Barrel, c, 1f);
            if (GameEvents.Shake != null) GameEvents.Shake(c, 0.6f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_regen > 0f)
            {
                _regen -= dt;
                // Do not grow back into somebody.
                if (_regen <= 0f && Physics.CheckSphere(transform.position + Vector3.up * 0.8f, 0.6f, 1 << Layers.Character | Layers.RagdollMask)) _regen = 0.5f;
                if (_regen <= 0f) { Show(true); _pop = 0f; AudioManager.Play(Sfx.Ready, transform.position, 0.4f); }
                return;
            }
            if (_pop < 1f)
            {
                _pop = Mathf.Min(1f, _pop + dt * 2.2f);
                float s = 1f + Mathf.Pow(2f, -9f * _pop) * Mathf.Sin((_pop * 8f - 0.75f) * 2.09f);
                Visual.localScale = Vector3.one * (_pop >= 1f ? 1f : Mathf.Max(0.05f, s));
            }
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 3f);
            Visual.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 45f) * 5f * _shake, 0f, Mathf.Cos(Time.time * 39f) * 5f * _shake);
        }
    }
}
