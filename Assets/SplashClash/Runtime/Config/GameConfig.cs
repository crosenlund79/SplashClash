using UnityEngine;

namespace SplashClash
{
    /// <summary>Root configuration, loaded from Resources/Config/GameConfig.</summary>
    [CreateAssetMenu(menuName = "Splash Clash/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        public MatchConfig match;
        public ImpactConfig impact;
        public ClassDefinition[] classes;
        public BalloonDefinition[] balloons;
        public AiDifficulty[] difficulties;
        [Tooltip("Class line-up per team: slot 0..3.")] public ClassId[] teamLineup = { ClassId.Sprayer, ClassId.Bomber, ClassId.Defender, ClassId.Sprayer };

        static GameConfig s_active;

        /// <summary>A runtime copy, so developer-menu tweaks never write back into the assets.</summary>
        public static GameConfig Active
        {
            get
            {
                if (s_active == null) s_active = Load();
                return s_active;
            }
        }

        static GameConfig Load()
        {
            var c = Instantiate(Resources.Load<GameConfig>("Config/GameConfig"));
            c.match = Instantiate(c.match);
            c.impact = Instantiate(c.impact);
            for (int i = 0; i < c.classes.Length; i++) c.classes[i] = Instantiate(c.classes[i]);
            for (int i = 0; i < c.balloons.Length; i++) c.balloons[i] = Instantiate(c.balloons[i]);
            for (int i = 0; i < c.difficulties.Length; i++) c.difficulties[i] = Instantiate(c.difficulties[i]);
            return c;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_active = null; }

        public ClassDefinition Class(ClassId id) { foreach (var c in classes) if (c.id == id) return c; return classes[0]; }
        public BalloonDefinition Balloon(BalloonSize s) { return balloons[(int)s]; }
    }
}
