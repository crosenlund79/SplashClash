using System.Collections.Generic;
using UnityEngine;

namespace SplashClash
{
    public enum HitRegion { Torso, Head, Arms, Legs }
    public enum ReactionLevel { None, Flinch, Stagger, Knockdown, Ragdoll }

    public struct ImpactInput
    {
        public float mass;
        /// <summary>Projectile velocity minus target velocity.</summary>
        public Vector3 closingVelocity;
        public HitRegion region;
        /// <summary>1 = square on the body part, 0 = barely grazing.</summary>
        public float directness;
        public float reactionModifier, headshotModifier, impulseModifier;
        public float targetSpeed;
        public bool airborne, sprinting;
        public float resistance;
        /// <summary>Extra threshold share from recent falls.</summary>
        public float fatigue;
        /// <summary>Highest reaction currently allowed (recovery protection, weapon cap).</summary>
        public ReactionLevel cap;
    }

    public struct ImpactResult
    {
        public ReactionLevel level;
        public float baseScore, score;
        public bool tripped;
        /// <summary>Velocity change for the hit body part's ragdoll or for the standing target.</summary>
        public Vector3 shove;
        public ImpactInput input;
    }

    /// <summary>Pure function from "what hit whom, where and how" to a reaction. Deterministic: never picks reactions at random.</summary>
    public static class ImpactResolver
    {
        public static float RegionModifier(ImpactConfig c, HitRegion r)
        {
            switch (r) { case HitRegion.Head: return c.head; case HitRegion.Arms: return c.arms; case HitRegion.Legs: return c.legs; default: return c.torso; }
        }

        public static ImpactResult Resolve(ImpactConfig c, in ImpactInput i)
        {
            var r = new ImpactResult { input = i };
            float speed = i.closingVelocity.magnitude;
            r.baseScore = Mathf.Pow(Mathf.Max(0.01f, i.mass), c.massExponent) * speed;
            float s = r.baseScore * i.reactionModifier * RegionModifier(c, i.region);
            if (i.region == HitRegion.Head) s *= i.headshotModifier;
            s *= Mathf.Lerp(c.glancing, 1f, i.directness);
            if (i.airborne) s *= c.airborne;
            if (i.sprinting) s *= c.sprinting;
            s /= Mathf.Max(0.1f, i.resistance) * (1f + i.fatigue);
            r.score = s;

            if (s >= c.ragdoll) r.level = ReactionLevel.Ragdoll;
            else if (s >= c.knockdown) r.level = ReactionLevel.Knockdown;
            else if (s >= c.stagger) r.level = ReactionLevel.Stagger;
            else if (s >= c.flinch) r.level = ReactionLevel.Flinch;

            if (i.region == HitRegion.Legs && r.level < ReactionLevel.Knockdown && s >= c.tripScore && (i.targetSpeed >= c.tripMinSpeed || i.airborne))
            {
                r.level = ReactionLevel.Knockdown;
                r.tripped = true;
            }
            if (r.level > i.cap) { r.level = i.cap; r.tripped = false; }

            Vector3 dir = speed > 0.01f ? i.closingVelocity / speed : Vector3.forward;
            dir.y = Mathf.Max(dir.y, 0f) + c.upwardBias;
            r.shove = Vector3.ClampMagnitude(dir.normalized * (s * c.impulsePerScore * i.impulseModifier), c.maxLaunchSpeed);
            return r;
        }

        /// <summary>How squarely a projectile meets a body part: compares travel direction with the line to the part's centre.</summary>
        public static float Directness(Vector3 projectilePos, Vector3 velocity, Vector3 partCenter, float combinedRadius)
        {
            Vector3 dir = velocity.normalized, to = partCenter - projectilePos;
            float miss = (to - dir * Vector3.Dot(to, dir)).magnitude;
            return Mathf.Clamp01(1.25f - 1.25f * miss / Mathf.Max(0.05f, combinedRadius));
        }
    }

    /// <summary>Recent results for the developer readout.</summary>
    public static class ImpactLog
    {
        public struct Entry { public float time; public string text; public ReactionLevel level; public Vector3 point; }
        public static readonly List<Entry> Entries = new List<Entry>();
        public static bool Enabled;

        public static void Add(string who, in ImpactResult r, Vector3 point)
        {
            if (!Enabled) return;
            if (Entries.Count > 7) Entries.RemoveAt(0);
            Entries.Add(new Entry
            {
                time = Time.time, level = r.level, point = point,
                text = string.Format("{0}: {1}{2}  score {3:0.0} (base {4:0.0})  {5}  m {6:0.00}  v {7:0.0}  direct {8:0.00}{9}{10}  shove {11:0.0}",
                    who, r.level, r.tripped ? " (trip)" : "", r.score, r.baseScore, r.input.region, r.input.mass, r.input.closingVelocity.magnitude, r.input.directness,
                    r.input.airborne ? "  air" : "", r.input.fatigue > 0f ? "  fatigue " + r.input.fatigue.ToString("0.00") : "", r.shove.magnitude)
            });
        }
    }
}
