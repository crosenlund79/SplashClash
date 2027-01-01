using UnityEngine;

namespace SplashClash
{
    /// <summary>Everything that grows, plus garden furniture shared by the arenas.</summary>
    public abstract partial class ArenaBuilder
    {
        /// <summary>Leaf cards of the current sector and of everything beyond the fence.</summary>
        protected MeshKit _leaves, _farLeaves;

        /// <summary>Where lawn blades grow, in sector space (angle between -60 and 60 degrees). Paths, pads and floors stay bare.</summary>
        protected virtual bool Lawn(Vector3 p) { return true; }

        protected void PlantLawn(Color lawn)
        {
            GrassField.Plant(_root, Radius, 110f, lawn, w =>
            {
                float r = new Vector2(w.x, w.z).magnitude; if (r > Radius + 0.3f) return false;
                float a = Mathf.Repeat(Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg + 60f, 120f) - 60f; return Lawn(Polar(a, r));
            });
        }

        protected static bool Near(Vector3 p, Vector3 at, float r) { return (p - at).sqrMagnitude < r * r; }
        protected static bool NearFlank(Vector3 p, float dist, float r) { return Near(p, Polar(60f, dist), r) || Near(p, Polar(-60f, dist), r); }

        protected void SpawnOutside()
        {
            _outside.Spawn("Surroundings", _root, MaterialLibrary.Toy);
            if (_farLeaves != null && _farLeaves.VertexCount > 0) _farLeaves.Spawn("Far leaves", _root, MaterialLibrary.Foliage);
        }

        protected MeshKit LeavesFor(MeshKit k) { if (k != _outside) return _leaves; return _farLeaves ?? (_farLeaves = new MeshKit()); }

        static float Rnd(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }
        static Color Deep(Color c) { return Color.Lerp(c, new Color(0.08f, 0.14f, 0.05f), 0.55f); }

        /// <summary>One soft mass of leaves around a dark core, so the sky never shows through the middle.</summary>
        protected void Tuft(MeshKit k, Vector3 at, Vector3 size, float leaf, Color c, int kind, System.Random rnd, float dense = 1f)
        {
            k.Ball(at, size * 0.8f, Deep(c), 0f, Pattern.Foliage, null, 8);
            float area = Mathf.PI * (size.x * size.y + size.y * size.z + size.z * size.x) / 3f; LeavesFor(k).Leaves(at, size, Mathf.Clamp(Mathf.RoundToInt(area / (leaf * leaf) * 1.5f * dense), 8, 260), leaf, c, kind, rnd);
        }

        /// <summary>Leafy hiding place: people and water pass, bots cannot see through it.</summary>
        protected void Bush(Vector3 at, float size, int seed)
        {
            var rnd = new System.Random(90 + seed * 7); Color c = Color.Lerp(Palette.Leaf, Palette.HedgeLight, (seed % 3) * 0.4f);
            Tuft(_toy, at + Vector3.up * size * 0.52f, new Vector3(1.5f, 1.15f, 1.5f) * size, 0.42f, c, LeafAtlas.Broad, rnd);
            for (int i = 0; i < 4; i++) { Vector3 o = Quaternion.Euler(0f, i * 90f + seed * 23f, 0f) * Vector3.forward * size * 0.55f; Tuft(_toy, at + o + Vector3.up * size * 0.36f, new Vector3(0.95f, 0.8f, 0.95f) * size * Rnd(rnd, 0.9f, 1.15f), 0.4f, Color.Lerp(c, Palette.Hedge, 0.35f * (i & 1)), LeafAtlas.Broad, rnd); }
            if (seed % 3 == 0) Blooms(_toy, at + Vector3.up * size * 0.5f, new Vector3(1.7f, 1.2f, 1.7f) * size, 7, Palette.Bloom[seed / 3 % 3], rnd);
            var b = Solid("Bush", at + Vector3.up * size * 0.5f, Quaternion.identity, Layers.Bush).AddComponent<SphereCollider>(); b.radius = size * 0.85f;
            _arena.Bushes.Add(W(at));
        }

