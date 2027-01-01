using UnityEngine;

namespace SplashClash
{
    /// <summary>Four balloon sizes, quick throws, charged throws with preview, Splash Party.</summary>
    public sealed class BomberEquipment : Equipment
    {
        public BalloonSize Size { get; private set; }
        public BalloonDefinition Balloon { get { return GameConfig.Active.Balloon(Size); } }
        /// <summary>0..1 while the charge button is held.</summary>
        public float Charge { get; private set; }
        public bool Charging { get; private set; }
        public Vector3 PreviewOrigin { get { return Hand(); } }

        float _windup = -1f, _windupCharge, _sinceThrow = 9f, _party = -1f;
        int _partyLeft;
        bool _secondaryHeld, _blocked, _primaryHeld, _fullPing;
        Transform _held;
        bool _heldVisible = true;
        BalloonSize _heldSize = (BalloonSize)(-1);

        public BomberEquipment(Participant p) : base(p) { Size = BalloonSize.Medium; }

        public override float MoveScale { get { return Charging || _windup >= 0f ? (Size == BalloonSize.XXL ? 0.55f : 0.72f) : Size == BalloonSize.XXL && Ready ? 0.85f : 1f; } }
        public bool Ready { get { return PrimaryTimer <= 0f && P.Water >= Balloon.waterCost; } }
        public bool CanAfford(BalloonSize s) { return P.Water >= GameConfig.Active.Balloon(s).waterCost; }
        public float ThrowCooldownShare { get { return Mathf.Clamp01(PrimaryTimer / Balloon.throwInterval); } }

        Vector3 Hand()
        {
            // Computed from the body instead of the animated hand, so every throw of a size leaves from the same place.
            float r = Balloon.visualRadius;
            Vector3 local = r > 0.22f ? new Vector3(0f, 1.52f + r * 1.1f, 0.25f) : new Vector3(0.3f, 1.55f, 0.25f);
            Vector3 chest = P.transform.position + Vector3.up * CharacterRig.ChestHeight, h = P.transform.TransformPoint(local);
            RaycastHit hit;
            Vector3 d = h - chest;
            if (Physics.SphereCast(chest, Mathf.Min(0.15f, r), d.normalized, out hit, d.magnitude, Layers.SolidMask, QueryTriggerInteraction.Ignore)) return chest;
            return h;
        }

        public override void Shot(out Vector3 from, out float speed, out float gravity)
        {
            if (GunOut) { base.Shot(out from, out speed, out gravity); return; }
            var b = Balloon; from = Hand(); gravity = b.gravityScale; speed = Mathf.Lerp(b.minLaunchSpeed, b.maxLaunchSpeed, Charging ? Charge : b.quickThrowCharge);
        }

        public Vector3 LaunchVelocity(Vector3 from, float charge)
        {
            var b = Balloon;
            return AimVelocity(from, Mathf.Lerp(b.minLaunchSpeed, b.maxLaunchSpeed, charge), b.gravityScale);
        }

        protected override void OnTick(in ParticipantCommand cmd, float dt)
        {
            _sinceThrow += dt;
            if (cmd.selectSize >= 0 && cmd.selectSize < 4 && cmd.selectSize != (int)Size && _windup < 0f)
            {
                Size = (BalloonSize)cmd.selectSize; CancelCharge();
                if (P.IsHuman) AudioManager.Play(Sfx.Select, P.transform.position, 0.5f, 1.3f - 0.18f * (int)Size);
            }
            Party(dt);
            var b = Balloon;

            if (_windup >= 0f)
            {
                Firing = true;
                _windup -= dt;
                if (_windup < 0f) Release(_windupCharge);
                _secondaryHeld = cmd.secondary;
                return;
            }
            if (!cmd.secondary) _blocked = false;
            if (Charging)
            {
                if (cmd.cancel || (cmd.primary && !_primaryHeld)) { CancelCharge(); _blocked = true; _primaryHeld = cmd.primary; PrimaryTimer = Mathf.Max(PrimaryTimer, 0.2f); if (P.IsHuman) AudioManager.Play(Sfx.Empty, P.transform.position, 0.4f); return; }
                Charge = Mathf.Min(1f, Charge + dt / b.chargeTime);
                if (Charge >= 1f && !_fullPing) { _fullPing = true; if (P.IsHuman) AudioManager.Play(Sfx.ChargeFull, P.transform.position, 0.6f); }
                Firing = true;
                if (!cmd.secondary) { float c = Charge; Charging = false; Charge = 0f; Throw(c); }
            }
            else if (cmd.secondary && !_blocked && Ready) { Charging = true; Charge = 0f; _fullPing = false; }
            else if (cmd.primary && PrimaryTimer <= 0f)
            {
                if (P.Water >= b.waterCost) Throw(b.quickThrowCharge);
                else { Spend(b.waterCost); PrimaryTimer = 0.25f; }
            }
            _primaryHeld = cmd.primary;
            _secondaryHeld = cmd.secondary;
        }

