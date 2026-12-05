using UnityEngine;

namespace MeyveKavanozu.Sensors
{
    // Eğim kalibrasyonu: oyuncu telefonu rahat tuttuğu gibi "düz" tutar, bu konumdaki yerçekimi yönü
    // "aşağı" kabul edilir. Ekran düzlemindeki yerçekimi açısının dikten (−90°) sapması ortalanır,
    // ±MaxOffset ile sınırlanır; sallamada cihaz yerçekimi bu kadar ters döndürülerek kullanılır.
    public sealed class TiltCalibration
    {
        public const float MaxOffsetDeg = 35f;
        public const float DownDeg = -90f;

        public enum Result { Pending, Ok, TooFlat, TooFew }

        readonly float flatThreshold;
        readonly int minSamples;
        Vector2 sum;   // birim vektörlerin toplamı (açı ortalaması için)
        int samples, flat;

        public TiltCalibration(float flatThreshold = 0.3f, int minSamples = 20)
        {
            this.flatThreshold = flatThreshold;
            this.minSamples = minSamples;
        }

        public int Samples => samples;

        public void Add(Vector2 deviceGravity)
        {
            float m = deviceGravity.magnitude;
            if (m < flatThreshold) { flat++; return; }
            sum += deviceGravity / m;
            samples++;
        }

        // Örneklerin yarısından fazlası "düz" ise telefon masada yatıyor demektir.
        public Result Finish(out float offsetDeg)
        {
            offsetDeg = 0f;
            if (flat > samples) return Result.TooFlat;
            if (samples < minSamples) return Result.TooFew;
            float avg = Mathf.Atan2(sum.y, sum.x) * Mathf.Rad2Deg;
            offsetDeg = Mathf.Clamp(Mathf.DeltaAngle(DownDeg, avg), -MaxOffsetDeg, MaxOffsetDeg);
            return Result.Ok;
        }

        // Cihaz yerçekimini kalibrasyona göre döndürür (offset kadar geri).
        public static Vector2 Apply(Vector2 deviceGravity, float offsetDeg)
        {
            if (offsetDeg == 0f) return deviceGravity;
            float a = -offsetDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(deviceGravity.x * c - deviceGravity.y * s, deviceGravity.x * s + deviceGravity.y * c);
        }
    }
}
