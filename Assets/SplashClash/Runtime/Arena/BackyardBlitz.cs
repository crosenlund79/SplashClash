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
        protected override void Layout()
        {
            Ground();
            Pool();
            Sectors(i => { Spawn(i); Playground(i); Flank(i); Dressing(i); });
            Fence();
            Surroundings();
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
            // Garden hose snaking along the fence.
            for (int h = 0; h < 14; h++) { Vector3 a = Polar(30f + h * 1.6f, 25.1f + Mathf.Sin(h * 1.3f) * 0.22f, 0.05f), b = Polar(30f + (h + 1) * 1.6f, 25.1f + Mathf.Sin((h + 1) * 1.3f) * 0.22f, 0.05f); _toy.Capsule(a, b, 0.045f, 0.045f, Palette.Mint, 0.7f, Pattern.Plain, 7); }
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
                k.Torus(new Vector3(0f, 0.36f, 0f), 5.2f, 0.4f, Palette.Sky, 0.9f, Pattern.Stripes, null, mid - 43f, mid + 43f, 36, 9f);
                k.Torus(new Vector3(0f, 0.88f, 0f), 5.2f, 0.24f, Palette.Sunny, 0.9f, Pattern.Plain, null, mid - 41f, mid + 41f, 36);
                for (int i = 0; i < 7; i++)
                {
                    float a = (mid - 43f + (i + 0.5f) * 86f / 7f) * Mathf.Deg2Rad;
                    var p = new Vector3(Mathf.Cos(a) * 5.2f, 0.5f, Mathf.Sin(a) * 5.2f);
                    var go = Solid("Pool rim", p, Quaternion.LookRotation(new Vector3(p.x, 0f, p.z)));
                    var c = go.AddComponent<BoxCollider>(); c.size = new Vector3(1.22f, 1.1f, 0.72f); c.sharedMaterial = Arena.Bouncy;
                }
            }
            k.Spawn("Pool rim", _root, MaterialLibrary.Toy);

            // Daisy sprinkler on a small pedestal.
            var st = new GameObject("Sprinkler").transform; st.SetParent(_root, false);
            var sp = st.gameObject.AddComponent<SprinklerStation>();
            _arena.Sprinkler = sp;
            new MeshKit().Lathe(Vector3.zero, new[] { new Vector2(0.75f, 0f), new Vector2(0.75f, 0.14f), new Vector2(0.62f, 0.2f), new Vector2(0.16f, 0.26f), new Vector2(0.13f, 1.3f), new Vector2(0.2f, 1.36f), new Vector2(0f, 1.4f) }, Palette.HedgeLight, 0.7f, Pattern.Plain, null, 24)
                .Ball(new Vector3(0.28f, 0.62f, 0f), new Vector3(0.5f, 0.08f, 0.26f), Palette.Leaf, 0.5f, Pattern.Plain, Quaternion.Euler(0f, 0f, 28f))
                .Ball(new Vector3(-0.28f, 0.8f, 0.05f), new Vector3(0.5f, 0.08f, 0.26f), Palette.Leaf, 0.5f, Pattern.Plain, Quaternion.Euler(0f, 0f, -28f))
                .Spawn("Stem", st, MaterialLibrary.Toy);
            sp.Head = new GameObject("Head").transform; sp.Head.SetParent(st, false); sp.Head.localPosition = new Vector3(0f, 1.5f, 0f);
            new MeshKit().Ball(new Vector3(0f, 0.05f, 0f), new Vector3(0.5f, 0.34f, 0.5f), Palette.Sunny, 0.8f).Spawn("Heart", sp.Head, MaterialLibrary.Toy);
            var petals = new MeshKit();
            for (int i = 0; i < 9; i++) { var q = Quaternion.Euler(0f, i * 40f, 0f); petals.Ball(q * new Vector3(0f, 0f, 0.46f), new Vector3(0.27f, 0.09f, 0.52f), Color.white, 0.7f, Pattern.Plain, q * Quaternion.Euler(-14f, 0f, 0f), 12); }
            sp.Petals = new[] { petals.Spawn("Petals", sp.Head, MaterialLibrary.Toy).GetComponent<Renderer>() };
            var cap = Solid("Sprinkler body", new Vector3(0f, 0.75f, 0f), Quaternion.identity).AddComponent<CapsuleCollider>(); cap.radius = 0.5f; cap.height = 1.7f;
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
            _paint1.Lathe(mound, prof, Palette.Sky, 0.6f, Pattern.Plain, null, 28);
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
                Color c = a > 0 ? Palette.Coral : Palette.Mint;
                _toy.Capsule(p - q * Vector3.right * 1.05f, p + q * Vector3.right * 1.05f, 0.52f, 0.52f, c, 0.9f, Pattern.Plain, 20);
                foreach (float x in new[] { -0.6f, 0f, 0.6f }) _toy.Torus(p + q * Vector3.right * x, 0.5f, 0.07f, Palette.White, 0.9f, Pattern.Plain, q * Quaternion.Euler(0f, 0f, 90f), 0, 360, 22);
                var cap = Solid("Log", p, q).AddComponent<CapsuleCollider>(); cap.direction = 0; cap.height = 3.1f; cap.radius = 0.52f; cap.sharedMaterial = Arena.Bouncy;
            }
            // Bouncy walls shape two narrow passages past the landmark.
            foreach (float a in new[] { 45f, 75f })
            {
                Vector3 p = Polar(a, 18.8f); Quaternion q = Quaternion.Euler(0f, a, 0f);
                Color c = a < 60f ? Palette.Sunny : Palette.Lilac;
                for (int j = 0; j < 3; j++) _toy.Capsule(p + q * new Vector3((j - 1) * 0.95f, 0.45f, 0f), p + q * new Vector3((j - 1) * 0.95f, 1.35f, 0f), 0.5f, 0.45f, j == 1 ? Palette.White : c, 0.9f, Pattern.Plain, 18);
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
                // Picnic table.
                _toy.Box(p + Vector3.up * 0.86f, new Vector3(2.6f, 0.12f, 1.1f), Palette.WoodPale, 0.04f, 0.25f, Pattern.Wood, q);
                foreach (float z in new[] { -0.85f, 0.85f }) _toy.Box(p + q * new Vector3(0f, 0.46f, z), new Vector3(2.6f, 0.1f, 0.34f), Palette.WoodPale, 0.03f, 0.25f, Pattern.Wood, q);
                foreach (float x in new[] { -0.9f, 0.9f }) _toy.Box(p + q * new Vector3(x, 0.42f, 0f), new Vector3(0.14f, 0.84f, 1.7f), Palette.Wood, 0.03f, 0.2f, Pattern.Wood, q);
                // Watermelon and lemonade.
                _toy.Ball(p + q * new Vector3(-0.6f, 1.08f, 0f), new Vector3(0.55f, 0.36f, 0.36f), Palette.Hedge, 0.7f, Pattern.Plain, q);
                _toy.Lathe(p + q * new Vector3(0.5f, 0.92f, 0.1f), new[] { new Vector2(0.11f, 0f), new Vector2(0.15f, 0.36f), new Vector2(0f, 0.34f) }, Palette.Sunny, 0.9f);
            }
            else if (i == 1)
            {
                _toy.Box(p + Vector3.up * 0.4f, new Vector3(2.7f, 0.8f, 1.7f), Palette.Terracotta, 0.12f, 0.3f, Pattern.Plain, q);
                _toy.Box(p + Vector3.up * 0.78f, new Vector3(2.4f, 0.1f, 1.4f), Palette.Trunk, 0.04f, 0.05f, Pattern.Plain, q);
                for (int f = 0; f < 11; f++) Flower(_toy, p + q * new Vector3(-1.05f + (f % 6) * 0.42f, 0.8f, f < 6 ? -0.35f : 0.35f), 0.3f + 0.12f * (f % 3), f);
            }
            else
            {
                // Cool boxes.
                foreach (float x in new[] { -0.72f, 0.72f })
                {
                    _toy.Box(p + q * new Vector3(x, 0.38f, 0f), new Vector3(1.3f, 0.76f, 1.2f), x < 0f ? Palette.Coral : Palette.Sky, 0.1f, 0.6f, Pattern.Plain, q);
                    _toy.Box(p + q * new Vector3(x, 0.86f, 0f), new Vector3(1.36f, 0.22f, 1.26f), Palette.White, 0.08f, 0.6f, Pattern.Plain, q);
                }
            }
            SolidBox("Garden cover", p + Vector3.up * 0.5f, new Vector3(2.75f, 1f, 1.75f), q);
        }

        void Beds(int i, Vector3 p, float a)
        {
            for (int f = 0; f < 5; f++) Flower(_toy, Polar(a + (f - 2) * 1.6f, 25.35f + 0.12f * (f % 2)), 1.0f + 0.35f * ((f * 7 + i) % 3), f + i, 2.4f);
        }

        void Landmark(int i, Vector3 p)
        {
            Quaternion q = Quaternion.Euler(0f, 60f + 180f, 0f);
            System.Func<float, float, float, Vector3> at = (x, y, z) => p + q * new Vector3(x, y, z);
            if (i == 0)
            {
                // Giant rubber duck.
                Color y = Palette.Sunny;
                _toy.Ball(at(0f, 1.0f, -0.2f), new Vector3(3.3f, 2.1f, 3.9f), y, 0.95f, Pattern.Plain, q, 28);
                _toy.Ball(at(0f, 1.6f, -1.9f), new Vector3(1.3f, 1.1f, 1.3f), y, 0.95f, Pattern.Plain, q * Quaternion.Euler(35f, 0f, 0f), 20);
                _toy.Ball(at(0f, 2.75f, 0.85f), new Vector3(1.95f, 1.85f, 1.85f), y, 0.95f, Pattern.Plain, q, 26);
                _toy.Ball(at(0f, 2.55f, 1.85f), new Vector3(1.05f, 0.26f, 0.95f), Palette.Coral, 0.9f, Pattern.Plain, q * Quaternion.Euler(-10f, 0f, 0f), 16);
                _toy.Ball(at(0f, 2.4f, 1.75f), new Vector3(0.85f, 0.2f, 0.75f), Palette.Terracotta, 0.9f, Pattern.Plain, q, 16);
                foreach (float s in new[] { -1f, 1f })
                {
                    _toy.Ball(at(s * 1.55f, 1.25f, -0.3f), new Vector3(0.5f, 1.1f, 1.9f), y, 0.95f, Pattern.Plain, q * Quaternion.Euler(12f, 0f, s * 14f), 18);
                    _toy.Ball(at(s * 0.52f, 3.05f, 1.58f), new Vector3(0.36f, 0.44f, 0.2f), Palette.White, 0.9f, Pattern.Plain, q, 14);
                    _toy.Ball(at(s * 0.5f, 3.05f, 1.67f), new Vector3(0.2f, 0.27f, 0.12f), Palette.Ink, 0.95f, Pattern.Plain, q, 12);
                }
            }
            else if (i == 1)
            {
                // Dropped ice cream.
                _toy.Lathe(at(0f, 0f, 0f), new[] { new Vector2(2.05f, 0f), new Vector2(1.95f, 0.3f), new Vector2(1.5f, 0.55f), new Vector2(0f, 0.6f) }, Palette.Cream, 0.8f, Pattern.Plain, null, 26, true);
                _toy.Ball(at(0f, 1.35f, 0f), new Vector3(3.1f, 2.7f, 3.1f), Palette.Mint, 0.75f, Pattern.Plain, q, 28);
                _toy.Lathe(at(0f, 2.05f, 0f), new[] { new Vector2(1.36f, 0f), new Vector2(1.3f, 0.2f), new Vector2(0.08f, 3.0f), new Vector2(0f, 3.0f) }, Palette.WoodPale, 0.25f, Pattern.Brick, q * Quaternion.Euler(12f, 0f, 9f), 24);
                for (int s = 0; s < 12; s++)
                {
                    float a = s * 2.4f, h = -0.2f + 0.7f * ((s * 0.618f) % 1f), r = Mathf.Sqrt(1f - h * h * 0.5f) * 1.5f;
                    _toy.Capsule(at(Mathf.Cos(a) * r, 1.35f + h * 1.2f, Mathf.Sin(a) * r), at(Mathf.Cos(a + 0.18f) * r, 1.5f + h * 1.2f, Mathf.Sin(a + 0.18f) * r), 0.075f, 0.075f, new[] { Palette.Coral, Palette.Sunny, Palette.Lilac, Palette.White }[s & 3], 0.8f, Pattern.Plain, 8);
                }
            }
            else
            {
                // Flamingo float.
                Color f = Color.Lerp(Palette.Coral, Palette.White, 0.25f);
                _toy.Torus(at(0f, 0.55f, 0f), 1.4f, 0.58f, f, 0.95f, Pattern.Plain, null, 0, 360, 36);
                _toy.Ball(at(0f, 0.5f, 0f), new Vector3(2.2f, 0.9f, 2.2f), Palette.White, 0.7f, Pattern.Plain, q, 18);
                _toy.Capsule(at(0f, 0.9f, 1.35f), at(0f, 2.5f, 1.75f), 0.42f, 0.32f, f, 0.95f, Pattern.Plain, 18);
                _toy.Capsule(at(0f, 2.5f, 1.75f), at(0f, 3.5f, 1.2f), 0.32f, 0.3f, f, 0.95f, Pattern.Plain, 18);
                _toy.Ball(at(0f, 3.65f, 1.35f), new Vector3(0.95f, 0.85f, 1.1f), f, 0.95f, Pattern.Plain, q, 20);
                _toy.Capsule(at(0f, 3.55f, 1.85f), at(0f, 3.2f, 2.15f), 0.2f, 0.07f, Palette.Ink, 0.9f, Pattern.Plain, 12);
                foreach (float s in new[] { -1f, 1f })
                {
                    _toy.Ball(at(s * 0.38f, 3.8f, 1.62f), new Vector3(0.14f, 0.2f, 0.2f), Palette.Ink, 0.95f, Pattern.Plain, q, 10);
                    _toy.Ball(at(s * 1.65f, 1.2f, -0.35f), new Vector3(0.4f, 1.0f, 1.7f), Palette.Coral, 0.9f, Pattern.Plain, q * Quaternion.Euler(18f, 0f, s * 16f), 16);
                }
                _toy.Ball(at(0f, 1.5f, -1.6f), new Vector3(0.9f, 1.1f, 0.5f), Palette.Coral, 0.9f, Pattern.Plain, q * Quaternion.Euler(-28f, 0f, 0f), 16);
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
            // Hedge ring.
            for (int i = 0; i < 60; i++)
            {
                float a = i * 6f, r = 31.5f + R(-0.4f, 0.4f);
                k.Ball(Polar(a, r, 0.9f), new Vector3(R(3.6f, 4.4f), R(2.6f, 3.6f), 2.6f), i % 3 == 0 ? Palette.HedgeLight : Palette.Hedge, 0.05f, Pattern.Foliage, Quaternion.Euler(0f, a, 0f), 14);
            }
            // Round toy trees.
            for (int i = 0; i < 22; i++)
            {
                float a = i * 360f / 22f + R(-5f, 5f), r = R(37f, 47f), h = R(4.5f, 7.5f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, 180f)) < 26f) continue;
                Vector3 p = Polar(a, r);
                k.Capsule(p, p + Vector3.up * h * 0.6f, 0.5f, 0.32f, Palette.Trunk, 0.1f, Pattern.Wood, 10);
                Color c = i % 4 == 0 ? Palette.HedgeLight : Palette.Leaf; float s = R(4f, 6f);
                k.Ball(p + Vector3.up * h, new Vector3(s, s * 0.9f, s), c, 0.05f, Pattern.Foliage, null, 16).Ball(p + new Vector3(s * 0.33f, h - 0.7f, 0.4f), Vector3.one * s * 0.62f, c, 0.05f, Pattern.Foliage, null, 14).Ball(p + new Vector3(-s * 0.32f, h - 0.5f, -0.5f), Vector3.one * s * 0.66f, c, 0.05f, Pattern.Foliage, null, 14);
                if (i % 3 == 0) for (int f = 0; f < 7; f++) k.Ball(p + Vector3.up * h + Quaternion.Euler(R(-60f, 30f), R(0f, 360f), 0f) * Vector3.forward * s * 0.48f, Vector3.one * 0.36f, Palette.Coral, 0.6f, Pattern.Plain, null, 8);
            }
            House(k, 180f, 44f);
            Shed(k, 78f, 36.5f); Shed(k, 302f, 36.5f);
            // Oversized garden things peeking over the fence.
            for (int i = 0; i < 9; i++) Flower(k, Polar(20f + i * 40f, 28.3f), R(2.7f, 3.9f), i, 7.5f);
            _outside.Spawn("Surroundings", _root, MaterialLibrary.Toy);
        }

    }
}