        void Throw(float charge) { _windupCharge = charge; _windup = charge > Balloon.quickThrowCharge + 0.05f ? Balloon.windup * 0.4f : Balloon.windup; }

        void Release(float charge)
        {
            var b = Balloon;
            if (!Spend(b.waterCost)) return;
            PrimaryTimer = b.throwInterval;
            _sinceThrow = 0f;
            Vector3 from = Hand();
            World.Balloons.Launch(P, b, from, LaunchVelocity(from, charge) , charge);
            P.Stats.throwsBySize[(int)Size]++;
            AudioManager.Play(Sfx.Throw, from, 0.7f, 1.35f - 0.2f * (int)Size + charge * 0.15f);
            if (Size >= BalloonSize.Large) P.Motor.AddPush(P.transform.forward * (Size == BalloonSize.XXL ? 2.5f : 1.2f));
        }

        protected override bool UseAbility()
        {
            CancelCharge();
            _partyLeft = C.ability.count; _party = 0f;
            AbilityActive = C.ability.count * 0.07f;
            AudioManager.Play(Sfx.Ability, P.transform.position, 0.8f, 1.15f);
            return true;
        }

        void Party(float dt)
        {
            if (_partyLeft <= 0) return;
            _party -= dt;
            if (_party > 0f) return;
            _party = 0.07f;
            var b = GameConfig.Active.Balloon(BalloonSize.Small);
            int i = C.ability.count - _partyLeft--;
            Vector3 from = P.transform.TransformPoint(new Vector3(0f, 1.7f, 0.3f)), d = P.AimPoint - P.transform.position; d.y = 0f;
            float dist = Mathf.Clamp(d.magnitude, 5f, 13f) * (i % 2 == 0 ? 0.78f : 1.12f);
            float yaw = Mathf.Lerp(-0.5f, 0.5f, i / Mathf.Max(1f, C.ability.count - 1f)) * C.primary.spread;
            Vector3 target = P.transform.position + Quaternion.AngleAxis(yaw, Vector3.up) * (d.sqrMagnitude > 0.1f ? d.normalized : P.transform.forward) * dist;
            Vector3 v;
            Ballistics.Solve(from, target, 14f, b.gravityScale, out v);
            v += Vector3.up * 2f;
            World.Balloons.Launch(P, b, from, v, 0.3f, C.ability.paintMultiplier);
            AudioManager.Play(Sfx.Throw, from, 0.5f, 1.3f + i * 0.05f);
            _sinceThrow = 0f;
        }

        public override void CancelCharge() { Charging = false; Charge = 0f; _windup = -1f; }
        public override void SetHeldVisible(bool on) { _heldVisible = on; if (_held) _held.gameObject.SetActive(on); }
        public override void OnSpawn() { base.OnSpawn(); PrimaryTimer = 0f; }

        public override void Animate(CharacterAnimator a, float dt)
        {
            base.Animate(a, dt);
            if (P.CanAct && !_heldVisible && !GunOut && a.Celebrate <= 0f) SetHeldVisible(true);
            else if (GunOut && _heldVisible) SetHeldVisible(false);
            var b = Balloon;
            if (_heldSize != Size)
            {
                if (_held) Object.Destroy(_held.gameObject);
                _held = BalloonVisuals.Create(Size, P.Team, P.Rig.transform).transform;
                _held.gameObject.SetActive(_heldVisible);
                _heldSize = Size;
            }
            float reload = Mathf.Max(0.25f, b.throwInterval);
            bool afford = P.Water >= b.waterCost;
            a.Held = _held; a.HeldRadius = b.visualRadius;
            a.Charge = Charging ? Charge : _windup >= 0f ? Mathf.Max(0.5f, _windupCharge) : 0f;
            a.ThrowProgress = afford ? Mathf.Clamp01(_sinceThrow / reload) : Mathf.Min(0.4f, _sinceThrow / reload);
        }

        public override void Dispose() { if (_held) Object.Destroy(_held.gameObject); }
    }
}
