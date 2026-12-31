using System;
using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    public enum MatchPhase { Idle, Countdown, Playing, Finished, Sandbox }

    /// <summary>Roster, clock and result of one Splash Battle. Territory share decides the winner; knockouts never do.</summary>
    public sealed class MatchManager : MonoBehaviour
    {
        public MatchPhase Phase { get; private set; }
        public float TimeLeft { get; private set; }
        public float Countdown { get; private set; }
        public readonly List<Participant> Participants = new List<Participant>();
        public Participant Human { get; private set; }
        /// <summary>Winning team, or -1 for an exact tie.</summary>
        public int Winner { get; private set; } = -1;
        public readonly float[] FinalShare = new float[3];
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
            Participants.Clear(); Human = null; Phase = MatchPhase.Idle; Winner = -1;
            if (World.Bolts) World.Bolts.Clear();
            if (World.Balloons) World.Balloons.Clear();
            if (World.Arena) World.Arena.ResetArena();
        }

        /// <param name="human">Command source of the local player, or null for an all-bot match.</param>
        public void Begin(ICommandSource human, ClassId humanClass, int humanTeam, AiDifficulty difficulty, bool demo = false)
        {
            Clear();
            var cfg = GameConfig.Active;
            Difficulty = difficulty; Demo = demo;
            int id = 0, shift = UnityEngine.Random.Range(0, s_names.Length);
            for (int team = 0; team < cfg.match.teamCount; team++)
            {
                var line = new List<ClassId>(cfg.teamLineup);
                bool mine = human != null && team == humanTeam;
                if (mine) { if (!line.Remove(humanClass)) line.RemoveAt(line.Count - 1); line.Insert(0, humanClass); }
                for (int slot = 0; slot < cfg.match.playersPerTeam; slot++)
                {
                    bool me = mine && slot == 0;
                    var p = Add(id, team, line[slot % line.Count], mine && slot < 2 ? 1 - slot : slot, me ? "You" : s_names[(id + shift) % s_names.Length]);
                    p.IsHuman = me;
                    p.Source = me ? human : new BotBrain(p, difficulty);
                    if (me) Human = p;
                    id++;
                }
            }
            if (demo) { Phase = MatchPhase.Playing; TimeLeft = cfg.match.matchSeconds; }
            else { Phase = MatchPhase.Countdown; Countdown = cfg.match.countdownSeconds + 0.6f; TimeLeft = cfg.match.matchSeconds; }
            _lastTick = 99;
        }

        Participant Add(int id, int team, ClassId cls, int slot, string name)
        {
            var p = Participant.Create(transform, id, team, GameConfig.Active.Class(cls), id * 3 + team + slot);
            p.DisplayName = name;
            p.SpawnPoint = World.Arena.SpawnPosition(team, slot); p.SpawnYaw = World.Arena.SpawnYaw[team];
            Participants.Add(p);
            p.Spawn(false);
            return p;
        }

        /// <summary>Impact Lab: the player plus passive targets, no clock.</summary>
        public void BeginSandbox(ICommandSource human, ClassId cls)
        {
            Clear();
            Difficulty = GameConfig.Active.difficulties[1]; Demo = false;
            Human = Add(0, 0, cls, 1, "You"); Human.IsHuman = true; Human.Source = human;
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
                if (Demo) { if (TimeLeft <= 0f) { World.Arena.ResetArena(); TimeLeft = GameConfig.Active.match.matchSeconds; } return; }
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
            int best = -1, bestCells = -1; bool tie = false;
            for (int t = 0; t < 3; t++)
            {
                FinalShare[t] = g.ShareOfTeam(t);
                int c = g.CountOf(t + 1);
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
