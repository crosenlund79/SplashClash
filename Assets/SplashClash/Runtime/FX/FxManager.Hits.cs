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
            switch (r.kind)
            {
                case HitKind.Stream:
                {
                    float h = 1f + r.heat * 1.3f;
                    fx.Fan(p, n, d, pale, Mathf.RoundToInt(5f * h * Mathf.Min(1.5f, wet)), 2.6f + r.heat * 1.6f, 0.07f + 0.035f * r.heat, 0.34f);
                    E(fx._puffs, p + n * 0.1f, n * 0.9f, 0.34f + 0.35f * r.heat, 0.2f, Color.white.Alpha(0.55f));
                    // A steady stream builds a visible bell of water around the contact point.
                    if (r.heat > 0.35f && Random.value < 0.4f) E(fx._drops, p + n * 0.1f, (Vector3.up * 1.6f + n) * (1.2f + r.heat * 1.6f), 0.15f, 0.42f, Color.white);
                    AudioManager.Play(Sfx.StreamHit, p, (mine ? 0.55f : 0.22f) * (0.7f + 0.5f * r.heat), 0.92f + r.heat * 0.4f);
                    return;
                }
                case HitKind.Splash:
                {
                    int k = 1 + (int)r.size;
                    fx.Fan(p, n, d, pale, Mathf.RoundToInt((6f + 3f * k) * wet), 2.4f + 0.35f * k, 0.09f + 0.015f * k, 0.42f);
                    AudioManager.Play(Sfx.SplashHit, p, mine ? 0.6f : 0.3f, 1.2f - 0.1f * k);
                    return;
                }
                case HitKind.Blast:
                    fx.Fan(p, n, d, c, Mathf.RoundToInt(18f * wet), 5.2f, 0.13f, 0.5f);
                    AudioManager.Play(Sfx.DirectHit, p, mine ? 0.85f : 0.5f, 0.95f);
                    return;
                case HitKind.Slug:
                    E(fx._flash, p + n * 0.1f, Vector3.zero, r.tier == HitTier.Power ? 1.3f : 0.75f, 0.09f, Color.white);
                    fx.Fan(p, n, d, c, Mathf.RoundToInt(16f * wet), 4.6f, 0.13f, 0.5f);
                    fx.Fan(p, -d, d, pale, 7, 3f, 0.1f, 0.4f);
                    if (r.tier == HitTier.Power) fx.Stars(p, 8);
                    AudioManager.Play(r.tier == HitTier.Power ? Sfx.PowerHit : Sfx.DirectHit, p, mine ? 0.9f : 0.55f, r.tier == HitTier.Power ? 1.15f : 1.1f);
                    return;
                default:
                {
                    int s = (int)r.size; float big = 1f + 0.55f * s;
                    E(fx._flash, p + n * 0.12f, Vector3.zero, 0.8f * big, 0.1f, Color.white);
                    fx.Fan(p, n, d, c, Mathf.RoundToInt((14f + 11f * s) * wet), 3.8f + 1.5f * s, 0.1f + 0.055f * s, 0.45f + 0.12f * s);
                    fx.Fan(p, n, d, pale, 6 + 5 * s, 2f + 0.8f * s, 0.14f + 0.06f * s, 0.5f + 0.1f * s);
                    if (s >= 1) for (int i = 0; i < N(3 * s); i++) E(fx._puffs, p + Random.insideUnitSphere * 0.25f, (n + Random.insideUnitSphere) * (1.2f + 0.5f * s), 0.8f + 0.5f * s, 0.4f, pale.Alpha(0.55f));
                    if (r.tier == HitTier.Power)
                    {
                        fx.Stars(p, 7 + 4 * s);
                        E(fx._rings, r.victim.Position + Vector3.up * 0.08f, Vector3.zero, 2.6f + 1.8f * s, 0.35f, Color.white.Alpha(0.9f));
                    }
                    if (s == 3)
                    {
                        // The XXL swallows its victim: a second dome on the body and a column straight up.
                        fx.AddDome(p, 1.9f, 0.42f, pale);
                        for (int i = 0; i < N(26); i++) E(fx._drops, p + Random.insideUnitSphere * 0.4f, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(8f, 14f), Random.Range(-1.6f, 1.6f)), Random.Range(0.18f, 0.34f), Random.Range(0.9f, 1.3f), Mix(c));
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

        /// <summary>Short jet at the nozzle; power 0..1.</summary>
        public static void Muzzle(Vector3 p, Vector3 dir, Color c, float power)
        {
            if (Off) return;
            int n = N(2f + 9f * power);
            for (int i = 0; i < n; i++) E(s_i._drops, p, (dir + Random.insideUnitSphere * 0.28f) * Random.Range(3f, 6f + 5f * power), Random.Range(0.03f, 0.06f + 0.05f * power), 0.18f, Mix(c));
            E(s_i._puffs, p + dir * 0.08f, dir * (1.5f + 2f * power), 0.22f + 0.6f * power, 0.16f + 0.1f * power, Color.Lerp(c, Color.white, 0.6f).Alpha(0.5f));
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
