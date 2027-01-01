using UnityEngine;

namespace SplashClash
{
    /// <summary>Procedural animation: planted feet, aiming stance, two-handed weapon handling, throws with the whole body, reactions and getting up.</summary>
    public sealed class CharacterAnimator
    {
        readonly CharacterRig _rig;
        readonly Transform _root;
        readonly Quaternion[] _from = new Quaternion[CharacterRig.BoneCount];
        Vector3 _fromPelvis;
        float _blend = 1f, _blendTime = 0.4f;
        float _phase, _run, _air, _hipYaw, _squash, _squashVel, _lean, _strafe;
        Vector3 _kick, _kickVel;
        float _stagger, _seed;

        // Set by the participant each frame.
        public Vector3 LocalVelocity;
        public bool Grounded = true;
        public float AimPitch;
        public float VerticalSpeed;
        public bool Bomber;
        public bool Menu;
        /// <summary>0..1 charge, and 0..1 progress of the release.</summary>
        public float Charge, ThrowProgress = 1f;
        public float HeldRadius;
        public Transform Held;
        public float Recoil;
        public float Celebrate;
        /// <summary>1 while the hands are empty in the middle of an equipment switch.</summary>
        public float Swap;
        /// <summary>Negative when idle, otherwise 0..1 through a reload.</summary>
        public float Reload = -1f;
        /// <summary>0..1 while standing in refill water.</summary>
        public float Refill;
        public bool Sprinting;
        /// <summary>True while firing, charging or building pressure.</summary>
        public bool Aiming;
        float _aim, _aimHold, _ready, _spray, _sprayHeat, _throwYaw, _throwLean, _swayYaw, _swayVel, _lastYaw, _tail, _tailVel, _tailSide, _tailSideVel; Vector3 _sprayDir, _move; bool _started;
        float _head, _headVel, _headSide, _headSideVel, _legs, _legsVel, _twist, _twistVel, _shakeOff, _cheer, _refill, _airTime;

        readonly Vector3 WeaponRest;

        public CharacterAnimator(CharacterRig rig, Transform root) { _rig = rig; _root = root; WeaponRest = rig.Weapon.localPosition; _seed = Random.value * 10f; }

        public void Flinch(Vector3 worldDir, float amount) { _kickVel += _root.InverseTransformDirection(worldDir) * amount; }
        /// <summary>The struck part reacts on its own: heads whip, knees buckle, arms swing the shoulders round.</summary>
        public void Struck(HitRegion region, Vector3 worldDir, Vector3 worldPoint, float amount)
        {
            Vector3 d = _root.InverseTransformDirection(worldDir); float side = Mathf.Sign(_root.InverseTransformPoint(worldPoint).x + 0.0001f);
            if (region == HitRegion.Head) { _headVel += d.z * amount * 1.7f; _headSideVel += d.x * amount * 1.7f; }
            else if (region == HitRegion.Legs) _legsVel += amount * 0.7f;
            else if (region == HitRegion.Arms) _twistVel += -side * Mathf.Sign(d.z + 0.0001f) * amount * 1.2f;
            else _twistVel += -d.x * amount * 0.5f;
        }
        /// <summary>A jet of water keeps hitting: lean against it and, when it does not stop, shield the face.</summary>
        public void Spray(Vector3 worldDir, float heat) { _spray = 0.28f; _sprayHeat = heat; _sprayDir = _root.InverseTransformDirection(worldDir); }
        /// <summary>Shakes like a wet dog.</summary>
        public void ShakeOff(float time) { _shakeOff = Mathf.Max(_shakeOff, time); }
        public bool ShakingOff { get { return _shakeOff > 0f; } }
        /// <summary>A quick fist in the air after a great hit.</summary>
        public void Cheer(float time) { _cheer = Mathf.Max(_cheer, time); }
        public void Stagger(float time) { _stagger = Mathf.Max(_stagger, time); }
        public void Land(float speed) { _squashVel -= Mathf.Clamp(speed * 0.35f, 0f, 4.5f); }
        public void Jump() { _squashVel += 2.4f; }

