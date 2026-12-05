using System;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Sensors
{
    // Sensörün neden açık tutulduğu (birden fazla neden aynı anda olabilir).
    [Flags]
    public enum SensorDemand
    {
        None = 0,
        Charges = 1,    // sallama hakkı var → filtreler ısınsın, mod başında değerler hazır olsun
        ShakeMode = 2,  // mod sürüyor
        Debug = 4,      // debug paneli açık (yalnızca development build)
        Calibration = 8 // Ayarlar > Kalibre et sürüyor
    }

    // Sensör sağlayıcısının sahibi ve yaşam döngüsü: en az bir talep varsa ve uygulama
    // arka planda değilse açık, aksi halde kapalı (pil). Her kare sağlayıcıyı günceller.
    // Sallama ayarlarının çalışma anı kopyası da burada (debug paneli bunu değiştirir).
    public class SensorHub : MonoBehaviour
    {
        [SerializeField] GameConfig config;

        SensorDemand demand;
        bool appPaused;

        public ISensorProvider Provider { get; private set; }
        public ShakeSettings Settings { get; private set; }
        public SensorDemand Demand => demand;

        public event Action<bool> OnEnabledChanged;

        void Awake()
        {
            Settings = config.shake.Clone();
            Provider = SensorProviderFactory.Create(() => Settings);
        }

        void Update()
        {
            if (Provider.IsEnabled) Provider.Tick(Time.unscaledDeltaTime);
        }

        void OnDisable()
        {
            if (Provider != null && Provider.IsEnabled)
            {
                Provider.Disable();
                OnEnabledChanged?.Invoke(false);
            }
        }

        void OnApplicationPause(bool paused) => HandlePause(paused);

        // Uygulama arka plana geçince sensörler kapanır, dönünce talep varsa yeniden açılır.
        public void HandlePause(bool paused)
        {
            appPaused = paused;
            Apply();
        }

        public void SetDemand(SensorDemand d, bool on)
        {
            demand = on ? demand | d : demand & ~d;
            Apply();
        }

        // Ayarlar dışarıdan değiştirildiyse (debug paneli: Sıfırla / Yükle).
        public void ReplaceSettings(ShakeSettings s) => Settings = s;

        void Apply()
        {
            if (!isActiveAndEnabled) return;
            bool want = demand != SensorDemand.None && !appPaused;
            if (want == Provider.IsEnabled) return;
            if (want) Provider.Enable();
            else Provider.Disable();
            OnEnabledChanged?.Invoke(want);
        }
    }

    public static class SensorProviderFactory
    {
        // Editor'da otomatik simülasyon; cihazda gerçek sensörler.
        public static ISensorProvider Create(Func<ShakeSettings> settings) =>
            Application.isEditor
                ? new SimulatedSensorProvider(settings)
                : new DeviceSensorProvider(settings);
    }
}
