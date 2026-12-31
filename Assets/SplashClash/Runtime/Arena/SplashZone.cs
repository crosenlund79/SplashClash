using UnityEngine;

namespace SplashClash
{
    /// <summary>The ring of King of the Splash. The side with the most players inside scores, a tie scores for nobody; it moves on a fixed clock and announces the next stop.</summary>
    public sealed class SplashZone : MonoBehaviour
    {
        public const float Stay = 40f, Notice = 6f;
        public Vector3 Center { get; private set; }
        public float Radius { get; private set; }
        /// <summary>Side that scores right now, or -1.</summary>
        public int Holder { get; private set; } = -1;
        public bool Contested { get; private set; }
        public float TimeLeft { get; private set; }
        public Vector3 Next { get; private set; }
        readonly int[] _inside = new int[Teams.Max]; int _index, _next, _shown = -2; float _gain, _spark; Transform _visual; Material _ring, _dome; GameObject _marker;

        public static SplashZone Create(Transform parent)
        {
            var z = new GameObject("Splash zone").AddComponent<SplashZone>(); z.transform.SetParent(parent, false);
            z._visual = new GameObject("Visual").transform; z._visual.SetParent(z.transform, false);
            z._ring = MaterialLibrary.NewToy(); z._dome = MaterialLibrary.NewBubble();
            var k = new MeshKit().Torus(new Vector3(0f, 0.1f, 0f), 1f, 0.035f, Color.white, 0.9f, Pattern.Stripes, null, 0f, 360f, 64, 24f);
            for (int i = 0; i < 6; i++) { var q = Quaternion.Euler(0f, i * 60f, 0f); k.Ball(q * new Vector3(0f, 0.12f, 1f), new Vector3(0.12f, 0.14f, 0.12f), Color.white, 0.9f, Pattern.Plain, null, 10); }
            k.Spawn("Ring", z._visual, z._ring, false);
            // Only the lower part of the dome shows: a low curtain of water that hides nobody.
            new MeshKit().Lathe(Vector3.zero, new[] { new Vector2(1f, 0f), new Vector2(1f, 0.16f), new Vector2(0.99f, 0.32f) }, Color.white, 0f, Pattern.Plain, null, 48, true).Spawn("Curtain", z._visual, z._dome, false);
            z._marker = new GameObject("Marker"); z._marker.transform.SetParent(z.transform, false);
            var crown = new MeshKit().Lathe(Vector3.zero, new[] { new Vector2(0.5f, 0f), new Vector2(0.56f, 0.34f), new Vector2(0.5f, 0.34f), new Vector2(0.44f, 0.06f), new Vector2(0f, 0.05f) }, Color.white, 0.9f, Pattern.Plain, null, 22);
            for (int i = 0; i < 6; i++) { var q = Quaternion.Euler(0f, i * 60f, 0f); crown.Lathe(q * new Vector3(0f, 0.3f, 0.52f), new[] { new Vector2(0.17f, 0f), new Vector2(0f, 0.4f) }, Color.white, 0.9f, Pattern.Plain, null, 8).Ball(q * new Vector3(0f, 0.72f, 0.52f), Vector3.one * 0.14f, Color.white, 1f, Pattern.Plain, null, 8); }
            crown.Spawn("Crown", z._marker.transform, z._ring, false);
            return z;
        }

        public void Begin()
        {
            _index = 0; _next = Pick(); Holder = -1; Contested = false; TimeLeft = Stay; Place();
        }

        int Pick() { var l = World.Arena.Zones; if (l.Count < 2) return 0; int n = _index; while (n == _index || (l[n].position - l[_index].position).sqrMagnitude < 36f) n = Random.Range(0, l.Count); return n; }

        void Place()
        {
            var a = World.Arena.Zones[_index]; Center = a.position; Radius = a.radius; Next = World.Arena.Zones[_next].position; _shown = -2;
            _visual.position = Center; _visual.localScale = Vector3.one * Radius;
        }

        public bool Inside(Participant p) { Vector3 d = p.Position - Center; return p.InPlay && Mathf.Abs(d.y) < 1.7f && d.x * d.x + d.z * d.z < Radius * Radius; }

        void Update()
        {
            var m = World.Match; if (m == null || m.Setup.mode != GameMode.KingOfTheSplash) return;
            float dt = Time.deltaTime;
            if (m.Phase == MatchPhase.Playing) Score(m, dt);
            int state = Contested ? -3 : Holder;
            Color c = Contested ? Palette.White : Holder >= 0 ? Palette.Team[Holder] : Palette.Sunny;
            if (state != _shown) { _shown = state; _ring.SetColor("_Tint", c); _ring.SetFloat("_Emission", 0.25f); _dome.SetColor("_Color", c.Alpha(0.5f)); _dome.SetFloat("_Fill", 0.16f); }
            _marker.transform.SetPositionAndRotation(Center + Vector3.up * (4.4f + Mathf.Sin(Time.time * 2f) * 0.15f), Quaternion.Euler(0f, Time.time * 50f, 0f));
            _spark -= dt;
            if (_spark <= 0f) { _spark = 0.05f; Vector2 o = Random.insideUnitCircle.normalized * Radius; FxManager.Sparkle(Center + new Vector3(o.x, 0.1f, o.y), c); if (TimeLeft < Notice) { o = Random.insideUnitCircle * 2.5f; FxManager.Sparkle(Next + new Vector3(o.x, 0.1f, o.y), Palette.Sunny); } }
        }

        void Score(MatchManager m, float dt)
        {
            int holder = -1; bool contested = false;
            System.Array.Clear(_inside, 0, _inside.Length);
            foreach (var p in m.Participants) if (Inside(p)) _inside[p.Team]++;
            int most = 0; for (int t = 0; t < _inside.Length; t++) if (_inside[t] > most) { most = _inside[t]; holder = t; contested = false; } else if (most > 0 && _inside[t] == most) contested = true;
            if (contested) holder = -1;
            if (holder != Holder && holder >= 0) { AudioManager.Play(Sfx.ZoneGain, Center, 0.8f, m.Human != null && m.Human.Team == holder ? 1.15f : 0.85f); FxManager.Ring(Center + Vector3.up * 0.2f, Radius, Palette.Team[holder]); }
            Holder = holder; Contested = contested;
            if (holder >= 0)
            {
                m.AddScore(holder, dt); _gain += dt;
                foreach (var p in m.Participants) if (p.Team == holder && Inside(p)) p.Stats.zoneSeconds += dt;
            }
            float before = TimeLeft; TimeLeft -= dt;
            if (before > Notice && TimeLeft <= Notice && GameEvents.Announce != null) GameEvents.Announce("THE RING MOVES SOON", -1);
            if (TimeLeft > 0f) return;
            _index = _next; _next = Pick(); TimeLeft = Stay; Place();
            AudioManager.PlayUi(Sfx.ZoneMove, 0.8f); FxManager.Ring(Center + Vector3.up * 0.2f, Radius, Palette.Sunny);
            if (GameEvents.Announce != null) GameEvents.Announce("NEW RING!", -1);
        }

        void OnDestroy() { if (_ring) Destroy(_ring); if (_dome) Destroy(_dome); }
    }
}
