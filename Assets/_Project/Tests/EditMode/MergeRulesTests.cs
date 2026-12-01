using MeyveKavanozu.Gameplay;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class MergeRulesTests
    {
        const int MaxLevel = 10; // karpuz

        [Test]
        public void SameLevel_UpgradesToNextLevel()
        {
            for (int level = 0; level < MaxLevel; level++)
            {
                var r = MergeRules.Resolve(level, level, MaxLevel);
                Assert.AreEqual(MergeOutcome.Upgrade, r.Outcome);
                Assert.AreEqual(level + 1, r.ResultLevel);
                Assert.AreEqual(level, r.SourceLevel);
            }
        }

        [Test]
        public void DifferentLevels_DoNotMerge()
        {
            Assert.IsFalse(MergeRules.CanMerge(2, 3, MaxLevel));
            Assert.AreEqual(MergeOutcome.None, MergeRules.Resolve(0, 4, MaxLevel).Outcome);
        }

        [Test]
        public void TwoWatermelons_BothPop()
        {
            var r = MergeRules.Resolve(MaxLevel, MaxLevel, MaxLevel);
            Assert.AreEqual(MergeOutcome.BothPop, r.Outcome);
            Assert.AreEqual(-1, r.ResultLevel);
            Assert.AreEqual(MaxLevel, r.SourceLevel);
        }

        [Test]
        public void InvalidLevels_DoNotMerge()
        {
            Assert.IsFalse(MergeRules.CanMerge(-1, -1, MaxLevel));
            Assert.IsFalse(MergeRules.CanMerge(MaxLevel + 1, MaxLevel + 1, MaxLevel));
        }
    }
}
