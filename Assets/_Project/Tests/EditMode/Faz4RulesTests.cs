using MeyveKavanozu.Core;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Sensors;
using MeyveKavanozu.UI;
using NUnit.Framework;
using UnityEngine;

namespace MeyveKavanozu.Tests
{
    // Faz 4 saf kuralları: duraklatma, en büyük meyve, eğim kalibrasyonu, lisans metni, skor biçimi.
    public class PauseStateTests
    {
        [Test]
        public void PausesFromPlaying_ResumesToPlaying()
        {
            var p = new PauseState();
            Assert.IsTrue(p.TryPause(GameState.Playing));
            Assert.IsTrue(p.IsPaused);
            Assert.IsTrue(p.TryResume(out var to));
            Assert.AreEqual(GameState.Playing, to);
            Assert.IsFalse(p.IsPaused);
        }

        [Test]
        public void PausedDuringShake_ResumesToShakeMode()
        {
            var p = new PauseState();
            Assert.IsTrue(p.TryPause(GameState.ShakeMode));
            p.TryResume(out var to);
            Assert.AreEqual(GameState.ShakeMode, to);
        }

        [TestCase(GameState.GameOver)]
        [TestCase(GameState.Menu)]
        [TestCase(GameState.Paused)]
        public void CannotPauseInOtherStates(GameState s)
        {
            Assert.IsFalse(new PauseState().TryPause(s));
        }

        [Test]
        public void DoublePauseAndResumeWithoutPauseAreIgnored()
        {
            var p = new PauseState();
            Assert.IsFalse(p.TryResume(out _));
            p.TryPause(GameState.ShakeMode);
            Assert.IsFalse(p.TryPause(GameState.Playing)); // ikinci duraklatma dönüş durumunu bozmasın
            p.TryResume(out var to);
            Assert.AreEqual(GameState.ShakeMode, to);
        }
    }

    public class MaxLevelTrackerTests
    {
        [Test]
        public void TracksDropsAndMerges()
        {
            var t = new MaxLevelTracker();
            Assert.AreEqual(-1, t.MaxLevel);
            t.Observe(2);
            t.ObserveMerge(new MergeResult(MergeOutcome.Upgrade, 3, 4));
            t.Observe(1);
            Assert.AreEqual(4, t.MaxLevel);
        }

        [Test]
        public void WatermelonPop_CountsSourceLevel()
        {
            var t = new MaxLevelTracker();
            t.ObserveMerge(new MergeResult(MergeOutcome.BothPop, 10, -1));
            Assert.AreEqual(10, t.MaxLevel);
        }
    }

    public class TiltCalibrationTests
    {
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        [Test]
        public void AveragesAngleOffsetFromDown()
        {
            var c = new TiltCalibration(minSamples: 4);
            foreach (var a in new[] { -78f, -82f, -80f, -80f }) c.Add(Dir(a) * 0.9f);
            Assert.AreEqual(TiltCalibration.Result.Ok, c.Finish(out float off));
            Assert.AreEqual(10f, off, 0.01f);
        }

        [Test]
        public void ClampsToMaxOffset()
        {
            var c = new TiltCalibration(minSamples: 1);
            c.Add(Dir(0f)); // telefon yan yatmış: 90° sapma
            c.Finish(out float off);
            Assert.AreEqual(TiltCalibration.MaxOffsetDeg, off, 0.001f);
        }

        [Test]
        public void RejectsPhoneLyingFlat()
        {
            var c = new TiltCalibration(minSamples: 2);
            for (int i = 0; i < 10; i++) c.Add(new Vector2(0.05f, -0.1f));
            c.Add(Dir(-90f));
            Assert.AreEqual(TiltCalibration.Result.TooFlat, c.Finish(out _));
        }

        [Test]
        public void TooFewSamples()
        {
            var c = new TiltCalibration(minSamples: 5);
            c.Add(Dir(-90f));
            Assert.AreEqual(TiltCalibration.Result.TooFew, c.Finish(out _));
        }

        [Test]
        public void ApplyMakesCalibratedPoseStraightDown()
        {
            var g = Dir(-75f);   // rahat tutuş: 15° sapma
            var r = TiltCalibration.Apply(g, 15f);
            Assert.AreEqual(-90f, Mathf.Atan2(r.y, r.x) * Mathf.Rad2Deg, 0.01f);
            Assert.AreEqual(1f, r.magnitude, 1e-4f); // büyüklük korunur
        }

