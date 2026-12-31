using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace SplashClash.Territory
{
    [Serializable]
    public sealed class TerritorySettings
    {
        public float cellSize = 0.25f;
        public int layers = 2;
        public int blockSize = 8;
        public int teams = 3;
        [Tooltip("Free height needed above a cell before it counts as paintable.")]
        public float clearance = 0.35f;
        [Tooltip("Seconds the bright just-painted highlight lasts.")]
        public float freshDuration = 0.55f;
    }

    /// <summary>
    /// Scene-side owner of a <see cref="TerritoryGrid"/>. Builds it by sampling <see cref="PaintableSurface"/> colliders and mirrors
    /// ownership into two small textures per layer (RGB = teams 0..2, A = freshness; then RGB = teams 3..5), published as global shader properties.
    /// Only changed cells are touched; there are no decals or per-splat objects.
    /// </summary>
    public sealed class TerritoryMap : MonoBehaviour
    {
        static readonly int IdRect = Shader.PropertyToID("_SCPaintRect");
        static readonly int[] IdTex = { Shader.PropertyToID("_SCPaintTex0"), Shader.PropertyToID("_SCPaintTex1") };
        static readonly int[] IdTexB = { Shader.PropertyToID("_SCPaintTexB0"), Shader.PropertyToID("_SCPaintTexB1") };

        public TerritoryGrid Grid { get; private set; }
        public TerritorySettings Settings { get; private set; }

        Texture2D[] _tex, _texB;
        byte[] _fresh;
        bool[] _inFresh;
        readonly List<int> _freshList = new List<int>(4096);
        bool[] _dirty, _dirtyB;
        float _freshAccum;

        public void Build(Bounds area, IReadOnlyList<PaintableSurface> surfaces, LayerMask blockers, TerritorySettings settings, Func<Vector3, bool> inside = null)
        {
            Settings = settings;
            int w = Mathf.CeilToInt(area.size.x / settings.cellSize), d = Mathf.CeilToInt(area.size.z / settings.cellSize);
            var origin = new Vector3(area.min.x, 0f, area.min.z);
            Grid = new TerritoryGrid(w, d, settings.layers, settings.cellSize, origin, settings.teams, settings.blockSize);
            Physics.SyncTransforms();
            var top = new Dictionary<int, float>();
            var hit = new RaycastHit();
            foreach (var s in surfaces)
            {
                var col = s.GetComponent<Collider>();
                Bounds b = col.bounds;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - origin.x) / settings.cellSize)), x1 = Mathf.Min(w - 1, Mathf.FloorToInt((b.max.x - origin.x) / settings.cellSize));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - origin.z) / settings.cellSize)), z1 = Mathf.Min(d - 1, Mathf.FloorToInt((b.max.z - origin.z) / settings.cellSize));
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        var from = new Vector3(origin.x + (x + 0.5f) * settings.cellSize, b.max.y + 0.5f, origin.z + (z + 0.5f) * settings.cellSize);
                        if (inside != null && !inside(from)) continue;
                        if (!col.Raycast(new Ray(from, Vector3.down), out hit, b.size.y + 1f) || hit.normal.y < s.minNormalY) continue;
                        int i = Grid.Index(x, z, s.layer);
                        float prev;
                        if (top.TryGetValue(i, out prev) && prev >= hit.point.y) continue;
                        top[i] = hit.point.y;
                    }
            }
            foreach (var kv in top)
            {
                int layerSize = w * d, l = kv.Key / layerSize, rest = kv.Key % layerSize, x = rest % w, z = rest / w;
                var p = new Vector3(origin.x + (x + 0.5f) * settings.cellSize, kv.Value, origin.z + (z + 0.5f) * settings.cellSize);
                if (Physics.CheckSphere(p + Vector3.up * settings.clearance, 0.1f, blockers, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, 0.56f, blockers, QueryTriggerInteraction.Ignore)) continue;
                Grid.SetPaintable(x, z, l, kv.Value);
            }
            _tex = new Texture2D[settings.layers]; _texB = new Texture2D[settings.layers];
            for (int l = 0; l < settings.layers; l++)
            {
                _tex[l] = new Texture2D(w, d, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Territory" + l };
                _texB[l] = new Texture2D(w, d, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "TerritoryB" + l };
            }
            _dirty = new bool[settings.layers]; _dirtyB = new bool[settings.layers];
            _fresh = new byte[w * d * settings.layers];
            _inFresh = new bool[_fresh.Length];
            Shader.SetGlobalVector(IdRect, new Vector4(origin.x, origin.z, 1f / (w * settings.cellSize), 1f / (d * settings.cellSize)));
            ResetTerritory();
        }

        public void ResetTerritory()
        {
            Grid.ResetOwnership();
            Array.Clear(_fresh, 0, _fresh.Length);
            Array.Clear(_inFresh, 0, _inFresh.Length);
            _freshList.Clear();
            for (int l = 0; l < _tex.Length; l++)
            {
                Wipe(_tex[l]); Wipe(_texB[l]);
                if (l < IdTex.Length) { Shader.SetGlobalTexture(IdTex[l], _tex[l]); Shader.SetGlobalTexture(IdTexB[l], _texB[l]); }
            }
        }

        static void Wipe(Texture2D t)
        {
            NativeArray<Color32> px = t.GetRawTextureData<Color32>();
            for (int i = 0; i < px.Length; i++) px[i] = default;
            t.Apply(false);
        }

        static uint NextSeed() { return (uint)UnityEngine.Random.Range(1, int.MaxValue); }

        public PaintResult Paint(in PaintStamp stamp, int team) { return Grid.Stamp(stamp, team); }

        /// <summary>Round splash with an irregular rim and a few thrown-off satellite spots.</summary>
        public PaintResult PaintSplash(Vector3 center, float radius, float strength, int team, int satellites = 0)
        {
            PaintResult r = Grid.Stamp(PaintStamp.Circle(center, radius, strength, 0.55f, NextSeed()), team);
            for (int i = 0; i < satellites; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, dist = radius * UnityEngine.Random.Range(1.05f, 1.4f);
                Vector3 c = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * dist;
                r += Grid.Stamp(PaintStamp.Circle(c, radius * UnityEngine.Random.Range(0.1f, 0.2f), strength, 0.3f, NextSeed()), team);
            }
            return r;
        }

        /// <summary>Directional streak along the ground, for sprays and slugs.</summary>
        public PaintResult PaintStreak(Vector3 from, Vector3 to, float radius, float strength, int team)
        {
            Vector3 d = to - from; d.y = 0f;
            var s = PaintStamp.Circle(from, radius, strength, 0.35f, NextSeed());
            s.direction = d; s.length = d.magnitude;
            s.verticalReach = Mathf.Max(0.7f, Mathf.Abs(to.y - from.y) + 0.4f);
            return Grid.Stamp(s, team);
        }

        /// <summary>Paints the first surface under a falling drip.</summary>
        public PaintResult PaintBelow(Vector3 p, float radius, float strength, int team, float maxDrop)
        {
            float h;
            if (Grid.LayerBelow(p, maxDrop, out h) < 0) return default;
            return Grid.Stamp(PaintStamp.Circle(new Vector3(p.x, h, p.z), radius, strength, 0.4f, NextSeed()), team);
        }

        /// <summary>A full splash on the first surface under a point in the air.</summary>
        public PaintResult PaintBelowSplash(Vector3 p, float radius, int team, float strength = 1f, float maxDrop = 4f)
        {
            float h;
            if (Grid.LayerBelow(p, maxDrop, out h) < 0) h = p.y;
            return PaintSplash(new Vector3(p.x, h, p.z), radius, strength, team, 4);
        }

        void LateUpdate() { if (Grid != null) SyncTextures(Time.deltaTime); }

        public void SyncTextures(float dt)
        {
            int layerSize = Grid.Width * Grid.Depth;
            var changed = Grid.Changed;
            for (int k = 0; k < changed.Count; k++)
            {
                int i = changed[k];
                if (Grid.Hold[i] > 0 && !_inFresh[i]) { _inFresh[i] = true; _freshList.Add(i); }
                _fresh[i] = 255;
                Write(i, layerSize);
            }
            Grid.ClearChanged();
            // The highlight fades at a fixed 20 Hz so large painted areas stay cheap.
            _freshAccum += dt;
            if (_freshAccum >= 0.05f)
            {
                int step = Mathf.Max(1, Mathf.RoundToInt(255f * _freshAccum / Mathf.Max(0.05f, Settings.freshDuration)));
                _freshAccum = 0f;
                for (int k = _freshList.Count - 1; k >= 0; k--)
                {
                    int i = _freshList[k];
                    _fresh[i] = (byte)Mathf.Max(0, _fresh[i] - step);
                    Write(i, layerSize);
                    if (_fresh[i] != 0) continue;
                    _inFresh[i] = false;
                    _freshList[k] = _freshList[_freshList.Count - 1];
                    _freshList.RemoveAt(_freshList.Count - 1);
                }
            }
            for (int l = 0; l < _tex.Length; l++) { if (_dirty[l]) { _tex[l].Apply(false); _dirty[l] = false; } if (_dirtyB[l]) { _texB[l].Apply(false); _dirtyB[l] = false; } }
        }

        void Write(int i, int layerSize)
        {
            int l = i / layerSize;
            NativeArray<Color32> px = _tex[l].GetRawTextureData<Color32>();
            byte o = Grid.Owner[i];
            // A held cell never drops below 170, so what the player sees always matches what is scored.
            byte v = (byte)(170 + Grid.Hold[i] / 3);
            px[i - l * layerSize] = new Color32(o == 1 ? v : (byte)0, o == 2 ? v : (byte)0, o == 3 ? v : (byte)0, _fresh[i]);
            _dirty[l] = true;
            if (Grid.Teams <= 3) return;
            var second = new Color32(o == 4 ? v : (byte)0, o == 5 ? v : (byte)0, o == 6 ? v : (byte)0, 0);
            NativeArray<Color32> pb = _texB[l].GetRawTextureData<Color32>();
            int k = i - l * layerSize; Color32 was = pb[k];
            if (was.r != second.r || was.g != second.g || was.b != second.b) { pb[k] = second; _dirtyB[l] = true; }
        }

        /// <summary>Compares every texel with the scored owner. Returns the number of mismatches.</summary>
        public int CountVisualMismatches()
        {
            SyncTextures(0f);
            int layerSize = Grid.Width * Grid.Depth, bad = 0;
            for (int i = 0; i < Grid.Owner.Length; i++)
            {
                Color32 c = _tex[i / layerSize].GetRawTextureData<Color32>()[i % layerSize];
                int shown = c.r > 127 ? 1 : c.g > 127 ? 2 : c.b > 127 ? 3 : 0;
                if (shown == 0) { Color32 e = _texB[i / layerSize].GetRawTextureData<Color32>()[i % layerSize]; shown = e.r > 127 ? 4 : e.g > 127 ? 5 : e.b > 127 ? 6 : 0; }
                if (shown != Grid.Owner[i]) bad++;
            }
            return bad;
        }

        void OnDestroy() { if (_tex != null) { foreach (var t in _tex) if (t) Destroy(t); foreach (var t in _texB) if (t) Destroy(t); } }
    }
}
