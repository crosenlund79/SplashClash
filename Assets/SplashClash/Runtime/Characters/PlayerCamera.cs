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

        /// <summary>Something solid stands between the nozzle and the crosshair; the shot would end at this point.</summary>
        public bool Blocked { get; private set; }
        public Vector3 BlockedPoint { get; private set; }

        float _aim, _aimHold, _blockWait;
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

        Vector3 Pivot() { return Target.Ragdoll.Active ? Target.Ragdoll.PelvisPosition + Vector3.up * 0.75f : Target.transform.position + Vector3.up * 1.66f; }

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

            // Closer over the shoulder while shooting or charging, wider while running: aim when it counts, overview when it does not.
            var eq = Target.Equipment; var bomber = eq as BomberEquipment;
            bool busy = !rag && (eq.Firing || eq.Pressure > 0f || bomber != null && bomber.Charging) && !Target.Motor.Sprinting;
            _aimHold = busy ? 0.7f : _aimHold - dt; _aim = Mathf.MoveTowards(_aim, _aimHold > 0f && !rag ? 1f : 0f, dt * (busy ? 5f : 2.4f));
            float aim = _aim * _aim * (3f - 2f * _aim);
            Quaternion q = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 shoulder = _pivot + q * new Vector3(rag ? 0f : Mathf.Lerp(0.62f, 0.68f, aim), Mathf.Lerp(0.3f, 0.2f, aim), 0f);
            RaycastHit h;
            Vector3 toShoulder = shoulder - _pivot;
            if (Physics.SphereCast(_pivot, 0.18f, toShoulder.normalized, out h, toShoulder.magnitude, Layers.SolidMask, QueryTriggerInteraction.Ignore)) shoulder = _pivot + toShoulder.normalized * h.distance;
            float full = rag ? 5.4f : Mathf.Lerp(4.15f, 3.05f, aim) + (Target.Motor.Sprinting ? 0.35f : 0f), free = full;
            if (Physics.SphereCast(shoulder, 0.22f, q * Vector3.back, out h, full, Layers.SolidMask, QueryTriggerInteraction.Ignore)) free = Mathf.Max(0.5f, h.distance);
            _dist = free < _dist ? free : Mathf.Lerp(_dist, free, 1f - Mathf.Exp(-9f * dt));
            Vector3 jolt = Vector3.zero; float roll = 0f;
            if (_shake > 0f)
            {
                float s = _shake * _shake * ShakeScale, t = Time.unscaledTime * 27f;
                jolt = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * s * 0.55f; roll = (Mathf.PerlinNoise(t, t) - 0.5f) * s * 6f;
            }
            transform.position = shoulder + q * Vector3.back * _dist + q * jolt;
            transform.rotation = q * Quaternion.Euler(0f, 0f, roll);
            float fov = Fov + (Target.Motor.Sprinting ? 5f : 0f) - 4f * aim - (bomber != null ? bomber.Charge * 9f : 0f) - Target.Equipment.Pressure * (Target.Equipment.Gun.mode == GunMode.Pressure ? 16f : 0f);
            _fov = Mathf.Lerp(_fov, fov, 1f - Mathf.Exp(-9f * dt)); Cam.fieldOfView = _fov;
            UpdateAim(q);
        }

        /// <summary>Follows the real flight path of the next shot until it meets something solid.</summary>
        void Trace()
        {
            _blockWait -= Time.unscaledDeltaTime; if (_blockWait > 0f) return; _blockWait = 0.05f;
            Blocked = false; if (!Target.CanAct) return;
            Vector3 p, v; float speed, g; Target.Equipment.Shot(out p, out speed, out g);
            if (!Ballistics.Solve(p, AimPoint, speed, g, out v)) return;
            float left = Ballistics.FlightTime(p, AimPoint, v);
            for (int i = 0; i < 24 && left > 0f; i++)
            {
                Vector3 a = p; float step = Mathf.Min(left, 0.05f); Ballistics.Step(ref p, ref v, g, step); left -= step; RaycastHit h;
                if (!Physics.Linecast(a, p, out h, Layers.SolidMask, QueryTriggerInteraction.Ignore)) continue;
                var wt = h.collider.GetComponentInParent<IWaterTarget>(); if (wt != null && wt.PassThrough(Target.Team)) continue;
                Blocked = (h.point - AimPoint).sqrMagnitude > 0.5f; BlockedPoint = h.point; return;
            }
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
            Trace();
        }
    }
}
