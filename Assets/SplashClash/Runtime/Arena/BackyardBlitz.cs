using System.Collections.Generic;
using SplashClash.Territory;
using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>
    /// Builds "Backyard Blitz". Gameplay geometry is one 120 degree sector repeated three times, so no team has a better start;
    /// each sector then gets its own landmark and dressing for orientation.
    /// </summary>
    public sealed class BackyardBlitz : ArenaBuilder
    {
        protected override ArenaId Id { get { return ArenaId.BackyardBlitz; } }
        protected override float Radius { get { return 25.6f; } }
        protected override bool Lawn(Vector3 p) { return p.magnitude > 7.4f && !Near(p, new Vector3(0f, 0f, 22f), 2.5f) && !NearFlank(p, 9.4f, 2.6f); }
        protected override void Layout()
        {
            Ground();
            Pool();
            Sectors(i => { Spawn(i); Playground(i); Flank(i); Dressing(i); });
            Fence();
            Surroundings();
            PlantLawn(Palette.GrassLight);
            _arena.PoolRadius = 4.6f;
            _arena.Zones.Add(new Arena.Zone(Vector3.zero, 4.4f));
            for (int i = 0; i < 3; i++) { _rot = Quaternion.Euler(0f, i * 120f, 0f); _arena.Zones.Add(new Arena.Zone(W(new Vector3(0f, DeckHeight, 13.5f)), 2.9f)); _arena.Zones.Add(new Arena.Zone(W(Polar(60f, 19.6f)), 3f)); _arena.SoloSpawns.Add(W(Polar(60f, 20.6f))); }
            _rot = Quaternion.identity;
        }

        /// <summary>Party clutter that does not touch gameplay: lights, a hose, gnomes and lawn games.</summary>
        void Dressing(int i)
        {
            // String lights from the arch to the deck poles.
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 a = new Vector3(s * 3.2f, DeckHeight + 1.35f, 15.5f), b = new Vector3(s * 3.5f, 2.3f, 24.1f);
                for (int l = 0; l <= 9; l++)
                {
                    float t = l / 9f; Vector3 p = Vector3.Lerp(a, b, t) - Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.55f;
                    if (l < 9) { float t2 = (l + 1) / 9f; _toy.Capsule(p, Vector3.Lerp(a, b, t2) - Vector3.up * Mathf.Sin(t2 * Mathf.PI) * 0.55f, 0.012f, 0.012f, Palette.Rubber, 0.2f, Pattern.Plain, 5); }
                    if (l > 0 && l < 9) _toy.Ball(p - Vector3.up * 0.09f, new Vector3(0.13f, 0.17f, 0.13f), new[] { Palette.Sunny, Palette.Coral, Palette.Sky, Palette.White }[l & 3], 1f, Pattern.Plain, null, 8);
                }
            }
            HoseReel(Polar(51f, 24.9f), Quaternion.Euler(0f, 51f, 0f)); SolidBox("Hose reel", Polar(51f, 24.9f, 0.5f), new Vector3(0.5f, 1f, 0.45f), Quaternion.Euler(0f, 51f, 0f));
            // Two gnomes who have seen everything.
            foreach (float a in new[] { -40f, 38f })
            {
                Vector3 g = Polar(a, 25.0f); Quaternion q = Quaternion.Euler(0f, a + 180f, 0f);
                _toy.Lathe(g, new[] { new Vector2(0.2f, 0f), new Vector2(0.19f, 0.25f), new Vector2(0.1f, 0.42f), new Vector2(0f, 0.43f) }, i == 0 ? Palette.Sky : i == 1 ? Palette.Coral : Palette.Lilac, 0.4f, Pattern.Plain, null, 14).Ball(g + Vector3.up * 0.48f, Vector3.one * 0.24f, Palette.Skin1, 0.3f, Pattern.Plain, null, 12)
                    .Ball(g + Vector3.up * 0.4f + q * Vector3.forward * 0.09f, new Vector3(0.22f, 0.24f, 0.13f), Palette.White, 0.1f, Pattern.Plain, q, 10).Lathe(g + Vector3.up * 0.54f, new[] { new Vector2(0.15f, 0f), new Vector2(0.02f, 0.4f), new Vector2(0f, 0.4f) }, Palette.Coral, 0.4f, Pattern.Plain, null, 14);
            }
            // Croquet hoops, flat enough to run over.
            foreach (float a in new[] { -14f, 14f }) { _toy.Torus(Polar(a, 18.2f, 0.02f), 0.24f, 0.022f, Palette.White, 0.6f, Pattern.Plain, Quaternion.Euler(-90f, a, 0f), 0f, 180f, 14); _toy.Ball(Polar(a + 3f, 17.8f, 0.09f), Vector3.one * 0.18f, a < 0 ? Palette.Coral : Palette.Sky, 0.7f, Pattern.Plain, null, 10); }
        }

        void Ground()
        {
            _rot = Quaternion.identity;
            var g = SolidBox("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), Quaternion.identity);
            Paintable(g, 0);
            new MeshKit().Disc(Vector3.zero, 0f, 4.75f, Palette.PoolFloor, 0.7f, Pattern.Pool, 72, 4)
                .Disc(Vector3.zero, 4.75f, 7.3f, Palette.Patio, 0.15f, Pattern.Patio, 72, 2)
                .Disc(Vector3.zero, 7.3f, 26.2f, Palette.GrassLight, 0.05f, Pattern.Grass, 96, 8)
                .Spawn("Lawn", _root, MaterialLibrary.Paint(0), false);
            _outside = new MeshKit();
            _outside.Disc(Vector3.zero, 26.2f, 75f, Palette.GrassDark, 0.03f, Pattern.Grass, 72, 5);
        }

        void Pool()
        {
            var k = new MeshKit();
            for (int s = 0; s < 3; s++)
            {
                // Arcs guard the three spawn axes; the openings face the flanks.
                float mid = 90f - s * 120f;
                k.Torus(new Vector3(0f, 0.36f, 0f), 5.2f, 0.4f, Palette.PoolTeal, 0.55f, Pattern.Rubber, null, mid - 43f, mid + 43f, 36);
                k.Torus(new Vector3(0f, 0.88f, 0f), 5.2f, 0.27f, Palette.White, 0.55f, Pattern.Rubber, null, mid - 41f, mid + 41f, 36);
                for (int i = 0; i < 7; i++)
                {
                    float a = (mid - 43f + (i + 0.5f) * 86f / 7f) * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Cos(a) * 5.2f, 0.5f, Mathf.Sin(a) * 5.2f);
                    var go = Solid("Pool rim", p, Quaternion.LookRotation(new Vector3(p.x, 0f, p.z)));
                    var c = go.AddComponent<BoxCollider>(); c.size = new Vector3(1.22f, 1.1f, 0.72f); c.sharedMaterial = Arena.Bouncy;
                }
            }
            k.Spawn("Pool rim", _root, MaterialLibrary.Toy);

            // Three-legged inflatable arch over the pool with the sprinkler on top. You can run through underneath.
            var st = new GameObject("Sprinkler").transform; st.SetParent(_root, false);
            var sp = st.gameObject.AddComponent<SprinklerStation>(); sp.HeadHeight = 3.95f;
            _arena.Sprinkler = sp;
            var arch = new MeshKit(); const int parts = 7;
            for (int l = 0; l < 3; l++)
            {
                Quaternion q = Quaternion.Euler(0f, l * 120f, 0f); System.Func<float, Vector3> on = t => q * new Vector3(0f, 0.2f + 3.0f * Mathf.Sin(t * Mathf.PI * 0.5f), 2.55f * Mathf.Cos(t * Mathf.PI * 0.5f));
                for (int s = 0; s < parts; s++)
                {
                    float a = s / (float)parts, b = (s + 1f) / parts; arch.Sweep(new[] { on(a), on(a + (b - a) / 3f), on(a + (b - a) * 2f / 3f), on(b) }, t => Vector2.one * (0.315f - 0.035f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 4f)), q * Vector3.right, (s & 1) == 0 ? Palette.PoolTeal : Palette.White, 0.55f, Pattern.Rubber, 16, 6);
                    if (on(a).y > 2.4f) continue; var c = Solid("Arch leg", (on(a) + on(b)) * 0.5f, Quaternion.FromToRotation(Vector3.up, on(b) - on(a))).AddComponent<CapsuleCollider>(); c.radius = 0.3f; c.height = (on(b) - on(a)).magnitude + 0.5f; c.sharedMaterial = Arena.Bouncy;
                }
                arch.Cylinder(q * new Vector3(0f, 0.06f, 2.55f), 0.5f, 0.16f, Palette.PoolTeal, 0.5f, Pattern.Rubber, null, -1f, 22);
                // Drop sign between the legs, so one faces every side.
                Quaternion g = Quaternion.Euler(0f, l * 120f + 60f, 0f); Vector3 sign = g * new Vector3(0f, 3.3f, 0.42f); arch.Cylinder(sign, 0.56f, 0.2f, Palette.White, 0.5f, Pattern.Rubber, g * Quaternion.Euler(90f, 0f, 0f), -1f, 28).Cylinder(sign + g * Vector3.forward * 0.04f, 0.46f, 0.2f, Palette.PoolTeal, 0.5f, Pattern.Plain, g * Quaternion.Euler(90f, 0f, 0f), -1f, 28);
                arch.Ball(sign + g * new Vector3(0f, -0.07f, 0.13f), new Vector3(0.36f, 0.36f, 0.08f), Palette.White, 0.5f, Pattern.Plain, g, 16).Prism(sign + g * new Vector3(0f, -0.03f, 0.145f), new[] { new Vector2(-0.16f, 0.03f), new Vector2(0.16f, 0.03f), new Vector2(0f, 0.34f) }, 0.05f, Palette.White, 0.5f, Pattern.Plain, g);
            }
            arch.Ball(new Vector3(0f, 3.35f, 0f), new Vector3(1.0f, 0.85f, 1.0f), Palette.PoolTeal, 0.55f, Pattern.Rubber, null, 20).Spawn("Arch", st, MaterialLibrary.Toy);
            sp.Head = new GameObject("Head").transform; sp.Head.SetParent(st, false); sp.Head.localPosition = new Vector3(0f, 3.85f, 0f);
            new MeshKit().Cylinder(new Vector3(0f, -0.06f, 0f), 0.13f, 0.22f, Palette.Rubber, 0.5f).Spawn("Swivel", sp.Head, MaterialLibrary.Toy);
            var arms = new MeshKit().Ball(new Vector3(0f, 0.1f, 0f), new Vector3(0.34f, 0.24f, 0.34f), Color.white, 0.6f);
            for (int i = 0; i < 3; i++) { Quaternion q = Quaternion.Euler(0f, i * 120f, 0f); arms.Capsule(q * new Vector3(0f, 0.08f, 0.1f), q * new Vector3(0f, 0.14f, 0.42f), 0.055f, 0.05f, Color.white, 0.6f).Capsule(q * new Vector3(0f, 0.14f, 0.42f), q * new Vector3(0f, 0.25f, 0.52f), 0.06f, 0.075f, Color.white, 0.6f); }
            sp.Petals = new[] { arms.Spawn("Arms", sp.Head, MaterialLibrary.Toy).GetComponent<Renderer>() };
        }

        /// <summary>Wooden deck you can fight on or walk under, two side ramps and a slide towards the pool.</summary>
        void Playground(int i)
        {
            const float z = 13.5f, hw = 3.4f, hd = 2.2f;
            Color accent = new[] { Palette.Coral, Palette.Mint, Palette.Lilac }[i];
            _paint1.Box(new Vector3(0f, DeckHeight - 0.13f, z), new Vector3(hw * 2f, 0.26f, hd * 2f), Palette.WoodPale, 0.03f, 0.2f, Pattern.Wood);
            Paintable(SolidBox("Deck", new Vector3(0f, DeckHeight - 0.13f, z), new Vector3(hw * 2f, 0.26f, hd * 2f), Quaternion.identity), 1);
            foreach (float x in new[] { -hw + 0.2f, hw - 0.2f })
                foreach (float dz in new[] { -hd + 0.2f, hd - 0.2f })
                {
                    _toy.Box(new Vector3(x, (DeckHeight - 0.2f) * 0.5f, z + dz), new Vector3(0.26f, DeckHeight - 0.2f, 0.26f), Palette.Wood, 0.04f, 0.2f, Pattern.Wood);
                    SolidBox("Post", new Vector3(x, (DeckHeight - 0.26f) * 0.5f, z + dz), new Vector3(0.28f, DeckHeight - 0.26f, 0.28f), Quaternion.identity);
                    // Flag poles above the corners.
                    _toy.Cylinder(new Vector3(x, DeckHeight + 0.65f, z + dz), 0.06f, 1.3f, Palette.White, 0.5f).Ball(new Vector3(x, DeckHeight + 1.35f, z + dz), Vector3.one * 0.2f, accent, 0.8f, Pattern.Plain, null, 12);
                }
            // Bunting and a low rail on the spawn side.
            for (int b = 0; b < 9; b++)
            {
                float t = (b + 0.5f) / 9f, x = Mathf.Lerp(-hw + 0.2f, hw - 0.2f, t), sag = -Mathf.Sin(t * Mathf.PI) * 0.3f;
                foreach (float dz in new[] { -hd + 0.2f, hd - 0.2f })
                    _toy.Prism(new Vector3(x, DeckHeight + 1.22f + sag, z + dz), new[] { new Vector2(-0.2f, 0f), new Vector2(0.2f, 0f), new Vector2(0f, -0.34f) }, 0.02f, new[] { accent, Palette.Sunny, Palette.White, Palette.Sky }[b & 3], 0.2f);
            }
            _toy.Box(new Vector3(0f, DeckHeight + 0.42f, z + hd - 0.2f), new Vector3(hw * 2f - 0.5f, 0.12f, 0.1f), accent, 0.03f, 0.5f);
            _toy.Box(new Vector3(0f, DeckHeight + 0.2f, z + hd - 0.2f), new Vector3(hw * 2f - 0.5f, 0.12f, 0.1f), accent, 0.03f, 0.5f);
            SolidBox("Rail", new Vector3(0f, DeckHeight + 0.24f, z + hd - 0.2f), new Vector3(hw * 2f - 0.5f, 0.48f, 0.12f), Quaternion.identity);
            foreach (float s in new[] { -1f, 1f }) Ramp(new Vector3(s * hw, 0f, z + 0.4f), Quaternion.Euler(0f, s > 0 ? 90f : -90f, 0f), 5.0f, 2.5f, Palette.WoodPale, Pattern.Wood);
            Ramp(new Vector3(0f, 0f, z - hd), Quaternion.Euler(0f, 180f, 0f), 4.1f, 2.1f, accent, Pattern.Plain);
            foreach (float s in new[] { -1f, 1f }) _toy.Capsule(new Vector3(s * 1.08f, DeckHeight + 0.08f, z - hd), new Vector3(s * 1.08f, 0.12f, z - hd - 4.05f), 0.13f, 0.13f, Palette.White, 0.9f);
            // Tyres and a bucket under the deck give the crawl space some life.
            _toy.Torus(new Vector3(-2.2f, 0.16f, z + 1.5f), 0.36f, 0.16f, Palette.Rubber, 0.3f, Pattern.Plain, null, 0, 360, 20).Torus(new Vector3(-2.2f, 0.46f, z + 1.5f), 0.36f, 0.16f, Palette.Rubber, 0.3f, Pattern.Plain, null, 0, 360, 20);
            SolidBox("Tyres", new Vector3(-2.2f, 0.32f, z + 1.5f), new Vector3(0.95f, 0.64f, 0.95f), Quaternion.identity, true);
        }

        void Flank(int i)
        {
            // Low mound at the pool opening, with a barrel to fight over.
            Vector3 mound = Polar(60f, 9.4f);
            var prof = new[] { new Vector2(2.75f, 0f), new Vector2(1.75f, 0.55f), new Vector2(0f, 0.55f) };
            _paint1.Lathe(mound, prof, Palette.PoolTeal, 0.45f, Pattern.Plain, null, 28);
            var mc = Solid("Mound", mound, Quaternion.identity).AddComponent<MeshCollider>();
            mc.convex = true; mc.sharedMesh = new MeshKit().Lathe(Vector3.zero, new[] { new Vector2(0f, -0.05f), new Vector2(2.8f, -0.05f), new Vector2(2.75f, 0f), new Vector2(1.75f, 0.55f), new Vector2(0f, 0.55f) }, Color.white, 0f, Pattern.Plain, null, 18).Build("Mound collider");
            Paintable(mc, 1);
            Barrel(mound + Vector3.up * 0.55f);
            Barrel(Polar(39f, 11.9f)); Barrel(Polar(81f, 11.9f));

            Landmark(i, Polar(60f, 14.6f));

            // Inflatable logs between pool and playground.
            foreach (float a in new[] { -31f, 31f })
            {
                Vector3 p = Polar(a, 9.2f, 0.5f); Quaternion q = Quaternion.Euler(0f, a, 0f);
                Color c = a > 0 ? Palette.Coral : Palette.PoolTeal;
                _toy.Capsule(p - q * Vector3.right * 1.05f, p + q * Vector3.right * 1.05f, 0.52f, 0.52f, c, 0.55f, Pattern.Rubber, 20);
                foreach (float x in new[] { -0.6f, 0f, 0.6f }) _toy.Torus(p + q * Vector3.right * x, 0.5f, 0.07f, Palette.White, 0.9f, Pattern.Plain, q * Quaternion.Euler(0f, 0f, 90f), 0, 360, 22);
                var cap = Solid("Log", p, q).AddComponent<CapsuleCollider>(); cap.direction = 0; cap.height = 3.1f; cap.radius = 0.52f; cap.sharedMaterial = Arena.Bouncy;
            }
            // Bouncy walls shape two narrow passages past the landmark.
            foreach (float a in new[] { 45f, 75f })
            {
                Vector3 p = Polar(a, 18.8f); Quaternion q = Quaternion.Euler(0f, a, 0f);
                Color c = a < 60f ? Palette.Sunny : Palette.PoolTeal;
                for (int j = 0; j < 3; j++) _toy.Capsule(p + q * new Vector3((j - 1) * 0.95f, 0.45f, 0f), p + q * new Vector3((j - 1) * 0.95f, 1.35f, 0f), 0.5f, 0.45f, j == 1 ? Palette.White : c, 0.55f, Pattern.Rubber, 18);
                SolidBox("Bouncy wall", p + Vector3.up * 0.9f, new Vector3(2.9f, 1.8f, 0.9f), q, true);
            }
            Station(Polar(60f, 23f), 60f);
            // Garden cover near the fence, same size everywhere, dressed differently per sector.
            foreach (float a in new[] { -26f, 26f }) Garden(i, Polar(a, 21.4f), a);
            foreach (float a in new[] { -52f, 52f }) if (a > 0 || true) Beds(i, Polar(a, 24.3f), a);
            var ball = Polar(20f, 8.1f, 0.7f);
            BeachBall(W(ball), i);
        }

        void Garden(int i, Vector3 p, float a)
        {
            Quaternion q = Quaternion.Euler(0f, a, 0f);
            if (i == 0)
            {
                PicnicTable(p, q, false, Palette.ToyOrange); return;
            }
            else if (i == 1)
            {
                // Raised bed of planks with shrubs.
                _toy.Box(p + Vector3.up * 0.4f, new Vector3(2.66f, 0.8f, 1.66f), Palette.Wood, 0.03f, 0.05f, Pattern.Wood, q); foreach (float x in new[] { -1.3f, 1.3f }) foreach (float z in new[] { -0.8f, 0.8f }) _toy.Box(p + q * new Vector3(x, 0.45f, z), new Vector3(0.14f, 0.9f, 0.14f), Palette.WoodDark, 0.02f, 0.05f, Pattern.Wood, q);
                _toy.Box(p + Vector3.up * 0.8f, new Vector3(2.45f, 0.05f, 1.45f), Palette.WoodDark, 0.02f, 0f, Pattern.Dirt, q); for (int f = 0; f < 3; f++) Hydrangea(_toy, p + q * new Vector3((f - 1) * 0.8f, 0.72f, 0f), 0.72f, f);
            }
            else
            {
                // Cool boxes with towels thrown over.
                foreach (float x in new[] { -0.72f, 0.72f })
                {
                    _toy.Box(p + q * new Vector3(x, 0.38f, 0f), new Vector3(1.3f, 0.76f, 1.2f), x < 0f ? Palette.ToyOrange : Palette.ToyBlue, 0.1f, 0.4f, Pattern.Plain, q).Box(p + q * new Vector3(x, 0.86f, 0f), new Vector3(1.36f, 0.22f, 1.26f), Palette.White, 0.08f, 0.4f, Pattern.Plain, q);
                    _toy.Box(p + q * new Vector3(x, 0.66f, -0.62f), new Vector3(0.3f, 0.12f, 0.06f), Palette.Rubber, 0.02f, 0.5f, Pattern.Plain, q); foreach (float h in new[] { -0.5f, 0.5f }) _toy.Box(p + q * new Vector3(x + h, 0.62f, -0.61f), new Vector3(0.08f, 0.2f, 0.05f), Palette.White, 0.02f, 0.5f, Pattern.Plain, q);
                }
                Towel(p + q * new Vector3(-0.72f, 0.97f, -0.64f), q, 0.8f, 0.9f, 0.5f, Palette.ToyTeal);
            }
            SolidBox("Garden cover", p + Vector3.up * 0.5f, new Vector3(2.75f, 1f, 1.75f), q);
        }

        void Beds(int i, Vector3 p, float a)
        {
            for (int f = 0; f < 3; f++) Hydrangea(_toy, Polar(a + (f - 1) * 3.1f + (a > 0 ? 4f : -2f), 25.25f), 0.95f + 0.15f * ((f + i) % 2), f == 1 ? i : i + 1);
        }

        void Landmark(int i, Vector3 p)
        {
            Quaternion q = Quaternion.Euler(0f, 60f + 180f, 0f);
            System.Func<float, float, float, Vector3> at = (x, y, z) => p + q * new Vector3(x, y, z);
            if (i == 0)
            {
                // Cubby house: clad walls, shutters, pitched roof and a flag.
                _toy.Box(at(0f, 1.15f, 0f), new Vector3(2.5f, 2.3f, 2.5f), Color.Lerp(Palette.Sunny, Palette.Patio, 0.45f), 0.03f, 0.05f, Pattern.Siding, q); _toy.Box(at(0f, 0.12f, 0f), new Vector3(2.75f, 0.24f, 2.75f), Palette.WoodDark, 0.03f, 0.05f, Pattern.Wood, q);
                _toy.Prism(at(0f, 2.3f, 0f), new[] { new Vector2(-1.25f, 0f), new Vector2(1.25f, 0f), new Vector2(0f, 1.3f) }, 2.45f, Color.Lerp(Palette.Sunny, Palette.Patio, 0.45f), 0.05f, Pattern.Siding, q);
                foreach (float s in new[] { -1f, 1f })
                {
                    _toy.Box(at(s * 0.77f, 2.93f, 0f), new Vector3(2.15f, 0.12f, 3f), Palette.Roof, 0.02f, 0.05f, Pattern.Shingle, q * Quaternion.Euler(0f, 0f, -s * 46f)); foreach (float z in new[] { -1.26f, 1.26f }) _toy.Box(at(s * 1.25f, 1.15f, z), new Vector3(0.16f, 2.3f, 0.16f), Palette.White, 0.02f, 0.2f, Pattern.Plain, q);
                    Window(_toy, at(s * 1.27f, 1.4f, 0f), q * Quaternion.Euler(0f, -s * 90f, 0f), 0.85f, 0.75f, Palette.White); _toy.Box(at(0f, 0.95f, s * 1.27f), new Vector3(0.95f, 1.65f, 0.12f), Palette.White, 0.03f, 0.2f, Pattern.Plain, q).Box(at(0f, 0.92f, s * 1.3f), new Vector3(0.75f, 1.5f, 0.12f), Palette.ToyTeal, 0.03f, 0.3f, Pattern.Wood, q).Ball(at(0.26f, 0.9f, s * 1.39f), Vector3.one * 0.09f, Palette.Sunny, 0.9f, Pattern.Plain, null, 8);
                    _toy.Cylinder(at(0f, 2.65f, s * 1.26f), 0.24f, 0.08f, Palette.White, 0.3f, Pattern.Plain, q * Quaternion.Euler(90f, 0f, 0f), -1f, 18).Cylinder(at(0f, 2.65f, s * 1.3f), 0.18f, 0.06f, Palette.Glass, 1f, Pattern.Plain, q * Quaternion.Euler(90f, 0f, 0f), -1f, 18);
                }
            }
            else if (i == 1)
            {
                // Stack of pool rings under a parasol.
                Color[] ring = { Palette.ToyOrange, Palette.ToyBlue, Palette.Sunny, Palette.ToyTeal };
                for (int s = 0; s < 4; s++) { Vector3 o = at(0.07f * Mathf.Sin(s * 2.4f), 0.37f + s * 0.64f, 0.07f * Mathf.Cos(s * 2.4f)); float r = 1.4f - s * 0.12f; for (int w = 0; w < 8; w++) _toy.Torus(o, r, 0.36f, (w & 1) == 0 ? ring[s] : Palette.White, 0.55f, Pattern.Rubber, Quaternion.Euler(0f, s * 17f, 0f), w * 45f, w * 45f + 45f, 6); }
                _toy.Cylinder(at(0f, 2.1f, 0f), 0.05f, 4.2f, Palette.White, 0.5f); for (int w = 0; w < 8; w++) { var k = Quaternion.Euler(0f, w * 45f, 0f); Vector3 top = at(0f, 4.25f, 0f), e0 = at(0f, 3.5f, 0f) + k * Quaternion.Euler(0f, -22.5f, 0f) * Vector3.forward * 1.9f, e1 = at(0f, 3.5f, 0f) + k * Quaternion.Euler(0f, 22.5f, 0f) * Vector3.forward * 1.9f; _toy.Panel(top, e0, e1, (w & 1) == 0 ? Palette.ToyOrange : Palette.White, Pattern.Cloth); }
            }
            else
            {
                // Round stone bed with a small tree and hydrangeas.
                _toy.Lathe(at(0f, 0f, 0f), new[] { new Vector2(1.82f, 0f), new Vector2(1.8f, 0.62f), new Vector2(1.86f, 0.66f), new Vector2(1.84f, 0.78f), new Vector2(1.5f, 0.78f), new Vector2(1.48f, 0.66f), new Vector2(0f, 0.68f) }, Palette.Patio, 0.05f, Pattern.Brick, null, 30);
                for (int f = 0; f < 6; f++) { float a = f * 60f; Hydrangea(_toy, p + Polar(a, 1.02f, 0.55f), 0.78f, f); } Tree(_toy, p + Vector3.up * 0.5f, 2.9f, 3.1f, false, Palette.HedgeLight);
            }
            var c = Solid("Landmark", p + Vector3.up * 1.6f, q).AddComponent<CapsuleCollider>(); c.radius = 1.85f; c.height = 4.6f; c.sharedMaterial = Arena.Bouncy;
        }

        void Fence()
        {
            _rot = Quaternion.identity;
            var k = new MeshKit();
            const int n = 30; const float r = 26f;
            float w = 2f * r * Mathf.Tan(Mathf.PI / n);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n; Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 p = Polar(a, r);
                int boards = 9;
                for (int b = 0; b < boards; b++)
                {
                    float x = (b + 0.5f) / boards * w - w * 0.5f, h = 1.55f + 0.05f * ((b * 5 + i * 3) % 4);
                    k.Prism(p + q * new Vector3(x, 0f, 0f), new[] { new Vector2(-w / boards * 0.46f, 0f), new Vector2(w / boards * 0.46f, 0f), new Vector2(w / boards * 0.46f, h - 0.12f), new Vector2(w / boards * 0.3f, h), new Vector2(-w / boards * 0.3f, h), new Vector2(-w / boards * 0.46f, h - 0.12f) }, 0.09f, b % 2 == 0 ? Palette.Wood : Color.Lerp(Palette.Wood, Palette.WoodPale, 0.4f), 0.15f, Pattern.Wood, q);
                }
                k.Box(p + q * new Vector3(0f, 0.4f, -0.09f), new Vector3(w, 0.12f, 0.08f), Palette.WoodDark, 0.02f, 0.15f, Pattern.Wood, q).Box(p + q * new Vector3(0f, 1.2f, -0.09f), new Vector3(w, 0.12f, 0.08f), Palette.WoodDark, 0.02f, 0.15f, Pattern.Wood, q);
                Vector3 post = Polar(a + 180f / n, r / Mathf.Cos(Mathf.PI / n));
                k.Box(post + Vector3.up * 0.92f, new Vector3(0.24f, 1.84f, 0.24f), Palette.WoodDark, 0.04f, 0.2f, Pattern.Wood, q).Ball(post + Vector3.up * 1.92f, Vector3.one * 0.3f, Palette.WoodPale, 0.4f, Pattern.Plain, null, 10);
                SolidBox("Fence", p + q * new Vector3(0f, 0.85f, 0.1f), new Vector3(w + 0.1f, 1.7f, 0.4f), q);
                SolidBox("Keep in", p + q * new Vector3(0f, 6f, 0.35f), new Vector3(w + 0.6f, 14f, 0.5f), q, true, Layers.Bounds);
            }
            k.Spawn("Fence", _root, MaterialLibrary.Toy);
        }

        void Surroundings()
        {
            var k = _outside; var rnd = new System.Random(7);
            System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            // Tall garden hedge behind the fence; here and there it hangs over.
            for (int i = 0; i < 40; i++) { float a = i * 9f; LeafWall(k, Polar(a, 28.4f), Quaternion.Euler(0f, a, 0f), 4.7f, R(2.3f, 2.9f), 1.5f, 0.8f, Palette.Hedge, rnd); }
            for (int i = 0; i < 9; i++) { float a = i * 40f + R(-8f, 8f); for (int j = 0; j < 3; j++) Tuft(k, Polar(a + j * 2.2f, 26.35f + 0.15f * j, 1.75f + 0.2f * (j & 1)), new Vector3(1.3f, 0.8f, 0.9f), 0.42f, Palette.HedgeLight, LeafAtlas.Small, rnd); }
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f + R(-4f, 4f), r = R(33f, 47f); if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 24f || Mathf.Abs(Mathf.DeltaAngle(a, 78f)) < 8f || Mathf.Abs(Mathf.DeltaAngle(a, 302f)) < 8f) continue;
                Tree(k, Polar(a, r), R(5f, 7.6f), R(6f, 8.4f), false, i % 3 == 0 ? Palette.HedgeLight : Palette.Leaf);
            }
            House(k, 180f, 41f); Cottage(k, 38f, 60f, 15f, 6.8f, 9f, Color.Lerp(Palette.Sky, Palette.Patio, 0.6f), Palette.Rubber, 1); Cottage(k, 258f, 60f, 16f, 6.8f, 9f, Color.Lerp(Palette.Terracotta, Palette.Patio, 0.65f), Palette.Roof, 2); Cottage(k, 330f, 62f, 15f, 6.8f, 9f, Palette.Patio, Palette.WoodDark, 0);
            Shed(k, 78f, 36.5f); Shed(k, 302f, 36.5f);
            SpawnOutside();
        }
    }
}
