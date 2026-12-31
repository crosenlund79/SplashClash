using System.Collections.Generic;
using FrogBox.PerfOverlay;
using SplashClash.Territory;
using UnityEngine;

namespace SplashClash
{
    /// <summary>F1 developer menu including the Impact Lab bench. IMGUI on purpose: no dependency on the shipped UI.</summary>
    public sealed class DevMenu : MonoBehaviour
    {
        public bool Open { get; private set; }
        GameApp _app; TerritoryDebugView _terr; int _tab; Vector2 _scroll; Rect _win = new Rect(16, 16, 470, 640);
        readonly string[] _tabs = { "Match", "AI", "Balloons", "Impact Lab", "Effects" };
        float _hint; Texture2D _dot; Mesh _sphere; Material[] _regionMat;
        // Impact bench
        int _size = 2, _region = 1, _editBalloon; float _speed = 20f, _angle, _offset, _slow = 1f; bool _airborne;
        ImpactResult _last; string _lastWho = "";

        public void Init(GameApp app)
        {
            _app = app; _terr = gameObject.AddComponent<TerritoryDebugView>(); _terr.map = World.Territory; _terr.teamColors = Palette.Team;
            _dot = Texture2D.whiteTexture;
            GameEvents.Impact += (by, victim, r, direct) => { if (r.level > ReactionLevel.None) { _last = r; _lastWho = victim.DisplayName; } };
        }

        public void Toggle() { Open = !Open; GameApp.Lock(!Open && _app.Ui.Current == GameUi.Screen.Hud); }
        public void OpenTab(int tab) { _tab = tab; if (!Open) Toggle(); }
        public void HideLabHint() { _hint = 0f; }
        public void ShowLabHint() { _tab = 3; _hint = 9f; }

        Participant Target()
        {
            var me = World.Match.Human; Participant best = null; float bd = float.MaxValue;
            if (_app.Camera.AimedAt != null && _app.Camera.AimedAt.InPlay) return _app.Camera.AimedAt;
            Vector3 c = me != null ? me.Position : _app.Camera.transform.position;
            foreach (var p in World.Match.Participants) { if (p == me || !p.InPlay || (me != null && p.Team == me.Team)) continue; float d = (p.Position - c).sqrMagnitude; if (d < bd) { bd = d; best = p; } }
            return best;
        }

        void Update()
        {
            _hint -= Time.unscaledDeltaTime;
            _terr.map = World.Territory;
            if (World.ShowHitRegions) DrawRegions();
        }

