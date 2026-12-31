using UnityEngine;

namespace SplashClash.Territory
{
    /// <summary>Marks a collider whose upward-facing area can be claimed. Stacked surfaces go on different layers.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class PaintableSurface : MonoBehaviour
    {
        public int layer;
        [Tooltip("Surfaces steeper than this are never paintable.")]
        public float minNormalY = 0.6f;
    }
}
