using UnityEngine;

namespace SplashClash
{
    /// <summary>All thresholds and multipliers of the slapstick impact model. Editable live from the F1 menu.</summary>
    [CreateAssetMenu(menuName = "Splash Clash/Impact Config")]
    public sealed class ImpactConfig : ScriptableObject
    {
        [Header("Score = mass^exponent * closing speed * modifiers")]
        public float massExponent = 0.6f;
        [Header("Reaction thresholds")]
        public float flinch = 4f;
        public float stagger = 14f;
        public float knockdown = 23f;
        public float ragdoll = 31f;

        [Header("Hit regions")]
        public float head = 1.7f;
        public float torso = 1f;
        public float arms = 0.7f;
        public float legs = 0.85f;
        [Tooltip("Leg hits at or above this score trip a running target.")] public float tripScore = 12f;
        public float tripMinSpeed = 4.5f;

        [Header("Contact and state")]
        [Tooltip("Multiplier of a hit that barely grazes; square hits get 1.")] public float glancing = 0.35f;
        public float airborne = 1.3f;
        public float sprinting = 1.1f;

        [Header("Shove")]
        public float impulsePerScore = 0.23f;
        public float upwardBias = 0.45f;
        public float maxLaunchSpeed = 15f;
        [Range(0, 1)] public float inheritedMomentum = 0.9f;
        public float spin = 7f;

        [Header("Durations")]
        public float staggerTime = 0.55f;
        public float knockdownMinTime = 0.65f;
        public float ragdollMinTime = 1.15f;
        public float ragdollMaxTime = 3f;
        [Tooltip("Below this speed a ragdoll counts as settled.")] public float settleSpeed = 0.7f;
        public float recoveryTime = 0.6f;

        [Header("Fairness")]
        [Tooltip("After standing up, hits cannot cause more than a flinch for this long.")] public float recoveryProtection = 2.2f;
        [Tooltip("Each knockdown raises all thresholds by this share for a while.")] public float fatiguePerFall = 0.25f;
        public float fatigueDecayTime = 14f;
        public float staggerCooldown = 1.1f;

        [Header("Bowling")]
        [Tooltip("A ragdoll faster than this staggers whoever it bumps into.")] public float bowlingSpeed = 6f;
        public float bowlingTripSpeed = 9f;

        [Header("Ragdoll physics")]
        public LayerMask ragdollCollidesWith = (1 << Layers.Arena) | (1 << Layers.Prop) | (1 << Layers.Barricade) | (1 << Layers.Ragdoll) | (1 << Layers.Character);
        public int maxSimultaneousRagdolls = 8;
    }
}
