using UnityEngine;

namespace MeyveKavanozu.Sensors
{
    // Sarsma algılama: lineer ivmenin (g) ekran düzlemindeki büyüklüğü eşiği aşınca itki.
    // Etkin eşik = eşik / hassasiyet. İki itki arasında en az cooldown saniye.
    // Güç (0..1): eşikte 0, eşiğin fullStrengthRatio katında 1.
    public sealed class ShakeDetector
    {
        float lastImpulseTime = float.NegativeInfinity;

        public float Threshold { get; set; }
        public float Sensitivity { get; set; } = 1f;
        public float Cooldown { get; set; }
        public float FullStrengthRatio { get; set; } = 2.5f;

        public float EffectiveThreshold => Threshold / Mathf.Max(0.1f, Sensitivity);
        public float LastMagnitude { get; private set; }

        public ShakeDetector(float threshold, float cooldown)
        {
            Threshold = threshold;
            Cooldown = cooldown;
        }

        public bool TryDetect(Vector2 linearAcceleration, float time, out Vector2 accelDirection, out float strength01)
        {
            accelDirection = Vector2.zero;
            strength01 = 0f;
            float m = linearAcceleration.magnitude;
            LastMagnitude = m;

            float thr = EffectiveThreshold;
            if (m < thr || time - lastImpulseTime < Cooldown) return false;

            lastImpulseTime = time;
            accelDirection = linearAcceleration / m;
            strength01 = Strength(m, thr, FullStrengthRatio);
            return true;
        }

        public void Reset() => lastImpulseTime = float.NegativeInfinity;

        public static float Strength(float magnitude, float threshold, float fullRatio)
        {
            float span = threshold * Mathf.Max(0.01f, fullRatio - 1f);
            return Mathf.Clamp01((magnitude - threshold) / span);
        }
    }

    // Yedek: sensör yoksa ekranda hızlı kaydırma itki üretir.
    // Hız ekran yüksekliği/saniye cinsinden (çözünürlükten bağımsız).
    public sealed class SwipeShakeDetector
    {
        float lastImpulseTime = float.NegativeInfinity;
        Vector2 lastPos;
        bool tracking;

        public float Threshold { get; set; }          // ekran yüksekliği / sn
        public float Cooldown { get; set; }
        public float FullStrengthRatio { get; set; } = 3f;
        public float LastSpeed { get; private set; }

        public SwipeShakeDetector(float threshold, float cooldown)
        {
            Threshold = threshold;
            Cooldown = cooldown;
        }

        // Her kare çağrılır. Dönen yön ekran yönüdür (y yukarı) → dünya yönüyle aynı.
        public bool Update(bool pressed, Vector2 positionPx, float screenHeightPx, float time, float dt,
            out Vector2 direction, out float strength01)
        {
            direction = Vector2.zero;
            strength01 = 0f;
            if (!pressed || dt <= 0f || screenHeightPx <= 0f)
            {
                tracking = pressed;
                lastPos = positionPx;
                LastSpeed = 0f;
                return false;
            }

            if (!tracking)
            {
                tracking = true;
                lastPos = positionPx;
                return false;
            }

            Vector2 v = (positionPx - lastPos) / dt / screenHeightPx;
            lastPos = positionPx;
            float speed = v.magnitude;
            LastSpeed = speed;
            if (speed < Threshold || time - lastImpulseTime < Cooldown) return false;

            lastImpulseTime = time;
            direction = v / speed;
            strength01 = ShakeDetector.Strength(speed, Threshold, FullStrengthRatio);
            return true;
        }
    }
}
