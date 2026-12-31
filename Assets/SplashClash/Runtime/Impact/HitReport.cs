using UnityEngine;

namespace SplashClash
{
    /// <summary>What touched the character.</summary>
    public enum HitKind { Stream, Splash, Slug, Blast, Balloon }

    /// <summary>How the hit reads to the players: every tier has its own marker, splash and sound.</summary>
    public enum HitTier { Light, Indirect, Direct, Power }

    /// <summary>One registered hit. It is raised only after the victim really took water, so feedback never guesses.</summary>
    public struct HitReport
    {
        public Participant attacker, victim;
        public Vector3 point, normal, velocity;
        public HitKind kind;
        public HitTier tier;
        public BalloonSize size;
        public HitRegion region;
        public ReactionLevel level;
        public bool tripped, knockout;
        public float soak;
        /// <summary>0..1, rises while a stream stays on the same character.</summary>
        public float heat;

        public static HitTier TierOf(HitKind kind, HitRegion region, BalloonSize size, ReactionLevel level)
        {
            if (kind == HitKind.Stream) return HitTier.Light;
            if (kind == HitKind.Splash) return level >= ReactionLevel.Knockdown ? HitTier.Direct : HitTier.Indirect;
            if (level >= ReactionLevel.Knockdown || (kind == HitKind.Balloon && (region == HitRegion.Head || size >= BalloonSize.Large))) return HitTier.Power;
            return HitTier.Direct;
        }
    }
}