        void OnGUI()
        {
            float s = Mathf.Max(1f, Screen.height / 1080f); GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s, h = Screen.height / s;
            if (_hint > 0f && !Open) Shadow(new Rect(w * 0.5f - 330f, h - 190f, 700f, 26f), "Impact Lab: throw at the dummies, or press F1 for the test bench (size, speed, body part, direction).");
            if (ImpactLog.Enabled) { float y = 150f; for (int i = ImpactLog.Entries.Count - 1; i >= 0; i--) { var e = ImpactLog.Entries[i]; if (Time.time - e.time > 8f) continue; GUI.color = LevelColor(e.level); Shadow(new Rect(w - 860f, y, 850f, 22f), e.text); y += 22f; } GUI.color = Color.white; }
            if (World.ShowAi) DrawAi(s);
            if (!Open) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s * 1.2f, s * 1.2f, 1f));
            _win = GUI.Window(7, _win, Window, "Splash Clash developer menu");
        }

        static Color LevelColor(ReactionLevel l) { return l == ReactionLevel.Ragdoll ? Palette.Coral : l == ReactionLevel.Knockdown ? Palette.Sunny : l == ReactionLevel.Stagger ? Palette.Mint : Color.white; }
        static void Shadow(Rect r, string t) { var c = GUI.color; GUI.color = Color.black; GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), t); GUI.color = c; GUI.Label(r, t); }
        static float Slider(string n, float v, float a, float b, string f = "0.00") { GUILayout.BeginHorizontal(); GUILayout.Label(n + "  " + v.ToString(f), GUILayout.Width(215)); v = GUILayout.HorizontalSlider(v, a, b); GUILayout.EndHorizontal(); return v; }

        void Window(int id)
        {
            GUI.color = new Color(0.08f, 0.11f, 0.17f, 0.94f); GUI.DrawTexture(new Rect(2f, 18f, _win.width - 4f, _win.height - 20f), _dot); GUI.color = Color.white;
            _tab = GUILayout.Toolbar(_tab, _tabs); _scroll = GUILayout.BeginScrollView(_scroll);
            switch (_tab) { case 0: Match(); break; case 1: Ai(); break; case 2: Balloons(); break; case 3: Lab(); break; default: Effects(); break; }
            GUILayout.EndScrollView(); GUILayout.Label("F1 or Esc closes this menu. Changes last until the game restarts."); GUI.DragWindow(new Rect(0, 0, 1000, 20));
        }

        void Match()
        {
            var me = World.Match.Human; var m = GameConfig.Active.match;
            World.UnlimitedWater = GUILayout.Toggle(World.UnlimitedWater, " Unlimited water"); World.NoSoak = GUILayout.Toggle(World.NoSoak, " Player cannot be soaked");
            if (me != null)
            {
                GUILayout.Label("Player class"); GUILayout.BeginHorizontal(); foreach (var c in GameConfig.Active.classes) if (GUILayout.Button(c.displayName)) me.SetClass(c); GUILayout.EndHorizontal();
                GUILayout.Label("Player team"); GUILayout.BeginHorizontal(); for (int t = 0; t < 3; t++) if (GUILayout.Button(Teams.Names[t])) { me.SetTeam(t, World.Arena.SpawnPosition(t, 0), World.Arena.SpawnYaw[t]); me.Spawn(true); } GUILayout.EndHorizontal();
            }
            m.matchSeconds = Slider("Match length (next match, s)", m.matchSeconds, 30f, 600f, "0");
            GUILayout.BeginHorizontal(); if (GUILayout.Button("10 s left")) World.Match.SetTimeLeft(10.5f); if (GUILayout.Button("+60 s")) World.Match.SetTimeLeft(World.Match.TimeLeft + 60f); if (GUILayout.Button("Reset territory")) World.Territory.ResetTerritory(); GUILayout.EndHorizontal();
            GUILayout.Label("Territory view"); _terr.mode = (TerritoryDebugView.Mode)GUILayout.Toolbar((int)_terr.mode, new[] { "Off", "Owner", "Mask", "Hold", "Blocks" });
            if (GUILayout.Button("Check picture against score")) Debug.Log("[SplashClash] Territory mismatches: " + World.Territory.CountVisualMismatches());
            m.respawnSeconds = Slider("Respawn (s)", m.respawnSeconds, 1f, 10f, "0.0"); m.barrelRegenerate = Slider("Barrel regrow (s)", m.barrelRegenerate, 3f, 60f, "0"); m.sprinklerCooldown = Slider("Sprinkler cooldown (s)", m.sprinklerCooldown, 3f, 60f, "0");
            if (GUILayout.Button("Performance overlay (F9)")) FrogBoxPerfOverlay.Visible = !FrogBoxPerfOverlay.Visible;
            GUILayout.Label("Bolts " + World.Bolts.LiveCount + "   balloons " + World.Balloons.LiveCount + "   ragdolls " + RagdollController.ActiveCount + "   particles " + FxManager.LiveParticles);
        }

        void Ai()
        {
            World.FreezeAi = GUILayout.Toggle(World.FreezeAi, " Freeze bots"); World.ShowAi = GUILayout.Toggle(World.ShowAi, " Show paths and decisions");
            var d = GameConfig.Active.difficulties; GUILayout.BeginHorizontal(); for (int i = 0; i < d.Length; i++) if (GUILayout.Button((d[i] == _app.Difficulty ? "> " : "") + d[i].displayName)) _app.SetDifficulty(i); GUILayout.EndHorizontal();
            var a = _app.Difficulty; a.aimError = Slider("Aim error (deg)", a.aimError, 0f, 20f, "0.0"); a.reactionTime = Slider("Reaction (s)", a.reactionTime, 0f, 1.5f); a.decisionInterval = Slider("Decision interval (s)", a.decisionInterval, 0.1f, 2f); a.aggression = Slider("Aggression", a.aggression, 0f, 1f); a.headshotIntent = Slider("Headshot intent", a.headshotIntent, 0f, 1f); a.chargedThrowChance = Slider("Charged throws", a.chargedThrowChance, 0f, 1f);
            foreach (var p in World.Match.Participants) { var b = p.Source as BotBrain; if (b != null) GUILayout.Label(Teams.Names[p.Team] + " " + p.DisplayName + " (" + p.Class.displayName + ")  " + p.State + "  " + b.Current + "  " + b.Note + (b.StuckCount > 0 ? "  stuck " + b.StuckCount : "")); }
        }

        void Balloons()
        {
            _editBalloon = GUILayout.Toolbar(_editBalloon, new[] { "Small", "Medium", "Large", "XXL" }); var b = GameConfig.Active.balloons[_editBalloon];
            b.mass = Slider("Mass", b.mass, 0.1f, 10f); b.minLaunchSpeed = Slider("Min launch speed", b.minLaunchSpeed, 4f, 30f, "0.0"); b.maxLaunchSpeed = Slider("Max launch speed", b.maxLaunchSpeed, 6f, 50f, "0.0"); b.gravityScale = Slider("Gravity scale", b.gravityScale, 0.3f, 3f); b.chargeTime = Slider("Charge time", b.chargeTime, 0.1f, 3f);
            b.waterCost = Slider("Water cost", b.waterCost, 0f, 60f, "0"); b.throwInterval = Slider("Throw interval", b.throwInterval, 0.1f, 4f); b.splashRadius = Slider("Splash radius", b.splashRadius, 0.5f, 8f); b.coverageStrength = Slider("Coverage strength", b.coverageStrength, 0.1f, 1f);
            b.soakDirect = Slider("Soak, direct", b.soakDirect, 0f, 100f, "0"); b.soakSplash = Slider("Soak, splash", b.soakSplash, 0f, 100f, "0"); b.impactImpulse = Slider("Impact impulse", b.impactImpulse, 0f, 3f); b.reactionModifier = Slider("Reaction modifier", b.reactionModifier, 0.2f, 3f); b.headshotModifier = Slider("Headshot modifier", b.headshotModifier, 0.5f, 3f);
        }

        void Lab()
        {
            var t = Target(); GUILayout.Label("Target: " + (t != null ? t.DisplayName : "none, start a match or the Impact Lab"));
            if (World.Match.Phase != MatchPhase.Sandbox && GUILayout.Button("Go to the Impact Lab")) { Toggle(); _app.StartLab(ClassId.Bomber); return; }
            GUILayout.Label("Balloon"); int ns = GUILayout.Toolbar(_size, new[] { "Small", "Medium", "Large", "XXL" }); if (ns != _size) { _size = ns; _speed = GameConfig.Active.balloons[ns].maxLaunchSpeed; }
            _speed = Slider("Impact speed (m/s)", _speed, 2f, 50f, "0.0");
            GUILayout.Label("Body part"); _region = GUILayout.Toolbar(_region, new[] { "Torso", "Head", "Arm", "Leg" });
            _angle = Slider("Direction (0 = front, 180 = back)", _angle, 0f, 360f, "0"); _offset = Slider("Off-centre (glancing)", _offset, 0f, 1f); _airborne = GUILayout.Toggle(_airborne, " Target airborne");
            GUILayout.BeginHorizontal(); GUI.enabled = t != null; if (GUILayout.Button("THROW", GUILayout.Height(34))) BenchThrow(t); if (GUILayout.Button("Reset target", GUILayout.Height(34))) t.Spawn(false); GUI.enabled = true; GUILayout.EndHorizontal();
            GUILayout.Label("Force a reaction"); GUILayout.BeginHorizontal();
            foreach (ReactionLevel l in new[] { ReactionLevel.Flinch, ReactionLevel.Stagger, ReactionLevel.Knockdown, ReactionLevel.Ragdoll }) if (GUILayout.Button(l.ToString()) && t != null) t.ForceReaction(l, Quaternion.Euler(0f, _angle + 180f, 0f) * t.transform.forward);
            GUILayout.EndHorizontal(); if (GUILayout.Button("Ragdoll myself") && World.Match.Human != null) World.Match.Human.ForceReaction(ReactionLevel.Ragdoll, -World.Match.Human.transform.forward);
            float slow = Slider("Time scale", _slow, 0.05f, 1f); if (slow != _slow) { _slow = slow; _app.DevTimeScale = slow; }
            GUI.color = LevelColor(_last.level); GUILayout.Label("Last: " + _lastWho + " " + _last.level + (_last.tripped ? " (trip)" : "") + "   score " + _last.score.ToString("0.0") + " from base " + _last.baseScore.ToString("0.0") + "\n" + _last.input.region + ", directness " + _last.input.directness.ToString("0.00") + ", closing speed " + _last.input.closingVelocity.magnitude.ToString("0.0") + ", shove " + _last.shove.magnitude.ToString("0.0")); GUI.color = Color.white;
            World.ShowHitRegions = GUILayout.Toggle(World.ShowHitRegions, " Show hit regions"); ImpactLog.Enabled = GUILayout.Toggle(ImpactLog.Enabled, " Show impact calculations");
            var c = GameConfig.Active.impact; GUILayout.Label("Thresholds");
            c.flinch = Slider("Flinch", c.flinch, 0f, 30f, "0.0"); c.stagger = Slider("Stagger", c.stagger, 2f, 50f, "0.0"); c.knockdown = Slider("Knockdown", c.knockdown, 5f, 70f, "0.0"); c.ragdoll = Slider("Ragdoll", c.ragdoll, 5f, 90f, "0.0"); c.tripScore = Slider("Leg trip", c.tripScore, 2f, 50f, "0.0");
            c.head = Slider("Head multiplier", c.head, 0.5f, 4f); c.arms = Slider("Arm multiplier", c.arms, 0.1f, 2f); c.legs = Slider("Leg multiplier", c.legs, 0.1f, 2f); c.glancing = Slider("Glancing multiplier", c.glancing, 0f, 1f); c.airborne = Slider("Airborne multiplier", c.airborne, 0.5f, 3f);
            c.impulsePerScore = Slider("Shove per score", c.impulsePerScore, 0.02f, 0.8f); c.upwardBias = Slider("Upward bias", c.upwardBias, 0f, 1.5f); c.spin = Slider("Spin", c.spin, 0f, 18f, "0.0"); c.ragdollMinTime = Slider("Ragdoll min time", c.ragdollMinTime, 0.2f, 4f); c.ragdollMaxTime = Slider("Ragdoll max time", c.ragdollMaxTime, 0.5f, 8f); c.recoveryProtection = Slider("Protection after recovery", c.recoveryProtection, 0f, 6f); c.fatiguePerFall = Slider("Fatigue per fall", c.fatiguePerFall, 0f, 1f);
        }

        public void BenchThrow(Participant t) { Bench(t, (BalloonSize)_size, _speed, (HitRegion)_region, _angle, _offset, _airborne); }

        /// <summary>Launches a real balloon that reaches the chosen body part at the chosen speed and angle.</summary>
        public static void Bench(Participant t, BalloonSize size, float speed, HitRegion region, float angle, float offset, bool airborne)
        {
            var by = World.Match.Human; if (by == null || t == null || by.Team == t.Team) return;
            var bone = region == HitRegion.Head ? CharacterRig.Bone.Head : region == HitRegion.Arms ? CharacterRig.Bone.LowerArmL : region == HitRegion.Legs ? CharacterRig.Bone.LowerLegR : CharacterRig.Bone.Chest;
            var def = GameConfig.Active.Balloon(size); Vector3 at = t.Rig.Bodies[(int)bone].GetComponent<Collider>().bounds.center;
            Vector3 dir = Quaternion.Euler(0f, angle + 180f, 0f) * t.transform.forward, side = Vector3.Cross(Vector3.up, dir);
            if (airborne) t.Motor.AddPush(Vector3.up * 6f);
            at += side * offset * (def.visualRadius + 0.2f); if (airborne) at += Vector3.up * 0.4f;
            Vector3 from = at - dir * 2.2f, v; Ballistics.Solve(from, at, speed, def.gravityScale, out v);
            World.Balloons.Launch(by, def, from, v, Mathf.InverseLerp(def.minLaunchSpeed, def.maxLaunchSpeed, speed));
        }

        void Effects()
        {
            Vector3 at = _app.Camera.AimPoint; Color c = Palette.Team[World.Match.Human != null ? World.Match.Human.Team : 0]; GUILayout.Label("Spawns at the crosshair");
            for (int i = 0; i < 4; i++) if (GUILayout.Button((BalloonSize)i + " burst")) { FxManager.Burst((BalloonSize)i, at, Vector3.up, c); AudioManager.Play(Sfx.BurstSmall + i, at); }
            if (GUILayout.Button("Pressure blast")) FxManager.Shockwave(at + Vector3.up, _app.Camera.transform.forward, 5f, c); if (GUILayout.Button("Headshot stars")) FxManager.Headshot(at + Vector3.up); if (GUILayout.Button("Bubble pop")) FxManager.BubblePop(at + Vector3.up, c); if (GUILayout.Button("Confetti")) FxManager.Confetti(at + Vector3.up, c); if (GUILayout.Button("Camera shake")) _app.Camera.Punch(0.8f);
            FxManager.Density = Slider("Particle density", FxManager.Density, 0.1f, 1.5f);
        }

        void DrawAi(float s)
        {
            var cam = _app.Camera.Cam;
            foreach (var p in World.Match.Participants)
            {
                var b = p.Source as BotBrain; if (b == null || !p.InPlay) continue;
                GUI.color = Palette.TeamLight[p.Team]; Vector2 v; if (Project(cam, p.Head + Vector3.up * 0.8f, s, out v)) Shadow(new Rect(v.x - 70f, v.y - 34f, 260f, 40f), p.DisplayName + ": " + b.Current + " " + b.Note + "\n" + p.State + " water " + Mathf.RoundToInt(p.WaterShare * 100f) + "%");
                var k = b.Corners; Vector2 a, c; for (int i = 1; i < k.Count; i++) if (Project(cam, k[i - 1] + Vector3.up * 0.15f, s, out a) && Project(cam, k[i] + Vector3.up * 0.15f, s, out c)) Line(a, c);
            }
            GUI.color = Color.white;
        }

        static bool Project(Camera cam, Vector3 w, float s, out Vector2 v) { Vector3 p = cam.WorldToScreenPoint(w); v = new Vector2(p.x / s, (Screen.height - p.y) / s); return p.z > 0.3f; }
        void Line(Vector2 a, Vector2 b) { var m = GUI.matrix; Vector2 d = b - a; GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a * m.m00); GUI.DrawTexture(new Rect(a.x, a.y, d.magnitude, 2.5f), _dot); GUI.matrix = m; }

        void DrawRegions()
        {
            if (_regionMat == null)
            {
                _sphere = new MeshKit().Ball(Vector3.zero, Vector3.one * 2f, Color.white, 0f, Pattern.Plain, null, 14).Build("Region"); _regionMat = new Material[4];
                Color[] c = { Palette.Good, Palette.Danger, Palette.Sunny, Palette.Sky }; for (int i = 0; i < 4; i++) { _regionMat[i] = MaterialLibrary.NewBubble(); _regionMat[i].SetColor("_Color", c[i].Alpha(0.9f)); _regionMat[i].SetFloat("_Fill", 0.35f); }
            }
            foreach (var p in World.Match.Participants)
            {
                if (!p.InPlay) continue;
                for (int i = 0; i < CharacterRig.BoneCount; i++)
                {
                    var t = p.Rig.Bones[i]; Vector3 c; Vector3 size; var sc = t.GetComponent<SphereCollider>(); if (sc) { c = sc.center; size = Vector3.one * sc.radius; } else { var cc = t.GetComponent<CapsuleCollider>(); c = cc.center; size = new Vector3(cc.radius, cc.height * 0.5f, cc.radius); }
                    Graphics.RenderMesh(new RenderParams(_regionMat[(int)p.Rig.Tags[i].region]), _sphere, 0, Matrix4x4.TRS(t.TransformPoint(c), t.rotation, size * 1.04f));
                }
            }
        }
    }
}
