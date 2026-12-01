using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > Android Dev APK: cihaz testi için development build (debug paneli dahil).
    // Faz 2: yalnızca Game sahnesi (Boot/MainMenu Faz 4'te dolacak). ProjectSettings değiştirilmez.
    public static class AndroidDevBuild
    {
        public const string OutputPath = "Builds/Android/MeyveKavanozu-dev.apk";
        const string GameScene = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("Tools/Build/Android Dev APK")]
        public static void BuildMenu() => Build();

        // Artımlı build, önceki Gradle projesinin manifest'ini yeniden kullanabilir
        // (ör. kaldırılan bir izin APK'da kalır). Manifest/izin değişince temiz build alın.
        [MenuItem("Tools/Build/Android Dev APK (Clean)")]
        public static void BuildCleanMenu() => Build(clean: true);

        public static string Build(bool clean = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            EditorUserBuildSettings.buildAppBundle = false; // APK (adb install için)

            var options = new BuildPlayerOptions
            {
                scenes = new[] { GameScene },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development | (clean ? BuildOptions.CleanBuildCache : BuildOptions.None)
            };

            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string msg = $"{s.result}: {s.outputPath} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalTime.TotalSeconds:0} sn, {s.totalErrors} hata, {s.totalWarnings} uyarı)";
            if (s.result == BuildResult.Succeeded) Debug.Log($"[AndroidDevBuild] {msg}");
            else Debug.LogError($"[AndroidDevBuild] {msg}");
            return msg;
        }
    }
}
