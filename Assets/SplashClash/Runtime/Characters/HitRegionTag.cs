using UnityEngine;

namespace SplashClash
{
    /// <summary>Links a body-part collider to its owner. The same colliders serve as hitboxes and as the ragdoll.</summary>
    public sealed class HitRegionTag : MonoBehaviour
    {
        public Participant owner;
        public HitRegion region;
        public Rigidbody body;
    }
}
