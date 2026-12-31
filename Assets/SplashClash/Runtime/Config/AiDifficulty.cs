using UnityEngine;

namespace SplashClash
{
    /// <summary>Skill only: bots always use the same equipment numbers as the player.</summary>
    [CreateAssetMenu(menuName = "Splash Clash/AI Difficulty")]
    public sealed class AiDifficulty : ScriptableObject
    {
        public string displayName = "Normal";
        [Tooltip("Aim wander in degrees.")] public float aimError = 5f;
        [Tooltip("How well moving targets are led (0..1).")] [Range(0, 1)] public float leadAccuracy = 0.7f;
        public float turnSpeed = 260f;
        public float reactionTime = 0.4f;
        public float decisionInterval = 0.8f;
        [Tooltip("Candidates considered when picking ground to paint; more = smarter routes.")] public int paintCandidates = 14;
        public float sightRange = 20f;
        [Range(0, 1)] public float aggression = 0.5f;
        [Range(0, 1)] public float headshotIntent = 0.25f;
        [Range(0, 1)] public float chargedThrowChance = 0.45f;
        [Range(0, 1)] public float abilityUse = 0.7f;
    }
}
