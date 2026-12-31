using UnityEngine;

namespace SplashClash
{
    /// <summary>Dotted arc and landing ring for the local Bomber, integrated with the same step the projectile uses.</summary>
    public sealed class TrajectoryPreview : MonoBehaviour
    {
        public GameApp App;
        Mesh _dot, _ring; MaterialPropertyBlock _mpb;
        readonly Matrix4x4[] _m = new Matrix4x4[40]; readonly Vector4[] _c = new Vector4[40]; readonly Matrix4x4[] _one = new Matrix4x4[1]; readonly Vector4[] _oneC = new Vector4[40];
        float _spin;

        void Awake()
        {
            _dot = new MeshKit().Ball(Vector3.zero, Vector3.one * 2f, Color.white, 1f, Pattern.Plain, null, 8).Build("Dot");
            var k = new MeshKit(); for (int i = 0; i < 8; i++) k.Torus(Vector3.zero, 1f, 0.03f, Color.white, 1f, Pattern.Plain, null, i * 45f, i * 45f + 28f, 6);
            _ring = k.Build("Landing ring"); _mpb = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            var me = World.Match != null ? World.Match.Human : null;
            if (me == null || World.Headless || !me.CanAct || App.Ui.Current != GameUi.Screen.Hud || !World.Match.AllowInput) return;
            var b = me.Equipment as BomberEquipment;
            if (b == null || (!b.Charging && !b.Ready)) return;
            float charge = b.Charging ? b.Charge : b.Balloon.quickThrowCharge;
            Vector3 p = b.PreviewOrigin, v = b.LaunchVelocity(p, charge), n = Vector3.up; float r = b.Balloon.visualRadius * 0.8f;
            Color col = Color.Lerp(Palette.Team[me.Team], Palette.Sunny, b.Charging ? charge : 0f).linear;
            int count = 0; bool hit = false; _spin += Time.deltaTime * 60f;
            const float step = 0.045f;
            for (int i = 0; i < 80 && !hit; i++)
            {
                Vector3 q = p; Ballistics.Step(ref p, ref v, b.Balloon.gravityScale, step);
                Vector3 d = p - q; RaycastHit h;
                if (Physics.SphereCast(q, r, d.normalized, out h, d.magnitude, Layers.SolidMask, QueryTriggerInteraction.Ignore) && h.distance > 0f) { p = h.point; n = h.normal; hit = true; }
                if (b.Charging && i % 2 == 1 && count < 40) { float s = Mathf.Lerp(0.035f, 0.075f, charge) * (1f + 0.25f * Mathf.Sin(Time.time * 12f - i * 0.6f)); _m[count] = Matrix4x4.TRS(p, Quaternion.identity, Vector3.one * s); _c[count++] = Color.Lerp(Color.white, col, 0.4f); }
                if (p.y < -1f) break;
            }
            var rp = new RenderParams(MaterialLibrary.Water) { matProps = _mpb, worldBounds = new Bounds(Vector3.zero, Vector3.one * 200f) };
            if (count > 0) { _mpb.SetVectorArray("_Color", _c); Graphics.RenderMeshInstanced(rp, _dot, 0, _m, count); }
            if (!hit) return;
            float rad = b.Balloon.splashRadius * (b.Charging ? 1f : 0.35f);
            _one[0] = Matrix4x4.TRS(p + n * 0.07f, Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, _spin, 0f), new Vector3(rad, 1f, rad));
            for (int i = 0; i < 40; i++) _oneC[i] = b.Charging ? Color.Lerp(Color.white, col, 0.5f) : Color.white;
            _mpb.SetVectorArray("_Color", _oneC); Graphics.RenderMeshInstanced(rp, _ring, 0, _one, 1);
        }
    }
}
