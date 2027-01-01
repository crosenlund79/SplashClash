using UnityEngine;

namespace SplashClash
{
    /// <summary>Leaf clusters painted once at start-up: red = light and shade, green = petal, alpha = cut-out.</summary>
    public static class LeafAtlas
    {
        public const int Broad = 0, Small = 1, Needle = 2, Flower = 3;
        const int Size = 256;
        static Texture2DArray s_tex;

        public static Texture2DArray Texture
        {
            get
            {
                if (s_tex) return s_tex;
                s_tex = new Texture2DArray(Size, Size, 4, TextureFormat.RGBA32, true, true) { name = "Leaf atlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
                for (int i = 0; i < 4; i++) s_tex.SetPixels32(Paint(i), i, 0);
                s_tex.Apply(true, true); return s_tex;
            }
        }

        static Color32[] Paint(int kind)
        {
            var px = new Color32[Size * Size]; for (int i = 0; i < px.Length; i++) px[i] = new Color32(120, 0, 0, 0);
            var rnd = new System.Random(5 + kind * 17); System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            if (kind == Flower)
            {
                // A round head of four-petalled florets.
                for (int i = 0; i < 95; i++)
                {
                    float r = Mathf.Sqrt((95 - i) / 95f) * 0.4f, a = i * 2.39996f, dome = 1f - r * r * 3.2f, tone = Mathf.Lerp(0.42f, 1f, dome) * R(0.84f, 1.05f); var c = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r); float turn = R(0f, 90f);
                    for (int p = 0; p < 4; p++) Leaf(px, c, turn + p * 90f, 0.062f, 0.05f, tone * R(0.93f, 1.05f), 255);
                    Leaf(px, c - new Vector2(0.007f, 0f), 0f, 0.014f, 0.014f, 1f, 90);
                }
                return px;
            }
            if (kind == Needle)
            {
                // Drooping twigs with needles on both sides.
                for (int t = 0; t < 13; t++)
                {
                    float a = -90f + (t - 6) * 13f + R(-4f, 4f); var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)); var o = new Vector2(0.5f + (t - 6) * 0.03f, 0.9f); float len = R(0.62f, 0.84f), tone = R(0.55f, 0.95f);
                    for (int n = 0; n < 34; n++) { float s = n / 33f; Vector2 c = o + d * len * s; foreach (float side in new[] { -1f, 1f }) Leaf(px, c, a + side * R(28f, 46f), R(0.085f, 0.12f) * (1.1f - s * 0.5f), 0.013f, tone * R(0.8f, 1.15f), 0); }
                }
                return px;
            }
            int count = kind == Broad ? 150 : 260; float size = kind == Broad ? 0.145f : 0.092f;
            for (int i = 0; i < count; i++)
            {
                // Leaves hang every which way; only the outline stays roughly round.
                float a = R(0f, 6.283f), r = Mathf.Sqrt(R(0f, 1f)) * (0.3f + 0.1f * Mathf.Sin(a * 3f + kind)); var c = new Vector2(0.5f + Mathf.Cos(a) * r, 0.5f + Mathf.Sin(a) * r);
                Leaf(px, c, R(0f, 360f), size * R(0.72f, 1f), size * R(0.42f, 0.55f), Mathf.Lerp(0.4f, 1f, i / (float)count) * R(0.8f, 1.1f), 0);
            }
            return px;
        }

        /// <summary>Pointed oval with a light midrib and one shaded half.</summary>
        static void Leaf(Color32[] px, Vector2 foot, float deg, float length, float width, float tone, byte petal)
        {
            float a = deg * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var s = new Vector2(-d.y, d.x); Vector2 tip = foot + d * length; float pad = width;
            int x0 = Mathf.Max(0, (int)((Mathf.Min(foot.x, tip.x) - pad) * Size)), x1 = Mathf.Min(Size - 1, (int)((Mathf.Max(foot.x, tip.x) + pad) * Size)), y0 = Mathf.Max(0, (int)((Mathf.Min(foot.y, tip.y) - pad) * Size)), y1 = Mathf.Min(Size - 1, (int)((Mathf.Max(foot.y, tip.y) + pad) * Size));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 q = new Vector2((x + 0.5f) / Size, (y + 0.5f) / Size) - foot; float t = Vector2.Dot(q, d) / length, u = Vector2.Dot(q, s); if (t < 0f || t > 1f) continue;
                    float half = width * 0.5f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, petal > 0 ? 1.1f : 0.72f)), petal > 0 ? 0.55f : 0.8f); if (Mathf.Abs(u) > half) continue;
                    float shade = tone * (u > 0f ? 1f : 0.84f) * Mathf.Lerp(0.82f, 1.06f, t); if (petal == 0 && Mathf.Abs(u) < width * 0.035f) shade *= 1.18f; if (Mathf.Abs(u) > half * 0.88f) shade *= 0.8f;
                    px[y * Size + x] = new Color32((byte)Mathf.Clamp(shade * 215f, 0f, 255f), petal, 0, 255);
                }
        }
    }
}
