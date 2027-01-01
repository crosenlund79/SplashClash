using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SplashClash.Territory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SplashClash
{
    /// <summary>
    /// Command-line test and capture runs of the real build. Not reachable from the game itself.
    /// -scSim N -scOut file      N headless bot matches with a statistics report; -scMode 0..3 -scArena 0..2 -scTeams -scPer -scSolo -scLen -scDiff -scSeed
    /// -scCombat -scOut file     registered hits against real shots, for every gun and balloon
    /// -scThumbs dir             arena pictures for the setup screen;  -scTour dir  every arena, gun and mode
    /// -scPlaytest -scOut file   drives menu, input, all equipment and two matches through simulated devices
    /// -scCapture dir            milestone screenshots;  -scClip dir  frames for the gameplay clip
    /// </summary>
    public sealed class AutomationDriver : MonoBehaviour
    {
        public static bool Active { get; private set; }
        GameApp _app; string _out; readonly StringBuilder _log = new StringBuilder(); int _errors, _fails;

        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 ? (i + 1 < a.Length ? a[i + 1] : "") : null; }

        public static bool TryStart(GameApp app)
        {
            string sim = Arg("-scSim"), cap = Arg("-scCapture"), clip = Arg("-scClip"), test = Arg("-scPlaytest"), perf = Arg("-scPerf"), combat = Arg("-scCombat"), thumbs = Arg("-scThumbs"), tour = Arg("-scTour"), studio = Arg("-scStudio");
            if (sim == null && cap == null && clip == null && test == null && perf == null && combat == null && thumbs == null && tour == null && studio == null) return false;
            Active = true; var d = app.gameObject.AddComponent<AutomationDriver>(); d._app = app; d._out = Arg("-scOut") ?? "sc-report.txt";
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) { d._errors++; if (d._errors < 12) d._log.AppendLine("ERROR " + m + " | " + s.Replace('\n', ' ')); } };
            if (sim != null) d.StartCoroutine(d.Guard(d.Sim(int.Parse(sim))));
            else if (test != null) d.StartCoroutine(d.Guard(d.Playtest()));
            else if (combat != null) d.StartCoroutine(d.Guard(d.Combat()));
            else if (thumbs != null) d.StartCoroutine(d.Guard(d.Thumbs(thumbs)));
            else if (tour != null) d.StartCoroutine(d.Guard(d.Tour(tour)));
            else if (studio != null) d.StartCoroutine(d.Guard(d.Studio(studio)));
            else if (perf != null) d.StartCoroutine(d.Guard(d.Perf()));
            else if (cap != null) d.StartCoroutine(d.Guard(d.Capture(cap)));
            else d.StartCoroutine(d.Guard(d.Clip(clip)));
            return true;
        }

        IEnumerator Guard(IEnumerator run)
        {
            while (true)
            {
                object c;
                try { if (!run.MoveNext()) break; c = run.Current; } catch (Exception e) { _errors++; _log.AppendLine("EXCEPTION " + e); break; }
                yield return c;
            }
            _log.AppendLine("errors " + _errors + "  failed checks " + _fails + "  " + (_errors + _fails == 0 ? "RESULT PASS" : "RESULT FAIL"));
            File.WriteAllText(_out, _log.ToString()); Application.Quit(_errors + _fails == 0 ? 0 : 1);
        }

        void Check(string name, bool ok, string info = "") { if (!ok) _fails++; _log.AppendLine((ok ? "PASS " : "FAIL ") + name + (info.Length > 0 ? "  [" + info + "]" : "")); }

        // ---------------------------------------------------------------- simulation

        IEnumerator Sim(int matches)
        {
            World.Headless = true; _app.PreviewVisible(false); foreach (var c in FindObjectsByType<Camera>()) c.enabled = false; Time.captureDeltaTime = 1f / 30f; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            string seed = Arg("-scSeed"); if (seed != null) UnityEngine.Random.InitState(int.Parse(seed)); int diff = int.Parse(Arg("-scDiff") ?? "1"); string len = Arg("-scLen"); if (len != null) GameConfig.Active.match.matchSeconds = float.Parse(len);
            var setup = SetupFromArgs(); _app.LoadArena(setup.arena); bool ground = setup.mode == GameMode.SplashBattle;
            var cls = new float[3, 9]; var wins = new int[Teams.Max]; var recount = new int[Teams.Max + 1]; var guns = new float[5, 4]; float lead = 0f; int changes = 0; int still = 0, longRag = 0, stuckBots = 0; var sizes = new int[4];
            for (int n = 0; n < matches; n++)
            {
                World.Match.Begin(null, setup, 0, GameConfig.Active.difficulties[diff]); int leader = -1;
                var parts = World.Match.Participants; var pos = new Vector3[parts.Count]; var idle = new float[parts.Count]; var maxIdle = new float[parts.Count]; var down = new float[parts.Count]; var goals = new int[7]; float mark = 0f;
                for (int i = 0; i < parts.Count; i++) pos[i] = parts[i].Position;
                while (World.Match.Phase != MatchPhase.Finished)
                {
                    yield return null; mark += Time.deltaTime;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        var p = parts[i];
                        if (p.State == Participant.LifeState.Down) { down[i] += Time.deltaTime; if (down[i] > GameConfig.Active.impact.ragdollMaxTime + 0.3f) { longRag++; down[i] = 0f; } } else down[i] = 0f;
                        if (World.Match.Phase != MatchPhase.Playing || p.State != Participant.LifeState.Active || (p.Position - pos[i]).sqrMagnitude > 2.25f) { pos[i] = p.Position; idle[i] = 0f; } else { idle[i] += Time.deltaTime; maxIdle[i] = Mathf.Max(maxIdle[i], idle[i]); }
                    }
                    if (mark > 1f) { mark = 0f; foreach (var p in parts) { goals[(int)((BotBrain)p.Source).Current]++; if (p.Equipment.GunOut) guns[(int)p.GunChoice, 1]++; guns[(int)p.GunChoice, 0]++; } int now = 0; for (int t = 1; t < setup.Sides; t++) if (World.Match.Standing(t) > World.Match.Standing(now)) now = t; if (now != leader && World.Match.Phase == MatchPhase.Playing) { changes++; leader = now; } }
                }
                var g = World.Territory.Grid; if (World.Match.Winner >= 0) wins[World.Match.Winner]++;
                int bad = World.Territory.CountVisualMismatches(); bool ok = g.Verify(recount); float sum = g.NeutralShare; for (int t = 0; t < Teams.Max; t++) sum += g.ShareOfTeam(t);
                Check("match " + n + " territory", bad == 0 && ok && Mathf.Abs(sum - 1f) < 0.001f, Standings() + " neutral " + g.NeutralShare.ToString("P1") + " winner " + World.Match.Winner + " mismatches " + bad);
                int best = Top(); { float a = -1f, b = -1f; for (int t = 0; t < setup.Sides; t++) { float s = World.Match.Standing(t); if (s > a) { b = a; a = s; } else if (s > b) b = s; } lead += a - b; } Check("match " + n + " winner is top team", World.Match.Winner == best || World.Match.Winner == -1);
                int lazy = 0; string who = "";
                for (int i = 0; i < parts.Count; i++)
                {
                    var p = parts[i]; var s = p.Stats; int c = (int)p.Class.id; float[] v = { 1, s.cellsClaimed * g.CellArea, s.knockouts, s.timesSoaked, s.headshots, s.knockdowns, s.ragdolls, s.timesFlattened, s.abilities }; for (int k = 0; k < 9; k++) cls[c, k] += v[k];
                    for (int k = 0; k < 4; k++) sizes[k] += s.throwsBySize[k]; if (ground ? s.cellsClaimed < 300 * setup.seconds / 240f : s.shots < 25 * setup.seconds / 240f) lazy++; guns[(int)p.GunChoice, 2] += s.knockouts; guns[(int)p.GunChoice, 3] += 1f; if (maxIdle[i] > 9f) { still++; who += p.DisplayName + "/" + p.Class.displayName + "/" + ((BotBrain)p.Source).Current + " " + maxIdle[i].ToString("0") + "s at " + pos[i] + "; "; }
                }
                stuckBots += lazy; Check("match " + n + " all bots active", lazy == 0, "goal seconds paint " + goals[0] + " fight " + goals[1] + " refill " + goals[2] + " sprinkler " + goals[3] + " cover " + goals[4] + " hunt " + goals[5] + " zone " + goals[6] + (who.Length > 0 ? "  stationary: " + who : ""));
                World.Match.Clear(); yield return null;
            }
            _log.AppendLine(setup.ModeName + " in " + setup.arena + ": wins " + string.Join("/", wins) + "  average lead " + (lead / matches).ToString("0.00") + "  leader changes " + changes + "  bots still >9s " + still + "  overlong ragdolls " + longRag + "  throws S/M/L/XXL " + string.Join("/", sizes));
            for (int c = 0; c < 3; c++) { float k = Mathf.Max(1f, cls[c, 0]); _log.AppendLine((ClassId)c + ": claimed " + (cls[c, 1] / k).ToString("0") + " m2, knockouts " + (cls[c, 2] / k).ToString("0.0") + ", soaked " + (cls[c, 3] / k).ToString("0.0") + ", headshots " + (cls[c, 4] / k).ToString("0.0") + ", knockdowns " + (cls[c, 5] / k).ToString("0.0") + ", ragdolls " + (cls[c, 6] / k).ToString("0.0") + ", flattened " + (cls[c, 7] / k).ToString("0.0") + ", abilities " + (cls[c, 8] / k).ToString("0.0")); }
            for (int i = 0; i < 5; i++) _log.AppendLine((GunId)i + ": in hand " + (guns[i, 1] / Mathf.Max(1f, guns[i, 0])).ToString("P0") + ", knockouts per carrier " + (guns[i, 2] / Mathf.Max(1f, guns[i, 3])).ToString("0.0"));
            Check("no overlong ragdolls", longRag == 0);
        }

        static int Int(string arg, int or) { string s = Arg(arg); return s == null ? or : int.Parse(s); }
        MatchSetup SetupFromArgs() { return new MatchSetup { mode = (GameMode)Int("-scMode", 0), arena = (ArenaId)Int("-scArena", 0), teams = Int("-scTeams", 3), perTeam = Int("-scPer", 4), soloPlayers = Int("-scSolo", 6), seconds = GameConfig.Active.match.matchSeconds }; }
        static string Standings() { var s = ""; for (int t = 0; t < World.Match.Setup.Sides; t++) s += Teams.Names[t] + " " + World.Match.Show(World.Match.Standing(t)) + "  "; return s; }
        static int Top() { int best = 0; for (int t = 1; t < World.Match.Setup.Sides; t++) if (World.Match.Standing(t) > World.Match.Standing(best)) best = t; return best; }

        // ---------------------------------------------------------------- combat feedback

        /// <summary>Fires what a test asks for, straight at a point.</summary>
        sealed class Shooter : ICommandSource
        {
            public Vector3 Aim; public bool Fire; public int Slot = -1, Size = -1; public float Hold;
            public void Fill(Participant p, ref ParticipantCommand c, float dt) { c.aimPoint = Aim; c.aimHasTarget = true; c.slot = Slot; c.selectSize = Size; if (p.Equipment.Gun.mode == GunMode.Pressure && p.Equipment.GunOut) c.primary = Fire && p.Equipment.Pressure < 1f; else c.primary = Fire; }
        }

        /// <summary>Two flat spots with nothing between or beside them.</summary>
        static void Lane(float range, out Vector3 a, out Vector3 b)
        {
            a = b = Vector3.zero;
            foreach (var t in World.Arena.Tiles)
                for (int k = 0; k < 8; k++)
                {
                    a = t.position; Vector3 d = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward, r = Vector3.Cross(Vector3.up, d); b = a + d * range; UnityEngine.AI.NavMeshHit h;
                    if (a.y > 0.3f || !UnityEngine.AI.NavMesh.SamplePosition(b, out h, 0.4f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(h.position.y - a.y) > 0.2f) continue;
                    bool ok = true; foreach (float s in new[] { -1.2f, 0f, 1.2f, 3.2f }) foreach (float y in new[] { 0.4f, 1.3f }) ok &= World.Clear(a + r * Mathf.Min(1.2f, s) - d + Vector3.up * y, b + r * s + d + Vector3.up * y);
                    if (ok) return;
                }
        }

        IEnumerator Combat()
        {
            Time.captureDeltaTime = 1f / 60f; QualitySettings.vSyncCount = 0; UnityEngine.Random.InitState(9);
            for (int a = 0; a < 3; a++) { _app.LoadArena((ArenaId)a); yield return null; Check("arena " + (ArenaId)a + " loads", World.Arena.Tiles.Count > 200 && World.Arena.Zones.Count > 3 && World.Arena.SoloSpawns.Count == 6 && World.Arena.CoverSpots.Count > 40, "tiles " + World.Arena.Tiles.Count + " cover " + World.Arena.CoverSpots.Count + " zones " + World.Arena.Zones.Count + " paintable " + World.Territory.Grid.PaintableCount); }
            _app.LoadArena(ArenaId.BackyardBlitz);
            var hits = new List<HitReport>(); float off = 0f; Action<HitReport> rec = h => { hits.Add(h); off = Mathf.Max(off, Vector3.Distance(h.point, h.victim.Chest)); }; GameEvents.Hit += rec;
            for (int g = 0; g < 5; g++)
            {
                World.Match.BeginSandbox(null, ClassId.Bomber, (GunId)g); yield return S(0.3f); World.UnlimitedWater = true; ImpactLog.Enabled = false;
                var me = World.Match.Human; var dummy = World.Match.Participants[2]; var s = new Shooter { Slot = 1 }; me.Source = s; var gun = me.Equipment.Gun;
                float range = Mathf.Min(6f, gun.bestTo * 0.8f); Vector3 at, there; Lane(range, out at, out there); dummy.SpawnPoint = there; dummy.Spawn(false); me.Motor.Teleport(at + Vector3.up * 0.05f, 0f); me.Motor.Controller.enabled = true; s.Aim = dummy.Chest; yield return S(0.8f);
                Check(gun.name + " comes out", me.Equipment.GunOut && me.Rig.GunShown);
                hits.Clear(); off = 0f; float soak = dummy.Soak, ammo = me.Equipment.Ammo; for (float t = 0f; t < 1.3f && dummy.CanBeHit; t += Time.deltaTime) { s.Aim = dummy.Chest; s.Fire = true; yield return null; } s.Fire = false; yield return S(0.6f);
                float reported = 0f; foreach (var h in hits) reported += h.soak;
                Check(gun.name + " hits are reported", hits.Count > 0 && hits.TrueForAll(h => h.attacker == me && h.victim == dummy), hits.Count + " reports, soak " + reported.ToString("0.0") + ", victim gained " + (dummy.Soak - soak).ToString("0.0") + ", farthest point " + off.ToString("0.00") + " m, max heat " + (hits.Count > 0 ? hits[hits.Count - 1].heat.ToString("0.00") : "-") + ", tier " + (hits.Count > 0 ? hits[0].tier.ToString() : "-") + ", ammo " + ammo + " to " + me.Equipment.Ammo);
                dummy.Spawn(false); yield return S(0.2f); hits.Clear(); for (float t = 0f; t < 1f; t += Time.deltaTime) { s.Aim = dummy.Chest + dummy.transform.right * 3.2f; s.Fire = true; yield return null; } s.Fire = false; yield return S(0.6f); Check(gun.name + " near miss stays silent", hits.TrueForAll(h => h.victim != dummy), hits.Count + " reports");
                for (float t = 0f; t < 20f && !me.Equipment.Reloading; t += Time.deltaTime) { s.Aim = me.Position + Vector3.up * 30f + me.transform.forward * 5f; s.Fire = true; yield return null; } bool re = me.Equipment.Reloading; s.Fire = false; yield return S(gun.reload + 0.3f); Check(gun.name + " reloads", re && me.Equipment.Ammo > gun.clip * 0.9f, me.Equipment.Ammo + " of " + gun.clip);
                s.Slot = 0; yield return S(0.6f); Check(gun.name + " is put away", !me.Equipment.GunOut && !me.Rig.GunShown);
            }
            for (int b = 0; b < 4; b++)
            {
                World.Match.BeginSandbox(null, ClassId.Bomber); yield return S(0.4f); var dummy = World.Match.Participants[2]; hits.Clear(); DevMenu.Bench(dummy, (BalloonSize)b, 15f, HitRegion.Torso, 0f, 0f, false); yield return S(0.8f); var d = hits.FindAll(h => h.victim == dummy);
                Check((BalloonSize)b + " direct hit", d.Count == 1 && d[0].kind == HitKind.Balloon && d[0].size == (BalloonSize)b && (b < 2 || d[0].tier == HitTier.Power), d.Count > 0 ? d[0].tier + " soak " + d[0].soak + " level " + d[0].level : "no report");
            }
            GameEvents.Hit -= rec; World.UnlimitedWater = false; World.Match.Clear();
        }

        // ---------------------------------------------------------------- arena pictures

        static readonly (Vector3, Vector3, float)[] s_views =
        {
            (new Vector3(17f, 13.5f, -21f), new Vector3(-1f, -0.5f, 0f), 50f), (new Vector3(16f, 12.5f, -24f), new Vector3(-1f, 0.4f, 1f), 50f), (new Vector3(-17f, 13f, -20f), new Vector3(1f, 0.6f, 1f), 50f)
        };

        IEnumerator Thumbs(string dir)
        {
            _dir = dir; Directory.CreateDirectory(dir); Time.captureDeltaTime = 1f / 60f; _app.Ui.SetVisible(false);
            for (int a = 0; a < 3; a++)
            {
                UnityEngine.Random.InitState(4 + a); _app.LoadArena((ArenaId)a); World.Match.Begin(null, new MatchSetup { arena = (ArenaId)a }, 0, _app.Difficulty, true); yield return S(22f);
                Fixed(s_views[a].Item1, s_views[a].Item2, s_views[a].Item3); yield return S(0.1f); yield return Shot("Arena_" + a);
            }
        }

        /// <summary>Close-ups for judging the look: characters, guns in action at several ranges, impacts, and eye-level views of the arenas. -scPart picks one set.</summary>
        IEnumerator Studio(string dir)
        {
            _dir = dir; Directory.CreateDirectory(dir); Time.captureDeltaTime = 1f / 60f; UnityEngine.Random.InitState(5); string part = Arg("-scPart") ?? "cgwa";
            System.Action lab = () => { if (World.Arena.Id != ArenaId.BackyardBlitz) _app.LoadArena(ArenaId.BackyardBlitz); _app.StartLab(ClassId.Sprayer); ImpactLog.Enabled = false; _app.Dev.HideLabHint(); _app.Ui.SetVisible(false); };
            if (part.Contains("c"))
            {
                lab(); yield return S(0.4f); World.FreezeAi = true; var l = World.Match.Participants; Vector3 c = new Vector3(0f, 0.05f, 18.2f);
                for (int i = 0; i < 3; i++) { l[i].SetClass(GameConfig.Active.Class((ClassId)i)); l[i].SpawnPoint = c + Vector3.right * (i - 1) * 1.5f; l[i].SpawnYaw = 180f; l[i].Spawn(false); l[i].Source = new Hold { Size = i + 1, Aim = l[i].SpawnPoint + new Vector3(0f, 1.2f, -9f) }; }
                yield return S(1.2f); Vector3 m = c + Vector3.up * 0.95f;
                Fixed(m + new Vector3(0f, 0.5f, -4.2f), m, 46f); yield return S(0.1f); yield return Shot("c_front"); Fixed(m + new Vector3(0f, 0.9f, 4.2f), m, 46f); yield return S(0.1f); yield return Shot("c_back"); Fixed(m + new Vector3(-3.6f, 0.5f, -2.2f), m, 46f); yield return S(0.1f); yield return Shot("c_side");
                for (int i = 0; i < 3; i++) { Vector3 h = l[i].SpawnPoint + Vector3.up * 1.3f; Fixed(h + new Vector3(0.5f, 0.15f, -1.7f), h, 40f); yield return S(0.1f); yield return Shot("c_face_" + i); Fixed(h + new Vector3(0.9f, 0.3f, 1.6f), h - Vector3.up * 0.1f, 44f); yield return S(0.1f); yield return Shot("c_pack_" + i); }
                World.FreezeAi = false;
            }
            if (part.Contains("g"))
                for (int g = 0; g < 5; g++)
                {
                    lab(); World.Match.BeginSandbox(null, (ClassId)(g % 3), (GunId)g); ImpactLog.Enabled = false; yield return S(0.3f); World.UnlimitedWater = true; World.NoSoak = true;
                    var me = World.Match.Human; var d = World.Match.Participants[2]; var s = new Shooter { Slot = 1 }; me.Source = s; float range = new[] { 7f, 5f, 9f, 11f, 6f }[g]; { Vector3 a0 = new Vector3(-range * 0.5f, 0.05f, 17f), b0 = new Vector3(range * 0.5f, 0.05f, 17f); d.SpawnPoint = b0; d.Spawn(false); me.Motor.Teleport(a0, 90f); me.Motor.Controller.enabled = true; }
                    for (float t = 0f; t < 1.6f; t += Time.deltaTime) { s.Aim = d.Chest; s.Fire = t > 0.7f; yield return null; }
                    Vector3 f = (d.Position - me.Position).normalized, side = -Vector3.Cross(Vector3.up, f), mid = (me.Position + d.Position) * 0.5f;
                    _app.Camera.Follow(me); _app.Ui.SetVisible(true); for (int i = 0; i < 24; i++) { s.Aim = d.Chest; LookAt(d.Chest); yield return null; } yield return Shot("g" + g + "_play");
                    _app.Ui.SetVisible(false); Fixed(mid + side * range * 0.75f + Vector3.up * 1.5f, mid + Vector3.up * 1f, 54f); for (int i = 0; i < 12; i++) { s.Aim = d.Chest; yield return null; } yield return Shot("g" + g + "_side");
                    Fixed(me.Position + f * 0.75f + side * 1.7f + Vector3.up * 1.45f, me.Position + f * 0.45f + Vector3.up * 1.15f, 50f); for (int i = 0; i < 12; i++) { s.Aim = d.Chest; yield return null; } yield return Shot("g" + g + "_gun");
                    Fixed(d.Position - f * 2f + side * 1.9f + Vector3.up * 1.5f, d.Position + Vector3.up * 1.1f, 50f); for (int i = 0; i < 12; i++) { s.Aim = d.Chest; yield return null; } yield return Shot("g" + g + "_hit"); World.UnlimitedWater = false; World.NoSoak = false;
                }
            if (part.Contains("u"))
            {
                _app.ToMenu(); yield return S(3f); yield return Shot("u_main"); _app.Ui.Show(GameUi.Screen.Classes); yield return S(1f); yield return Shot("u_gear"); _app.Ui.PickForCapture(1); yield return S(0.8f); yield return Shot("u_gear1"); _app.Ui.Show(GameUi.Screen.Setup); yield return S(0.4f); yield return Shot("u_setup");
                _app.SourceOverride = p => new BotBrain(p, GameConfig.Active.difficulties[2]); _app.StartMatch(new MatchSetup { arena = ArenaId.BackyardBlitz, mode = GameMode.SplashBattle, cls = ClassId.Sprayer, gun = GunId.TankRifle, seconds = 90f });
                for (int i = 0; i < 8; i++) { for (float t = 0f; t < (i == 0 ? 7f : 3.1f); t += Time.deltaTime) { Steer(); yield return null; } yield return Shot("u_play" + i); } _app.SourceOverride = null;
            }
            if (part.Contains("w"))
                for (int b = 0; b < 4; b++)
                {
                    lab(); yield return S(0.4f); var d = World.Match.Participants[2]; d.SpawnPoint = new Vector3(-1f, 0.05f, 17f); d.SpawnYaw = 90f; d.Spawn(false); yield return S(0.5f); Vector3 at = d.Position; Fixed(at + new Vector3(0.6f, 1.7f, 5.4f), at + new Vector3(0.3f, 1.1f, 0f), 54f); DevMenu.Bench(d, (BalloonSize)b, new[] { 20f, 18f, 16f, 13f }[b], HitRegion.Torso, 0f, 0f, false);
                    for (int i = 0; i < 90 && d.Soak <= 0f && d.State == Participant.LifeState.Active; i++) yield return null; yield return S(0.05f); yield return Shot("w" + b + "_a"); yield return S(0.12f); yield return Shot("w" + b + "_b"); yield return S(0.25f); yield return Shot("w" + b + "_c");
                }
            if (part.Contains("a"))
                for (int a = 0; a < 3; a++)
                {
                    _app.Ui.SetVisible(false); _app.LoadArena((ArenaId)a); World.Match.Begin(null, new MatchSetup { arena = (ArenaId)a }, 0, _app.Difficulty, true); yield return S(9f); float r = World.Arena.Radius; System.Func<float, float, float, Vector3> P = (deg, d, y) => Quaternion.Euler(0f, deg, 0f) * Vector3.forward * d + Vector3.up * y;
                    Fixed(P(6f, r * 0.82f, 1.9f), Vector3.up * 1.6f, 62f); yield return S(0.1f); yield return Shot("a" + a + "_base"); Fixed(P(60f, r * 0.33f, 2f), P(60f, r, 1.6f), 64f); yield return S(0.1f); yield return Shot("a" + a + "_flank"); Fixed(P(200f, r * 0.45f, 1.9f), P(238f, r, 1.5f), 64f); yield return S(0.1f); yield return Shot("a" + a + "_edge"); Fixed(P(-30f, r * 0.85f, 1.8f), P(150f, r, 2.6f), 64f); yield return S(0.1f); yield return Shot("a" + a + "_far");
                    Fixed(new Vector3(r * 0.95f, r, -r * 1.05f), new Vector3(0f, -1.5f, 0f), 52f); yield return S(0.1f); yield return Shot("a" + a + "_over");
                }
        }

        IEnumerator Tour(string dir)
        {
            _dir = dir; Directory.CreateDirectory(dir); Time.captureDeltaTime = 1f / 60f; UnityEngine.Random.InitState(21); _app.ToMenu(); yield return S(2f); _app.Ui.Show(GameUi.Screen.Setup); yield return S(0.4f); yield return Shot("ui_setup"); _app.Ui.Show(GameUi.Screen.Classes); yield return S(1f); yield return Shot("ui_gear"); _app.Ui.Show(GameUi.Screen.Settings); yield return S(0.3f); yield return Shot("ui_settings"); _app.Ui.Show(GameUi.Screen.Controls); yield return S(0.3f); yield return Shot("ui_controls");
            for (int a = 0; a < 3; a++)
            {
                _app.SourceOverride = p => new BotBrain(p, GameConfig.Active.difficulties[2]); var mode = new[] { GameMode.WaterFight, GameMode.KingOfTheSplash, GameMode.FreeForAll }[a];
                _app.StartMatch(new MatchSetup { arena = (ArenaId)a, mode = mode, cls = (ClassId)a, gun = new[] { GunId.LongShot, GunId.TankRifle, GunId.Drencher }[a], seconds = 60f }); yield return S(4f);
                for (int i = 0; i < 6; i++) { for (float t = 0f; t < 5f; t += Time.deltaTime) { Steer(); yield return null; } yield return Shot("play_" + a + "_" + i); }
                _app.Ui.SetVisible(false); float r = World.Arena.Radius; Fixed(new Vector3(r * 0.95f, r, -r * 1.05f), new Vector3(0f, -1.5f, 0f), 52f); yield return S(0.1f); yield return Shot("arena_" + a + "_overview"); Fixed(new Vector3(0f, r * 2.05f, -1f), Vector3.zero, 58f); yield return S(0.1f); yield return Shot("arena_" + a + "_top");
                Fixed(World.Arena.SpawnCenters[0] * 1.02f + Vector3.up * 2.4f, Vector3.up, 66f); yield return S(0.1f); yield return Shot("arena_" + a + "_spawn"); Vector3 e = Quaternion.Euler(0f, 60f, 0f) * Vector3.forward; Fixed(e * r * 0.42f + new Vector3(-3f, 2.2f, 3f), e * r * 0.75f + Vector3.up, 66f); yield return S(0.1f); yield return Shot("arena_" + a + "_flank"); Fixed(Quaternion.Euler(0f, -30f, 0f) * Vector3.forward * r * 0.35f + Vector3.up * 2.5f, Quaternion.Euler(0f, -26f, 0f) * Vector3.forward * r * 0.7f + Vector3.up, 66f); yield return S(0.1f); yield return Shot("arena_" + a + "_lane");
                _app.Ui.SetVisible(true); _app.Camera.Follow(World.Match.Human); World.Match.SetTimeLeft(0.5f); for (int i = 0; i < 200 && _app.Ui.Current != GameUi.Screen.Results; i++) yield return S(0.05f); yield return S(3.2f); yield return Shot("ui_results_" + a);
            }
            // Guns, one after the other, on a dummy.
            _app.SourceOverride = null; _app.LoadArena(ArenaId.BackyardBlitz);
            for (int g = 0; g < 5; g++)
            {
                _app.StartLab(ClassId.Sprayer); World.Match.BeginSandbox(null, (ClassId)(g % 3), (GunId)g); ImpactLog.Enabled = false; _app.Dev.HideLabHint(); _app.Ui.SetVisible(false); yield return S(0.3f); World.UnlimitedWater = true;
                var me = World.Match.Human; var d = World.Match.Participants[2]; var s = new Shooter { Slot = 1 }; me.Source = s; me.Motor.Teleport(d.Position + d.transform.forward * 4.2f, 0f); me.Motor.Controller.enabled = true;
                for (float t = 0f; t < 1.7f; t += Time.deltaTime) { s.Aim = d.Chest; s.Fire = t > 0.7f; yield return null; }
                Vector3 mid = (me.Position + d.Position) * 0.5f, side = Vector3.Cross(Vector3.up, d.transform.forward); Fixed(mid + side * 4.3f + Vector3.up * 1.7f, mid + Vector3.up * 1.05f, 50f); yield return Shot("gun_" + g); for (int k = 0; k < 14; k++) { s.Aim = d.Chest; yield return null; } yield return Shot("gun_" + g + "_b");
            }
            World.UnlimitedWater = false;
        }

        // ---------------------------------------------------------------- playtest through simulated devices

        KeyboardState _keys; MouseState _mouse;
        void Send() { InputSystem.QueueStateEvent(Keyboard.current, _keys); InputSystem.QueueStateEvent(Mouse.current, _mouse); }
        void Press(bool on, params Key[] k) { foreach (var x in k) _keys.Set(x, on); Send(); }
        void Button(MouseButton b, bool on) { _mouse = _mouse.WithButton(b, on); Send(); }
        static WaitForSeconds S(float s) { return new WaitForSeconds(s); }

        /// <summary>Points the camera at a world position the way a player's mouse would.</summary>
        void LookAt(Vector3 at) { for (int i = 0; i < 4; i++) { Vector3 d = at - _app.Camera.transform.position; _app.Camera.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; _app.Camera.Pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; } }

        IEnumerator Playtest()
        {
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>(); if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; Time.captureDeltaTime = 1f / 60f; QualitySettings.vSyncCount = 0; UnityEngine.Random.InitState(5);
            _app.ToMenu(); yield return S(1f); Check("menu shows with a live demo match", _app.Ui.Current == GameUi.Screen.Main && World.Match.Demo && World.Match.Participants.Count == 12); _app.Setup.arena = ArenaId.BackyardBlitz; _app.ToMenu();
            _app.Ui.Show(GameUi.Screen.Classes); yield return S(0.3f);
            // Lab: reactions with real projectiles.
            _app.StartLab(ClassId.Bomber); yield return S(0.5f);
            var dummy = World.Match.Participants[2]; var results = new List<ImpactResult>(); Action<Participant, Participant, ImpactResult, bool> rec = (by, v, r, d) => { if (d && v == dummy) results.Add(r); }; GameEvents.Impact += rec;
            var cases = new List<(string, BalloonSize, float, HitRegion, float, float, ReactionLevel, ReactionLevel)> {
                ("slow small torso", BalloonSize.Small, 14f, HitRegion.Torso, 0f, 0f, ReactionLevel.Flinch, ReactionLevel.Flinch), ("fast small glancing head", BalloonSize.Small, 24f, HitRegion.Head, 0f, 0.95f, ReactionLevel.None, ReactionLevel.Stagger),
                ("full-charge small headshot", BalloonSize.Small, 36f, HitRegion.Head, 0f, 0f, ReactionLevel.Ragdoll, ReactionLevel.Ragdoll), ("medium torso", BalloonSize.Medium, 18f, HitRegion.Torso, 0f, 0f, ReactionLevel.Stagger, ReactionLevel.Stagger),
                ("medium headshot", BalloonSize.Medium, 26f, HitRegion.Head, 180f, 0f, ReactionLevel.Ragdoll, ReactionLevel.Ragdoll), ("large charged torso", BalloonSize.Large, 18.5f, HitRegion.Torso, 0f, 0f, ReactionLevel.Knockdown, ReactionLevel.Ragdoll), ("XXL torso from the side", BalloonSize.XXL, 13f, HitRegion.Torso, 90f, 0f, ReactionLevel.Ragdoll, ReactionLevel.Ragdoll), ("50 m/s small headshot (tunnelling)", BalloonSize.Small, 50f, HitRegion.Head, 270f, 0f, ReactionLevel.Ragdoll, ReactionLevel.Ragdoll) };
            foreach (var c in cases)
            {
                dummy.Spawn(false); yield return S(0.25f); results.Clear(); Vector3 p0 = dummy.Position; Vector3 dir = Quaternion.Euler(0f, c.Item5 + 180f, 0f) * dummy.transform.forward;
                DevMenu.Bench(dummy, c.Item2, c.Item3, c.Item4, c.Item5, c.Item6, false); yield return S(0.75f);
                var lvl = results.Count > 0 ? results[0].level : ReactionLevel.None; Vector3 moved = dummy.Position - p0; moved.y = 0f;
                Check(c.Item1, lvl >= c.Item7 && lvl <= c.Item8 && (results.Count > 0 || c.Item7 == ReactionLevel.None), lvl + (results.Count > 0 ? " score " + results[0].score.ToString("0.0") + " region " + results[0].input.region + " direct " + results[0].input.directness.ToString("0.00") : " no hit") + " moved " + moved.magnitude.ToString("0.0") + " m");
                if (lvl == ReactionLevel.Ragdoll)
                {
                    Check("  flies along the impact direction", Vector3.Dot(moved.normalized, dir) > 0.5f, Vector3.Dot(moved.normalized, dir).ToString("0.00")); float t = 0f; while (dummy.State != Participant.LifeState.Active && dummy.State != Participant.LifeState.Out && t < 8f) { t += Time.deltaTime; yield return null; }
                    Check("  recovers", dummy.State == Participant.LifeState.Active || dummy.Stats.timesSoaked > 0, t.ToString("0.0") + " s, state " + dummy.State);
                }
            }
            GameEvents.Impact -= rec;
            dummy.Spawn(false); yield return S(0.2f); dummy.Motor.SetVelocity(Vector3.zero); { var r = ImpactResolver.Resolve(GameConfig.Active.impact, new ImpactInput { mass = 1f, closingVelocity = Vector3.forward * 18f, region = HitRegion.Legs, directness = 1f, reactionModifier = 1f, headshotModifier = 1f, impulseModifier = 1f, targetSpeed = 7f, resistance = 1f, cap = ReactionLevel.Ragdoll }); Check("leg hit trips a runner", r.tripped && r.level == ReactionLevel.Knockdown, r.score.ToString("0.0")); }
            // Player throw controls.
            var me = World.Match.Human; var bomb = (BomberEquipment)me.Equipment; World.UnlimitedWater = true;
            for (int i = 0; i < 4; i++) { Press(true, Key.Digit1 + i); yield return S(0.05f); Press(false, Key.Digit1 + i); yield return S(0.05f); Check("key " + (i + 1) + " selects balloon", (int)bomb.Size == i); }
            _mouse.scroll = new Vector2(0f, 1f); Send(); yield return null; yield return null; _mouse.scroll = Vector2.zero; Send(); yield return S(0.1f); Check("wheel cycles balloons", bomb.Size == BalloonSize.Small, bomb.Size.ToString());
            foreach (float hold in new[] { 0.1f, 1.2f })
            {
                yield return S(0.6f); int shots = me.Stats.shots; Button(MouseButton.Right, true); yield return S(hold); float ch = bomb.Charge; float v = bomb.LaunchVelocity(bomb.PreviewOrigin, ch).magnitude; Button(MouseButton.Right, false); yield return S(0.3f);
                Check("charged throw, held " + hold + " s", me.Stats.shots == shots + 1, "charge " + ch.ToString("0.00") + " launch " + v.ToString("0.0") + " m/s");
            }
            yield return S(0.6f); { int shots = me.Stats.shots; Button(MouseButton.Right, true); yield return S(0.3f); bool was = bomb.Charging; Button(MouseButton.Left, true); yield return S(0.1f); bool now = bomb.Charging; Button(MouseButton.Left, false); Button(MouseButton.Right, false); yield return S(0.4f); Check("charge can be cancelled", was && !now && me.Stats.shots == shots); }
            World.UnlimitedWater = false; me.ForceReaction(ReactionLevel.Ragdoll, -me.transform.forward); yield return S(0.4f); Check("player ragdolls, camera follows", me.Ragdoll.Active); yield return S(5f); Check("player gets control back", me.CanAct);
            // Match with every class: move, fire, second action, ability, refill.
            for (int c = 0; c < 3; c++)
            {
                GameConfig.Active.match.matchSeconds = 24f; _app.StartMatch((ClassId)c); me = World.Match.Human; yield return S(1f); Check("countdown holds input", World.Match.Phase == MatchPhase.Countdown); yield return S(3f);
                Vector3 p0 = me.Position; _app.Camera.Pitch = 24f; Press(true, Key.W, Key.LeftShift); Button(MouseButton.Left, true); yield return S(1.3f); Button(MouseButton.Left, false); Press(false, Key.W, Key.LeftShift); yield return S(0.8f);
                Check((ClassId)c + " moves and paints", (me.Position - p0).magnitude > 3f && me.Stats.cellsClaimed > 40, "moved " + (me.Position - p0).magnitude.ToString("0.0") + " cells " + me.Stats.cellsClaimed + " water " + me.WaterShare.ToString("0.00"));
                Check((ClassId)c + " uses water", me.WaterShare < 0.99f); Open(me); World.Territory.ResetTerritory(); yield return S(0.2f); int before = me.Stats.cellsClaimed; if (me.CanAct) { Button(MouseButton.Right, true); yield return S(0.6f); Button(MouseButton.Right, false); yield return S(0.9f); Check((ClassId)c + " second action", me.Stats.cellsClaimed > before || !me.CanAct, "+" + (me.Stats.cellsClaimed - before)); }
                Open(me); yield return S(0.2f); float y0 = me.transform.position.y; Press(true, Key.Space); float top = y0; for (int f = 0; f < 25; f++) { yield return null; top = Mathf.Max(top, me.transform.position.y); } Press(false, Key.Space); Check((ClassId)c + " jumps", top > y0 + 0.5f || !me.CanAct, (top - y0).ToString("0.00"));
                int slotKey = c == 1 ? 4 : 1; Press(true, Key.Digit1 + slotKey); yield return null; yield return null; Press(false, Key.Digit1 + slotKey); yield return S(0.6f); Check((ClassId)c + " draws the water gun", me.Equipment.GunOut || !me.CanAct); Button(MouseButton.Left, true); yield return S(0.8f); Button(MouseButton.Left, false); Check("  gun uses its reservoir", me.Equipment.AmmoShare < 1f || !me.CanAct, me.Equipment.Ammo.ToString("0")); Press(true, Key.R); yield return S(0.1f); Press(false, Key.R); yield return S(1.4f); Check("  R reloads", me.Equipment.AmmoShare > 0.95f || !me.CanAct, me.Equipment.Ammo.ToString("0")); Press(true, Key.F); yield return null; yield return null; Press(false, Key.F); yield return S(0.6f); Check("  F switches back", !me.Equipment.GunOut || !me.CanAct);
                float wait = 0f; while ((me.Equipment.AbilityCooldown > 0f || !me.CanAct) && wait < 9f) { wait += Time.deltaTime; yield return null; } int ab = me.Stats.abilities; Press(true, Key.Q); yield return S(0.25f); Press(false, Key.Q); Check((ClassId)c + " ability", me.Stats.abilities == ab + 1 || !me.CanAct, "state " + me.State); if (c == 2) Check("barricade deployed", FindAnyObjectByType<Barricade>() != null);
                me.Water = 5f; if (me.CanAct) { me.Motor.Teleport(World.Arena.Stations[c].transform.position + Quaternion.Euler(0f, 40f, 0f) * -World.Arena.Stations[c].transform.position.normalized * 1.5f, 0f); me.Motor.Controller.enabled = true; yield return S(0.9f); Check("tap refills", me.Water > 25f || !me.CanAct, me.Water.ToString("0")); }
                if (c == 0) yield return Interactions(me);
                while (World.Match.Phase != MatchPhase.Finished) yield return null; yield return new WaitForSecondsRealtime(2.4f); for (int f = 0; f < 60 && _app.Ui.Current != GameUi.Screen.Results; f++) yield return S(0.1f);
                int best = 0; var g = World.Territory.Grid; for (int t = 1; t < 3; t++) if (g.CountOf(t + 1) > g.CountOf(best + 1)) best = t; Check("results name the right winner", _app.Ui.Current == GameUi.Screen.Results && World.Match.Winner == best, "team " + World.Match.Winner);
            }
            // The other modes through the same flow, in the other arenas.
            for (int k = 1; k < 4; k++)
            {
                _app.StartMatch(new MatchSetup { mode = (GameMode)k, arena = (ArenaId)(k % 3), cls = ClassId.Sprayer, seconds = 25f, teams = k == 1 ? 2 : 3, perTeam = 3 }); me = World.Match.Human; Check(World.Match.Setup.ModeName + " starts", World.Arena.Id == (ArenaId)(k % 3) && World.Match.Participants.Count == World.Match.Setup.Players && (World.Zone != null) == (k == 3), World.Match.Participants.Count + " players in " + World.Arena.Id);
                while (World.Match.Phase != MatchPhase.Finished) yield return null; int top = Top(); yield return new WaitForSecondsRealtime(2.4f); for (int f = 0; f < 60 && _app.Ui.Current != GameUi.Screen.Results; f++) yield return S(0.1f); Check("  results", _app.Ui.Current == GameUi.Screen.Results && (World.Match.Winner == top || World.Match.Winner < 0), Standings());
            }
            Press(true, Key.Escape); yield return null; Press(false, Key.Escape); _app.Restart(); yield return S(4.5f); Press(true, Key.Escape); yield return null; yield return null; Press(false, Key.Escape); Check("Esc pauses", _app.Paused && Time.timeScale == 0f); _app.SetPaused(false); _app.ToMenu(); yield return S(0.5f); Check("back to the menu", _app.Ui.Current == GameUi.Screen.Main);
        }

        /// <summary>Puts the player on the open lawn in front of the base, clear of the deck.</summary>
        void Open(Participant me) { if (!me.CanAct) return; me.Motor.Teleport(World.Arena.SpawnCenters[me.Team] * 0.86f + Vector3.up * 0.05f, World.Arena.SpawnYaw[me.Team] + 180f); me.Motor.Controller.enabled = true; _app.Camera.Yaw = World.Arena.SpawnYaw[me.Team] + 90f; }

        /// <summary>A side-on camera that sees both the target and where it will land.</summary>
        static Vector3 SideView(Participant d, float side, float fwd, float up)
        {
            Vector3 at = d.Position, f = d.transform.forward, r = d.transform.right, best = at + f * fwd + r * side + Vector3.up * up; float score = -1f;
            foreach (float s in new[] { side, -side }) foreach (float k in new[] { 1f, 0.8f, 0.65f }) foreach (float g in new[] { fwd, 0f, -2f })
            {
                Vector3 c = at + f * g + r * s * k + Vector3.up * up; float v = 0f; if (new Vector2(c.x, c.z).magnitude > 25f) v -= 2f;
                for (int i = 0; i <= 6; i++) if (World.Clear(c, at - f * i + Vector3.up)) v += i == 0 ? 3f : 1f;
                if (v > score) { score = v; best = c; }
            }
            return best;
        }

        IEnumerator Interactions(Participant me)
        {
            var sp = World.Arena.Sprinkler; World.NoSoak = true; float w = 0f; while (sp.Cooldown > 0f && w < 16f) { w += Time.deltaTime; World.Match.SetTimeLeft(Mathf.Max(World.Match.TimeLeft, 12f)); yield return null; } World.FreezeAi = true; while (!me.CanAct && w < 30f) { w += Time.deltaTime; yield return null; }
            // Bots may already be running it; ours should be able to take over.
            me.Motor.Teleport(new Vector3(1.6f, 0.1f, 1.6f), 0f); me.Motor.Controller.enabled = true; int mine = me.Stats.cellsClaimed; Press(true, Key.E); yield return S(1.1f); Press(false, Key.E); Check("sprinkler switches on for the team", sp.Owner == me.Team, "owner " + sp.Owner); yield return S(1.5f); Check("sprinkler paints", me.Stats.cellsClaimed > mine + 100, "+" + (me.Stats.cellsClaimed - mine));
            SplashBarrel b = null; foreach (var x in World.Arena.Barrels) if (x.Ready) b = x; mine = me.Stats.cellsClaimed; if (b != null) { b.OnWater(me, me.Team, 50f, b.transform.position, Vector3.forward); yield return null; Check("barrel bursts in team colour", !b.Ready && World.Territory.Grid.OwnerAt(b.transform.position + Vector3.up * 0.2f) == me.Team + 1); }
            World.FreezeAi = false; World.NoSoak = false;
        }

        // ---------------------------------------------------------------- performance, screenshots, clip

        IEnumerator Perf()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; string q = Arg("-scQuality"); if (q != null) { QualitySettings.SetQualityLevel(int.Parse(q)); _app.ApplyQuality(); QualitySettings.vSyncCount = 0; }
            _app.SourceOverride = p => new BotBrain(p, _app.Difficulty); { var su = SetupFromArgs(); su.cls = ClassId.Bomber; su.seconds = 240f; _app.StartMatch(su); } yield return S(14f); var ft = new List<float>(); float t = 0f; int rag = 0; long gc = GC.CollectionCount(0);
            while (t < 25f) { yield return null; Steer(); ft.Add(Time.unscaledDeltaTime * 1000f); t += Time.unscaledDeltaTime; rag = Mathf.Max(rag, RagdollController.ActiveCount); }
            gc = GC.CollectionCount(0) - gc; Report(World.Match.Setup.ModeName + " " + World.Arena.Id + " " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " " + Screen.width + "x" + Screen.height, ft, "max ragdolls " + rag + " gc " + gc);
            ft.Clear(); t = 0f; float next = 0f; while (t < 8f) { if (t >= next) { next += 2.5f; foreach (var p in World.Match.Participants) { p.Fatigue0(); p.ForceReaction(ReactionLevel.Ragdoll, UnityEngine.Random.onUnitSphere); } } yield return null; ft.Add(Time.unscaledDeltaTime * 1000f); t += Time.unscaledDeltaTime; }
            Report("mass ragdoll", ft, "");
        }

        void Report(string n, List<float> ft, string extra) { ft.Sort(); float sum = 0f; foreach (var f in ft) sum += f; _log.AppendLine(n + ": avg " + (sum / ft.Count).ToString("0.00") + " ms, p95 " + ft[(int)(ft.Count * 0.95f)].ToString("0.00") + ", p99 " + ft[(int)(ft.Count * 0.99f)].ToString("0.00") + ", max " + ft[ft.Count - 1].ToString("0.0") + "  frames " + ft.Count + "  " + extra); }

        /// <summary>Turns the camera with the autopilot's aim.</summary>
        void Steer(float speed = 5f)
        {
            var me = World.Match.Human; if (me == null || _app.Camera.Current != PlayerCamera.Mode.Follow) return; Vector3 d = me.AimPoint - (me.transform.position + Vector3.up * 1.6f); float k = 1f - Mathf.Exp(-speed * Time.deltaTime);
            _app.Camera.Yaw = Mathf.LerpAngle(_app.Camera.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, k); _app.Camera.Pitch = Mathf.Lerp(_app.Camera.Pitch, Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg + 7f, 6f, 26f), k);
        }

        string _dir; IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_dir, name + ".png"), t.EncodeToPNG()); Destroy(t); }
        void Fixed(Vector3 from, Vector3 at, float fov) { var c = _app.Camera; c.Current = PlayerCamera.Mode.Fixed; c.transform.position = from; c.transform.rotation = Quaternion.LookRotation(at - from); c.Cam.fieldOfView = fov; }

        IEnumerator Capture(string dir)
        {
            _dir = dir; Directory.CreateDirectory(dir); Time.captureDeltaTime = 1f / 60f; UnityEngine.Random.InitState(11); _app.ToMenu(); yield return S(16f); yield return Shot("01_main_menu");
            _app.Ui.Show(GameUi.Screen.Classes); _app.Ui.PickForCapture(1); yield return S(1.4f); yield return Shot("02_class_selection"); _app.Ui.Show(GameUi.Screen.Settings); yield return S(0.3f); yield return Shot("x_settings"); _app.Ui.Show(GameUi.Screen.Controls); yield return S(0.3f); yield return Shot("x_controls");
            // Four sizes side by side in the lab, held by four Bombers.
            _app.StartLab(ClassId.Bomber); yield return S(0.4f); _app.Ui.SetVisible(false); ImpactLog.Enabled = false; _app.Dev.HideLabHint(); var lab = World.Match.Participants; Vector3 c0 = World.Arena.SpawnCenters[0] * 0.96f; Vector3 right = Vector3.Cross(Vector3.up, c0.normalized);
            for (int i = 0; i < 4; i++) { var p = lab[i]; p.SetClass(GameConfig.Active.Class(ClassId.Bomber)); if (p.Source == null || i == 0) { int sz = i; p.Source = new Hold { Size = sz, Aim = World.Arena.SpawnCenters[0] * 0.2f }; } p.SpawnPoint = c0 + right * (i - 1.5f) * 1.7f; p.SpawnYaw = World.Arena.SpawnYaw[0]; p.Spawn(false); p.Source = new Hold { Size = i, Aim = p.SpawnPoint - c0.normalized * 9f + Vector3.up * 1.2f }; }
            yield return S(1.2f); Fixed(c0 - c0.normalized * 4.3f + Vector3.up * 1.55f, c0 + Vector3.up * 1.2f, 58f); yield return S(0.2f); yield return Shot("04_balloon_sizes");
            // XXL impact and a ragdoll, staged with real projectiles.
            _app.StartLab(ClassId.Bomber); ImpactLog.Enabled = false; _app.Dev.HideLabHint(); yield return S(0.3f); lab = World.Match.Participants; var d = lab[2]; foreach (var o in new[] { lab[1], lab[3] }) { o.Motor.Teleport(World.Arena.SpawnCenters[o.Id == 1 ? 1 : 2], 0f); o.Motor.Controller.enabled = true; } Vector3 f = d.transform.forward; Vector3 at = d.Position; Vector3 side = d.transform.right;
            Vector3 eye = SideView(d, 6.2f, 2.2f, 2f); Fixed(eye, at + Vector3.up * 1.2f - f * 0.8f, 52f); DevMenu.Bench(d, BalloonSize.XXL, 13f, HitRegion.Torso, 0f, 0f, false); yield return S(0.10f); yield return Shot("x_xxl_incoming"); yield return S(0.18f); yield return Shot("06_xxl_impact"); yield return S(0.14f); yield return Shot("x_xxl_later");
            d.Spawn(false); yield return S(0.5f); DevMenu.Bench(d, BalloonSize.Small, 36f, HitRegion.Head, 0f, 0f, false); for (int i = 0; i < 7; i++) { yield return S(i == 0 ? 0.16f : 0.12f); yield return Shot("07_ragdoll_" + i); } for (int i = 0; i < 40 && d.State != Participant.LifeState.Recovering; i++) yield return S(0.1f); for (int i = 0; i < 4; i++) { yield return Shot("x_recover_" + i); yield return S(0.17f); }
            foreach (var o in lab) if (o != lab[0]) o.Spawn(false); _app.Camera.Follow(lab[0]); _app.Camera.Yaw = Mathf.Atan2(d.Position.x - lab[0].Position.x, d.Position.z - lab[0].Position.z) * Mathf.Rad2Deg; ImpactLog.Enabled = true; World.ShowHitRegions = true; _app.Dev.OpenTab(3); _app.Ui.SetVisible(true); yield return S(0.4f); _app.Dev.BenchThrow(d); yield return S(0.25f); yield return Shot("x_dev_lab"); World.ShowHitRegions = false; _app.Dev.Toggle();
            // Live match.
            _app.Ui.SetVisible(true); _app.SourceOverride = p => new BotBrain(p, GameConfig.Active.difficulties[2]); _app.StartMatch(ClassId.Bomber); yield return S(2.2f); yield return Shot("x_countdown"); int n = 0;
            for (float t = 0f; t < 100f; t += Time.deltaTime) { Steer(); if (t > 24f + n * 6f && n < 12) { yield return Shot("05_match_" + n.ToString("00")); n++; } yield return null; }
            _app.Ui.SetVisible(false); Fixed(new Vector3(24f, 25f, -27f), new Vector3(0f, -1.5f, 0f), 52f); yield return S(0.2f); yield return Shot("03_arena_overview"); Fixed(new Vector3(0f, 52f, -1f), Vector3.zero, 58f); yield return S(0.1f); yield return Shot("x_topdown"); Fixed(new Vector3(-9f, 3.2f, 8f), new Vector3(3f, 1.4f, 14f), 60f); yield return S(0.1f); yield return Shot("x_deck");
            _app.Ui.SetVisible(true); _app.Camera.Follow(World.Match.Human); World.ShowAi = true; for (int i = 0; i < 5; i++) { _app.Dev.OpenTab(i); yield return S(0.15f); yield return Shot("x_dev_" + i); } World.ShowAi = false; _app.Dev.Toggle(); foreach (TerritoryDebugView.Mode tm in System.Enum.GetValues(typeof(TerritoryDebugView.Mode))) { FindAnyObjectByType<TerritoryDebugView>().mode = tm; yield return S(0.1f); yield return Shot("x_territory_" + tm); } FindAnyObjectByType<TerritoryDebugView>().mode = TerritoryDebugView.Mode.Off; foreach (var cl in new[] { ClassId.Sprayer, ClassId.Defender }) { World.Match.Human.SetClass(GameConfig.Active.Class(cl)); for (float t = 0f; t < 5f; t += Time.deltaTime) { Steer(); yield return null; } yield return Shot("x_match_" + cl); }
            World.Match.SetTimeLeft(3.4f); yield return S(1.5f); yield return Shot("x_final_count"); while (_app.Ui.Current != GameUi.Screen.Results) yield return null; yield return S(3.4f); yield return Shot("08_results");
        }

        sealed class Hold : ICommandSource { public int Size; public Vector3 Aim; public void Fill(Participant p, ref ParticipantCommand c, float dt) { c.aimPoint = Aim; c.selectSize = Size; } }

        IEnumerator Clip(string dir)
        {
            _dir = dir; Directory.CreateDirectory(dir); Time.captureDeltaTime = 1f / 30f; UnityEngine.Random.InitState(3); _app.StartLab(ClassId.Bomber); _app.Ui.SetVisible(false); ImpactLog.Enabled = false; _app.Dev.HideLabHint(); yield return S(0.6f); int frame = 0; var lab = World.Match.Participants; Participant d = null;
            Func<IEnumerator> grab = () => Frame(frame++);
            var acts = new[] { (2, BalloonSize.Small, 36f, HitRegion.Head, 0f), (1, BalloonSize.Large, 18.5f, HitRegion.Torso, 0f), (3, BalloonSize.XXL, 13f, HitRegion.Torso, 0f) };
            foreach (var a in acts)
            {
                d = lab[a.Item1]; d.Spawn(false); Vector3 at = d.Position, f = d.transform.forward, s = SideView(d, 5.6f, 2.5f, 1.9f); float slow = 1f;
                for (int i = 0; i < 145; i++)
                {
                    if (i == 14) DevMenu.Bench(d, a.Item2, a.Item3, a.Item4, a.Item5, 0f, false); slow = i > 15 && i < 45 ? 0.35f : 1f; Time.timeScale = slow;
                    Vector3 look = Vector3.Lerp(at + Vector3.up, d.Position + Vector3.up * 0.8f, 0.7f); Fixed(s, look, 48f); yield return grab();
                }
            }
            Time.timeScale = 1f; _app.Ui.SetVisible(true); _app.SourceOverride = p => new BotBrain(p, GameConfig.Active.difficulties[2]); _app.StartMatch(ClassId.Bomber); for (float t = 0f; t < 30f; t += Time.deltaTime) { Steer(); yield return null; } for (int i = 0; i < 420; i++) { Steer(); yield return grab(); }
        }

        IEnumerator Frame(int i) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(_dir, i.ToString("00000") + ".jpg"), t.EncodeToJPG(92)); Destroy(t); }
    }
}
