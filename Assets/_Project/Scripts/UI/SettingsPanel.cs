using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Sensors;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Ayarlar: müzik ve efekt sesi (AudioManager anında uygular), eğim hassasiyeti, kalibrasyon, lisanslar.
    // Değerler anında SaveData'ya yazılır, panel kapanınca diske kaydedilir.
    // Kalibrasyon: Game sahnesinde SensorHub'ın sağlayıcısı kullanılır (aynı sensörü iki sağlayıcı
    // açıp kapatmasın); ana menüde panel kendi sağlayıcısını kısa süre için açar.
    public class SettingsPanel : MonoBehaviour
    {
        const float CalibrateSeconds = 1.2f;

        [SerializeField] UiPanel panel;
        [SerializeField] GameConfig config;
        [SerializeField] SensorHub hub;             // yalnızca Game sahnesinde
        [SerializeField] CreditsPanel credits;
        [SerializeField] Slider music, sfx, sensitivity;
        [SerializeField] TextMeshProUGUI musicValue, sfxValue, sensitivityValue;
        [SerializeField] Button calibrateButton, resetCalibrationButton, creditsButton, closeButton;
        [SerializeField] TextMeshProUGUI calibrateStatus;
        [SerializeField] Image calibrateProgress;   // Filled

        ISensorProvider ownProvider;
        TiltCalibration calibration;
        float calibrateEnd;

        public bool IsOpen => panel.IsOpen;

        void Awake()
        {
            music.SetValueWithoutNotify(SaveData.MusicVolume);
            sfx.SetValueWithoutNotify(SaveData.SfxVolume);
            sensitivity.SetValueWithoutNotify(SaveData.ShakeSensitivity);
            music.onValueChanged.AddListener(v => { SaveData.MusicVolume = v; Labels(); UiSignals.RaiseVolumeChanged(); });
            sfx.onValueChanged.AddListener(v => { SaveData.SfxVolume = v; Labels(); UiSignals.RaiseVolumeChanged(); });
            sensitivity.onValueChanged.AddListener(v =>
            {
                SaveData.ShakeSensitivity = Mathf.Round(v * 10f) / 10f; // 0.1 adım
                Labels();
            });
            calibrateButton.onClick.AddListener(StartCalibration);
            resetCalibrationButton.onClick.AddListener(() =>
            {
                SaveData.TiltOffsetDeg = 0f;
                ShowCalibration("Kalibrasyon sıfırlandı.");
            });
            creditsButton.onClick.AddListener(credits.Open);
            closeButton.onClick.AddListener(Close);
            calibrateProgress.fillAmount = 0f;
            Labels();
            ShowCalibration(null);
        }

        public void Open()
        {
            Labels();
            ShowCalibration(null);
            panel.Open();
        }

        void Close()
        {
            if (credits.IsOpen) return;
            StopCalibration();
            SaveData.Flush();
            panel.Close();
        }

        void OnDisable() => StopCalibration();

        void Labels()
        {
            musicValue.text = $"%{Mathf.RoundToInt(SaveData.MusicVolume * 100f)}";
            sfxValue.text = $"%{Mathf.RoundToInt(SaveData.SfxVolume * 100f)}";
            sensitivityValue.text = $"×{SaveData.ShakeSensitivity:0.0}";
        }

        void ShowCalibration(string message)
        {
            if (message == null)
            {
                float off = SaveData.TiltOffsetDeg;
                message = Mathf.Abs(off) < 0.5f ? "Kalibre edilmedi (dik tutuş)." : $"Kayıtlı açı: {off:+0;-0}°";
            }
            calibrateStatus.text = message;
        }

        // ---------------- Kalibrasyon ----------------

        ISensorProvider Provider => hub != null ? hub.Provider : ownProvider;

        void StartCalibration()
        {
            if (calibration != null) return;
            if (hub != null) hub.SetDemand(SensorDemand.Calibration, true);
            else
            {
                var s = config.shake.Clone();
                ownProvider = SensorProviderFactory.Create(() => s);
                ownProvider.Enable();
            }
            calibration = new TiltCalibration(config.shake.flatThreshold);
            calibrateEnd = Time.unscaledTime + CalibrateSeconds;
            calibrateButton.interactable = false;
            ShowCalibration("Telefonu rahat tuttuğun gibi sabit tut…");
        }

        void Update()
        {
            if (calibration == null) return;
            var p = Provider;
            if (ownProvider != null) ownProvider.Tick(Time.unscaledDeltaTime); // hub kendisi günceller
            if (p != null && p.HasTilt) calibration.Add(p.Gravity);
            calibrateProgress.fillAmount = 1f - Mathf.Clamp01((calibrateEnd - Time.unscaledTime) / CalibrateSeconds);
            if (Time.unscaledTime < calibrateEnd) return;

            bool noSensor = p == null || !p.HasTilt;
            var result = calibration.Finish(out float offset);
            StopCalibration();
            if (noSensor) ShowCalibration("Eğim sensörü bulunamadı.");
            else if (result == TiltCalibration.Result.TooFlat) ShowCalibration("Telefon düz yatıyor: biraz kaldırıp tekrar dene.");
            else if (result != TiltCalibration.Result.Ok) ShowCalibration("Ölçüm alınamadı, tekrar dene.");
            else
            {
                SaveData.TiltOffsetDeg = offset;
                SaveData.Flush();
                ShowCalibration(Mathf.Abs(offset) < 0.5f ? "Tamam! Telefon zaten dik." : $"Tamam! Kayıtlı açı: {offset:+0;-0}°");
            }
        }

        void StopCalibration()
        {
            if (calibration == null) return;
            calibration = null;
            calibrateProgress.fillAmount = 0f;
            calibrateButton.interactable = true;
            if (hub != null) hub.SetDemand(SensorDemand.Calibration, false);
            if (ownProvider != null)
            {
                ownProvider.Disable();
                ownProvider = null;
            }
        }
    }
}
