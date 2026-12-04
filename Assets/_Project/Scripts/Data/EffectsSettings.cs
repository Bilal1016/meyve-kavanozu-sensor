using System;
using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Birleşme efektleri (meyve suyu, parıltı, halka, uçan puan, squash & stretch, karpuz kutlaması).
    // Boyutlar dünya birimi; çoğu meyve yarıçapıyla ölçeklenir.
    [Serializable]
    public class EffectsSettings
    {
        [Header("Kademe")]
        [Tooltip("Bu seviye ve üstü oluşunca güçlü efekt (8 = ananas).")]
        public int bigMergeMinLevel = 8;
        public float bigMultiplier = 2f;

        [Header("Meyve suyu damlaları")]
        public int dropletBase = 10;
        public float dropletPerLevel = 1.2f;
        public int dropletMax = 48;
        public Vector2 dropletSpeed = new Vector2(2.5f, 6f);
        public Vector2 dropletSize = new Vector2(0.09f, 0.2f);
        public Vector2 dropletLifetime = new Vector2(0.4f, 0.7f);
        public float dropletGravity = 1.6f;

        [Header("Sıçrama lekesi ve şok dalgası (meyve çapına oranla)")]
        public float splatScale = 2.1f;
        public float splatDuration = 0.35f;
        public float ringFrom = 0.8f;
        public float ringTo = 1.9f;
        public float ringDuration = 0.35f;

        [Header("Parıltı")]
        public int sparkleBase = 4;
        public float sparklePerLevel = 0.3f;
        public Vector2 sparkleSize = new Vector2(0.18f, 0.4f);
        public Color sparkleColor = new Color(1f, 0.97f, 0.8f);

        [Header("Squash & stretch (yeni meyve)")]
        public Vector2 squashFrom = new Vector2(1.3f, 0.72f);
        public float squashDuration = 0.45f;

        [Header("Uçan puan yazısı")]
        public float scoreRise = 0.9f;
        public float scoreDuration = 0.85f;
        public float scoreFontSize = 5f;
        public float scoreFontPerLevel = 0.35f;
        public Color scoreColor = Color.white;

        [Header("Kamera")]
        public float bigShake = 0.12f;

        [Header("Karpuz kutlaması")]
        public int confettiCount = 70;
        public Vector2 confettiSpeed = new Vector2(5f, 11f);
        public Color[] confettiColors =
        {
            new Color(1f, 0.42f, 0.45f), new Color(1f, 0.8f, 0.25f), new Color(0.45f, 0.82f, 0.45f),
            new Color(0.45f, 0.7f, 1f), new Color(0.85f, 0.55f, 1f), Color.white
        };
        public float flashScale = 10f;
        public float flashDuration = 0.5f;
        public float celebrationShake = 0.35f;
        public float celebrationFontSize = 9f;

        [Header("Sallama modu: vinyet")]
        [Tooltip("Vinyet bu renkler arasında döngüyle akar (şeker renkleri).")]
        public Color[] vignetteColors =
        {
            new Color(1f, 0.56f, 0.69f), new Color(1f, 0.69f, 0.4f), new Color(1f, 0.88f, 0.48f)
        };
        public float vignetteAlpha = 0.8f;
        public float vignetteCycle = 1.8f;
        [Tooltip("Nabız: opaklığın ne kadar dalgalandığı (0..1).")]
        public float vignettePulse = 0.25f;
        [Tooltip("İtki anında meyvelerin savrulduğu kenardaki parlama.")]
        public float edgeFlashAlpha = 1f;
        public float edgeFlashDuration = 0.35f;

        [Header("Sallama modu: itki efekti")]
        public int swooshMin = 3;
        public int swooshMax = 7;
        public Vector2 swooshLength = new Vector2(1.2f, 2.4f);
        public float swooshWidth = 0.34f;
        [Tooltip("Açık zeminde seçilsin diye sıcak şeker rengi.")]
        public Color swooshColor = new Color(1f, 0.66f, 0.42f);
        public float swooshTravel = 1.6f;
        public float swooshDuration = 0.3f;
        public float swooshAlpha = 0.8f;
        public int wallSparkles = 10;
        public Color wallSparkleColor = new Color(1f, 0.8f, 0.25f);
        public Vector2 wallSparkleSize = new Vector2(0.26f, 0.46f);
    }
}
