using UnityEngine;

namespace SplashClash
{
    public static class Layers
    {
        public const int Arena = 6, Character = 7, Hitbox = 8, Ragdoll = 9, Barricade = 10, Prop = 11, Bounds = 12, Bush = 13;
        public const int ArenaMask = 1 << Arena, HitboxMask = 1 << Hitbox, BarricadeMask = 1 << Barricade, PropMask = 1 << Prop, RagdollMask = 1 << Ragdoll;
        /// <summary>Things that stop characters and line of sight.</summary>
        public const int SolidMask = ArenaMask | BarricadeMask | PropMask;
        /// <summary>Things water can hit.</summary>
        public const int WaterMask = SolidMask | HitboxMask | RagdollMask;

        /// <summary>What stops a bot from seeing somebody: solid things and bushes. Water and people pass through bushes.</summary>
        public const int SightMask = SolidMask | (1 << Bush);

        public static void ConfigureCollisions(ImpactConfig impact)
        {
            for (int l = 0; l < 32; l++) Physics.IgnoreLayerCollision(Bush, l, true);
            for (int l = Arena; l <= Prop; l++)
            {
                Physics.IgnoreLayerCollision(Hitbox, l, true);
                Physics.IgnoreLayerCollision(Ragdoll, l, (impact.ragdollCollidesWith.value & (1 << l)) == 0);
            }
            Physics.IgnoreLayerCollision(Hitbox, 0, true);
            Physics.IgnoreLayerCollision(Character, Character, true);
        }
    }
}
