using UnityEngine;

namespace SplashClash
{
    /// <summary>The clear supply hose between the tank on the back and whatever is being fired. Hangs in a loose curve and follows both ends.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class HoseLine : MonoBehaviour
    {
        const int Steps = 11, Sides = 6; const float Radius = 0.0135f;
        static readonly Vector3[] s_v = new Vector3[(Steps + 1) * (Sides + 1)], s_n = new Vector3[(Steps + 1) * (Sides + 1)]; static int[] s_t; static Color[] s_c;
        CharacterRig _rig; Mesh _mesh; MeshRenderer _renderer; bool _on = true;

        public void Init(CharacterRig rig)
        {
            _rig = rig; _mesh = new Mesh { name = "Hose" }; _mesh.MarkDynamic(); gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _renderer = gameObject.AddComponent<MeshRenderer>(); _renderer.sharedMaterial = MaterialLibrary.Toy;
            if (s_t == null)
            {
                s_t = new int[Steps * Sides * 6]; s_c = new Color[s_v.Length]; int k = 0; Color c = Color.Lerp(Palette.Sky, Color.white, 0.35f).linear; c.a = 0.85f;
                for (int i = 0; i < s_c.Length; i++) s_c[i] = c;
                for (int j = 0; j < Steps; j++) for (int i = 0; i < Sides; i++) { int a = j * (Sides + 1) + i, b = a + Sides + 1; s_t[k++] = a; s_t[k++] = a + 1; s_t[k++] = b + 1; s_t[k++] = a; s_t[k++] = b + 1; s_t[k++] = b; }
            }
            _mesh.vertices = s_v; _mesh.normals = s_n; _mesh.colors = s_c; _mesh.SetUVs(0, new Vector4[s_v.Length]); _mesh.triangles = s_t; _mesh.bounds = new Bounds(new Vector3(0f, 0f, 0.1f), Vector3.one * 2f);
        }

        void LateUpdate()
        {
            if (World.Headless) return;
            Transform from, to; bool on = _rig.HoseEnds(out from, out to) && to.gameObject.activeInHierarchy;
            if (on != _on) { _on = on; if (!on) _mesh.Clear(); else { _mesh.vertices = s_v; _mesh.normals = s_n; _mesh.colors = s_c; _mesh.SetUVs(0, new Vector4[s_v.Length]); _mesh.triangles = s_t; } }
            if (!on || !_renderer.enabled) return;
            Vector3 a = transform.InverseTransformPoint(from.position), d = transform.InverseTransformPoint(to.position), down = transform.InverseTransformDirection(Vector3.down), back = transform.InverseTransformDirection(-to.forward);
            // Out of the tank sideways, round the hip, up into the back of the gun.
            float span = Vector3.Distance(a, d), sag = Mathf.Clamp(0.78f - span, 0.06f, 0.3f); Vector3 b = a + new Vector3(0.17f, 0f, -0.02f) + down * sag, c = d + back * 0.16f + down * (sag * 0.9f); Vector3 up = Vector3.forward; int n = 0;
            for (int j = 0; j <= Steps; j++)
            {
                float t = j / (float)Steps, q = 1f - t; Vector3 p = q * q * q * a + 3f * q * q * t * b + 3f * q * t * t * c + t * t * t * d, dir = (q * q * (b - a) + 2f * q * t * (c - b) + t * t * (d - c)).normalized;
                Vector3 side = Vector3.Cross(up, dir).normalized; up = Vector3.Cross(dir, side);
                for (int i = 0; i <= Sides; i++) { float w = i * Mathf.PI * 2f / Sides; Vector3 o = side * Mathf.Cos(w) + up * Mathf.Sin(w); s_v[n] = p + o * Radius; s_n[n++] = o; }
            }
            _mesh.vertices = s_v; _mesh.normals = s_n;
        }

        void OnDestroy() { if (_mesh) Destroy(_mesh); }
    }
}
