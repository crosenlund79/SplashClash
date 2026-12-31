using UnityEngine;

namespace SplashClash
{
    /// <summary>Four different balloon models, not one model at four scales. All are built at radius 1.</summary>
    public static class BalloonVisuals
    {
        static readonly Mesh[] s_mesh = new Mesh[4 * Teams.Max];

        public static GameObject Create(BalloonSize size, int team, Transform parent)
        {
            int i = (int)size * Teams.Max + team;
            if (!s_mesh[i]) s_mesh[i] = Build(size, team);
            var go = new GameObject("Balloon " + size);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = s_mesh[i];
            go.AddComponent<MeshRenderer>().sharedMaterial = MaterialLibrary.Toy;
            return go;
        }

        static Mesh Build(BalloonSize size, int team)
        {
            Color c = Palette.Team[team], d = Palette.TeamDark[team], l = Palette.TeamLight[team];
            var k = new MeshKit();
            const float g = 0.95f;
            switch (size)
            {
                case BalloonSize.Small:
                    // Tight little dart: pointed teardrop.
                    k.Lathe(Vector3.zero, new[] { new Vector2(0f, -0.95f), new Vector2(0.55f, -0.8f), new Vector2(0.86f, -0.4f), new Vector2(0.86f, 0f), new Vector2(0.62f, 0.5f), new Vector2(0.3f, 0.95f), new Vector2(0.12f, 1.25f), new Vector2(0.24f, 1.45f), new Vector2(0f, 1.4f) }, l, g, Pattern.Plain, null, 18, true);
                    k.Torus(new Vector3(0f, 1.18f, 0f), 0.13f, 0.09f, d, 0.6f, Pattern.Plain, null, 0, 360, 12);
                    break;
                case BalloonSize.Medium:
                    // The classic.
                    k.Lathe(Vector3.zero, new[] { new Vector2(0f, -1f), new Vector2(0.6f, -0.82f), new Vector2(0.95f, -0.35f), new Vector2(0.97f, 0.1f), new Vector2(0.75f, 0.58f), new Vector2(0.35f, 0.92f), new Vector2(0.12f, 1.05f), new Vector2(0.26f, 1.24f), new Vector2(0f, 1.2f) }, c, g, Pattern.Plain, null, 22, true);
                    k.Torus(new Vector3(0f, 1.04f, 0f), 0.13f, 0.08f, d, 0.6f, Pattern.Plain, null, 0, 360, 12);
                    break;
                case BalloonSize.Large:
                    // Squat and striped.
                    k.Lathe(Vector3.zero, new[] { new Vector2(0f, -0.86f), new Vector2(0.65f, -0.75f), new Vector2(1f, -0.32f), new Vector2(1.03f, 0.08f), new Vector2(0.82f, 0.5f), new Vector2(0.4f, 0.78f), new Vector2(0.1f, 0.88f), new Vector2(0.2f, 1.04f), new Vector2(0f, 1f) }, c, g, Pattern.Plain, null, 26, true);
                    k.Torus(new Vector3(0f, 0.09f, 0f), 0.99f, 0.075f, Palette.White, 0.8f, Pattern.Plain, null, 0, 360, 30);
                    k.Torus(new Vector3(0f, -0.38f, 0f), 0.93f, 0.06f, Palette.White, 0.8f, Pattern.Plain, null, 0, 360, 30);
                    k.Torus(new Vector3(0f, 0.87f, 0f), 0.11f, 0.07f, d, 0.6f, Pattern.Plain, null, 0, 360, 12);
                    break;
                default:
                    // A wobbling monster with a face that knows what is about to happen.
                    k.Lathe(Vector3.zero, new[] { new Vector2(0f, -0.92f), new Vector2(0.62f, -0.82f), new Vector2(1.0f, -0.42f), new Vector2(1.06f, 0f), new Vector2(0.88f, 0.45f), new Vector2(0.48f, 0.8f), new Vector2(0.09f, 0.95f), new Vector2(0.18f, 1.1f), new Vector2(0f, 1.06f) }, c, g, Pattern.Plain, null, 30, true);
                    k.Torus(new Vector3(0f, 0.93f, 0f), 0.09f, 0.055f, d, 0.6f, Pattern.Plain, null, 0, 360, 12);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 2.4f, y = Mathf.Lerp(-0.7f, 0.6f, (i * 0.37f) % 1f), r = Mathf.Sqrt(Mathf.Max(0.1f, 1.08f - y * y)) * 0.97f;
                        var n = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                        if (n.z > 0.55f && Mathf.Abs(n.x) < 0.6f) continue;
                        k.Ball(n * 0.96f, new Vector3(0.3f, 0.3f, 0.12f), Palette.Sunny, 0.8f, Pattern.Plain, Quaternion.LookRotation(n), 12);
                    }
                    foreach (float x in new[] { -0.3f, 0.3f })
                    {
                        k.Ball(new Vector3(x, 0.22f, 0.9f), new Vector3(0.36f, 0.44f, 0.22f), Palette.White, 0.9f);
                        k.Ball(new Vector3(x * 0.85f, 0.2f, 0.99f), new Vector3(0.17f, 0.22f, 0.1f), Palette.Ink, 0.9f, Pattern.Plain, null, 12);
                    }
                    k.Ball(new Vector3(0f, -0.22f, 1.0f), new Vector3(0.44f, 0.26f, 0.12f), d, 0.6f);
                    break;
            }
            return k.Build("Balloon " + size);
        }
    }
}
