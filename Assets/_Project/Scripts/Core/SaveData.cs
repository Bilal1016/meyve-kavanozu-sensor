using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Kalıcı kayıt (PlayerPrefs). Tüm anahtarlar burada tek yerde.
    public static class SaveData
    {
        const string BestScoreKey = "best_score";
        const string ShakeSensitivityKey = "shake_sensitivity";
        const string DevShakeSettingsKey = "dev_shake_settings"; // yalnızca development build

        public static int BestScore
        {
            get => PlayerPrefs.GetInt(BestScoreKey, 0);
            set => PlayerPrefs.SetInt(BestScoreKey, value);
        }

        // Ayarlar ekranı Faz 4'te. Oyuncunun sallama hassasiyeti (1 = varsayılan; büyüdükçe daha hafif sallama yeter).
        public static float ShakeSensitivity
        {
            get => PlayerPrefs.GetFloat(ShakeSensitivityKey, 1f);
            set => PlayerPrefs.SetFloat(ShakeSensitivityKey, value);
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
