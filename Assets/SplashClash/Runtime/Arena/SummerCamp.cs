using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Close and crooked. Cabins break every long line of sight, canoe racks squeeze the lanes, and the only quick refill
    /// stands under the water tower in the middle of the square. Heavy short-range equipment and corners decide fights.
    /// </summary>
    public sealed class SummerCamp : ArenaBuilder
    {
        protected override ArenaId Id { get { return ArenaId.SummerCamp; } }
        protected override float Radius { get { return 25f; } }
        static readonly Color Earth = new Color(0.80f, 0.66f, 0.49f), Pine = new Color(0.25f, 0.47f, 0.34f), Log = new Color(0.66f, 0.45f, 0.28f);

        protected override void Layout()
        {
            Ground(Earth, Pattern.Dirt, 9.6f, Color.Lerp(Palette.GrassLight, Pine, 0.24f));
            WaterTower();
            Sectors(i => { Spawn(i, 21.4f); Trails(); Square(i); Hall(i); Bunk(i); Terrace(i); Fringe(i); });
            Boundary(30, 25.5f, 2.0f, Palisade);
            Surroundings();
            _arena.Zones.Add(new Arena.Zone(Vector3.zero, 4.6f));
            for (int i = 0; i < 3; i++)
            {
                _rot = Quaternion.Euler(0f, i * 120f, 0f);
                _arena.Zones.Add(new Arena.Zone(W(Polar(60f, 15.6f)), 3.2f)); _arena.Zones.Add(new Arena.Zone(W(Polar(-26f, 13.4f, DeckHeight)), 2.7f));
                _arena.SoloSpawns.Add(W(Polar(60f, 21.6f)));
            }
            _rot = Quaternion.identity;
        }

        void WaterTower()
        {
            _toy = new MeshKit();
            for (int i = 0; i < 4; i++)
            {
                float a = 45f + i * 90f; Vector3 b = Polar(a, 2.35f), t = Polar(a, 1.7f, 4.3f);
                _toy.Capsule(b, t, 0.16f, 0.14f, Log, 0.15f, Pattern.Wood, 10); SolidBox("Tower leg", Vector3.Lerp(b, t, 0.36f) , new Vector3(0.36f, 3.1f, 0.36f), Quaternion.Euler(0f, a, 0f));
                Vector3 b2 = Polar(a + 90f, 2.12f, 1.5f), t2 = Polar(a, 1.85f, 3.5f); _toy.Capsule(b2, t2, 0.06f, 0.06f, Palette.WoodPale, 0.15f, Pattern.Wood, 6);
            }
            _toy.Cylinder(Vector3.up * 4.4f, 2.5f, 0.22f, Palette.WoodPale, 0.2f, Pattern.Wood, null, -1f, 26).Cylinder(Vector3.up * 5.9f, 2.05f, 2.9f, Color.Lerp(Palette.Sky, Palette.White, 0.15f), 0.4f, Pattern.Wood, null, 1.95f, 26);
            foreach (float y in new[] { 4.9f, 5.9f, 6.9f }) _toy.Torus(Vector3.up * y, 2.04f, 0.06f, Palette.Rubber, 0.5f, Pattern.Plain, null, 0f, 360f, 30);
            _toy.Lathe(Vector3.up * 7.3f, new[] { new Vector2(2.4f, 0f), new Vector2(2.35f, 0.12f), new Vector2(0.1f, 1.5f), new Vector2(0f, 1.52f) }, Palette.Roof, 0.2f, Pattern.Shingle, null, 20).Ball(Vector3.up * 8.95f, Vector3.one * 0.36f, Palette.Sunny, 0.9f);
            for (int s = 0; s < 3; s++) { Quaternion q = Quaternion.Euler(0f, s * 120f + 60f, 0f); _toy.Ball(q * new Vector3(0f, 5.8f, 2.02f), new Vector3(1.3f, 1.3f, 0.12f), Palette.White, 0.4f, Pattern.Plain, q).Ball(q * new Vector3(0f, 5.65f, 2.08f), new Vector3(0.62f, 0.62f, 0.12f), Palette.Team[0], 0.7f, Pattern.Plain, q).Prism(q * new Vector3(0f, 5.72f, 2.11f), new[] { new Vector2(-0.27f, 0.1f), new Vector2(0.27f, 0.1f), new Vector2(0f, 0.62f) }, 0.08f, Palette.Team[0], 0.7f, Pattern.Plain, q); }
            var tank = Solid("Tower tank", Vector3.up * 6.4f, Quaternion.identity).AddComponent<CapsuleCollider>(); tank.radius = 2.2f; tank.height = 4.4f;
            Station(Vector3.zero, 0f);
            _toy.Spawn("Water tower", _root, MaterialLibrary.Toy);
        }

        void Trails()
        {
            var k = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
            k.Box(new Vector3(0f, 0.004f, 15.2f), new Vector3(3.2f, 0.02f, 12.6f), Earth, 0.004f, 0.05f, Pattern.Dirt).Box(Polar(60f, 16.8f, 0.004f), new Vector3(2.4f, 0.02f, 15.4f), Earth, 0.004f, 0.05f, Pattern.Dirt, Quaternion.Euler(0f, 60f, 0f));
            for (int i = 0; i < 13; i++) { float a = -60f + i * 10f; k.Box(Polar(a, 18.9f, 0.002f), new Vector3(3.6f, 0.02f, 1.9f), Color.Lerp(Earth, Palette.GrassDark, 0.2f), 0.004f, 0.05f, Pattern.Dirt, Quaternion.Euler(0f, a, 0f)); }
            k.Spawn("Trails", _root, MaterialLibrary.Paint(0), false);
        }

        /// <summary>Log benches round the square: knee-high cover with gaps.</summary>
        void Square(int i)
        {
            foreach (float a in new[] { -33f, 33f })
            {
                Vector3 p = Polar(a, 6.9f, 0.42f); Quaternion q = Quaternion.Euler(0f, a, 0f);
                _toy.Capsule(p - q * Vector3.right * 1.25f, p + q * Vector3.right * 1.25f, 0.42f, 0.4f, Log, 0.1f, Pattern.Wood, 14);
                foreach (float x in new[] { -1.62f, 1.62f }) _toy.Cylinder(p + q * Vector3.right * x, 0.3f, 0.06f, Palette.WoodPale, 0.1f, Pattern.Plain, q * Quaternion.Euler(0f, 0f, 90f));
                var c = Solid("Log", p, q).AddComponent<CapsuleCollider>(); c.direction = 0; c.height = 3.35f; c.radius = 0.43f;
            }
            // Totem: the landmark that tells the lanes apart.
            Vector3 t = Polar(0f, 9.2f); Quaternion f = Quaternion.Euler(0f, 180f, 0f); Color[] tone = { Palette.Coral, Palette.Mint, Palette.Lilac, Palette.Sunny, Palette.Sky };
            for (int s = 0; s < 3; s++)
            {
                Color c = tone[(i * 2 + s) % 5]; float y = 0.55f + s * 1.05f; _toy.Cylinder(t + Vector3.up * y, 0.44f - s * 0.04f, 1.03f, c, 0.35f, Pattern.Wood, null, -1f, 16);
                foreach (float x in new[] { -0.16f, 0.16f }) _toy.Ball(t + new Vector3(x, y + 0.15f, -0.4f + s * 0.04f), new Vector3(0.22f, 0.26f, 0.12f), Palette.White, 0.6f, Pattern.Plain, null, 10).Ball(t + new Vector3(x, y + 0.13f, -0.46f + s * 0.04f), new Vector3(0.1f, 0.14f, 0.06f), Palette.Ink, 0.8f, Pattern.Plain, null, 8);
                _toy.Lathe(t + new Vector3(0f, y - 0.06f, -0.4f + s * 0.04f), new[] { new Vector2(0.11f, 0f), new Vector2(0f, 0.26f) }, Palette.Sunny, 0.5f, Pattern.Plain, Quaternion.Euler(-90f, 0f, 0f), 10);
            }
            foreach (float x in new[] { -1f, 1f }) _toy.Ball(t + new Vector3(x * 0.85f, 2.75f, 0f), new Vector3(1.25f, 0.5f, 0.12f), tone[(i + 3) % 5], 0.3f, Pattern.Plain, Quaternion.Euler(0f, 0f, x * 18f), 12);
            SolidBox("Totem", t + Vector3.up * 1.6f, new Vector3(0.86f, 3.2f, 0.86f), f);
            // Canoes on a rack split the lane in two alleys.
            Vector3 r = Polar(0f, 14.2f);
            foreach (float y in new[] { 0.55f, 1.15f })
            {
                Color c = y < 1f ? Palette.Coral : Palette.Sunny; Vector3 b = r + Vector3.up * y;
                _toy.Ball(b, new Vector3(0.95f, 0.56f, 4.3f), c, 0.5f, Pattern.Plain, null, 18).Box(b + Vector3.up * 0.02f, new Vector3(1.0f, 0.05f, 1.2f), Palette.White, 0.02f, 0.5f);
            }
            foreach (float z in new[] { -1.2f, 1.2f }) foreach (float x in new[] { -0.55f, 0.55f }) _toy.Box(r + new Vector3(x, 0.75f, z), new Vector3(0.12f, 1.5f, 0.12f), Log, 0.02f, 0.1f, Pattern.Wood);
            SolidBox("Canoe rack", r + Vector3.up * 0.75f, new Vector3(1.15f, 1.5f, 3.6f), Quaternion.identity);
            Barrel(Polar(47f, 9.0f)); Barrel(Polar(-47f, 9.0f)); Barrel(Polar(11f, 11.0f));
        }

        void Wall(Vector3 o, Quaternion q, Vector3 c, Vector3 size, Color col) { _toy.Box(o + q * c, size, col, 0.04f, 0.12f, Pattern.Wood, q); SolidBox("Cabin wall", o + q * c, size, q); }

        /// <summary>Mess hall you can run through: two doors, two long windows.</summary>
        void Hall(int i)
        {
            Quaternion q = Quaternion.Euler(0f, 60f, 0f); Vector3 o = Polar(60f, 15.6f); const float w = 7.0f, d = 5.0f, h = 2.8f, t = 0.24f, door = 2.1f;
            Color col = new[] { Palette.Terracotta, Color.Lerp(Palette.Sky, Palette.Rubber, 0.25f), Color.Lerp(Palette.Leaf, Palette.WoodDark, 0.2f) }[i]; col = Color.Lerp(col, Log, 0.25f);
            foreach (float s in new[] { -1f, 1f })
            {
                foreach (float x in new[] { -1f, 1f }) Wall(o, q, new Vector3(x * (w + door) * 0.25f, h * 0.5f, s * d * 0.5f), new Vector3((w - door) * 0.5f, h, t), col);
                Wall(o, q, new Vector3(0f, 2.55f, s * d * 0.5f), new Vector3(door, 0.5f, t), col);
                Wall(o, q, new Vector3(s * w * 0.5f, 0.52f, 0f), new Vector3(t, 1.04f, d - t), col); Wall(o, q, new Vector3(s * w * 0.5f, 2.5f, 0f), new Vector3(t, 0.6f, d - t), col);
                foreach (float z in new[] { -1f, 1f }) Wall(o, q, new Vector3(s * w * 0.5f, 1.6f, z * (d * 0.5f - 0.45f)), new Vector3(t, 1.2f, 0.66f), col);
                _toy.Box(o + q * new Vector3(s * w * 0.5f, 1.06f, 0f), new Vector3(0.4f, 0.09f, 3.6f), Palette.White, 0.03f, 0.4f, Pattern.Plain, q);
                foreach (float x in new[] { -1f, 1f }) _toy.Box(o + q * new Vector3(x * (door * 0.5f + 0.06f), 1.15f, s * d * 0.5f), new Vector3(0.14f, 2.3f, 0.34f), Palette.White, 0.03f, 0.4f, Pattern.Plain, q);
                // Sign above each door.
                _toy.Box(o + q * new Vector3(0f, 3.1f, s * (d * 0.5f + 0.32f)), new Vector3(2.5f, 0.72f, 0.12f), Palette.WoodPale, 0.04f, 0.2f, Pattern.Wood, q * Quaternion.Euler(s * 8f, 0f, 0f));
                for (int k = 0; k < 3; k++) _toy.Ball(o + q * new Vector3((k - 1) * 0.66f, 3.1f, s * (d * 0.5f + 0.4f)), new Vector3(0.38f, 0.38f, 0.07f), new[] { Palette.Coral, Palette.Sunny, Palette.Sky }[(k + i) % 3], 0.5f, Pattern.Plain, q, 12);
            }
            Gable(o, q, w, d, h, new[] { Palette.Roof, Palette.Rubber, Palette.WoodDark }[i]);
            // A long table inside is the only cover.
            _toy.Box(o + q * new Vector3(1.75f, 0.8f, 0f), new Vector3(0.9f, 0.1f, 2.5f), Palette.WoodPale, 0.03f, 0.2f, Pattern.Wood, q); foreach (float z in new[] { -1f, 1f }) _toy.Box(o + q * new Vector3(1.75f, 0.4f, z), new Vector3(0.7f, 0.76f, 0.12f), Palette.Wood, 0.02f, 0.2f, Pattern.Wood, q);
            SolidBox("Table", o + q * new Vector3(1.75f, 0.43f, 0f), new Vector3(0.9f, 0.86f, 2.5f), q);
            for (int s = 0; s < 3; s++) _toy.Lathe(o + q * new Vector3(1.75f, 0.85f, -0.8f + s * 0.8f), new[] { new Vector2(0.09f, 0f), new Vector2(0.12f, 0.2f), new Vector2(0f, 0.19f) }, new[] { Palette.Coral, Palette.Sunny, Palette.Mint }[s], 0.8f, Pattern.Plain, null, 10);
        }

        /// <summary>Steep roof: tall enough to stop lobs, too steep to stand on.</summary>
        void Gable(Vector3 o, Quaternion q, float w, float d, float h, Color c)
        {
            var outline = new[] { new Vector2(-d * 0.5f - 0.4f, 0f), new Vector2(d * 0.5f + 0.4f, 0f), new Vector2(0f, d * 0.5f + 1.1f) }; Quaternion r = q * Quaternion.Euler(0f, 90f, 0f);
            _toy.Prism(o + Vector3.up * h, outline, w + 0.7f, c, 0.12f, Pattern.Shingle, r); _toy.Box(o + Vector3.up * (h + d * 0.5f + 1.08f), new Vector3(w + 0.8f, 0.16f, 0.26f), Palette.WoodPale, 0.04f, 0.2f, Pattern.Wood, q);
            var m = Solid("Cabin roof", o + Vector3.up * h, r).AddComponent<MeshCollider>(); m.convex = true; m.sharedMesh = new MeshKit().Prism(Vector3.zero, outline, w + 0.7f, c).Build("Gable collider");
        }

        /// <summary>Closed bunkhouse: pure cover, with a porch step.</summary>
        void Bunk(int i)
        {
            Quaternion q = Quaternion.Euler(0f, 26f + 90f, 0f); Vector3 o = Polar(26f, 14.0f); const float w = 4.4f, d = 3.7f, h = 2.5f;
            Color col = Color.Lerp(new[] { Palette.Mint, Palette.Coral, Palette.Sunny }[i], Log, 0.35f);
            _toy.Box(o + Vector3.up * h * 0.5f, new Vector3(w, h, d), col, 0.06f, 0.12f, Pattern.Wood, q); SolidBox("Bunkhouse", o + Vector3.up * h * 0.5f, new Vector3(w, h, d), q); Gable(o, q, w, d, h, Palette.WoodDark);
            foreach (float s in new[] { -1f, 1f })
            {
                _toy.Box(o + q * new Vector3(0f, 1.05f, s * d * 0.5f), new Vector3(1.05f, 2.1f, 0.12f), Palette.WoodDark, 0.03f, 0.2f, Pattern.Wood, q).Ball(o + q * new Vector3(0.36f, 1.05f, s * (d * 0.5f + 0.09f)), Vector3.one * 0.12f, Palette.Sunny, 0.9f, Pattern.Plain, null, 8);
                foreach (float x in new[] { -1.45f, 1.45f }) _toy.Box(o + q * new Vector3(x, 1.45f, s * d * 0.5f), new Vector3(0.95f, 0.95f, 0.1f), Palette.White, 0.03f, 0.4f, Pattern.Plain, q).Box(o + q * new Vector3(x, 1.45f, s * (d * 0.5f + 0.03f)), new Vector3(0.75f, 0.75f, 0.1f), Palette.Sky, 0.02f, 1f, Pattern.Plain, q);
            }
        }

        /// <summary>Boathouse with a flat roof reached by ramps from both ends.</summary>
        void Terrace(int i)
        {
            Quaternion q = Quaternion.Euler(0f, -26f, 0f); Vector3 o = Polar(-26f, 13.4f); const float w = 4.2f, d = 3.8f;
            Color col = Color.Lerp(new[] { Palette.Sky, Palette.Lilac, Palette.Mint }[i], Log, 0.3f);
            _toy.Box(o + Vector3.up * (DeckHeight - 0.26f) * 0.5f, new Vector3(w - 0.3f, DeckHeight - 0.26f, d - 0.3f), col, 0.05f, 0.12f, Pattern.Wood, q);
            SolidBox("Boathouse", o + Vector3.up * (DeckHeight - 0.27f) * 0.5f, new Vector3(w - 0.3f, DeckHeight - 0.27f, d - 0.3f), q);
            _paint1.Box(o + Vector3.up * (DeckHeight - 0.13f), new Vector3(w, 0.26f, d), Palette.WoodPale, 0.03f, 0.2f, Pattern.Wood, q); Paintable(SolidBox("Terrace", o + Vector3.up * (DeckHeight - 0.13f), new Vector3(w, 0.26f, d), q), 1);
            Ramp(o + q * new Vector3(0f, 0f, d * 0.5f), q, 4.3f, 1.8f, Palette.WoodPale, Pattern.Wood); Ramp(o + q * new Vector3(-w * 0.5f, 0f, 0f), q * Quaternion.Euler(0f, -90f, 0f), 4.3f, 1.8f, Palette.WoodPale, Pattern.Wood);
            foreach (float s in new[] { -1f, 1f }) { _toy.Cylinder(o + q * new Vector3(s * (w * 0.5f - 0.12f), DeckHeight + 0.5f, -d * 0.5f + 0.12f), 0.07f, 1f, Palette.White, 0.5f); }
            _toy.Box(o + q * new Vector3(0f, DeckHeight + 0.42f, -d * 0.5f + 0.1f), new Vector3(w - 0.3f, 0.6f, 0.09f), Palette.White, 0.03f, 0.4f, Pattern.Wood, q); SolidBox("Terrace rail", o + q * new Vector3(0f, DeckHeight + 0.36f, -d * 0.5f + 0.1f), new Vector3(w - 0.2f, 0.72f, 0.14f), q);
            // Life rings and crossed oars on the wall facing the square.
            _toy.Torus(o + q * new Vector3(0f, 1.15f, -d * 0.5f + 0.1f), 0.42f, 0.12f, Palette.White, 0.6f, Pattern.Plain, q * Quaternion.Euler(90f, 0f, 0f), 0f, 360f, 22);
            foreach (float s in new[] { -1f, 1f }) _toy.Capsule(o + q * new Vector3(s * 1.5f, 0.2f, -d * 0.5f + 0.08f), o + q * new Vector3(s * 0.75f, 1.8f, -d * 0.5f + 0.08f), 0.045f, 0.045f, Palette.WoodPale, 0.2f, Pattern.Wood, 6);
        }

        void Fringe(int i)
        {
            // Tents by the outer trail.
            foreach (float a in new[] { 40f, -43f })
            {
                Vector3 p = Polar(a, 21.6f); Quaternion q = Quaternion.Euler(0f, a, 0f); Color c = a > 0f ? Palette.Sunny : Palette.Coral; var outline = new[] { new Vector2(-1.45f, 0f), new Vector2(1.45f, 0f), new Vector2(0f, 1.95f) };
                _toy.Prism(p, outline, 3f, c, 0.15f, Pattern.Plain, q).Prism(p - q * Vector3.forward * 0.02f, new[] { new Vector2(-0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1.45f) }, 3.02f, Palette.WoodDark, 0.05f, Pattern.Plain, q);
                _toy.Capsule(p + q * new Vector3(0f, 1.97f, -1.6f), p + q * new Vector3(0f, 1.97f, 1.6f), 0.05f, 0.05f, Palette.White, 0.4f, Pattern.Plain, 6);
                var m = Solid("Tent", p, q).AddComponent<MeshCollider>(); m.convex = true; m.sharedMesh = new MeshKit().Prism(Vector3.zero, outline, 3f, c).Build("Tent collider");
            }
            // Split-rail fences shield the way out of the base.
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 p = Polar(s * 23f, 18.4f); Quaternion q = Quaternion.Euler(0f, s * 35f, 0f);
                foreach (float x in new[] { -1.5f, 0f, 1.5f }) _toy.Cylinder(p + q * new Vector3(x, 0.6f, 0f), 0.1f, 1.2f, Log, 0.1f, Pattern.Wood, null, -1f, 10);
                foreach (float y in new[] { 0.35f, 0.7f, 1.02f }) _toy.Capsule(p + q * new Vector3(-1.75f, y, 0f), p + q * new Vector3(1.75f, y + 0.03f, 0f), 0.085f, 0.07f, Palette.Wood, 0.1f, Pattern.Wood, 8);
                SolidBox("Rail fence", p + Vector3.up * 0.58f, new Vector3(3.4f, 1.16f, 0.26f), q);
            }
            // Wood pile narrows the passage beside the hall, crates the one opposite.
            Vector3 wp = Polar(43f, 13.2f); Quaternion wq = Quaternion.Euler(0f, 43f + 80f, 0f);
            for (int y = 0; y < 3; y++) for (int x = 0; x < 4 - y; x++) { Vector3 l = wp + wq * new Vector3((x - (3 - y) * 0.5f) * 0.42f, 0.21f + y * 0.36f, 0f); _toy.Cylinder(l, 0.21f, 1.3f, (x + y) % 2 == 0 ? Log : Palette.Wood, 0.08f, Pattern.Wood, wq * Quaternion.Euler(90f, 0f, 0f), -1f, 10); }
            SolidBox("Wood pile", wp + Vector3.up * 0.58f, new Vector3(1.7f, 1.16f, 1.3f), wq);
            Vector3 cr = Polar(-45f, 15.4f); _toy.Box(cr + Vector3.up * 0.5f, Vector3.one, Palette.WoodPale, 0.05f, 0.15f, Pattern.Wood, Quaternion.Euler(0f, 20f, 0f)).Box(cr + new Vector3(0.95f, 0.4f, 0.5f), Vector3.one * 0.8f, Palette.Wood, 0.05f, 0.15f, Pattern.Wood, Quaternion.Euler(0f, -12f, 0f)).Box(cr + new Vector3(0.2f, 1.33f, 0.1f), Vector3.one * 0.66f, Palette.Sky, 0.05f, 0.3f, Pattern.Wood, Quaternion.Euler(0f, 41f, 0f));
            SolidBox("Crates", cr + new Vector3(0.35f, 0.65f, 0.2f), new Vector3(1.9f, 1.3f, 1.3f), Quaternion.Euler(0f, 20f, 0f));
            // Archery targets.
            Vector3 at = Polar(9f, 17.6f); Quaternion aq = Quaternion.Euler(0f, 20f, 0f);
            foreach (var ring in new[] { (0.62f, Palette.White, 0f), (0.46f, Palette.Coral, 0.03f), (0.3f, Palette.Sunny, 0.06f), (0.12f, Palette.Ink, 0.09f) }) _toy.Cylinder(at + Vector3.up * 0.95f - aq * Vector3.forward * ring.Item3, ring.Item1, 0.16f, ring.Item2, 0.2f, Pattern.Plain, aq * Quaternion.Euler(90f, 0f, 0f), -1f, 24);
            foreach (float s in new[] { -0.45f, 0.45f }) _toy.Capsule(at + aq * new Vector3(s, 0f, 0.2f), at + aq * new Vector3(s * 0.4f, 1.6f, 0.06f), 0.05f, 0.04f, Palette.Wood, 0.1f, Pattern.Wood, 6);
            SolidBox("Archery target", at + Vector3.up * 0.8f, new Vector3(1.25f, 1.6f, 0.4f), aq);
            Station(Polar(60f, 22.9f), 60f);
            Bush(Polar(-33f, 22.6f), 1.2f, i); Bush(Polar(51f, 22.4f), 1.05f, i + 2); Bush(Polar(30.5f, 19.4f), 1.1f, i + 4);
            BeachBall(W(Polar(-60f, 11.2f, 0.7f)), i);
            // Lanterns on poles along the trail.
            foreach (float a in new[] { -12f, 14f }) { Vector3 p = Polar(a, 20.2f); _toy.Cylinder(p + Vector3.up * 1.3f, 0.06f, 2.6f, Log, 0.1f, Pattern.Wood).Box(p + Vector3.up * 2.72f, new Vector3(0.26f, 0.34f, 0.26f), Palette.Sunny, 0.05f, 1f).Lathe(p + Vector3.up * 2.9f, new[] { new Vector2(0.24f, 0f), new Vector2(0f, 0.18f) }, Palette.Rubber, 0.3f, Pattern.Plain, null, 8); }
        }

        static void Palisade(MeshKit k, Vector3 p, Quaternion q, float w, int i)
        {
            for (int b = 0; b < 9; b++)
            {
                float x = (b + 0.5f) / 9f * w - w * 0.5f, h = 1.85f + 0.12f * ((b * 5 + i * 3) % 4);
                k.Lathe(p + q * new Vector3(x, 0f, 0f), new[] { new Vector2(w / 18.5f, 0f), new Vector2(w / 19.5f, h - 0.3f), new Vector2(0f, h) }, (b + i) % 3 == 0 ? Palette.Wood : Log, 0.08f, Pattern.Wood, null, 9);
            }
            k.Capsule(p + q * new Vector3(-w * 0.5f, 1.25f, -0.26f), p + q * new Vector3(w * 0.5f, 1.25f, -0.26f), 0.07f, 0.07f, Palette.WoodDark, 0.1f, Pattern.Wood, 6);
            if (i % 5 == 0) k.Cylinder(p + Vector3.up * 1.9f, 0.05f, 3.8f, Palette.WoodPale, 0.2f).Prism(p + q * new Vector3(0.62f, 3.45f, 0f), new[] { new Vector2(-0.6f, -0.32f), new Vector2(0.62f, -0.02f), new Vector2(-0.6f, 0.32f) }, 0.03f, new[] { Palette.Coral, Palette.Sunny, Palette.Sky, Palette.Mint, Palette.Lilac, Palette.White }[i / 5 % 6], 0.2f, Pattern.Plain, q);
        }

        static void PineTree(MeshKit k, Vector3 p, float h, Color c)
        {
            k.Cylinder(p + Vector3.up * h * 0.12f, h * 0.045f, h * 0.24f, Palette.Trunk, 0.1f, Pattern.Wood, null, -1f, 8);
            for (int l = 0; l < 4; l++) { float y = h * (0.16f + l * 0.2f), r = h * (0.27f - l * 0.052f); k.Lathe(p + Vector3.up * y, new[] { new Vector2(0f, 0.12f * h), new Vector2(r, 0f), new Vector2(r * 0.94f, 0.03f * h), new Vector2(0f, h * 0.32f) }, l % 2 == 0 ? c : Color.Lerp(c, Palette.HedgeLight, 0.22f), 0.04f, Pattern.Foliage, null, 10); }
        }

        void Surroundings()
        {
            var k = _outside; var rnd = new System.Random(33); System.Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 78; i++) { float a = i * 360f / 78f + R(-3f, 3f), r = i % 3 == 0 ? R(29f, 33f) : R(34f, 50f); if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 30f) { if (i % 2 == 0) continue; r = R(66f, 72f); } PineTree(k, Polar(a, r), R(6.5f, 12f), i % 5 == 0 ? Color.Lerp(Pine, Palette.Leaf, 0.4f) : Pine); }
            // Lake with a jetty and a sailing boat behind the first base.
            k.Disc(Polar(0f, 52f, 0.04f), 0f, 21f, Color.Lerp(Palette.Sky, Palette.Team[0], 0.25f), 0.95f, Pattern.Pool, 56, 4); k.Torus(Polar(0f, 52f, 0.0f), 21.2f, 0.7f, Palette.Cream, 0.05f, Pattern.Dirt, null, 0f, 360f, 56);
            for (int i = 0; i < 12; i++) k.Box(Polar(0f, 30.5f + i * 0.95f, 0.5f), new Vector3(2.4f, 0.14f, 0.86f), Palette.WoodPale, 0.03f, 0.15f, Pattern.Wood); foreach (float z in new[] { 32f, 36f, 40f }) foreach (float x in new[] { -1.1f, 1.1f }) k.Cylinder(new Vector3(x, 0.5f, z), 0.13f, 1.5f, Log, 0.1f, Pattern.Wood);
            Vector3 s = new Vector3(8f, 0.3f, 50f); k.Ball(s, new Vector3(2.2f, 1.2f, 5f), Palette.Coral, 0.6f, Pattern.Plain, Quaternion.Euler(0f, 62f, 0f)).Cylinder(s + Vector3.up * 3f, 0.08f, 5.4f, Palette.White, 0.4f).Prism(s + new Vector3(0f, 0.9f, 0f), new[] { new Vector2(0.15f, 0f), new Vector2(2.7f, 0f), new Vector2(0.15f, 4.5f) }, 0.05f, Palette.White, 0.2f, Pattern.Plain, Quaternion.Euler(0f, 20f, 0f)).Prism(s + new Vector3(0f, 0.9f, 0f), new[] { new Vector2(-0.15f, 0f), new Vector2(-1.7f, 0f), new Vector2(-0.15f, 3.7f) }, 0.05f, Palette.Sunny, 0.2f, Pattern.Plain, Quaternion.Euler(0f, 20f, 0f));
            // Soft hills on the horizon.
            for (int i = 0; i < 13; i++) k.Ball(Polar(i * 27.7f, 82f, -3f), new Vector3(R(34f, 48f), R(20f, 38f), 22f), Color.Lerp(Pine, Palette.Sky, R(0.35f, 0.55f)), 0.02f, Pattern.Plain, Quaternion.Euler(0f, i * 27.7f, 0f), 18);
            _outside.Spawn("Surroundings", _root, MaterialLibrary.Toy);
        }
    }
}
