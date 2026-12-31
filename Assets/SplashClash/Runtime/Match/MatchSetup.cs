using FrogBox.Settings;
using UnityEngine;

namespace SplashClash
{
    public enum GameMode { SplashBattle, WaterFight, FreeForAll, KingOfTheSplash }
    public enum ArenaId { BackyardBlitz, NeighborhoodPark, SummerCamp }
    public enum LineupStyle { Balanced, Surprise, Sprayers, Bombers, Defenders }

    /// <summary>Everything the player chooses before a match.</summary>
    public sealed class MatchSetup
    {
        public GameMode mode = GameMode.SplashBattle;
        public ArenaId arena = ArenaId.BackyardBlitz;
        public int teams = 3, perTeam = 4, soloPlayers = 6;
        public float seconds = 240f;
        public LineupStyle lineup = LineupStyle.Balanced;
        public ClassId cls = ClassId.Bomber;
        public GunId gun = GunId.RapidBlaster;

        public static readonly float[] Lengths = { 120f, 180f, 240f, 300f, 480f };
        public static readonly string[] ModeNames = { "Splash Battle", "Water Fight", "Free-for-All", "King of the Splash" };
        public static readonly string[] ModeLines = { "Cover the most ground.", "Soak the other teams. Most soaks wins.", "No teams, no friends. Most soaks wins.", "Outnumber the others in the ring. It keeps moving." };
        public static readonly string[] ModeIcons = { "area", "drop", "star", "crown" };
        public static readonly string[] ArenaNames = { "Backyard Blitz", "Neighborhood Park", "Summer Camp" };
        public static readonly string[] ArenaLines = { "Pool in the middle, decks to climb, a sprinkler to steal.", "Open meadow, a hill to hold and bushes to hide in.", "Tight alleys between cabins, a water tower in the square." };
        public static readonly string[] LineupNames = { "Balanced", "Surprise me", "All Sprayers", "All Bombers", "All Defenders" };

        public bool Solo { get { return mode == GameMode.FreeForAll; } }
        /// <summary>Number of sides that can win.</summary>
        public int Sides { get { return Solo ? soloPlayers : teams; } }
        public int Players { get { return Solo ? soloPlayers : teams * perTeam; } }
        public string ModeName { get { return ModeNames[(int)mode]; } }

        public static MatchSetup Load()
        {
            return new MatchSetup
            {
                mode = (GameMode)Mathf.Clamp(FrogBoxSettings.GetInt("setup.mode"), 0, 3), arena = (ArenaId)Mathf.Clamp(FrogBoxSettings.GetInt("setup.arena"), 0, 2),
                teams = Mathf.Clamp(FrogBoxSettings.GetInt("setup.teams", 3), 2, 3), perTeam = Mathf.Clamp(FrogBoxSettings.GetInt("setup.perTeam", 4), 1, 5),
                soloPlayers = Mathf.Clamp(FrogBoxSettings.GetInt("setup.solo", 6), 2, Teams.Max), seconds = Mathf.Clamp(FrogBoxSettings.GetFloat("setup.seconds", 240f), 60f, 900f),
                lineup = (LineupStyle)Mathf.Clamp(FrogBoxSettings.GetInt("setup.lineup"), 0, 4), cls = (ClassId)Mathf.Clamp(FrogBoxSettings.GetInt("setup.class", 1), 0, 2),
                gun = (GunId)Mathf.Clamp(FrogBoxSettings.GetInt("setup.gun", 1), 0, Guns.All.Length - 1)
            };
        }

        public void Save()
        {
            FrogBoxSettings.SetInt("setup.mode", (int)mode); FrogBoxSettings.SetInt("setup.arena", (int)arena); FrogBoxSettings.SetInt("setup.teams", teams); FrogBoxSettings.SetInt("setup.perTeam", perTeam);
            FrogBoxSettings.SetInt("setup.solo", soloPlayers); FrogBoxSettings.SetFloat("setup.seconds", seconds); FrogBoxSettings.SetInt("setup.lineup", (int)lineup);
            FrogBoxSettings.SetInt("setup.class", (int)cls); FrogBoxSettings.SetInt("setup.gun", (int)gun); FrogBoxSettings.Save();
        }
    }
}
