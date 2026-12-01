using System;
using System.IO;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > Game Scene: Game sahnesini, veri asset'lerini, geçici sprite'ları ve
    // meyve prefab'ını sıfırdan üretir. Sahne YAML'ı elle düzenlenmez.
    public static class GameSceneBuilder
    {
        const string ProjectRoot = "Assets/_Project";
        const string DataFolder = ProjectRoot + "/Data";
        const string FruitFolder = DataFolder + "/Fruits";
        const string PlaceholderFolder = ProjectRoot + "/Art/Placeholder";
        const string ConfigPath = DataFolder + "/GameConfig.asset";
        const string ChainPath = DataFolder + "/FruitChain.asset";
        const string ScenePath = ProjectRoot + "/Scenes/Game.unity";

        // Meyve zinciri (CLAUDE.md tablosu). Renkler geçici görseller içindir.
        static readonly (string file, string display, string hex)[] FruitTable =
        {
            ("Kiraz", "Kiraz", "#D7263D"),
            ("Cilek", "Çilek", "#FF5C7A"),
            ("Uzum", "Üzüm", "#8E44AD"),
            ("Mandalina", "Mandalina", "#FFB347"),
            ("Portakal", "Portakal", "#FF7B00"),
            ("Elma", "Elma", "#7BC950"),
            ("Armut", "Armut", "#D4E157"),
            ("Seftali", "Şeftali", "#FFA07A"),
            ("Ananas", "Ananas", "#F9D423"),
            ("Kavun", "Kavun", "#E9DFA0"),
            ("Karpuz", "Karpuz", "#2E9E4F"),
        };

        [MenuItem("Tools/Build/Game Scene")]
        public static void BuildGameScene()
        {
            // Önce sahne: NewScene(Single) kullanılmayan asset'leri bellekten atar,
            // önceden yüklenen referanslar geçersiz kalır. Asset'ler sahneden sonra yüklenir.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            ProjectSetup.CreateFolders();
            EnsureFolder(FruitFolder);
            EnsureFolder(PlaceholderFolder);

            var circle = EnsurePlaceholderSprite("Circle", 256, CircleAlpha);
            var square = EnsurePlaceholderSprite("Square", 16, (x, y, s) => 1f);
            var config = EnsureConfig();
            var chain = EnsureChain();
            AssetDatabase.SaveAssets();

            var camGo = SceneBuilder.CreateCamera();
            Set(camGo.AddComponent<CameraFitter>(), "config", config);
            SceneBuilder.CreateGlobalLight();

            var jar = new GameObject("Jar").AddComponent<Jar>();
            jar.Build(config, square);

            var fruitPrefab = BuildFruitPrefab(circle);

            // ---- Sistemler (C# olaylarıyla haberleşir; referanslar burada bağlanır) ----
            var game = new GameObject("GameManager").AddComponent<GameManager>();
            var factory = new GameObject("Fruits").AddComponent<FruitFactory>();
            var merges = new GameObject("MergeSystem").AddComponent<MergeSystem>();
            var score = new GameObject("ScoreManager").AddComponent<ScoreManager>();
            var overflow = new GameObject("OverflowMonitor").AddComponent<OverflowMonitor>();
            var dropper = new GameObject("Dropper").AddComponent<FruitDropper>();
            var aim = new GameObject("AimLine").AddComponent<AimLine>();
            aim.transform.SetParent(dropper.transform, false);

            Set(game, "factory", factory);
            Set(factory, "config", config);
            Set(factory, "chain", chain);
            Set(factory, "prefab", fruitPrefab);
            Set(factory, "mergeSystem", merges);
            Set(merges, "config", config);
            Set(merges, "factory", factory);
            Set(score, "config", config);
            Set(score, "mergeSystem", merges);
            Set(score, "game", game);
            Set(overflow, "config", config);
            Set(overflow, "game", game);
            Set(overflow, "factory", factory);
            Set(overflow, "jar", jar);
            Set(aim, "config", config);
            Set(aim, "dashSprite", square);
            Set(dropper, "config", config);
            Set(dropper, "game", game);
            Set(dropper, "factory", factory);
            Set(dropper, "aimLine", aim);
            Set(dropper, "cam", camGo.GetComponent<Camera>());

            GameUIBuilder.Build(game, score, dropper, chain, circle);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[GameSceneBuilder] Game sahnesi üretildi.");
        }

        // ---------- Veri ----------

        static GameConfig EnsureConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (cfg != null) return cfg; // elle yapılan ayarların üzerine yazma
            cfg = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            return cfg;
        }

        static FruitChain EnsureChain()
        {
            var defs = new FruitDefinition[FruitTable.Length];
            for (int i = 0; i < FruitTable.Length; i++)
            {
                var (file, display, hex) = FruitTable[i];
                var path = $"{FruitFolder}/Fruit_{i:00}_{file}.asset";
                var def = AssetDatabase.LoadAssetAtPath<FruitDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<FruitDefinition>();
                    ColorUtility.TryParseHtmlString(hex, out var color);
                    def.EditorSetup(i, display, color);
                    AssetDatabase.CreateAsset(def, path);
                }
                defs[i] = def;
            }

            var chain = AssetDatabase.LoadAssetAtPath<FruitChain>(ChainPath);
            if (chain == null)
            {
                chain = ScriptableObject.CreateInstance<FruitChain>();
                AssetDatabase.CreateAsset(chain, ChainPath);
            }
            chain.EditorSetFruits(defs);
            EditorUtility.SetDirty(chain);
            return chain;
        }

        // ---------- Meyve prefab'ı (her seferinde yeniden üretilir) ----------

        const string FruitPrefabPath = ProjectRoot + "/Prefabs/Fruit.prefab";

        static Fruit BuildFruitPrefab(Sprite circle)
        {
            var go = new GameObject("Fruit");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.5f; // görsel çemberle birebir (transform ölçeği = çap)

            // Seviye numarası (geçici görsel). Meyveyle birlikte ölçeklenir.
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = "0";
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.1f;
            tmp.fontSizeMax = 10f;
            tmp.rectTransform.sizeDelta = new Vector2(0.6f, 0.6f);
            tmp.GetComponent<MeshRenderer>().sortingOrder = 1;

            var view = go.AddComponent<FruitView>();
            Set(view, "body", sr);
            Set(view, "label", tmp);
            Set(view, "placeholderSprite", circle);

            var fruit = go.AddComponent<Fruit>();
            Set(fruit, "body", rb);
            Set(fruit, "circle", col);
            Set(fruit, "view", view);

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, FruitPrefabPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Fruit>();
        }

        // ---------- Geçici sprite'lar (betikle çizilen kendi PNG'lerimiz) ----------

        static float CircleAlpha(int x, int y, int size)
        {
            float c = size * 0.5f;
            float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
            return Mathf.Clamp01(c - 1f - d + 0.5f); // kenarda 1 px yumuşatma
        }

        // Sprite 1 dünya birimi boyutunda olur (PPU = piksel boyutu), pivot merkezde.
        static Sprite EnsurePlaceholderSprite(string name, int size, Func<int, int, int, float> alpha)
        {
            var path = $"{PlaceholderFolder}/{name}.png";
            if (!File.Exists(path))
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha(x, y, size));
                tex.SetPixels32(pixels);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
            }

            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = size;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------- Yardımcılar ----------

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // [SerializeField] private alanlara referans bağlar.
        internal static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new ArgumentException($"{target.GetType().Name}.{field} bulunamadı");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
