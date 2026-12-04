using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Oyunun ayarlanabilir tüm sayıları. Kodda sihirli sayı yerine buradan okunur.
    // Birimler: dünya birimi (1 birim = 100 px referans çözünürlükte), saniye.
    [CreateAssetMenu(menuName = "Meyve Kavanozu/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Header("Kare hızı")]
        [Tooltip("Hedef FPS. Android ekran yenilemesiyle sınırlar (60 Hz ekranda 60). " +
                 "Ayarlanmazsa Unity Android'de 30 FPS çalışır.")]
        public int maxFrameRate = 120;

        [Header("Kamera / ekran")]
        [Tooltip("Her ekran oranında yatayda görünecek dünya genişliği.")]
        public float targetWorldWidth = 10.8f;
        [Tooltip("En kısa ekranda (9:16) ortografik boyut.")]
        public float minOrthographicSize = 9.6f;
        [Tooltip("Uzun ekranlarda fazla yüksekliğin üste giden payı (0.5 = ortala).")]
        [Range(0f, 1f)] public float extraHeightTopShare = 0.5f;
        [Tooltip("Ekranın soldan kavanoza ayrılan payı; sağ sütun görevler için.")]
        [Range(0.5f, 1f)] public float playAreaWidthShare = 0.72f;

        [Header("Kavanoz")]
        public float jarCenterX = -1.5f;
        public float jarInnerWidth = 6.6f;
        public float jarInnerHeight = 12f;
        [Tooltip("Kavanoz ağzının (iç üst kenar) y konumu.")]
        public float jarRimY = 6f;
        public float wallThickness = 0.4f;
        [Tooltip("Kırmızı çizginin kavanoz ağzından ne kadar aşağıda olduğu.")]
        public float gameOverLineBelowRim = 0.3f;

        [Header("Nişan ve bırakma")]
        [Tooltip("Elde tutulan meyvenin merkezinin kavanoz ağzından yüksekliği.")]
        public float aimHeightAboveRim = 1f;
        public float dropCooldown = 0.5f;
        [Tooltip("Rastgele düşebilecek en büyük seviye (4 = portakal).")]
        public int maxSpawnLevel = 4;
        public float dashLength = 0.22f;
        public float dashGap = 0.16f;
        public float dashWidth = 0.05f;

        [Header("Meyve boyutları (seviye 0..10)")]
        public float[] fruitRadii = { 0.26f, 0.34f, 0.43f, 0.52f, 0.62f, 0.74f, 0.86f, 0.98f, 1.12f, 1.30f, 1.48f };

        [Header("Fizik")]
        public float fruitGravityScale = 2f;
        public float fruitDensity = 1f;
        public float fruitFriction = 0.2f;
        [Range(0f, 1f)] public float fruitBounciness = 0.05f;
        public float fruitLinearDamping = 0.05f;
        public float fruitAngularDamping = 0.3f;
        [Tooltip("Bu seviye ve altındaki meyvelerde Continuous çarpışma (tünelleme önlenir).")]
        public int continuousCollisionMaxLevel = 3;
        public float wallFriction = 0.2f;

        [Header("Birleşme ve animasyon")]
        public float mergeGrowDuration = 0.2f;
        [Range(0.1f, 1f)] public float mergeStartScale = 0.6f;
        public float spawnGrowDuration = 0.15f;

        [Header("Skor")]
        [Tooltip("Oluşan seviye n için puan = Üçgensel(n) × çarpan.")]
        public int scoreMultiplier = 1;
        [Tooltip("İki karpuz birleşip patlayınca verilen bonus.")]
        public int watermelonBonus = 100;

        [Header("Oyun sonu")]
        [Tooltip("Çizgi üstünde kesintisiz bu kadar kalan meyve oyunu bitirir.")]
        public float gameOverDelay = 2f;
        [Tooltip("Yeni bırakılan meyvenin sayılmadığı süre.")]
        public float newFruitGraceTime = 1f;
        [Tooltip("Uyarı yanıp sönme hızı (Hz).")]
        public float dangerBlinkRate = 4f;

        [Header("Görevler ve sallama hakkı")]
        public int activeQuestCount = 3;
        [Tooltip("Bu kadar görev tamamlanınca zorluk bir kademe artar.")]
        public int questsPerTier = 3;
        public int maxShakeCharges = 3;
        public int startShakeCharges = 0;
        [Tooltip("Tamamlanan kartın yerine yenisinin gelmesinden önceki süre (animasyon).")]
        public float questReplaceDelay = 0.9f;

        [Header("Sallama modu ve sensörler")]
        public ShakeSettings shake = new ShakeSettings();

        [Header("Görsel")]
        public BackgroundSettings background = new BackgroundSettings();
        public EffectsSettings fx = new EffectsSettings();

        // Kavanoz sınırları (iç yüzeyler).
        public float JarInnerLeft => jarCenterX - jarInnerWidth * 0.5f;
        public float JarInnerRight => jarCenterX + jarInnerWidth * 0.5f;
        public float JarFloorY => jarRimY - jarInnerHeight;
        public float GameOverLineY => jarRimY - gameOverLineBelowRim;
        public float AimY => jarRimY + aimHeightAboveRim;

        public float GetRadius(int level) => fruitRadii[Mathf.Clamp(level, 0, fruitRadii.Length - 1)];
    }
}
