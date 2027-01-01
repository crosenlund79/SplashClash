using UnityEngine;

namespace SplashClash
{
    /// <summary>Continuous blaster, wide close-range burst, Pressure Surge.</summary>
    public sealed class SprayerEquipment : Equipment
    {
        float _sweep, _sound;
        public SprayerEquipment(Participant p) : base(p) { }

        protected override bool UseAbility()
        {
            AbilityActive = C.ability.duration;
            FxManager.Ring(P.transform.position + Vector3.up * 0.3f, 1.8f, Palette.Team[P.Team]);
            AudioManager.Play(Sfx.Ability, P.transform.position, 0.8f);
            return true;
        }

        protected override void OnTick(in ParticipantCommand cmd, float dt)
        {
            bool surge = AbilityActive > 0f;
            var a = C.ability; var w = C.primary;
            if (cmd.secondary && SecondaryTimer <= 0f && Spend(C.secondary.waterCost)) Burst();
            if (!cmd.primary) { _sweep = 0f; return; }
            Firing = true;
            float interval = w.interval / (surge ? a.rateMultiplier : 1f);
            if (PrimaryTimer < -interval) PrimaryTimer = 0f;
            int guard = 0;
            while (PrimaryTimer <= 0f && guard++ < 4)
            {
                if (!Spend(w.waterCost * (surge ? a.waterMultiplier : 1f))) { PrimaryTimer = 0.1f; Firing = false; break; }
                PrimaryTimer += interval;
                _sweep += 1f;
                Vector3 m = MuzzlePosition();
                float spread = w.spread * (surge ? a.spreadMultiplier : 1f) * 0.5f;
                // The hose wanders smoothly, so its bolts form one connected stream.
                float yaw = surge ? Mathf.Sin(_sweep * 0.55f) * spread : Wander(0f) * spread;
                Vector3 v = Fan(AimVelocity(m, w.speed, w.gravityScale), yaw, Wander(31f)) * (0.99f + 0.05f * Wander(57f));
                World.Bolts.Fire(P, w, m, v, 0.075f, surge ? a.paintMultiplier : 1f);
                RecoilAmount = Mathf.Max(RecoilAmount, 0.18f + 0.1f * Random.value);
            }
            _sound -= dt;
            if (Firing && _sound <= 0f)
            {
                _sound = 0.095f;
                AudioManager.Play(Sfx.Spray, P.transform.position, P.IsHuman ? 0.4f : 0.22f, surge ? 0.85f : 1f);
                FxManager.Muzzle(P.Rig.Muzzle.position, P.Rig.Muzzle.forward, P.Team, WaterStyle.Stream, surge ? 0.6f : 0.3f);
            }
        }

        void Burst()
        {
            var w = C.secondary;
            SecondaryTimer = w.interval;
            Vector3 m = MuzzlePosition(), dir = P.AimPoint - m; dir.y = 0f;
            Vector3 flat = dir.sqrMagnitude > 0.1f ? dir.normalized : P.transform.forward;
            for (int i = 0; i < w.projectiles; i++)
            {
                float yaw = Mathf.Lerp(-w.spread * 0.5f, w.spread * 0.5f, (i + 0.5f) / w.projectiles);
                Vector3 v = Quaternion.AngleAxis(yaw, Vector3.up) * flat * (w.speed * Random.Range(0.55f, 1f)) + Vector3.up * Random.Range(0.6f, 2.2f);
                World.Bolts.Fire(P, w, m, v, 0.11f, 1f, WaterStyle.Sheet);
            }
            RecoilAmount = 1f;
            P.Motor.AddPush(-flat * 2.5f);
            FxManager.Muzzle(P.Rig.Muzzle.position, flat, P.Team, WaterStyle.Sheet, 1f);
            AudioManager.Play(Sfx.WideBurst, m, 0.8f);
        }
    }
}
