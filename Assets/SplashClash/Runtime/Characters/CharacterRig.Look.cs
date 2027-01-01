using System;
using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// What the kids wear. Everybody has a shirt, bands and shoes in the team colour over camouflage shorts; the outline tells the class:
    /// Sprayer = bandana, goggles and a tall backpack tank; Bomber = cap and balloons everywhere; Defender = sun hat and a fat swim vest.
    /// </summary>
    public sealed partial class CharacterRig
    {
        const float Matte = 0.1f;

        void Dress(ClassId cls, int team, int look)
        {
            Color c = Palette.Team[team], dark = Palette.TeamDark[team], light = Palette.TeamLight[team], skin = Palette.Skin(look);
            Color shorts = new[] { Palette.Camo, Palette.Khaki, Color.Lerp(Palette.Camo, Palette.OliveDark, 0.35f) }[look % 3], hair = HairColor(look);
            for (int s = 0; s < 2; s++) { Arm(s, cls, c, dark, light, skin); Leg(s, cls, c, dark, skin, shorts); }
            Hips(cls, c, dark, light, shorts);
            Torso(cls, team, c, dark, light, skin);
            Head(cls, team, look, c, dark, skin, hair);
        }

        static Color HairColor(int look)
        {
            Color c; ColorUtility.TryParseHtmlString(new[] { "#5B3A22", "#2B2320", "#B5622D", "#D9AE62", "#7A4B2A" }[(look * 7 + 1) % 5], out c); return c;
        }

        void Arm(int s, ClassId cls, Color c, Color dark, Color light, Color skin)
        {
            float x = s == 0 ? -1f : 1f, f = Mathf.Lerp(1f, _bulk, 0.8f) * 1.17f; bool def = cls == ClassId.Defender;
            var up = new MeshKit()
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.165f, 0.06f * f, 0.062f * f), new MeshKit.Ring(-0.15f, 0.066f * f, 0.068f * f), new MeshKit.Ring(-0.07f, 0.064f * f, 0.067f * f), new MeshKit.Ring(0f, 0.062f * f, 0.066f * f), new MeshKit.Ring(0.045f, 0.045f * f, 0.05f * f, 0f, -0.012f * x) }, c, Matte, Pattern.Cloth, null, 12)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.168f, 0.064f * f, 0.066f * f), new MeshKit.Ring(-0.164f, 0.069f * f, 0.071f * f), new MeshKit.Ring(-0.148f, 0.069f * f, 0.071f * f), new MeshKit.Ring(-0.144f, 0.064f * f, 0.066f * f) }, light, Matte, Pattern.Cloth, null, 12)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-ArmUpper - 0.02f, 0.03f * f, 0.032f * f), new MeshKit.Ring(-ArmUpper, 0.037f * f, 0.039f * f), new MeshKit.Ring(-0.2f, 0.041f * f, 0.044f * f), new MeshKit.Ring(-0.12f, 0.045f * f, 0.048f * f) }, skin, 0.28f, Pattern.Skin, null, 10);
            if (def) up.Blob(new Vector3(0.018f * x, 0.01f, 0f), d => new Vector3(d.x * 0.085f, d.y * 0.075f - 0.03f * d.y * d.y, d.z * 0.088f), dark, 0.35f, Pattern.Plain, null, 12);
            Mesh(s == 0 ? Bones[(int)Bone.UpperArmL] : Bones[(int)Bone.UpperArmR], up);

            var lo = new MeshKit()
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.225f, 0.026f * f, 0.03f * f), new MeshKit.Ring(-0.19f, 0.027f * f, 0.032f * f), new MeshKit.Ring(-0.1f, 0.037f * f, 0.04f * f), new MeshKit.Ring(-0.04f, 0.042f * f, 0.043f * f), new MeshKit.Ring(0.015f, 0.034f * f, 0.036f * f) }, skin, 0.28f, Pattern.Skin, null, 10)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.2f, 0.032f * f, 0.037f * f), new MeshKit.Ring(-0.196f, 0.037f * f, 0.042f * f), new MeshKit.Ring(-0.155f, 0.039f * f, 0.044f * f), new MeshKit.Ring(-0.15f, 0.034f * f, 0.039f * f) }, c, Matte, Pattern.Cloth, null, 12);
            // Hand: palm, curled fingers and a thumb on the inside.
            Color glove = def ? Palette.OliveDark : skin; Pattern hp = def ? Pattern.Cloth : Pattern.Skin;
            lo.Blob(new Vector3(0f, -0.25f, 0f), d => new Vector3(d.x * 0.029f, d.y * 0.045f, d.z * 0.041f), glove, 0.25f, hp, null, 10);
            for (int i = 0; i < 4; i++)
            {
                float z = -0.027f + i * 0.018f, len = i == 1 || i == 2 ? 1f : 0.86f;
                lo.Sweep(new[] { new Vector3(0.004f * x, -0.275f, z), new Vector3(0.008f * x, -0.275f - 0.032f * len, z), new Vector3(-0.012f * x, -0.275f - 0.046f * len, z), new Vector3(-0.03f * x, -0.275f - 0.03f * len, z) }, 0.0105f, 0.0105f, Vector3.forward, def ? skin : glove, 0.25f, Pattern.Skin, 6, 5);
            }
            lo.Sweep(new[] { new Vector3(-0.012f * x, -0.235f, 0.03f), new Vector3(-0.022f * x, -0.26f, 0.055f), new Vector3(-0.028f * x, -0.285f, 0.05f) }, 0.0125f, 0.0125f, Vector3.right, def ? skin : glove, 0.25f, Pattern.Skin, 6, 4);
            Mesh(s == 0 ? Bones[(int)Bone.LowerArmL] : Bones[(int)Bone.LowerArmR], lo);
        }

        void Leg(int s, ClassId cls, Color c, Color dark, Color skin, Color shorts)
        {
            float x = s == 0 ? -1f : 1f, f = Mathf.Lerp(1f, _bulk, 0.7f) * 1.12f;
            var up = new MeshKit()
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.3f, 0.08f * f, 0.083f * f), new MeshKit.Ring(-0.292f, 0.094f * f, 0.098f * f), new MeshKit.Ring(-0.2f, 0.09f * f, 0.096f * f), new MeshKit.Ring(-0.08f, 0.088f * f, 0.098f * f), new MeshKit.Ring(0.02f, 0.083f * f, 0.098f * f), new MeshKit.Ring(0.07f, 0.055f * f, 0.07f * f) }, shorts, Matte, Pattern.Camo, null, 14)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.303f, 0.088f * f, 0.092f * f), new MeshKit.Ring(-0.3f, 0.097f * f, 0.101f * f), new MeshKit.Ring(-0.275f, 0.096f * f, 0.1f * f), new MeshKit.Ring(-0.272f, 0.088f * f, 0.092f * f) }, shorts * 0.8f, Matte, Pattern.Camo, null, 14)
                // Cargo pocket with a flap.
                .Box(new Vector3(0.098f * f * x, -0.17f, 0f), new Vector3(0.036f, 0.1f, 0.105f), shorts * 0.92f, 0.012f, Matte, Pattern.Camo)
                .Box(new Vector3(0.102f * f * x, -0.125f, 0f), new Vector3(0.038f, 0.03f, 0.115f), shorts * 0.75f, 0.01f, Matte, Pattern.Camo)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-LegUpper - 0.03f, 0.043f * f, 0.046f * f), new MeshKit.Ring(-LegUpper, 0.05f * f, 0.053f * f, 0.004f), new MeshKit.Ring(-0.3f, 0.055f * f, 0.058f * f), new MeshKit.Ring(-0.24f, 0.062f * f, 0.065f * f) }, skin, 0.28f, Pattern.Skin, null, 12);
            Mesh(s == 0 ? Bones[(int)Bone.UpperLegL] : Bones[(int)Bone.UpperLegR], up);

            var lo = new MeshKit()
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.3f, 0.034f * f, 0.037f * f), new MeshKit.Ring(-0.2f, 0.043f * f, 0.048f * f, -0.007f), new MeshKit.Ring(-0.11f, 0.052f * f, 0.057f * f, -0.012f), new MeshKit.Ring(-0.03f, 0.049f * f, 0.051f * f), new MeshKit.Ring(0.02f, 0.042f * f, 0.044f * f) }, skin, 0.28f, Pattern.Skin, null, 12)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.35f, 0.037f * f, 0.042f * f), new MeshKit.Ring(-0.3f, 0.039f * f, 0.043f * f), new MeshKit.Ring(-0.235f, 0.046f * f, 0.051f * f, -0.005f), new MeshKit.Ring(-0.228f, 0.04f * f, 0.045f * f, -0.005f) }, Palette.White, Matte, Pattern.Cloth, null, 12)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.264f, 0.042f * f, 0.047f * f, -0.005f), new MeshKit.Ring(-0.262f, 0.0465f * f, 0.0515f * f, -0.005f), new MeshKit.Ring(-0.248f, 0.0475f * f, 0.0525f * f, -0.005f), new MeshKit.Ring(-0.246f, 0.042f * f, 0.047f * f, -0.005f) }, c, Matte, Pattern.Cloth, null, 12);
            // Sneaker: white sole and toe cap, upper in the team colour, a few laces.
            float sole = -LegLower - 0.05f;
            lo.Loft(new Vector3(0f, sole, 0.036f), new[] { new MeshKit.Ring(0f, 0.047f, 0.122f), new MeshKit.Ring(0.006f, 0.054f, 0.129f), new MeshKit.Ring(0.026f, 0.053f, 0.127f), new MeshKit.Ring(0.031f, 0.045f, 0.118f) }, Palette.White, 0.4f, Pattern.Plain, null, 18, 2.5f)
                .Blob(new Vector3(0f, sole + 0.026f, 0.036f), d =>
                {
                    // Low over the toes, high at the ankle.
                    float t = Mathf.InverseLerp(-1f, 1f, d.z); return new Vector3(d.x * 0.049f * Mathf.Lerp(0.95f, 1f, t), Mathf.Max(0f, d.y) * Mathf.Lerp(0.105f, 0.046f, Mathf.SmoothStep(0f, 1f, t * 1.15f)), d.z * 0.12f);
                }, cls == ClassId.Defender ? dark : c, 0.25f, Pattern.Cloth, null, 16)
                .Blob(new Vector3(0f, sole + 0.026f, 0.115f), d => new Vector3(d.x * 0.045f, Mathf.Max(0f, d.y) * 0.041f, d.z * 0.046f), Palette.White, 0.4f, Pattern.Plain, null, 12);
            for (int i = 0; i < 3; i++) lo.Capsule(new Vector3(-0.022f, sole + 0.079f + i * 0.011f, 0.083f - i * 0.021f), new Vector3(0.022f, sole + 0.079f + i * 0.011f, 0.083f - i * 0.021f), 0.005f, 0.005f, Palette.White, 0.2f, Pattern.Plain, 5);
            if (cls == ClassId.Defender)
                lo.Blob(new Vector3(0f, -0.005f, 0.018f), d => new Vector3(d.x * 0.063f, d.y * 0.075f, Mathf.Max(-0.2f, d.z) * 0.055f), c, 0.4f, Pattern.Plain, null, 12)
                    .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.035f, 0.055f, 0.057f), new MeshKit.Ring(-0.033f, 0.059f, 0.061f), new MeshKit.Ring(-0.015f, 0.059f, 0.061f), new MeshKit.Ring(-0.013f, 0.055f, 0.057f) }, Palette.Webbing, Matte, Pattern.Cloth, null, 12);
            Mesh(s == 0 ? Bones[(int)Bone.LowerLegL] : Bones[(int)Bone.LowerLegR], lo);
        }

        void Hips(ClassId cls, Color c, Color dark, Color light, Color shorts)
        {
            float b = _bulk;
            var k = new MeshKit()
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.12f, 0.075f * b, 0.07f * b), new MeshKit.Ring(-0.08f, 0.145f * b, 0.108f * b), new MeshKit.Ring(0f, 0.16f * b, 0.118f * b), new MeshKit.Ring(0.07f, 0.148f * b, 0.11f * b), new MeshKit.Ring(0.1f, 0.14f * b, 0.104f * b) }, shorts, Matte, Pattern.Camo, null, 18)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(0.048f, 0.15f * b, 0.112f * b), new MeshKit.Ring(0.052f, 0.161f * b, 0.122f * b), new MeshKit.Ring(0.088f, 0.158f * b, 0.12f * b), new MeshKit.Ring(0.092f, 0.148f * b, 0.11f * b) }, Palette.Webbing, Matte, Pattern.Cloth, null, 20)
                .Box(new Vector3(0f, 0.07f, 0.122f * b), new Vector3(0.05f, 0.042f, 0.018f), dark, 0.007f, 0.55f);
            if (cls == ClassId.Bomber)
            {
                // Water balloons tied to the belt and a bulging net bag.
                Color[] mix = { c, Palette.Sunny, light, c, Palette.Coral, light };
                for (int i = 0; i < 6; i++) { float a = (200f + i * 28f) * Mathf.Deg2Rad; k.WaterBalloon(new Vector3(Mathf.Cos(a) * 0.17f, 0.045f, Mathf.Sin(a) * 0.14f), 0.036f + 0.005f * (i % 3), mix[i], dark, Quaternion.Euler(Mathf.Sin(a) * 10f, 0f, -Mathf.Cos(a) * 14f), 10); }
                Pouch(k, new Vector3(-0.2f, -0.02f, 0.045f), new Vector3(0.085f, 0.13f, 0.12f), Palette.Canvas, dark);
                k.WaterBalloon(new Vector3(-0.205f, 0.12f, 0.02f), 0.042f, c, dark, Quaternion.Euler(0f, 0f, 30f), 10).WaterBalloon(new Vector3(-0.205f, 0.115f, 0.075f), 0.04f, Palette.Sunny, dark, Quaternion.Euler(20f, 0f, 10f), 10);
                Pouch(k, new Vector3(0.195f, 0f, 0.05f), new Vector3(0.06f, 0.095f, 0.09f), Palette.Olive, c);
            }
            else
            {
                Pouch(k, new Vector3(-0.185f * b, 0.02f, 0.03f), new Vector3(0.05f, 0.095f, 0.09f), Palette.Olive, c);
                if (cls == ClassId.Sprayer) k.WaterBalloon(new Vector3(0.185f, 0.05f, -0.02f), 0.038f, light, dark, null, 10).WaterBalloon(new Vector3(0.18f, 0.05f, 0.045f), 0.034f, c, dark, null, 10);
                else Pouch(k, new Vector3(0.185f * b, 0.02f, 0.03f), new Vector3(0.05f, 0.095f, 0.09f), Palette.Olive, c);
            }
            Mesh(Bones[(int)Bone.Pelvis], k);
        }

        static void Pouch(MeshKit k, Vector3 at, Vector3 size, Color body, Color flap)
        {
            k.Box(at, size, body, Mathf.Min(size.x, size.z) * 0.3f, Matte, Pattern.Cloth)
                .Box(at + Vector3.up * size.y * 0.36f, new Vector3(size.x * 1.08f, size.y * 0.36f, size.z * 1.06f), body * 0.82f, Mathf.Min(size.x, size.z) * 0.26f, Matte, Pattern.Cloth)
                .Box(at + new Vector3(Mathf.Sign(at.x) * size.x * 0.54f, size.y * 0.26f, 0f), new Vector3(0.012f, size.y * 0.2f, size.z * 0.3f), flap, 0.004f, 0.3f);
        }

        void Torso(ClassId cls, int team, Color c, Color dark, Color light, Color skin)
        {
            float b = _bulk; Transform chest = Bones[(int)Bone.Chest];
            var k = new MeshKit()
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(-0.1f, 0.138f * b, 0.1f * b), new MeshKit.Ring(-0.06f, 0.148f * b, 0.108f * b), new MeshKit.Ring(0.04f, 0.15f * b, 0.108f * b), new MeshKit.Ring(0.15f, 0.166f * b, 0.116f * b), new MeshKit.Ring(0.23f, 0.172f * b, 0.115f * b), new MeshKit.Ring(0.285f, 0.145f * b, 0.1f * b), new MeshKit.Ring(0.318f, 0.085f * b, 0.075f * b), new MeshKit.Ring(0.332f, 0.056f, 0.056f) }, c, Matte, Pattern.Cloth, null, 20)
                .Loft(Vector3.zero, new[] { new MeshKit.Ring(0.27f, 0.046f, 0.046f), new MeshKit.Ring(0.42f, 0.046f, 0.048f) }, skin, 0.28f, Pattern.Skin, null, 12)
                .Torus(new Vector3(0f, 0.327f, 0.002f), 0.055f, 0.011f, light, Matte, Pattern.Cloth, null, 0f, 360f, 16);
            var tank = new MeshKit();
            if (cls == ClassId.Defender) Lifevest(k, team, c, dark, light, b); else Vest(k, team, cls, c, dark, light, b);

            if (cls == ClassId.Sprayer)
            {
                // Tall pressure tank on a frame: you can see from behind how much water is left.
                tank.Loft(new Vector3(0f, 0.02f, -0.245f), Bottle(0.125f, 0.4f), light, 0.96f, Pattern.Tank, null, 20);
                foreach (float y in new[] { 0.07f, 0.3f }) tank.Loft(new Vector3(0f, y, -0.245f), new[] { new MeshKit.Ring(-0.016f, 0.122f, 0.122f), new MeshKit.Ring(-0.012f, 0.134f, 0.134f), new MeshKit.Ring(0.012f, 0.134f, 0.134f), new MeshKit.Ring(0.016f, 0.122f, 0.122f) }, c, 0.55f, Pattern.Plain, null, 20);
                tank.Cylinder(new Vector3(0f, 0.445f, -0.245f), 0.045f, 0.05f, Palette.ToyOrange, 0.6f).Cylinder(new Vector3(0f, 0.475f, -0.245f), 0.034f, 0.025f, dark, 0.5f)
                    .Box(new Vector3(0f, -0.045f, -0.245f), new Vector3(0.2f, 0.05f, 0.19f), dark, 0.02f, 0.5f)
                    .Cylinder(new Vector3(0.118f, -0.005f, -0.2f), 0.02f, 0.05f, Palette.ToyYellow, 0.6f, Pattern.Plain, Quaternion.Euler(0f, 0f, 90f));
                tank.Box(new Vector3(0f, 0.19f, -0.132f), new Vector3(0.24f, 0.34f, 0.03f), Palette.Webbing, 0.012f, Matte, Pattern.Cloth);
                Symbol(tank, new Vector3(0f, 0.185f, -0.378f), team, Palette.White, 0.052f, Quaternion.Euler(0f, 180f, 0f));
                _outlet = Point("Hose outlet", chest, new Vector3(0.14f, -0.005f, -0.2f));
            }
            else if (cls == ClassId.Bomber)
            {
                // Flat drink-pack between two racks of balloons.
                tank.Loft(new Vector3(0f, 0.0f, -0.165f), new[] { new MeshKit.Ring(0f, 0.06f, 0.03f), new MeshKit.Ring(0.02f, 0.09f, 0.045f), new MeshKit.Ring(0.19f, 0.09f, 0.045f), new MeshKit.Ring(0.225f, 0.06f, 0.03f) }, light, 0.96f, Pattern.Tank, null, 18, 3f)
                    .Cylinder(new Vector3(0f, 0.24f, -0.165f), 0.026f, 0.035f, Palette.ToyOrange, 0.6f)
                    .Loft(new Vector3(0f, 0.1f, -0.165f), new[] { new MeshKit.Ring(-0.016f, 0.09f, 0.046f), new MeshKit.Ring(-0.012f, 0.1f, 0.055f), new MeshKit.Ring(0.012f, 0.1f, 0.055f), new MeshKit.Ring(0.016f, 0.09f, 0.046f) }, c, Matte, Pattern.Cloth, null, 18, 3f);
                Color[] mix = { c, Palette.Sunny, light, Palette.Coral, c, Palette.Sunny, light };
                foreach (float x in new[] { -1f, 1f }) for (int i = 0; i < 3; i++) k.WaterBalloon(new Vector3(x * 0.135f, 0.27f - i * 0.085f, -0.13f), 0.04f, mix[i + (x > 0f ? 2 : 0)], dark, Quaternion.Euler(-14f, 0f, x * 12f), 10);
                // Bandolier across the chest, one balloon per loop.
                var path = new[] { new Vector3(-0.15f, 0.285f, -0.02f), new Vector3(-0.1f, 0.25f, 0.13f), new Vector3(0.02f, 0.12f, 0.158f), new Vector3(0.13f, -0.01f, 0.115f), new Vector3(0.165f, -0.05f, 0f), new Vector3(0.1f, 0.02f, -0.12f), new Vector3(-0.04f, 0.17f, -0.135f), new Vector3(-0.13f, 0.28f, -0.08f), new Vector3(-0.15f, 0.285f, -0.02f) };
                k.Sweep(path, 0.026f, 0.007f, new Vector3(0.01f, 0.02f, 1f), Palette.Webbing, Matte, Pattern.Cloth, 8, 32);
                for (int i = 0; i < 5; i++) { var p = MeshKit.Spline(path, (0.95f + i * 0.5f) / 8f); k.WaterBalloon(p + new Vector3(0f, 0.012f, 0.014f), 0.027f, mix[i], dark, Quaternion.Euler(-16f, 0f, 14f), 9); }
                _outlet = Point("Hose outlet", chest, new Vector3(0.09f, 0.02f, -0.17f));
            }
            else
            {
                // Short fat drum lying across the back.
                tank.Loft(new Vector3(0f, 0.15f, -0.27f), new[] { new MeshKit.Ring(-0.17f, 0.06f, 0.06f), new MeshKit.Ring(-0.15f, 0.108f, 0.108f), new MeshKit.Ring(0.15f, 0.108f, 0.108f), new MeshKit.Ring(0.17f, 0.06f, 0.06f) }, light, 0.96f, Pattern.Tank, Quaternion.Euler(0f, 0f, 90f), 20);
                foreach (float x in new[] { -0.165f, 0.165f }) tank.Cylinder(new Vector3(x, 0.15f, -0.27f), 0.116f, 0.03f, c, 0.55f, Pattern.Plain, Quaternion.Euler(0f, 0f, 90f), -1f, 20);
                tank.Cylinder(new Vector3(0f, 0.27f, -0.27f), 0.034f, 0.045f, Palette.ToyOrange, 0.6f).Box(new Vector3(0f, 0.13f, -0.17f), new Vector3(0.2f, 0.16f, 0.06f), Palette.Webbing, 0.015f, Matte, Pattern.Cloth);
                Symbol(tank, new Vector3(0f, 0.15f, -0.384f), team, Palette.White, 0.05f, Quaternion.Euler(0f, 180f, 0f));
                _outlet = Point("Hose outlet", chest, new Vector3(0.185f, 0.12f, -0.25f));
            }
            Mesh(chest, k); Mesh(chest, tank, "Tank", TankMat);
        }

        static MeshKit.Ring[] Bottle(float r, float h)
        {
            return new[] { new MeshKit.Ring(-0.035f, r * 0.55f, r * 0.55f), new MeshKit.Ring(-0.02f, r * 0.9f, r * 0.9f), new MeshKit.Ring(0.02f, r, r), new MeshKit.Ring(h - 0.1f, r, r), new MeshKit.Ring(h - 0.04f, r * 0.86f, r * 0.86f), new MeshKit.Ring(h - 0.005f, r * 0.55f, r * 0.55f), new MeshKit.Ring(h + 0.01f, r * 0.3f, r * 0.3f) };
        }

        /// <summary>Toy tactical vest: olive panels with a coloured edge, open at the sides so the team shirt shows.</summary>
        void Vest(MeshKit k, int team, ClassId cls, Color c, Color dark, Color light, float b)
        {
            Func<float, MeshKit.Ring[]> panel = g => new[] { new MeshKit.Ring(-0.075f - g, 0.158f * b + g, 0.118f * b + g), new MeshKit.Ring(0.04f, 0.163f * b + g, 0.122f * b + g), new MeshKit.Ring(0.15f, 0.176f * b + g, 0.131f * b + g), new MeshKit.Ring(0.225f + g, 0.168f * b + g, 0.126f * b + g) };
            foreach (float side in new[] { 90f, 270f })
            {
                k.Loft(Vector3.zero, panel(0.006f), c, 0.25f, Pattern.Cloth, null, 12, 2.3f, side - 63f, side + 63f, false);
                k.Loft(Vector3.zero, panel(0.013f), Palette.Olive, Matte, Pattern.Cloth, null, 12, 2.3f, side - 56f, side + 56f, false);
            }
            foreach (float x in new[] { -1f, 1f })
            {
                k.Sweep(new[] { new Vector3(0.095f * x * b, 0.19f, 0.137f * b), new Vector3(0.1f * x * b, 0.262f, 0.118f * b), new Vector3(0.108f * x * b, 0.318f, 0.03f), new Vector3(0.106f * x * b, 0.31f, -0.05f), new Vector3(0.098f * x * b, 0.25f, -0.122f * b), new Vector3(0.095f * x * b, 0.18f, -0.135f * b) }, 0.036f, 0.011f, Vector3.up + Vector3.forward * 0.01f, Palette.Olive, Matte, Pattern.Cloth, 8, 16);
                // Side straps with a buckle.
                foreach (float y in new[] { -0.02f, 0.09f }) k.Box(new Vector3(0.163f * x * b, y, 0f), new Vector3(0.022f, 0.026f, 0.15f), Palette.Webbing, 0.006f, Matte, Pattern.Cloth).Box(new Vector3(0.172f * x * b, y, 0.01f), new Vector3(0.016f, 0.036f, 0.036f), Palette.Rubber, 0.005f, 0.45f);
                // Chest pockets.
                if (cls == ClassId.Sprayer || x > 0f) { k.Box(new Vector3(0.078f * x, 0.005f, 0.142f * b), new Vector3(0.095f, 0.085f, 0.04f), Palette.Olive * 0.95f, 0.012f, Matte, Pattern.Cloth).Box(new Vector3(0.078f * x, 0.042f, 0.147f * b), new Vector3(0.102f, 0.03f, 0.044f), Palette.OliveDark, 0.01f, Matte, Pattern.Cloth); }
            }
            k.Box(new Vector3(0f, 0.07f, 0.139f * b), new Vector3(0.011f, 0.27f, 0.012f), Palette.Rubber, 0.003f, 0.4f);
            if (cls == ClassId.Sprayer) { k.Box(new Vector3(0.078f, 0.135f, 0.143f), new Vector3(0.085f, 0.07f, 0.012f), c, 0.005f, 0.2f, Pattern.Cloth); Symbol(k, new Vector3(0.078f, 0.133f, 0.15f), team, Palette.White, 0.026f); }
        }

        /// <summary>Foam swim vest: fat ribs in the team colour, olive yoke, big buckles.</summary>
        void Lifevest(MeshKit k, int team, Color c, Color dark, Color light, float b)
        {
            for (int i = 0; i < 4; i++)
            {
                float y = -0.055f + i * 0.082f, x = 0.196f + (i == 1 || i == 2 ? 0.012f : 0f), z = 0.152f + (i == 1 || i == 2 ? 0.01f : 0f); Color col = i == 2 ? Palette.White : c;
                foreach (float side in new[] { 90f, 270f })
                    k.Loft(new Vector3(0f, y, 0f), new[] { new MeshKit.Ring(-0.042f, x - 0.028f, z - 0.028f), new MeshKit.Ring(-0.032f, x - 0.006f, z - 0.006f), new MeshKit.Ring(-0.012f, x + 0.004f, z + 0.004f), new MeshKit.Ring(0.012f, x + 0.004f, z + 0.004f), new MeshKit.Ring(0.032f, x - 0.006f, z - 0.006f), new MeshKit.Ring(0.042f, x - 0.028f, z - 0.028f) }, col, 0.3f, Pattern.Cloth, null, 16, 2.6f, side - 82f, side + 82f, false);
            }
            foreach (float x in new[] { -1f, 1f })
            {
                k.Sweep(new[] { new Vector3(0.1f * x, 0.2f, 0.148f), new Vector3(0.112f * x, 0.285f, 0.12f), new Vector3(0.125f * x, 0.33f, 0.02f), new Vector3(0.112f * x, 0.29f, -0.1f), new Vector3(0.1f * x, 0.2f, -0.142f) }, 0.052f, 0.026f, Vector3.up + Vector3.forward * 0.01f, Palette.Olive, Matte, Pattern.Cloth, 8, 16);
                foreach (float y in new[] { 0f, 0.15f }) k.Box(new Vector3(0.075f * x, y, 0.163f), new Vector3(0.14f, 0.03f, 0.016f), Palette.Webbing, 0.005f, Matte, Pattern.Cloth);
            }
            foreach (float y in new[] { 0f, 0.15f }) k.Box(new Vector3(0f, y, 0.17f), new Vector3(0.058f, 0.046f, 0.022f), Palette.Rubber, 0.008f, 0.5f);
            Symbol(k, new Vector3(0.095f, 0.235f, 0.155f), team, Palette.White, 0.03f);
        }

        // ------------------------------------------------------------------ head

        const float HeadY = 0.175f, HeadScale = 1.13f;

        /// <summary>Soft child's head: round skull, full cheeks, small chin. d is a unit direction.</summary>
        static Vector3 Skull(Vector3 d, float grow = 0f)
        {
            float low = Mathf.Clamp01(-d.y), front = Mathf.Clamp01(d.z);
            float x = (0.148f + grow) * (1f - 0.3f * low * low), y = d.y > 0f ? 0.172f + grow : 0.168f + grow * 0.5f, z = (d.z > 0f ? 0.15f - 0.012f * front * (1f - low) : 0.165f) + grow;
            x += 0.01f * Mathf.Exp(-Mathf.Pow((d.y + 0.28f) * 4f, 2f)) * front; z *= 1f - 0.16f * low * low * (d.z > 0f ? 0.4f : 1.7f);
            return new Vector3(d.x * x, d.y * y, d.z * z);
        }

        /// <summary>Hair as one soft cap whose lower edge follows a hairline, plus loose locks.</summary>
        static void Hair(MeshKit k, Color hair, int style, bool covered, System.Random rnd)
        {
            Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a); Vector3 o = new Vector3(0f, HeadY, 0f);
            Func<Vector3, float> line = d => d.z > 0f ? Mathf.Lerp(0.02f, 0.52f, Mathf.SmoothStep(0f, 1f, d.z * 1.25f)) : Mathf.Lerp(0.02f, style == 3 ? -0.95f : -0.55f, -d.z);
            k.Blob(o, d => { float on = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(line(d) - 0.14f, line(d) + 0.1f, d.y)); float lump = 0.006f * Mathf.Sin(d.x * 17f + d.z * 9f) * Mathf.Sin(d.z * 19f + d.y * 8f); return Skull(d, Mathf.Lerp(-0.022f, 0.02f + lump + (style == 2 && !covered ? 0.016f : 0f), on)); }, hair, 0.22f, Pattern.Hair, null, 26);
            if (style == 2)
            {
                // Curls.
                for (int i = 0; i < 46; i++)
                {
                    float y = 1f - 1.5f * (i + 0.5f) / 46f, a = i * 2.39996f, s = Mathf.Sqrt(1f - y * y); var d = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                    if (d.y < line(d) + 0.04f || (covered && d.y > 0.3f)) continue; float r = R(0.03f, 0.042f);
                    k.Ball(o + Skull(d, 0.024f), Vector3.one * r * 1.9f, hair * R(0.85f, 1.15f), 0.22f, Pattern.Hair, null, 7);
                }
                return;
            }
            int n = covered ? 36 : 76;
            for (int i = 0; i < n; i++)
            {
                // Locks start higher up and fall along the head, tips lift off a little.
                float a = i * 2.39996f, y = covered ? R(0.05f, 0.3f) : Mathf.Lerp(0.97f, 0.1f, (i + 0.5f) / n), s = Mathf.Sqrt(1f - y * y); var d = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                if (d.y < line(d) - 0.02f && d.z > 0f) continue;
                Vector3 p = o + Skull(d, 0.014f), flow = Vector3.ProjectOnPlane(Vector3.down + new Vector3(0.5f, 0f, d.z > 0.2f ? 0.55f : -0.2f) * (style == 0 ? 1f : 0.4f), d).normalized; float len = R(0.055f, 0.105f) * (style == 3 && d.z < 0.25f ? 1.5f : 1f);
                if (d.y > 0.75f) flow = (flow + new Vector3(R(-1f, 1f), 0f, R(-0.6f, 1f))).normalized;
                Vector3 q = p + flow * len * 0.55f + d * R(0.008f, 0.02f), e = p + flow * len + d * (style == 0 ? R(0.014f, 0.045f) : 0.008f);
                float w = R(0.012f, 0.021f); k.Sweep(new[] { p, q, e }, t => new Vector2(w * Mathf.Sqrt(Mathf.Clamp01(1f - t * t * 0.98f)), 0.0095f * (1f - t * 0.8f)), d, hair * R(0.86f, 1.16f), 0.22f, Pattern.Hair, 6, 4);
            }
        }

        void Head(ClassId cls, int team, int look, Color c, Color dark, Color skin, Color hair)
        {
            Transform head = Bones[(int)Bone.Head]; var rnd = new System.Random(look * 97 + 13); Vector3 o = new Vector3(0f, HeadY, 0f); int style = (look * 5 + (int)cls) % 4;
            Color blush = Color.Lerp(skin, Palette.Coral, 0.3f), lip = Color.Lerp(skin, new Color(0.62f, 0.2f, 0.18f), 0.45f);
            var k = new MeshKit().Blob(o, d => Skull(d), skin, 0.3f, Pattern.Skin, null, 28);
            // Nose, ears, cheeks.
            k.Blob(o + new Vector3(0f, -0.022f, 0.139f), d => new Vector3(d.x * (0.018f + 0.007f * Mathf.Clamp01(-d.y)), d.y * 0.023f, d.z * (0.014f + 0.01f * Mathf.Clamp01(-d.y + 0.3f))), Color.Lerp(skin, blush, 0.35f), 0.32f, Pattern.Skin, null, 12);
            foreach (float x in new[] { -1f, 1f })
            {
                k.Blob(o + new Vector3(0.147f * x, -0.012f, -0.008f), d => new Vector3(d.x * 0.016f, d.y * 0.036f, d.z * 0.024f), skin, 0.28f, Pattern.Skin, Quaternion.Euler(0f, x * 24f, 0f), 10).Ball(o + new Vector3(0.158f * x, -0.012f, -0.002f), new Vector3(0.01f, 0.04f, 0.024f), blush, 0.25f, Pattern.Skin, Quaternion.Euler(0f, x * 24f, 0f), 8);
                k.Ball(o + new Vector3(0.082f * x, -0.058f, 0.112f), new Vector3(0.046f, 0.03f, 0.014f), blush, 0.25f, Pattern.Skin, Quaternion.Euler(8f, x * 32f, 0f), 10);
            }
            if (look % 2 == 0) for (int i = 0; i < 7; i++) { float fx = (i - 3) * 0.017f; k.Ball(o + new Vector3(fx, -0.03f - 0.008f * (i % 2) + Mathf.Abs(fx) * 0.1f, 0.1405f - fx * fx * 2.9f), new Vector3(0.0058f, 0.0058f, 0.004f), skin * 0.72f, 0.2f, Pattern.Plain, null, 6); }

            bool covered = cls != ClassId.Sprayer; Hair(k, hair, style, covered, rnd);
            Tail = new GameObject("Tails").transform; Tail.SetParent(head, false); var tail = new MeshKit(); Tail.localPosition = new Vector3(0f, HeadY + 0.03f, -0.165f);

            if (cls == ClassId.Sprayer)
            {
                // Folded bandana with a knot, clear splash goggles on an elastic strap.
                Band(k, o, 0.028f, 0.026f, 0.05f, c, -9f); Band(k, o, 0.031f, 0.005f, 0.072f, Palette.White, -9f);
                k.Ball(o + new Vector3(0f, 0.032f, -0.196f), new Vector3(0.05f, 0.045f, 0.035f), c, Matte, Pattern.Cloth, null, 10);
                foreach (float x in new[] { -1f, 1f }) tail.Sweep(new[] { new Vector3(0.005f * x, 0f, -0.03f), new Vector3(0.03f * x, -0.035f, -0.075f), new Vector3((0.045f + 0.012f * x) * x, -0.1f, -0.1f), new Vector3((0.05f + 0.02f * x) * x, -0.165f - 0.02f * x, -0.12f) }, t => new Vector2(Mathf.Lerp(0.012f, 0.032f, t) * (t > 0.96f ? 0.5f : 1f), 0.004f), Vector3.back, x > 0f ? c : dark, Matte, Pattern.Cloth, 6, 10);
                Goggles(k, o + new Vector3(0f, 0.012f, 0f), dark, 0f);
            }
            else if (cls == ClassId.Bomber)
            {
                // Baseball cap, turned backwards on every second kid, with goggles parked on top.
                bool back = look % 2 == 1; Quaternion turn = Quaternion.Euler(0f, back ? 180f : 0f, 0f);
                k.Blob(o, d => { float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.4f, d.y + d.z * (back ? -0.02f : 0.06f))); return Skull(d, Mathf.Lerp(-0.03f, 0.034f + 0.014f * Mathf.Clamp01(d.y), t)); }, c, Matte, Pattern.Cloth, null, 26);
                Band(k, o, 0.037f, 0.011f, 0.062f, dark, back ? 2f : -4f);
                k.Ball(o + Vector3.up * 0.221f, new Vector3(0.03f, 0.014f, 0.03f), dark, Matte, Pattern.Cloth, null, 8);
                k.Blob(o + turn * new Vector3(0f, 0.06f, 0.15f), d => { float z = Mathf.Max(0f, d.z); return new Vector3(d.x * 0.128f, d.y * 0.009f - d.x * d.x * 0.03f - z * 0.016f, z * 0.125f - 0.015f); }, back ? dark : c, Matte, Pattern.Cloth, turn, 20);
                Symbol(k, o + new Vector3(0f, back ? 0.115f : 0.118f, back ? 0.173f : 0.186f), team, Palette.White, 0.032f, Quaternion.Euler(-24f, 0f, 0f));
                if (style == 1 || style == 3) Ponytail(tail, hair, rnd);
            }
            else
            {
                // Wide-brimmed sun hat with a coloured band and chin cord.
                k.Blob(o, d => { float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.38f, d.y)); return Skull(d, Mathf.Lerp(-0.03f, 0.036f + 0.012f * Mathf.Clamp01(d.y * 1.5f - 0.6f), t)); }, Palette.Olive, Matte, Pattern.Camo, null, 26);
                k.Loft(o + Vector3.up * 0.062f, new[] { new MeshKit.Ring(0.006f, 0.17f, 0.18f), new MeshKit.Ring(0.002f, 0.21f, 0.22f), new MeshKit.Ring(-0.016f, 0.262f, 0.272f), new MeshKit.Ring(-0.026f, 0.266f, 0.276f), new MeshKit.Ring(-0.022f, 0.25f, 0.26f), new MeshKit.Ring(-0.006f, 0.17f, 0.18f) }, Palette.Olive, Matte, Pattern.Camo, null, 30, 2f, 0f, 360f, false);
                Band(k, o, 0.041f, 0.017f, 0.084f, c, 0f);
                foreach (float x in new[] { -1f, 1f }) k.Sweep(new[] { o + new Vector3(0.168f * x, 0.05f, 0.02f), o + new Vector3(0.158f * x, -0.06f, 0.035f), o + new Vector3(0.1f * x, -0.155f, 0.055f), o + new Vector3(0f, -0.182f, 0.06f) }, 0.006f, 0.006f, Vector3.forward, Palette.Webbing, Matte, Pattern.Plain, 6, 9);
                k.Ball(o + new Vector3(0f, -0.185f, 0.062f), new Vector3(0.022f, 0.028f, 0.022f), c, 0.5f, Pattern.Plain, null, 8);
                Symbol(k, o + new Vector3(0f, 0.09f, 0.196f), team, Palette.White, 0.022f, Quaternion.Euler(-12f, 0f, 0f));
                if (style == 1 || style == 3) Ponytail(tail, hair, rnd);
            }
            Mesh(head, k);
            if (tail.VertexCount > 0) { var g = Mesh(Tail, tail, "Tail mesh", Skins[(int)HitRegion.Head]); g.transform.localPosition = Vector3.zero; }
            Faces(head, o, skin, hair, lip, look);
            // Kids: a head a little larger than life, sitting low on the shoulders.
            foreach (Transform t in head) if (t.GetComponent<Renderer>() || t == Tail) { t.localScale = Vector3.one * HeadScale; t.localPosition *= HeadScale; }
        }

        static void Ponytail(MeshKit k, Color hair, System.Random rnd)
        {
            k.Torus(new Vector3(0f, -0.015f, -0.018f), 0.022f, 0.011f, Palette.ToyOrange, 0.2f, Pattern.Cloth, Quaternion.Euler(70f, 0f, 0f), 0f, 360f, 12);
            for (int i = 0; i < 6; i++) { float a = i * 1.05f, x = Mathf.Cos(a) * 0.016f, y = Mathf.Sin(a) * 0.012f; k.Sweep(new[] { new Vector3(x * 0.6f, -0.01f + y, -0.01f), new Vector3(x * 2f, -0.02f + y, -0.06f), new Vector3(x * 2.4f, -0.1f + y * 2f, -0.085f), new Vector3(x * 1.2f, -0.19f - 0.03f * (float)rnd.NextDouble(), -0.07f) }, t => Vector2.one * 0.02f * Mathf.Sqrt(Mathf.Clamp01(1f - t * t)), Vector3.back, hair * (0.9f + 0.05f * i), 0.22f, Pattern.Hair, 6, 8); }
        }

        /// <summary>A strap that hugs the head at a given height, tilted down towards the back.</summary>
        static void Band(MeshKit k, Vector3 o, float grow, float half, float y, Color c, float tilt)
        {
            var rings = new MeshKit.Ring[5];
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f * 2f - 1f, h = y + t * half, s = Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow(h / 0.172f, 2f))), g = grow - 0.006f * t * t - (Mathf.Abs(t) > 0.9f ? 0.005f : 0f);
                rings[i] = new MeshKit.Ring(h, 0.148f * s + g, 0.1575f * s + g, -0.0075f);
            }
            k.Loft(o, rings, c, Matte, Pattern.Cloth, Quaternion.Euler(tilt, 0f, 0f), 28, 2f, 0f, 360f, false);
        }

        static void Goggles(MeshKit k, Vector3 o, Color frame, float tilt)
        {
            // Soft rectangular rim around both eyes; the lens stays open so the eyes can be read.
            Func<float, float, Vector3> at = (a, g) =>
            {
                float c = Mathf.Cos(a), s = Mathf.Sin(a), e = 0.62f; float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * (0.108f + g), y = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * (0.046f + g);
                if (y < 0f) y *= 1f - 0.45f * Mathf.Exp(-Mathf.Pow(x * 34f, 2f)); return new Vector3(x, y, Mathf.Sqrt(Mathf.Max(0.0001f, 1f - x * x / 0.027f)) * 0.158f);
            };
            foreach (var r in new[] { new Vector3(0.004f, 0.01f, 0f), new Vector3(-0.002f, 0.0055f, 0.01f) })
            {
                var p = new Vector3[29]; for (int i = 0; i < p.Length; i++) { p[i] = o + at(i / 28f * Mathf.PI * 2f, r.x); p[i].z += r.z; }
                k.Sweep(p, r.y, r.y, Vector3.forward, r.z > 0f ? Color.Lerp(Palette.Sky, Color.white, 0.5f) : frame, 0.7f, Pattern.Plain, 6, 28);
            }
            foreach (float x in new[] { -1f, 1f }) k.Sweep(new[] { o + new Vector3(0.112f * x, 0f, 0.118f), o + new Vector3(0.163f * x, 0.003f, 0.02f), o + new Vector3(0.14f * x, 0.01f, -0.1f), o + new Vector3(0.02f * x, 0.016f, -0.187f) }, 0.013f, 0.004f, Vector3.right * x + Vector3.forward * 0.02f, Palette.Rubber, Matte, Pattern.Cloth, 6, 12);
        }

        void Faces(Transform head, Vector3 o, Color skin, Color hair, Color lip, int look)
        {
            Color iris; ColorUtility.TryParseHtmlString(new[] { "#5A3B22", "#3F7FB5", "#4E8A4A", "#7A5230" }[(look * 3 + 1) & 3], out iris);
            Color brow = hair * 0.8f, mouth = new Color(0.36f, 0.1f, 0.12f), white = Palette.White;
            var normal = new MeshKit(); var dizzy = new MeshKit(); var shock = new MeshKit(); var happy = new MeshKit();
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 e = o + new Vector3(0.056f * x, 0.008f, 0.1285f); var turn = Quaternion.Euler(0f, 20f * x, 0f);
                Eye(normal, e, turn, 0.88f, 1.05f, iris, skin, -0.004f * x); Eye(shock, e + Vector3.up * 0.004f, turn, 1.22f, 0.72f, iris, skin, 0f);
                Brow(normal, o, x, 0.062f, 0.004f, brow); Brow(shock, o, x, 0.088f, 0.01f, brow); Brow(happy, o, x, 0.072f, 0.006f, brow); Brow(dizzy, o, x, 0.066f, -0.012f, brow);
                // Dizzy: crosses. Happy: closed arcs.
                dizzy.Ball(e, new Vector3(0.056f, 0.06f, 0.026f), white, 0.7f, Pattern.Plain, turn, 14);
                foreach (float r in new[] { -45f, 45f }) dizzy.Box(e + turn * Vector3.forward * 0.0135f, new Vector3(0.01f, 0.044f, 0.006f), Palette.Ink, 0.0025f, 0.4f, Pattern.Plain, turn * Quaternion.Euler(0f, 0f, r));
                happy.Sweep(Arc(e + turn * Vector3.forward * 0.009f, turn, 0.026f, 0.02f, 1f), 0.0052f, 0.0052f, Vector3.forward, Palette.Ink, 0.4f, Pattern.Plain, 6, 8);
            }
            Vector3 m = o + new Vector3(0f, -0.083f, 0.1305f);
            if (look % 3 != 2) Mouth(normal, m + Vector3.up * 0.004f, 0.034f, 0.02f, mouth, white, true); else normal.Sweep(Arc(m + new Vector3(0.006f, 0.006f, 0f), Quaternion.Euler(10f, 0f, -4f), 0.031f, -0.013f, -1f), 0.0052f, 0.0052f, Vector3.forward, lip, 0.35f, Pattern.Plain, 6, 8);
            Mouth(happy, m, 0.043f, 0.03f, mouth, white, true); Mouth(shock, m - Vector3.up * 0.004f, 0.021f, 0.03f, mouth, white, false); Mouth(dizzy, m, 0.027f, 0.019f, mouth, white, false);
            dizzy.Ball(m + new Vector3(0.006f, -0.014f, 0.006f), new Vector3(0.026f, 0.03f, 0.014f), Palette.Coral, 0.5f, Pattern.Plain, null, 10);
            _faces[0] = Mesh(head, normal, "Face"); _faces[1] = Mesh(head, dizzy, "Dizzy face"); _faces[2] = Mesh(head, shock, "Shocked face"); _faces[3] = Mesh(head, happy, "Happy face");
        }

        static Vector3[] Arc(Vector3 at, Quaternion q, float half, float high, float _)
        {
            var p = new Vector3[5]; for (int i = 0; i < 5; i++) { float t = i / 2f - 1f; p[i] = at + q * new Vector3(t * half, high * (1f - t * t) - high * 0.5f, -Mathf.Abs(t) * half * 0.28f); } return p;
        }

        static void Eye(MeshKit k, Vector3 e, Quaternion turn, float open, float pupil, Color iris, Color skin, float look)
        {
            Vector3 f = turn * Vector3.forward, r = turn * Vector3.right;
            k.Ball(e, new Vector3(0.056f, 0.056f * open, 0.027f), Palette.White, 0.75f, Pattern.Plain, turn, 16)
                .Ball(e + f * 0.0095f + r * look, new Vector3(0.036f, 0.038f, 0.0115f), iris, 0.8f, Pattern.Plain, turn, 14)
                .Ball(e + f * 0.0118f + r * look, new Vector3(0.018f, 0.02f, 0.0095f) * pupil, Palette.Ink, 0.9f, Pattern.Plain, turn, 10)
                .Ball(e + f * 0.0155f + r * (look + 0.006f) + Vector3.up * 0.0075f, new Vector3(0.0085f, 0.009f, 0.004f), Color.white, 0.9f, Pattern.Plain, null, 8);
            // Upper lid with lashes.
            k.Sweep(Arc(e + f * 0.0075f + Vector3.up * 0.0235f * open, turn, 0.029f, 0.013f, 1f), 0.0048f, 0.0042f, Vector3.forward, Palette.Ink, 0.3f, Pattern.Plain, 6, 8);
        }

        static void Brow(MeshKit k, Vector3 o, float x, float y, float tilt, Color c)
        {
            k.Sweep(new[] { o + new Vector3(0.026f * x, y - tilt, 0.1415f - y * 0.1f), o + new Vector3(0.056f * x, y + 0.006f, 0.134f - y * 0.1f), o + new Vector3(0.086f * x, y - 0.004f + tilt * 0.3f, 0.112f - y * 0.1f) }, t => new Vector2(0.0078f * (1f - 0.55f * t), 0.006f), Vector3.forward, c, 0.15f, Pattern.Hair, 6, 7);
        }

        static void Mouth(MeshKit k, Vector3 m, float w, float h, Color inside, Color teeth, bool grin)
        {
            k.Blob(m, d => new Vector3(d.x * w, grin ? (d.y > 0f ? d.y * h * 0.25f : d.y * h) - d.x * d.x * -0.006f : d.y * h, d.z * 0.009f - d.x * d.x * w * 0.3f), inside, 0.3f, Pattern.Plain, Quaternion.Euler(10f, 0f, 0f), 14);
            if (grin) k.Box(m + new Vector3(0f, -0.002f, 0.007f), new Vector3(w * 1.25f, 0.009f, 0.006f), teeth, 0.003f, 0.6f, Pattern.Plain, Quaternion.Euler(10f, 0f, 0f)).Ball(m + new Vector3(0f, -0.019f, 0.004f), new Vector3(w * 0.9f, 0.014f, 0.01f), Palette.Coral, 0.5f, Pattern.Plain, null, 10);
        }

        // ------------------------------------------------------------------ class equipment

        static void Symbol(MeshKit k, Vector3 at, int team, Color col, float r, Quaternion q)
        {
            var saved = k.Root; k.Root = saved * Matrix4x4.Rotate(q); Symbol(k, Quaternion.Inverse(q) * at, team, col, r); k.Root = saved;
        }

        void BuildWeapon(Transform chest, ClassId cls, int team)
        {
            Color c = Palette.Team[team], dark = Palette.TeamDark[team], light = Palette.TeamLight[team];
            AimPivot = new GameObject("Aim pivot").transform; AimPivot.SetParent(chest, false); AimPivot.localPosition = new Vector3(0f, 0.2f, 0f);
            Weapon = new GameObject("Weapon").transform; Weapon.SetParent(AimPivot, false);
            var k = new MeshKit(); Vector3 muzzle = Vector3.zero, right = Vector3.zero, left = Vector3.zero;
            if (cls == ClassId.Sprayer) { Weapon.localPosition = new Vector3(0.15f, -0.05f, 0.26f); GunVisuals.Hose(k, c, dark, light, out muzzle, out right, out left); _ownHose = Point("Hose", Weapon, new Vector3(0f, -0.07f, -0.2f)); }
            else if (cls == ClassId.Defender) { Weapon.localPosition = new Vector3(0.2f, -0.09f, 0.22f); GunVisuals.Cannon(k, c, dark, light, out muzzle, out right, out left); _ownHose = Point("Hose", Weapon, new Vector3(0f, -0.02f, -0.34f)); }
            // The Bomber's hands are placed by the animator around the held balloon.
            else Weapon.localPosition = new Vector3(0.3f, 0.25f, 0.05f);
            Muzzle = Point("Muzzle", Weapon, muzzle); GripR = Point("Grip R", Weapon, right); GripL = Point("Grip L", Weapon, left);
            if (k.VertexCount > 0) Mesh(Weapon, k, "Weapon mesh", TankMat);
            var hose = new GameObject("Hose").AddComponent<HoseLine>(); hose.transform.SetParent(chest, false); hose.Init(this); _renderers.Add(hose.GetComponent<Renderer>());
        }
    }
}
