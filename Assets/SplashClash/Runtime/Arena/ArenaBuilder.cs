using System.Collections.Generic;
using SplashClash.Territory;
using UnityEngine;
using UnityEngine.AI;

namespace SplashClash
{
    /// <summary>
    /// Shared kit for arenas built in code. Gameplay geometry is one 120 degree sector repeated three times, so no side has a
    /// better start; an arena supplies its own centre, sector and dressing.
    /// </summary>
    public abstract partial class ArenaBuilder
    {
        protected Arena _arena;
        protected Transform _root, _colliders;
        protected MeshKit _toy, _paint1, _outside;
        protected readonly List<PaintableSurface> _surfaces = new List<PaintableSurface>();
        protected Quaternion _rot = Quaternion.identity;
        protected const float DeckHeight = 2.2f;

        protected abstract ArenaId Id { get; }
        protected abstract float Radius { get; }
        protected abstract void Layout();

        /// <summary>Replaces the loaded arena.</summary>
        public static Arena Build(ArenaId id)
        {
            if (World.Arena) World.Arena.Unload();
            ArenaBuilder b = id == ArenaId.NeighborhoodPark ? new NeighborhoodPark() : id == ArenaId.SummerCamp ? (ArenaBuilder)new SummerCamp() : new BackyardBlitz();
            var go = new GameObject(MatchSetup.ArenaNames[(int)id]);
            var a = b._arena = go.AddComponent<Arena>();
            a.Id = id; a.Radius = b.Radius;
            b._root = go.transform; a.DynamicRoot = b.Child("Dynamic"); b._colliders = b.Child("Colliders");
            a.SpawnCenters = new Vector3[3]; a.SpawnYaw = new float[3];
            World.Arena = a;
            b.Layout();
            a.Finish(GameConfig.Active.match, b._surfaces);
            return a;
        }

        protected void Sectors(System.Action<int> build)
        {
            for (int i = 0; i < 3; i++)
            {
                _rot = Quaternion.Euler(0f, i * 120f, 0f);
                _toy = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
                _paint1 = new MeshKit { Root = Matrix4x4.Rotate(_rot) }; _leaves = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
                build(i);
                if (_toy.VertexCount > 0) _toy.Spawn("Sector " + i, _root, MaterialLibrary.Toy);
                if (_leaves.VertexCount > 0) _leaves.Spawn("Leaves " + i, _root, MaterialLibrary.Foliage);
                if (_paint1.VertexCount > 0) _paint1.Spawn("Decks " + i, _root, MaterialLibrary.Paint(1));
            }
            _rot = Quaternion.identity;
        }

        /// <summary>Convex round mound that can be painted.</summary>
        protected void Mound(Vector3 at, float foot, float top, float height, Color c, float gloss, Pattern p)
        {
            _paint1.Lathe(at, new[] { new Vector2(foot, 0f), new Vector2(top, height), new Vector2(0f, height) }, c, gloss, p, null, 40);
            var mc = Solid("Mound", at, Quaternion.identity).AddComponent<MeshCollider>();
            mc.convex = true; mc.sharedMesh = new MeshKit().Lathe(Vector3.zero, new[] { new Vector2(0f, -0.05f), new Vector2(foot + 0.05f, -0.05f), new Vector2(foot, 0f), new Vector2(top, height), new Vector2(0f, height) }, Color.white, 0f, Pattern.Plain, null, 18).Build("Mound collider");
            Paintable(mc, 1);
        }

