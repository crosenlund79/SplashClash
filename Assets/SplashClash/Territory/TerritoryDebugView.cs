using UnityEngine;

namespace SplashClash.Territory
{
    /// <summary>Developer overlay: ownership cells, paintable mask or AI blocks drawn as a map, with verified totals.</summary>
    public sealed class TerritoryDebugView : MonoBehaviour
    {
        public enum Mode { Off, Ownership, PaintableMask, Hold, Blocks }
        public Mode mode;
        public TerritoryMap map;
        public Color[] teamColors = { Color.cyan, new Color(1f, 0.6f, 0.1f), new Color(0.9f, 0.1f, 0.4f) };
        Texture2D[] _view;
        float _next;
        int[] _recount;
        bool _verified;

        void Update()
        {
            if (mode == Mode.Off || map == null || map.Grid == null || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            var g = map.Grid;
            if (_view == null || _view[0].width != g.Width)
            {
                _view = new Texture2D[g.Layers];
                for (int l = 0; l < g.Layers; l++) _view[l] = new Texture2D(g.Width, g.Depth, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                _recount = new int[g.Teams + 1];
            }
            _verified = g.Verify(_recount);
            for (int l = 0; l < g.Layers; l++)
            {
                var px = _view[l].GetRawTextureData<Color32>();
                for (int z = 0; z < g.Depth; z++)
                    for (int x = 0; x < g.Width; x++)
                        px[z * g.Width + x] = Pixel(g, x, z, l);
                _view[l].Apply(false);
            }
        }

        Color32 Pixel(TerritoryGrid g, int x, int z, int l)
        {
            int i = g.Index(x, z, l);
            if (!g.Paintable[i]) return new Color32(20, 20, 26, 210);
            int o = g.Owner[i];
            switch (mode)
            {
                case Mode.PaintableMask: return Color.Lerp(new Color(0.3f, 0.9f, 0.4f), Color.white, g.Height[i] / 3f);
                case Mode.Hold: return o == 0 ? new Color32(70, 70, 80, 255) : (Color32)Color.Lerp(Color.black, teamColors[o - 1], g.Hold[i] / 255f);
                case Mode.Blocks:
                    if (x % g.BlockSize == 0 || z % g.BlockSize == 0) return new Color32(10, 10, 14, 255);
                    int best = 0, bestCount = -1;
                    for (int k = 0; k <= g.Teams; k++) { int c = g.BlockCount(x / g.BlockSize, z / g.BlockSize, l, k); if (c > bestCount) { bestCount = c; best = k; } }
                    return best == 0 ? new Color32(110, 110, 120, 255) : (Color32)teamColors[best - 1];
                default: return o == 0 ? new Color32(110, 110, 120, 255) : (Color32)teamColors[o - 1];
            }
        }

        void OnGUI()
        {
            if (mode == Mode.Off || _view == null || map == null || map.Grid == null) return;
            var g = map.Grid;
            float size = Mathf.Min(300f, Screen.height * 0.32f), y = Screen.height - size - 60f;
            for (int l = 0; l < g.Layers; l++)
            {
                var r = new Rect(12f + l * (size + 8f), y, size, size);
                GUI.DrawTexture(r, _view[l]);
                GUI.Label(new Rect(r.x + 4f, r.y + 2f, size, 20f), (l == 0 ? "Ground" : "Elevated") + " - " + mode);
            }
            string t = "Cells " + g.PaintableCount + "  neutral " + g.NeutralCount;
            for (int i = 0; i < g.Teams; i++) t += "  T" + (i + 1) + " " + g.CountOf(i + 1) + " (" + (g.ShareOfTeam(i) * 100f).ToString("0.0") + "%)";
            GUI.Label(new Rect(12f, y + size + 4f, 900f, 22f), t + (_verified ? "  recount OK" : "  RECOUNT MISMATCH"));
        }
    }
}
