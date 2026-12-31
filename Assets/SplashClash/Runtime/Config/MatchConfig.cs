using SplashClash.Territory;
using UnityEngine;

namespace SplashClash
{
    [CreateAssetMenu(menuName = "Splash Clash/Match Config")]
    public sealed class MatchConfig : ScriptableObject
    {
        public int teamCount = 3;
        public int playersPerTeam = 4;
        public float matchSeconds = 240f;
        public float countdownSeconds = 3f;
        public float finalCountdownSeconds = 10f;

        [Header("Soaking")]
        public float respawnSeconds = 4f;
        public float spawnProtectionSeconds = 2.5f;
        public float soakDryDelay = 4f;
        public float soakDryPerSecond = 12f;
        public float knockoutSplashRadius = 2.4f;

        [Header("Water")]
        public float stationRefillPerSecond = 65f;
        public float spawnRefillPerSecond = 90f;
        public float poolRefillPerSecond = 22f;
        [Tooltip("A nearly dry tank slowly recovers up to this share, so nobody is ever helpless.")] public float trickleShare = 0.3f;
        public float tricklePerSecond = 5f;

        [Header("Sprinkler")]
        public float sprinklerDuration = 8f;
        public float sprinklerCooldown = 22f;
        public float sprinklerRadius = 6.5f;
        public float sprinklerHoldTime = 0.6f;
        public float sprinklerFirstDelay = 15f;

        [Header("Splash barrels")]
        public float barrelRadius = 3.2f;
        public float barrelRegenerate = 25f;
        public float barrelSoak = 30f;
        public float barrelDurability = 18f;
        public float barrelReactionMass = 3f;
        public float barrelReactionSpeed = 13f;

        public TerritorySettings territory = new TerritorySettings();
    }
}
