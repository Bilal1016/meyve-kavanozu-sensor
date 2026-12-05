using System.IO;
using System.Linq;
using MeyveKavanozu.Data;
using TMPro;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > UI Art: arayüz kaynaklarını kurar (tekrar çalıştırılabilir).
    // - Art/UI (ArtGen 'ui' çıktısı) için SpriteAtlas
    // - Baloo 2 ExtraBold TMP font asset'i: STATİK atlas, karakter kümesi önceden çizilir
    //   (dinamik atlas Play mode'da büyüyüp asset'i sürekli değiştirir; git gürültüsü olur)
    // - Yazı materyalleri (kalın kontur + gölge, ince kontur, konturuz)
    // - Resources/UiTheme.asset
    public static class UiArtInstaller
    {
        public const string UiArtDir = "Assets/_Project/Art/UI";
        const string AtlasPath = UiArtDir + "/UI.spriteatlasv2";
        const string FontDir = "Assets/_Project/Fonts";
        const string FontTtf = FontDir + "/Baloo2-ExtraBold.ttf";
        const string FontAssetPath = FontDir + "/Baloo2 SDF.asset";
        const string ThemePath = "Assets/_Project/Resources/UiTheme.asset";

        // Oyundaki tüm metinler: ASCII + Türkçe + birkaç işaret. Yeni karakter gerekirse buraya eklenir.
        public const string Charset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "ğĞşŞıİçÇöÖüÜâÂîÎûÛ" + "·×–—…‘’“”•©°";

        static readonly Color Ink = new Color32(78, 50, 38, 255);

        [MenuItem("Tools/Build/UI Art")]
        public static void Install()
        {
            ProjectSetup.EnableSpriteAtlasV2();
            EnsureAtlas();
            var font = EnsureFont();
            EnsureTheme(font);
            AssetDatabase.SaveAssets();
            Debug.Log("[UiArtInstaller] UI atlas, font ve tema hazır.");
        }

        public static Sprite Sprite(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{UiArtDir}/{name}.png");
            if (s == null) Debug.LogWarning($"[UiArtInstaller] {name} yok (Tools/ArtGen: python artgen.py ui).");
            return s;
        }

        public static UiTheme Theme => AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);

        // ---------------- Atlas ----------------

        static void EnsureAtlas()
        {
            if (!File.Exists(AtlasPath))
            {
                var atlas = new SpriteAtlasAsset();
                atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<DefaultAsset>(UiArtDir) });
                SpriteAtlasAsset.Save(atlas, AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath);
            }
            var imp = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            imp.includeInBuild = true;
            imp.packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1, padding = 4, enableRotation = false,
                enableTightPacking = false, // 9-slice sprite'lar dikdörtgen kalmalı
                enableAlphaDilation = true
            };
            imp.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear
            };
            foreach (var platform in new[] { "Android", "iPhone" })
            {
                var p = imp.GetPlatformSettings(platform);
                p.overridden = true;
                p.maxTextureSize = 2048;
                p.format = TextureImporterFormat.ASTC_4x4; // UI kenarları keskin kalsın
                imp.SetPlatformSettings(p);
            }
            imp.SaveAndReimport();
        }

        // ---------------- Font ----------------

        static TMP_FontAsset EnsureFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null && existing.HasCharacters(Charset, out _)) return existing;
            if (existing != null) AssetDatabase.DeleteAsset(FontAssetPath);

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontTtf);
            // 72 pt örnekleme, 9 px dolgu (kalın kontur + gölge için), 1024 atlas.
            var fa = TMP_FontAsset.CreateFontAsset(ttf, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, enableMultiAtlasSupport: false);
            fa.name = "Baloo2 SDF";
            if (!fa.TryAddCharacters(Charset, out string missing) || !string.IsNullOrEmpty(missing))
                Debug.LogWarning($"[UiArtInstaller] Fontta / atlasta olmayan karakterler: '{missing}'");

            AssetDatabase.CreateAsset(fa, FontAssetPath);
            var tex = fa.atlasTextures[0];
            tex.name = "Baloo2 SDF Atlas";
            AssetDatabase.AddObjectToAsset(tex, fa);
            fa.material.name = "Baloo2 SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            fa.atlasPopulationMode = AtlasPopulationMode.Static; // bundan sonra atlas değişmez
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontAssetPath);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        }

        static Material EnsureMaterial(TMP_FontAsset font, string name, float outline, float underlay, float dilate)
        {
            string path = $"{FontDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("TextMeshPro/Mobile/Distance Field")) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
            mat.SetFloat(ShaderUtilities.ID_TextureWidth, font.atlasWidth);
            mat.SetFloat(ShaderUtilities.ID_TextureHeight, font.atlasHeight);
            mat.SetFloat(ShaderUtilities.ID_GradientScale, font.atlasPadding + 1);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            // Mobil SDF gölgelendiricide kontur ve gölge anahtar kelimeyle açılır.
            if (outline > 0f)
            {
                mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
                mat.SetColor(ShaderUtilities.ID_OutlineColor, Ink);
            }
            else mat.DisableKeyword(ShaderUtilities.Keyword_Outline);
            if (underlay > 0f)
            {
                mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(Ink.r, Ink.g, Ink.b, 0.55f));
                mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -underlay);
                mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, outline > 0f ? outline : 0f);
                mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.1f);
            }
            else mat.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------------- Tema ----------------

        static void EnsureTheme(TMP_FontAsset font)
        {
            GameSceneBuilder.EnsureFolder("Assets/_Project/Resources");
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<UiTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            theme.font = font;
            theme.outlineMaterial = EnsureMaterial(font, "Baloo2 Outline", 0.28f, 0.9f, 0.15f);
            theme.thinOutlineMaterial = EnsureMaterial(font, "Baloo2 Thin Outline", 0.2f, 0f, 0.1f);
            theme.plainMaterial = EnsureMaterial(font, "Baloo2 Plain", 0f, 0f, 0f);
            theme.circleWhite = Sprite("CircleWhite");
            theme.confetti = new[] { AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/FX/Confetti.png") }
                .Where(s => s != null).ToArray();
            EditorUtility.SetDirty(theme);
        }
    }
}
