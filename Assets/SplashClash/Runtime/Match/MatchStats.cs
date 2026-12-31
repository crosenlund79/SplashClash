namespace SplashClash
{
    public sealed class MatchStats
    {
        public int cellsClaimed, cellsStolen, knockouts, timesSoaked, headshots, knockdowns, ragdolls, timesFlattened, shots, balloonHits, refills, sprinklers, barrels, abilities;
        public float longestHit;
        public readonly int[] throwsBySize = new int[4];
    }
}
