using UnityEditor;
using UnityEngine;

namespace MeyveKavanozu.EditorTools
{
    // Art klasörüne giren görsellerin içe aktarma ayarları elle değil, buradan otomatik verilir.
    // Kural değişince GetVersion artırılır; Unity etkilenen görselleri yeniden içe aktarır.
    public class ArtImportPostprocessor : AssetPostprocessor
    {
        public const string FruitsDir = "Assets/_Project/Art/Fruits/";

        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(FruitsDir))
                ConfigureFruit((TextureImporter)assetImporter);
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
    }
}