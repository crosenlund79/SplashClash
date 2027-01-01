using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Oversized plastic water guns. Each has its own body colour, outline and nozzle that explain what it does, a clear reservoir that
    /// empties while firing, and parts in the side's colour. Built around the grip, pointing along +Z.
    /// </summary>
    public static class GunVisuals
    {
        public struct Points { public Vector3 rest, muzzle, right, left, hose; public float pump; }
        static readonly Quaternion Fwd = Quaternion.Euler(90f, 0f, 0f), Across = Quaternion.Euler(0f, 0f, 90f), Profile = Quaternion.Euler(0f, -90f, 0f);
        const float Shiny = 0.72f;

        /// <summary>Convex side view (x = forward, y = up) pressed to a width, with bevelled edges.</summary>
        static void Side(MeshKit k, float width, Color c, float bevel, params float[] xy)
        {
            var o = new Vector2[xy.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            k.Plate(Vector3.zero, o, width, bevel, c, Shiny, Pattern.Plain, Profile);
        }

        static void Barrel(MeshKit k, float y, float from, float to, float r, Color c, float gloss = Shiny) { k.Cylinder(new Vector3(0f, y, (from + to) * 0.5f), r, to - from, c, gloss, Pattern.Plain, Fwd, -1f, 18); }
        static void Collar(MeshKit k, float y, float z, float r, float w, Color c) { k.Lathe(new Vector3(0f, y, z), new[] { new Vector2(r * 0.8f, -w * 0.5f), new Vector2(r * 0.97f, -w * 0.5f), new Vector2(r, -w * 0.32f), new Vector2(r, w * 0.32f), new Vector2(r * 0.97f, w * 0.5f), new Vector2(r * 0.8f, w * 0.5f) }, c, Shiny, Pattern.Plain, Fwd, 20, true); }
        /// <summary>Hollow nozzle, so the water has somewhere to come from.</summary>
        static void Nozzle(MeshKit k, float y, float z, float r, float length, float hole, Color c)
        {
            k.Lathe(new Vector3(0f, y, z), new[] { new Vector2(r * 0.72f, 0f), new Vector2(r * 0.95f, length * 0.1f), new Vector2(r, length * 0.6f), new Vector2(r * 0.9f, length * 0.95f), new Vector2(r * 0.8f, length), new Vector2(hole * 1.1f, length), new Vector2(hole, length * 0.9f), new Vector2(hole, length * 0.3f), new Vector2(0f, length * 0.3f) }, c, Shiny, Pattern.Plain, Fwd, 20);
            k.Cylinder(new Vector3(0f, y, z + length * 0.5f), hole * 0.98f, length * 0.25f, Palette.Rubber, 0.3f, Pattern.Plain, Fwd, -1f, 12);
        }

        static void Grip(MeshKit k, float z, float top, Color c, Color trigger, float scale = 1f)
        {
            Side(k, 0.046f * scale, c, 0.013f, z - 0.045f, top, z + 0.03f, top, z + 0.022f, top - 0.075f * scale, z + 0.008f, top - 0.15f * scale, z - 0.06f, top - 0.155f * scale, z - 0.055f, top - 0.07f * scale);
            k.Torus(new Vector3(0f, top - 0.032f, z + 0.062f), 0.036f, 0.0075f, c, Shiny, Pattern.Plain, Across, 0f, 360f, 16).Sweep(new[] { new Vector3(0f, top, z + 0.055f), new Vector3(0f, top - 0.03f, z + 0.048f), new Vector3(0f, top - 0.052f, z + 0.06f) }, 0.011f, 0.007f, Vector3.forward, trigger, Shiny, Pattern.Plain, 6, 5);
        }

        static void Tank(MeshKit k, Vector3 at, float r, float length, Color tint, Color cap, bool lying = true)
        {
            var rings = new[] { new MeshKit.Ring(-length * 0.5f, r * 0.45f, r * 0.45f), new MeshKit.Ring(-length * 0.5f + r * 0.18f, r * 0.84f, r * 0.84f), new MeshKit.Ring(-length * 0.5f + r * 0.5f, r, r), new MeshKit.Ring(length * 0.5f - r * 0.5f, r, r), new MeshKit.Ring(length * 0.5f - r * 0.18f, r * 0.84f, r * 0.84f), new MeshKit.Ring(length * 0.5f, r * 0.45f, r * 0.45f) };
            k.Loft(at, rings, tint, 0.96f, Pattern.Tank, lying ? Fwd : Quaternion.identity, 22);
            if (lying) k.Cylinder(at + new Vector3(0f, 0f, -length * 0.5f - 0.012f), r * 0.42f, 0.04f, cap, Shiny, Pattern.Plain, Fwd, -1f, 16);
            else k.Cylinder(at + new Vector3(0f, length * 0.5f + 0.012f, 0f), r * 0.42f, 0.04f, cap, Shiny, Pattern.Plain, null, -1f, 16);
        }

        static void Screws(MeshKit k, float width, Color c, params float[] zy) { for (int i = 0; i < zy.Length; i += 2) k.Cylinder(new Vector3(0f, zy[i + 1], zy[i]), 0.0085f, width + 0.004f, c, 0.4f, Pattern.Plain, Across, -1f, 8); }

        public static Points Build(MeshKit k, GunId id, int team)
        {
            Color c = Palette.Team[team], dark = Palette.TeamDark[team], light = Color.Lerp(Palette.TeamLight[team], Palette.Sky, 0.5f), grey = Palette.Rubber, white = Palette.White;
            switch (id)
            {
                case GunId.SquirtPistol:
                    // Pocket squirter: tiny, round and almost all water. One fine nozzle, one quick dart.
                    k.Loft(new Vector3(0f, 0.035f, 0.05f), new[] { new MeshKit.Ring(-0.13f, 0.022f, 0.03f), new MeshKit.Ring(-0.11f, 0.038f, 0.052f), new MeshKit.Ring(0f, 0.043f, 0.06f), new MeshKit.Ring(0.1f, 0.036f, 0.048f), new MeshKit.Ring(0.14f, 0.022f, 0.028f) }, light, 0.96f, Pattern.Tank, Fwd, 18, 2.4f);
                    Side(k, 0.05f, Palette.ToyLime, 0.014f, -0.09f, 0.0f, 0.17f, 0.0f, 0.17f, 0.02f, -0.09f, 0.03f);
                    Grip(k, -0.03f, 0.0f, Palette.ToyLime, Palette.ToyOrange); Barrel(k, 0.035f, 0.17f, 0.25f, 0.017f, Palette.ToyOrange); Nozzle(k, 0.035f, 0.235f, 0.026f, 0.05f, 0.008f, Palette.ToyOrange);
                    k.Cylinder(new Vector3(0f, 0.105f, -0.02f), 0.022f, 0.035f, c, Shiny).Box(new Vector3(0f, 0.035f, -0.1f), new Vector3(0.05f, 0.06f, 0.035f), c, 0.014f, Shiny); Collar(k, 0.035f, 0.165f, 0.042f, 0.025f, c);
                    return new Points { rest = new Vector3(0.15f, 0.02f, 0.36f), muzzle = new Vector3(0f, 0.035f, 0.288f), right = new Vector3(0f, -0.07f, -0.035f), left = new Vector3(-0.025f, -0.1f, -0.01f), hose = new Vector3(0f, 0.03f, -0.11f), pump = 0.03f };
                case GunId.RapidBlaster:
                    // Chubby yellow blaster: a fat ammo drum underneath and a cluster of three nozzles.
                    Side(k, 0.1f, Palette.ToyYellow, 0.026f, -0.19f, -0.035f, 0.17f, -0.05f, 0.21f, -0.02f, 0.21f, 0.055f, 0.14f, 0.085f, -0.15f, 0.08f, -0.2f, 0.045f);
                    Side(k, 0.112f, c, 0.014f, -0.13f, 0.0f, 0.12f, -0.01f, 0.15f, 0.02f, 0.12f, 0.045f, -0.13f, 0.045f);
                    Side(k, 0.062f, grey, 0.018f, -0.33f, -0.07f, -0.19f, -0.03f, -0.18f, 0.045f, -0.31f, 0.05f, -0.345f, 0.02f);
                    Grip(k, -0.11f, -0.035f, grey, Palette.ToyOrange);
                    k.Loft(new Vector3(0f, -0.12f, 0.085f), new[] { new MeshKit.Ring(-0.062f, 0.08f, 0.08f), new MeshKit.Ring(-0.055f, 0.098f, 0.098f), new MeshKit.Ring(0.055f, 0.098f, 0.098f), new MeshKit.Ring(0.062f, 0.08f, 0.08f) }, light, 0.96f, Pattern.Tank, Across, 24);
                    foreach (float x in new[] { -0.066f, 0.066f }) k.Cylinder(new Vector3(x, -0.12f, 0.085f), 0.05f, 0.016f, c, Shiny, Pattern.Plain, Across, -1f, 18);
                    for (int i = 0; i < 3; i++) { var o = Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, 0.03f, 0f); k.Cylinder(o + new Vector3(0f, 0.018f, 0.28f), 0.019f, 0.17f, white, Shiny, Pattern.Plain, Fwd, -1f, 12).Cylinder(o + new Vector3(0f, 0.018f, 0.366f), 0.011f, 0.006f, grey, 0.3f, Pattern.Plain, Fwd, -1f, 10); }
                    Collar(k, 0.018f, 0.235f, 0.064f, 0.05f, Palette.ToyOrange); Collar(k, 0.018f, 0.325f, 0.06f, 0.03f, Palette.ToyOrange);
                    Side(k, 0.026f, grey, 0.008f, -0.12f, 0.08f, 0.1f, 0.08f, 0.08f, 0.115f, -0.1f, 0.115f); Screws(k, 0.1f, grey, -0.15f, 0.055f, 0.17f, 0.045f);
                    return new Points { rest = new Vector3(0.155f, -0.045f, 0.28f), muzzle = new Vector3(0f, 0.018f, 0.375f), right = new Vector3(0f, -0.105f, -0.12f), left = new Vector3(0f, -0.045f, 0.2f), hose = new Vector3(0f, -0.03f, -0.33f), pump = 0.05f };
                case GunId.TankRifle:
                    // Orange soaker under one enormous bottle; pump handle and a wide hose nozzle for a steady jet.
                    Side(k, 0.088f, Palette.ToyOrange, 0.024f, -0.24f, -0.05f, 0.24f, -0.055f, 0.3f, -0.02f, 0.28f, 0.045f, -0.18f, 0.06f, -0.25f, 0.03f);
                    Side(k, 0.1f, white, 0.012f, -0.15f, -0.025f, 0.2f, -0.03f, 0.23f, -0.005f, 0.2f, 0.018f, -0.15f, 0.02f);
                    Side(k, 0.056f, grey, 0.018f, -0.43f, -0.12f, -0.38f, -0.125f, -0.22f, -0.05f, -0.22f, 0.04f, -0.42f, 0.01f);
                    Tank(k, new Vector3(0f, 0.165f, -0.02f), 0.118f, 0.42f, light, Palette.ToyYellow); foreach (float z in new[] { -0.13f, 0.1f }) k.Loft(new Vector3(0f, 0.165f, z), new[] { new MeshKit.Ring(-0.014f, 0.114f, 0.114f), new MeshKit.Ring(-0.01f, 0.126f, 0.126f), new MeshKit.Ring(0.01f, 0.126f, 0.126f), new MeshKit.Ring(0.014f, 0.114f, 0.114f) }, c, Shiny, Pattern.Plain, Fwd, 22);
                    Grip(k, -0.14f, -0.045f, grey, Palette.ToyYellow); Barrel(k, 0f, 0.27f, 0.56f, 0.03f, white); Collar(k, 0f, 0.3f, 0.05f, 0.04f, c); Nozzle(k, 0f, 0.53f, 0.05f, 0.1f, 0.019f, Palette.ToyYellow);
                    Barrel(k, -0.058f, 0.2f, 0.5f, 0.014f, grey, 0.5f); for (int i = 0; i < 5; i++) Collar(k, -0.058f, 0.3f + i * 0.03f, 0.041f, 0.024f, c);
                    Screws(k, 0.088f, grey, -0.2f, 0.01f, 0.26f, -0.01f);
                    return new Points { rest = new Vector3(0.155f, -0.085f, 0.3f), muzzle = new Vector3(0f, 0f, 0.635f), right = new Vector3(0f, -0.115f, -0.15f), left = new Vector3(0f, -0.07f, 0.36f), hose = new Vector3(0f, -0.07f, -0.41f), pump = 0.1f };
                case GunId.LongShot:
                    // Slim teal marksman's squirter: endless barrel, round pressure sphere with a gauge, big toy scope.
                    Side(k, 0.07f, Palette.ToyTeal, 0.02f, -0.22f, -0.035f, 0.2f, -0.035f, 0.26f, 0.01f, 0.24f, 0.055f, -0.18f, 0.06f, -0.23f, 0.03f);
                    Side(k, 0.05f, c, 0.016f, -0.46f, -0.13f, -0.4f, -0.135f, -0.2f, -0.035f, -0.2f, 0.045f, -0.45f, 0.02f); Side(k, 0.054f, grey, 0.012f, -0.475f, -0.135f, -0.45f, -0.135f, -0.44f, 0.022f, -0.465f, 0.022f);
                    k.Blob(new Vector3(0f, -0.085f, 0.14f), d => d * 0.088f, light, 0.96f, Pattern.Tank, null, 22); k.Torus(new Vector3(0f, -0.085f, 0.14f), 0.09f, 0.011f, Palette.ToyYellow, Shiny, Pattern.Plain, Across, 0f, 360f, 22);
                    k.Cylinder(new Vector3(0.05f, 0.015f, 0.08f), 0.028f, 0.03f, white, Shiny, Pattern.Plain, Across, -1f, 16).Box(new Vector3(0.067f, 0.02f, 0.083f), new Vector3(0.004f, 0.024f, 0.006f), Palette.ToyRed, 0.0015f, 0.4f, Pattern.Plain, Quaternion.Euler(40f, 0f, 0f));
                    Barrel(k, 0.02f, 0.22f, 0.86f, 0.023f, Palette.ToyTeal); foreach (float z in new[] { 0.3f, 0.48f, 0.66f }) Collar(k, 0.02f, z, 0.034f, 0.035f, c); Nozzle(k, 0.02f, 0.84f, 0.04f, 0.09f, 0.01f, Palette.ToyYellow);
                    Barrel(k, 0.125f, -0.13f, 0.1f, 0.028f, grey, 0.5f); k.Lathe(new Vector3(0f, 0.125f, 0.08f), new[] { new Vector2(0.026f, 0f), new Vector2(0.044f, 0.05f), new Vector2(0.044f, 0.09f), new Vector2(0.036f, 0.09f), new Vector2(0.036f, 0.07f), new Vector2(0f, 0.07f) }, Palette.ToyYellow, Shiny, Pattern.Plain, Fwd, 20);
                    Collar(k, 0.125f, -0.13f, 0.037f, 0.04f, Palette.ToyYellow); k.Cylinder(new Vector3(0f, 0.125f, -0.152f), 0.027f, 0.004f, Palette.Sky, 0.95f, Pattern.Plain, Fwd, -1f, 16); foreach (float z in new[] { -0.07f, 0.05f }) k.Box(new Vector3(0f, 0.08f, z), new Vector3(0.026f, 0.06f, 0.03f), grey, 0.007f, 0.5f);
                    Grip(k, -0.15f, -0.03f, grey, Palette.ToyYellow);
                    return new Points { rest = new Vector3(0.145f, -0.03f, 0.28f), muzzle = new Vector3(0f, 0.02f, 0.935f), right = new Vector3(0f, -0.1f, -0.16f), left = new Vector3(0f, -0.015f, 0.29f), hose = new Vector3(0f, -0.05f, -0.42f), pump = 0.1f };
                default:
                    // Red bucket blaster: a mouth as wide as a pail and a stubby tank behind it.
                    k.Loft(new Vector3(0f, 0.01f, -0.06f), new[] { new MeshKit.Ring(-0.12f, 0.085f, 0.085f), new MeshKit.Ring(-0.1f, 0.118f, 0.118f), new MeshKit.Ring(0.12f, 0.122f, 0.122f), new MeshKit.Ring(0.14f, 0.1f, 0.1f) }, light, 0.96f, Pattern.Tank, Fwd, 24);
                    k.Lathe(new Vector3(0f, 0.01f, 0.06f), new[] { new Vector2(0.09f, 0f), new Vector2(0.135f, 0.01f), new Vector2(0.15f, 0.07f), new Vector2(0.205f, 0.25f), new Vector2(0.2f, 0.265f), new Vector2(0.182f, 0.255f), new Vector2(0.125f, 0.09f), new Vector2(0f, 0.08f) }, Palette.ToyRed, Shiny, Pattern.Plain, Fwd, 28);
                    k.Torus(new Vector3(0f, 0.01f, 0.318f), 0.2f, 0.019f, Palette.ToyYellow, Shiny, Pattern.Plain, Fwd, 0f, 360f, 30); k.Loft(new Vector3(0f, 0.01f, 0.2f), new[] { new MeshKit.Ring(-0.022f, 0.17f, 0.17f), new MeshKit.Ring(-0.018f, 0.189f, 0.189f), new MeshKit.Ring(0.018f, 0.2f, 0.2f), new MeshKit.Ring(0.022f, 0.18f, 0.18f) }, c, Shiny, Pattern.Plain, Quaternion.Euler(90f, 0f, 0f), 28);
                    for (int i = 0; i < 9; i++) { var o = Quaternion.Euler(0f, 0f, i * 40f) * new Vector3(0f, i == 0 ? 0f : 0.07f, 0f); k.Cylinder(o + new Vector3(0f, 0.01f, 0.147f), 0.016f, 0.012f, grey, 0.3f, Pattern.Plain, Fwd, -1f, 10); }
                    foreach (float z in new[] { -0.15f, 0.035f }) k.Loft(new Vector3(0f, 0.01f, z), new[] { new MeshKit.Ring(-0.016f, 0.116f, 0.116f), new MeshKit.Ring(-0.012f, 0.131f, 0.131f), new MeshKit.Ring(0.012f, 0.131f, 0.131f), new MeshKit.Ring(0.016f, 0.116f, 0.116f) }, Palette.ToyRed, Shiny, Pattern.Plain, Fwd, 24);
                    k.Blob(new Vector3(0f, 0.01f, -0.2f), d => new Vector3(d.x * 0.1f, d.y * 0.1f, d.z * 0.045f), c, Shiny, Pattern.Plain, null, 18);
                    k.Sweep(new[] { new Vector3(0f, 0.12f, -0.15f), new Vector3(0f, 0.2f, -0.13f), new Vector3(0f, 0.215f, -0.05f), new Vector3(0f, 0.2f, 0.03f), new Vector3(0f, 0.125f, 0.045f) }, 0.02f, 0.016f, Vector3.up, Palette.ToyYellow, Shiny, Pattern.Plain, 8, 16);
                    Grip(k, -0.1f, -0.105f, grey, Palette.ToyYellow, 1.05f);
                    return new Points { rest = new Vector3(0.19f, -0.06f, 0.24f), muzzle = new Vector3(0f, 0.01f, 0.33f), right = new Vector3(0f, -0.18f, -0.11f), left = new Vector3(-0.01f, 0.205f, -0.05f), hose = new Vector3(0f, 0.0f, -0.24f), pump = 0.06f };
            }
        }

        /// <summary>The Sprayer's own hose gun, fed straight from the backpack.</summary>
        public static void Hose(MeshKit k, Color c, Color dark, Color light, out Vector3 muzzle, out Vector3 right, out Vector3 left)
        {
            Color grey = Palette.Rubber, tint = Color.Lerp(light, Palette.Sky, 0.5f);
            Side(k, 0.085f, Palette.ToyYellow, 0.022f, -0.2f, -0.04f, 0.16f, -0.045f, 0.24f, -0.01f, 0.22f, 0.05f, -0.14f, 0.065f, -0.21f, 0.03f); Side(k, 0.096f, c, 0.012f, -0.13f, -0.02f, 0.14f, -0.025f, 0.18f, 0.0f, 0.15f, 0.025f, -0.13f, 0.03f);
            Tank(k, new Vector3(0f, 0.115f, 0.0f), 0.062f, 0.26f, tint, Palette.ToyOrange); Collar(k, 0.115f, 0.0f, 0.068f, 0.03f, c);
            Barrel(k, 0.01f, 0.2f, 0.44f, 0.03f, c); Collar(k, 0.01f, 0.26f, 0.045f, 0.03f, Palette.ToyYellow); Collar(k, 0.01f, 0.32f, 0.045f, 0.03f, Palette.ToyYellow);
            k.Lathe(new Vector3(0f, 0.01f, 0.42f), new[] { new Vector2(0.032f, 0f), new Vector2(0.05f, 0.03f), new Vector2(0.066f, 0.12f), new Vector2(0.058f, 0.127f), new Vector2(0.04f, 0.12f), new Vector2(0.03f, 0.05f), new Vector2(0f, 0.05f) }, Palette.ToyOrange, Shiny, Pattern.Plain, Fwd, 22);
            Grip(k, -0.1f, -0.035f, grey, Palette.ToyOrange); Side(k, 0.05f, grey, 0.014f, 0.1f, -0.1f, 0.2f, -0.095f, 0.22f, -0.03f, 0.08f, -0.04f); k.Cylinder(new Vector3(0f, -0.02f, -0.21f), 0.024f, 0.05f, dark, Shiny, Pattern.Plain, Fwd, -1f, 12);
            muzzle = new Vector3(0f, 0.01f, 0.55f); right = new Vector3(0f, -0.105f, -0.11f); left = new Vector3(0f, -0.085f, 0.15f);
        }

        /// <summary>The Defender's shoulder cannon: a drum with a trumpet mouth.</summary>
        public static void Cannon(MeshKit k, Color c, Color dark, Color light, out Vector3 muzzle, out Vector3 right, out Vector3 left)
        {
            Color grey = Palette.Rubber, tint = Color.Lerp(light, Palette.Sky, 0.5f);
            k.Loft(new Vector3(0f, 0f, -0.1f), new[] { new MeshKit.Ring(-0.16f, 0.07f, 0.07f), new MeshKit.Ring(-0.13f, 0.108f, 0.108f), new MeshKit.Ring(0.13f, 0.108f, 0.108f), new MeshKit.Ring(0.15f, 0.09f, 0.09f) }, tint, 0.96f, Pattern.Tank, Fwd, 24);
            foreach (float z in new[] { -0.2f, 0f }) k.Loft(new Vector3(0f, 0f, z), new[] { new MeshKit.Ring(-0.018f, 0.104f, 0.104f), new MeshKit.Ring(-0.013f, 0.12f, 0.12f), new MeshKit.Ring(0.013f, 0.12f, 0.12f), new MeshKit.Ring(0.018f, 0.104f, 0.104f) }, Palette.ToyOrange, Shiny, Pattern.Plain, Fwd, 24);
            k.Lathe(new Vector3(0f, 0f, 0.04f), new[] { new Vector2(0.1f, 0f), new Vector2(0.112f, 0.02f), new Vector2(0.088f, 0.1f), new Vector2(0.085f, 0.3f), new Vector2(0.128f, 0.42f), new Vector2(0.134f, 0.45f), new Vector2(0.12f, 0.46f), new Vector2(0.07f, 0.36f), new Vector2(0f, 0.35f) }, c, Shiny, Pattern.Plain, Fwd, 26);
            k.Torus(new Vector3(0f, 0f, 0.49f), 0.128f, 0.016f, Palette.ToyYellow, Shiny, Pattern.Plain, Fwd, 0f, 360f, 28); Collar(k, 0f, 0.19f, 0.1f, 0.05f, Palette.ToyYellow); Collar(k, 0f, 0.27f, 0.097f, 0.03f, dark);
            k.Cylinder(new Vector3(0f, 0f, -0.28f), 0.06f, 0.06f, dark, Shiny, Pattern.Plain, Fwd, -1f, 18).Cylinder(new Vector3(0f, -0.02f, -0.32f), 0.026f, 0.05f, Palette.ToyYellow, Shiny, Pattern.Plain, Fwd, -1f, 12);
            Grip(k, -0.1f, -0.1f, grey, Palette.ToyYellow, 1.05f);
            k.Sweep(new[] { new Vector3(-0.05f, 0.09f, 0.1f), new Vector3(-0.08f, 0.15f, 0.12f), new Vector3(-0.08f, 0.155f, 0.24f), new Vector3(-0.045f, 0.08f, 0.26f) }, 0.016f, 0.016f, Vector3.up, grey, 0.5f, Pattern.Plain, 8, 12);
            muzzle = new Vector3(0f, 0f, 0.5f); right = new Vector3(0f, -0.175f, -0.11f); left = new Vector3(-0.08f, 0.15f, 0.18f);
        }
    }
}