        /// <summary>Captures the simulated pose so animation can take over from it smoothly.</summary>
        public void BlendFromCurrent(float time)
        {
            for (int i = 0; i < CharacterRig.BoneCount; i++) _from[i] = _rig.Bones[i].localRotation;
            _fromPelvis = _rig.Bones[0].localPosition;
            _blend = 0f; _blendTime = Mathf.Max(0.05f, time);
        }

        public void ClearBlend() { _blend = 1f; _stagger = 0f; _kick = _kickVel = Vector3.zero; _head = _headVel = _headSide = _headSideVel = _legs = _legsVel = _twist = _twistVel = _shakeOff = _cheer = _spray = _sprayHeat = _aim = _aimHold = _throwYaw = _throwLean = 0f; Reload = -1f; Swap = 0f; }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            float t = Time.time + _seed;
            Vector3 v = LocalVelocity; v.y = 0f;
            float speed = v.magnitude;
            _run = Mathf.MoveTowards(_run, Mathf.Clamp01(speed / 6f) * (Grounded ? 1f : 0.3f), dt * 7f);
            _air = Mathf.MoveTowards(_air, Grounded ? 0f : 1f, dt * 8f);
            _phase += speed * dt * 2.05f;
            _stagger = Mathf.Max(0f, _stagger - dt);
            float wob = Mathf.Clamp01(_stagger * 3f);

            // Springs: landing squash and hit kicks.
            _squashVel += (-_squash * 210f - _squashVel * 17f) * dt; _squash += _squashVel * dt;
            _kickVel += (-_kick * 150f - _kickVel * 13f) * dt; _kick += _kickVel * dt;
            _kick = Vector3.ClampMagnitude(_kick, 1.1f);
            Spring(ref _head, ref _headVel, 170f, 11f, dt); Spring(ref _headSide, ref _headSideVel, 170f, 11f, dt); Spring(ref _legs, ref _legsVel, 190f, 15f, dt); Spring(ref _twist, ref _twistVel, 150f, 12f, dt);
            _shakeOff = Mathf.Max(0f, _shakeOff - dt); _cheer = Mathf.Max(0f, _cheer - dt); _refill = Mathf.MoveTowards(_refill, Refill, dt * 5f);
            _airTime = Grounded ? 0f : _airTime + dt;
            float dog = Mathf.Clamp01(_shakeOff * 4f), dogYaw = Mathf.Sin(t * 44f) * dog;

            // Aim comes up fast and sinks slowly; sprinting carries the gun low across the body.
            _aimHold = Aiming ? 0.9f : _aimHold - dt; _aim = Mathf.MoveTowards(_aim, _aimHold > 0f ? 1f : 0f, dt * (_aimHold > 0f ? 9f : 2.5f));
            _ready = Mathf.MoveTowards(_ready, Sprinting && _aimHold <= 0f && Grounded ? 1f : 0f, dt * (Aiming ? 14f : 5f));
            float aim = Smooth(_aim), yaw = _root.eulerAngles.y; if (!_started) { _started = true; _lastYaw = yaw; }
            float turn = Mathf.Clamp(Mathf.DeltaAngle(_lastYaw, yaw) / dt, -400f, 400f); _lastYaw = yaw;
            _swayVel += (-_swayYaw * 160f - _swayVel * 17f - turn * 1.6f) * dt; _swayYaw = Mathf.Clamp(_swayYaw + _swayVel * dt, -9f, 9f);
            _spray = Mathf.Max(0f, _spray - dt); float spray = Mathf.Clamp01(_spray * 6f); _sprayHeat = _spray > 0f ? _sprayHeat : Mathf.MoveTowards(_sprayHeat, 0f, dt * 3f);

            // Throwing uses the whole body: turn away and lean back, then whip round and follow through.
            float p = Mathf.Clamp01(ThrowProgress), follow = Bomber && p < 0.45f ? Mathf.Sin(Mathf.Clamp01(p / 0.45f) * Mathf.PI * 0.5f + Mathf.PI * 0.5f) : 0f; bool two = HeldRadius > 0.22f;
            float wantYaw = Bomber ? (Charge > 0f ? Mathf.Lerp(8f, two ? 14f : 42f, Smooth(Charge * 1.3f)) : -follow * (two ? 8f : 38f)) : 0f, wantLean = Bomber ? (Charge > 0f ? -Mathf.Lerp(3f, two ? 17f : 10f, Smooth(Charge * 1.3f)) : follow * (two ? 30f : 20f)) : 0f;
            float snap = 1f - Mathf.Exp(-(follow > 0f ? 30f : 12f) * dt); _throwYaw = Mathf.Lerp(_throwYaw, wantYaw, snap); _throwLean = Mathf.Lerp(_throwLean, wantLean, snap);

