using System;
using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    public enum MatchPhase { Idle, Countdown, Playing, Finished, Sandbox }

    /// <summary>Roster, clock, score and result of one match. In Splash Battle territory share decides the winner and knockouts never do; the other modes count soaks or ring seconds.</summary>
    public sealed class MatchManager : MonoBehaviour
    {
        public MatchPhase Phase { get; private set; }
        public float TimeLeft { get; private set; }
        public float Countdown { get; private set; }
        public readonly List<Participant> Participants = new List<Participant>();
        public Participant Human { get; private set; }
        /// <summary>Winning team, or -1 for an exact tie.</summary>
        public int Winner { get; private set; } = -1;
        public readonly float[] FinalShare = new float[Teams.Max];
        public MatchSetup Setup { get; private set; } = new MatchSetup();
        /// <summary>Points per side: soaks, or seconds holding the ring. Splash Battle reads the ground instead.</summary>
        public readonly float[] Score = new float[Teams.Max];
        public float Length { get; private set; }
        public bool ByGround { get { return Setup.mode == GameMode.SplashBattle; } }
        public int Sides { get { return Phase == MatchPhase.Sandbox ? 3 : Setup.Sides; } }
        Transform _zoneRoot;
        public float FinalNeutral { get; private set; }
        public AiDifficulty Difficulty;
        public bool Demo { get; private set; }
        public event Action Finished;
        int _lastTick;

        static readonly string[] s_names = { "Pip", "Marlow", "Juno", "Biscuit", "Tango", "Noodle", "Sage", "Pickles", "Ziggy", "Clover", "Mango", "Wren", "Dot", "Fig", "Bongo", "Olive", "Kiwi", "Rook" };

        public bool AllowInput { get { return Phase == MatchPhase.Playing || Phase == MatchPhase.Sandbox; } }
        public bool AllowRespawn { get { return Phase != MatchPhase.Idle; } }

        public void Clear()
        {
            foreach (var p in Participants) if (p) { p.gameObject.SetActive(false); Destroy(p.gameObject); }
            if (World.Zone) { World.Zone.gameObject.SetActive(false); Destroy(World.Zone.gameObject); World.Zone = null; }
            System.Array.Clear(Score, 0, Score.Length);
            Participants.Clear(); Human = null; Phase = MatchPhase.Idle; Winner = -1;
            if (World.Bolts) World.Bolts.Clear();
            if (World.Balloons) World.Balloons.Clear();
            if (World.Arena) World.Arena.ResetArena();
        }

        /// <param name="human">Command source of the local player, or null for an all-bot match.</param>
        public void Begin(ICommandSource human, ClassId humanClass, int humanTeam, AiDifficulty difficulty, bool demo = false)
        {
            var cfg = GameConfig.Active;
            Begin(human, new MatchSetup { cls = humanClass, teams = cfg.match.teamCount, perTeam = cfg.match.playersPerTeam, seconds = cfg.match.matchSeconds, arena = World.Arena.Id }, humanTeam, difficulty, demo);
        }

        public void Begin(ICommandSource human, MatchSetup setup, int humanTeam, AiDifficulty difficulty, bool demo = false)
        {
            Clear();
            var cfg = GameConfig.Active;
            Setup = setup; Difficulty = difficulty; Demo = demo; Length = setup.seconds;
            World.Arena.Assign(setup.Solo ? 0 : setup.teams);
            Shader.SetGlobalFloat("_SCManySides", setup.Sides > 3 ? 1f : 0f); Shader.SetGlobalFloat("_SCTeamTint", setup.mode == GameMode.SplashBattle ? 1f : 0.3f);
            if (setup.mode == GameMode.KingOfTheSplash) { World.Zone = SplashZone.Create(transform); World.Zone.Begin(); }
            int id = 0, shift = UnityEngine.Random.Range(0, s_names.Length);
            for (int team = 0; team < setup.Sides; team++)
            {
                var line = Lineup(setup, team);
                bool mine = human != null && team == humanTeam;
                if (mine) { if (!line.Remove(setup.cls)) line.RemoveAt(line.Count - 1); line.Insert(0, setup.cls); }
                for (int slot = 0; slot < (setup.Solo ? 1 : setup.perTeam); slot++)
                {
                    bool me = mine && slot == 0;
                    var cls = line[slot % line.Count];
                    var p = Add(id, team, cls, mine && slot < 2 && setup.perTeam > 1 ? 1 - slot : slot, me ? "You" : s_names[(id + shift) % s_names.Length], me ? setup.gun : BotGun(cls, id));
                    p.IsHuman = me;
                    p.Source = me ? human : new BotBrain(p, difficulty);
                    if (me) Human = p;
                    id++;
                }
            }
            if (demo) { Phase = MatchPhase.Playing; TimeLeft = Length; }
            else { Phase = MatchPhase.Countdown; Countdown = cfg.match.countdownSeconds + 0.6f; TimeLeft = Length; }
            _lastTick = 99;
        }

        static List<ClassId> Lineup(MatchSetup s, int team)
        {
            var l = new List<ClassId>();
            for (int i = 0; i < 5; i++)
                l.Add(s.lineup == LineupStyle.Sprayers ? ClassId.Sprayer : s.lineup == LineupStyle.Bombers ? ClassId.Bomber : s.lineup == LineupStyle.Defenders ? ClassId.Defender
                    : s.lineup == LineupStyle.Surprise ? (ClassId)UnityEngine.Random.Range(0, 3) : GameConfig.Active.teamLineup[(s.Solo ? team : i) % GameConfig.Active.teamLineup.Length]);
            return l;
        }

        /// <summary>Bots carry a gun that covers the weak spot of their class.</summary>
        static GunId BotGun(ClassId c, int id)
        {
            var pick = c == ClassId.Sprayer ? new[] { GunId.LongShot, GunId.TankRifle, GunId.Drencher } : c == ClassId.Bomber ? new[] { GunId.RapidBlaster, GunId.SquirtPistol, GunId.Drencher } : new[] { GunId.TankRifle, GunId.RapidBlaster, GunId.LongShot };
            return pick[(id + UnityEngine.Random.Range(0, 3)) % 3];
        }

        public void AddScore(int side, float points) { if (Phase == MatchPhase.Playing && side >= 0) Score[side] += points; }

        /// <summary>Called for every knockout that somebody caused.</summary>
        public void Soaked(Participant by) { if (by != null && (Setup.mode == GameMode.WaterFight || Setup.mode == GameMode.FreeForAll)) AddScore(by.Team, 1f); }

        /// <summary>Current standing of a side: ground share 0..1 or points.</summary>
        public float Standing(int side) { return ByGround || Phase == MatchPhase.Sandbox ? World.Territory.Grid.ShareOfTeam(side) : Score[side]; }
        public string Show(float standing) { return ByGround ? (standing * 100f).ToString("0") + "%" : Mathf.FloorToInt(standing).ToString(); }

        public string SideName(int side)
        {
            if (Setup.Solo) foreach (var p in Participants) if (p.Team == side) return p.DisplayName;
            return Teams.Names[side];
        }

        /// <summary>Solo players return as far from everybody else as possible.</summary>
        public void ChooseSpawn(Participant p)
        {
            if (!Setup.Solo || Phase == MatchPhase.Sandbox) return;
            float best = -1f;
            foreach (var s in World.Arena.SoloSpawns)
            {
                float near = 99f; foreach (var o in Participants) if (o != p && o.InPlay) near = Mathf.Min(near, (o.Position - s).magnitude);
                near += UnityEngine.Random.value * 3f; if (near > best) { best = near; p.SpawnPoint = s; }
            }
            p.SpawnYaw = Mathf.Atan2(-p.SpawnPoint.x, -p.SpawnPoint.z) * Mathf.Rad2Deg;
        }

        Participant Add(int id, int team, ClassId cls, int slot, string name, GunId gun = GunId.RapidBlaster)
        {
            var p = Participant.Create(transform, id, team, GameConfig.Active.Class(cls), id * 3 + team + slot, gun);
            p.DisplayName = name;
            if (Setup.Solo && World.Arena.SoloSpawns.Count > 0) { p.SpawnPoint = World.Arena.SoloSpawns[team % World.Arena.SoloSpawns.Count]; p.SpawnYaw = Mathf.Atan2(-p.SpawnPoint.x, -p.SpawnPoint.z) * Mathf.Rad2Deg; }
            else { p.SpawnPoint = World.Arena.SpawnPosition(team, slot); p.SpawnYaw = World.Arena.SpawnYaw[team]; }
            Participants.Add(p);
            p.Spawn(false);
            return p;
        }

        /// <summary>Impact Lab: the player plus passive targets, no clock.</summary>
        public void BeginSandbox(ICommandSource human, ClassId cls, GunId gun = GunId.RapidBlaster)
        {
            Clear();
            Setup = new MatchSetup { cls = cls, gun = gun, arena = World.Arena.Id }; Length = Setup.seconds; World.Arena.Assign(3); Shader.SetGlobalFloat("_SCTeamTint", 1f); Shader.SetGlobalFloat("_SCManySides", 0f);
            Difficulty = GameConfig.Active.difficulties[1]; Demo = false;
            Human = Add(0, 0, cls, 1, "You", gun); Human.IsHuman = true; Human.Source = human;
            Human.SpawnPoint = World.Arena.SpawnPosition(0, 1);
            var classes = new[] { ClassId.Sprayer, ClassId.Bomber, ClassId.Defender };
            var spots = OpenSpots(World.Arena.SpawnCenters[0], 3, 4.6f);
            for (int i = 0; i < 3; i++)
            {
                var d = Add(i + 1, 1 + (i & 1), classes[i], 0, "Dummy " + classes[i]);
                Vector3 to = Human.SpawnPoint - spots[i];
                d.SpawnPoint = spots[i]; d.SpawnYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                d.Spawn(false);
            }
            Phase = MatchPhase.Sandbox;
        }

        /// <summary>Clear lawn spots nearest to a point, so lab targets have room to fly in every direction.</summary>
        static List<Vector3> OpenSpots(Vector3 near, int count, float apart)
        {
            var all = new List<Vector3>();
            for (float x = -22f; x <= 22f; x += 0.75f) for (float z = -22f; z <= 22f; z += 0.75f)
            {
                var p = new Vector3(x, 0.05f, z); float d = Vector3.Distance(p, near);
                if (p.magnitude < 22.5f && d > 6f && !Physics.CheckBox(p + Vector3.up * 1.2f, new Vector3(2.1f, 0.9f, 2.1f), Quaternion.identity, Layers.SolidMask | (1 << Layers.Prop))) all.Add(p);
            }
            all.Sort((a, b) => (a - near).sqrMagnitude.CompareTo((b - near).sqrMagnitude));
            var pick = new List<Vector3>();
            foreach (var p in all) { bool ok = true; foreach (var q in pick) ok &= Vector3.Distance(p, q) >= apart; if (ok) pick.Add(p); if (pick.Count == count) break; }
            while (pick.Count < count) pick.Add(near + Quaternion.Euler(0f, pick.Count * 40f, 0f) * new Vector3(0f, 0f, -5f));
            return pick;
        }

        public void SetTimeLeft(float s) { TimeLeft = Mathf.Max(0.01f, s); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (Phase == MatchPhase.Countdown)
            {
                Countdown -= dt;
                int n = Mathf.CeilToInt(Countdown);
                if (n != _lastTick && n > 0 && n <= 3) { _lastTick = n; AudioManager.PlayUi(Sfx.Countdown); }
                if (Countdown <= 0f) { Phase = MatchPhase.Playing; _lastTick = 99; AudioManager.PlayUi(Sfx.Go); foreach (var p in Participants) p.Spawn(false); }
            }
            else if (Phase == MatchPhase.Playing)
            {
                TimeLeft -= dt;
                if (Demo) { if (TimeLeft <= 0f) { World.Arena.ResetArena(); TimeLeft = Length; } return; }
                int n = Mathf.CeilToInt(TimeLeft);
                if (TimeLeft <= GameConfig.Active.match.finalCountdownSeconds && n != _lastTick && n > 0) { _lastTick = n; AudioManager.PlayUi(Sfx.FinalTick, 0.8f, n <= 3 ? 1.3f : 1f); }
                if (TimeLeft <= 0f) End();
            }
        }

        public void End()
        {
            if (Phase == MatchPhase.Finished) return;
            TimeLeft = 0f; Phase = MatchPhase.Finished;
            var g = World.Territory.Grid;
            int best = -1; float bestCells = -1f; bool tie = false;
            for (int t = 0; t < Sides; t++)
            {
                FinalShare[t] = g.ShareOfTeam(t);
                float c = ByGround ? g.CountOf(t + 1) : Mathf.Floor(Score[t]);
                if (c > bestCells) { best = t; bestCells = c; tie = false; } else if (c == bestCells) tie = true;
            }
            FinalNeutral = g.NeutralShare;
            Winner = tie ? -1 : best;
            World.Bolts.Clear(); World.Balloons.Clear();
            foreach (var p in Participants) if (p.State == Participant.LifeState.Active) p.SetCelebrate(p.Team == Winner ? 1f : 0f);
            AudioManager.PlayUi(Sfx.Whistle);
            if (Finished != null) Finished();
        }
    }
}
