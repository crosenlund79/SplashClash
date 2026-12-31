using UnityEngine;

namespace SplashClash
{
    /// <summary>Kinematic third-person movement on a CharacterController, plus shoves from hits.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour
    {
        const float Gravity = 23f, CoyoteTime = 0.1f, JumpBuffer = 0.12f;
        public CharacterController Controller { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool Grounded { get; private set; } = true;
        public bool Sprinting { get; private set; }
        public Vector3 LastSafePosition { get; private set; }
        /// <summary>Raised with the fall speed.</summary>
        public System.Action<float> Landed;
        public System.Action Jumped, Stepped;

        Vector3 _planar, _push;
        float _vertical, _coyote, _jumpBuffer, _stepDistance, _safeTimer;
        bool _jumpHeld;

        void Awake()
        {
            Controller = GetComponent<CharacterController>();
            Controller.radius = 0.34f; Controller.height = 1.65f; Controller.center = new Vector3(0f, 0.86f, 0f);
            Controller.slopeLimit = 50f; Controller.stepOffset = 0.38f; Controller.skinWidth = 0.04f; Controller.minMoveDistance = 0f;
            gameObject.layer = Layers.Character;
        }

        /// <summary>Kicks loose toys along instead of being blocked by them.</summary>
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic || hit.gameObject.layer != Layers.Prop) return;
            Vector3 d = hit.moveDirection; d.y = 0f;
            Vector3 want = d * (new Vector3(_planar.x, 0f, _planar.z).magnitude + 1.5f) + Vector3.up * 1.2f;
            rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, want, 0.6f);
        }

        public void Teleport(Vector3 p, float yaw)
        {
            Controller.enabled = false;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
            _planar = _push = Vector3.zero; _vertical = 0f; Velocity = Vector3.zero; Grounded = true;
            LastSafePosition = p;
        }

        public void AddPush(Vector3 v)
        {
            _push += new Vector3(v.x, 0f, v.z);
            _push = Vector3.ClampMagnitude(_push, 14f);
            if (v.y > 1.5f) { _vertical = Mathf.Max(_vertical, v.y); Grounded = false; _coyote = 0f; }
        }

        public void SetVelocity(Vector3 v) { _planar = new Vector3(v.x, 0f, v.z); _vertical = v.y; }

        public void Tick(in ParticipantCommand cmd, ClassDefinition cls, float speedScale, float dt)
        {
            if (!Controller.enabled || dt <= 0f) return;
            Sprinting = cmd.sprint && cmd.move.sqrMagnitude > 0.1f && speedScale > 0.8f;
            Vector3 want = Vector3.ClampMagnitude(new Vector3(cmd.move.x, 0f, cmd.move.z), 1f) * (cls.moveSpeed * speedScale * (Sprinting ? cls.sprintMultiplier : 1f));
            float accel = cls.acceleration * (Grounded ? (want.sqrMagnitude < 0.01f ? 1.15f : 1f) : cls.airControl);
            _planar = Vector3.MoveTowards(_planar, want, accel * dt);
            _push = Vector3.MoveTowards(_push, Vector3.zero, (Grounded ? 22f : 5f) * dt);

            _coyote = Grounded ? CoyoteTime : _coyote - dt;
            if (cmd.jump && !_jumpHeld) _jumpBuffer = JumpBuffer; else _jumpBuffer -= dt;
            _jumpHeld = cmd.jump;
            if (_jumpBuffer > 0f && _coyote > 0f && speedScale > 0.3f)
            {
                _vertical = cls.jumpSpeed; _coyote = 0f; _jumpBuffer = 0f; Grounded = false;
                if (Jumped != null) Jumped();
            }
            else if (Grounded && _vertical <= 0f) _vertical = -6f;
            else _vertical -= Gravity * (_vertical > 0f && !cmd.jump ? 1.5f : 1f) * dt;

            Vector3 before = transform.position;
            bool was = Grounded; float fall = _vertical;
            CollisionFlags f = Controller.Move((_planar + _push + Vector3.up * _vertical) * dt);
            Grounded = (f & CollisionFlags.Below) != 0;
            if ((f & CollisionFlags.Above) != 0 && _vertical > 0f) _vertical = 0f;
            if (was && !Grounded && _vertical < 0f) _vertical = Mathf.Max(_vertical, -1f);
            if (!was && Grounded && fall < -3f && Landed != null) Landed(-fall);
            Velocity = (transform.position - before) / dt;

            float flat = new Vector2(Velocity.x, Velocity.z).magnitude;
            if (Grounded && flat > 1f)
            {
                _stepDistance += flat * dt;
                if (_stepDistance > 1.45f) { _stepDistance = 0f; if (Stepped != null) Stepped(); }
            }
            _safeTimer -= dt;
            if (Grounded && _safeTimer <= 0f) { LastSafePosition = transform.position; _safeTimer = 0.5f; }
        }
    }
}
