using UnityEngine;

namespace SplashClash
{
    public enum GunId { SquirtPistol, RapidBlaster, TankRifle, LongShot, Drencher }
    public enum GunMode { Stream, Pressure, Scatter }

    /// <summary>A water gun every class can carry next to its own equipment. It has its own reservoir that is pumped full from the tank.</summary>
    public sealed class GunDefinition
    {
        public GunId id;
        public string name, line, icon;
        public GunMode mode;
        public WeaponStats shot;
        /// <summary>Pressure guns: the same shot at low, medium and full pressure.</summary>
        public WeaponStats[] levels;
        public float minSpeed, chargeTime;
        public int clip;
        public float reload, moveScale, boltSize, recoil, push;
        public Sfx sound;
        /// <summary>Look of its water in flight.</summary>
        public WaterStyle water;
        /// <summary>1-5, drawn as drops on the card.</summary>
        public int reach, soak, pace, tank;
        /// <summary>Distance band where the gun is at its best; bots use it.</summary>
        public float bestFrom, bestTo;
        public int Shots { get { return clip; } }
    }

    public static class Guns
    {
        public static readonly GunDefinition[] All =
        {
            new GunDefinition
            {
                id = GunId.SquirtPistol, name = "Squirt Pistol", line = "Light and quick. Run faster, reload in a blink.", icon = "gun0", mode = GunMode.Stream, sound = Sfx.GunPistol, water = WaterStyle.Dart,
                shot = new WeaponStats { waterCost = 1.1f, interval = 0.19f, speed = 26f, gravityScale = 0.9f, spread = 1.2f, lifetime = 1.1f, paintRadius = 0.5f, paintStrength = 0.8f, dripRadius = 0.3f, dripSpacing = 1.4f, soak = 5.4f, knockback = 0.5f, maxReaction = 1 },
                clip = 14, reload = 0.7f, moveScale = 1.07f, boltSize = 0.075f, recoil = 0.55f, reach = 3, soak = 2, pace = 3, tank = 1, bestFrom = 3f, bestTo = 11f
            },
            new GunDefinition
            {
                id = GunId.RapidBlaster, name = "Rapid Blaster", line = "A hail of small shots. Wild, but hard to dodge.", icon = "gun1", mode = GunMode.Stream, sound = Sfx.GunRapid, water = WaterStyle.Pellet,
                shot = new WeaponStats { waterCost = 0.8f, interval = 0.07f, speed = 23f, gravityScale = 1.1f, spread = 6.5f, lifetime = 1.2f, paintRadius = 0.6f, paintStrength = 0.7f, dripRadius = 0.36f, dripSpacing = 1.2f, soak = 2.3f, knockback = 0.3f, maxReaction = 1 },
                clip = 48, reload = 1.15f, moveScale = 0.95f, boltSize = 0.065f, recoil = 0.24f, reach = 2, soak = 3, pace = 5, tank = 3, bestFrom = 2.5f, bestTo = 9.5f
            },
            new GunDefinition
            {
                id = GunId.TankRifle, name = "Tank Rifle", line = "A steady stream from a huge tank. Heavy to carry.", icon = "gun2", mode = GunMode.Stream, sound = Sfx.GunRifle, water = WaterStyle.Stream,
                shot = new WeaponStats { waterCost = 0.95f, interval = 0.105f, speed = 29f, gravityScale = 0.8f, spread = 2f, lifetime = 1.3f, paintRadius = 0.62f, paintStrength = 0.75f, dripRadius = 0.38f, dripSpacing = 1.3f, soak = 3.1f, knockback = 0.4f, maxReaction = 1 },
                clip = 90, reload = 2.1f, moveScale = 0.86f, boltSize = 0.085f, recoil = 0.3f, reach = 4, soak = 3, pace = 4, tank = 5, bestFrom = 5f, bestTo = 15f
            },
            new GunDefinition
            {
                id = GunId.LongShot, name = "Long Shot", line = "Hold to build pressure, let go to hit across the arena.", icon = "gun3", mode = GunMode.Pressure, sound = Sfx.GunLong, water = WaterStyle.Lance, minSpeed = 24f, chargeTime = 0.85f,
                shot = LongLevel(2), levels = new[] { LongLevel(0), LongLevel(1), LongLevel(2) },
                clip = 7, reload = 1.7f, moveScale = 0.9f, boltSize = 0.13f, recoil = 1.1f, push = 1.2f, reach = 5, soak = 4, pace = 1, tank = 2, bestFrom = 9f, bestTo = 21f
            },
            new GunDefinition
            {
                id = GunId.Drencher, name = "Drencher", line = "A wall of water at arm's length. Useless from afar.", icon = "gun4", mode = GunMode.Scatter, sound = Sfx.GunDrench, water = WaterStyle.Sheet,
                shot = new WeaponStats { waterCost = 8f, interval = 0.8f, projectiles = 10, speed = 15.5f, gravityScale = 1.2f, spread = 26f, lifetime = 0.8f, paintRadius = 0.75f, paintStrength = 0.9f, dripRadius = 0f, dripSpacing = 9f, soak = 4.1f, knockback = 1.2f, maxReaction = 1 },
                clip = 6, reload = 1.5f, moveScale = 0.84f, boltSize = 0.12f, recoil = 1.5f, push = 3f, reach = 1, soak = 5, pace = 2, tank = 2, bestFrom = 0f, bestTo = 5f
            }
        };

        public static GunDefinition Get(GunId id) { return All[(int)id]; }

        static WeaponStats LongLevel(int l)
        {
            return new WeaponStats
            {
                waterCost = 5f, interval = 0.3f, speed = 47f, gravityScale = 0.55f, spread = 0f, lifetime = 1.6f, paintRadius = 0.6f + 0.18f * l, paintStrength = 1f, dripRadius = 0.32f + 0.06f * l, dripSpacing = 1.1f,
                soak = new[] { 8f, 17f, 30f }[l], knockback = new[] { 1f, 2.5f, 4.5f }[l], impactMass = new[] { 0f, 0.15f, 0.25f }[l], maxReaction = l == 2 ? 3 : l == 1 ? 2 : 1
            };
        }
    }
}
