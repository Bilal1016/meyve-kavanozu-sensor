using UnityEditor;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Faz 0 proje kurulumu: klasör yapısı ve oyuncu ayarları.
    // Tekrar çalıştırılması güvenlidir (idempotent).
    public static class ProjectSetup
    {
        const string Root = "Assets/_Project";

        static readonly string[] Folders =
        {
            "Scripts", "Scripts/Core", "Scripts/Gameplay", "Scripts/Sensors", "Scripts/Quests",
            "Scripts/UI", "Scripts/Audio", "Scripts/Data", "Scripts/Editor",
            "Prefabs", "Scenes", "Data", "Art", "Audio", "Fonts"
        };

        [MenuItem("Tools/Build/Project Folders")]
        public static void CreateFolders()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                AssetDatabase.CreateFolder("Assets", "_Project");

            foreach (var rel in Folders)
            {
                var path = $"{Root}/{rel}";
                if (AssetDatabase.IsValidFolder(path)) continue;
                var slash = path.LastIndexOf('/');
                AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Klasör yapısı hazır.");
        }

        [MenuItem("Tools/Build/Player Settings (Portrait + Android)")]
        public static void ApplyPlayerSettings()
        {
            // Sadece dikey ekran; telefon eğilince ekran dönmemeli (sallama modu için şart).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Yalnızca yeni Input System (eski Input Manager kapalı).
            var so = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var handler = so.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue != 1)
            {
                handler.intValue = 1;
                so.ApplyModifiedProperties();
                Debug.LogWarning("[ProjectSetup] Input System değiştirildi; Editor yeniden başlatılmalı.");
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectSetup] Portrait kilidi ve Input System ayarlandı.");
        }

        // SpriteAtlas'ların paketlenmesi için (Faz 3): Edit > Project Settings > Editor > Sprite Packer Mode.
        public static void EnableSpriteAtlasV2()
        {
            if (EditorSettings.spritePackerMode == SpritePackerMode.SpriteAtlasV2) return;
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            Debug.Log("[ProjectSetup] Sprite Packer Mode = Sprite Atlas V2 (Enabled).");
        }

        [MenuItem("Tools/Build/Switch Target To Android")]
        public static void SwitchToAndroid()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                Debug.Log("[ProjectSetup] Hedef zaten Android.");
                return;
            }
            EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android);
            Debug.Log("[ProjectSetup] Android'e geçiş başlatıldı.");
        }
    }
}
