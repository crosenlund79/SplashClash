using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>Lawn blades in square patches. Only patches near the camera are drawn; the shader fades the edge.</summary>
    public sealed class GrassField : MonoBehaviour
    {
        /// <summary>View distance in metres; 0 switches the blades off.</summary>
        public static float Range = 20f;
        const float Patch = 5f;
        readonly List<Renderer> _patches = new List<Renderer>(); readonly List<Vector3> _mid = new List<Vector3>();
        Material _mat;

        public static void Plant(Transform parent, float radius, float perSquareMetre, Color lawn, System.Func<Vector3, bool> grows)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var go = new GameObject("Lawn blades"); go.transform.SetParent(parent, false); var f = go.AddComponent<GrassField>(); f._mat = MaterialLibrary.NewGrass(); f._mat.SetColor("_Color", lawn);
            var rnd = new System.Random(12); System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a); int n = Mathf.CeilToInt(radius / Patch), tufts = Mathf.RoundToInt(perSquareMetre * Patch * Patch / 3f);
            for (int z = -n; z < n; z++)
                for (int x = -n; x < n; x++)
                {
                    var k = new MeshKit(); var o = new Vector3(x * Patch, 0f, z * Patch);
                    for (int i = 0; i < tufts; i++)
                    {
                        // Small tufts of three blades; slow noise makes the mowing uneven.
                        Vector3 p = o + new Vector3(R(0f, Patch), 0f, R(0f, Patch)); if (!grows(p)) continue; float tall = Mathf.Lerp(0.085f, 0.175f, Mathf.PerlinNoise(p.x * 0.45f + 50f, p.z * 0.45f + 50f)), yaw = R(0f, 360f);
                        for (int b = 0; b < 3; b++) k.Blade(p + new Vector3(R(-0.05f, 0.05f), 0f, R(-0.05f, 0.05f)), tall * R(0.7f, 1.25f), R(0.02f, 0.036f), yaw + b * 120f + R(-30f, 30f), R(0.02f, 0.075f), R(0.66f, 1.2f));
                    }
                    if (k.VertexCount == 0) continue;
                    f._patches.Add(k.Spawn("Blades", go.transform, f._mat, false).GetComponent<Renderer>()); f._mid.Add(o + new Vector3(Patch * 0.5f, 0f, Patch * 0.5f));
                }
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (!cam) return; Vector3 c = cam.transform.position; float r = Range + Patch * 0.75f; r *= r;
            for (int i = 0; i < _patches.Count; i++) { bool on = Range > 0f && (_mid[i] - c).sqrMagnitude < r; if (_patches[i].enabled != on) _patches[i].enabled = on; }
        }

        void OnDestroy() { if (_mat) Destroy(_mat); foreach (var p in _patches) if (p) { var m = p.GetComponent<MeshFilter>(); if (m) Destroy(m.sharedMesh); } }
    }
}
