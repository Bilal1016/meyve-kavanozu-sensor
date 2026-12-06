using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Art klasörüne giren görsellerin içe aktarma ayarları elle değil, buradan otomatik verilir.
    // Kural değişince GetVersion artırılır; Unity etkilenen görselleri yeniden içe aktarır.
    public class ArtImportPostprocessor : AssetPostprocessor
    {
        public const string ArtDir = "Assets/_Project/Art/";
        public const string FruitsDir = ArtDir + "Fruits/";
        // ArtGen'in ürettiği klasörler: her birinde ppu/9-slice bilgisi için slices.json var.
        static readonly string[] GeneratedDirs = { ArtDir + "Jar/", ArtDir + "Background/", ArtDir + "FX/", ArtDir + "UI/" };

        public override uint GetVersion() => 5; // 5: Art/Icon (Faz 5)

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(ArtDir + "Icon/"))
            {
                // Uygulama ikonu: kaynak olduğu gibi (sıkıştırma ve yeniden boyutlama yok).
                var icon = (TextureImporter)assetImporter;
                icon.textureType = TextureImporterType.Default;
                icon.npotScale = TextureImporterNPOTScale.None;
                icon.mipmapEnabled = false;
                icon.alphaIsTransparency = true;
                icon.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }
            if (assetPath.StartsWith(FruitsDir))
            {
                ConfigureFruit((TextureImporter)assetImporter);
                return;
            }
            foreach (var dir in GeneratedDirs)
                if (assetPath.StartsWith(dir))
                {
                    ConfigureGenerated((TextureImporter)assetImporter, dir);
                    return;
                }
        }

        // Meyve: sprite 1 birim genişliğinde (PPU = görsel genişliği), pivot merkezde.
        // Gövde konturunun collider'a oturması FruitDefinition.BodyRadius ile ölçeklenerek sağlanır.
        static void ConfigureFruit(TextureImporter imp)
        {
            imp.GetSourceTextureWidthAndHeight(out int width, out _);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 512;
            // Sıkıştırmayı SpriteAtlas yapar; kaynak sıkıştırılırsa atlasa iki kez kayıplı girer.
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spritePixelsPerUnit = Mathf.Max(1, width);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.Tight;   // saydam kenarlar çizilmez (mobilde dolgu maliyeti)
            s.spriteGenerateFallbackPhysicsShape = false;
            imp.SetTextureSettings(s);
        }

        // ArtGen çıktısı: ppu, 9-slice kenarları ve pivot slices.json'dan. Küçük dokular → sıkıştırmasız.
        void ConfigureGenerated(TextureImporter imp, string dir)
        {
            string jsonPath = dir + "slices.json";
            context.DependsOnSourceAsset(jsonPath); // json değişince doku yeniden içe aktarılır
            var item = SliceInfo.Find(jsonPath, Path.GetFileNameWithoutExtension(assetPath));

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect; // 9-slice ve Tiled çizim için gerekli
            s.spriteGenerateFallbackPhysicsShape = false;
            if (item != null)
            {
                s.spritePixelsPerUnit = item.ppu;
                s.spriteBorder = new Vector4(item.border[0], item.border[1], item.border[2], item.border[3]);
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = new Vector2(item.pivot[0], item.pivot[1]);
            }
            else
            {
                Debug.LogWarning($"[ArtImport] {assetPath} için {jsonPath} içinde kayıt yok; varsayılan ayarlar.");
            }
            imp.SetTextureSettings(s);
        }
    }

    // ArtGen'in yazdığı slices.json (liste biçimi; Unity JsonUtility sözlük okuyamaz).
    [Serializable]
    public class SliceInfo
    {
        [Serializable]
        public class Pad { public float left, right, bottom, top; }

        public string name;
        public float ppu = 100f;
        public int[] border = new int[4];
        public float[] pivot = { 0.5f, 0.5f };
        public Pad pad = new Pad();
        public float wall_thickness;

        [Serializable]
        class SliceFile { public SliceInfo[] items; }

        public static SliceInfo Find(string jsonPath, string name)
        {
            if (!File.Exists(jsonPath)) return null;
            var f = JsonUtility.FromJson<SliceFile>(File.ReadAllText(jsonPath));
            if (f?.items == null) return null;
            foreach (var it in f.items)
                if (it.name == name) return it;
            return null;
        }
    }
}
