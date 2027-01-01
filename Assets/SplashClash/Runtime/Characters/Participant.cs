using UnityEngine;

namespace SplashClash
{
    public struct HitInfo
    {
        public Participant attacker;
        public Vector3 point, normal, velocity;
        public HitKind kind;
        public BalloonSize size;
        public float soak;
        public HitRegion region;
        public Rigidbody body;
        public float directness;
        /// <summary>0 = no reaction calculation, only soak and push.</summary>
        public float mass;
        public float reactionModifier, headshotModifier, impulseModifier;
        public ReactionLevel cap;
        public Vector3 push;
        /// <summary>A thrown balloon struck the body itself (not just its splash).</summary>
        public bool directBalloon;
        public float travelled;
    }

    /// <summary>One player in the match, human or bot. Ties together motor, rig, equipment, soak and water.</summary>
    public sealed class Participant : MonoBehaviour
    {
        public enum LifeState { Active, Down, Recovering, Soaked, Out }

        public int Id, Team, Look;
        public string DisplayName;
        public bool IsHuman;
        public ClassDefinition Class { get; private set; }
        public GunId GunChoice = GunId.RapidBlaster;
        public ICommandSource Source;
        public MatchStats Stats = new MatchStats();
        public CharacterMotor Motor { get; private set; }
        public CharacterRig Rig { get; private set; }
        public CharacterAnimator Anim { get; private set; }
        public RagdollController Ragdoll { get; private set; }
        public Equipment Equipment { get; private set; }
        public LifeState State { get; private set; }

        public float Water, Soak;
        public float RespawnTimer { get; private set; }
        public float SpawnProtection { get; private set; }
        public float RecoveryProtection { get; private set; }
        public float StaggerTimer { get; private set; }
        public float Fatigue { get; private set; }
        public bool Refilling { get; private set; }
        public Vector3 AimPoint { get; private set; }
        public Vector3 SpawnPoint; public float SpawnYaw;
        public ParticipantCommand LastCommand;
        public Participant LastAttacker { get; private set; }

        float _sinceSoaked = 99f, _stateTimer, _staggerCooldown, _dripTimer, _refillSound;
        Participant _knockedBy;
        float _flash, _bowlCooldown, _faceTimer, _sinceStream = 9f, _drySince, _swish, _shakeWait;
        readonly float[] _regionWet = new float[4];
        /// <summary>Rises while a stream stays on this character.</summary>
        public float StreamHeat { get; private set; }
        /// <summary>Soak taken during roughly the last second; bots read it as pressure.</summary>
        public float Pressure { get; private set; }
        GameObject _shield;
        Material _shieldMat;

        static ImpactConfig Impact { get { return GameConfig.Active.impact; } }
        static MatchConfig Rules { get { return GameConfig.Active.match; } }

        public Vector3 Position { get { return Ragdoll.Active ? Ragdoll.PelvisPosition - Vector3.up * 0.5f : transform.position; } }
        public Vector3 Chest { get { return Rig[CharacterRig.Bone.Chest].position + Vector3.up * 0.14f; } }
        public Vector3 Head { get { return Rig[CharacterRig.Bone.Head].position + Vector3.up * 0.2f; } }
        public Vector3 Velocity { get { return Ragdoll.Active ? Ragdoll.PelvisVelocity : Motor.Velocity; } }
        public bool InPlay { get { return State != LifeState.Soaked && State != LifeState.Out; } }
        public bool CanAct { get { return State == LifeState.Active; } }
        public bool CanBeHit { get { return InPlay && SpawnProtection <= 0f; } }
        public bool Staggered { get { return StaggerTimer > 0f; } }
        public float WaterShare { get { return Water / Class.waterCapacity; } }
        public float SoakShare { get { return Soak / Class.soakCapacity; } }

