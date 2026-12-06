using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > App Icons: ArtGen'in ürettiği ikonları (Art/Icon) PlayerSettings'e atar.
    // Yalnızca ikon alanları değişir. iOS boyutlarını Unity varsayılan 1024 ikondan kendisi üretir.
    public static class AppIconInstaller
    {
        const string Dir = "Assets/_Project/Art/Icon/";

        [MenuItem("Tools/Build/App Icons")]
        public static void Install()
        {
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { Load("Icon1024") }, IconKind.Any);
            Assign(AndroidPlatformIconKind.Adaptive, Load("AdaptiveBackground"), Load("AdaptiveForeground"));
            // Round/Legacy kullanımdan kalkıyor ama min SDK 25 (Android 7.1) bunları kullanır.
#pragma warning disable CS0618
            Assign(AndroidPlatformIconKind.Round, Load("Round"));
            Assign(AndroidPlatformIconKind.Legacy, Load("Legacy"));
#pragma warning restore CS0618
            AssetDatabase.SaveAssets();
            Debug.Log("[AppIconInstaller] Uygulama ikonları atandı.");
        }

        static void Assign(PlatformIconKind kind, params Texture2D[] layers)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var icon in icons) icon.SetTextures(layers.ToArray());
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        static Texture2D Load(string name)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + name + ".png");
            if (t == null) throw new System.IO.FileNotFoundException("Önce: python artgen.py icon", Dir + name);
            return t;
        }
    }
}