        [Test]
        public void ZeroOffsetIsIdentity()
        {
            var g = new Vector2(0.3f, -0.8f);
            Assert.AreEqual(g, TiltCalibration.Apply(g, 0f));
        }
    }

    public class CreditsFormatterTests
    {
        [Test]
        public void HeadingsBecomeBoldSizedText()
        {
            var s = CreditsFormatter.ToRichText("# Başlık\n## Fontlar");
            StringAssert.Contains("<b>Başlık</b>", s);
            StringAssert.Contains("<size=125%><b>Fontlar</b></size>", s);
        }

        [Test]
        public void TableRowsBecomeBullets_HeaderAndSeparatorSkipped()
        {
            var md = "| Ad | Lisans |\n|----|--------|\n| LitMotion | MIT |\n| — | |";
            var s = CreditsFormatter.ToRichText(md);
            StringAssert.Contains("• <b>LitMotion</b>", s);
            StringAssert.Contains("MIT", s);
            StringAssert.DoesNotContain("Ad", s);
            StringAssert.DoesNotContain("---", s);
            StringAssert.DoesNotContain("•  ", s); // boş "—" satırı yazılmaz
        }

        [Test]
        public void CodeBlockKeptVerbatimInSmallerSize()
        {
            var s = CreditsFormatter.ToRichText("```\nMIT License\n\nCopyright (c) 2023\n```");
            StringAssert.Contains("<size=80%>MIT License", s);
            StringAssert.Contains("Copyright (c) 2023", s);
            StringAssert.Contains("</size>", s);
        }

        [Test]
        public void HiddenBlocksAndNoteColumnAreNotShown()
        {
            var md = "<!-- gizli -->\nİç not\n<!-- /gizli -->\n| Ad | Lisans | Not |\n|--|--|--|\n| X | MIT | geliştirici |";
            var s = CreditsFormatter.ToRichText(md);
            StringAssert.DoesNotContain("İç not", s);
            StringAssert.DoesNotContain("geliştirici", s);
            StringAssert.Contains("MIT", s);
        }

        [Test]
        public void LessThanIsEscaped_BoldAndCodeConverted()
        {
            var s = CreditsFormatter.ToRichText("a <b> **kalın** `kod`");
            StringAssert.Contains(CreditsFormatter.EscapedLt + "b>", s);
            StringAssert.Contains("<b>kalın</b>", s);
            StringAssert.Contains("kod", s);
            StringAssert.DoesNotContain("`", s);
        }
    }

    public class NumberFormatTests
    {
        [TestCase(0, "0")]
        [TestCase(999, "999")]
        [TestCase(1234, "1.234")]
        [TestCase(1234567, "1.234.567")]
        public void TurkishThousandsSeparator(int v, string expected)
        {
            Assert.AreEqual(expected, NumberFormat.Score(v));
        }
    }

    public class BoxBlurTests
    {
        static Color32[] Solid(int n, byte v)
        {
            var a = new Color32[n];
            for (int i = 0; i < n; i++) a[i] = new Color32(v, v, v, 255);
            return a;
        }

        [Test]
        public void UniformImage_Unchanged()
        {
            var px = Solid(12 * 9, 120);
            BoxBlur.Apply(px, 12, 9, 3);
            foreach (var c in px) Assert.AreEqual(120, c.r);
        }

        [Test]
        public void BrightPixel_SpreadsSymmetrically_TotalKept()
        {
            int w = 15, h = 15;
            var px = Solid(w * h, 0);
            px[7 * w + 7] = new Color32(255, 255, 255, 255);
            BoxBlur.Apply(px, w, h, 2, iterations: 1);
            Assert.Less(px[7 * w + 7].r, 255);
            Assert.AreEqual(px[7 * w + 5].r, px[7 * w + 9].r);   // yatay simetri
            Assert.AreEqual(px[5 * w + 7].r, px[9 * w + 7].r);   // dikey simetri
            Assert.AreEqual(0, px[7 * w + 2].r);                  // yarıçap dışı etkilenmez
            int sum = 0;
            foreach (var c in px) sum += c.r;
            Assert.That(sum, Is.InRange(230, 280));               // yuvarlama payıyla toplam korunur
        }

        [Test]
        public void ZeroRadius_NoOp()
        {
            var px = Solid(4, 10);
            px[0] = new Color32(200, 0, 0, 255);
            BoxBlur.Apply(px, 2, 2, 0);
            Assert.AreEqual(200, px[0].r);
        }
    }
}
