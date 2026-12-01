using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Development build'deki IMGUI debug panelinin ekranda kapladığı alan.
    // EventSystem IMGUI'yi görmediği için oyun girdisi (meyve bırakma) bu alanı kendisi yok sayar.
    // Sürüm build'inde panel yok → alan hep boş.
    public static class DevOverlay
    {
        // Ekran pikseli, y aşağıdan yukarı (Pointer koordinatları gibi).
        public static Rect ScreenRect { get; set; }

        public static bool Contains(Vector2 screenPos) =>
            ScreenRect.width > 0f && ScreenRect.Contains(screenPos);
    }
}
