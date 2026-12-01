using MeyveKavanozu.Sensors;
using NUnit.Framework;
using UnityEngine;

namespace MeyveKavanozu.Tests
{
    public class FilterTests
    {
        static Vector3 Run(LowPassFilter f, Vector3 input, float dt, float seconds)
        {
            Vector3 v = f.Value;
            for (float t = 0; t < seconds - 1e-6f; t += dt) v = f.Update(input, dt);
            return v;
        }

        [Test]
        public void LowPass_FirstSample_IsTakenDirectly()
        {
            var f = new LowPassFilter(0.2f);
            Assert.AreEqual(new Vector3(0, -1, 0), f.Update(new Vector3(0, -1, 0), 0.016f));
        }

        [Test]
        public void LowPass_ConvergesToConstantInput()
        {
            var f = new LowPassFilter(0.1f);
            f.Update(Vector3.zero, 0.016f);
            var v = Run(f, Vector3.one, 0.016f, 1.5f);
            Assert.AreEqual(1f, v.x, 1e-3f);
        }

        [Test]
        public void LowPass_AfterOneTimeConstant_Reaches63Percent()
        {
            var f = new LowPassFilter(0.2f);
            f.Update(Vector3.zero, 0.01f);
            var v = Run(f, Vector3.right, 0.01f, 0.2f);
            Assert.AreEqual(1f - Mathf.Exp(-1f), v.x, 0.01f);
        }

        [Test]
        public void LowPass_IsFrameRateIndependent()
        {
            var a = new LowPassFilter(0.15f);
            var b = new LowPassFilter(0.15f);
            a.Update(Vector3.zero, 0.01f);
            b.Update(Vector3.zero, 0.01f);
            var va = Run(a, Vector3.up, 1f / 30f, 0.3f);
            var vb = Run(b, Vector3.up, 1f / 120f, 0.3f);
            Assert.AreEqual(va.y, vb.y, 1e-3f);
        }

        [Test]
        public void HighPass_RemovesConstantGravity_KeepsSuddenChange()
        {
            var f = new HighPassFilter(0.3f);
            var g = new Vector3(0f, -1f, 0f);
            for (int i = 0; i < 300; i++) f.Update(g, 0.016f);
            Assert.Less(f.Update(g, 0.016f).magnitude, 1e-3f);

            var jolt = f.Update(g + new Vector3(2f, 0f, 0f), 0.016f);
            Assert.Greater(jolt.x, 1.8f);
        }

        [Test]
        public void UnitScale_DetectsMetersPerSecondSquared()
        {
            Assert.AreEqual(1f, SensorMath.UnitScale(1.0f));
            Assert.AreEqual(1f / 9.81f, SensorMath.UnitScale(9.8f), 1e-5f);
        }

        [Test]
        public void AxisCorrection_FlipsSelectedAxes()
        {
            Assert.AreEqual(new Vector3(-1, 2, 3), SensorMath.Correct(new Vector3(1, 2, 3), true, false));
            Assert.AreEqual(new Vector3(1, -2, 3), SensorMath.Correct(new Vector3(1, 2, 3), false, true));
        }

        [Test]
        public void Impulse_DefaultIsInertial_OppositeToDeviceAcceleration()
        {
            Assert.AreEqual(Vector2.left, SensorMath.ImpulseDirection(new Vector2(3f, 0f), followDevice: false));
            Assert.AreEqual(Vector2.right, SensorMath.ImpulseDirection(new Vector2(3f, 0f), followDevice: true));
            Assert.AreEqual(Vector2.zero, SensorMath.ImpulseDirection(Vector2.zero, false));
        }
    }

    public class TiltGravityTests
    {
        [Test]
        public void Upright_PointsDown()
        {
            var t = new TiltGravity(Vector2.down, 0.3f, 1000f);
            var d = t.Update(new Vector2(0f, -1f), 0.016f);
            Assert.AreEqual(0f, d.x, 1e-3f);
            Assert.AreEqual(-1f, d.y, 1e-3f);
        }

        [Test]
        public void Tilted_ConvergesToTiltDirection_WithUnitLength()
        {
            var t = new TiltGravity(Vector2.down, 0.3f, 10f);
            var target = new Vector2(0.7f, -0.7f);
            Vector2 d = Vector2.down;
            for (int i = 0; i < 120; i++)
            {
                d = t.Update(target, 0.016f);
                Assert.AreEqual(1f, d.magnitude, 1e-4f); // büyüklük hep sabit
            }
            Assert.AreEqual(target.normalized.x, d.x, 1e-3f);
            Assert.AreEqual(target.normalized.y, d.y, 1e-3f);
        }

