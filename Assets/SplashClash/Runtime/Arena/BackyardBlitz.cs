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
    public sealed class BackyardBlitz
    {
        Arena _arena;
        Transform _root, _colliders;
        MeshKit _toy, _paint1, _outside;
        readonly List<PaintableSurface> _surfaces = new List<PaintableSurface>();
        Quaternion _rot;
        const float DeckHeight = 2.2f;

        public static Arena Build()
        {
            var b = new BackyardBlitz();
            var go = new GameObject("Backyard Blitz");
            b._arena = go.AddComponent<Arena>();
            b._root = go.transform;
            b._arena.DynamicRoot = b.Child("Dynamic");
            b._colliders = b.Child("Colliders");
            World.Arena = b._arena;
            b.Ground();
            b.Pool();
            b._arena.SpawnCenters = new Vector3[3]; b._arena.SpawnYaw = new float[3];
            for (int i = 0; i < 3; i++) b.Sector(i);
            b.Fence();
            b.Surroundings();
            b._arena.Finish(GameConfig.Active.match, b._surfaces);
            return b._arena;
        }

        Transform Child(string name) { var t = new GameObject(name).transform; t.SetParent(_root, false); return t; }
        Vector3 W(Vector3 local) { return _rot * local; }
        /// <summary>Point in sector space: angle from the spawn axis (clockwise) and distance from the centre.</summary>
        static Vector3 Polar(float deg, float r, float y = 0f) { return new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r); }

        GameObject Solid(string name, Vector3 local, Quaternion rot, int layer = Layers.Arena)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(_colliders, false);
            go.transform.SetPositionAndRotation(W(local), _rot * rot);
            return go;
        }

        BoxCollider SolidBox(string name, Vector3 local, Vector3 size, Quaternion rot, bool bouncy = false, int layer = Layers.Arena)
        {
            var c = Solid(name, local, rot, layer).AddComponent<BoxCollider>();
            c.size = size; if (bouncy) c.sharedMaterial = Arena.Bouncy;
            return c;
        }

        void Paintable(Collider c, int layer) { var p = c.gameObject.AddComponent<PaintableSurface>(); p.layer = layer; _surfaces.Add(p); }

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

        void Sector(int i)
        {
            _rot = Quaternion.Euler(0f, i * 120f, 0f);
            _toy = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
            _paint1 = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
            Spawn(i);
            Playground(i);
            Flank(i);
            _toy.Spawn("Sector " + i, _root, MaterialLibrary.Toy);
            _paint1.Spawn("Decks " + i, _root, MaterialLibrary.Paint(1));
        }

        void Spawn(int i)
        {
            Color c = Palette.Team[i], l = Palette.TeamLight[i], d = Palette.TeamDark[i];
            var at = new Vector3(0f, 0f, 22f);
            _arena.SpawnCenters[i] = W(at); _arena.SpawnYaw[i] = i * 120f + 180f;
            _toy.Disc(at + Vector3.up * 0.025f, 0f, 2.35f, l, 0.5f, Pattern.Plain, 48).Torus(at + Vector3.up * 0.03f, 2.5f, 0.13f, c, 0.85f, Pattern.Plain, null, 0, 360, 48);
            var k = new MeshKit { Root = Matrix4x4.TRS(W(at + Vector3.up * 0.03f), _rot * Quaternion.Euler(-90f, 0f, 180f), Vector3.one) };
            CharacterRig.Symbol(k, Vector3.zero, i, c, 1.25f);
            k.Spawn("Spawn symbol", _root, MaterialLibrary.Toy, false);
            // Inflatable arch behind the pad.
            _toy.Torus(at + new Vector3(0f, 0.3f, 2.1f), 3.5f, 0.42f, c, 0.9f, Pattern.Stripes, Quaternion.Euler(-90f, 0f, 0f), 0f, 180f, 30, 7f);
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                _toy.Cylinder(at + new Vector3(x, 0.2f, 2.1f), 0.62f, 0.4f, d, 0.8f);
                SolidBox("Arch foot", at + new Vector3(x, 1f, 2.1f), new Vector3(0.95f, 2f, 0.95f), Quaternion.identity, true);
            }
            var sign = new MeshKit { Root = Matrix4x4.TRS(W(at + new Vector3(0f, 4.5f, 2.1f)), _rot * Quaternion.Euler(0f, 180f, 0f), Vector3.one) };
            sign.Cylinder(Vector3.zero, 0.75f, 0.3f, Palette.White, 0.8f, Pattern.Plain, Quaternion.Euler(90f, 0f, 0f), -1f, 28);
            CharacterRig.Symbol(sign, new Vector3(0f, 0f, 0.17f), i, c, 0.5f);
            sign.Spawn("Team sign", _root, MaterialLibrary.Toy);
            // Picket screens shield the pad from long shots.
            foreach (float x in new[] { -4.3f, 4.3f })
            {
                Pickets(_toy, new Vector3(x, 0f, 18.9f), Quaternion.Euler(0f, x > 0 ? 14f : -14f, 0f), 2.5f, 1.15f, Palette.White);
                SolidBox("Picket screen", new Vector3(x, 0.58f, 18.9f), new Vector3(2.5f, 1.16f, 0.22f), Quaternion.Euler(0f, x > 0 ? 14f : -14f, 0f));
            }
        }

        static void Pickets(MeshKit k, Vector3 at, Quaternion rot, float width, float height, Color c)
        {
            int n = Mathf.RoundToInt(width / 0.34f);
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) / n * width - width * 0.5f;
                k.Prism(at + rot * new Vector3(x, 0f, 0f), new[] { new Vector2(-0.12f, 0.04f), new Vector2(0.12f, 0.04f), new Vector2(0.12f, height - 0.14f), new Vector2(0f, height), new Vector2(-0.12f, height - 0.14f) }, 0.07f, c, 0.35f, Pattern.Plain, rot);
            }
            k.Box(at + rot * new Vector3(0f, height * 0.3f, 0.06f), new Vector3(width, 0.1f, 0.05f), c, 0.02f, 0.3f, Pattern.Plain, rot);
            k.Box(at + rot * new Vector3(0f, height * 0.72f, 0.06f), new Vector3(width, 0.1f, 0.05f), c, 0.02f, 0.3f, Pattern.Plain, rot);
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

        /// <summary>Wedge whose high edge touches <paramref name="top"/> (at deck height) and runs down along +Z of rot.</summary>
        void Ramp(Vector3 top, Quaternion rot, float length, float width, Color c, Pattern p)
        {
            // Prism outline lies in XY and is extruded along Z, so turn it to run along the ramp direction.
            Quaternion q = rot * Quaternion.Euler(0f, -90f, 0f);
            var outline = new[] { new Vector2(0f, 0f), new Vector2(length, 0f), new Vector2(length, 0.02f), new Vector2(0f, DeckHeight) };
            _paint1.Prism(top, outline, width, c, p == Pattern.Wood ? 0.2f : 0.8f, p, q);
            var go = Solid("Ramp", top, q);
            var m = go.AddComponent<MeshCollider>();
            m.convex = true; m.sharedMesh = new MeshKit().Prism(Vector3.zero, outline, width, c).Build("Ramp collider");
            Paintable(m, 1);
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

        static void Flower(MeshKit k, Vector3 at, float h, int kind, float size = 1f)
        {
            Color c = new[] { Palette.Sunny, Palette.White, Palette.Lilac, Palette.Coral }[kind & 3];
            k.Capsule(at, at + Vector3.up * h, 0.025f * size, 0.02f * size, Palette.Leaf, 0.2f, Pattern.Plain, 6);
            for (int j = 0; j < 6; j++) { var q = Quaternion.Euler(0f, j * 60f, 0f); k.Ball(at + Vector3.up * h + q * new Vector3(0f, 0f, 0.085f * size), new Vector3(0.09f, 0.04f, 0.13f) * size, c, 0.4f, Pattern.Plain, q, 8); }
            k.Ball(at + Vector3.up * (h + 0.015f), new Vector3(0.1f, 0.07f, 0.1f) * size, (kind & 3) == 0 ? Palette.Trunk : Palette.Sunny, 0.4f, Pattern.Plain, null, 8);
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

        void Barrel(Vector3 p)
        {
            var go = new GameObject("Splash barrel") { layer = Layers.Prop };
            go.transform.SetParent(_root, false); go.transform.position = W(p);
            var b = go.AddComponent<SplashBarrel>();
            var k = new MeshKit()
                .Lathe(Vector3.zero, new[] { new Vector2(0.36f, 0f), new Vector2(0.45f, 0.35f), new Vector2(0.46f, 0.6f), new Vector2(0.38f, 1.02f), new Vector2(0.33f, 1.04f), new Vector2(0.33f, 0.94f), new Vector2(0f, 0.94f) }, Palette.Sky, 0.6f, Pattern.Plain, null, 22)
                .Torus(new Vector3(0f, 0.2f, 0f), 0.42f, 0.035f, Palette.White, 0.6f, Pattern.Plain, null, 0, 360, 24)
                .Torus(new Vector3(0f, 0.82f, 0f), 0.425f, 0.035f, Palette.White, 0.6f, Pattern.Plain, null, 0, 360, 24)
                .Cylinder(new Vector3(0f, 0.95f, 0f), 0.33f, 0.05f, Palette.Water, 1f);
            for (int j = 0; j < 3; j++)
            {
                var q = Quaternion.Euler(0f, j * 120f, 0f);
                k.Ball(q * new Vector3(0f, 0.48f, 0.445f), new Vector3(0.24f, 0.24f, 0.05f), Palette.White, 0.7f, Pattern.Plain, q, 14);
                k.Prism(q * new Vector3(0f, 0.5f, 0.45f), new[] { new Vector2(-0.1f, 0.05f), new Vector2(0.1f, 0.05f), new Vector2(0f, 0.27f) }, 0.035f, Palette.White, 0.7f, Pattern.Plain, q);
            }
            b.Visual = k.Spawn("Visual", go.transform, MaterialLibrary.Toy).transform;
            var c = go.AddComponent<CapsuleCollider>(); c.center = new Vector3(0f, 0.52f, 0f); c.radius = 0.44f; c.height = 1.08f; b.Body = c;
            var o = go.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Capsule; o.radius = 0.45f; o.height = 1.1f; o.center = c.center; o.carving = true; b.Obstacle = o;
            _arena.Barrels.Add(b);
        }

        void Station(Vector3 p, float a)
        {
            var go = new GameObject("Refill station"); go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(W(p), _rot * Quaternion.Euler(0f, a + 180f, 0f));
            var s = go.AddComponent<RefillStation>();
            new MeshKit()
                .Torus(new Vector3(0f, 0.03f, 0f), s.Range - 0.1f, 0.06f, Palette.Water, 0.9f, Pattern.Plain, null, 0, 360, 44)
                .Lathe(Vector3.zero, new[] { new Vector2(0.72f, 0f), new Vector2(0.72f, 0.5f), new Vector2(0.6f, 0.6f), new Vector2(0.55f, 0.6f), new Vector2(0f, 0.62f) }, Palette.White, 0.7f, Pattern.Plain, null, 26)
                .Lathe(new Vector3(0f, 0.6f, 0f), new[] { new Vector2(0.5f, 0f), new Vector2(0.58f, 0.2f), new Vector2(0.58f, 0.95f), new Vector2(0.4f, 1.25f), new Vector2(0.16f, 1.35f), new Vector2(0f, 1.36f) }, Palette.Sky, 1f, Pattern.Plain, null, 26, true)
                .Torus(new Vector3(0f, 0.95f, 0f), 0.585f, 0.03f, Palette.White, 0.7f, Pattern.Plain, null, 0, 360, 28).Torus(new Vector3(0f, 1.3f, 0f), 0.585f, 0.03f, Palette.White, 0.7f, Pattern.Plain, null, 0, 360, 28)
                .Capsule(new Vector3(0f, 0.38f, 0.7f), new Vector3(0f, 0.38f, 0.95f), 0.07f, 0.07f, Palette.Coral, 0.7f).Capsule(new Vector3(0f, 0.38f, 0.95f), new Vector3(0f, 0.24f, 0.98f), 0.07f, 0.08f, Palette.Coral, 0.7f)
                .Spawn("Tank", go.transform, MaterialLibrary.Toy);
            s.Bobber = new GameObject("Marker").transform; s.Bobber.SetParent(go.transform, false);
            var k = new MeshKit().Ball(Vector3.zero, new Vector3(0.52f, 0.52f, 0.3f), Palette.Sky, 1f).Lathe(new Vector3(0f, 0.1f, 0f), new[] { new Vector2(0.235f, 0f), new Vector2(0f, 0.42f) }, Palette.Sky, 1f);
            k.Spawn("Drop", s.Bobber, MaterialLibrary.Toy);
            var c = Solid("Station body", p + Vector3.up, Quaternion.identity).AddComponent<CapsuleCollider>(); c.radius = 0.68f; c.height = 2.4f;
            _arena.Stations.Add(s);
        }

        void BeachBall(Vector3 p, int i)
        {
            var go = new GameObject("Beach ball") { layer = Layers.Prop };
            go.transform.SetParent(_root, false); go.transform.position = p;
            var k = new MeshKit().Ball(Vector3.zero, Vector3.one * 1.3f, Palette.White, 0.9f, Pattern.Plain, null, 24);
            for (int j = 0; j < 3; j++) k.Ball(Quaternion.Euler(0f, j * 120f, 0f) * new Vector3(0f, 0f, 0.012f), new Vector3(0.62f, 1.31f, 1.31f), new[] { Palette.Coral, Palette.Sky, Palette.Sunny }[j], 0.9f, Pattern.Plain, Quaternion.Euler(0f, j * 60f, 0f), 24);
            k.Spawn("Visual", go.transform, MaterialLibrary.Toy);
            var c = go.AddComponent<SphereCollider>(); c.radius = 0.65f; c.sharedMaterial = Arena.Bouncy;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 1.2f; rb.linearDamping = 0.35f; rb.angularDamping = 0.4f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            _arena.AddToy(rb);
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

        static void House(MeshKit k, float a, float r)
        {
            Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 o = Polar(a, r);
            System.Func<float, float, float, Vector3> P = (x, y, z) => o + q * new Vector3(x, y, z);
            k.Box(P(0f, 4f, 0f), new Vector3(22f, 8f, 8f), Palette.Wall, 0.1f, 0.1f, Pattern.Plain, q);
            k.Prism(P(0f, 8f, 0f), new[] { new Vector2(-5.2f, 0f), new Vector2(5.2f, 0f), new Vector2(0f, 4.6f) }, 24f, Palette.Roof, 0.15f, Pattern.Brick, q * Quaternion.Euler(0f, 90f, 0f));
            k.Box(P(7f, 12.4f, 0f), new Vector3(1.6f, 3.4f, 1.6f), Palette.Terracotta, 0.05f, 0.1f, Pattern.Brick, q);
            for (int i = 0; i < 8; i++)
            {
                float x = -8.2f + (i % 4) * 5.4f, y = i < 4 ? 5.8f : 2.4f;
                if (i == 6) continue;
                k.Box(P(x, y, -4f), new Vector3(2.4f, 2.1f, 0.25f), Palette.White, 0.05f, 0.4f, Pattern.Plain, q).Box(P(x, y, -4.1f), new Vector3(2f, 1.7f, 0.2f), Palette.Sky, 0.03f, 1f, Pattern.Plain, q).Box(P(x, y, -4.22f), new Vector3(0.1f, 1.7f, 0.06f), Palette.White, 0.02f, 0.4f, Pattern.Plain, q);
                foreach (float s in new[] { -1f, 1f }) k.Box(P(x + s * 1.65f, y, -4.1f), new Vector3(0.75f, 2.1f, 0.14f), Palette.Mint, 0.04f, 0.3f, Pattern.Plain, q);
                if (i < 4) { k.Box(P(x, y - 1.25f, -4.35f), new Vector3(2.3f, 0.4f, 0.55f), Palette.Terracotta, 0.06f, 0.2f, Pattern.Plain, q); for (int f = 0; f < 5; f++) k.Ball(P(x - 0.9f + f * 0.45f, y - 0.9f, -4.4f), Vector3.one * 0.45f, f % 2 == 0 ? Palette.Coral : Palette.White, 0.2f, Pattern.Plain, null, 8); }
            }
            k.Box(P(2.6f, 1.7f, -4.05f), new Vector3(2.1f, 3.4f, 0.25f), Palette.Coral, 0.06f, 0.5f, Pattern.Plain, q).Ball(P(3.3f, 1.7f, -4.25f), Vector3.one * 0.22f, Palette.Sunny, 0.9f);
        }

        static void Shed(MeshKit k, float a, float r)
        {
            Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 o = Polar(a, r);
            k.Box(o + Vector3.up * 1.7f, new Vector3(5f, 3.4f, 3.6f), Palette.Sky, 0.06f, 0.15f, Pattern.Wood, q);
            k.Prism(o + Vector3.up * 3.4f, new[] { new Vector2(-2.4f, 0f), new Vector2(2.4f, 0f), new Vector2(0f, 1.7f) }, 5.6f, Palette.Roof, 0.15f, Pattern.Plain, q * Quaternion.Euler(0f, 90f, 0f));
            k.Box(o + q * new Vector3(0f, 2.2f, -1.82f), new Vector3(1.4f, 1.1f, 0.1f), Palette.White, 0.04f, 0.5f, Pattern.Plain, q);
        }
    }
}
