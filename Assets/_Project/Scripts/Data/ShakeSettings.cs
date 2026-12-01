using System;
using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Platforma göre sensör eksen işaret düzeltmesi.
    [Serializable]
    public class AxisCorrection
    {
        public bool invertX;
        public bool invertY;
    }

    // Sallama modu ve sensör ayarları. GameConfig içinde durur; çalışma anında kopyalanır
    // (debug paneli kopyayı değiştirir, asset bozulmaz).
    [Serializable]
    public class ShakeSettings
    {
        [Header("Süreler")]
        public float duration = 5f;
        [Tooltip("Bitişte yerçekiminin normale dönme süresi.")]
        public float gravityReturnDuration = 0.5f;
        [Tooltip("Mod bittikten sonra oyun sonu kontrolünün beklediği süre.")]
        public float overflowGraceAfter = 1.5f;

        [Header("Eğim → yerçekimi")]
        [Tooltip("|(x,y)| bu değerin (g) altındaysa telefon düz sayılır, önceki yön korunur.")]
        public float flatThreshold = 0.3f;
        [Tooltip("Yerçekimi yönünün dönme hızı (1/sn).")]
        public float gravitySmoothSpeed = 8f;

        [Header("Sarsma → itki")]
        [Tooltip("Lineer ivme eşiği (g). Etkin eşik = eşik / hassasiyet.")]
        public float shakeThreshold = 1.2f;
        public float sensitivity = 1f;
        public float impulseCooldown = 0.15f;
        [Tooltip("Eşikte / tam güçte meyvelere verilen hız değişimi (birim/sn).")]
        public float impulseMinDeltaV = 3f;
        public float impulseMaxDeltaV = 9f;
        [Tooltip("Tam güç, eşiğin bu katında.")]
        public float fullStrengthRatio = 2.5f;
        [Tooltip("İtkiye eklenen rastgele bileşen (itkinin oranı).")]
        [Range(0f, 1f)] public float impulseRandom = 0.25f;
        [Tooltip("Kapalı: eylemsizlik (meyveler telefonun ivmesinin tersine savrulur). Açık: telefonla aynı yön.")]
        public bool invertImpulse;

        [Header("Jiroskop")]
        public bool useGyroTorque = true;
        public float gyroTorque = 0.05f;

        [Header("Fizik sınırı")]
        [Tooltip("Sallama sırasında meyve hızı üst sınırı (duvardan geçmesin).")]
        public float maxSpeed = 16f;

        [Header("Yedek ivmeölçer filtreleri")]
        [Tooltip("GravitySensor yoksa: ivmeölçer alçak geçiren zaman sabiti (sn).")]
        public float gravityLowPassTau = 0.15f;
        [Tooltip("LinearAccelerationSensor yoksa: yüksek geçiren zaman sabiti (sn).")]
        public float linearHighPassTau = 0.3f;

        [Header("Swipe yedeği (sensör yoksa)")]
        [Tooltip("Ekran yüksekliği / sn.")]
        public float swipeThreshold = 2.5f;

        [Header("Platform eksenleri")]
        public AxisCorrection android = new AxisCorrection();
        public AxisCorrection ios = new AxisCorrection();

        [Header("Geri bildirim")]
        public float cameraShakeAmount = 0.12f;
        public int vibrationMs = 25;
        public float vibrationMinInterval = 0.12f;

        [Header("Kapak")]
        [Tooltip("Kapak tavanının kavanoz ağzından yüksekliği.")]
        public float lidExtraHeight = 1f;

        public AxisCorrection CurrentAxes =>
            Application.platform == RuntimePlatform.IPhonePlayer ? ios : android;

        // Derin kopya (iç içe sınıflar dahil).
        public ShakeSettings Clone() => JsonUtility.FromJson<ShakeSettings>(JsonUtility.ToJson(this));
    }
}
