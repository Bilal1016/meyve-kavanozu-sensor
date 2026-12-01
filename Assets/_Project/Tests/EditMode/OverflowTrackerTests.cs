using MeyveKavanozu.Gameplay;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class OverflowTrackerTests
    {
        const float Dt = 0.1f;

        static void Step(OverflowTracker t, int id, bool over, float sinceDrop)
        {
            t.BeginFrame();
            t.Sample(id, over, sinceDrop, Dt);
            t.EndFrame();
        }

        [Test]
        public void TwoSecondsContinuous_IsGameOver()
        {
            var t = new OverflowTracker(2f, 1f);
            for (int i = 0; i < 19; i++) Step(t, 1, true, 5f);
            Assert.IsFalse(t.IsGameOver);
            Step(t, 1, true, 5f);
            Step(t, 1, true, 5f);
            Assert.IsTrue(t.IsGameOver);
        }

        [Test]
        public void Interruption_ResetsTimer()
        {
            var t = new OverflowTracker(2f, 1f);
            for (int i = 0; i < 15; i++) Step(t, 1, true, 5f);
            Step(t, 1, false, 5f); // çizginin altına indi
            for (int i = 0; i < 15; i++) Step(t, 1, true, 5f);
            Assert.IsFalse(t.IsGameOver);
        }

        [Test]
        public void NewFruit_IgnoredDuringGrace()
        {
            var t = new OverflowTracker(2f, 1f);
            for (int i = 0; i < 30; i++) Step(t, 1, true, 0.5f);
            Assert.IsFalse(t.IsGameOver);
            Assert.AreEqual(0f, t.LongestTime);
        }

        [Test]
        public void RemovedFruit_TimerDiscarded()
        {
            var t = new OverflowTracker(2f, 1f);
            for (int i = 0; i < 15; i++) Step(t, 1, true, 5f);
            Step(t, 2, false, 5f); // 1 numaralı meyve birleşip yok oldu
            Step(t, 1, true, 5f);  // havuzdan aynı ID ile geri geldi
            Assert.Less(t.LongestTime, 0.2f);
        }
    }
}
