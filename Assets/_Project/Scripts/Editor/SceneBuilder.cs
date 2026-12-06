using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MeyveKavanozu.EditorTools
{
    // Boot / MainMenu / Game sahnelerini sıfırdan üretir ve Build Settings'e ekler.
    // Sahne YAML'ı elle düzenlenmez; bu betik her zaman yeniden çalıştırılabilir.
    public static class SceneBuilder
    {
        public const string SceneFolder = "Assets/_Project/Scenes";
        public static readonly string[] SceneNames = { "Boot", "MainMenu", "Game" };

        // Kamera temizleme rengi (arka plan gradyanı her şeyi kaplar; yalnızca yedek).
        static readonly Color Background = new Color(1f, 0.93f, 0.85f);

        [MenuItem("Tools/Build/Scenes (Boot, MainMenu, Game)")]
        public static void BuildAll()
        {
            // Not: diyalog açmaz (CLI'dan da çağrılabilsin); açık sahnedeki kaydedilmemiş değişiklikler atılır.
            ProjectSetup.CreateFolders();
            UiArtInstaller.Install();          // UI atlas, font, tema (tekrar çalıştırılabilir)
            CreditsExporter.Export();
            AudioInstaller.Install();          // mixer + AudioLibrary (tekrar çalıştırılabilir)
            MenuSceneBuilder.BuildBoot();
            MenuSceneBuilder.BuildMainMenu();
            GameSceneBuilder.BuildGameScene();

            EditorBuildSettings.scenes = SceneNames
                .Select(n => new EditorBuildSettingsScene($"{SceneFolder}/{n}.unity", true))
                .ToArray();

            EditorSceneManager.OpenScene($"{SceneFolder}/{SceneNames[0]}.unity");
            Debug.Log("[SceneBuilder] Sahneler üretildi ve Build Settings'e eklendi.");
        }

        internal static GameObject CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9.6f; // 1080x1920 referansta 100 px = 1 birim
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Background;

            go.AddComponent<UniversalAdditionalCameraData>();
            go.AddComponent<AudioListener>();
            return go;
        }

        internal static void CreateGlobalLight()
        {
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }
    }
}