            // Hips turn into the travel direction while the chest keeps facing the aim.
            float want = speed > 0.6f ? Mathf.Atan2(v.x, Mathf.Abs(v.z) < 0.3f ? 0.3f : v.z) * Mathf.Rad2Deg : 0f;
            if (want > 95f) want -= 180f; else if (want < -95f) want += 180f;
            _hipYaw = Mathf.LerpAngle(_hipYaw, Mathf.Clamp(want, -50f, 50f) * 0.8f + aim * 14f * (1f - _run), 1f - Mathf.Exp(-10f * dt));
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(v.z / 7f, -1f, 1.25f) * Mathf.Lerp(13f, 8f, aim), 1f - Mathf.Exp(-8f * dt));
            _strafe = Mathf.Lerp(_strafe, Mathf.Clamp(v.x / 7f, -1f, 1f) * -9f - Mathf.Clamp(turn * 0.02f, -5f, 5f) * _run, 1f - Mathf.Exp(-8f * dt));
            float s = Mathf.Sin(_phase), c = Mathf.Cos(_phase);
            float bob = (Mathf.Abs(c) * 0.06f - 0.045f) * _run + Mathf.Sin(t * 2.1f) * 0.005f * (1f - _run);
            float cheer = Celebrate > 0f ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.22f * Celebrate : 0f;

            _rig.transform.localScale = new Vector3(1f - _squash * 0.3f, 1f + _squash * 0.6f, 1f - _squash * 0.3f);
            _rig.transform.localPosition = new Vector3(0f, cheer, 0f);

            // Getting up: push off the ground with the hands, come up through a crouch.
            float rise = _blend < 1f ? Mathf.Clamp01(_blend) : 1f, crouch = _blend < 1f ? Mathf.Sin(Mathf.Clamp01(rise * 1.05f) * Mathf.PI) * 0.36f : 0f, brace = _blend < 1f ? 1f - Smooth(Mathf.InverseLerp(0.45f, 0.95f, rise)) : 0f;
            float sink = 0.03f + aim * 0.035f + crouch + wob * 0.07f + Mathf.Max(0f, _legs) * 0.14f + dog * 0.05f + Mathf.Max(0f, -_squash) * 0.35f + spray * 0.03f + Mathf.Abs(_throwLean) * 0.0016f;
            float shift = Mathf.Sin(t * 0.55f) * 0.02f * (1f - _run) * (1f - aim);
            Vector3 pelvisPos = new Vector3(shift + s * 0.012f * _run + Mathf.Sin(t * 9f) * 0.07f * wob, CharacterRig.PelvisHeight + bob - sink, -0.02f * aim + _throwLean * 0.003f);
            Vector3 push = new Vector3(_sprayDir.x, 0f, _sprayDir.z) * spray * (0.5f + _sprayHeat);
            Quaternion pelvis = Quaternion.Euler(_lean * 0.5f + _kick.z * 12f + push.z * 5f + _throwLean * 0.35f + brace * 14f, _hipYaw + _throwYaw * 0.35f + s * 5f * _run, _strafe * 0.6f - _kick.x * 12f - push.x * 5f + Mathf.Sin(t * 8f) * 11f * wob - shift * 90f);
            Quaternion chestWorld = Quaternion.Euler(_lean * 0.8f + _kick.z * 42f + push.z * 15f + AimPitch * 0.25f + Mathf.Sin(t * 11f) * 12f * wob - Recoil * 6f + _throwLean + brace * 34f + aim * 4f + Mathf.Sin(t * 2.1f) * 1.2f, _twist * 46f + dogYaw * 24f + aim * (Bomber ? 0f : 20f) + _throwYaw - s * 7f * _run * (1f - aim), _strafe - _kick.x * 42f - push.x * 15f + Mathf.Cos(t * 9f) * 15f * wob);
            Quaternion chest = Quaternion.Inverse(pelvis) * chestWorld;
            Quaternion headWorld = Quaternion.Euler(AimPitch * 0.6f - _kick.z * 26f - push.z * 8f + _head * 58f - _refill * 12f + dog * 16f + brace * 10f + Mathf.Sin(t * 1.7f) * 2f * (1f - aim), dogYaw * -46f + Mathf.Sin(t * 0.9f) * 9f * (1f - _run) * (1f - aim) + Mathf.Sin(t * 13f) * 22f * wob + push.x * 24f * _sprayHeat, _kick.x * 30f - _headSide * 52f - aim * (Bomber || !_rig.GunShown ? 2f : 7f));
            Quaternion head = Quaternion.Inverse(chestWorld) * headWorld;

