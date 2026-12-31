using UnityEngine;

namespace SplashClash
{
    /// <summary>Procedural animation: run cycle, aiming, two-handed weapon IK, throws, flinches, staggers and getting up.</summary>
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

        public CharacterAnimator(CharacterRig rig, Transform root) { _rig = rig; _root = root; _seed = Random.value * 10f; }

        public void Flinch(Vector3 worldDir, float amount) { _kickVel += _root.InverseTransformDirection(worldDir) * amount; }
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

        public void ClearBlend() { _blend = 1f; _stagger = 0f; _kick = _kickVel = Vector3.zero; }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            float t = Time.time + _seed;
            Vector3 v = LocalVelocity; v.y = 0f;
            float speed = v.magnitude;
            _run = Mathf.MoveTowards(_run, Mathf.Clamp01(speed / 6f) * (Grounded ? 1f : 0.3f), dt * 7f);
            _air = Mathf.MoveTowards(_air, Grounded ? 0f : 1f, dt * 8f);
            _phase += speed * dt * 2.15f;
            _stagger = Mathf.Max(0f, _stagger - dt);
            float wob = Mathf.Clamp01(_stagger * 3f);

            // Springs: landing squash and hit kicks.
            _squashVel += (-_squash * 210f - _squashVel * 17f) * dt; _squash += _squashVel * dt;
            _kickVel += (-_kick * 150f - _kickVel * 13f) * dt; _kick += _kickVel * dt;
            _kick = Vector3.ClampMagnitude(_kick, 1.1f);

