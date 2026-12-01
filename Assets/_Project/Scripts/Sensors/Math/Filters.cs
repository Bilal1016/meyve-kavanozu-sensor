using UnityEngine;

namespace MeyveKavanozu.Sensors
{
    // Üstel alçak geçiren filtre. α = 1 − e^(−dt/τ) → sonuç kare hızından bağımsızdır
    // (30 FPS ile 60 FPS aynı sürede aynı değere yaklaşır). τ: zaman sabiti (saniye).
    public sealed class LowPassFilter
    {
        Vector3 value;
        bool initialized;

        public float TimeConstant { get; set; }
        public Vector3 Value => value;
        public bool IsInitialized => initialized;

        public LowPassFilter(float timeConstant) => TimeConstant = timeConstant;

        public Vector3 Update(Vector3 input, float dt)
        {
            if (!initialized)
            {
                value = input; // ilk örnekte sıçrama olmasın
                initialized = true;
                return value;
            }
            value += (input - value) * Alpha(dt, TimeConstant);
            return value;
        }

        public void Reset() => initialized = false;

        public static float Alpha(float dt, float timeConstant)
        {
            if (dt <= 0f) return 0f;
            if (timeConstant <= 1e-5f) return 1f;
            return 1f - Mathf.Exp(-dt / timeConstant);
        }
    }

    // Yüksek geçiren = girdi − alçak geçiren. İvmeölçerden yerçekimini ayırıp yalnızca ani hareketi bırakır.
    public sealed class HighPassFilter
    {
        readonly LowPassFilter low;

        public HighPassFilter(float timeConstant) => low = new LowPassFilter(timeConstant);

        public float TimeConstant
        {
            get => low.TimeConstant;
            set => low.TimeConstant = value;
        }

        public Vector3 Update(Vector3 input, float dt) => input - low.Update(input, dt);

        public void Reset() => low.Reset();
    }

    public static class SensorMath
    {
        public const float StandardGravity = 9.81f;

        // Sensör m/s² veriyorsa (yerçekimi büyüklüğü ~9.8) g'ye çevirme katsayısı; zaten g ise 1.
        public static float UnitScale(float gravityMagnitude) =>
            gravityMagnitude > 4f ? 1f / StandardGravity : 1f;

        // Platforma göre eksen işaret düzeltmesi.
        public static Vector3 Correct(Vector3 v, bool invertX, bool invertY) =>
            new Vector3(invertX ? -v.x : v.x, invertY ? -v.y : v.y, v.z);

        // İtki yönü. Varsayılan eylemsizlik: telefon sağa ivmelenince içerik kavanoza göre sola savrulur.
        public static Vector2 ImpulseDirection(Vector2 linearAcceleration, bool followDevice)
        {
            var d = linearAcceleration.sqrMagnitude > 1e-8f ? linearAcceleration.normalized : Vector2.zero;
            return followDevice ? d : -d;
        }
    }
}
