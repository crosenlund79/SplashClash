using UnityEngine;

namespace SplashClash
{
    /// <summary>Neutral rotating sprinkler. Hold interact to switch it on for your team; opponents can take it over while it runs.</summary>
    public sealed class SprinklerStation : MonoBehaviour
    {
        public int Owner { get; private set; } = -1;
        public float TimeLeft { get; private set; }
        public float Cooldown { get; private set; }
        public Transform Head;
        /// <summary>Height the water leaves from.</summary>
        public float HeadHeight = 1.55f;
        public Renderer[] Petals;
        public const float InteractRange = 2.6f;
        Participant _user, _by;
        float _hold, _angle, _shot;
        Material _mat;
        readonly WeaponStats _spray = new WeaponStats { gravityScale = 1f, lifetime = 3f, paintRadius = 0.85f, paintStrength = 0.8f, dripRadius = 0f, dripSpacing = 9f, soak = 2.5f, knockback = 0.6f };

        MatchConfig Cfg { get { return GameConfig.Active.match; } }
        public bool Running { get { return Owner >= 0; } }
        public float HoldShare(Participant p) { return p == _user ? Mathf.Clamp01(_hold / Cfg.sprinklerHoldTime) : 0f; }
        public bool CanUse(Participant p) { return p.CanAct && Cooldown <= 0f && Owner != p.Team && (p.transform.position - transform.position).sqrMagnitude < InteractRange * InteractRange; }

        public void ResetStation() { Owner = -1; TimeLeft = 0f; Cooldown = Cfg.sprinklerFirstDelay; _hold = 0f; _user = null; Paint(); }

        void Paint()
        {
            if (!_mat) { _mat = MaterialLibrary.NewToy(); foreach (var r in Petals) r.sharedMaterial = _mat; }
            _mat.SetColor("_Tint", Owner >= 0 ? Palette.Team[Owner] : Cooldown > 0f ? Palette.Neutral : Palette.White);
            _mat.SetFloat("_Emission", Owner >= 0 ? 0.35f : 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (World.Match == null) return;
            if (_user != null && (!CanUse(_user) || !_user.LastCommand.interact)) { _user = null; _hold = 0f; }
            if (_user == null) foreach (var p in World.Match.Participants) if (p.LastCommand.interact && CanUse(p)) { _user = p; _hold = 0f; break; }
            if (_user != null)
            {
                _hold += dt;
                if (_hold >= Cfg.sprinklerHoldTime)
                {
                    if (TimeLeft <= 0f) TimeLeft = Cfg.sprinklerDuration;
                    Owner = _user.Team; _by = _user; _user.Stats.sprinklers++;
                    AudioManager.Play(Sfx.Sprinkler, transform.position, 1f);
                    FxManager.Ring(transform.position + Vector3.up * 0.3f, 4f, Palette.Team[Owner]);
                    if (GameEvents.Announce != null) GameEvents.Announce("SPRINKLER!", Owner);
                    _user = null; _hold = 0f; Paint();
                }
            }
            if (Cooldown > 0f) { Cooldown -= dt; if (Cooldown <= 0f) { Paint(); AudioManager.Play(Sfx.Ready, transform.position, 0.6f); } }
            _angle += dt * (Running ? 210f : Cooldown > 0f ? 0f : 25f);
            if (Head) Head.localRotation = Quaternion.Euler(0f, _angle, 0f);
            if (!Running) return;
            TimeLeft -= dt; _shot -= dt;
            if (_shot <= 0f)
            {
                _shot = 0.055f;
                float reach = Cfg.sprinklerRadius;
                for (int a = 0; a < 3; a++)
                {
                    Vector3 dir = Quaternion.Euler(0f, _angle + a * 120f, 0f) * Vector3.forward;
                    float d = Mathf.Lerp(1.2f, reach, Mathf.Sqrt(Random.value));
                    // 40 degree lob that lands d metres out from the raised head.
                    float v = Mathf.Sqrt(9.81f * d * d / (2f * Mathf.Pow(Mathf.Cos(0.7f), 2f) * (d * Mathf.Tan(0.7f) + HeadHeight)));
                    World.Bolts.Fire(_by, Owner, _spray, transform.position + Vector3.up * HeadHeight + dir * 0.5f, (dir * Mathf.Cos(0.7f) + Vector3.up * Mathf.Sin(0.7f)) * v, 0.085f);
                }
            }
            if (TimeLeft <= 0f) { Owner = -1; Cooldown = Cfg.sprinklerCooldown; Paint(); }
        }
    }
}