            // Hips turn into the travel direction while the chest keeps facing the aim.
            float want = speed > 0.6f ? Mathf.Atan2(v.x, Mathf.Abs(v.z) < 0.3f ? 0.3f : v.z) * Mathf.Rad2Deg : 0f;
            if (want > 95f) want -= 180f; else if (want < -95f) want += 180f;
            _hipYaw = Mathf.LerpAngle(_hipYaw, Mathf.Clamp(want, -60f, 60f), 1f - Mathf.Exp(-10f * dt));
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(v.z / 7f, -1f, 1f) * 13f, 1f - Mathf.Exp(-8f * dt));
            _strafe = Mathf.Lerp(_strafe, Mathf.Clamp(v.x / 7f, -1f, 1f) * -9f, 1f - Mathf.Exp(-8f * dt));
            float dir = v.z < -0.5f ? -1f : 1f;
            float s = Mathf.Sin(_phase), c = Mathf.Cos(_phase);
            float bob = Mathf.Abs(c) * 0.055f * _run + Mathf.Sin(t * 3.1f) * 0.008f * (1f - _run);
            float cheer = Celebrate > 0f ? Mathf.Abs(Mathf.Sin(t * 7f)) * 0.22f * Celebrate : 0f;

            _rig.transform.localScale = new Vector3(1f - _squash * 0.5f, 1f + _squash, 1f - _squash * 0.5f);
            _rig.transform.localPosition = new Vector3(0f, cheer, 0f);

            float crouch = _blend < 1f ? Mathf.Sin(Mathf.Clamp01(_blend) * Mathf.PI) * 0.2f : 0f;
            Vector3 pelvisPos = new Vector3(Mathf.Sin(t * 9f) * 0.07f * wob, CharacterRig.PelvisHeight - 0.02f + bob - crouch - wob * 0.05f, 0f);
            Quaternion pelvis = Quaternion.Euler(_lean * 0.5f + _kick.z * 12f, _hipYaw, _strafe * 0.6f - _kick.x * 12f + Mathf.Sin(t * 8f) * 11f * wob);
            Quaternion chestWorld = Quaternion.Euler(_lean * 0.75f + _kick.z * 42f + AimPitch * 0.25f + Mathf.Sin(t * 11f) * 12f * wob - Recoil * 7f, 0f, _strafe - _kick.x * 42f + Mathf.Cos(t * 9f) * 15f * wob);
            Quaternion chest = Quaternion.Inverse(pelvis) * chestWorld;
            Quaternion headWorld = Quaternion.Euler(AimPitch * 0.6f - _kick.z * 26f + Mathf.Sin(t * 1.7f) * 2f, Mathf.Sin(t * 0.9f) * 5f * (1f - _run) + Mathf.Sin(t * 13f) * 22f * wob, _kick.x * 30f);
            Quaternion head = Quaternion.Inverse(chestWorld) * headWorld;

            float thigh = s * 48f * _run * dir;
            float airTuck = _air * 34f;
            Quaternion ul = Quaternion.Euler(-thigh - airTuck - crouch * 250f, 0f, -3f), ur = Quaternion.Euler(thigh - airTuck * 0.35f - crouch * 250f, 0f, 3f);
            float kneeL = Mathf.Max(0f, c * dir) * 72f * _run + 8f + airTuck * 1.6f + crouch * 460f, kneeR = Mathf.Max(0f, -c * dir) * 72f * _run + 8f + airTuck + crouch * 460f;

            Set(CharacterRig.Bone.Pelvis, pelvis); Set(CharacterRig.Bone.Chest, chest); Set(CharacterRig.Bone.Head, head);
            Set(CharacterRig.Bone.UpperLegL, ul); Set(CharacterRig.Bone.UpperLegR, ur);
            Set(CharacterRig.Bone.LowerLegL, Quaternion.Euler(kneeL, 0f, 0f)); Set(CharacterRig.Bone.LowerLegR, Quaternion.Euler(kneeR, 0f, 0f));
            _rig.Bones[0].localPosition = pelvisPos;
            if (_blend < 1f) _rig.Bones[0].localPosition = Vector3.Lerp(_fromPelvis, pelvisPos, Smooth(_blend));

            _rig.AimPivot.rotation = _root.rotation * Quaternion.Euler(AimPitch - _kick.z * 10f, 0f, 0f);
            Arms(t, s, wob);

            if (_blend < 1f)
            {
                float k = Smooth(_blend);
                for (int i = 0; i < CharacterRig.BoneCount; i++) _rig.Bones[i].localRotation = Quaternion.Slerp(_from[i], _rig.Bones[i].localRotation, k);
                _blend += dt / _blendTime;
            }
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        void Set(CharacterRig.Bone b, Quaternion q) { _rig.Bones[(int)b].localRotation = q; }

        void Arms(float t, float s, float wob)
        {
            if (Celebrate > 0f)
            {
                Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(-10f, 0f, -150f + Mathf.Sin(t * 12f) * 18f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-15f, 0f, 0f));
                Set(CharacterRig.Bone.UpperArmR, Quaternion.Euler(-10f, 0f, 150f - Mathf.Sin(t * 12f) * 18f)); Set(CharacterRig.Bone.LowerArmR, Quaternion.Euler(-15f, 0f, 0f));
                return;
            }
            if (wob > 0.05f || _blend < 0.8f)
            {
                // Windmilling for balance.
                Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(Mathf.Sin(t * 15f) * 70f, 0f, -75f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-25f, 0f, 0f));
                Set(CharacterRig.Bone.UpperArmR, Quaternion.Euler(Mathf.Cos(t * 15f) * 70f, 0f, 75f)); Set(CharacterRig.Bone.LowerArmR, Quaternion.Euler(-25f, 0f, 0f));
                return;
            }
            if (Bomber) { BomberArms(t, s); return; }
            _rig.Weapon.localRotation = Quaternion.Euler(-Recoil * 14f, 0f, 0f);
            Ik(true, _rig.GripR.position, 1f); Ik(false, _rig.GripL.position, 1f);
        }

        void BomberArms(float t, float s)
        {
            float r = HeldRadius;
            bool twoHanded = r > 0.22f;
            float p = Mathf.Clamp01(ThrowProgress), wind = Charge + (p < 1f ? 1f - p : 0f) * 0.4f;
            // Carry pose, wind-up pose behind the head, release pose in front.
            Vector3 carry = twoHanded ? new Vector3(0.02f, 0.3f + r * 1.15f, 0.12f) : new Vector3(0.33f, 0.16f, 0.2f);
            Vector3 back = twoHanded ? new Vector3(0f, 0.36f + r * 1.2f, -0.2f - r * 0.4f) : new Vector3(0.33f, 0.4f, -0.24f);
            Vector3 front = twoHanded ? new Vector3(0f, 0.2f + r * 0.4f, 0.5f) : new Vector3(0.12f, 0.2f, 0.52f);
            Vector3 hold = Vector3.Lerp(carry, back, Smooth(Mathf.Clamp01(wind * 1.4f)));
            if (Charge > 0.95f) hold += new Vector3(Mathf.Sin(t * 47f), Mathf.Cos(t * 53f), 0f) * 0.012f;
            if (p < 1f) hold = Vector3.Lerp(front, carry, Smooth(p));
            hold.y += Mathf.Abs(s) * 0.03f * _run;
            _rig.Weapon.localPosition = hold;
            if (Held)
            {
                Held.position = _rig.Weapon.position;
                float grow = p < 1f ? Mathf.Clamp01((p - 0.45f) / 0.45f) : 1f;
                float jig = Mathf.Sin(t * 10f) * 0.05f * (0.4f + _run) + Mathf.Sin(t * 37f) * 0.05f * Charge;
                Held.localScale = new Vector3(1f + jig, 1f - jig, 1f + jig) * r * grow;
            }
            Vector3 w = _rig.Weapon.position, right = _root.right, up = _root.up;
            Ik(true, twoHanded ? w + right * r * 0.8f - up * r * 0.45f : w - up * (r + 0.03f), 1f);
            if (twoHanded) Ik(false, w - right * r * 0.8f - up * r * 0.45f, 1f);
            else if (Charge > 0.02f) Ik(false, _root.position + up * (1.05f - AimPitch * 0.004f) + _root.forward * 0.5f - right * 0.1f, 1f);
            else { Set(CharacterRig.Bone.UpperArmL, Quaternion.Euler(s * 42f * _run, 0f, -14f)); Set(CharacterRig.Bone.LowerArmL, Quaternion.Euler(-30f - 30f * _run, 0f, 0f)); }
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
