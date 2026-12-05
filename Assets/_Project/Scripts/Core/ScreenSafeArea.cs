using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Çentik/yuvarlak köşe güvenli alanı. Editor ve development build'de ekran görüntüsü/test için
    // sahte kenar payı verilebilir (DebugInsets, piksel: sol, alt, sağ, üst).
    public static class ScreenSafeArea
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static Vector4 DebugInsets;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => DebugInsets = Vector4.zero;
#endif

        public static Rect Get()
        {
            var r = Screen.safeArea;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DebugInsets != Vector4.zero)
                r = Rect.MinMaxRect(DebugInsets.x, DebugInsets.y, Screen.width - DebugInsets.z, Screen.height - DebugInsets.w);
#endif
            return r;
        }

        // Üstteki güvenli olmayan bant, ekran yüksekliğinin oranı olarak (0..1).
        public static float TopInset01()
        {
            if (Screen.height <= 0) return 0f;
            return Mathf.Clamp01((Screen.height - Get().yMax) / Screen.height);
        }
    }
}
