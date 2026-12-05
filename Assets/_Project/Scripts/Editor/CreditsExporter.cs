using System.IO;
using MeyveKavanozu.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // CREDITS.md (proje kökü) → Data/Credits.txt (TMP zengin metni, TextAsset).
    // Sahne kurucularında ve her build'den önce çalışır: Lisanslar ekranı CREDITS.md ile hep aynı kalır.
    public class CreditsExporter : IPreprocessBuildWithReport
    {
        public const string OutputPath = "Assets/_Project/Data/Credits.txt";
        const string SourcePath = "CREDITS.md";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => Export();

        [MenuItem("Tools/Build/Credits Text")]
        public static void Export()
        {
            if (!File.Exists(SourcePath))
            {
                Debug.LogWarning("[CreditsExporter] CREDITS.md bulunamadı.");
                return;
            }
            string text = CreditsFormatter.ToRichText(File.ReadAllText(SourcePath));
            // Değişmediyse yazma (gereksiz içe aktarma / git değişikliği olmasın)
            if (File.Exists(OutputPath) && File.ReadAllText(OutputPath) == text) return;
            GameSceneBuilder.EnsureFolder(Path.GetDirectoryName(OutputPath).Replace('\\', '/'));
            File.WriteAllText(OutputPath, text);
            AssetDatabase.ImportAsset(OutputPath);
        }
    }
}
