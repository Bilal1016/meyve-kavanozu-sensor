using MeyveKavanozu.Core;
using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Kök RectTransform'u ekranın güvenli alanına (çentik, yuvarlak köşe dışı) uydurur.
    // Tam ekran katmanlar (karartma, vinyet) bunun dışında kalır.
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        Vector2Int lastScreen;

        void OnEnable() => Apply();

        void Update()
        {
            if (ScreenSafeArea.Get() != last || lastScreen.x != Screen.width || lastScreen.y != Screen.height)
                Apply();
        }

        void Apply()
        {
            var r = ScreenSafeArea.Get();
            last = r;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height);
            rt.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
