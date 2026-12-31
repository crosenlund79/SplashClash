using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>Hands the rig over to physics and back. Guarantees a bounded duration and a valid place to stand up.</summary>
    public sealed class RagdollController
    {
        public static int ActiveCount { get; private set; }
        public bool Active { get; private set; }
        public float Elapsed { get; private set; }
        public ReactionLevel Level { get; private set; }

        readonly CharacterRig _rig;
        readonly Participant _p;
        float _calm;
        static readonly Collider[] s_overlap = new Collider[16];

        public RagdollController(Participant p, CharacterRig rig) { _p = p; _rig = rig; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ActiveCount = 0; }

        public Vector3 PelvisPosition { get { return _rig.Bones[0].position; } }
        public Vector3 PelvisVelocity { get { return Active ? _rig.Bodies[0].linearVelocity : Vector3.zero; } }

        public void Begin(ReactionLevel level, Vector3 momentum, Vector3 shove, Rigidbody hitBody, bool tripped, ImpactConfig cfg)
        {
            if (Active) { Nudge(shove, hitBody, cfg); return; }
            Active = true; ActiveCount++; Elapsed = 0f; _calm = 0f; Level = level;
            _rig.transform.localScale = Vector3.one;
            Physics.SyncTransforms();
            Vector3 carried = Vector3.ClampMagnitude(momentum, 11f) * cfg.inheritedMomentum;
            Vector3 flat = new Vector3(shove.x, 0f, shove.z);
            Vector3 axis = Vector3.Cross(Vector3.up, flat.sqrMagnitude > 0.01f ? flat.normalized : _p.transform.forward);
            float power = Mathf.Clamp01(shove.magnitude / cfg.maxLaunchSpeed);
            for (int i = 0; i < _rig.Bodies.Length; i++)
            {
                var rb = _rig.Bodies[i];
                rb.gameObject.layer = Layers.Ragdoll;
                rb.isKinematic = false;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = i <= 2 ? CollisionDetectionMode.ContinuousDynamic : CollisionDetectionMode.Discrete;
                Vector3 v = carried + shove * 0.82f;
                Vector3 r = rb.worldCenterOfMass - PelvisPosition;
                if (tripped)
                {
                    // Feet are swept from under the body, which keeps travelling and pitches over them.
                    float low = Mathf.Clamp01(-r.y / 0.5f);
                    v = carried * Mathf.Lerp(1.15f, 0.1f, low) + Vector3.up * Mathf.Lerp(1.2f, 3.4f, low) + shove * 0.3f;
                    if (carried.sqrMagnitude > 1f) axis = Vector3.Cross(Vector3.up, carried.normalized);
                    v += Vector3.Cross(axis * 3.5f, r);
                }
                else v += Vector3.Cross(axis * cfg.spin * Mathf.Lerp(0.35f, 1f, power), r);
                rb.linearVelocity = v;
                rb.angularVelocity = axis * cfg.spin * Mathf.Lerp(0.4f, 1f, power);
            }
            if (hitBody && !tripped) hitBody.linearVelocity += shove * 0.7f;
            _rig.SetFace(CharacterRig.Face.Dizzy);
        }

        /// <summary>Extra hits while down: juggles the body a little without extending the time on the ground.</summary>
        public void Nudge(Vector3 shove, Rigidbody hitBody, ImpactConfig cfg)
        {
            foreach (var rb in _rig.Bodies) rb.AddForce(shove * 0.4f, ForceMode.VelocityChange);
            if (hitBody) hitBody.AddForce(shove * 0.5f, ForceMode.VelocityChange);
        }

        public void FixedTick(float dt, ImpactConfig cfg)
        {
            if (!Active) return;
            Elapsed += dt;
            float fastest = 0f;
            for (int i = 0; i < _rig.Bodies.Length; i++)
            {
                var rb = _rig.Bodies[i];
                float s = rb.linearVelocity.magnitude;
                if (s > 20f) rb.linearVelocity *= 20f / s;
                if (i <= 2) fastest = Mathf.Max(fastest, s);
            }
            _calm = fastest < cfg.settleSpeed ? _calm + dt : 0f;
        }

        public bool ReadyToRecover(ImpactConfig cfg)
        {
            if (!Active) return false;
            if (PelvisPosition.y < -3f) return true;
            float min = Level >= ReactionLevel.Ragdoll ? cfg.ragdollMinTime : cfg.knockdownMinTime;
            float max = Level >= ReactionLevel.Ragdoll ? cfg.ragdollMaxTime : Mathf.Max(min + 0.2f, cfg.ragdollMaxTime * 0.6f);
            return Elapsed >= max || (Elapsed >= min && _calm > 0.15f);
        }

        /// <summary>Freezes the bodies and moves the character root to a safe standing spot under the body, keeping the visible pose.</summary>
        public void End(CharacterAnimator anim, float blend)
        {
            if (!Active) return;
            Vector3 pelvis = PelvisPosition;
            Vector3 stand = FindSafePosition(pelvis);
            Vector3 fwd = _rig.Bones[1].up; fwd.y = 0f;
            float yaw = fwd.sqrMagnitude > 0.05f ? Quaternion.LookRotation(fwd).eulerAngles.y : _p.transform.eulerAngles.y;
            Vector3 pos = _rig.Bones[0].position; Quaternion rot = _rig.Bones[0].rotation;
            Freeze();
            _p.Motor.Teleport(stand, yaw);
            _rig.transform.localPosition = Vector3.zero; _rig.transform.localRotation = Quaternion.identity;
            _rig.Bones[0].SetPositionAndRotation(pos, rot);
            anim.BlendFromCurrent(blend);
            _p.Motor.Controller.enabled = true;
            _rig.SetFace(CharacterRig.Face.Normal);
        }

        /// <summary>Stops simulating without choosing a standing position (respawn, class change).</summary>
        public void Freeze()
        {
            if (!Active) return;
            Active = false; ActiveCount--;
            for (int i = 0; i < _rig.Bodies.Length; i++)
            {
                var rb = _rig.Bodies[i];
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
                rb.interpolation = RigidbodyInterpolation.None;
                rb.isKinematic = true;
                rb.gameObject.layer = Layers.Hitbox;
            }
            // Undo joint drift so the animated skeleton keeps its proportions.
            _rig.ResetLimbOffsets();
        }

        Vector3 FindSafePosition(Vector3 near)
        {
            NavMeshHit hit;
            foreach (float radius in new[] { 0.9f, 2.5f, 7f })
                if (NavMesh.SamplePosition(near + Vector3.down * 0.15f, out hit, radius, NavMesh.AllAreas) && Free(hit.position)) return hit.position + Vector3.up * 0.05f;
            return _p.Motor.LastSafePosition + Vector3.up * 0.05f;
        }

        static bool Free(Vector3 feet)
        {
            return Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.46f, feet + Vector3.up * 1.3f, 0.28f, s_overlap, Layers.SolidMask, QueryTriggerInteraction.Ignore) == 0;
        }
    }
}
