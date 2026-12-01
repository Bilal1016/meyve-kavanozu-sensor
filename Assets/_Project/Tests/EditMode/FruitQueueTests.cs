using MeyveKavanozu.Gameplay;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class FruitQueueTests
    {
        [Test]
        public void Levels_StayInSpawnRange()
        {
            var q = new FruitQueue(4, seed: 123);
            for (int i = 0; i < 1000; i++)
            {
                int level = q.Advance();
                Assert.That(level, Is.InRange(0, 4));
            }
        }

        [Test]
        public void Advance_ReturnsPreviousNext()
        {
            var q = new FruitQueue(4, seed: 7);
            int next = q.Next;
            Assert.AreEqual(next, q.Advance());
            Assert.AreEqual(next, q.Current);
        }

        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new FruitQueue(4, seed: 42);
            var b = new FruitQueue(4, seed: 42);
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(a.Advance(), b.Advance());
        }
    }
}
