namespace SplashClash
{
    public sealed class MatchStats
    {
        public int cellsClaimed, cellsStolen, knockouts, timesSoaked, headshots, knockdowns, ragdolls, timesFlattened, shots, balloonHits, refills, sprinklers, barrels, abilities;
        /// <summary>Every bolt and balloon that left the hands, and those that struck an opponent.</summary>
        public int projectiles, projectileHits;
        public float longestHit, soakDealt, soakTaken, zoneSeconds;
        public int streak, bestStreak;
        public readonly int[] throwsBySize = new int[4];
        public float Accuracy { get { return projectiles == 0 ? 0f : (float)projectileHits / projectiles; } }
    }
}
