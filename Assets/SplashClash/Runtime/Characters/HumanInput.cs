using UnityEngine;
using UnityEngine.InputSystem;

namespace SplashClash
{
    /// <summary>Keyboard and mouse to <see cref="ParticipantCommand"/>.</summary>
    public sealed class HumanInput : ICommandSource
    {
        readonly PlayerCamera _cam;
        public bool Enabled = true;
        int _size = 1;
        float _scroll;

        public HumanInput(PlayerCamera cam) { _cam = cam; }

        public void Fill(Participant self, ref ParticipantCommand cmd, float dt)
        {
            cmd.aimPoint = _cam.AimPoint; cmd.aimHasTarget = _cam.AimHasTarget;
            var k = Keyboard.current; var m = Mouse.current;
            if (!Enabled || k == null || m == null) return;
            Vector2 mv = Vector2.zero;
            if (k.wKey.isPressed) mv.y += 1f; if (k.sKey.isPressed) mv.y -= 1f;
            if (k.dKey.isPressed) mv.x += 1f; if (k.aKey.isPressed) mv.x -= 1f;
            cmd.move = Quaternion.Euler(0f, _cam.Yaw, 0f) * Vector3.ClampMagnitude(new Vector3(mv.x, 0f, mv.y), 1f);
            cmd.sprint = k.leftShiftKey.isPressed; cmd.jump = k.spaceKey.isPressed;
            cmd.primary = m.leftButton.isPressed; cmd.secondary = m.rightButton.isPressed;
            cmd.interact = k.eKey.isPressed; cmd.ability = k.qKey.isPressed; cmd.cancel = k.xKey.isPressed; cmd.reload = k.rKey.isPressed;
            var e = self.Equipment;
            if (k.fKey.wasPressedThisFrame || k.digit5Key.wasPressedThisFrame) cmd.slot = e.GunOut ? 0 : 1;
            var b = self.Equipment as BomberEquipment;
            if (b == null)
            {
                if (k.digit1Key.wasPressedThisFrame) cmd.slot = 0; else if (k.digit2Key.wasPressedThisFrame) cmd.slot = 1;
                float turn = m.scroll.ReadValue().y;
                if (Mathf.Abs(turn) > 0.01f && Time.unscaledTime - _scroll > 0.25f) { _scroll = Time.unscaledTime; cmd.slot = e.GunOut ? 0 : 1; }
                return;
            }
            _size = (int)b.Size;
            if (k.digit5Key.wasPressedThisFrame) cmd.slot = 1;
            if (k.digit1Key.wasPressedThisFrame) cmd.selectSize = 0;
            else if (k.digit2Key.wasPressedThisFrame) cmd.selectSize = 1;
            else if (k.digit3Key.wasPressedThisFrame) cmd.selectSize = 2;
            else if (k.digit4Key.wasPressedThisFrame) cmd.selectSize = 3;
            float s = m.scroll.ReadValue().y;
            if (Mathf.Abs(s) > 0.01f && Time.unscaledTime - _scroll > 0.08f) { _scroll = Time.unscaledTime; cmd.selectSize = (_size + (s > 0f ? 1 : 3)) % 4; }
            if (cmd.selectSize >= 0) cmd.slot = 0;
        }
    }
}
