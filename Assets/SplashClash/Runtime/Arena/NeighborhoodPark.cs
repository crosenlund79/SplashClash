using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Open and sunny. A bandstand on a hill looks over the whole meadow, so crossing it needs hedges, trees and bushes.
    /// Long shots and lobbed balloons do well here; the climbing towers between the bases watch the flanks.
    /// </summary>
    public sealed class NeighborhoodPark : ArenaBuilder
    {
        protected override ArenaId Id { get { return ArenaId.NeighborhoodPark; } }
        protected override float Radius { get { return 28f; } }
        const float Hill = 1.45f;

        protected override void Layout()
        {
            Ground(Palette.GrassLight, Pattern.Grass, 9f, Color.Lerp(Palette.GrassLight, Palette.Leaf, 0.18f));
            HillTop();
            Sectors(i => { Spawn(i, 24.4f); Paths(); Meadow(i); Playground(i); });
            Boundary(36, 28.4f, 1.6f, Railing);
            Surroundings();
            _arena.Zones.Add(new Arena.Zone(new Vector3(0f, Hill, 0f), 3.7f));
            for (int i = 0; i < 3; i++)
            {
                _rot = Quaternion.Euler(0f, i * 120f, 0f);
                _arena.Zones.Add(new Arena.Zone(W(Polar(-29f, 16.6f)), 3.4f)); _arena.Zones.Add(new Arena.Zone(W(Polar(60f, 11.6f)), 3.3f));
                _arena.SoloSpawns.Add(W(Polar(60f, 24.2f)));
            }
            _rot = Quaternion.identity;
        }

        void HillTop()
        {
            _paint1 = new MeshKit(); _toy = new MeshKit();
            Mound(Vector3.zero, 7.4f, 3.9f, Hill, Color.Lerp(Palette.GrassLight, Palette.Sunny, 0.12f), 0.05f, Pattern.Grass);
            _paint1.Spawn("Hill", _root, MaterialLibrary.Paint(1));
            // Bandstand: six white posts and a pointed roof. Water has to come in from the side.
            Vector3 o = Vector3.up * Hill;
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = o + Polar(i * 60f + 30f, 3.35f);
                _toy.Cylinder(p + Vector3.up * 1.5f, 0.12f, 3f, Palette.White, 0.5f).Cylinder(p + Vector3.up * 0.12f, 0.2f, 0.24f, Palette.Mint, 0.5f).Ball(p + Vector3.up * 2.95f, Vector3.one * 0.32f, Palette.Mint, 0.5f, Pattern.Plain, null, 10);
                SolidBox("Bandstand post", p + Vector3.up * 1.5f, new Vector3(0.28f, 3f, 0.28f), Quaternion.identity);
                Vector3 n = o + Polar(i * 60f + 90f, 3.35f); Quaternion q = Quaternion.Euler(0f, i * 60f + 60f, 0f); Vector3 mid = (p + n) * 0.5f;
                _toy.Box(mid + Vector3.up * 2.9f, new Vector3(3.35f, 0.24f, 0.14f), Palette.White, 0.04f, 0.4f, Pattern.Plain, q);
                for (int b = 0; b < 6; b++) _toy.Prism(mid + q * new Vector3(-1.35f + b * 0.54f, 2.8f, 0f), new[] { new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), new Vector2(0f, -0.34f) }, 0.02f, new[] { Palette.Coral, Palette.Sunny, Palette.Sky }[b % 3], 0.2f, Pattern.Plain, q);
                if ((i & 1) == 0) { _toy.Box(mid + Vector3.up * 0.42f, new Vector3(2.7f, 0.84f, 0.12f), Palette.White, 0.04f, 0.4f, Pattern.Wood, q); SolidBox("Bandstand rail", mid + Vector3.up * 0.42f, new Vector3(2.75f, 0.84f, 0.18f), q); }
            }
            var roof = new[] { new Vector2(4.3f, 0f), new Vector2(4.25f, 0.14f), new Vector2(0.35f, 1.9f), new Vector2(0f, 1.95f) };
            _toy.Lathe(o + Vector3.up * 3f, roof, Palette.Coral, 0.25f, Pattern.Shingle, null, 6).Ball(o + Vector3.up * 5.1f, Vector3.one * 0.5f, Palette.Sunny, 0.9f).Lathe(o + Vector3.up * 2.98f, new[] { new Vector2(4.25f, 0f), new Vector2(0f, 0.02f) }, Palette.Cream, 0.2f, Pattern.Wood, null, 6);
            var c = Solid("Bandstand roof", o + Vector3.up * 3f, Quaternion.identity).AddComponent<MeshCollider>(); c.convex = true; c.sharedMesh = new MeshKit().Lathe(Vector3.zero, roof, Color.white, 0f, Pattern.Plain, null, 6).Build("Roof collider");
            _toy.Spawn("Bandstand", _root, MaterialLibrary.Toy);
        }

        void Paths()
        {
            var k = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
            // Straight walk from the base to the hill and a curved one to the next playground.
            k.Box(new Vector3(0f, 0.004f, 14.9f), new Vector3(2.5f, 0.02f, 14.4f), Palette.Patio, 0.004f, 0.15f, Pattern.Patio);
            for (int i = 0; i < 12; i++) { float a = -58f + i * 10.4f; k.Box(Polar(a, 11.6f, 0.002f), new Vector3(2.35f, 0.02f, 1.9f), Color.Lerp(Palette.Patio, Palette.Cream, 0.2f), 0.004f, 0.15f, Pattern.Patio, Quaternion.Euler(0f, a, 0f)); }
            k.Spawn("Paths", _root, MaterialLibrary.Paint(0), false);
        }

        void Meadow(int i)
        {
            // Hedges cut the meadow into lanes; high ones by the base, low ones to fire over near the hill.
            foreach (float s in new[] { -1f, 1f })
            {
                Hedge(Polar(s * 21f, 18.6f), Quaternion.Euler(0f, s * 21f + s * 12f, 0f), 3.8f, 1.95f);
                Hedge(Polar(s * 27f, 9.9f), Quaternion.Euler(0f, s * 27f, 0f), 3.1f, 1.12f);
            }
            PicnicTable(Polar(12.5f, 14.8f), Quaternion.Euler(0f, 28f, 0f), true, i == 0 ? Palette.Coral : i == 1 ? Palette.Mint : Palette.Lilac);
            PicnicTable(Polar(-13f, 15.6f), Quaternion.Euler(0f, 68f, 0f), true, i == 0 ? Palette.Sunny : i == 1 ? Palette.Sky : Palette.Coral);
            Bush(Polar(40f, 17.8f), 1.35f, i); Bush(Polar(44.5f, 18.4f), 1.2f, i + 3); Bush(Polar(-46f, 20.8f), 1.4f, i + 1); Bush(Polar(-41.5f, 21.2f), 1.15f, i + 2); Bush(Polar(-52f, 10.2f), 1.25f, i + 4);
            Tree(_toy, Polar(33f, 22.8f), 5.4f, 3.9f, true, Palette.Leaf); Tree(_toy, Polar(-20f, 23.6f), 5.9f, 4.2f, true, i == 1 ? Palette.HedgeLight : Palette.Leaf); Tree(_toy, Polar(-50f, 15.4f), 5.2f, 3.6f, true, Palette.Leaf);
            // Sand pit with a castle to hide behind.
            Vector3 pit = Polar(-29f, 16.6f);
            var sand = new MeshKit { Root = Matrix4x4.Rotate(_rot) }; sand.Disc(pit + Vector3.up * 0.015f, 0f, 3.2f, Palette.Cream, 0.05f, Pattern.Dirt, 40, 3); sand.Spawn("Sand", _root, MaterialLibrary.Paint(0), false);
            for (int l = 0; l < 14; l++) { float a = l * 360f / 14f; _toy.Capsule(pit + Polar(a, 3.3f, 0.07f), pit + Polar(a + 25f, 3.3f, 0.07f), 0.11f, 0.11f, (l & 1) == 0 ? Palette.Wood : Palette.WoodPale, 0.2f, Pattern.Wood, 8); }
            Color sandy = Color.Lerp(Palette.Cream, Palette.WoodPale, 0.55f);
            foreach (var t in new[] { new Vector3(0f, 1.25f, 0f), new Vector3(-0.85f, 0.95f, 0.35f), new Vector3(0.8f, 0.85f, -0.3f) })
            {
                Vector3 b = pit + new Vector3(t.x, 0f, t.z); _toy.Cylinder(b + Vector3.up * t.y * 0.5f, 0.5f, t.y, sandy, 0.02f, Pattern.Dirt, null, 0.42f, 16);
                for (int c = 0; c < 6; c++) _toy.Box(b + Polar(c * 60f, 0.36f, t.y + 0.07f), new Vector3(0.17f, 0.16f, 0.14f), sandy, 0.02f, 0.02f, Pattern.Dirt, Quaternion.Euler(0f, c * 60f, 0f));
            }
            _toy.Cylinder(pit + Vector3.up * 1.75f, 0.02f, 0.9f, Palette.White, 0.4f).Prism(pit + new Vector3(0.02f, 2.05f, 0f), new[] { new Vector2(0f, -0.15f), new Vector2(0.45f, 0f), new Vector2(0f, 0.15f) }, 0.02f, Palette.Team[i], 0.3f);
            SolidBox("Sand castle", pit + new Vector3(0f, 0.55f, 0f), new Vector3(2.4f, 1.1f, 1.0f), Quaternion.Euler(0f, -14f, 0f));
            // Drinking fountain out in the open, tank by the fence behind the tower.
            Station(Polar(60f, 9.4f), 60f + 180f); Station(Polar(47f, 25.8f), 47f);
            Barrel(Polar(-8f, 9.3f)); Barrel(Polar(8f, 9.3f)); Barrel(Polar(48f, 13.6f));
            // Benches and lamps along the walk.
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 b = new Vector3(s * 1.9f, 0f, 19.2f); Quaternion q = Quaternion.Euler(0f, s * 90f, 0f);
                _toy.Box(b + Vector3.up * 0.45f, new Vector3(1.7f, 0.09f, 0.5f), Palette.Wood, 0.03f, 0.2f, Pattern.Wood, q).Box(b + q * new Vector3(0f, 0.78f, 0.24f), new Vector3(1.7f, 0.42f, 0.08f), Palette.Wood, 0.03f, 0.2f, Pattern.Wood, q);
                foreach (float x in new[] { -0.7f, 0.7f }) _toy.Box(b + q * new Vector3(x, 0.22f, 0f), new Vector3(0.09f, 0.44f, 0.46f), Palette.Rubber, 0.02f, 0.4f, Pattern.Plain, q);
                SolidBox("Bench", b + Vector3.up * 0.48f, new Vector3(1.7f, 0.96f, 0.6f), q);
                Vector3 l = new Vector3(s * 1.75f, 0f, 11.6f); _toy.Cylinder(l + Vector3.up * 1.5f, 0.055f, 3f, Palette.Rubber, 0.5f).Ball(l + Vector3.up * 3.1f, Vector3.one * 0.42f, Palette.Cream, 1f, Pattern.Plain, null, 12).Cylinder(l + Vector3.up * 0.1f, 0.13f, 0.2f, Palette.Rubber, 0.4f);
            }
            for (int f = 0; f < 9; f++) Flower(_toy, Polar(-24f + f * 1.1f + (f % 3), 21.2f + 0.5f * (f % 3)), 0.4f + 0.1f * (f % 3), f + i, 1.6f);
            BeachBall(W(Polar(-60f, 13f, 0.7f)), i);
        }

        /// <summary>Climbing tower with a slide, plus swings: the high ground between two bases.</summary>
        void Playground(int i)
        {
            Quaternion f = Quaternion.Euler(0f, 60f, 0f); Vector3 o = Polar(60f, 18.2f);
            Color accent = new[] { Palette.Sky, Palette.Coral, Palette.Sunny }[i], second = new[] { Palette.Sunny, Palette.Mint, Palette.Lilac }[i];
            const float hw = 2.3f, hd = 1.9f;
            _paint1.Box(o + Vector3.up * (DeckHeight - 0.13f), new Vector3(hw * 2f, 0.26f, hd * 2f), Palette.WoodPale, 0.03f, 0.2f, Pattern.Wood, f);
            Paintable(SolidBox("Tower deck", o + Vector3.up * (DeckHeight - 0.13f), new Vector3(hw * 2f, 0.26f, hd * 2f), f), 1);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f })
            {
                Vector3 p = o + f * new Vector3(x * (hw - 0.16f), 0f, z * (hd - 0.16f));
                _toy.Cylinder(p + Vector3.up * 2.4f, 0.13f, 4.8f, accent, 0.6f); SolidBox("Tower post", p + Vector3.up * 1.0f, new Vector3(0.28f, 1.95f, 0.28f), f);
            }
            _toy.Prism(o + Vector3.up * 4.7f, new[] { new Vector2(-2.3f, 0f), new Vector2(2.3f, 0f), new Vector2(0f, 1.5f) }, hw * 2f + 0.5f, second, 0.4f, Pattern.Shingle, f * Quaternion.Euler(0f, 90f, 0f));
            // Slide to the hill, stairs to both sides, a panel towards the fence.
            Ramp(o + f * new Vector3(0f, 0f, -hd), f * Quaternion.Euler(0f, 180f, 0f), 4.3f, 1.7f, second, Pattern.Plain);
            foreach (float s in new[] { -1f, 1f }) { Vector3 a = o + f * new Vector3(s * 0.88f, DeckHeight + 0.08f, -hd), b = o + f * new Vector3(s * 0.88f, 0.12f, -hd - 4.25f); _toy.Capsule(a, b, 0.11f, 0.11f, Palette.White, 0.9f); }
            Ramp(o + f * new Vector3(hw, 0f, 0f), f * Quaternion.Euler(0f, 90f, 0f), 4.6f, 1.9f, Palette.WoodPale, Pattern.Wood);
            Ramp(o + f * new Vector3(-hw, 0f, 0f), f * Quaternion.Euler(0f, -90f, 0f), 4.6f, 1.9f, Palette.WoodPale, Pattern.Wood);
            Vector3 panel = o + f * new Vector3(0f, DeckHeight + 0.45f, hd - 0.1f);
            _toy.Box(panel, new Vector3(hw * 2f - 0.5f, 0.9f, 0.1f), accent, 0.04f, 0.5f, Pattern.Plain, f); foreach (float x in new[] { -1.1f, 0f, 1.1f }) _toy.Cylinder(panel + f * new Vector3(x, 0f, -0.06f), 0.26f, 0.06f, Palette.White, 0.6f, Pattern.Plain, f * Quaternion.Euler(90f, 0f, 0f));
            SolidBox("Tower panel", panel, new Vector3(hw * 2f - 0.5f, 0.9f, 0.14f), f);
            // Swings: an open frame that only its legs protect.
            Vector3 w = Polar(37f, 13.4f); Quaternion g = Quaternion.Euler(0f, 74f, 0f);
            _toy.Capsule(w + g * new Vector3(-1.9f, 2.6f, 0f), w + g * new Vector3(1.9f, 2.6f, 0f), 0.08f, 0.08f, accent, 0.6f);
            foreach (float x in new[] { -1.9f, 1.9f })
            {
                foreach (float z in new[] { -0.8f, 0.8f }) _toy.Capsule(w + g * new Vector3(x, 2.6f, 0f), w + g * new Vector3(x, 0f, z), 0.08f, 0.08f, accent, 0.6f);
                SolidBox("Swing leg", w + g * new Vector3(x, 0.8f, 0f), new Vector3(0.2f, 1.6f, 1.0f), g);
            }
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                foreach (float r in new[] { -0.24f, 0.24f }) _toy.Capsule(w + g * new Vector3(x + r, 2.6f, 0f), w + g * new Vector3(x + r, 0.62f, x * 0.35f), 0.015f, 0.015f, Palette.Rubber, 0.4f, Pattern.Plain, 5);
                _toy.Box(w + g * new Vector3(x, 0.6f, x * 0.35f), new Vector3(0.58f, 0.07f, 0.26f), second, 0.03f, 0.5f, Pattern.Plain, g);
            }
        }

        static void Railing(MeshKit k, Vector3 p, Quaternion q, float w, int i)
        {
            for (int b = 0; b < 8; b++) { float x = (b + 0.5f) / 8f * w - w * 0.5f; k.Cylinder(p + q * new Vector3(x, 0.72f, 0f), 0.035f, 1.44f, Palette.Rubber, 0.5f, Pattern.Plain, null, -1f, 6).Ball(p + q * new Vector3(x, 1.48f, 0f), Vector3.one * 0.11f, Palette.Sunny, 0.8f, Pattern.Plain, null, 6); }
            foreach (float y in new[] { 0.25f, 1.25f }) k.Box(p + q * new Vector3(0f, y, 0f), new Vector3(w, 0.07f, 0.06f), Palette.Rubber, 0.02f, 0.5f, Pattern.Plain, q);
            if (i % 3 == 0) k.Box(p + q * new Vector3(w * 0.5f, 0.9f, 0f), new Vector3(0.36f, 1.8f, 0.36f), Palette.Terracotta, 0.04f, 0.1f, Pattern.Brick, q).Ball(p + q * new Vector3(w * 0.5f, 1.95f, 0f), Vector3.one * 0.36f, Palette.Cream, 0.4f, Pattern.Plain, null, 10);
        }

        void Surroundings()
        {
            var k = _outside; var rnd = new System.Random(21);
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            // A street of small houses on one side, a duck pond on the other, trees all round.
            Color[] walls = { Palette.Wall, Palette.Sky, Palette.Mint, Palette.Coral, Palette.Cream, Palette.Lilac, Palette.Sunny };
            for (int i = 0; i < 9; i++)
            {
                float a = 118f + i * 15.5f; Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 o = Polar(a, 45f); float h = 4.6f + (i % 3) * 1.1f;
                k.Box(o + Vector3.up * h * 0.5f, new Vector3(8.4f, h, 6.5f), Color.Lerp(walls[i % 7], Palette.White, 0.25f), 0.08f, 0.1f, Pattern.Plain, q).Prism(o + Vector3.up * h, new[] { new Vector2(-4f, 0f), new Vector2(4f, 0f), new Vector2(0f, 3.4f) }, 9.2f, i % 2 == 0 ? Palette.Roof : Palette.Terracotta, 0.12f, Pattern.Shingle, q * Quaternion.Euler(0f, 90f, 0f));
                foreach (float x in new[] { -2.6f, 2.6f }) k.Box(o + q * new Vector3(x, h * 0.6f, -3.3f), new Vector3(1.7f, 1.6f, 0.2f), Palette.White, 0.04f, 0.4f, Pattern.Plain, q).Box(o + q * new Vector3(x, h * 0.6f, -3.38f), new Vector3(1.4f, 1.3f, 0.16f), Palette.Sky, 0.03f, 1f, Pattern.Plain, q);
                k.Box(o + q * new Vector3(0f, 1.2f, -3.3f), new Vector3(1.3f, 2.4f, 0.2f), Palette.WoodDark, 0.04f, 0.4f, Pattern.Wood, q);
            }
            k.Disc(Polar(20f, 42f, 0.03f), 0f, 9f, Palette.Sky, 0.95f, Pattern.Pool, 40, 3).Torus(Polar(20f, 42f, 0.05f), 9f, 0.35f, Palette.Patio, 0.1f, Pattern.Plain, null, 0f, 360f, 40);
            for (int i = 0; i < 4; i++) { Vector3 d = Polar(20f + i * 4f - 6f, 38f + (i % 2) * 3f, 0.25f); k.Ball(d, new Vector3(0.9f, 0.6f, 1.2f), Palette.White, 0.4f).Ball(d + new Vector3(0f, 0.55f, 0.45f), Vector3.one * 0.5f, Palette.White, 0.4f, Pattern.Plain, null, 10).Ball(d + new Vector3(0f, 0.5f, 0.75f), new Vector3(0.2f, 0.1f, 0.25f), Palette.Coral, 0.5f, Pattern.Plain, null, 8); }
            for (int i = 0; i < 40; i++)
            {
                float a = i * 9f + R(-3f, 3f), r = R(32.5f, 39f); if (Mathf.Abs(Mathf.DeltaAngle(a, 20f)) < 17f) r = R(53f, 58f);
                Tree(k, Polar(a, r), R(4.6f, 7.4f), R(3.6f, 5.4f), false, i % 4 == 0 ? Palette.HedgeLight : i % 7 == 0 ? Palette.Coral : Palette.Leaf);
            }
            // Kites over the meadow.
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Polar(40f + i * 88f, 36f, 17f + i * 1.7f); Color c = new[] { Palette.Coral, Palette.Sunny, Palette.Lilac, Palette.Mint }[i];
                k.Prism(p, new[] { new Vector2(0f, -1.7f), new Vector2(1f, 0.3f), new Vector2(0f, 1.1f), new Vector2(-1f, 0.3f) }, 0.05f, c, 0.3f, Pattern.Plain, Quaternion.Euler(-35f, 40f + i * 88f, 12f));
                for (int t = 0; t < 5; t++) k.Ball(p + new Vector3(Mathf.Sin(t * 1.3f) * 0.4f, -2f - t * 0.55f, 0f), new Vector3(0.36f, 0.16f, 0.1f), t % 2 == 0 ? Palette.White : c, 0.3f, Pattern.Plain, Quaternion.Euler(0f, 0f, 30f * (t % 2 == 0 ? 1f : -1f)), 8);
            }
            _outside.Spawn("Surroundings", _root, MaterialLibrary.Toy);
        }
    }
}
