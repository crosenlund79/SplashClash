using UnityEngine;

namespace SplashClash
{
    /// <summary>Slow heavy cannon, short pressure blast, inflatable barricade.</summary>
    public sealed class DefenderEquipment : Equipment
    {
        Barricade _barricade;
        public DefenderEquipment(Participant p) : base(p) { }

        protected override bool UseAbility()
        {
            Vector3 f = P.AimPoint - P.transform.position; f.y = 0f;
            f = f.sqrMagnitude > 0.1f ? f.normalized : P.transform.forward;
            Vector3 at;
            if (!Barricade.FindSpot(P.transform.position, f, out at)) { AudioManager.Play(Sfx.Empty, P.transform.position, P.IsHuman ? 0.7f : 0f); return false; }
            if (_barricade) _barricade.Deflate();
            _barricade = Barricade.Deploy(at, Quaternion.LookRotation(f), P, C.ability);
            AbilityActive = C.ability.duration;
            AudioManager.Play(Sfx.Inflate, at, 0.9f);
            return true;
        }

        protected override void OnTick(in ParticipantCommand cmd, float dt)
        {
            if (cmd.secondary && SecondaryTimer <= 0f && Spend(C.secondary.waterCost)) Blast();
            Firing = cmd.primary;
            if (!cmd.primary || PrimaryTimer > 0f) return;
            var w = C.primary;
            if (!Spend(w.waterCost)) { PrimaryTimer = 0.2f; return; }
            PrimaryTimer = w.interval;
            Vector3 m = MuzzlePosition();
            World.Bolts.Fire(P, w, m, AimVelocity(m, w.speed, w.gravityScale), 0.2f, 1f, WaterStyle.Slug);
            RecoilAmount = 1.2f;
            Vector3 back = -P.transform.forward; P.Motor.AddPush(back * 2f);
            FxManager.Muzzle(P.Rig.Muzzle.position, P.Rig.Muzzle.forward, P.Team, WaterStyle.Slug, 1f);
            AudioManager.Play(Sfx.Cannon, m, 0.85f);
        }

        void Blast()
        {
            var w = C.secondary;
            SecondaryTimer = w.interval;
            Vector3 o = P.transform.position, f = P.AimPoint - o; f.y = 0f;
            f = f.sqrMagnitude > 0.1f ? f.normalized : P.transform.forward;
            foreach (var e in World.Match.Participants)
            {
                if (e.Team == P.Team || !e.CanBeHit) continue;
                Vector3 d = e.Position - o; float dist = d.magnitude; d.y = 0f;
                if (dist > w.range || Vector3.Angle(f, d) > w.spread * 0.5f && dist > 1.2f || !World.Clear(o + Vector3.up, e.Chest)) continue;
                float fall = 1f - 0.5f * dist / w.range;
                Vector3 dir = d.sqrMagnitude > 0.01f ? d.normalized : f;
                e.ReceiveHit(new HitInfo
                {
                    kind = HitKind.Blast, attacker = P, point = e.Chest - dir * 0.28f, normal = -dir, velocity = dir * (w.speed * fall), soak = w.soak * fall, region = HitRegion.Torso, body = e.Rig.Bodies[1], directness = 1f,
                    mass = w.impactMass, reactionModifier = 1f, headshotModifier = 1f, impulseModifier = 1.2f, cap = (ReactionLevel)w.maxReaction, push = (dir + Vector3.up * 0.4f) * (w.knockback * fall)
                });
            }
            for (int i = 0; i < w.projectiles; i++)
            {
                float yaw = Mathf.Lerp(-w.spread * 0.5f, w.spread * 0.5f, (i + 0.5f) / w.projectiles);
                World.Credit(P, World.Territory.PaintStreak(o + Vector3.up * 0.1f, o + Quaternion.AngleAxis(yaw, Vector3.up) * f * (w.range * 0.75f), w.paintRadius, w.paintStrength, P.Team));
            }
            foreach (var t in World.Arena.WaterTargetsNear(o + f * w.range * 0.5f, w.range * 0.6f))
                if (!t.PassThrough(P.Team)) t.OnWater(P, P.Team, w.soak, o + f, f * w.speed);
            FxManager.Shockwave(o + Vector3.up * 0.6f, f, w.range, Palette.Team[P.Team]);
            RecoilAmount = 1.4f;
            AudioManager.Play(Sfx.PressureBlast, o, 0.95f);
            if (GameEvents.Shake != null) GameEvents.Shake(o, 0.25f);
        }

        public override void Dispose() { if (_barricade) _barricade.Deflate(); }
    }
}