        public static Participant Create(Transform parent, int id, int team, ClassDefinition cls, int look, GunId gun = GunId.RapidBlaster)
        {
            var go = new GameObject("P" + id + " " + Teams.Names[team]);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<Participant>();
            p.Id = id; p.Team = team; p.Look = look; p.GunChoice = gun;
            p.Motor = go.AddComponent<CharacterMotor>();
            p.Motor.Landed += p.OnLanded;
            p.Motor.Jumped += () => { p.Anim.Jump(); AudioManager.Play(Sfx.Jump, p.transform.position, 0.6f); };
            p.Motor.Stepped += () => AudioManager.Play(World.Territory != null && World.Territory.Grid.OwnerAt(p.transform.position + Vector3.up * 0.2f) > 0 ? Sfx.StepWet : Sfx.Step, p.transform.position, p.IsHuman ? 0.35f : 0.18f);
            p.SetClass(cls);
            return p;
        }

        public void SetClass(ClassDefinition cls)
        {
            float w = Class ? WaterShare : 1f;
            if (Rig != null) { Ragdoll.Freeze(); Equipment.Dispose(); Rig.gameObject.SetActive(false); Destroy(Rig.gameObject); }
            Class = cls;
            Rig = CharacterRig.Create(transform, this, cls.id, Team, Look);
            Rig.SetGun(GunChoice, Team);
            Anim = new CharacterAnimator(Rig, transform) { Bomber = cls.id == ClassId.Bomber };
            Ragdoll = new RagdollController(this, Rig);
            Equipment = Equipment.Create(this);
            Water = cls.waterCapacity * w;
            if (_shield) Destroy(_shield);
            _shieldMat = _shieldMat ? _shieldMat : MaterialLibrary.NewBubble();
            _shieldMat.SetColor("_Color", Palette.TeamLight[Team].Alpha(0.7f)); _shieldMat.SetFloat("_Fill", 0.08f);
            _shield = new MeshKit().Ball(new Vector3(0f, 0.9f, 0f), new Vector3(1.75f, 2.15f, 1.75f), Color.white, 0f, Pattern.Plain, null, 24).Spawn("Spawn bubble", transform, _shieldMat, false);
            _shield.SetActive(false);
            if (State == LifeState.Active || State == LifeState.Recovering || State == LifeState.Down) { State = LifeState.Active; Motor.Controller.enabled = true; }
            Anim.Tick(0.001f);
        }

        public void SetTeam(int team, Vector3 spawn, float yaw) { Team = team; SpawnPoint = spawn; SpawnYaw = yaw; SetClass(Class); }

        public void Spawn(bool protect)
        {
            Ragdoll.Freeze();
            Rig.ResetLimbOffsets();
            Rig.transform.localPosition = Vector3.zero; Rig.transform.localRotation = Quaternion.identity; Rig.transform.localScale = Vector3.one;
            Rig.SetVisible(true); Rig.SetFace(CharacterRig.Face.Normal); _faceTimer = 0f; StreamHeat = 0f; Pressure = 0f; System.Array.Clear(_regionWet, 0, 4);
            Anim.ClearBlend();
            Motor.Teleport(SpawnPoint, SpawnYaw);
            Motor.Controller.enabled = true;
            State = LifeState.Active;
            Soak = 0f; Water = Class.waterCapacity;
            StaggerTimer = 0f; Fatigue = 0f; RecoveryProtection = 0f;
            SpawnProtection = protect ? Rules.spawnProtectionSeconds : 0f;
            AimPoint = SpawnPoint + transform.forward * 10f + Vector3.up;
            Equipment.OnSpawn();
            if (protect) { FxManager.Ring(SpawnPoint + Vector3.up * 0.1f, 2f, Palette.Team[Team]); AudioManager.Play(Sfx.Respawn, SpawnPoint, IsHuman ? 0.7f : 0.3f); }
        }

        void OnLanded(float speed)
        {
            Anim.Land(speed);
            AudioManager.Play(Sfx.Land, transform.position, 0.5f);
            FxManager.Puff(transform.position, 5, Palette.Cream);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || Rig == null) return;
            Timers(dt);
            var cmd = ParticipantCommand.Empty;
            bool live = World.Match == null || World.Match.AllowInput;
            if (Source != null && InPlay) Source.Fill(this, ref cmd, dt);
            if (!live) { Vector3 aim = cmd.aimPoint; cmd = ParticipantCommand.Empty; cmd.aimPoint = aim; }
            LastCommand = cmd;