        protected void PicnicTable(Vector3 p, Quaternion q, bool parasol, Color cloth)
        {
            _toy.Box(p + Vector3.up * 0.86f, new Vector3(2.6f, 0.12f, 1.1f), Palette.WoodPale, 0.04f, 0.25f, Pattern.Wood, q);
            foreach (float z in new[] { -0.85f, 0.85f }) _toy.Box(p + q * new Vector3(0f, 0.46f, z), new Vector3(2.6f, 0.1f, 0.34f), Palette.WoodPale, 0.03f, 0.25f, Pattern.Wood, q);
            Towel(p + q * new Vector3(-0.55f, 0.515f, -1.02f), q, 0.8f, 0.34f, 0.36f, cloth);
            foreach (float x in new[] { -0.9f, 0.9f }) { foreach (float s in new[] { -1f, 1f }) _toy.Box(p + q * new Vector3(x + 0.05f * s, 0.42f, s * 0.42f), new Vector3(0.09f, 0.98f, 0.13f), Palette.Wood, 0.015f, 0.05f, Pattern.Wood, q * Quaternion.Euler(-s * 31f, 0f, 0f)); _toy.Box(p + q * new Vector3(x, 0.38f, 0f), new Vector3(0.08f, 0.12f, 1.9f), Palette.Wood, 0.015f, 0.05f, Pattern.Wood, q).Box(p + q * new Vector3(x, 0.76f, 0f), new Vector3(0.08f, 0.1f, 1f), Palette.Wood, 0.015f, 0.05f, Pattern.Wood, q); }
            DrinksCooler(p + q * new Vector3(0.75f, 0.92f, 0.1f), q, Palette.ToyOrange); _toy.Ball(p + q * new Vector3(-0.5f, 1.06f, 0.12f), new Vector3(0.44f, 0.29f, 0.29f), Palette.Hedge, 0.4f, Pattern.Plain, q);
            if (parasol)
            {
                _toy.Cylinder(p + Vector3.up * 1.9f, 0.045f, 2.2f, Palette.White, 0.6f);
                _toy.Lathe(p + Vector3.up * 2.85f, new[] { new Vector2(1.75f, 0f), new Vector2(1.7f, 0.06f), new Vector2(0.08f, 0.72f), new Vector2(0f, 0.74f) }, cloth, 0.4f, Pattern.Plain, null, 16).Ball(p + Vector3.up * 3.62f, Vector3.one * 0.16f, Palette.White, 0.7f, Pattern.Plain, null, 8);
            }
            SolidBox("Picnic table", p + Vector3.up * 0.5f, new Vector3(2.65f, 1f, 1.75f), q);
        }

        protected void Ground(Color inner, Pattern innerPattern, float innerRadius, Color outer)
        {
            var g = SolidBox("Ground", new Vector3(0f, -0.5f, 0f), new Vector3(84f, 1f, 84f), Quaternion.identity);
            Paintable(g, 0);
            new MeshKit().Disc(Vector3.zero, 0f, innerRadius, inner, 0.05f, innerPattern, 72, 4).Disc(Vector3.zero, innerRadius, Radius + 0.6f, outer, 0.05f, Pattern.Grass, 96, 8).Spawn("Lawn", _root, MaterialLibrary.Paint(0), false);
            _outside = new MeshKit();
            _outside.Disc(Vector3.zero, Radius + 0.6f, 80f, Palette.GrassDark, 0.03f, Pattern.Grass, 72, 5);
        }

        /// <summary>Invisible walls plus one visual panel per segment.</summary>
        protected void Boundary(int n, float r, float height, System.Action<MeshKit, Vector3, Quaternion, float, int> panel)
        {
            _rot = Quaternion.identity; var k = new MeshKit(); float w = 2f * r * Mathf.Tan(Mathf.PI / n);
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n; Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 p = Polar(a, r);
                panel(k, p, q, w, i);
                SolidBox("Fence", p + q * new Vector3(0f, height * 0.5f, 0.1f), new Vector3(w + 0.1f, height, 0.4f), q);
                SolidBox("Keep in", p + q * new Vector3(0f, 6f, 0.35f), new Vector3(w + 0.6f, 14f, 0.5f), q, true, Layers.Bounds);
            }
            k.Spawn("Boundary", _root, MaterialLibrary.Toy);
        }

        protected Transform Child(string name) { var t = new GameObject(name).transform; t.SetParent(_root, false); return t; }

        protected Vector3 W(Vector3 local) { return _rot * local; }

