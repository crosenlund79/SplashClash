using System;
using UnityEngine;

namespace SplashClash
{
    /// <summary>Loose coupling from simulation to presentation (UI, camera, audio). Gameplay never depends on a listener.</summary>
    public static class GameEvents
    {
        /// <summary>attacker (may be null), victim, result, was a direct balloon hit.</summary>
        public static Action<Participant, Participant, ImpactResult, bool> Impact;
        public static Action<Participant, Participant> Soaked;
        /// <summary>Every registered hit, after soak and reaction were applied.</summary>
        public static Action<HitReport> Hit;
        public static Action<Vector3, float> Shake;
        public static Action<string, int> Announce;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { Impact = null; Soaked = null; Hit = null; Shake = null; Announce = null; }
    }
}
