using SplashClash.Territory;
using UnityEngine;

namespace SplashClash
{
    /// <summary>Services of the currently loaded arena and match.</summary>
    public static class World
    {
        public static TerritoryMap Territory;
        public static Arena Arena;
        public static MatchManager Match;
        public static WaterBoltSystem Bolts;
        public static BalloonSystem Balloons;
        /// <summary>True for headless simulations: skips effects and audio.</summary>
        public static bool Headless;

        // Developer switches.
        public static bool UnlimitedWater, NoSoak, FreezeAi, ShowAi, ShowHitRegions;

        public static void Credit(Participant p, PaintResult r)
        {
            if (p != null) { p.Stats.cellsClaimed += r.claimed; p.Stats.cellsStolen += r.stolen; }
        }

        /// <summary>True when nothing solid stands between two points.</summary>
        public static bool Clear(Vector3 a, Vector3 b, int mask = Layers.SolidMask) { return !Physics.Linecast(a, b, mask, QueryTriggerInteraction.Ignore); }
    }

    /// <summary>Anything besides characters that reacts to water: barrels, barricades, toys.</summary>
    public interface IWaterTarget
    {
        /// <summary>Returns true if water of this team flies straight through.</summary>
        bool PassThrough(int team);
        void OnWater(Participant attacker, int team, float soak, Vector3 point, Vector3 velocity);
    }
}
