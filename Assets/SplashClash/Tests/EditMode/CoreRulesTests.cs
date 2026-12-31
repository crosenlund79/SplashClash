using NUnit.Framework;
using SplashClash.Territory;
using UnityEngine;

namespace SplashClash.Tests
{
    public sealed class CoreRulesTests
    {
        static TerritoryGrid Grid()
        {
            var g = new TerritoryGrid(80, 80, 2, 0.25f, new Vector3(-10f, 0f, -10f), 3, 8);
            for (int z = 0; z < 80; z++) for (int x = 0; x < 80; x++) { if (x > 3) g.SetPaintable(x, z, 0, 0f); if (x > 40 && z > 40) g.SetPaintable(x, z, 1, 2.2f); }
            return g;
        }

        [Test] public void CountsMatchCellsAfterRandomPainting()
        {
            var g = Grid(); var rnd = new System.Random(1); var recount = new int[4];
            for (int i = 0; i < 600; i++)
            {
                var c = new Vector3((float)rnd.NextDouble() * 22f - 11f, rnd.Next(2) * 2.2f, (float)rnd.NextDouble() * 22f - 11f); var s = PaintStamp.Circle(c, 0.3f + (float)rnd.NextDouble() * 3f, 0.3f + (float)rnd.NextDouble(), 0.5f, (uint)rnd.Next());
                if (i % 3 == 0) { s.direction = new Vector3(1f, 0f, 0.4f); s.length = 3f; }
                g.Stamp(s, rnd.Next(3));
            }
            Assert.IsTrue(g.Verify(recount)); Assert.AreEqual(g.PaintableCount, recount[0] + recount[1] + recount[2] + recount[3]);
            int blocks = 0; for (int l = 0; l < 2; l++) for (int z = 0; z < g.BlocksZ; z++) for (int x = 0; x < g.BlocksX; x++) blocks += g.BlockCount(x, z, l, 1); Assert.AreEqual(g.CountOf(1), blocks);
        }

        [Test] public void MaskedCellsAndOtherLevelsStayUntouched()
        {
            var g = Grid(); g.Stamp(PaintStamp.Circle(new Vector3(-9.9f, 0f, 0f), 2f, 1f, 0f, 1), 0); Assert.AreEqual(0, g.Owner[g.Index(1, 40, 0)]);
            g.Stamp(PaintStamp.Circle(new Vector3(5f, 0f, 5f), 1f, 1f, 0f, 1), 0); int x, z; g.TryCell(new Vector3(5f, 0f, 5f), out x, out z); Assert.AreEqual(1, g.Owner[g.Index(x, z, 0)]); Assert.AreEqual(0, g.Owner[g.Index(x, z, 1)]);
        }

        [Test] public void EnemyGroundIsStolenAndWeakPaintNeedsSeveralPasses()
        {
            var g = Grid(); var s = PaintStamp.Circle(Vector3.zero, 2f, 1f, 0f, 1); var first = g.Stamp(s, 0); Assert.AreEqual(0, first.stolen); Assert.Greater(first.claimed, 100); s.strength = 0.4f; Assert.AreEqual(1, g.OwnerAt(Vector3.up * 0.1f)); g.Stamp(s, 1); Assert.AreEqual(1, g.OwnerAt(Vector3.up * 0.1f)); g.Stamp(s, 1); var last = g.Stamp(s, 1); Assert.AreEqual(2, g.OwnerAt(Vector3.up * 0.1f)); Assert.Greater(last.stolen, 0);
        }

        [Test] public void ResetReturnsEverythingToNeutral() { var g = Grid(); g.Stamp(PaintStamp.Circle(Vector3.zero, 5f, 1f, 0.5f, 1), 2); g.ResetOwnership(); Assert.AreEqual(g.PaintableCount, g.NeutralCount); Assert.AreEqual(1f, g.NeutralShare); }

        [Test] public void BallisticSolutionLandsOnTarget()
        {
            Vector3 from = new Vector3(0f, 1.5f, 0f), to = new Vector3(8f, 0f, 3f), v; Assert.IsTrue(Ballistics.Solve(from, to, 16f, 1.3f, out v)); Assert.AreEqual(16f, v.magnitude, 0.01f); float t = Ballistics.FlightTime(from, to, v); Vector3 p = from; for (int i = 0; i < 100; i++) Ballistics.Step(ref p, ref v, 1.3f, t / 100f); Assert.Less(Vector3.Distance(p, to), 0.05f); Assert.IsFalse(Ballistics.Solve(from, new Vector3(200f, 0f, 0f), 16f, 1.3f, out v));
        }

        static ImpactInput Hit(BalloonDefinition b, float speed, HitRegion r, float direct = 1f) { return new ImpactInput { mass = b.mass, closingVelocity = Vector3.forward * speed, region = r, directness = direct, reactionModifier = b.reactionModifier, headshotModifier = b.headshotModifier, impulseModifier = b.impactImpulse, resistance = 1f, cap = ReactionLevel.Ragdoll }; }

        [Test] public void ShippedTuningKeepsThePromisedReactions()
        {
            var g = Resources.Load<GameConfig>("Config/GameConfig"); var c = g.impact; BalloonDefinition s = g.balloons[0], l = g.balloons[2], x = g.balloons[3];
            Assert.LessOrEqual(ImpactResolver.Resolve(c, Hit(s, s.minLaunchSpeed, HitRegion.Torso)).level, ReactionLevel.Flinch, "light hit");
            Assert.AreEqual(ReactionLevel.Ragdoll, ImpactResolver.Resolve(c, Hit(s, s.maxLaunchSpeed, HitRegion.Head)).level, "fast small headshot");
            Assert.Less(ImpactResolver.Resolve(c, Hit(s, s.maxLaunchSpeed, HitRegion.Head, 0f)).level, ReactionLevel.Knockdown, "grazing headshot");
            Assert.AreEqual(ReactionLevel.Ragdoll, ImpactResolver.Resolve(c, Hit(l, l.maxLaunchSpeed, HitRegion.Head)).level, "large headshot"); Assert.AreEqual(ReactionLevel.Ragdoll, ImpactResolver.Resolve(c, Hit(x, x.maxLaunchSpeed, HitRegion.Torso)).level, "direct XXL");
            var h = Hit(x, x.maxLaunchSpeed, HitRegion.Torso); h.cap = ReactionLevel.Flinch; Assert.AreEqual(ReactionLevel.Flinch, ImpactResolver.Resolve(c, h).level, "recovery protection");
            var run = Hit(g.balloons[1], 16f, HitRegion.Legs); run.targetSpeed = 7f; var r = ImpactResolver.Resolve(c, run); Assert.IsTrue(r.tripped); Assert.Greater(Vector3.Dot(r.shove, Vector3.forward), 0f);
        }
    }
}
