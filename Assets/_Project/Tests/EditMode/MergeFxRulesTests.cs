using MeyveKavanozu.Gameplay;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class MergeFxRulesTests
    {
        const int Max = 10;     // karpuz
        const int BigMin = 8;   // ananas

        [Test]
        public void Tier_SmallMerge_IsNormal()
        {
            var r = MergeRules.Resolve(0, 0, Max); // iki kiraz → çilek
            Assert.AreEqual(MergeFxTier.Normal, MergeFxRules.Tier(r, BigMin));
        }

        [Test]
        public void Tier_PineappleAndAbove_IsBig()
        {
            Assert.AreEqual(MergeFxTier.Normal, MergeFxRules.Tier(MergeRules.Resolve(6, 6, Max), BigMin)); // → hindistan cevizi
            Assert.AreEqual(MergeFxTier.Big, MergeFxRules.Tier(MergeRules.Resolve(7, 7, Max), BigMin));    // → ananas
            Assert.AreEqual(MergeFxTier.Big, MergeFxRules.Tier(MergeRules.Resolve(9, 9, Max), BigMin));    // → karpuz
        }

        [Test]
        public void Tier_TwoWatermelons_IsCelebration()
        {
            var r = MergeRules.Resolve(Max, Max, Max);
            Assert.AreEqual(MergeFxTier.Celebration, MergeFxRules.Tier(r, BigMin));
            Assert.AreEqual(Max, MergeFxRules.EffectLevel(r)); // efekt patlayan karpuzun boyutunda
        }

        [Test]
        public void Tier_NoMerge_IsNone_AndEmitsNothing()
        {
            var r = MergeRules.Resolve(1, 2, Max);
            Assert.AreEqual(MergeFxTier.None, MergeFxRules.Tier(r, BigMin));
            Assert.AreEqual(0, MergeFxRules.ParticleCount(10, 1f, 3, MergeFxTier.None, 2f, 50));
        }

        [Test]
        public void ParticleCount_GrowsWithLevel()
        {
            int prev = -1;
            for (int lv = 1; lv <= 7; lv++)
            {
                int n = MergeFxRules.ParticleCount(10, 1.5f, lv, MergeFxTier.Normal, 2f, 100);
                Assert.Greater(n, prev);
                prev = n;
            }
        }

        [Test]
        public void ParticleCount_BigTierMultiplies_AndIsCapped()
        {
            int normal = MergeFxRules.ParticleCount(10, 1f, 8, MergeFxTier.Normal, 2f, 100);
            int big = MergeFxRules.ParticleCount(10, 1f, 8, MergeFxTier.Big, 2f, 100);
            Assert.AreEqual(normal * 2, big);
            Assert.AreEqual(30, MergeFxRules.ParticleCount(10, 1f, 8, MergeFxTier.Celebration, 2f, 30));
        }
    }
}
