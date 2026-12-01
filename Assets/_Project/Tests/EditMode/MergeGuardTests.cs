using MeyveKavanozu.Gameplay;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class MergeGuardTests
    {
        [Test]
        public void OnlyLowerIdReports()
        {
            Assert.IsTrue(MergeGuard.ShouldReport(5, 9));
            Assert.IsFalse(MergeGuard.ShouldReport(9, 5));
            Assert.IsTrue(MergeGuard.ShouldReport(-20, -3)); // InstanceID'ler negatif olabilir
        }

        [Test]
        public void SamePairFromBothSides_MergesOnce()
        {
            var guard = new MergeGuard();
            Assert.IsTrue(guard.TryClaim(1, 2));
            Assert.IsFalse(guard.TryClaim(2, 1));
            Assert.IsFalse(guard.TryClaim(1, 2)); // OnCollisionStay ile tekrar gelirse
        }

        [Test]
        public void ThreeFruitsTouching_OnlyOneMerge()
        {
            // A, B, C aynı seviyede ve aynı anda birbirine değiyor.
            var guard = new MergeGuard();
            int merges = 0;
            if (guard.TryClaim(10, 11)) merges++; // A-B
            if (guard.TryClaim(10, 12)) merges++; // A-C → A zaten rezerve
            if (guard.TryClaim(11, 12)) merges++; // B-C → B zaten rezerve
            Assert.AreEqual(1, merges);
            Assert.IsFalse(guard.IsClaimed(12)); // C serbest kaldı, sonraki adımda birleşebilir
        }

        [Test]
        public void FourFruits_TwoIndependentMerges()
        {
            var guard = new MergeGuard();
            Assert.IsTrue(guard.TryClaim(1, 2));
            Assert.IsTrue(guard.TryClaim(3, 4));
        }

        [Test]
        public void SelfPair_Rejected()
        {
            Assert.IsFalse(new MergeGuard().TryClaim(7, 7));
        }

        [Test]
        public void Clear_ReleasesIdsForPooledObjects()
        {
            var guard = new MergeGuard();
            guard.TryClaim(1, 2);
            guard.Clear();
            Assert.IsTrue(guard.TryClaim(1, 2));
        }
    }
}
