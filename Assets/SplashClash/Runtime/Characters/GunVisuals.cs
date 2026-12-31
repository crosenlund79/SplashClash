using UnityEngine;

namespace SplashClash
{
    /// <summary>Five toy water guns that can be told apart by outline alone. Built around the grip, pointing along +Z.</summary>
    public static class GunVisuals
    {
        public struct Points { public Vector3 rest, muzzle, right, left, gaugeFrom, gaugeTo; public float pump; }
        static readonly Quaternion Fwd = Quaternion.Euler(90f, 0f, 0f);

        public static Points Build(MeshKit k, GunId id, Color c, Color dark, Color light)
        {
            Color rubber = Palette.Rubber, w = Palette.White;
            switch (id)
            {
                case GunId.SquirtPistol:
                    // Small, round, translucent: the classic from the corner shop.
                    k.Box(new Vector3(0f, 0.02f, 0.06f), new Vector3(0.08f, 0.1f, 0.24f), light, 0.04f, 0.95f)
                        .Box(new Vector3(0f, -0.08f, -0.03f), new Vector3(0.065f, 0.16f, 0.08f), c, 0.03f, 0.8f, Pattern.Plain, Quaternion.Euler(-14f, 0f, 0f))
                        .Cylinder(new Vector3(0f, 0.035f, 0.21f), 0.026f, 0.1f, dark, 0.6f, Pattern.Plain, Fwd)
                        .Ball(new Vector3(0f, 0.035f, 0.265f), Vector3.one * 0.06f, Palette.Coral, 0.7f, Pattern.Plain, null, 10)
                        .Cylinder(new Vector3(0f, 0.085f, -0.03f), 0.026f, 0.04f, Palette.Coral, 0.6f)
                        .Torus(new Vector3(0f, -0.045f, 0.07f), 0.035f, 0.009f, dark, 0.6f, Pattern.Plain, Quaternion.Euler(0f, 0f, 90f), 0f, 360f, 12);
                    return new Points { rest = new Vector3(0.18f, 0.0f, 0.34f), muzzle = new Vector3(0f, 0.035f, 0.3f), right = new Vector3(0f, -0.09f, -0.03f), left = new Vector3(-0.02f, -0.11f, 0.0f), gaugeFrom = new Vector3(0.045f, 0.02f, -0.03f), gaugeTo = new Vector3(0.045f, 0.02f, 0.16f), pump = 0.03f };
                case GunId.RapidBlaster:
                    // Short, chubby, with a drum and three barrels.
                    k.Box(new Vector3(0f, 0f, 0f), new Vector3(0.11f, 0.13f, 0.32f), c, 0.05f, 0.7f)
                        .Cylinder(new Vector3(0f, -0.1f, 0.06f), 0.1f, 0.11f, light, 0.95f, Pattern.Plain, Quaternion.Euler(0f, 0f, 90f), -1f, 24)
                        .Torus(new Vector3(0f, -0.1f, 0.06f), 0.1f, 0.014f, Palette.Sunny, 0.7f, Pattern.Plain, Quaternion.Euler(0f, 0f, 90f), 0f, 360f, 22)
                        .Cylinder(new Vector3(0f, 0.01f, 0.31f), 0.062f, 0.06f, Palette.Sunny, 0.7f, Pattern.Plain, Fwd)
                        .Box(new Vector3(0f, -0.1f, -0.11f), new Vector3(0.055f, 0.14f, 0.07f), dark, 0.02f)
                        .Box(new Vector3(0f, 0.095f, -0.02f), new Vector3(0.03f, 0.05f, 0.18f), dark, 0.015f)
                        .Box(new Vector3(0f, 0.0f, -0.21f), new Vector3(0.07f, 0.11f, 0.12f), dark, 0.035f);
                    for (int i = 0; i < 3; i++) { var o = Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, 0.032f, 0f); k.Cylinder(o + new Vector3(0f, 0.01f, 0.25f), 0.021f, 0.24f, w, 0.6f, Pattern.Plain, Fwd, -1f, 10); }
                    return new Points { rest = new Vector3(0.17f, -0.02f, 0.28f), muzzle = new Vector3(0f, 0.01f, 0.4f), right = new Vector3(0f, -0.11f, -0.11f), left = new Vector3(0f, -0.09f, 0.17f), gaugeFrom = new Vector3(0.062f, 0.025f, -0.12f), gaugeTo = new Vector3(0.062f, 0.025f, 0.12f), pump = 0.05f };
                case GunId.TankRifle:
                    // Long body under one huge bottle.
                    k.Box(new Vector3(0f, -0.01f, 0.02f), new Vector3(0.1f, 0.12f, 0.5f), c, 0.04f, 0.6f)
                        .Capsule(new Vector3(0f, 0.15f, -0.16f), new Vector3(0f, 0.15f, 0.14f), 0.115f, 0.115f, light, 1f, Pattern.Plain, 20)
                        .Torus(new Vector3(0f, 0.15f, -0.1f), 0.117f, 0.014f, dark, 0.6f, Pattern.Plain, Fwd, 0f, 360f, 22).Torus(new Vector3(0f, 0.15f, 0.08f), 0.117f, 0.014f, dark, 0.6f, Pattern.Plain, Fwd, 0f, 360f, 22)
                        .Cylinder(new Vector3(0f, 0.15f, -0.3f), 0.05f, 0.05f, Palette.Coral, 0.6f, Pattern.Plain, Fwd)
                        .Cylinder(new Vector3(0f, 0.0f, 0.4f), 0.035f, 0.32f, w, 0.6f, Pattern.Plain, Fwd)
                        .Cylinder(new Vector3(0f, 0.0f, 0.56f), 0.05f, 0.06f, Palette.Coral, 0.7f, Pattern.Plain, Fwd)
                        .Cylinder(new Vector3(0f, -0.06f, 0.33f), 0.045f, 0.14f, dark, 0.4f, Pattern.Plain, Fwd)
                        .Box(new Vector3(0f, -0.12f, -0.12f), new Vector3(0.055f, 0.14f, 0.07f), dark, 0.02f)
                        .Box(new Vector3(0f, -0.04f, -0.32f), new Vector3(0.07f, 0.15f, 0.18f), dark, 0.03f);
                    return new Points { rest = new Vector3(0.17f, -0.06f, 0.3f), muzzle = new Vector3(0f, 0f, 0.6f), right = new Vector3(0f, -0.13f, -0.12f), left = new Vector3(0f, -0.09f, 0.33f), gaugeFrom = new Vector3(0.12f, 0.15f, -0.18f), gaugeTo = new Vector3(0.12f, 0.15f, 0.16f), pump = 0.09f };
                case GunId.LongShot:
                    // Thin, very long, with a pressure bulb and a sight.
                    k.Box(new Vector3(0f, 0f, -0.04f), new Vector3(0.075f, 0.1f, 0.42f), dark, 0.035f, 0.6f)
                        .Cylinder(new Vector3(0f, 0.025f, 0.48f), 0.028f, 0.68f, c, 0.7f, Pattern.Plain, Fwd)
                        .Cylinder(new Vector3(0f, 0.025f, 0.82f), 0.048f, 0.07f, Palette.Sunny, 0.8f, Pattern.Plain, Fwd, 0.03f)
                        .Ball(new Vector3(0f, -0.07f, 0.1f), Vector3.one * 0.17f, light, 1f, Pattern.Plain, null, 18)
                        .Torus(new Vector3(0f, -0.07f, 0.1f), 0.087f, 0.012f, Palette.Sunny, 0.7f, Pattern.Plain, null, 0f, 360f, 20)
                        .Cylinder(new Vector3(0f, 0.12f, 0.02f), 0.034f, 0.22f, c, 0.6f, Pattern.Plain, Fwd)
                        .Cylinder(new Vector3(0f, 0.12f, 0.135f), 0.028f, 0.012f, Palette.Sky, 1f, Pattern.Plain, Fwd)
                        .Box(new Vector3(0f, -0.11f, -0.15f), new Vector3(0.05f, 0.14f, 0.07f), c, 0.02f)
                        .Prism(new Vector3(0f, -0.03f, -0.36f), new[] { new Vector2(-0.12f, -0.1f), new Vector2(0.12f, -0.01f), new Vector2(0.12f, 0.07f), new Vector2(-0.12f, 0.06f) }, 0.055f, c, 0.6f, Pattern.Plain, Quaternion.Euler(0f, -90f, 0f));
                    return new Points { rest = new Vector3(0.16f, -0.0f, 0.3f), muzzle = new Vector3(0f, 0.025f, 0.88f), right = new Vector3(0f, -0.12f, -0.15f), left = new Vector3(0f, -0.04f, 0.26f), gaugeFrom = new Vector3(0.042f, 0.0f, -0.2f), gaugeTo = new Vector3(0.042f, 0.0f, 0.12f), pump = 0.1f };
                default:
                    // A bucket with a trigger: enormous flat mouth.
                    k.Cylinder(new Vector3(0f, 0.01f, -0.04f), 0.12f, 0.34f, c, 0.7f, Pattern.Plain, Fwd, -1f, 24)
                        .Lathe(new Vector3(0f, 0.01f, 0.12f), new[] { new Vector2(0.115f, 0f), new Vector2(0.21f, 0.2f), new Vector2(0.225f, 0.25f), new Vector2(0.185f, 0.25f), new Vector2(0.1f, 0.08f), new Vector2(0f, 0.07f) }, Palette.Coral, 0.7f, Pattern.Plain, Fwd, 26)
                        .Torus(new Vector3(0f, 0.01f, 0.36f), 0.21f, 0.022f, w, 0.8f, Pattern.Plain, Fwd, 0f, 360f, 26)
                        .Ball(new Vector3(0f, 0.01f, -0.22f), new Vector3(0.25f, 0.25f, 0.16f), light, 1f)
                        .Box(new Vector3(0f, 0.16f, 0.0f), new Vector3(0.045f, 0.045f, 0.26f), dark, 0.02f).Box(new Vector3(0f, 0.14f, -0.12f), new Vector3(0.04f, 0.07f, 0.04f), dark, 0.015f).Box(new Vector3(0f, 0.14f, 0.12f), new Vector3(0.04f, 0.07f, 0.04f), dark, 0.015f)
                        .Box(new Vector3(0f, -0.16f, -0.1f), new Vector3(0.06f, 0.14f, 0.07f), dark, 0.02f);
                    return new Points { rest = new Vector3(0.2f, -0.05f, 0.24f), muzzle = new Vector3(0f, 0.01f, 0.4f), right = new Vector3(0f, -0.17f, -0.1f), left = new Vector3(-0.03f, 0.16f, 0.04f), gaugeFrom = new Vector3(0.122f, 0.01f, -0.18f), gaugeTo = new Vector3(0.122f, 0.01f, 0.1f), pump = 0.08f };
            }
        }
    }
}
