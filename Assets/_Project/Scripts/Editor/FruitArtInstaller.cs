using System.Collections.Generic;
using System.IO;
using MeyveKavanozu.Data;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > Fruit Art: Art/Fruits altındaki görselleri meyve tanımlarına bağlar.
    // - Sprite'ı atar (geçici daire + numara kendiliğinden devreden çıkar).
    // - Gövde konturunun yarıçapını görselden ölçer (collider'a oturtmak için).
    // - Ad ve meyve suyu rengini GameSceneBuilder.FruitTable'dan yazar.
    // - Tüm meyveleri tek bir SpriteAtlas'ta toplar (az draw call).
    public static class FruitArtInstaller
    {
        const string ArtFolder = "Assets/_Project/Art/Fruits";
        const string AtlasPath = ArtFolder + "/Fruits.spriteatlasv2";

        [MenuItem("Tools/Build/Fruit Art")]
        public static void InstallMenu()
        {
            var chain = AssetDatabase.LoadAssetAtPath<FruitChain>(GameSceneBuilder.ChainPath);
            if (chain == null)
            {
                Debug.LogError("[FruitArt] FruitChain bulunamadı; önce Tools > Build > Game Scene.");
                return;
            }
            Install(chain);
        }

        public static void Install(FruitChain chain)
        {
            ProjectSetup.EnableSpriteAtlasV2();
            var table = GameSceneBuilder.FruitTable;
            for (int i = 0; i < chain.Count && i < table.Length; i++)
            {
                var def = chain.Get(i);
                var (file, display, hex) = table[i];
                ColorUtility.TryParseHtmlString(hex, out var juice);
                def.EditorSetup(i, display, juice);

                var path = $"{ArtFolder}/{file}.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    Debug.LogWarning($"[FruitArt] {path} yok; {display} geçici görselle kalır.");
                    def.EditorSetArt(null, 0.5f);
                }
                else
                {
                    float r = MeasureBodyRadius(path);
                    def.EditorSetArt(sprite, r);
                    Debug.Log($"[FruitArt] {i:00} {display}: gövde yarıçapı {r:0.000} × genişlik");
                }
                EditorUtility.SetDirty(def);
            }
            EnsureAtlas();
            AssetDatabase.SaveAssets();
        }

        // Gövde konturu: merkezden ışınlar, alfa > 0.5 olan son piksel. Üstteki sap/yaprak bölgesi
        // (dikeyin ±55°'si) atlanır; medyan alınır (armut/üzüm gibi daire olmayanlarda ortalama çember).
        public static float MeasureBodyRadius(string assetPath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(assetPath));
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();
            Object.DestroyImmediate(tex);

            var radii = new List<float>();
            float cx = w * 0.5f, cy = h * 0.5f;
            for (int deg = 0; deg < 360; deg += 3)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 55f) continue;
                float a = deg * Mathf.Deg2Rad, last = 0f;
                for (float r = 0f; r < w * 0.5f; r += 0.5f)
                {
                    int x = (int)(cx + r * Mathf.Cos(a)), y = (int)(cy + r * Mathf.Sin(a)); // GetPixels32: alt satır önce
                    if (x < 0 || y < 0 || x >= w || y >= h) break;
                    if (px[y * w + x].a > 128) last = r;
                }
                radii.Add(last);
            }
            radii.Sort();
            return radii[radii.Count / 2] / w;
        }

        static void EnsureAtlas()
        {
            if (!File.Exists(AtlasPath))
            {
                var atlas = new SpriteAtlasAsset();
                atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(ArtFolder) });
                SpriteAtlasAsset.Save(atlas, AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath);
            }

            var imp = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            imp.includeInBuild = true;
            imp.packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1, padding = 4, enableRotation = false,
                enableTightPacking = true, // görsellerin saydam kenarları paylaşılır; 11 meyve 2048'e sığar
                enableAlphaDilation = true
            };
            imp.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear
            };
            var android = imp.GetPlatformSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 2048;
            android.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformSettings(android);
            var ios = imp.GetPlatformSettings("iPhone");
            ios.overridden = true;
            ios.maxTextureSize = 2048;
            ios.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformSettings(ios);
            imp.SaveAndReimport();
        }
    }
}
