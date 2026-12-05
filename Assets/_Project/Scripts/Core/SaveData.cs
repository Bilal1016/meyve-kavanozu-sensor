using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Kalıcı kayıt (PlayerPrefs). Tüm anahtarlar burada tek yerde.
    public static class SaveData
    {
        const string BestScoreKey = "best_score";
        const string ShakeSensitivityKey = "shake_sensitivity";
        const string MusicVolumeKey = "music_volume";
        const string SfxVolumeKey = "sfx_volume";
        const string TiltOffsetKey = "tilt_offset_deg";
        const string ShakeTutorialKey = "shake_tutorial_seen";
        const string DevShakeSettingsKey = "dev_shake_settings"; // yalnızca development build

        public static int BestScore
        {
            get => PlayerPrefs.GetInt(BestScoreKey, 0);
            set => PlayerPrefs.SetInt(BestScoreKey, value);
        }

        // Oyuncunun sallama hassasiyeti (1 = varsayılan; büyüdükçe daha hafif sallama yeter). Ayarlar ekranı.
        public static float ShakeSensitivity
        {
            get => PlayerPrefs.GetFloat(ShakeSensitivityKey, 1f);
            set => PlayerPrefs.SetFloat(ShakeSensitivityKey, value);
        }

        // Ses seviyeleri 0..1 (ses sistemi Faz 5'te bunları okur).
        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicVolumeKey, 0.8f);
            set => PlayerPrefs.SetFloat(MusicVolumeKey, value);
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxVolumeKey, 1f);
            set => PlayerPrefs.SetFloat(SfxVolumeKey, value);
        }

        // Kalibrasyon: oyuncunun rahat tutuşunda yerçekimi yönünün dikten sapması (derece).
        public static float TiltOffsetDeg
        {
            get => PlayerPrefs.GetFloat(TiltOffsetKey, 0f);
            set => PlayerPrefs.SetFloat(TiltOffsetKey, value);
        }

        public static bool ShakeTutorialSeen
        {
            get => PlayerPrefs.GetInt(ShakeTutorialKey, 0) == 1;
            set => PlayerPrefs.SetInt(ShakeTutorialKey, value ? 1 : 0);
        }

        // Debug panelinde cihazda ayarlanan sallama değerleri (JSON).
        public static string DevShakeSettings
        {
            get => PlayerPrefs.GetString(DevShakeSettingsKey, "");
            set => PlayerPrefs.SetString(DevShakeSettingsKey, value);
        }

        public static void DeleteDevShakeSettings() => PlayerPrefs.DeleteKey(DevShakeSettingsKey);

        public static void Flush() => PlayerPrefs.Save();
    }
}