            switch (State)
            {
                case LifeState.Active:
                    Act(cmd, dt);
                    break;
                case LifeState.Down:
                    Bowl();
                    if (Ragdoll.ReadyToRecover(Impact))
                    {
                        Ragdoll.End(Anim, Impact.recoveryTime);
                        State = LifeState.Recovering; _stateTimer = Impact.recoveryTime;
                        RecoveryProtection = Impact.recoveryProtection;
                    }
                    break;
                case LifeState.Recovering:
                    _stateTimer -= dt;
                    Motor.Tick(ParticipantCommand.Empty, Class, 0f, dt);
                    if (_stateTimer <= 0f) { State = LifeState.Active; if (SoakShare > 0.2f) WetDog(); }
                    break;
                case LifeState.Soaked:
                    _stateTimer -= dt; RespawnTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        Vector3 at = Ragdoll.PelvisPosition;
                        Ragdoll.Freeze(); Rig.SetVisible(false); Equipment.SetHeldVisible(false);
                        FxManager.BubblePop(at, Palette.TeamLight[Team]);
                        AudioManager.Play(Sfx.BubblePop, at, 0.8f);
                        State = LifeState.Out;
                    }
                    break;
                case LifeState.Out:
                    RespawnTimer -= dt;
                    if (RespawnTimer <= 0f && (World.Match == null || World.Match.AllowRespawn)) { if (World.Match != null) World.Match.ChooseSpawn(this); Spawn(true); }
                    break;
            }
            Upkeep(dt);
        }

        void Act(ParticipantCommand cmd, float dt)
        {
            Vector3 aim = cmd.aimPoint;
            if (aim != Vector3.zero) AimPoint = aim;
            Vector3 flat = AimPoint - transform.position; flat.y = 0f;
            if (flat.sqrMagnitude > 0.04f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 1f - Mathf.Exp(-(IsHuman ? 22f : 14f) * dt));
            float scale = Equipment.Mobility * (Staggered ? 0.25f : 1f);
            if (Staggered) { cmd.jump = false; cmd.sprint = false; cmd.primary = cmd.secondary = cmd.ability = cmd.reload = false; cmd.slot = -1; }
            Motor.Tick(cmd, Class, scale, dt);
            Equipment.Tick(cmd, dt);
            if (Equipment.FiredThisFrame) SpawnProtection = Mathf.Min(SpawnProtection, 0.15f);
            if (transform.position.y < -4f) Motor.Teleport(SpawnPoint, SpawnYaw);
            if (transform.position.y < -4f || !Motor.Controller.enabled) Motor.Controller.enabled = true;
        }

        void Timers(float dt)
        {
            SpawnProtection = Mathf.Max(0f, SpawnProtection - dt);
            StaggerTimer = Mathf.Max(0f, StaggerTimer - dt);
            _staggerCooldown -= dt; _bowlCooldown -= dt;
            if (State == LifeState.Active) RecoveryProtection = Mathf.Max(0f, RecoveryProtection - dt);
            Fatigue = Mathf.Max(0f, Fatigue - dt * Impact.fatiguePerFall / Mathf.Max(0.1f, Impact.fatigueDecayTime));
        }

        void Upkeep(float dt)
        {
            _sinceSoaked += dt;
            if (InPlay && _sinceSoaked > Rules.soakDryDelay) Soak = Mathf.Max(0f, Soak - Rules.soakDryPerSecond * dt);
            if (World.UnlimitedWater && IsHuman) Water = Class.waterCapacity;
            float rate = 0f;
            Refilling = false;
            if (InPlay && World.Arena != null)
            {
                rate = World.Arena.RefillRate(this);
                Refilling = rate > 0f && Water < Class.waterCapacity - 0.5f;
                if (Water < Class.waterCapacity * Rules.trickleShare && !Equipment.Firing) rate += Rules.tricklePerSecond;
            }
            if (rate > 0f) Water = Mathf.Min(Class.waterCapacity, Water + rate * dt);
            Anim.Refill = Refilling ? 1f : 0f;
            if (Refilling)
            {
                Equipment.TopUp(dt * 1.2f);
                _refillSound -= dt;
                if (_refillSound <= 0f)
                {
                    _refillSound = 0.22f;
                    Stats.refills++;
                    FxManager.Refill(transform.position + Vector3.up * 1.1f, Palette.TeamLight[Team]);
                    AudioManager.Play(Sfx.Refill, transform.position, IsHuman ? 0.6f : 0.15f, 0.8f + WaterShare * 0.7f);
                }
            }
            if (_shield.activeSelf != SpawnProtection > 0f) _shield.SetActive(SpawnProtection > 0f);
            Pressure = Mathf.Max(0f, Pressure - dt * Mathf.Max(18f, Pressure));
            _sinceStream += dt; if (_sinceStream > 0.25f) StreamHeat = Mathf.MoveTowards(StreamHeat, 0f, dt * 1.6f);
            if (World.Headless) return;
            Look3(dt);
        }

        /// <summary>Everything that only shows how wet and how surprised somebody is.</summary>
        void Look3(float dt)
        {
            float all = InPlay ? SoakShare : 1f;
            for (int i = 0; i < 4; i++)
            {
                _regionWet[i] = Mathf.MoveTowards(_regionWet[i], 0f, dt * 0.09f);
                if (i == 0) Rig.TankState(WaterShare);
                if (_flash > 0f) Rig.Skins[i].SetColor(IdFlash, new Color(0.9f, 0.98f, 1f, Mathf.Clamp01(_flash - dt * 7f)));
                Rig.Skins[i].SetFloat(IdWet, Mathf.Clamp01(Mathf.Max(all * 0.95f, _regionWet[i])));
            }
            _flash = Mathf.Max(0f, _flash - dt * 7f);
            _dripTimer -= dt;
            if (State != LifeState.Out && all > 0.22f && _dripTimer <= 0f)
            {
                _dripTimer = Mathf.Lerp(0.34f, 0.05f, all) * (0.7f + Random.value * 0.6f);
                int b = Random.Range(0, CharacterRig.BoneCount);
                FxManager.Drip(Rig.Bones[b].position, Color.Lerp(Palette.Water, Color.white, 0.3f));
                if (all > 0.6f && Random.value < 0.12f) AudioManager.Play(Sfx.Drop, Chest, 0.16f);
            }
            // Wet cloth swishes with quick movement.
            _swish -= dt * new Vector2(Velocity.x, Velocity.z).magnitude;
            if (_swish <= 0f && State == LifeState.Active) { _swish = 3.1f; if (Motor.Grounded) AudioManager.Play(Sfx.Cloth, Chest, (IsHuman ? 0.2f : 0.09f) * (0.6f + all), 1.1f - all * 0.3f); }
            if (_faceTimer > 0f) { _faceTimer -= dt; if (_faceTimer <= 0f && !Ragdoll.Active) Rig.SetFace(CharacterRig.Face.Normal); }
            // Nobody stands around dripping: shake it off once things calm down.
            _shakeWait -= dt;
            if (CanAct && SoakShare > 0.4f && _sinceSoaked > 2.2f && _sinceSoaked < 3f && _shakeWait <= 0f && !Equipment.Firing) WetDog();
            if (Anim.ShakingOff) FxManager.ShakeDrops(Chest, Color.Lerp(Palette.Water, Color.white, 0.4f));
        }

        void WetDog() { if (_shakeWait > 0f) return; _shakeWait = 5f; Anim.ShakeOff(0.55f); AudioManager.Play(Sfx.ShakeOff, Chest, IsHuman ? 0.5f : 0.3f); }

        /// <summary>Shows an expression for a moment. The dizzy ragdoll face always wins.</summary>
        public void Express(CharacterRig.Face f, float seconds) { if (Ragdoll.Active || World.Headless) return; Rig.SetFace(f); _faceTimer = seconds; }

        static readonly int IdWet = Shader.PropertyToID("_Wet"), IdFlash = Shader.PropertyToID("_Flash");

        void FixedUpdate() { if (Ragdoll != null) Ragdoll.FixedTick(Time.fixedDeltaTime, Impact); }

        void LateUpdate()
        {
            if (Rig == null || Ragdoll.Active || State == LifeState.Out) return;
            Vector3 v = transform.InverseTransformDirection(Motor.Velocity);
            Anim.LocalVelocity = v; Anim.VerticalSpeed = v.y; Anim.Grounded = Motor.Grounded || State == LifeState.Recovering; Anim.Sprinting = Motor.Sprinting && v.z > 2f;
            Vector3 d = AimPoint - (transform.position + Vector3.up * CharacterRig.ChestHeight);
            float pitch = -Mathf.Atan2(d.y, Mathf.Max(0.5f, new Vector2(d.x, d.z).magnitude)) * Mathf.Rad2Deg;
            Anim.AimPitch = Mathf.Lerp(Anim.AimPitch, Mathf.Clamp(pitch, -60f, 55f), 1f - Mathf.Exp(-18f * Time.deltaTime));
            Equipment.Animate(Anim, Time.deltaTime);
            Anim.Tick(Time.deltaTime);
        }

        /// <summary>Applies soak, push and the physical reaction of one hit. Returns the resolved impact.</summary>
        public ImpactResult ReceiveHit(in HitInfo h)
        {
            var result = new ImpactResult();
            if (!CanBeHit || (h.attacker != null && h.attacker != this && h.attacker.Team == Team)) return result;
            if (h.attacker != null && h.attacker != this) LastAttacker = h.attacker;

            if (h.mass > 0f)
            {
                var cap = h.cap;
                if (RecoveryProtection > 0f) cap = (ReactionLevel)Mathf.Min((int)cap, (int)ReactionLevel.Flinch);
                var input = new ImpactInput
                {
                    mass = h.mass, closingVelocity = h.velocity - Velocity, region = h.region, directness = h.directness,
                    reactionModifier = h.reactionModifier, headshotModifier = h.headshotModifier, impulseModifier = h.impulseModifier,
                    targetSpeed = new Vector2(Velocity.x, Velocity.z).magnitude, airborne = !Motor.Grounded && !Ragdoll.Active, sprinting = Motor.Sprinting,
                    resistance = Class.impactResistance, fatigue = Fatigue, cap = cap
                };
                result = ImpactResolver.Resolve(Impact, input);
                ImpactLog.Add(DisplayName, result, h.point);
                Apply(result, h);
            }
            else Anim.Flinch(h.velocity.normalized, 0.7f);

            if (h.push.sqrMagnitude > 0.01f)
            {
                if (Ragdoll.Active) Ragdoll.Nudge(h.push * 0.5f, h.body, Impact);
                else Motor.AddPush(h.push / Mathf.Sqrt(Class.impactResistance));
            }

            if (h.directBalloon && h.attacker != null)
            {
                h.attacker.Stats.balloonHits++;
                h.attacker.Stats.longestHit = Mathf.Max(h.attacker.Stats.longestHit, h.travelled);
                if (h.region == HitRegion.Head) h.attacker.Stats.headshots++;
            }
            if (GameEvents.Impact != null && (h.mass > 0f)) GameEvents.Impact(h.attacker, this, result, h.directBalloon);
            float soak = h.soak * (h.region == HitRegion.Head && h.directBalloon ? 1.3f : 1f);
            if (!(World.NoSoak && IsHuman)) Soak += soak;
            Stats.soakTaken += soak; Pressure += soak;
            if (h.attacker != null && h.attacker != this) h.attacker.Stats.soakDealt += soak;
            _sinceSoaked = 0f;
            if (h.kind == HitKind.Stream) { StreamHeat = Mathf.Min(1f, StreamHeat + 0.05f + h.soak * 0.012f); _sinceStream = 0f; }
            bool out_ = Soak >= Class.soakCapacity;
            if (!World.Headless) React(h, result);
            if (out_) KnockOut(h, result);
            Report(h, result, out_);
            return result;
        }

        /// <summary>Local wet patch, struck body part and face.</summary>
        void React(in HitInfo h, in ImpactResult r)
        {
            _flash = Mathf.Max(_flash, h.kind == HitKind.Stream ? 0.35f : h.kind == HitKind.Splash ? 0.45f : 0.75f);
            float add = h.kind == HitKind.Stream ? 0.1f : h.kind == HitKind.Splash ? 0.3f : 0.45f + 0.15f * (int)h.size;
            if (h.kind == HitKind.Splash || h.kind == HitKind.Blast) for (int i = 0; i < 4; i++) _regionWet[i] = Mathf.Min(1f, _regionWet[i] + add);
            else { _regionWet[(int)h.region] = Mathf.Min(1f, _regionWet[(int)h.region] + add); if (h.kind != HitKind.Stream) for (int i = 0; i < 4; i++) _regionWet[i] = Mathf.Min(1f, _regionWet[i] + add * 0.35f); }
            Vector3 dir = h.velocity.sqrMagnitude > 0.01f ? h.velocity.normalized : -transform.forward;
            if (h.kind == HitKind.Stream) { Anim.Struck(h.region, dir, h.point, 0.7f + StreamHeat * 0.9f); Anim.Spray(dir, StreamHeat); }
            else Anim.Struck(h.region, dir, h.point, 2.2f + Mathf.Min(9f, r.score * 0.28f));
            if (h.kind != HitKind.Stream || StreamHeat > 0.45f) Express(CharacterRig.Face.Shock, h.kind == HitKind.Stream ? 0.35f : 0.8f);
        }

        void Report(in HitInfo h, in ImpactResult r, bool knockout)
        {
            if (World.Headless && GameEvents.Hit == null) return;
            var rep = new HitReport
            {
                attacker = h.attacker, victim = this, point = h.point, normal = h.normal.sqrMagnitude > 0.01f ? h.normal : -h.velocity.normalized, velocity = h.velocity, kind = h.kind, size = h.size, region = h.region,
                level = r.level, tripped = r.tripped, knockout = knockout, soak = h.soak, heat = StreamHeat, tier = HitReport.TierOf(h.kind, h.region, h.size, r.level)
            };
            FxManager.BodyHit(rep, SoakShare);
            if (h.attacker != null && h.attacker != this && (rep.tier == HitTier.Power || knockout)) h.attacker.Gloat();
            if (GameEvents.Hit != null) GameEvents.Hit(rep);
        }

        void Gloat() { if (!CanAct) return; Express(CharacterRig.Face.Happy, 1.6f); if (!IsHuman) { Anim.Cheer(0.7f); AudioManager.Play(Sfx.Cheer, Head, 0.3f, 0.9f + (Look % 5) * 0.08f); } }

        void Apply(in ImpactResult r, in HitInfo h)
        {
            Vector3 dir = h.velocity.sqrMagnitude > 0.01f ? h.velocity.normalized : -transform.forward;
            if (Ragdoll.Active) { Ragdoll.Nudge(r.shove * 0.5f, h.body, Impact); return; }
            var level = r.level;
            if (level >= ReactionLevel.Knockdown && RagdollController.ActiveCount >= Impact.maxSimultaneousRagdolls) level = ReactionLevel.Stagger;
            switch (level)
            {
                case ReactionLevel.Flinch:
                    Anim.Flinch(dir, 3f + r.score * 0.25f);
                    break;
                case ReactionLevel.Stagger:
                    Anim.Flinch(dir, 9f);
                    Motor.AddPush(new Vector3(r.shove.x, 0f, r.shove.z) * 1.3f);
                    if (_staggerCooldown <= 0f)
                    {
                        StaggerTimer = Impact.staggerTime; _staggerCooldown = Impact.staggerTime + Impact.staggerCooldown;
                        Anim.Stagger(Impact.staggerTime);
                        Equipment.CancelCharge();
                    }
                    break;
                case ReactionLevel.Knockdown:
                case ReactionLevel.Ragdoll:
                    Fall(level, r.shove, h.body, r.tripped, h.attacker);
                    if (h.attacker != null)
                    {
                        if (level == ReactionLevel.Ragdoll) h.attacker.Stats.ragdolls++; else h.attacker.Stats.knockdowns++;
                    }
                    break;
            }
        }

        void Fall(ReactionLevel level, Vector3 shove, Rigidbody body, bool tripped, Participant by)
        {
            Vector3 momentum = Motor.Velocity;
            Equipment.CancelCharge();
            Equipment.SetHeldVisible(false);
            Motor.Controller.enabled = false;
            Ragdoll.Begin(level, momentum, shove, body, tripped, Impact);
            State = LifeState.Down;
            StaggerTimer = 0f;
            Fatigue += Impact.fatiguePerFall;
            Stats.timesFlattened++;
            _knockedBy = by;
            FxManager.Dizzy(this, level == ReactionLevel.Ragdoll ? 1.6f : 0.8f);
            AudioManager.Play(tripped ? Sfx.Trip : Sfx.Boing, Chest, IsHuman ? 0.9f : 0.75f);
            AudioManager.Play(Sfx.Yelp, Head, 0.55f, 0.9f + (Look % 5) * 0.09f);
        }

        /// <summary>Developer hook: clears fall fatigue and protection.</summary>
        public void Fatigue0() { Fatigue = 0f; RecoveryProtection = 0f; }

        /// <summary>Developer hook: forces a reaction regardless of the score.</summary>
        public void ForceReaction(ReactionLevel level, Vector3 dir)
        {
            if (!CanAct) return;
            float score = level == ReactionLevel.Ragdoll ? 50f : level == ReactionLevel.Knockdown ? 28f : 16f;
            var r = new ImpactResult { level = level, score = score, shove = (dir.normalized + Vector3.up * Impact.upwardBias).normalized * score * Impact.impulsePerScore };
            Apply(r, new HitInfo { velocity = dir * 10f, body = Rig.Bodies[1] });
        }

        /// <summary>A flying ragdoll knocks over whoever it meets. Harmless, silly, and credited to the thrower.</summary>
        void Bowl()
        {
            if (_bowlCooldown > 0f || World.Match == null) return;
            Vector3 v = Ragdoll.PelvisVelocity;
            float speed = v.magnitude;
            if (speed < Impact.bowlingSpeed) return;
            foreach (var o in World.Match.Participants)
            {
                if (o == this || o.State != LifeState.Active || o.SpawnProtection > 0f || o.RecoveryProtection > 0f) continue;
                if ((o.Chest - Ragdoll.PelvisPosition).sqrMagnitude > 0.9f) continue;
                bool trip = speed > Impact.bowlingTripSpeed;
                o.ForceReaction(trip ? ReactionLevel.Knockdown : ReactionLevel.Stagger, v);
                if (trip && _knockedBy != null && _knockedBy.Team != o.Team) _knockedBy.Stats.knockdowns++;
                AudioManager.Play(Sfx.Bonk, o.Chest, 0.8f);
                _bowlCooldown = 0.25f;
                break;
            }
        }

        void KnockOut(in HitInfo h, in ImpactResult r)
        {
            Soak = Class.soakCapacity;
            Stats.timesSoaked++;
            var by = h.attacker != null ? h.attacker : LastAttacker;
            if (by != null && by != this) { by.Stats.knockouts++; by.Stats.streak++; by.Stats.bestStreak = Mathf.Max(by.Stats.bestStreak, by.Stats.streak); }
            Stats.streak = 0;
            Vector3 dir = h.velocity; dir.y = 0f;
            Vector3 shove = (dir.sqrMagnitude > 0.01f ? dir.normalized * 3f : Vector3.zero) + Vector3.up * 5.5f + r.shove * 0.4f;
            if (!Ragdoll.Active)
            {
                Motor.Controller.enabled = false;
                Equipment.CancelCharge(); Equipment.SetHeldVisible(false);
                Ragdoll.Begin(ReactionLevel.Ragdoll, Motor.Velocity, shove, null, false, Impact);
            }
            else Ragdoll.Nudge(shove, null, Impact);
            State = LifeState.Soaked; _stateTimer = 1.25f; RespawnTimer = Rules.respawnSeconds;
            if (World.Match != null && by != this) World.Match.Soaked(by);
            int team = by != null ? by.Team : Team;
            Vector3 at = Position + Vector3.up * 0.3f;
            if (World.Territory != null) World.Credit(by, World.Territory.PaintBelowSplash(at, Rules.knockoutSplashRadius, team));
            FxManager.KnockoutSplash(at + Vector3.up * 0.4f, Palette.Team[team]);
            AudioManager.Play(Sfx.Soaked, at, 1f);
            if (GameEvents.Soaked != null) GameEvents.Soaked(by, this);
        }

        /// <summary>Victory dance or sulk on the results screen.</summary>
        public void SetCelebrate(float amount) { Anim.Celebrate = amount; if (amount > 0f) Equipment.SetHeldVisible(false); }

        void OnDestroy() { if (Equipment != null) Equipment.Dispose(); if (_shieldMat) Destroy(_shieldMat); if (Ragdoll != null) Ragdoll.Freeze(); }
    }
}
