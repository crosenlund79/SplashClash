using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Builds a backyard water warrior: an eleven-bone rig with one collider, body and joint per bone. The bones are animated
    /// procedurally while the bodies are kinematic, and simulated while ragdolled.
    /// </summary>
    public sealed partial class CharacterRig : MonoBehaviour
    {
        public enum Bone { Pelvis, Chest, Head, UpperArmL, LowerArmL, UpperArmR, LowerArmR, UpperLegL, LowerLegL, UpperLegR, LowerLegR }
        public const int BoneCount = 11;
        public const float ArmUpper = 0.27f, ArmLower = 0.25f, LegUpper = 0.37f, LegLower = 0.37f, PelvisHeight = 0.84f;
        /// <summary>Middle of the chest above the feet; shots are traced from here.</summary>
        public const float ChestHeight = 1.18f;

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
        /// <summary>Clear plastic with a visible water level: backpack tank and the reservoir of the gun.</summary>
        public Material TankMat { get; private set; }
        public Material GunMat { get; private set; }
        /// <summary>Bandana tails and ponytails; the animator lets them trail behind.</summary>
        public Transform Tail { get; private set; }
        Transform _gunMuzzle, _gunR, _gunL, _gunHose, _ownWeapon, _ownMuzzle, _ownR, _ownL, _ownHose, _outlet;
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
            TankMat = MaterialLibrary.NewToy(); GunMat = MaterialLibrary.NewToy();
            _bulk = cls == ClassId.Defender ? 1.16f : cls == ClassId.Sprayer ? 0.96f : 1f;
            Transform pelvis = MakeBone(Bone.Pelvis, transform, new Vector3(0f, PelvisHeight, 0f));
            Transform chest = MakeBone(Bone.Chest, pelvis, new Vector3(0f, 0.14f, 0f));
            MakeBone(Bone.Head, chest, new Vector3(0f, 0.345f, 0f));
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -1f : 1f;
                Transform ua = MakeBone(s == 0 ? Bone.UpperArmL : Bone.UpperArmR, chest, new Vector3(0.195f * _bulk * x, 0.27f, 0f));
                MakeBone(s == 0 ? Bone.LowerArmL : Bone.LowerArmR, ua, new Vector3(0f, -ArmUpper, 0f));
                Transform ul = MakeBone(s == 0 ? Bone.UpperLegL : Bone.UpperLegR, pelvis, new Vector3(0.088f * _bulk * x, -0.05f, 0f));
                MakeBone(s == 0 ? Bone.LowerLegL : Bone.LowerLegR, ul, new Vector3(0f, -LegUpper, 0f));
            }
            Dress(cls, team, look);
            BuildWeapon(chest, cls, team);
            BuildPhysics(owner);
            SetFace(Face.Normal);
        }

        /// <summary>Builds the carried water gun and leaves it hidden until it is drawn.</summary>
        public void SetGun(GunId id, int team)
        {
            Gun = new GameObject("Water gun").transform; Gun.SetParent(AimPivot, false);
            var k = new MeshKit();
            var p = GunVisuals.Build(k, id, team);
            GunPoints = p; Gun.localPosition = p.rest;
            Mesh(Gun, k, "Gun mesh", GunMat);
            _gunMuzzle = Point("Gun muzzle", Gun, p.muzzle); _gunR = Point("Gun grip R", Gun, p.right); _gunL = Point("Gun grip L", Gun, p.left); _gunHose = Point("Gun hose", Gun, p.hose);
            _ownWeapon = Weapon; _ownMuzzle = Muzzle; _ownR = GripR; _ownL = GripL;
            Gun.gameObject.SetActive(false);
        }

        static Transform Point(string name, Transform on, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(on, false); t.localPosition = at; return t; }

        /// <summary>Swaps what the hands hold; muzzle and grips follow.</summary>
        public void ShowGun(bool on)
        {
            if (Gun == null || on == GunShown) return;
            GunShown = on;
            Gun.gameObject.SetActive(on); _ownWeapon.gameObject.SetActive(!on);
            Weapon = on ? Gun : _ownWeapon; Muzzle = on ? _gunMuzzle : _ownMuzzle; GripR = on ? _gunR : _ownR; GripL = on ? _gunL : _ownL;
        }

        /// <summary>Water level in the gun's reservoir, and how far the pump hand has pulled back.</summary>
        public void GunState(float fill, float pump)
        {
            if (Gun == null) return;
            GunMat.SetFloat(IdLevel, fill);
            _gunL.localPosition = GunPoints.left - new Vector3(0f, 0f, GunPoints.pump * pump);
        }

        /// <summary>Water level in the tank on the back.</summary>
        public void TankState(float fill) { TankMat.SetFloat(IdLevel, fill); }
        static readonly int IdLevel = Shader.PropertyToID("_Level");

        /// <summary>Where the supply hose starts and ends right now; false while the hands hold something without one.</summary>
        public bool HoseEnds(out Transform from, out Transform to) { from = _outlet; to = GunShown ? _gunHose : _ownHose; return from && to; }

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

        Transform MakeBone(Bone b, Transform parent, Vector3 local)
        {
            var t = new GameObject(b.ToString()).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            Bones[(int)b] = t; _offsets[(int)b] = local;
            return t;
        }

        GameObject Mesh(Transform bone, MeshKit k, string name = "Mesh", Material mat = null)
        {
            var go = k.Spawn(name, bone, mat ? mat : SkinFor(bone));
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
            Body(owner, Bone.Pelvis, HitRegion.Torso, 3f, new Vector3(0f, 0f, 0f), 0.16f * _bulk, 0f);
            Body(owner, Bone.Chest, HitRegion.Torso, 4f, new Vector3(0f, 0.14f, 0f), 0.18f * _bulk, 0.44f);
            Body(owner, Bone.Head, HitRegion.Head, 2.2f, new Vector3(0f, 0.2f, 0f), 0.215f, 0f);
            for (int s = 0; s < 2; s++)
            {
                Body(owner, s == 0 ? Bone.UpperArmL : Bone.UpperArmR, HitRegion.Arms, 0.8f, new Vector3(0f, -ArmUpper * 0.5f, 0f), 0.065f, ArmUpper + 0.1f);
                Body(owner, s == 0 ? Bone.LowerArmL : Bone.LowerArmR, HitRegion.Arms, 0.6f, new Vector3(0f, -ArmLower * 0.55f, 0f), 0.06f, ArmLower + 0.12f);
                Body(owner, s == 0 ? Bone.UpperLegL : Bone.UpperLegR, HitRegion.Legs, 1.4f, new Vector3(0f, -LegUpper * 0.5f, 0f), 0.09f, LegUpper + 0.13f);
                Body(owner, s == 0 ? Bone.LowerLegL : Bone.LowerLegR, HitRegion.Legs, 1f, new Vector3(0f, -LegLower * 0.5f, 0.01f), 0.075f, LegLower + 0.13f);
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
            foreach (var s in Skins) if (s) Destroy(s); if (TankMat) Destroy(TankMat); if (GunMat) Destroy(GunMat);
            foreach (var r in _renderers) if (r) Destroy(r.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