        [Test]
        public void Smoothing_DoesNotJumpInOneFrame()
        {
            var t = new TiltGravity(Vector2.down, 0.3f, 8f);
            var d = t.Update(Vector2.right, 0.016f);
            Assert.Less(Vector2.Angle(Vector2.down, d), 20f);
        }

        [Test]
        public void UpsideDown_RotatesWithoutPassingThroughZero()
        {
            var t = new TiltGravity(Vector2.down, 0.3f, 8f);
            for (int i = 0; i < 30; i++)
                Assert.AreEqual(1f, t.Update(Vector2.up, 0.016f).magnitude, 1e-4f);
        }

        [Test]
        public void Flat_KeepsPreviousDirection()
        {
            var t = new TiltGravity(Vector2.down, 0.3f, 1000f);
            for (int i = 0; i < 10; i++) t.Update(new Vector2(-0.8f, -0.2f), 0.016f);
            var before = t.Direction;
            for (int i = 0; i < 60; i++) t.Update(new Vector2(0.1f, 0.05f), 0.016f); // masada düz (|xy| < 0.3)
            Assert.IsTrue(t.IsFlat);
            Assert.AreEqual(before.x, t.Direction.x, 1e-4f);
            Assert.AreEqual(before.y, t.Direction.y, 1e-4f);
        }
    }

    public class ShakeDetectorTests
    {
        [Test]
        public void BelowThreshold_NoImpulse()
        {
            var s = new ShakeDetector(1.2f, 0.15f);
            Assert.IsFalse(s.TryDetect(new Vector2(1.0f, 0.5f), 0f, out _, out _));
        }

        [Test]
        public void AboveThreshold_ImpulseWithDirectionAndStrength()
        {
            var s = new ShakeDetector(1f, 0.15f) { FullStrengthRatio = 3f };
            Assert.IsTrue(s.TryDetect(new Vector2(2f, 0f), 0f, out var dir, out var str));
            Assert.AreEqual(Vector2.right, dir);
            Assert.AreEqual(0.5f, str, 1e-4f); // 1 → 0, 3 → 1
        }

        [Test]
        public void Cooldown_BlocksRapidImpulses()
        {
            var s = new ShakeDetector(1f, 0.15f);
            Assert.IsTrue(s.TryDetect(new Vector2(3f, 0f), 1.00f, out _, out _));
            Assert.IsFalse(s.TryDetect(new Vector2(3f, 0f), 1.10f, out _, out _));
            Assert.IsTrue(s.TryDetect(new Vector2(3f, 0f), 1.16f, out _, out _));
        }

        [Test]
        public void HigherSensitivity_LowersThreshold()
        {
            var s = new ShakeDetector(1.2f, 0.15f) { Sensitivity = 2f };
            Assert.AreEqual(0.6f, s.EffectiveThreshold, 1e-5f);
            Assert.IsTrue(s.TryDetect(new Vector2(0f, 0.7f), 0f, out _, out _));
        }

        [Test]
        public void Swipe_FastMoveTriggers_SlowDoesNot()
        {
            var s = new SwipeShakeDetector(2f, 0.15f);
            const float h = 1920f;
            Assert.IsFalse(s.Update(true, new Vector2(500, 500), h, 0f, 0.016f, out _, out _)); // basış başlangıcı
            // Yavaş: 0.5 ekran/sn
            Assert.IsFalse(s.Update(true, new Vector2(500 + 0.5f * h * 0.016f, 500), h, 0.016f, 0.016f, out _, out _));
            // Hızlı: 4 ekran/sn sola
            var p = new Vector2(500 + 0.5f * h * 0.016f - 4f * h * 0.016f, 500);
            Assert.IsTrue(s.Update(true, p, h, 0.032f, 0.016f, out var dir, out var str));
            Assert.AreEqual(-1f, dir.x, 1e-4f);
            Assert.Greater(str, 0f);
        }

        [Test]
        public void Swipe_ReleaseResetsTracking()
        {
            var s = new SwipeShakeDetector(2f, 0f);
            const float h = 1000f;
            s.Update(true, new Vector2(0, 0), h, 0f, 0.016f, out _, out _);
            s.Update(false, new Vector2(0, 0), h, 0.016f, 0.016f, out _, out _);
            // Parmak başka yere konunca sıçrama itki sayılmaz.
            Assert.IsFalse(s.Update(true, new Vector2(900, 900), h, 0.032f, 0.016f, out _, out _));
        }
    }
}
