using UnityEngine;

namespace SplashClash
{
    public enum BalloonSize { Small, Medium, Large, XXL }

    /// <summary>Everything that makes one balloon size play and feel different.</summary>
    [CreateAssetMenu(menuName = "Splash Clash/Balloon")]
    public sealed class BalloonDefinition : ScriptableObject
    {
        public BalloonSize size;
        public string displayName = "Balloon";

        [Header("Flight")]
        [Tooltip("Game-tuned mass, used for impact strength.")] public float mass = 1f;
        public float minLaunchSpeed = 12f;
        public float maxLaunchSpeed = 26f;
        [Tooltip("Share of the speed range used by a quick, uncharged throw.")][Range(0, 1)] public float quickThrowCharge = 0.45f;
        public float chargeTime = 0.8f;
        [Tooltip("Heavier balloons drop faster and arc more.")] public float gravityScale = 1.2f;
        public float visualRadius = 0.17f;

        [Header("Cost")]
        public float waterCost = 10f;
        public float throwInterval = 0.7f;
        [Tooltip("Time between pressing throw and the balloon leaving the hand.")] public float windup = 0.12f;

        [Header("Splash")]
        public float splashRadius = 2f;
        [Range(0, 1)] public float coverageStrength = 1f;
        public int satellites = 4;
        public float soakDirect = 34f;
        public float soakSplash = 18f;

        [Header("Impact")]
        [Tooltip("Scales the physical shove given to a ragdoll.")] public float impactImpulse = 1f;
        [Tooltip("Scales the reaction score of direct hits.")] public float reactionModifier = 1f;
        [Tooltip("Extra head-hit multiplier on top of the general one.")] public float headshotModifier = 1f;
        [Tooltip("Reaction score at the centre of a near miss.")] public float splashReaction = 6f;
    }
}
