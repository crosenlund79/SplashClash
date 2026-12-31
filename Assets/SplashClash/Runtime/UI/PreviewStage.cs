using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SplashClash
{
    /// <summary>Three little studios far below the arena that render the class cards live.</summary>
    public sealed class PreviewStage : MonoBehaviour
    {
        readonly RenderTexture[] _rt = new RenderTexture[3]; readonly Camera[] _cam = new Camera[3]; readonly CharacterAnimator[] _anim = new CharacterAnimator[3]; readonly Transform[] _root = new Transform[3]; readonly CharacterRig[] _rig = new CharacterRig[3];
        Transform _held; int _pick = 1; float _t; readonly float[] _hop = new float[3]; bool _ready;

        public void Init()
        {
            for (int i = 0; i < 3; i++)
            {
                _rt[i] = new RenderTexture(560, 440, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Class " + i };
                _root[i] = new GameObject("Model " + (ClassId)i).transform; _root[i].SetParent(transform, false); _root[i].position = new Vector3(i * 12f, -60f, 0f); _root[i].rotation = Quaternion.Euler(0f, 180f - 24f, 0f);
                _rig[i] = CharacterRig.Create(_root[i], null, (ClassId)i, i, i * 2 + 1);
                foreach (var c in _rig[i].GetComponentsInChildren<Collider>()) c.enabled = false;
                _anim[i] = new CharacterAnimator(_rig[i], _root[i]) { Bomber = i == 1, Grounded = true };
                if (i == 1) { _held = BalloonVisuals.Create(BalloonSize.XXL, 1, _rig[i].transform).transform; _anim[i].Held = _held; _anim[i].HeldRadius = 0.44f; }
                new MeshKit().Cylinder(new Vector3(0f, -0.06f, 0f), 0.85f, 0.12f, Palette.White, 0.7f, Pattern.Plain, null, -1f, 40).Torus(Vector3.zero, 0.85f, 0.05f, Palette.Team[i], 0.8f, Pattern.Plain, null, 0, 360, 40).Spawn("Plinth", _root[i], MaterialLibrary.Toy);
                var go = new GameObject("Camera"); go.transform.SetParent(transform, false); go.transform.position = _root[i].position + new Vector3(0f, i == 1 ? 1.35f : 1.1f, i == 1 ? -4.6f : -4.0f); go.transform.rotation = Quaternion.Euler(4f, 0f, 0f);
                var cam = go.AddComponent<Camera>(); cam.targetTexture = _rt[i]; cam.fieldOfView = 34f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.TeamLight[i]; cam.nearClipPlane = 0.1f; cam.farClipPlane = 9f;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = false; _cam[i] = cam;
            }
            _ready = true; SetActive(false);
        }

        public RenderTexture Texture(int i) { return _rt[i]; }
        public void SetActive(bool on) { if (!_ready) return; for (int i = 0; i < 3; i++) { _cam[i].enabled = on; _root[i].gameObject.SetActive(on); } enabled = on; }
        public void Pick(int i) { if (_pick != i) _hop[i] = 0.6f; _pick = i; }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime; _t += dt;
            for (int i = 0; i < 3; i++)
            {
                _hop[i] = Mathf.Max(0f, _hop[i] - dt);
                _root[i].rotation = Quaternion.Slerp(_root[i].rotation, Quaternion.Euler(0f, 180f - 24f + (i == _pick ? Mathf.Sin(_t * 1.3f) * 28f : 0f), 0f), 1f - Mathf.Exp(-5f * dt));
                _anim[i].AimPitch = -4f; _anim[i].LocalVelocity = i == _pick && _hop[i] > 0f ? Vector3.forward * 5f : Vector3.zero;
                if (_hop[i] > 0.55f) _anim[i].Jump();
                _anim[i].Tick(dt);
            }
        }

        void OnDestroy() { foreach (var r in _rt) if (r) r.Release(); }
    }
}
