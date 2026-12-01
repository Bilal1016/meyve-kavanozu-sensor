using MeyveKavanozu.Gameplay;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class ScoreRulesTests
    {
        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 3)]
        [TestCase(3, 6)]
        [TestCase(4, 10)]
        [TestCase(5, 15)]
        [TestCase(10, 55)]
        public void Triangular_MatchesSequence(int n, int expected)
        {
            Assert.AreEqual(expected, ScoreRules.Triangular(n));
        }

        [Test]
        public void Upgrade_GivesTriangularOfCreatedLevel()
        {
            // İki kiraz → çilek (seviye 1) = 1 puan; iki kavun → karpuz (10) = 55 puan.
            Assert.AreEqual(1, ScoreRules.PointsFor(MergeRules.Resolve(0, 0, 10), 1, 100));
            Assert.AreEqual(55, ScoreRules.PointsFor(MergeRules.Resolve(9, 9, 10), 1, 100));
        }

        [Test]
        public void Multiplier_IsApplied()
        {
            Assert.AreEqual(30, ScoreRules.PointsFor(new MergeResult(MergeOutcome.Upgrade, 3, 4), 3, 100));
        }

        [Test]
        public void WatermelonPop_GivesBonus()
        {
            Assert.AreEqual(250, ScoreRules.PointsFor(MergeRules.Resolve(10, 10, 10), 1, 250));
        }

        [Test]
        public void NoMerge_GivesZero()
        {
            Assert.AreEqual(0, ScoreRules.PointsFor(MergeResult.None, 1, 100));
        }
    }
}
