using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Kalıcı kayıt (PlayerPrefs). Tüm anahtarlar burada tek yerde.
    public static class SaveData
    {
        const string BestScoreKey = "best_score";

        public static int BestScore
        {
            get => PlayerPrefs.GetInt(BestScoreKey, 0);
            set => PlayerPrefs.SetInt(BestScoreKey, value);
        }

        public static void Flush() => PlayerPrefs.Save();
    }
}
