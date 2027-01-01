using UnityEngine;

namespace SplashClash
{
    /// <summary>
    /// Splashes on bodies. They start at the exact point of contact and leave along the surface, so a hit looks different from
    /// water that lands on the ground next to somebody. Volume follows the hit tier and how wet the victim already is.
    /// </summary>
    public sealed partial class FxManager
    {
        /// <summary>A fan of drops around the surface normal, leaning along the incoming direction.</summary>
        void Fan(Vector3 p, Vector3 n, Vector3 dir, Color c, int count, float speed, float size, float life)
        {
            Vector3 side = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(side, n);
            Vector3 glance = Vector3.ProjectOnPlane(dir, n) * 0.5f;
            count = N(count);
            for (int i = 0; i < count; i++)
            {
                float a = (i + Random.value * 0.7f) / count * Mathf.PI * 2f;
                Vector3 r = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                Vector3 v = (r * Random.Range(0.65f, 1.1f) + n * Random.Range(0.25f, 0.7f) + glance + Vector3.up * 0.25f) * speed * Random.Range(0.6f, 1.15f);
                E(_drops, p + r * 0.06f + n * 0.04f, v, size * Random.Range(0.6f, 1.35f), life * Random.Range(0.7f, 1.2f), Mix(c));
            }
        }

