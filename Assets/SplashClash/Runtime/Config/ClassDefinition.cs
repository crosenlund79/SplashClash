using System;
using UnityEngine;

namespace SplashClash
{
    public enum ClassId { Sprayer, Bomber, Defender }

    [Serializable]
    public sealed class WeaponStats
    {
        public float waterCost = 1f;
        public float interval = 0.1f;
        public int projectiles = 1;
        public float speed = 24f;
        public float gravityScale = 1f;
        [Tooltip("Total horizontal fan angle in degrees.")] public float spread = 3f;
        public float lifetime = 1.5f;
        public float paintRadius = 0.7f;
        [Range(0, 1)] public float paintStrength = 1f;
        [Tooltip("Radius of the drips laid under the water in flight (0 = none).")] public float dripRadius = 0.4f;
        public float dripSpacing = 1f;
        public float soak = 3f;
        public float knockback = 0.5f;
        [Tooltip("Mass fed to the impact resolver; 0 means the hit never causes more than a flinch.")] public float impactMass;
        [Range(0, 4)] public int maxReaction = 1;
        [Tooltip("Reach of area effects such as the pressure blast.")] public float range = 5f;
    }

    [Serializable]
    public sealed class AbilityStats
    {
        public string displayName = "Ability";
        public string description = "";
        public float cooldown = 18f;
        public float duration = 5f;
        public float spreadMultiplier = 1f;
        public float rateMultiplier = 1f;
        public float paintMultiplier = 1f;
        public float waterMultiplier = 1f;
        public int count = 1;
        [Tooltip("Soak the barricade takes before it deflates.")] public float durability = 100f;
    }

    [CreateAssetMenu(menuName = "Splash Clash/Class")]
    public sealed class ClassDefinition : ScriptableObject
    {
        public ClassId id;
        public string displayName;
        public string role;
        [TextArea] public string summary;
        [Tooltip("1-5 bars on the class card.")][Range(1, 5)] public int ratingCoverage = 3, ratingImpact = 3, ratingRange = 3, ratingToughness = 3;

        [Header("Movement")]
        public float moveSpeed = 6f;
        public float sprintMultiplier = 1.35f;
        public float acceleration = 55f;
        public float airControl = 0.45f;
        public float jumpSpeed = 8f;
        [Tooltip("Speed multiplier while firing the primary.")] public float firingSlow = 0.85f;

        [Header("Capacity")]
        public float waterCapacity = 100f;
        public float soakCapacity = 100f;
        [Tooltip("Divides incoming reaction scores. Above 1 = harder to topple.")] public float impactResistance = 1f;

        [Header("Equipment")]
        public WeaponStats primary = new WeaponStats();
        public WeaponStats secondary = new WeaponStats();
        public AbilityStats ability = new AbilityStats();
    }
}
