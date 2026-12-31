using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Builds a vinyl-toy character: an eleven-bone rig with one collider, body and joint per bone. The bones are animated
    /// procedurally while the bodies are kinematic, and simulated while ragdolled.
    /// </summary>
    public sealed class CharacterRig : MonoBehaviour
    {
        public enum Bone { Pelvis, Chest, Head, UpperArmL, LowerArmL, UpperArmR, LowerArmR, UpperLegL, LowerLegL, UpperLegR, LowerLegR }
        public const int BoneCount = 11;
        public const float ArmUpper = 0.25f, ArmLower = 0.25f, LegUpper = 0.27f, LegLower = 0.27f, PelvisHeight = 0.62f;

        public readonly Transform[] Bones = new Transform[BoneCount];
        public readonly Rigidbody[] Bodies = new Rigidbody[BoneCount];
        public readonly HitRegionTag[] Tags = new HitRegionTag[BoneCount];
        /// <summary>Aims with the look pitch; carries the weapon.</summary>
        public Transform AimPivot, Muzzle, Weapon;
        public Transform GripR, GripL;
        /// <summary>Torso material. Head, arms and legs have their own so a hit darkens the part it struck.</summary>
        public Material Skin { get { return Skins[(int)HitRegion.Torso]; } }
        public readonly Material[] Skins = new Material[4];
        public enum Face { Normal, Dizzy, Shock, Happy }
        readonly GameObject[] _faces = new GameObject[4];
        /// <summary>Water gun carried next to the class equipment.</summary>
        public Transform Gun { get; private set; }
        public GunVisuals.Points GunPoints { get; private set; }
        public bool GunShown { get; private set; }
        Transform _gunMuzzle, _gunR, _gunL, _gauge, _ownWeapon, _ownMuzzle, _ownR, _ownL;
        readonly List<Renderer> _renderers = new List<Renderer>();
        float _bulk;
        readonly Vector3[] _offsets = new Vector3[BoneCount];

        public Transform this[Bone b] { get { return Bones[(int)b]; } }

        public static CharacterRig Create(Transform parent, Participant owner, ClassId cls, int team, int look)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CharacterRig>();
            rig.Build(owner, cls, team, look);
            return rig;
        }

        void Build(Participant owner, ClassId cls, int team, int look)
        {
            for (int i = 0; i < Skins.Length; i++) Skins[i] = MaterialLibrary.NewToy();
            Color c = Palette.Team[team], dark = Palette.TeamDark[team], light = Palette.TeamLight[team], skin = Palette.Skin(look);
            _bulk = cls == ClassId.Defender ? 1.22f : cls == ClassId.Sprayer ? 0.94f : 1f;
            float sh = 0.235f * _bulk;

            Transform pelvis = MakeBone(Bone.Pelvis, transform, new Vector3(0f, PelvisHeight, 0f));
            Transform chest = MakeBone(Bone.Chest, pelvis, new Vector3(0f, 0.16f, 0f));
            Transform head = MakeBone(Bone.Head, chest, new Vector3(0f, 0.38f, 0f));
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -1f : 1f;
                Transform ua = MakeBone(s == 0 ? Bone.UpperArmL : Bone.UpperArmR, chest, new Vector3(sh * x, 0.27f, 0f));
                Transform la = MakeBone(s == 0 ? Bone.LowerArmL : Bone.LowerArmR, ua, new Vector3(0f, -ArmUpper, 0f));
                Transform ul = MakeBone(s == 0 ? Bone.UpperLegL : Bone.UpperLegR, pelvis, new Vector3(0.115f * _bulk * x, -0.05f, 0f));
                Transform ll = MakeBone(s == 0 ? Bone.LowerLegL : Bone.LowerLegR, ul, new Vector3(0f, -LegUpper, 0f));
                float arm = 0.062f * Mathf.Lerp(1f, _bulk, 0.8f), leg = 0.082f * Mathf.Lerp(1f, _bulk, 0.7f);
                Mesh(ua, new MeshKit().Capsule(new Vector3(0f, 0.02f, 0f), new Vector3(0f, -ArmUpper * 0.62f, 0f), arm * 1.45f, arm * 1.25f, c, 0.35f)
                    .Capsule(new Vector3(0f, -ArmUpper * 0.5f, 0f), new Vector3(0f, -ArmUpper, 0f), arm, arm * 0.95f, skin, 0.25f));
                Mesh(la, new MeshKit().Capsule(Vector3.zero, new Vector3(0f, -ArmLower * 0.8f, 0f), arm * 0.95f, arm * 0.85f, skin, 0.25f)
                    .Ball(new Vector3(0f, -ArmLower, 0f), new Vector3(0.15f, 0.15f, 0.15f), cls == ClassId.Defender ? dark : skin, 0.3f, Pattern.Plain, null, 12));
                Mesh(ul, new MeshKit().Capsule(new Vector3(0f, 0f, 0f), new Vector3(0f, -LegUpper * 0.72f, 0f), leg * 1.35f, leg * 1.3f, dark, 0.3f)
                    .Capsule(new Vector3(0f, -LegUpper * 0.6f, 0f), new Vector3(0f, -LegUpper, 0f), leg, leg * 0.9f, skin, 0.25f));
                Mesh(ll, new MeshKit().Capsule(Vector3.zero, new Vector3(0f, -LegLower * 0.75f, 0f), leg * 0.9f, leg * 0.75f, skin, 0.25f)
                    .Ball(new Vector3(0f, -LegLower + 0.02f, 0.05f), new Vector3(0.17f, 0.13f, 0.29f), Palette.White, 0.55f, Pattern.Plain, null, 14)
                    .Ball(new Vector3(0f, -LegLower - 0.02f, 0.05f), new Vector3(0.18f, 0.07f, 0.3f), c, 0.5f, Pattern.Plain, null, 14));
            }

            Mesh(pelvis, new MeshKit().Ball(new Vector3(0f, 0.01f, 0f), new Vector3(0.38f * _bulk, 0.27f, 0.31f * _bulk), dark, 0.3f));
            var body = new MeshKit()
                .Capsule(new Vector3(0f, 0.06f, 0f), new Vector3(0f, 0.24f, 0f), 0.185f * _bulk, 0.165f * _bulk, c, 0.4f, Pattern.Plain, 18)
                .Ball(new Vector3(0f, 0.17f, 0.115f * _bulk), new Vector3(0.21f, 0.21f, 0.14f), light, 0.45f);
            Symbol(body, new Vector3(0f, 0.17f, 0.182f * _bulk + 0.004f), team, Palette.White, 0.075f);
            if (cls == ClassId.Sprayer)
            {
                // Big twin water tanks: the Sprayer's silhouette from behind.
                foreach (float x in new[] { -0.115f, 0.115f })
                {
                    body.Capsule(new Vector3(x, 0.02f, -0.25f), new Vector3(x, 0.36f, -0.25f), 0.105f, 0.105f, light, 0.95f);
                    body.Cylinder(new Vector3(x, 0.5f, -0.25f), 0.035f, 0.08f, Palette.Rubber);
                    body.Torus(new Vector3(x, 0.19f, -0.25f), 0.106f, 0.016f, dark, 0.5f, Pattern.Plain, null, 0, 360, 18);
                }
                body.Box(new Vector3(0f, 0.2f, -0.17f), new Vector3(0.3f, 0.26f, 0.05f), Palette.Rubber);
            }
            else if (cls == ClassId.Bomber)
            {
                // Bandolier and a sling bag full of spare balloons.
                for (int i = 0; i < 6; i++)
                {
                    float t = i / 5f;
                    body.Ball(new Vector3(Mathf.Lerp(-0.15f, 0.15f, t), Mathf.Lerp(0.31f, 0.05f, t), 0.135f + 0.05f * Mathf.Sin(t * Mathf.PI)), Vector3.one * 0.075f, i % 2 == 0 ? Palette.Sunny : light, 0.8f, Pattern.Plain, null, 10);
                }
                body.Box(new Vector3(-0.24f, 0.0f, -0.08f), new Vector3(0.16f, 0.24f, 0.3f), Palette.WoodPale, 0.06f, 0.15f);
                body.Ball(new Vector3(-0.24f, 0.15f, -0.13f), Vector3.one * 0.15f, c, 0.85f, Pattern.Plain, null, 12);
                body.Ball(new Vector3(-0.25f, 0.15f, -0.01f), Vector3.one * 0.13f, Palette.Sunny, 0.85f, Pattern.Plain, null, 12);
            }
            else
            {
                body.Box(new Vector3(0f, 0.32f, 0f), new Vector3(0.5f, 0.1f, 0.3f), dark, 0.05f, 0.4f);
                body.Capsule(new Vector3(0f, 0.05f, -0.24f), new Vector3(0f, 0.3f, -0.24f), 0.13f, 0.13f, light, 0.9f);
            }
            Mesh(chest, body);
            if (cls == ClassId.Defender)
                Mesh(pelvis, new MeshKit().Torus(new Vector3(0f, 0.1f, 0f), 0.3f, 0.115f, c, 0.85f, Pattern.Stripes, Quaternion.Euler(4f, 0f, 0f), 0, 360, 28, 8f), "Swim ring");

            BuildHead(head, cls, team, look, skin, c, dark, light);
            BuildWeapon(chest, cls, c, dark, light);
            BuildPhysics(owner);
            SetFace(Face.Normal);
        }

        void BuildHead(Transform head, ClassId cls, int team, int look, Color skin, Color c, Color dark, Color light)
        {
            Color hair = new[] { Palette.WoodDark, Palette.Ink, Palette.Terracotta, Palette.WoodPale }[(look * 7 + 1) & 3];
            var k = new MeshKit()
                .Ball(new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.48f, 0.47f), skin, 0.3f, Pattern.Plain, null, 22)
                .Ball(new Vector3(0f, 0.155f, 0.235f), new Vector3(0.075f, 0.065f, 0.07f), Color.Lerp(skin, Palette.Coral, 0.35f), 0.4f, Pattern.Plain, null, 10)
                .Ball(new Vector3(-0.24f, 0.18f, 0f), new Vector3(0.07f, 0.12f, 0.1f), skin, 0.3f, Pattern.Plain, null, 10)
                .Ball(new Vector3(0.24f, 0.18f, 0f), new Vector3(0.07f, 0.12f, 0.1f), skin, 0.3f, Pattern.Plain, null, 10)
                .Torus(new Vector3(0f, 0.115f, 0.222f), 0.07f, 0.013f, Palette.Ink, 0.3f, Pattern.Plain, Quaternion.Euler(78f, 0f, 0f), 25f, 155f, 10);
            if (cls == ClassId.Sprayer)
            {
                // Baseball cap and pushed-up goggles.
                k.Lathe(new Vector3(0f, 0.25f, -0.01f), Dome(0.262f, 0.225f), c, 0.4f, Pattern.Plain, Quaternion.Euler(-8f, 0f, 0f), 22, true);
                k.Ball(new Vector3(0f, 0.285f, 0.25f), new Vector3(0.38f, 0.045f, 0.32f), dark, 0.4f, Pattern.Plain, Quaternion.Euler(8f, 0f, 0f));
                foreach (float x in new[] { -0.095f, 0.095f }) k.Cylinder(new Vector3(x, 0.375f, 0.205f), 0.075f, 0.05f, light, 0.95f, Pattern.Plain, Quaternion.Euler(62f, 0f, 0f));
                k.Torus(new Vector3(0f, 0.35f, 0f), 0.245f, 0.018f, Palette.Rubber, 0.3f, Pattern.Plain, Quaternion.Euler(-10f, 0f, 0f), 0, 360, 24);
            }
            else if (cls == ClassId.Bomber)
            {
                // Spiky hair with a knotted headband whose tails stick out.
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * 360f;
                    Vector3 d = Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 1f);
                    Vector3 b = new Vector3(0f, 0.34f, -0.03f) + d * 0.12f;
                    k.Capsule(b, b + (d * 0.55f + Vector3.up).normalized * 0.17f, 0.085f, 0.012f, hair, 0.25f, Pattern.Plain, 8);
                }
                k.Capsule(new Vector3(0f, 0.36f, 0f), new Vector3(0f, 0.56f, -0.03f), 0.13f, 0.015f, hair, 0.25f, Pattern.Plain, 10);
                k.Lathe(new Vector3(0f, 0.27f, 0f), new[] { new Vector2(0.246f, -0.035f), new Vector2(0.262f, -0.02f), new Vector2(0.258f, 0.03f), new Vector2(0.232f, 0.045f) }, c, 0.35f, Pattern.Plain, null, 24, true);
                k.Capsule(new Vector3(0.02f, 0.27f, -0.24f), new Vector3(0.13f, 0.17f, -0.4f), 0.035f, 0.05f, c, 0.35f, Pattern.Plain, 8);
                k.Capsule(new Vector3(-0.02f, 0.27f, -0.24f), new Vector3(-0.08f, 0.11f, -0.38f), 0.035f, 0.05f, dark, 0.35f, Pattern.Plain, 8);
            }
            else
            {
                // A bucket worn as a helmet, handle under the chin.
                k.Lathe(new Vector3(0f, 0.245f, -0.01f), new[] { new Vector2(0.305f, 0f), new Vector2(0.32f, 0.02f), new Vector2(0.305f, 0.045f), new Vector2(0.235f, 0.3f), new Vector2(0.22f, 0.315f), new Vector2(0f, 0.315f) }, c, 0.65f, Pattern.Plain, Quaternion.Euler(-7f, 0f, 0f), 24);
                k.Lathe(new Vector3(0f, 0.245f, -0.01f), new[] { new Vector2(0.286f, 0.12f), new Vector2(0.294f, 0.125f), new Vector2(0.276f, 0.185f), new Vector2(0.264f, 0.19f) }, light, 0.6f, Pattern.Plain, Quaternion.Euler(-7f, 0f, 0f), 24);
                k.Torus(new Vector3(0f, 0.26f, 0f), 0.29f, 0.014f, Palette.White, 0.6f, Pattern.Plain, Quaternion.Euler(90f, 0f, 0f), 180f, 360f, 20);
            }
            Mesh(head, k);

            var eyes = new MeshKit();
            var dizzy = new MeshKit();
            foreach (float x in new[] { -0.09f, 0.09f })
            {
                eyes.Ball(new Vector3(x, 0.215f, 0.2f), new Vector3(0.105f, 0.13f, 0.07f), Palette.White, 0.8f, Pattern.Plain, null, 14);
                eyes.Ball(new Vector3(x * 0.93f, 0.21f, 0.228f), new Vector3(0.055f, 0.075f, 0.03f), Palette.Ink, 0.9f, Pattern.Plain, null, 12);
                eyes.Ball(new Vector3(x * 0.93f + 0.012f, 0.23f, 0.243f), new Vector3(0.02f, 0.024f, 0.012f), Palette.White, 0.9f, Pattern.Plain, null, 8);
                dizzy.Ball(new Vector3(x, 0.215f, 0.2f), new Vector3(0.12f, 0.14f, 0.07f), Palette.White, 0.8f, Pattern.Plain, null, 14);
                foreach (float r in new[] { -45f, 45f }) dizzy.Box(new Vector3(x, 0.215f, 0.238f), new Vector3(0.024f, 0.1f, 0.015f), Palette.Ink, 0.006f, 0.5f, Pattern.Plain, Quaternion.Euler(0f, 0f, r));
            }
            dizzy.Ball(new Vector3(0f, 0.07f, 0.21f), new Vector3(0.1f, 0.09f, 0.05f), Palette.Ink, 0.2f, Pattern.Plain, null, 10);
            var shock = new MeshKit();
            var happy = new MeshKit();
            foreach (float x in new[] { -0.095f, 0.095f })
            {
                shock.Ball(new Vector3(x, 0.225f, 0.195f), new Vector3(0.14f, 0.175f, 0.08f), Palette.White, 0.85f, Pattern.Plain, null, 14);
                shock.Ball(new Vector3(x * 0.95f, 0.225f, 0.232f), new Vector3(0.038f, 0.05f, 0.02f), Palette.Ink, 0.9f, Pattern.Plain, null, 10);
                shock.Box(new Vector3(x, 0.335f, 0.205f), new Vector3(0.09f, 0.022f, 0.02f), Palette.Ink, 0.008f, 0.3f, Pattern.Plain, Quaternion.Euler(0f, 0f, x > 0f ? -14f : 14f));
                happy.Torus(new Vector3(x, 0.2f, 0.232f), 0.045f, 0.014f, Palette.Ink, 0.5f, Pattern.Plain, Quaternion.Euler(-82f, 0f, 0f), 15f, 165f, 10);
            }
            shock.Ball(new Vector3(0f, 0.07f, 0.212f), new Vector3(0.1f, 0.12f, 0.05f), Palette.Ink, 0.2f, Pattern.Plain, null, 12);
            happy.Ball(new Vector3(0f, 0.085f, 0.212f), new Vector3(0.17f, 0.095f, 0.05f), Palette.Ink, 0.2f, Pattern.Plain, null, 12).Ball(new Vector3(0f, 0.062f, 0.226f), new Vector3(0.1f, 0.045f, 0.035f), Palette.Coral, 0.5f, Pattern.Plain, null, 10);
            _faces[0] = Mesh(head, eyes, "Eyes"); _faces[1] = Mesh(head, dizzy, "Dizzy eyes"); _faces[2] = Mesh(head, shock, "Shocked face"); _faces[3] = Mesh(head, happy, "Happy face");
        }

        public static Vector2[] Dome(float r, float h)
        {
            var p = new Vector2[8];
            p[0] = new Vector2(r, 0f);
            for (int i = 1; i < 8; i++) { float t = i / 7f * Mathf.PI * 0.5f; p[i] = new Vector2(Mathf.Cos(t) * r, Mathf.Sin(t) * h); }
            p[7].x = 0f;
            return p;
        }

        /// <summary>Builds the carried water gun and leaves it hidden until it is drawn.</summary>
        public void SetGun(GunId id, int team)
        {
            Gun = new GameObject("Water gun").transform; Gun.SetParent(AimPivot, false);
            var k = new MeshKit();
            var p = GunVisuals.Build(k, id, Palette.Team[team], Palette.TeamDark[team], Palette.TeamLight[team]);
            GunPoints = p; Gun.localPosition = p.rest;
            Mesh(Gun, k, "Gun mesh");
            Mesh(Gun, new MeshKit().Capsule(p.gaugeFrom, p.gaugeTo, 0.017f, 0.017f, Palette.Ink, 0.4f, Pattern.Plain, 8), "Gauge slot");
            _gauge = new GameObject("Gauge").transform; _gauge.SetParent(Gun, false); _gauge.localPosition = p.gaugeFrom;
            Mesh(_gauge, new MeshKit().Capsule(new Vector3(0.007f, 0f, 0f), new Vector3(0.007f, 0f, (p.gaugeTo - p.gaugeFrom).z), 0.015f, 0.015f, Palette.Water, 1f, Pattern.Plain, 8), "Gauge water");
            _gunMuzzle = Point("Gun muzzle", p.muzzle); _gunR = Point("Gun grip R", p.right); _gunL = Point("Gun grip L", p.left);
            _ownWeapon = Weapon; _ownMuzzle = Muzzle; _ownR = GripR; _ownL = GripL;
            Gun.gameObject.SetActive(false);
        }

        Transform Point(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(Gun, false); t.localPosition = at; return t; }

        /// <summary>Swaps what the hands hold; muzzle and grips follow.</summary>
        public void ShowGun(bool on)
        {
            if (Gun == null || on == GunShown) return;
            GunShown = on;
            Gun.gameObject.SetActive(on); _ownWeapon.gameObject.SetActive(!on);
            Weapon = on ? Gun : _ownWeapon; Muzzle = on ? _gunMuzzle : _ownMuzzle; GripR = on ? _gunR : _ownR; GripL = on ? _gunL : _ownL;
        }

        /// <summary>Water level in the sight glass, and how far the pump hand has pulled back.</summary>
        public void GunState(float fill, float pump)
        {
            if (Gun == null) return;
            _gauge.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, fill));
            _gunL.localPosition = GunPoints.left - new Vector3(0f, 0f, GunPoints.pump * pump);
        }

        /// <summary>Raised side symbol: drop, sun, star, diamond, triangle or clover.</summary>
        public static void Symbol(MeshKit k, Vector3 at, int team, Color col, float r)
        {
            if (team == 0)
            {
                k.Ball(at + Vector3.down * r * 0.25f, new Vector3(r * 1.3f, r * 1.3f, 0.02f), col, 0.3f, Pattern.Plain, null, 14);
                k.Prism(at + Vector3.down * r * 0.25f, new[] { new Vector2(-r * 0.58f, r * 0.28f), new Vector2(r * 0.58f, r * 0.28f), new Vector2(0f, r * 1.35f) }, 0.016f, col);
            }
            else if (team == 1)
            {
                k.Ball(at, new Vector3(r * 1.1f, r * 1.1f, 0.02f), col, 0.3f, Pattern.Plain, null, 14);
                for (int i = 0; i < 8; i++) { var q = Quaternion.Euler(0f, 0f, i * 45f); k.Box(at + q * new Vector3(0f, r * 0.92f, 0f), new Vector3(r * 0.22f, r * 0.4f, 0.016f), col, 0.004f, 0.3f, Pattern.Plain, q); }
            }
            else if (team == 3) k.Prism(at, new[] { new Vector2(0f, -r * 1.15f), new Vector2(r * 0.8f, 0f), new Vector2(0f, r * 1.15f), new Vector2(-r * 0.8f, 0f) }, 0.018f, col);
            else if (team == 4) k.Prism(at, new[] { new Vector2(-r * 0.95f, -r * 0.7f), new Vector2(r * 0.95f, -r * 0.7f), new Vector2(0f, r * 1.05f) }, 0.018f, col);
            else if (team == 5)
            {
                for (int i = 0; i < 3; i++) k.Ball(at + Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, r * 0.52f, 0f), new Vector3(r * 0.95f, r * 0.95f, 0.02f), col, 0.3f, Pattern.Plain, null, 12);
                k.Box(at + new Vector3(0f, -r * 0.75f, 0f), new Vector3(r * 0.2f, r * 0.8f, 0.016f), col, 0.004f);
            }
            else
                for (int i = 0; i < 5; i++)
                {
                    var q = Quaternion.Euler(0f, 0f, i * 72f);
                    k.Prism(at, new[] { (Vector2)(q * new Vector3(-r * 0.45f, 0f)), (Vector2)(q * new Vector3(r * 0.45f, 0f)), (Vector2)(q * new Vector3(0f, r * 1.15f)) }, 0.016f + i * 0.0006f, col);
                }
        }

        void BuildWeapon(Transform chest, ClassId cls, Color c, Color dark, Color light)
        {
            AimPivot = new GameObject("Aim pivot").transform;
            AimPivot.SetParent(chest, false);
            AimPivot.localPosition = new Vector3(0f, 0.2f, 0f);
            Weapon = new GameObject("Weapon").transform;
            Weapon.SetParent(AimPivot, false);
            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(Weapon, false);
            GripR = new GameObject("Grip R").transform; GripR.SetParent(Weapon, false);
            GripL = new GameObject("Grip L").transform; GripL.SetParent(Weapon, false);
            var k = new MeshKit();
            var fwd = Quaternion.Euler(90f, 0f, 0f);
            if (cls == ClassId.Sprayer)
            {
                Weapon.localPosition = new Vector3(0.16f, -0.02f, 0.26f);
                k.Box(new Vector3(0f, 0f, 0.02f), new Vector3(0.1f, 0.12f, 0.36f), Palette.Sunny, 0.04f, 0.6f)
                    .Cylinder(new Vector3(0f, 0.02f, 0.33f), 0.04f, 0.34f, c, 0.6f, Pattern.Plain, fwd)
                    .Lathe(new Vector3(0f, 0.02f, 0.48f), new[] { new Vector2(0.035f, 0f), new Vector2(0.075f, 0.1f), new Vector2(0.06f, 0.105f), new Vector2(0f, 0.06f) }, dark, 0.5f, Pattern.Plain, fwd)
                    .Ball(new Vector3(0f, 0.11f, 0f), new Vector3(0.12f, 0.12f, 0.24f), light, 0.95f)
                    .Box(new Vector3(0f, -0.09f, -0.08f), new Vector3(0.05f, 0.14f, 0.07f), dark, 0.02f)
                    .Box(new Vector3(0f, -0.07f, 0.2f), new Vector3(0.06f, 0.06f, 0.14f), dark, 0.02f);
                GripR.localPosition = new Vector3(0f, -0.1f, -0.08f); GripL.localPosition = new Vector3(0f, -0.08f, 0.2f);
                Muzzle.localPosition = new Vector3(0f, 0.02f, 0.62f);
            }
            else if (cls == ClassId.Defender)
            {
                Weapon.localPosition = new Vector3(0.2f, -0.06f, 0.24f);
                k.Cylinder(new Vector3(0f, 0f, 0.08f), 0.115f, 0.56f, c, 0.6f, Pattern.Plain, fwd)
                    .Lathe(new Vector3(0f, 0f, 0.34f), new[] { new Vector2(0.11f, 0f), new Vector2(0.17f, 0.16f), new Vector2(0.175f, 0.2f), new Vector2(0.14f, 0.2f), new Vector2(0.09f, 0.06f), new Vector2(0f, 0.05f) }, Palette.Sunny, 0.6f, Pattern.Plain, fwd)
                    .Torus(new Vector3(0f, 0f, 0.1f), 0.12f, 0.022f, light, 0.6f, Pattern.Plain, fwd, 0, 360, 20)
                    .Torus(new Vector3(0f, 0f, -0.08f), 0.12f, 0.022f, light, 0.6f, Pattern.Plain, fwd, 0, 360, 20)
                    .Ball(new Vector3(0f, 0.02f, -0.24f), Vector3.one * 0.24f, dark, 0.6f)
                    .Box(new Vector3(0f, -0.15f, -0.08f), new Vector3(0.06f, 0.14f, 0.07f), dark, 0.02f)
                    .Box(new Vector3(-0.02f, 0.15f, 0.16f), new Vector3(0.05f, 0.08f, 0.16f), dark, 0.02f);
                GripR.localPosition = new Vector3(0f, -0.16f, -0.08f); GripL.localPosition = new Vector3(-0.1f, 0.1f, 0.16f);
                Muzzle.localPosition = new Vector3(0f, 0f, 0.56f);
            }
            else
            {
                // The Bomber's hands are placed by the animator around the held balloon.
                Weapon.localPosition = new Vector3(0.3f, 0.25f, 0.05f);
                Muzzle.localPosition = Vector3.zero;
            }
            if (k.VertexCount > 0) Mesh(Weapon, k, "Weapon mesh");
        }

        Transform MakeBone(Bone b, Transform parent, Vector3 local)
        {
            var t = new GameObject(b.ToString()).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            Bones[(int)b] = t; _offsets[(int)b] = local;
            return t;
        }

        GameObject Mesh(Transform bone, MeshKit k, string name = "Mesh")
        {
            var go = k.Spawn(name, bone, SkinFor(bone));
            _renderers.Add(go.GetComponent<Renderer>());
            return go;
        }

        Material SkinFor(Transform bone)
        {
            HitRegion r = HitRegion.Torso;
            for (int i = 0; i < BoneCount; i++) if (Bones[i] == bone) r = i == (int)Bone.Head ? HitRegion.Head : i >= (int)Bone.UpperLegL ? HitRegion.Legs : i >= (int)Bone.UpperArmL ? HitRegion.Arms : HitRegion.Torso;
            return Skins[(int)r];
        }

        void BuildPhysics(Participant owner)
        {
            Body(owner, Bone.Pelvis, HitRegion.Torso, 3f, new Vector3(0f, 0.02f, 0f), 0.17f * _bulk, 0f);
            Body(owner, Bone.Chest, HitRegion.Torso, 4f, new Vector3(0f, 0.16f, 0f), 0.2f * _bulk, 0.46f);
            Body(owner, Bone.Head, HitRegion.Head, 2.2f, new Vector3(0f, 0.2f, 0f), 0.255f, 0f);
            for (int s = 0; s < 2; s++)
            {
                Body(owner, s == 0 ? Bone.UpperArmL : Bone.UpperArmR, HitRegion.Arms, 0.8f, new Vector3(0f, -ArmUpper * 0.5f, 0f), 0.075f, ArmUpper + 0.1f);
                Body(owner, s == 0 ? Bone.LowerArmL : Bone.LowerArmR, HitRegion.Arms, 0.6f, new Vector3(0f, -ArmLower * 0.55f, 0f), 0.07f, ArmLower + 0.12f);
                Body(owner, s == 0 ? Bone.UpperLegL : Bone.UpperLegR, HitRegion.Legs, 1.4f, new Vector3(0f, -LegUpper * 0.5f, 0f), 0.1f, LegUpper + 0.14f);
                Body(owner, s == 0 ? Bone.LowerLegL : Bone.LowerLegR, HitRegion.Legs, 1f, new Vector3(0f, -LegLower * 0.5f, 0.01f), 0.085f, LegLower + 0.14f);
            }
            Joint(Bone.Chest, Bone.Pelvis, -35f, 35f, 25f);
            Joint(Bone.Head, Bone.Chest, -40f, 40f, 35f);
            foreach (var b in new[] { Bone.UpperArmL, Bone.UpperArmR }) Joint(b, Bone.Chest, -100f, 100f, 70f);
            Joint(Bone.LowerArmL, Bone.UpperArmL, -5f, 120f, 8f); Joint(Bone.LowerArmR, Bone.UpperArmR, -5f, 120f, 8f);
            foreach (var b in new[] { Bone.UpperLegL, Bone.UpperLegR }) Joint(b, Bone.Pelvis, -45f, 85f, 30f);
            Joint(Bone.LowerLegL, Bone.UpperLegL, -115f, 5f, 6f); Joint(Bone.LowerLegR, Bone.UpperLegR, -115f, 5f, 6f);
        }

        static PhysicsMaterial s_body;

        void Body(Participant owner, Bone b, HitRegion region, float mass, Vector3 center, float radius, float height)
        {
            if (!s_body) s_body = new PhysicsMaterial("Rubber toy") { bounciness = 0.35f, dynamicFriction = 0.35f, staticFriction = 0.35f, bounceCombine = PhysicsMaterialCombine.Maximum };
            var go = this[b].gameObject;
            go.layer = Layers.Hitbox;
            Collider col;
            if (height <= 0f) { var s = go.AddComponent<SphereCollider>(); s.center = center; s.radius = radius; col = s; }
            else { var c = go.AddComponent<CapsuleCollider>(); c.center = center; c.radius = radius; c.height = height; col = c; }
            col.sharedMaterial = s_body;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass; rb.isKinematic = true; rb.angularDamping = 0.4f; rb.linearDamping = 0.05f; rb.maxAngularVelocity = 18f;
            Bodies[(int)b] = rb;
            var tag = go.AddComponent<HitRegionTag>();
            tag.owner = owner; tag.region = region; tag.body = rb;
            Tags[(int)b] = tag;
        }

        void Joint(Bone b, Bone to, float low, float high, float swing)
        {
            var j = this[b].gameObject.AddComponent<CharacterJoint>();
            j.connectedBody = Bodies[(int)to];
            j.anchor = Vector3.zero;
            j.axis = Vector3.right; j.swingAxis = Vector3.forward;
            j.lowTwistLimit = new SoftJointLimit { limit = low };
            j.highTwistLimit = new SoftJointLimit { limit = high };
            j.swing1Limit = j.swing2Limit = new SoftJointLimit { limit = swing };
            j.enableProjection = true; j.projectionDistance = 0.08f;
            j.enablePreprocessing = false;
        }

        /// <summary>Restores bone offsets after simulation let joints drift.</summary>
        public void ResetLimbOffsets() { for (int i = 1; i < BoneCount; i++) Bones[i].localPosition = _offsets[i]; }

        public Face CurrentFace { get; private set; }
        public void SetFace(Face f) { CurrentFace = f; for (int i = 0; i < 4; i++) if (_faces[i].activeSelf != (i == (int)f)) _faces[i].SetActive(i == (int)f); }

        public void SetVisible(bool on)
        {
            foreach (var r in _renderers) r.enabled = on;
            foreach (var b in Bodies) b.GetComponent<Collider>().enabled = on;
        }

        void OnDestroy()
        {
            foreach (var s in Skins) if (s) Destroy(s);
            foreach (var r in _renderers) if (r) Destroy(r.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