        public static void BodyHit(in HitReport r, float soak)
        {
            if (Off) return;
            var fx = s_i;
            Color c = r.attacker != null ? Palette.Team[r.attacker.Team] : Palette.Water, pale = Color.Lerp(c, Color.white, 0.55f);
            Vector3 p = r.point, n = r.normal.sqrMagnitude > 0.01f ? r.normal.normalized : Vector3.up, d = r.velocity.sqrMagnitude > 0.01f ? r.velocity.normalized : -n;
            // Drenched clothes throw off more water.
            float wet = 1f + soak * 0.9f;
            bool mine = r.attacker != null && r.attacker.IsHuman || r.victim.IsHuman;
            // Everything starts exactly where the water touched the body, a little towards the viewer so the body cannot hide it.
            var cam = Camera.main; Vector3 eye = cam ? (cam.transform.position - p).normalized : n, at = p + n * 0.05f + eye * 0.14f;
            switch (r.kind)
            {
                case HitKind.Stream:
                {
                    // Short overlapping crowns: a steady jet reads as one boiling splash that swells while it stays on target.
                    float h = 1f + r.heat * 1.3f;
                    fx.Crown(at, (r.soak > 4f ? 0.85f : 0.66f) * (1f + 0.45f * r.heat), 0.26f, r.heat > 0.5f && Random.value < 0.5f ? Color.white : c);
                    fx.Fan(p, n, d, pale, Mathf.RoundToInt(10f * h * Mathf.Min(1.5f, wet)), 3f + r.heat * 1.8f, 0.045f + 0.02f * r.heat, 0.38f);
                    E(fx._puffs, at, n * 0.9f, 0.4f + 0.45f * r.heat, 0.2f, Color.white.Alpha(0.4f));
                    if (r.heat > 0.35f && Random.value < 0.5f) E(fx._drops, p + n * 0.1f, (Vector3.up * 1.6f + n + Random.insideUnitSphere * 0.5f) * (1.3f + r.heat * 1.7f), 0.07f, 0.46f, Color.white);
                    AudioManager.Play(Sfx.StreamHit, p, (mine ? 0.7f : 0.22f) * (0.75f + 0.5f * r.heat), 0.92f + r.heat * 0.4f);
                    return;
                }
                case HitKind.Splash:
                {
                    // Caught by the spray, not by the balloon: a low soft wash against the body without flash or stars.
                    int k = 1 + (int)r.size;
                    fx.Crown(at - Vector3.up * 0.25f, 0.9f + 0.22f * k, 0.36f, Color.white);
                    fx.Fan(p, n, d, pale, Mathf.RoundToInt((9f + 4f * k) * wet), 2.4f + 0.35f * k, 0.06f + 0.01f * k, 0.42f);
                    AudioManager.Play(Sfx.SplashHit, p, mine ? 0.7f : 0.3f, 1.2f - 0.1f * k);
                    return;
                }
                case HitKind.Blast:
                    fx.Crown(at, 2.1f, 0.4f, c);
                    fx.Fan(p, n, d, c, Mathf.RoundToInt(28f * wet), 5.2f, 0.08f, 0.5f);
                    AudioManager.Play(Sfx.DirectHit, p, mine ? 0.9f : 0.5f, 0.95f);
                    return;
                case HitKind.Slug:
                {
                    bool strong = r.tier == HitTier.Power; float s = strong ? 1.5f : Mathf.Lerp(0.8f, 1.15f, r.soak / 20f);
                    E(fx._flash, at, Vector3.zero, strong ? 1f : 0.55f, 0.08f, Color.white);
                    fx.Crown(at, 1.75f * s, 0.34f + 0.08f * s, c); fx.Crown(at + n * 0.15f, 1.05f * s, 0.24f, Color.white);
                    fx.Fan(p, n, d, c, Mathf.RoundToInt(26f * wet), 4.6f, 0.08f, 0.5f);
                    // Water that shoots on past the body.
                    fx.Fan(p, -d, d, pale, 12, 3.4f, 0.065f, 0.42f);
                    if (strong) fx.Stars(p, 8);
                    AudioManager.Play(strong ? Sfx.PowerHit : Sfx.DirectHit, p, mine ? 0.95f : 0.55f, strong ? 1.15f : 1.1f);
                    return;
                }
                default:
                {
                    int s = (int)r.size; float big = 1f + 0.55f * s;
                    E(fx._flash, at, Vector3.zero, 0.6f * big, 0.09f, Color.white);
                    // Small 1.5 m, medium 2.4 m, large 4 m, XXL 6.5 m.
                    float crown = new[] { 1.5f, 2.4f, 4f, 6.5f }[s];
                    fx.Crown(at, crown, 0.36f + 0.1f * s, c); fx.Crown(at + n * 0.2f, crown * 0.6f, 0.26f + 0.07f * s, Color.white);
                    fx.Fan(p, n, d, c, Mathf.RoundToInt((22f + 15f * s) * wet), 3.8f + 1.5f * s, 0.07f + 0.032f * s, 0.45f + 0.12f * s);
                    fx.Fan(p, n, d, pale, 9 + 7 * s, 2f + 0.8f * s, 0.09f + 0.035f * s, 0.5f + 0.1f * s);
                    if (s >= 1) for (int i = 0; i < N(3 * s); i++) E(fx._puffs, p + Random.insideUnitSphere * 0.25f, (n + Random.insideUnitSphere) * (1.2f + 0.5f * s), 0.8f + 0.5f * s, 0.4f, pale.Alpha(0.4f));
                    if (r.tier == HitTier.Power)
                    {
                        fx.Stars(p, 7 + 4 * s);
                        E(fx._rings, r.victim.Position + Vector3.up * 0.08f, Vector3.zero, 2.6f + 1.8f * s, 0.35f, Color.white.Alpha(0.9f));
                    }
                    if (s >= 2)
                    {
                        // Water shoots up through the splash; the XXL swallows its victim in a second dome.
                        if (s == 3) fx.AddDome(p, 1.9f, 0.42f, Clear(c));
                        fx.Crown(p + Vector3.up * (0.5f * s), crown * 0.7f, 0.5f + 0.1f * s, Color.white);
                        for (int i = 0; i < N(s == 3 ? 30 : 12); i++) E(fx._drops, p + Random.insideUnitSphere * 0.4f, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(5f, 8f) * (s == 3 ? 1.7f : 1f), Random.Range(-1.6f, 1.6f)), Random.Range(0.08f, 0.16f) * (s == 3 ? 1.35f : 1f), Random.Range(0.8f, 1.25f), Mix(c));
                    }
                    if (r.region == HitRegion.Head) AudioManager.Play(Sfx.Bonk, p, 0.9f, 1.25f - 0.15f * s);
                    AudioManager.Play(r.tier == HitTier.Power ? Sfx.PowerHit : Sfx.DirectHit, p, mine ? 1f : 0.65f, 1.18f - 0.13f * s);
                    return;
                }
            }
        }

        void Stars(Vector3 p, int n) { for (int i = 0; i < N(n); i++) E(_stars, p, (Random.onUnitSphere + Vector3.up * 0.3f) * Random.Range(3f, 6f), 0.26f, 0.5f, i % 2 == 0 ? Palette.Sunny : Color.white, 400f); }

