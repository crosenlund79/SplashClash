using UnityEngine;

namespace SplashClash
{
    /// <summary>Slightly raised over-the-shoulder camera with wall avoidance, plus the overview and menu shots.</summary>
    public sealed class PlayerCamera : MonoBehaviour
    {
        public enum Mode { Orbit, Follow, Overview, Fixed }
        public Mode Current = Mode.Orbit;
        public Camera Cam;
        public float Sensitivity = 1f;
        public bool InvertY;
        public float Yaw, Pitch = 16f;
        public Participant Target;
        public Vector3 AimPoint { get; private set; }
        public bool AimHasTarget { get; private set; }
        /// <summary>What the crosshair rests on: null, an enemy, or a teammate.</summary>
        public Participant AimedAt { get; private set; }

        /// <summary>Player settings: base field of view and how much hits shake the view.</summary>
        public float Fov = 62f, ShakeScale = 1f;

        float _dist = 4.6f, _shake, _fov = 62f, _orbit;
        Vector3 _pivot, _pivotVel;
        static readonly RaycastHit[] s_hits = new RaycastHit[24];

        void OnEnable() { GameEvents.Shake += Shake; }
        void OnDisable() { GameEvents.Shake -= Shake; }

        void Shake(Vector3 at, float amount)
        {
            float d = Vector3.Distance(at, transform.position);
            _shake = Mathf.Clamp01(_shake + amount * Mathf.Clamp01(1.2f - d / 16f));
        }

        public void Punch(float amount) { _shake = Mathf.Clamp01(_shake + amount); }

        public void Follow(Participant p)
        {
            Target = p; Current = Mode.Follow; Yaw = p.SpawnYaw; Pitch = 14f;
            _pivot = Pivot(); _pivotVel = Vector3.zero; _dist = 4.6f;
        }

        public void Look(Vector2 delta)
        {
            Yaw += delta.x * 0.11f * Sensitivity;
            Pitch = Mathf.Clamp(Pitch - delta.y * 0.095f * Sensitivity * (InvertY ? -1f : 1f), -38f, 68f);
        }

        Vector3 Pivot() { return Target.Ragdoll.Active ? Target.Ragdoll.PelvisPosition + Vector3.up * 0.75f : Target.transform.position + Vector3.up * 1.62f; }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 1.9f);
            if (Current == Mode.Follow && Target != null) FollowTarget(Mathf.Min(dt, 0.05f));
            else if (Current == Mode.Overview)
            {
                // Tight top shot for the results, so the final colours are the picture.
                _orbit += dt * 3f;
                Quaternion q = Quaternion.Euler(58f, _orbit, 0f);
                transform.position = Vector3.Lerp(transform.position, q * Vector3.back * 47f * (World.Arena.Radius / 25.6f) + Vector3.up * 1f, 1f - Mathf.Exp(-3f * dt));
                transform.rotation = Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-3f * dt));
                Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 55f, dt * 3f);
            }
            else if (Current == Mode.Orbit)
            {
                _orbit += dt * 4f;
                Quaternion q = Quaternion.Euler(0f, _orbit, 0f);
                float r = World.Arena.Radius / 25.6f;
                transform.position = q * new Vector3(0f, (8.5f + Mathf.Sin(_orbit * 0.05f) * 1.5f) * (World.Arena.Id == ArenaId.BackyardBlitz ? 1f : 1.35f), -21f * r);
                transform.rotation = Quaternion.LookRotation(q * new Vector3(-4.5f, 1.2f, 0f) - transform.position);
                Cam.fieldOfView = 50f;
            }
        }

        void FollowTarget(float dt)
        {
            Vector3 want = Pivot();
            bool rag = Target.Ragdoll.Active;
            // Horizontal follow is nearly rigid for precise aiming; ragdolls and steps are smoothed.
            float k = rag ? 7f : 30f;
            if (Target.Equipment.GunOut && _fov < 55f) k = 40f;
            _pivot.x = Mathf.Lerp(_pivot.x, want.x, 1f - Mathf.Exp(-k * dt)); _pivot.z = Mathf.Lerp(_pivot.z, want.z, 1f - Mathf.Exp(-k * dt));
            _pivot.y = Mathf.Lerp(_pivot.y, want.y, 1f - Mathf.Exp(-(rag ? 6f : 14f) * dt));
            if ((_pivot - want).sqrMagnitude > 36f) _pivot = want;

            Quaternion q = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 shoulder = _pivot + q * new Vector3(rag ? 0f : 0.62f, 0.32f, 0f);
            RaycastHit h;
            Vector3 toShoulder = shoulder - _pivot;
            if (Physics.SphereCast(_pivot, 0.18f, toShoulder.normalized, out h, toShoulder.magnitude, Layers.SolidMask, QueryTriggerInteraction.Ignore)) shoulder = _pivot + toShoulder.normalized * h.distance;
            float full = rag ? 5.6f : 4.4f, free = full;
            if (Physics.SphereCast(shoulder, 0.22f, q * Vector3.back, out h, full, Layers.SolidMask, QueryTriggerInteraction.Ignore)) free = Mathf.Max(0.5f, h.distance);
            _dist = free < _dist ? free : Mathf.Lerp(_dist, free, 1f - Mathf.Exp(-5f * dt));
            Vector3 jolt = Vector3.zero; float roll = 0f;
            if (_shake > 0f)
            {
                float s = _shake * _shake * ShakeScale, t = Time.unscaledTime * 27f;
                jolt = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * s * 0.55f; roll = (Mathf.PerlinNoise(t, t) - 0.5f) * s * 6f;
            }
            transform.position = shoulder + q * Vector3.back * _dist + q * jolt;
            transform.rotation = q * Quaternion.Euler(0f, 0f, roll);
            var bomber = Target.Equipment as BomberEquipment;
            float fov = Fov + (Target.Motor.Sprinting ? 5f : 0f) - (bomber != null ? bomber.Charge * 9f : 0f) - Target.Equipment.Pressure * (Target.Equipment.Gun.mode == GunMode.Pressure ? 16f : 0f);
            _fov = Mathf.Lerp(_fov, fov, 1f - Mathf.Exp(-9f * dt)); Cam.fieldOfView = _fov;
            UpdateAim(q);
        }

        void UpdateAim(Quaternion q)
        {
            Vector3 dir = q * Vector3.forward, from = transform.position;
            // Nothing between the camera and the character may steal the aim.
            from += dir * Mathf.Max(0f, Vector3.Dot(_pivot - from, dir) + 0.4f);
            int n = Physics.RaycastNonAlloc(from, dir, s_hits, 70f, Layers.WaterMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; int bi = -1;
            for (int i = 0; i < n; i++)
            {
                if (s_hits[i].distance >= best) continue;
                var tag = s_hits[i].collider.GetComponent<HitRegionTag>();
                if (tag != null && tag.owner == Target) continue;
                best = s_hits[i].distance; bi = i;
            }
            AimHasTarget = bi >= 0;
            AimPoint = bi >= 0 ? s_hits[bi].point : from + dir * 45f + Vector3.up * 3f;
            var hitTag = bi >= 0 ? s_hits[bi].collider.GetComponent<HitRegionTag>() : null;
            AimedAt = hitTag != null ? hitTag.owner : null;
        }
    }
}