        /// <summary>Point in sector space: angle from the spawn axis (clockwise) and distance from the centre.</summary>
        protected static Vector3 Polar(float deg, float r, float y = 0f) { return new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r); }

        protected GameObject Solid(string name, Vector3 local, Quaternion rot, int layer = Layers.Arena)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(_colliders, false);
            go.transform.SetPositionAndRotation(W(local), _rot * rot);
            return go;
        }

        protected BoxCollider SolidBox(string name, Vector3 local, Vector3 size, Quaternion rot, bool bouncy = false, int layer = Layers.Arena)
        {
            var c = Solid(name, local, rot, layer).AddComponent<BoxCollider>();
            c.size = size; if (bouncy) c.sharedMaterial = Arena.Bouncy;
            return c;
        }

        protected void Paintable(Collider c, int layer) { var p = c.gameObject.AddComponent<PaintableSurface>(); p.layer = layer; _surfaces.Add(p); }

        protected void Spawn(int i, float z = 22f)
        {
            var at = new Vector3(0f, 0f, z);
            _arena.SpawnCenters[i] = W(at); _arena.SpawnYaw[i] = i * 120f + 180f;
            _arena.Pads[i] = Pad(at, i, Palette.Team[i], Palette.TeamLight[i], Palette.TeamDark[i], true);
            _arena.NeutralPads[i] = Pad(at, i, Palette.White, Palette.Cream, Palette.Neutral, false);
            _arena.NeutralPads[i].SetActive(false);
            foreach (float x in new[] { -3.5f, 3.5f }) SolidBox("Arch foot", at + new Vector3(x, 1f, 2.1f), new Vector3(0.95f, 2f, 0.95f), Quaternion.identity, true);
            // Picket screens shield the pad from long shots.
            foreach (float x in new[] { -4.3f, 4.3f })
            {
                Pickets(_toy, new Vector3(x, 0f, z - 3.1f), Quaternion.Euler(0f, x > 0 ? 14f : -14f, 0f), 2.5f, 1.15f, Palette.White);
                SolidBox("Picket screen", new Vector3(x, 0.58f, z - 3.1f), new Vector3(2.5f, 1.16f, 0.22f), Quaternion.Euler(0f, x > 0 ? 14f : -14f, 0f));
            }
        }

        protected static void Pickets(MeshKit k, Vector3 at, Quaternion rot, float width, float height, Color c)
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

        GameObject Pad(Vector3 at, int i, Color c, Color l, Color d, bool symbol)
        {
            var toy = new MeshKit { Root = Matrix4x4.Rotate(_rot) };
            toy.Disc(at + Vector3.up * 0.025f, 0f, 2.35f, l, 0.5f, Pattern.Plain, 48).Torus(at + Vector3.up * 0.03f, 2.5f, 0.13f, c, 0.85f, Pattern.Plain, null, 0, 360, 48);
            // Inflatable arch behind the pad.
            toy.Torus(at + new Vector3(0f, 0.3f, 2.1f), 3.5f, 0.42f, c, 0.9f, Pattern.Stripes, Quaternion.Euler(-90f, 0f, 0f), 0f, 180f, 30, 7f);
            foreach (float x in new[] { -3.5f, 3.5f }) toy.Cylinder(at + new Vector3(x, 0.2f, 2.1f), 0.62f, 0.4f, d, 0.8f);
            var go = toy.Spawn("Pad " + i, _root, MaterialLibrary.Toy);
            if (!symbol) return go;
            var k = new MeshKit { Root = Matrix4x4.TRS(W(at + Vector3.up * 0.03f), _rot * Quaternion.Euler(-90f, 0f, 180f), Vector3.one) };
            CharacterRig.Symbol(k, Vector3.zero, i, c, 1.25f);
            k.Spawn("Spawn symbol", go.transform, MaterialLibrary.Toy, false);
            var sign = new MeshKit { Root = Matrix4x4.TRS(W(at + new Vector3(0f, 4.5f, 2.1f)), _rot * Quaternion.Euler(0f, 180f, 0f), Vector3.one) };
            sign.Cylinder(Vector3.zero, 0.75f, 0.3f, Palette.White, 0.8f, Pattern.Plain, Quaternion.Euler(90f, 0f, 0f), -1f, 28);
            CharacterRig.Symbol(sign, new Vector3(0f, 0f, 0.17f), i, c, 0.5f);
            sign.Spawn("Team sign", go.transform, MaterialLibrary.Toy);
            return go;
        }

        /// <summary>Wedge whose high edge touches <paramref name="top"/> (at deck height) and runs down along +Z of rot.</summary>
        protected void Ramp(Vector3 top, Quaternion rot, float length, float width, Color c, Pattern p)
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

        protected static void Flower(MeshKit k, Vector3 at, float h, int kind, float size = 1f)
        {
            Color c = new[] { Palette.Sunny, Palette.White, Palette.Lilac, Palette.Coral }[kind & 3];
            k.Capsule(at, at + Vector3.up * h, 0.025f * size, 0.02f * size, Palette.Leaf, 0.2f, Pattern.Plain, 6);
            for (int j = 0; j < 6; j++) { var q = Quaternion.Euler(0f, j * 60f, 0f); k.Ball(at + Vector3.up * h + q * new Vector3(0f, 0f, 0.085f * size), new Vector3(0.09f, 0.04f, 0.13f) * size, c, 0.4f, Pattern.Plain, q, 8); }
            k.Ball(at + Vector3.up * (h + 0.015f), new Vector3(0.1f, 0.07f, 0.1f) * size, (kind & 3) == 0 ? Palette.Trunk : Palette.Sunny, 0.4f, Pattern.Plain, null, 8);
        }

        protected void Barrel(Vector3 p)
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

        protected void Station(Vector3 p, float a)
        {
            var go = new GameObject("Refill station"); go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(W(p), _rot * Quaternion.Euler(0f, a + 180f, 0f));
            var s = go.AddComponent<RefillStation>();
            new MeshKit()
                .Torus(new Vector3(0f, 0.03f, 0f), s.Range - 0.1f, 0.06f, Palette.Water, 0.9f, Pattern.Plain, null, 0, 360, 44)
                .Lathe(Vector3.zero, new[] { new Vector2(0.72f, 0f), new Vector2(0.72f, 0.5f), new Vector2(0.6f, 0.6f), new Vector2(0.55f, 0.6f), new Vector2(0f, 0.62f) }, Palette.White, 0.7f, Pattern.Plain, null, 26)
                .Lathe(new Vector3(0f, 0.6f, 0f), new[] { new Vector2(0.5f, 0f), new Vector2(0.58f, 0.2f), new Vector2(0.58f, 0.95f), new Vector2(0.4f, 1.25f), new Vector2(0.16f, 1.35f), new Vector2(0f, 1.36f) }, Palette.Sky, 1f, Pattern.Tank, null, 26, true)
                .Torus(new Vector3(0f, 0.95f, 0f), 0.585f, 0.03f, Palette.White, 0.7f, Pattern.Plain, null, 0, 360, 28).Torus(new Vector3(0f, 1.3f, 0f), 0.585f, 0.03f, Palette.White, 0.7f, Pattern.Plain, null, 0, 360, 28)
                .Capsule(new Vector3(0f, 0.38f, 0.7f), new Vector3(0f, 0.38f, 0.95f), 0.07f, 0.07f, Palette.Coral, 0.7f).Capsule(new Vector3(0f, 0.38f, 0.95f), new Vector3(0f, 0.24f, 0.98f), 0.07f, 0.08f, Palette.Coral, 0.7f)
                .Spawn("Tank", go.transform, MaterialLibrary.Toy);
            s.Bobber = new GameObject("Marker").transform; s.Bobber.SetParent(go.transform, false);
            var k = new MeshKit().Ball(Vector3.zero, new Vector3(0.52f, 0.52f, 0.3f), Palette.Sky, 1f).Lathe(new Vector3(0f, 0.1f, 0f), new[] { new Vector2(0.235f, 0f), new Vector2(0f, 0.42f) }, Palette.Sky, 1f);
            k.Spawn("Drop", s.Bobber, MaterialLibrary.Toy);
            var c = Solid("Station body", p + Vector3.up, Quaternion.identity).AddComponent<CapsuleCollider>(); c.radius = 0.68f; c.height = 2.4f;
            _arena.Stations.Add(s);
        }

        protected void BeachBall(Vector3 p, int i)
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

        protected static void House(MeshKit k, float a, float r) { Cottage(k, a, r, 22f, 7.2f, 9f, Palette.Wall, Palette.Roof, 3); }

        protected static void Shed(MeshKit k, float a, float r)
        {
            Quaternion q = Quaternion.Euler(0f, a, 0f); Vector3 o = Polar(a, r);
            k.Box(o + Vector3.up * 1.7f, new Vector3(5f, 3.4f, 3.6f), Color.Lerp(Palette.Sky, Palette.Patio, 0.55f), 0.06f, 0.05f, Pattern.Siding, q);
            k.Prism(o + Vector3.up * 3.4f, new[] { new Vector2(-2.4f, 0f), new Vector2(2.4f, 0f), new Vector2(0f, 1.7f) }, 5.6f, Palette.Roof, 0.05f, Pattern.Shingle, q * Quaternion.Euler(0f, 90f, 0f));
            Window(k, o + q * new Vector3(0f, 2.2f, -1.82f), q, 1.3f, 1f, Palette.White);
        }
    }
}
