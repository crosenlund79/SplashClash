using UnityEngine;

namespace SplashClash
{
    /// <summary>Shared water tap. Works for everyone, but slower while two teams stand at it.</summary>
    public sealed class RefillStation : MonoBehaviour
    {
        public float Range = 2.3f;
        public bool Contested { get; private set; }
        public Transform Bobber;
        float _t;

        void Update()
        {
            _t += Time.deltaTime;
            if (Bobber) { Bobber.localPosition = new Vector3(0f, 2.75f + Mathf.Sin(_t * 2f) * 0.1f, 0f); Bobber.localRotation = Quaternion.Euler(0f, _t * 50f, 0f); }
            if (World.Match == null) return;
            int mask = 0;
            foreach (var p in World.Match.Participants) if (p.InPlay && (p.Position - transform.position).sqrMagnitude < Range * Range) mask |= 1 << p.Team;
            Contested = (mask & (mask - 1)) != 0;
        }
    }
}