            Set(CharacterRig.Bone.Pelvis, pelvis); Set(CharacterRig.Bone.Chest, chest); Set(CharacterRig.Bone.Head, head);
            _rig.Bones[0].localPosition = pelvisPos;
            if (_blend < 1f) _rig.Bones[0].localPosition = Vector3.Lerp(_fromPelvis, pelvisPos, Smooth(_blend * 1.6f));
            _move = Vector3.Lerp(_move, v, 1f - Mathf.Exp(-12f * dt));
            for (int i = 0; i < 2; i++) Foot(i == 0, t, aim, wob, follow, two);

            _rig.AimPivot.rotation = _root.rotation * Quaternion.Euler(AimPitch - _kick.z * 10f, 0f, 0f);
            Arms(t, s, wob, aim, spray, brace);
            Trail(v, turn, dt);

            if (_blend < 1f)
            {
                float k = Smooth(_blend * 1.35f);
                for (int i = 0; i < CharacterRig.BoneCount; i++) _rig.Bones[i].localRotation = Quaternion.Slerp(_from[i], _rig.Bones[i].localRotation, k);
                _blend += dt / _blendTime;
            }
        }

        /// <summary>Feet follow a path on the ground in the direction of travel; the knee is solved from it.</summary>
        void Foot(bool left, float t, float aim, float wob, float follow, bool two)
        {
            float side = left ? -1f : 1f, ph = Mathf.Repeat(_phase / (Mathf.PI * 2f) + (left ? 0f : 0.5f), 1f), speed = _move.magnitude;
            Vector3 along = speed > 0.3f ? _move / speed : Vector3.forward; float half = Mathf.Min(0.36f, speed * 0.075f);
            // First part of the cycle: on the ground, moving back under the body. Rest: lifted and swinging forward.
            const float plant = 0.46f; float reach, lift;
            if (ph < plant) { reach = Mathf.Lerp(1f, -1f, ph / plant); lift = 0f; }
            else { float q = (ph - plant) / (1f - plant); reach = Mathf.Lerp(-1f, 1f, Smooth(q)); lift = Mathf.Sin(q * Mathf.PI) * (1.15f - 0.3f * q); }
            bool backwards = along.z < -0.3f;
            // Relaxed stance, and a boxer's stance with the left foot forward while aiming or throwing.
            float fore = Mathf.Max(aim, Mathf.Clamp01(Mathf.Abs(_throwLean) * 0.07f)) * (left ? 0.13f : -0.13f); if (follow > 0f && !two) fore += (left ? 0.1f : -0.06f) * follow;
            Vector3 stand = new Vector3(side * (0.105f + 0.03f * aim), 0.05f, 0.01f + fore);
            Vector3 run = along * (reach * half) + new Vector3(side * 0.075f, 0.05f + lift * Mathf.Min(0.27f, 0.05f * speed) * (backwards ? 0.6f : 1f), -0.03f);
            Vector3 f = Vector3.Lerp(stand, run, Mathf.Clamp01(_run * 2.2f));
            if (wob > 0f) f += new Vector3(Mathf.Sin(t * 10f + side) * 0.09f, Mathf.Max(0f, Mathf.Sin(t * 13f + side * 1.6f)) * 0.1f, Mathf.Cos(t * 9f + side * 2f) * 0.13f) * wob;
            if (_air > 0f)
            {
                // Rising: knees up. Falling: legs reach for the ground.
                float kick = Mathf.Sin(_airTime * 12f + side) * 0.05f; Vector3 up = new Vector3(side * 0.1f, left ? 0.36f : 0.22f, left ? 0.14f : -0.16f + kick), down = new Vector3(side * 0.12f, 0.1f + kick * 0.4f, (left ? 0.13f : -0.1f) + kick);
                f = Vector3.Lerp(f, Vector3.Lerp(down, up, Mathf.InverseLerp(-3f, 4f, VerticalSpeed)), _air);
            }
            Transform upper = _rig[left ? CharacterRig.Bone.UpperLegL : CharacterRig.Bone.UpperLegR], lower = _rig[left ? CharacterRig.Bone.LowerLegL : CharacterRig.Bone.LowerLegR];
            Vector3 a = upper.position, d = _root.TransformPoint(f + _rig.transform.localPosition) - a; float l1 = CharacterRig.LegUpper, l2 = CharacterRig.LegLower, dist = Mathf.Clamp(d.magnitude, 0.16f, l1 + l2 - 0.004f); Vector3 n = d.normalized;
            float x = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x)); Vector3 fwd = Quaternion.AngleAxis(_hipYaw * 0.7f + side * 7f, Vector3.up) * Vector3.forward; fwd = _root.TransformDirection(fwd);
            Vector3 pole = fwd - n * Vector3.Dot(fwd, n); pole = pole.sqrMagnitude > 1e-4f ? pole.normalized : _root.up; Vector3 knee = a + n * x + pole * h;
            upper.rotation = Point(knee - a, fwd); lower.rotation = Point(a + n * dist - knee, fwd);
        }

        /// <summary>Bandana tails and ponytails lag behind.</summary>
        void Trail(Vector3 v, float turn, float dt)
        {
            if (_rig.Tail == null) return;
            float lift = Mathf.Clamp(v.z * 8f - VerticalSpeed * 5f, -14f, 78f) + Mathf.Sin(Time.time * 9f + _seed) * 5f * _run + Mathf.Sin(Time.time * 1.9f + _seed) * 2.5f, side = Mathf.Clamp(-v.x * 5f + turn * 0.12f, -45f, 45f);
            _tailVel += ((lift - _tail) * 120f - _tailVel * 9f) * dt; _tail = Mathf.Clamp(_tail + _tailVel * dt, -20f, 95f); _tailSideVel += ((side - _tailSide) * 110f - _tailSideVel * 8f) * dt; _tailSide = Mathf.Clamp(_tailSide + _tailSideVel * dt, -60f, 60f);
            _rig.Tail.localRotation = Quaternion.Euler(_tail, 0f, _tailSide);
        }

        static void Spring(ref float x, ref float v, float k, float damp, float dt) { v = Mathf.Clamp(v, -14f, 14f); v += (-x * k - v * damp) * dt; x = Mathf.Clamp(x + v * dt, -1.1f, 1.1f); }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        void Set(CharacterRig.Bone b, Quaternion q) { _rig.Bones[(int)b].localRotation = q; }

        void Arms(float t, float s, float wob, float aim, float spray, float brace)
        {
            Vector3 up = _root.up, right = _root.right, fwd = _root.forward;
            if (Celebrate > 0f)
            {
                Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(-10f, 0f, -150f + Mathf.Sin(t * 12f) * 18f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-15f, 0f, 0f));
                Set(CharacterRig.Bone.UpperArmR, Quaternion.Euler(-10f, 0f, 150f - Mathf.Sin(t * 12f) * 18f)); Set(CharacterRig.Bone.LowerArmR, Quaternion.Euler(-15f, 0f, 0f));
                return;
            }
            if (brace > 0.02f)
            {
                // Hands on the ground in front of the shoulders while getting up, then back to the weapon.
                if (!Bomber) PlaceWeapon(s, 0f, 0f); Vector3 floor = _root.position + fwd * 0.42f + up * 0.05f;
                Ik(true, Vector3.Lerp(Bomber ? _rig.Weapon.position : _rig.GripR.position, floor + right * 0.2f, Smooth(brace * 1.4f)), 1f); Ik(false, Vector3.Lerp(Bomber ? _rig.Weapon.position - right * 0.5f : _rig.GripL.position, floor - right * 0.2f, Smooth(brace * 1.4f)), 1f);
                return;
            }
            if (Bomber) { BomberArms(t, s, aim); if (wob > 0.05f || spray * _sprayHeat > 0.35f) Shield(t, wob); return; }
            PlaceWeapon(s, aim, wob);
            Ik(true, _rig.GripR.position, 1f);
            if (wob > 0.05f || (spray * _sprayHeat > 0.35f && Recoil < 0.05f && _aimHold <= 0f)) Shield(t, wob);
            else if (_cheer > 0f && Recoil < 0.05f) { Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(-10f, 0f, -158f + Mathf.Sin(t * 20f) * 14f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-28f, 0f, 0f)); }
            else Ik(false, _rig.GripL.position, 1f);
        }

        /// <summary>Free arm: flung out for balance when staggering, held before the face against a steady jet.</summary>
        void Shield(float t, float wob)
        {
            if (wob > 0.05f) { Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(Mathf.Sin(t * 13f) * 45f, 0f, -78f + Mathf.Cos(t * 11f) * 16f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-34f, 0f, 0f)); return; }
            Transform head = _rig[CharacterRig.Bone.Head]; Vector3 from = _root.TransformDirection(-_sprayDir); from.y = 0f;
            Ik(false, head.position + _root.up * (0.17f + Mathf.Sin(t * 19f) * 0.012f) + from.normalized * 0.27f - _root.right * 0.05f, 1f);
        }

        void PlaceWeapon(float s, float aim, float wob)
        {
            // Stowing dips the barrel to the hip; reloading tips it up while the left hand pumps.
            float re = Reload >= 0f ? Smooth(Mathf.Clamp01(Mathf.Min(Reload, 1f - Reload) * 6f)) : 0f, beat = Reload >= 0f ? Mathf.Sin(Reload * Mathf.PI * 6f) : 0f, carry = Smooth(_ready) * (1f - re), idle = (1f - aim) * (1f - carry) * (1f - re);
            Vector3 rest = _rig.GunShown ? _rig.GunPoints.rest : WeaponRest;
            float step = Mathf.Abs(s) * 0.018f * _run * (1f - 0.6f * aim), breathe = Mathf.Sin(Time.time * 2.1f + _seed) * 0.004f;
            Vector3 at = rest + new Vector3(-0.035f * aim - 0.05f * re - 0.06f * carry, 0.045f * aim + 0.05f * re + step + breathe - 0.035f * idle - 0.1f * carry - Swap * 0.42f + _refill * 0.06f, -0.03f * aim - Recoil * 0.055f - 0.05f * carry - Swap * 0.12f);
            at += new Vector3(s * 0.02f * carry, Mathf.Abs(s) * 0.02f * carry, 0f);
            _rig.Weapon.localPosition = at;
            _rig.Weapon.localRotation = Quaternion.Euler(-Recoil * 10f - re * (34f + beat * 7f) + Swap * 70f - _refill * 26f + 7f * idle - 26f * carry + wob * 16f, re * -16f - 52f * carry - 5f * idle + _swayYaw * (1f - 0.5f * aim), re * (24f + beat * 5f) + Swap * 25f + 14f * carry + _swayYaw * 0.8f);
        }

        void BomberArms(float t, float s, float aim)
        {
            float r = HeldRadius;
            bool twoHanded = r > 0.22f;
            float p = Mathf.Clamp01(ThrowProgress), wind = Mathf.Clamp01(Charge * 1.4f);
            // Carry pose, wind-up pose behind the head, release pose in front.
            Vector3 carry = twoHanded ? new Vector3(0.0f, 0.5f + r, 0.06f) : new Vector3(0.3f, 0.02f + r * 0.5f, 0.24f);
            Vector3 back = twoHanded ? new Vector3(0f, 0.44f + r, -0.16f - r * 0.35f) : new Vector3(0.34f, 0.34f, -0.3f);
            Vector3 front = twoHanded ? new Vector3(0f, 0.16f + r * 0.5f, 0.5f) : new Vector3(-0.1f, 0.0f, 0.46f);
            Vector3 hold = Vector3.Lerp(carry, back, Smooth(wind));
            if (Charge > 0.95f) hold += new Vector3(Mathf.Sin(t * 47f), Mathf.Cos(t * 53f), 0f) * 0.012f;
            // The hand whips over the shoulder and down across the body, then picks up the next balloon at the hip.
            if (p < 1f && Charge <= 0f) { Vector3 hip = twoHanded ? new Vector3(0f, -0.1f, 0.34f) : new Vector3(0.3f, -0.34f, 0.06f); hold = p < 0.14f ? Vector3.Lerp(twoHanded ? back : new Vector3(0.28f, 0.4f, 0.1f), front, p / 0.14f) : p < 0.5f ? Vector3.Lerp(front, hip, Smooth((p - 0.14f) / 0.36f)) : Vector3.Lerp(hip, carry, Smooth((p - 0.5f) / 0.5f)); }
            hold.y += Mathf.Abs(s) * 0.025f * _run + Mathf.Sin(t * 2.1f) * 0.005f;
            _rig.Weapon.localPosition = hold;
            if (Held)
            {
                Held.position = _rig.Weapon.position;
                float grow = p < 1f ? Mathf.Clamp01((p - 0.5f) / 0.4f) : 1f;
                float jig = Mathf.Sin(t * 10f) * 0.05f * (0.4f + _run) + Mathf.Sin(t * 37f) * 0.05f * Charge;
                Held.localScale = new Vector3(1f + jig, 1f - jig, 1f + jig) * r * grow;
            }
            Vector3 w = _rig.Weapon.position, right = _root.right, up = _root.up;
            Ik(true, twoHanded ? w + right * r * 0.62f - up * r * 0.72f : w - up * (r * 0.7f + 0.02f), 1f);
            if (twoHanded) Ik(false, w - right * r * 0.62f - up * r * 0.72f, 1f);
            // The free hand points at the target while winding up and swings back on release.
            else if (Charge > 0.02f) Ik(false, _rig.AimPivot.position + _rig.AimPivot.rotation * new Vector3(-0.1f, 0.08f, 0.5f), 1f);
            else if (p < 0.35f) { Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(38f, 0f, -24f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-40f, 0f, 0f)); }
            else { Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(-s * 46f * _run + 4f, 0f, -11f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-16f - 58f * _run, 0f, 0f)); }
        }

        /// <summary>Analytic two-bone arm: bends the elbow down and outwards towards the target.</summary>
        void Ik(bool right, Vector3 target, float weight)
        {
            Transform upper = _rig[right ? CharacterRig.Bone.UpperArmR : CharacterRig.Bone.UpperArmL], lower = _rig[right ? CharacterRig.Bone.LowerArmR : CharacterRig.Bone.LowerArmL];
            Vector3 a = upper.position, d = target - a;
            const float l1 = CharacterRig.ArmUpper, l2 = CharacterRig.ArmLower;
            float dist = Mathf.Clamp(d.magnitude, 0.08f, l1 + l2 - 0.005f);
            Vector3 n = d.sqrMagnitude > 1e-6f ? d.normalized : _root.forward;
            float x = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist), h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
            Vector3 pole = -_root.up + _root.right * (right ? 0.7f : -0.7f);
            pole = (pole - n * Vector3.Dot(pole, n)).normalized;
            Vector3 elbow = a + n * x + pole * h, hand = a + n * dist;
            Vector3 fwd = _root.forward;
            upper.rotation = Point(elbow - a, fwd);
            lower.rotation = Point(hand - elbow, fwd);
        }

        /// <summary>Rotation whose -Y runs along dir.</summary>
        static Quaternion Point(Vector3 dir, Vector3 fwd)
        {
            Vector3 y = -dir.normalized, z = fwd - y * Vector3.Dot(fwd, y);
            if (z.sqrMagnitude < 1e-4f) z = Vector3.Cross(y, Vector3.right);
            return Quaternion.LookRotation(z.normalized, y);
        }
    }
}
