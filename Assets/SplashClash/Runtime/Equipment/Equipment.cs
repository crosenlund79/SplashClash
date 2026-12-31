using UnityEngine;

namespace SplashClash
{
    /// <summary>Base of the three class kits: water cost, cooldowns and the ability timer.</summary>
    public abstract class Equipment
    {
        protected readonly Participant P;
        protected ClassDefinition C { get { return P.Class; } }
        protected float PrimaryTimer, SecondaryTimer;
        bool _abilityHeld;
        float _dry;
        public float AbilityCooldown { get; protected set; }
        public float AbilityActive { get; protected set; }
        public bool Firing { get; protected set; }
        public bool FiredThisFrame { get; protected set; }
        public float SecondaryCooldownShare { get { return C.secondary.interval <= 0f ? 0f : Mathf.Clamp01(SecondaryTimer / C.secondary.interval); } }
        public float AbilityCooldownShare { get { return Mathf.Clamp01(AbilityCooldown / Mathf.Max(0.1f, C.ability.cooldown)); } }
        public virtual float MoveScale { get { return Firing ? C.firingSlow : 1f; } }
        protected float RecoilAmount;

        protected Equipment(Participant p) { P = p; AbilityCooldown = p.Class.ability.cooldown * 0.35f; }

        public static Equipment Create(Participant p)
        {
            switch (p.Class.id)
            {
                case ClassId.Bomber: return new BomberEquipment(p);
                case ClassId.Defender: return new DefenderEquipment(p);
                default: return new SprayerEquipment(p);
            }
        }

        public void Tick(in ParticipantCommand cmd, float dt)
        {
            PrimaryTimer -= dt; SecondaryTimer -= dt; _dry -= dt;
            AbilityCooldown = Mathf.Max(0f, AbilityCooldown - dt);
            AbilityActive = Mathf.Max(0f, AbilityActive - dt);
            FiredThisFrame = false; Firing = false;
            if (cmd.ability && !_abilityHeld && AbilityCooldown <= 0f && UseAbility())
            {
                AbilityCooldown = C.ability.cooldown;
                P.Stats.abilities++;
                FiredThisFrame = true;
            }
            _abilityHeld = cmd.ability;
            OnTick(cmd, dt);
        }

        protected abstract void OnTick(in ParticipantCommand cmd, float dt);
        protected abstract bool UseAbility();
        public virtual void CancelCharge() { }
        public virtual void SetHeldVisible(bool on) { }
        public virtual void OnSpawn() { SetHeldVisible(true); }
        public virtual void Dispose() { }

        public virtual void Animate(CharacterAnimator a, float dt)
        {
            RecoilAmount = Mathf.MoveTowards(RecoilAmount, 0f, dt * 6f);
            a.Recoil = RecoilAmount;
        }

        protected bool Spend(float water)
        {
            if (P.Water < water)
            {
                if (_dry <= 0f) { _dry = 0.45f; AudioManager.Play(Sfx.Empty, P.transform.position, P.IsHuman ? 0.7f : 0f); }
                return false;
            }
            P.Water -= water;
            P.Stats.shots++;
            FiredThisFrame = true;
            return true;
        }

        /// <summary>Muzzle position, pulled back to the chest when the barrel pokes through a wall.</summary>
        protected Vector3 MuzzlePosition()
        {
            Vector3 root = P.transform.position, chest = root + Vector3.up * 1.05f, m = P.Rig.Muzzle.position;
            // The rendered arm lags a frame; anchor the shot to where the body is now.
            return Physics.Linecast(chest, m, Layers.SolidMask, QueryTriggerInteraction.Ignore) ? chest : m;
        }

        protected Vector3 AimVelocity(Vector3 from, float speed, float gravityScale)
        {
            Vector3 v;
            Ballistics.Solve(from, P.AimPoint, speed, gravityScale, out v);
            return v;
        }

        protected static Vector3 Fan(Vector3 v, float yaw, float pitch)
        {
            Vector3 right = Vector3.Cross(Vector3.up, v).normalized;
            return Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-pitch, right) * v;
        }
    }
}
