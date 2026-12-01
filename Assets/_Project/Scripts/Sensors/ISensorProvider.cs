using UnityEngine;

namespace MeyveKavanozu.Sensors
{
    // Sensör kaynağı. Gerçek cihaz ya da Editor simülasyonu; oyun kodu farkı bilmez.
    // Tüm ivmeler g biriminde, ekran düzleminde (x sağ, y yukarı; dik tutulan telefonda yerçekimi ≈ (0, −1)).
    public interface ISensorProvider
    {
        string Name { get; }
        bool IsEnabled { get; }

        bool HasTilt { get; }   // yerçekimi yönü okunabiliyor mu
        bool HasShake { get; }  // lineer ivme okunabiliyor mu
        bool HasGyro { get; }

        Vector3 RawGravity { get; }          // düzeltilmiş, g (debug için z dahil)
        Vector2 Gravity { get; }
        Vector2 LinearAcceleration { get; }
        float AngularVelocityZ { get; }      // rad/sn

        string SourceInfo { get; }           // hangi sensörlerin kullanıldığı (debug)
        float UnitScale { get; }             // 1 = g; 1/9.81 = m/s² geldi ve çevrildi

        void Enable();
        void Disable();
        void Tick(float dt);
    }
}
