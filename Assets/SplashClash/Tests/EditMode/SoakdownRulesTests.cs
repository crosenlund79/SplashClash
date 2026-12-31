using NUnit.Framework;
using SplashClash.Territory;
using UnityEngine;

namespace SplashClash.Tests
{
    /// <summary>Rules added with M002: six sides, hit tiers, water guns and match setup.</summary>
    public sealed class SoakdownRulesTests
    {
        [Test] public void SixOwnersShareOneGrid()
        {
            var g = new TerritoryGrid(48, 48, 1, 0.25f, new Vector3(-6f, 0f, -6f), Teams.Max, 8);
            for (int z = 0; z < 48; z++) for (int x = 0; x < 48; x++) g.SetPaintable(x, z, 0, 0f);
            for (int t = 0; t < Teams.Max; t++) g.Stamp(PaintStamp.Circle(new Vector3(-4f + t * 1.6f, 0f, 0f), 1.2f, 1f, 0f, (uint)t + 1), t);
            var recount = new int[Teams.Max + 1]; Assert.IsTrue(g.Verify(recount));
            for (int t = 0; t < Teams.Max; t++) Assert.Greater(g.CountOf(t + 1), 0, Teams.Names[t]);
        }

        [Test] public void TiersFollowWhatReallyHit()
        {
            Assert.AreEqual(HitTier.Light, HitReport.TierOf(HitKind.Stream, HitRegion.Head, BalloonSize.Small, ReactionLevel.Flinch));
            Assert.AreEqual(HitTier.Indirect, HitReport.TierOf(HitKind.Splash, HitRegion.Torso, BalloonSize.Medium, ReactionLevel.Flinch));
            Assert.AreEqual(HitTier.Direct, HitReport.TierOf(HitKind.Balloon, HitRegion.Torso, BalloonSize.Small, ReactionLevel.Flinch));
            Assert.AreEqual(HitTier.Power, HitReport.TierOf(HitKind.Balloon, HitRegion.Head, BalloonSize.Small, ReactionLevel.Stagger));
            Assert.AreEqual(HitTier.Power, HitReport.TierOf(HitKind.Balloon, HitRegion.Torso, BalloonSize.XXL, ReactionLevel.None));
        }

        [Test] public void EveryGunHasItsOwnPlace()
        {
            for (int i = 0; i < Guns.All.Length; i++)
            {
                var a = Guns.All[i]; Assert.AreEqual((GunId)i, a.id); Assert.Greater(a.clip, 0); Assert.Less(a.bestFrom, a.bestTo); Assert.AreEqual(a.mode == GunMode.Pressure, a.levels != null);
                for (int k = 0; k < i; k++) { var b = Guns.All[k]; Assert.IsFalse(a.reach == b.reach && a.soak == b.soak && a.pace == b.pace, a.name + " and " + b.name + " look alike"); }
            }
            Assert.LessOrEqual(Guns.Get(GunId.Drencher).shot.soak * Guns.Get(GunId.Drencher).shot.projectiles, 60f, "one Drencher shot must not take somebody out");
        }

        [Test] public void SetupCountsSidesAndPlayers()
        {
            var s = new MatchSetup { mode = GameMode.FreeForAll, soloPlayers = 5 }; Assert.AreEqual(5, s.Sides); Assert.AreEqual(5, s.Players);
            s.mode = GameMode.KingOfTheSplash; s.teams = 2; s.perTeam = 3; Assert.AreEqual(2, s.Sides); Assert.AreEqual(6, s.Players);
        }
    }
}
