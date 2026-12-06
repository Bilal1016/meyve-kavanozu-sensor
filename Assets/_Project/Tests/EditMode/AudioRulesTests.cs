using MeyveKavanozu.Audio;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class AudioRulesTests
    {
        [Test]
        public void VolumeToDb_MapsSliderRange()
        {
            Assert.AreEqual(0f, AudioMath.VolumeToDb(1f), 0.001f);
            Assert.AreEqual(-6.02f, AudioMath.VolumeToDb(0.5f), 0.01f);
            Assert.AreEqual(AudioMath.SilenceDb, AudioMath.VolumeToDb(0f));
        }

        [Test]
        public void LevelPitch_RisesWithLevel_OctaveAtTwelveSemitones()
        {
            Assert.AreEqual(1f, AudioMath.LevelPitch(0, 1f), 0.001f);
            Assert.Greater(AudioMath.LevelPitch(5, 1f), AudioMath.LevelPitch(4, 1f));
            Assert.AreEqual(2f, AudioMath.LevelPitch(12, 1f), 0.001f);
        }

        [Test]
        public void Limiter_RejectsWithinCooldown()
        {
            var l = new VoiceLimiter(4, 2);
            Assert.GreaterOrEqual(l.Acquire(0, 1, 0f, 1f, 0.1f, 4), 0);
            Assert.AreEqual(-1, l.Acquire(0, 1, 0.05f, 1f, 0.1f, 4));
            Assert.GreaterOrEqual(l.Acquire(1, 1, 0.05f, 1f, 0.1f, 4), 0);
        }

        [Test]
        public void Limiter_LimitsSameCue_UntilFinished()
        {
            var l = new VoiceLimiter(4, 1);
            l.Acquire(0, 1, 0f, 1f, 0f, 2);
            l.Acquire(0, 1, 0.1f, 1f, 0f, 2);
            Assert.AreEqual(-1, l.Acquire(0, 1, 0.2f, 1f, 0f, 2));
            Assert.GreaterOrEqual(l.Acquire(0, 1, 1.05f, 1f, 0f, 2), 0);
        }

        [Test]
        public void Limiter_WhenFull_StealsLowestPriorityOnly()
        {
            var l = new VoiceLimiter(2, 4);
            int low = l.Acquire(0, 1, 0f, 5f, 0f, 2);
            l.Acquire(1, 3, 0.1f, 5f, 0f, 2);
            Assert.AreEqual(-1, l.Acquire(2, 0, 0.2f, 5f, 0f, 2));
            Assert.AreEqual(low, l.Acquire(3, 2, 0.3f, 5f, 0f, 2));
        }
    }
}