        /// <summary>Hydrangea heads sitting on the outside of a bush.</summary>
        protected void Blooms(MeshKit k, Vector3 at, Vector3 size, int count, Color c, System.Random rnd)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Quaternion.Euler(-Rnd(rnd, 2f, 62f), i * 137.5f, 0f) * Vector3.forward, p = at + Vector3.Scale(d, size * 0.5f); float s = Rnd(rnd, 0.24f, 0.33f); Color t = Color.Lerp(c, Palette.White, Rnd(rnd, 0f, 0.25f));
                k.Ball(p, Vector3.one * s * 0.72f, Color.Lerp(t, Palette.Hedge, 0.3f), 0f, Pattern.Plain, null, 8); LeavesFor(k).Leaves(p, Vector3.one * s * 0.8f, 9, s * 0.95f, t, LeafAtlas.Flower, rnd);
            }
        }

        /// <summary>Flowering border shrub without gameplay effect.</summary>
        protected void Hydrangea(MeshKit k, Vector3 at, float size, int seed)
        {
            var rnd = new System.Random(300 + seed); Tuft(k, at + Vector3.up * size * 0.42f, new Vector3(1.35f, 1f, 1.35f) * size, 0.34f, Palette.Leaf, LeafAtlas.Broad, rnd); Blooms(k, at + Vector3.up * size * 0.45f, new Vector3(1.4f, 1.15f, 1.4f) * size, 9, Palette.Bloom[seed % 3], rnd);
        }

        protected void Hedge(Vector3 at, Quaternion q, float length, float height)
        {
            LeafWall(_toy, at, q, length, height, 0.74f, 0.34f, Palette.Hedge, new System.Random((int)(at.x * 31f + at.z * 17f)));
            SolidBox("Hedge", at + Vector3.up * height * 0.5f, new Vector3(length, height, 0.78f), q);
        }

        /// <summary>Clipped hedge: a dark box with leaves on its sides and top.</summary>
        protected void LeafWall(MeshKit k, Vector3 at, Quaternion q, float length, float height, float depth, float leaf, Color c, System.Random rnd)
        {
            k.Box(at + Vector3.up * height * 0.48f, new Vector3(length * 0.97f, height * 0.94f, depth * 0.8f), Deep(c), 0.08f, 0f, Pattern.Foliage, q); var l = LeavesFor(k); float step = leaf * 0.72f; int nx = Mathf.Max(2, Mathf.RoundToInt(length / step)), ny = Mathf.Max(2, Mathf.RoundToInt(height / step)), nz = Mathf.Max(2, Mathf.RoundToInt(depth / step));
            System.Action<Vector3, Vector3, float> put = (p, n, up) => l.Leaf(at + q * (p + new Vector3(Rnd(rnd, -1f, 1f), Rnd(rnd, -1f, 1f), Rnd(rnd, -1f, 1f)) * leaf * 0.24f), q * n, leaf * Rnd(rnd, 0.9f, 1.35f), Color.Lerp(c, Palette.HedgeLight, Rnd(rnd, 0f, 0.55f) * up), LeafAtlas.Small, Mathf.Lerp(0.72f, 1.1f, up), rnd);
            for (int x = 0; x < nx; x++)
            {
                float px = ((x + 0.5f) / nx - 0.5f) * length;
                for (int y = 0; y < ny; y++) { float py = (y + 0.5f) / ny * height; put(new Vector3(px, py, depth * 0.5f), Vector3.forward, py / height); put(new Vector3(px, py, -depth * 0.5f), Vector3.back, py / height); }
                for (int z = 0; z < nz; z++) put(new Vector3(px, height, ((z + 0.5f) / nz - 0.5f) * depth), Vector3.up, 1f);
            }
            for (int s = -1; s <= 1; s += 2) for (int y = 0; y < ny; y++) for (int z = 0; z < nz; z++) put(new Vector3(length * 0.5f * s, (y + 0.5f) / ny * height, ((z + 0.5f) / nz - 0.5f) * depth), Vector3.right * s, (y + 0.5f) / ny);
        }

        /// <summary>Broadleaf tree with a bent trunk, a few limbs and a crown of separate leaf masses.</summary>
        protected void Tree(MeshKit k, Vector3 at, float h, float crown, bool solid, Color leaf)
        {
            var rnd = new System.Random((int)(at.x * 13f + at.z * 29f)); bool far = k == _outside; float card = far ? Mathf.Lerp(0.9f, 1.25f, crown / 6f) : 0.62f, girth = Mathf.Clamp(h * 0.055f, 0.24f, 0.46f);
            Vector3 bend = new Vector3(Rnd(rnd, -0.35f, 0.35f), 0f, Rnd(rnd, -0.35f, 0.35f)), top = at + bend * 1.2f + Vector3.up * h * 0.86f;
            k.Sweep(new[] { at - Vector3.up * 0.1f, at + Vector3.up * h * 0.1f, at + bend * 0.5f + Vector3.up * h * 0.42f, top }, t => Vector2.one * girth * (t < 0.12f ? Mathf.Lerp(1.55f, 1f, t / 0.12f) : Mathf.Lerp(1f, 0.42f, t)), Vector3.forward, Palette.Trunk, 0f, Pattern.Bark, far ? 7 : 11);
            int lobes = far ? 5 : 7;
            for (int i = 0; i < lobes; i++)
            {
                float a = i * 360f / lobes + Rnd(rnd, -16f, 16f); Vector3 o = Quaternion.Euler(0f, a, 0f) * Vector3.forward * crown * Rnd(rnd, 0.24f, 0.33f), p = at + bend + Vector3.up * (h + crown * Rnd(rnd, -0.2f, 0.06f)) + o;
                k.Sweep(new[] { at + bend * 0.5f + Vector3.up * h * (0.44f + 0.05f * (i % 3)), at + bend * 0.7f + o * 0.55f + Vector3.up * h * 0.72f, p }, t => Vector2.one * girth * Mathf.Lerp(0.5f, 0.16f, t), Vector3.forward, Palette.Trunk, 0f, Pattern.Bark, 6);
                Tuft(k, p, new Vector3(0.58f, 0.44f, 0.58f) * crown * Rnd(rnd, 0.88f, 1.12f), card, Color.Lerp(leaf, Palette.HedgeLight, Rnd(rnd, 0f, 0.4f)), LeafAtlas.Broad, rnd, far ? 1f : 1.15f);
            }
            Tuft(k, at + bend + Vector3.up * (h + crown * 0.22f), new Vector3(0.66f, 0.44f, 0.66f) * crown, card, leaf, LeafAtlas.Broad, rnd);
            if (!solid) return;
            var c = Solid("Trunk", at + Vector3.up * 1.6f, Quaternion.identity).AddComponent<CapsuleCollider>(); c.radius = 0.36f; c.height = 3.8f;
        }

        protected void Pine(MeshKit k, Vector3 p, float h, Color c)
        {
            var rnd = new System.Random((int)(p.x * 7f + p.z * 11f)); k.Cylinder(p + Vector3.up * h * 0.45f, h * 0.028f, h * 0.9f, Palette.Trunk, 0f, Pattern.Bark, null, h * 0.006f, 7);
            for (int l = 0; l < 6; l++)
            {
                float t = l / 5f, y = h * Mathf.Lerp(0.2f, 0.9f, t), r = h * Mathf.Lerp(0.2f, 0.035f, t); k.Lathe(p + Vector3.up * y, new[] { new Vector2(r * 0.78f, -h * 0.05f), new Vector2(0f, h * 0.15f) }, Deep(c), 0f, Pattern.Foliage, null, 7);
                int n = Mathf.RoundToInt(Mathf.Lerp(11f, 4f, t)); float s = Mathf.Lerp(h * 0.19f, h * 0.085f, t);
                for (int i = 0; i < n; i++) { float a = i * 360f / n + l * 31f + Rnd(rnd, -9f, 9f); Quaternion q = Quaternion.Euler(0f, a, 0f); LeavesFor(k).Bough(p + Vector3.up * (y + h * 0.05f) + q * Vector3.forward * r * 0.45f, q * Quaternion.Euler(58f, 0f, 0f), s * Rnd(rnd, 0.9f, 1.2f), Color.Lerp(c, Palette.HedgeLight, Rnd(rnd, 0f, 0.25f)) * Mathf.Lerp(0.8f, 1.08f, t), LeafAtlas.Needle, rnd); }
            }
        }

        // ------------------------------------------------------------ garden furniture

        /// <summary>Drinks dispenser with a tap, as on every sports field.</summary>
        protected void DrinksCooler(Vector3 at, Quaternion q, Color c, float s = 1f)
        {
            _toy.Lathe(at, new[] { new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.215f, 0.03f), new Vector2(0.225f, 0.4f), new Vector2(0.21f, 0.43f) }.Scaled(s), c, 0.5f, Pattern.Plain, q, 22).Lathe(at + Vector3.up * 0.42f * s, new[] { new Vector2(0.235f, 0f), new Vector2(0.24f, 0.06f), new Vector2(0.2f, 0.1f), new Vector2(0f, 0.11f) }.Scaled(s), Palette.White, 0.55f, Pattern.Plain, q, 22);
            _toy.Box(at + q * new Vector3(0f, 0.09f, -0.25f) * s, new Vector3(0.06f, 0.07f, 0.1f) * s, Palette.White, 0.02f, 0.6f, Pattern.Plain, q); foreach (float x in new[] { -0.24f, 0.24f }) _toy.Box(at + q * new Vector3(x, 0.34f, 0f) * s, new Vector3(0.05f, 0.06f, 0.16f) * s, Palette.White, 0.015f, 0.5f, Pattern.Plain, q);
        }

        /// <summary>Beach towel draped over an edge, hanging down on the -Z side of rot.</summary>
        protected void Towel(Vector3 edge, Quaternion q, float w, float over, float down, Color c)
        {
            int n = 7; for (int i = 0; i < n; i++) { float x = ((i + 0.5f) / n - 0.5f) * w; Color t = (i & 1) == 0 ? c : Palette.White; _toy.Box(edge + q * new Vector3(x, 0.012f, over * 0.5f), new Vector3(w / n, 0.024f, over), t, 0.008f, 0f, Pattern.Cloth, q).Box(edge + q * new Vector3(x, -down * 0.5f + 0.012f, -0.014f), new Vector3(w / n, down, 0.024f), t, 0.008f, 0f, Pattern.Cloth, q); }
        }

        /// <summary>Hose reel on a post with the loose end on the lawn.</summary>
        protected void HoseReel(Vector3 at, Quaternion q)
        {
            foreach (float x in new[] { -0.2f, 0.2f }) _toy.Cylinder(at + q * new Vector3(x, 0.5f, 0f), 0.028f, 1f, Palette.Rubber, 0.5f, Pattern.Plain, null, -1f, 8);
            Quaternion r = q * Quaternion.Euler(0f, 0f, 90f); for (int i = 0; i < 4; i++) _toy.Torus(at + q * new Vector3((i - 1.5f) * 0.075f, 0.72f, 0f), 0.2f + 0.02f * (i & 1), 0.04f, Palette.HoseGreen, 0.45f, Pattern.Plain, r, 0f, 360f, 20); foreach (float x in new[] { -0.18f, 0.18f }) _toy.Cylinder(at + q * new Vector3(x, 0.72f, 0f), 0.3f, 0.03f, Palette.OliveDark, 0.4f, Pattern.Plain, r, -1f, 20);
            _toy.Sweep(new[] { at + q * new Vector3(0.1f, 0.5f, -0.2f), at + q * new Vector3(0.14f, 0.1f, -0.34f), at + q * new Vector3(0.45f, 0.03f, -0.5f), at + q * new Vector3(1.05f, 0.03f, -0.25f), at + q * new Vector3(1.5f, 0.03f, -0.5f) }, 0.032f, 0.032f, Vector3.up, Palette.HoseGreen, 0.45f, Pattern.Plain, 7); _toy.Cylinder(at + q * new Vector3(1.56f, 0.04f, -0.53f), 0.035f, 0.14f, Palette.Sunny, 0.5f, Pattern.Plain, q * Quaternion.Euler(90f, 65f, 0f), -1f, 8);
        }

        /// <summary>Sash window with frame, sill and glazing bars on the -Z face of q.</summary>
        protected static void Window(MeshKit k, Vector3 at, Quaternion q, float w, float h, Color trim)
        {
            k.Box(at, new Vector3(w + 0.3f, h + 0.3f, 0.16f), trim, 0.03f, 0.2f, Pattern.Plain, q).Box(at + q * new Vector3(0f, 0f, -0.05f), new Vector3(w, h, 0.1f), Palette.Glass, 0.01f, 1f, Pattern.Plain, q).Box(at + q * new Vector3(0f, -h * 0.5f - 0.16f, -0.1f), new Vector3(w + 0.44f, 0.1f, 0.3f), trim, 0.02f, 0.2f, Pattern.Plain, q);
            k.Box(at + q * new Vector3(0f, 0f, -0.11f), new Vector3(w, 0.07f, 0.06f), trim, 0.01f, 0.2f, Pattern.Plain, q); foreach (float x in new[] { -0.17f, 0.17f }) k.Box(at + q * new Vector3(x * w, 0f, -0.1f), new Vector3(0.045f, h, 0.05f), trim, 0.01f, 0.2f, Pattern.Plain, q);
        }

        /// <summary>Clad suburban house whose front looks at the centre of the arena.</summary>
        protected static void Cottage(MeshKit k, float a, float r, float w, float h, float d, Color wall, Color roof, int seed)
        {
            Quaternion q = Quaternion.Euler(0f, a, 0f), g = q * Quaternion.Euler(0f, 90f, 0f); Vector3 o = Polar(a, r); float rise = d * 0.42f; Color trim = Palette.White;
            k.Box(o + Vector3.up * h * 0.5f, new Vector3(w, h, d), wall, 0.05f, 0.05f, Pattern.Siding, q).Box(o + Vector3.up * 0.2f, new Vector3(w + 0.12f, 0.5f, d + 0.12f), Palette.Patio, 0.03f, 0f, Pattern.Brick, q);
            k.Prism(o + Vector3.up * h, new[] { new Vector2(-d * 0.5f, 0f), new Vector2(d * 0.5f, 0f), new Vector2(0f, rise) }, w - 0.05f, wall, 0.05f, Pattern.Siding, g);
            foreach (float s in new[] { -1f, 1f })
            {
                // Roof slabs overhang the walls and carry gutters and downpipes.
                float slope = Mathf.Atan2(rise, d * 0.5f) * Mathf.Rad2Deg, len = Mathf.Sqrt(rise * rise + d * d * 0.25f) + 0.75f; Vector3 mid = new Vector3(0f, h + rise - Mathf.Sin(slope * Mathf.Deg2Rad) * len * 0.5f + 0.12f, s * Mathf.Cos(slope * Mathf.Deg2Rad) * len * 0.5f);
                k.Box(o + q * mid, new Vector3(w + 1f, 0.2f, len), roof, 0.03f, 0.05f, Pattern.Shingle, q * Quaternion.Euler(s * slope, 0f, 0f)); Vector3 eave = new Vector3(0f, h - 0.28f, s * (d * 0.5f + 0.6f)); k.Box(o + q * eave, new Vector3(w + 1f, 0.18f, 0.18f), trim, 0.05f, 0.3f, Pattern.Plain, q);
                foreach (float x in new[] { -1f, 1f }) k.Box(o + q * new Vector3(x * w * 0.5f, h * 0.5f, s * d * 0.5f), new Vector3(0.24f, h, 0.24f), trim, 0.03f, 0.2f, Pattern.Plain, q);
                k.Cylinder(o + q * new Vector3(s * (w * 0.5f - 0.35f), h * 0.47f, -d * 0.5f - 0.14f), 0.08f, h * 0.94f, trim, 0.3f, Pattern.Plain, null, -1f, 8);
            }
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 3.6f)), rows = h > 5.2f ? 2 : 1, door = seed % n;
            for (int y = 0; y < rows; y++) for (int i = 0; i < n; i++)
            {
                float x = ((i + 0.5f) / n - 0.5f) * w, wy = rows == 2 && y == 1 ? h - 1.7f : 2.2f; if (y == 0 && i == door) { k.Box(o + q * new Vector3(x, 1.45f, -d * 0.5f - 0.02f), new Vector3(1.5f, 2.7f, 0.18f), trim, 0.03f, 0.2f, Pattern.Plain, q).Box(o + q * new Vector3(x, 1.4f, -d * 0.5f - 0.07f), new Vector3(1.15f, 2.4f, 0.16f), Palette.Terracotta, 0.03f, 0.3f, Pattern.Wood, q).Ball(o + q * new Vector3(x + 0.42f, 1.3f, -d * 0.5f - 0.2f), Vector3.one * 0.12f, Palette.Sunny, 0.9f, Pattern.Plain, null, 8); continue; }
                Window(k, o + q * new Vector3(x, wy, -d * 0.5f - 0.02f), q, 1.5f, 1.6f, trim);
            }
            k.Box(o + q * new Vector3(w * 0.3f, h + rise, d * 0.12f), new Vector3(1f, 2f, 1f), Palette.Terracotta, 0.03f, 0f, Pattern.Brick, q);
        }
    }

    static class ProfileMath { public static Vector2[] Scaled(this Vector2[] p, float s) { for (int i = 0; i < p.Length; i++) p[i] *= s; return p; } }
}
