using System;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Kısa titreşim. Android'de JNI ile (Handheld.Vibrate süre ayarına izin vermez ve uzundur):
    //   API 31+ : VibratorManager.getDefaultVibrator()
    //   API 26+ : VibrationEffect.createOneShot(ms, DEFAULT_AMPLITUDE)
    //   API 25  : eski Vibrator.vibrate(long)
    // VIBRATE izni manifest'e Editor betiğiyle eklenir (AndroidManifestPostprocessor).
    // Titreşim ayarı kapalıysa hiçbir JNI çağrısı yapılmaz.
    public static class Haptics
    {
        public static bool Enabled => SaveData.VibrationEnabled;

        public static void Vibrate(int milliseconds)
        {
            if (milliseconds <= 0 || !Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            AndroidVibrate(milliseconds);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const int DefaultAmplitude = -1; // VibrationEffect.DEFAULT_AMPLITUDE

        static bool initialized, failed;
        static int sdk;
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;

        static void AndroidVibrate(int ms)
        {
            if (failed) return;
            try
            {
                if (!initialized) Init();
                if (vibrator == null) return;

                if (sdk >= 26)
                {
                    using var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, DefaultAmplitude);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", (long)ms);
                }
            }
            catch (Exception e)
            {
                failed = true; // bir kez logla, sonra sessizce kapat
                Debug.LogWarning($"[Haptics] Titreşim kapatıldı: {e.Message}");
            }
        }

        static void Init()
        {
            initialized = true;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                sdk = version.GetStatic<int>("SDK_INT");

            var activity = UnityEngine.Android.AndroidApplication.currentActivity;
            if (sdk >= 31)
            {
                using var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager");
                vibrator = manager?.Call<AndroidJavaObject>("getDefaultVibrator");
            }
            else
            {
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }

            if (vibrator != null && !vibrator.Call<bool>("hasVibrator"))
            {
                vibrator.Dispose();
                vibrator = null;
            }
            if (sdk >= 26) effectClass = new AndroidJavaClass("android.os.VibrationEffect");
            Debug.Log($"[Haptics] SDK {sdk}, titreşim motoru: {(vibrator != null ? "var" : "yok")}");
        }
#endif
    }
}
