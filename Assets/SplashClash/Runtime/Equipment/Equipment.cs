using UnityEngine;

namespace SplashClash
{
    /// <summary>Base of the three class kits: water cost, cooldowns, the ability timer, and the water gun every class carries as well.</summary>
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

        // ---- water gun
        public const float SwapTime = 0.38f;
        public GunDefinition Gun { get; private set; }
        public bool GunOut { get; private set; }
        public float Ammo { get; private set; }
        public float AmmoShare { get { return Mathf.Clamp01(Ammo / Gun.clip); } }
        public bool Reloading { get { return _reload > 0f; } }
        public float ReloadShare { get { return _reload > 0f ? 1f - _reload / _reloadTotal : 0f; } }
        public bool Swapping { get { return _swap > 0f; } }
        public float Pressure { get; private set; }
        /// <summary>Movement factor of whatever is in hand.</summary>
        public float Mobility { get { return GunOut ? Gun.moveScale * (Firing || Pressure > 0f ? 0.92f : 1f) : MoveScale; } }
        float _swap, _reload, _reloadTotal, _gunTimer, _pump, _shotSound; bool _swapTo, _gunHeld, _pressurePing;

        protected Equipment(Participant p) { P = p; Gun = Guns.Get(p.GunChoice); Ammo = Gun.clip; AbilityCooldown = p.Class.ability.cooldown * 0.35f; }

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
            _gunTimer -= dt; _shotSound -= dt; _pump = Mathf.MoveTowards(_pump, 0f, dt * 5f);
            if (cmd.slot >= 0 && (cmd.slot == 1) != (_swap > 0f ? _swapTo : GunOut)) BeginSwap(cmd.slot == 1);
            var own = cmd;
            if (_swap > 0f)
            {
                _swap -= dt;
                if (GunOut != _swapTo && _swap <= SwapTime * 0.5f) { GunOut = _swapTo; P.Rig.ShowGun(GunOut); SetHeldVisible(!GunOut); }
                own.primary = own.secondary = false;
            }
            else if (GunOut) { own.primary = false; if (P.Class.id == ClassId.Bomber) own.secondary = false; }
            OnTick(own, dt);
            if (GunOut && _swap <= 0f) GunTick(cmd, dt);
        }

        void BeginSwap(bool toGun)
        {
            CancelCharge(); Pressure = 0f; _reload = 0f;
            _swap = SwapTime; _swapTo = toGun;
            AudioManager.Play(Sfx.Swap, P.transform.position, P.IsHuman ? 0.55f : 0.14f, toGun ? 1.1f : 0.9f);
        }

        void GunTick(in ParticipantCommand cmd, float dt)
        {
            bool held = cmd.primary;
            if (_reload > 0f)
            {
                _reload -= dt;
                if (_reload <= 0f)
                {
                    float take = Mathf.Min(Gun.clip - Ammo, Mathf.Floor(P.Water / Gun.shot.waterCost));
                    P.Water -= take * Gun.shot.waterCost; Ammo += take;
                    AudioManager.Play(Sfx.ReloadDone, P.transform.position, P.IsHuman ? 0.6f : 0.12f);
                }
                _gunHeld = held; return;
            }
            if ((cmd.reload && Ammo < Gun.clip - 0.5f) || Ammo < 1f)
            {
                if (P.Water >= Gun.shot.waterCost)
                {
                    _reloadTotal = _reload = Gun.reload * Mathf.Lerp(0.6f, 1f, 1f - AmmoShare); Pressure = 0f;
                    AudioManager.Play(Sfx.Reload, P.transform.position, P.IsHuman ? 0.6f : 0.14f, 1.25f - 0.12f * Gun.reload);
                    FxManager.Mist(P.Rig.Muzzle.position, Vector3.down, Palette.TeamLight[P.Team], 3);
                }
                else if (held && !_gunHeld) Dry();
                _gunHeld = held; return;
            }
            if (Gun.mode == GunMode.Pressure)
            {
                if (held && _gunTimer <= 0f)
                {
                    if (Pressure <= 0f) { _pressurePing = false; AudioManager.Play(Sfx.PumpUp, P.transform.position, P.IsHuman ? 0.55f : 0.15f); }
                    Pressure = Mathf.Min(1f, Pressure + dt / Gun.chargeTime);
                    if (Pressure >= 1f && !_pressurePing) { _pressurePing = true; if (P.IsHuman) AudioManager.Play(Sfx.ChargeFull, P.transform.position, 0.5f, 1.2f); }
                }
                else if (!held && Pressure > 0f) { Shoot(Mathf.Max(0.12f, Pressure)); Pressure = 0f; }
            }
            else if (held)
            {
                Firing = true;
                if (_gunTimer < -Gun.shot.interval) _gunTimer = 0f;
                for (int guard = 0; _gunTimer <= 0f && Ammo >= 1f && guard < 4; guard++) Shoot(1f);
            }
            _gunHeld = held;
        }

        void Shoot(float power)
        {
            var w = Gun.levels != null ? Gun.levels[power >= 0.98f ? 2 : power > 0.5f ? 1 : 0] : Gun.shot;
            _gunTimer += w.interval; if (_gunTimer < 0f) _gunTimer = w.interval;
            Ammo -= 1f; P.Stats.shots++; FiredThisFrame = true; _pump = 1f;
            Vector3 m = MuzzlePosition(), fwd = P.Rig.Muzzle.forward;
            float speed = Gun.mode == GunMode.Pressure ? Mathf.Lerp(Gun.minSpeed, w.speed, power) : w.speed;
            Vector3 v = AimVelocity(m, speed, w.gravityScale);
            for (int i = 0; i < w.projectiles; i++)
            {
                bool hose = Gun.water == WaterStyle.Stream;
                float yaw = w.projectiles > 1 ? Mathf.Lerp(-0.5f, 0.5f, (i + Random.value) / w.projectiles) * w.spread : (hose ? 0.5f * Wander(0f) : Random.Range(-0.5f, 0.5f)) * w.spread;
                float pitch = w.projectiles > 1 ? Random.Range(-4f, 6f) : (hose ? 0.2f * Wander(31f) : Random.Range(-0.2f, 0.2f)) * w.spread;
                World.Bolts.Fire(P, w, m, Fan(v, yaw, pitch) * (w.projectiles > 1 ? Random.Range(0.8f, 1.08f) : hose ? 1f : Random.Range(0.97f, 1.03f)), Gun.boltSize * (Gun.levels != null ? 0.6f + 0.5f * power : 1f), 1f, Gun.water);
            }
            RecoilAmount = Mathf.Max(RecoilAmount, Gun.recoil * (Gun.levels != null ? 0.4f + 0.6f * power : 1f));
            if (Gun.push > 0f) P.Motor.AddPush(-P.transform.forward * Gun.push * power);
            FxManager.Muzzle(P.Rig.Muzzle.position, fwd, P.Team, Gun.water, Gun.mode == GunMode.Stream ? 0.3f : power);
            if (_shotSound <= 0f)
            {
                _shotSound = Mathf.Min(0.09f, w.interval * 0.9f);
                bool big = Gun.mode != GunMode.Stream;
                AudioManager.Play(Gun.sound, m, (big ? 0.85f : 0.45f) * (P.IsHuman ? 1f : 0.6f), Gun.levels != null ? 0.85f + 0.3f * power : 1f + 0.12f * (1f - AmmoShare));
            }
        }

        /// <summary>Taps fill the gun as well as the tank.</summary>
        public void TopUp(float share) { if (_reload <= 0f) Ammo = Mathf.Min(Gun.clip, Ammo + Gun.clip * share); }

        void Dry() { if (_dry <= 0f) { _dry = 0.45f; AudioManager.Play(Sfx.Empty, P.transform.position, P.IsHuman ? 0.7f : 0f); } }

        protected abstract void OnTick(in ParticipantCommand cmd, float dt);
        protected abstract bool UseAbility();
        public virtual void CancelCharge() { }
        public virtual void SetHeldVisible(bool on) { }
        public virtual void OnSpawn()
        {
            Ammo = Gun.clip; _swap = _reload = Pressure = 0f;
            P.Rig.ShowGun(GunOut); SetHeldVisible(!GunOut);
        }
        public virtual void Dispose() { }

        public virtual void Animate(CharacterAnimator a, float dt)
        {
            RecoilAmount = Mathf.MoveTowards(RecoilAmount, 0f, dt * 6f);
            a.Recoil = RecoilAmount; a.Aiming = Firing || Pressure > 0f || FiredThisFrame || RecoilAmount > 0.1f;
            a.Bomber = P.Class.id == ClassId.Bomber && !GunOut;
            a.Swap = _swap > 0f ? Mathf.Sin(Mathf.Clamp01(_swap / SwapTime) * Mathf.PI) : 0f;
            a.Reload = GunOut && _reload > 0f ? ReloadShare : -1f;
            float pump = _reload > 0f ? Mathf.Abs(Mathf.Sin(ReloadShare * Mathf.PI * 3f)) : Pressure > 0f ? Pressure : _pump * (Gun.mode == GunMode.Scatter ? 1f : 0.35f);
            P.Rig.GunState(_reload > 0f ? Mathf.Max(AmmoShare, ReloadShare) : AmmoShare, pump);
        }

        protected bool Spend(float water)
        {
            if (P.Water < water)
            {
                Dry();
                return false;
            }
            P.Water -= water;
            P.Stats.shots++;
            FiredThisFrame = true;
            return true;
        }

        /// <summary>Slow drift between -1 and 1 that belongs to this shooter.</summary>
        protected float Wander(float lane) { return Mathf.Clamp((Mathf.PerlinNoise(Time.time * 2.6f + P.Id * 13.7f, lane + 0.5f) - 0.5f) * 2.7f, -1f, 1f); }

        /// <summary>Nozzle position. When the barrel pokes through something solid, the water starts just in front of that surface, on the shooter's side.</summary>
        protected Vector3 MuzzlePosition()
        {
            Vector3 root = P.transform.position, chest = root + Vector3.up * CharacterRig.ChestHeight, m = P.Rig.Muzzle.position;
            // The rendered arm lags a frame; anchor the shot to where the body is now.
            RaycastHit h;
            if (!Physics.Linecast(chest, m, out h, Layers.SolidMask, QueryTriggerInteraction.Ignore)) return m;
            return chest + (m - chest).normalized * Mathf.Max(0f, h.distance - 0.24f);
        }

        /// <summary>Start, speed and gravity of the next shot, for the crosshair.</summary>
        public virtual void Shot(out Vector3 from, out float speed, out float gravity)
        {
            var w = GunOut ? Gun.shot : C.primary; from = MuzzlePosition(); gravity = w.gravityScale;
            speed = GunOut && Gun.mode == GunMode.Pressure ? Mathf.Lerp(Gun.minSpeed, w.speed, Mathf.Max(0.5f, Pressure)) : w.speed;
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