        public static void KnockoutSplash(Vector3 p, Color c)
        {
            if (Off) return;
            Burst(BalloonSize.Large, p, Vector3.up, c);
            for (int i = 0; i < N(24); i++) E(s_i._drops, p, new Vector3(Random.Range(-2.4f, 2.4f), Random.Range(6f, 10f), Random.Range(-2.4f, 2.4f)), Random.Range(0.12f, 0.26f), 1f, Mix(c));
            s_i.Stars(p, 14);
        }

        /// <summary>What leaves the nozzle besides the shot itself. Each kind of gun spits in its own way; power 0..1.</summary>
        public static void Muzzle(Vector3 p, Vector3 dir, int team, WaterStyle style, float power)
        {
            if (Off) return;
            Color c = Palette.Team[team], mist = Color.Lerp(Palette.Water, Color.white, 0.5f).Alpha(0.4f);
            switch (style)
            {
                case WaterStyle.Stream:
                    // Steady hose: a little spill under the nozzle, no flash.
                    if (Random.value < 0.6f) E(s_i._drops, p, dir * 1.6f + Random.insideUnitSphere * 0.7f, Random.Range(0.035f, 0.06f), 0.32f, Mix(c));
                    E(s_i._puffs, p + dir * 0.06f, dir * 1.6f, 0.14f + 0.2f * power, 0.13f, mist);
                    return;
                case WaterStyle.Dart: case WaterStyle.Pellet:
                    s_i.Crown(p + dir * 0.05f, style == WaterStyle.Dart ? 0.3f : 0.22f, 0.13f, c);
                    for (int i = 0; i < 2; i++) E(s_i._drops, p, (dir + Random.insideUnitSphere * 0.3f) * Random.Range(2f, 5f), Random.Range(0.03f, 0.05f), 0.2f, Mix(c));
                    return;
                case WaterStyle.Sheet:
                    s_i.Crown(p + dir * 0.3f, 0.6f, 0.16f, c);
                    for (int i = 0; i < N(18); i++) { Vector3 o = Quaternion.AngleAxis(Random.Range(-34f, 34f), Vector3.up) * dir; E(s_i._drops, p + o * 0.2f, o * Random.Range(4f, 9f) + Vector3.up * Random.Range(-0.5f, 1.8f), Random.Range(0.06f, 0.14f), 0.4f, Mix(c)); }
                    break;
                default:
                    // Pressure shots: a ring of spray at the nozzle and a jet of mist.
                    s_i.Crown(p + dir * 0.1f, 0.4f + 0.7f * power, 0.18f + 0.08f * power, c);
                    Vector3 side = Vector3.Cross(dir, Vector3.up).normalized, up = Vector3.Cross(side, dir); int n = N(4f + 12f * power);
                    for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; E(s_i._drops, p, (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * (1.2f + 1.6f * power) + dir * Random.Range(1.5f, 4f), 0.04f + 0.05f * power, 0.24f, Mix(c)); }
                    break;
            }
            for (int i = 0; i < N(1f + 3f * power); i++) E(s_i._puffs, p + dir * 0.1f, (dir + Random.insideUnitSphere * 0.25f) * (1.5f + 2.5f * power), 0.25f + 0.6f * power, 0.18f + 0.14f * power, mist);
        }

        public static void ShakeDrops(Vector3 p, Color c)
        {
            if (Off) return;
            for (int i = 0; i < N(3); i++) { Vector2 o = Random.insideUnitCircle.normalized; E(s_i._drops, p + new Vector3(o.x * 0.25f, Random.Range(-0.2f, 0.45f), o.y * 0.25f), new Vector3(o.x * 4f, Random.Range(0.5f, 2.2f), o.y * 4f), Random.Range(0.05f, 0.09f), 0.4f, c); }
        }

        /// <summary>Sparkle on the ground, used by the moving ring of King of the Splash.</summary>
        public static void Sparkle(Vector3 p, Color c) { if (!Off) E(s_i._drops, p, Vector3.up * Random.Range(2.5f, 5f), Random.Range(0.08f, 0.14f), 0.55f, c); }
    }
}
