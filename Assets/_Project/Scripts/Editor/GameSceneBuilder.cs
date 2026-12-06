using System;
using System.IO;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using MeyveKavanozu.Sensors;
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
        public const string ChainPath = DataFolder + "/FruitChain.asset";
        const string ScenePath = ProjectRoot + "/Scenes/Game.unity";
        const string QuestFolder = DataFolder + "/Quests";

        // Meyve zinciri (CLAUDE.md tablosu): dosya adı (asset + Art/Fruits/<dosya>.png), görünen ad,
        // meyve suyu rengi (birleşme parçacıkları; görsel yoksa geçici daire rengi).
        internal static readonly (string file, string display, string hex)[] FruitTable =
        {
            ("Kiraz", "Kiraz", "#D7263D"),
            ("Cilek", "Çilek", "#FF4D6A"),
            ("Uzum", "Üzüm", "#8E44AD"),
            ("Portakal", "Portakal", "#FF8A1A"),
            ("Elma", "Elma", "#8FCB4F"),
            ("Armut", "Armut", "#D6D85A"),
            ("Seftali", "Şeftali", "#FFA582"),
            ("HindistanCevizi", "Hindistan cevizi", "#FFF6E6"),
            ("Ananas", "Ananas", "#F9D423"),
            ("Kavun", "Kavun", "#F2D86A"),
            ("Karpuz", "Karpuz", "#FF4F64"),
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
            FruitArtInstaller.Install(chain);
            var questDefs = EnsureQuests();
            AssetDatabase.SaveAssets();

            var camGo = SceneBuilder.CreateCamera();
            Set(camGo.AddComponent<CameraFitter>(), "config", config);
            SceneBuilder.CreateGlobalLight();

            var jar = new GameObject("Jar").AddComponent<Jar>();
            jar.Build(config, square, LoadJarArt(config));

            BuildBackground(config, camGo.GetComponent<Camera>());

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

            Set(game, "config", config);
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
            Set(score, "dropper", dropper);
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

            var quests = new GameObject("QuestManager").AddComponent<QuestManager>();
            Set(quests, "config", config);
            SetArray(quests, "definitions", questDefs);
            Set(quests, "game", game);
            Set(quests, "dropper", dropper);
            Set(quests, "mergeSystem", merges);
            Set(quests, "score", score);

            var sensors = new GameObject("SensorHub").AddComponent<SensorHub>();
            Set(sensors, "config", config);

            var camShake = camGo.AddComponent<CameraShake>();
            var shake = new GameObject("ShakeController").AddComponent<ShakeController>();
            Set(shake, "game", game);
            Set(shake, "quests", quests);
            Set(shake, "sensors", sensors);
            Set(shake, "factory", factory);
            Set(shake, "jar", jar);
            Set(shake, "cameraShake", camShake);
            var swipe = shake.gameObject.AddComponent<SwipeShakeInput>();
            Set(swipe, "shake", shake);
            Set(swipe, "sensors", sensors);

            // ---- Birleşme efektleri ----
            var fx = new GameObject("Effects").AddComponent<MergeEffects>();
            string fxDir = ArtFolder + "/FX/";
            Set(fx, "config", config);
            Set(fx, "mergeSystem", merges);
            Set(fx, "chain", chain);
            Set(fx, "cameraShake", camShake);
            Set(fx, "dropletMaterial", EnsureFxMaterial("FxDroplet", fxDir + "Droplet.png"));
            Set(fx, "starMaterial", EnsureFxMaterial("FxStar", fxDir + "Star.png"));
            Set(fx, "confettiMaterial", EnsureFxMaterial("FxConfetti", fxDir + "Confetti.png"));
            Set(fx, "splatSprite", AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "Splat.png"));
            Set(fx, "ringSprite", AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "Ring.png"));
            Set(fx, "glowSprite", AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "Glow.png"));
            var uiFont = UiArtInstaller.Theme.font;   // Baloo 2 (Tools > Build > UI Art)
            Set(fx, "font", uiFont);
            Set(fx, "scoreMaterial", EnsureScoreMaterial(uiFont));

            // Sallama itkisi görselleri (hız çizgileri + duvar parıltısı)
            var impulseFx = fx.gameObject.AddComponent<ShakeImpulseEffects>();
            Set(impulseFx, "config", config);
            Set(impulseFx, "shake", shake);
            Set(impulseFx, "jar", jar);
            Set(impulseFx, "swooshSprite", AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "Swoosh.png"));
            Set(impulseFx, "sparkleMaterial", EnsureFxMaterial("FxStar", fxDir + "Star.png"));

            // Vinyet: ArtGen görseli (yoksa geçici)
            var vignette = AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "Vignette.png")
                           ?? EnsurePlaceholderSprite("Vignette", 256, VignetteAlpha);
            var edgeH = AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "EdgeGlowH.png");
            var edgeV = AssetDatabase.LoadAssetAtPath<Sprite>(fxDir + "EdgeGlowV.png");

            GameUIBuilder.Build(new GameUIBuilder.Refs
            {
                game = game, score = score, dropper = dropper, quests = quests, shake = shake, sensors = sensors, merge = merges,
                chain = chain, config = config, cam = camGo.GetComponent<Camera>(),
                circle = circle, vignette = vignette, edgeH = edgeH, edgeV = edgeV
            });

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[GameSceneBuilder] Game sahnesi üretildi.");
        }

        // ---------- Görseller (ArtGen çıktısı) ----------

        // Arka plan: gradyan + bokeh (paralaks). Kameradan bağımsız nesne; kamerayı izler. (Menü sahneleri de kullanır.)
        internal static BackgroundParallax BuildBackground(GameConfig config, Camera cam)
        {
            var bg = new GameObject("Background").AddComponent<BackgroundParallax>();
            var bgGrad = new GameObject("Gradient").AddComponent<SpriteRenderer>();
            bgGrad.transform.SetParent(bg.transform, false);
            bgGrad.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Background/BgGradient.png");
            bgGrad.sortingOrder = -100;
            Set(bg, "config", config);
            Set(bg, "cam", cam);
            Set(bg, "gradient", bgGrad);
            Set(bg, "bokehSprite", AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + "/Background/Bokeh.png"));
            return bg;
        }

        const string ArtFolder = ProjectRoot + "/Art";

        // Parçacık materyali: URP 2D sprite gölgelendiricisi (parçacık rengi = vertex color ile boyanır).
        static Material EnsureFxMaterial(string name, string texturePath)
        {
            string dir = ArtFolder + "/FX/Materials";
            EnsureFolder(dir);
            string path = $"{dir}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Uçan puan yazısı: kalın koyu kahverengi kontur + alt gölge (meyvelerin kontur rengi).
        static Material EnsureScoreMaterial(TMP_FontAsset font)
        {
            string dir = ArtFolder + "/FX/Materials";
            EnsureFolder(dir);
            string path = $"{dir}/ScorePopup.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material) { name = "ScorePopup" };
                AssetDatabase.CreateAsset(mat, path);
            }
            // Font değişirse (Faz 4: Baloo 2) atlas ve gölgelendirici fonttan yeniden alınır.
            mat.shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            mat.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
            mat.SetFloat(ShaderUtilities.ID_TextureWidth, font.atlasWidth);
            mat.SetFloat(ShaderUtilities.ID_TextureHeight, font.atlasHeight);
            mat.SetFloat(ShaderUtilities.ID_GradientScale, font.atlasPadding + 1);
            var outline = new Color(78f / 255f, 50f / 255f, 38f / 255f, 1f);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline); // mobil SDF gölgelendiricide kontur anahtarla açılır
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.3f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(outline.r, outline.g, outline.b, 0.6f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static JarArt LoadJarArt(GameConfig cfg)
        {
            string dir = ArtFolder + "/Jar/";
            Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(dir + n + ".png");
            var art = new JarArt
            {
                front = S("JarFront"), shine = S("JarShine"), shadow = S("JarShadow"),
                lidCap = S("LidCap"), lidSide = S("LidSide"), dangerLine = S("DangerLine")
            };
            if (!art.IsValid)
            {
                Debug.LogWarning("[GameSceneBuilder] Kavanoz görselleri yok (Tools/ArtGen: python artgen.py jar); geçici görsel.");
                return null;
            }
            var info = SliceInfo.Find(dir + "slices.json", "JarFront");
            art.padLeft = info.pad.left;
            art.padRight = info.pad.right;
            art.padBottom = info.pad.bottom;
            art.padTop = info.pad.top;
            if (art.lidCap != null) art.lidCapHeight = art.lidCap.bounds.size.y;
            if (!Mathf.Approximately(info.wall_thickness, cfg.wallThickness))
                Debug.LogWarning($"[GameSceneBuilder] Kavanoz görseli duvar kalınlığı {info.wall_thickness}, GameConfig {cfg.wallThickness}: " +
                                 "Tools/ArtGen/style.toml [jar] wall_thickness'i eşitleyip görselleri yeniden üretin.");
            return art;
        }

        // ---------- Veri ----------

        internal static GameConfig EnsureConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (cfg != null) return cfg; // elle yapılan ayarların üzerine yazma
            cfg = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            return cfg;
        }

        internal static FruitChain EnsureChain()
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

        // Varsayılan görev şablonları; asset varsa elle yapılan ayarların üzerine yazılmaz.
        static readonly (string file, QuestTemplate t)[] QuestTable =
        {
            ("Quest_MergeSmall", new QuestTemplate { Type = QuestType.MergeLevel, MinTier = 0,
                BaseLevel = 0, LevelPerTier = 0.5f, MaxLevel = 4, BaseCount = 3, CountPerTier = 0.5f, MaxCount = 6 }),
            ("Quest_MergeLevel", new QuestTemplate { Type = QuestType.MergeLevel, MinTier = 0,
                BaseLevel = 2, LevelPerTier = 0.75f, MaxLevel = 7, BaseCount = 2, CountPerTier = 0.34f, MaxCount = 4 }),
            ("Quest_CreateFruit", new QuestTemplate { Type = QuestType.CreateFruit, MinTier = 0,
                BaseLevel = 5, LevelPerTier = 0.5f, MaxLevel = 9, BaseCount = 1, MaxCount = 1 }),
            ("Quest_Combo", new QuestTemplate { Type = QuestType.Combo, MinTier = 1,
                BaseCount = 3, CountPerTier = 0.34f, MaxCount = 5, ComboWindow = 1.5f }),
            ("Quest_ReachScore", new QuestTemplate { Type = QuestType.ReachScore, MinTier = 0,
                BaseCount = 150, CountPerTier = 100f, MaxCount = 1500, ScoreRounding = 50 }),
            ("Quest_DropCount", new QuestTemplate { Type = QuestType.DropCount, MinTier = 0,
                BaseCount = 15, CountPerTier = 5f, MaxCount = 40 }),
        };

        static QuestDefinition[] EnsureQuests()
        {
            EnsureFolder(QuestFolder);
            var defs = new QuestDefinition[QuestTable.Length];
            for (int i = 0; i < QuestTable.Length; i++)
            {
                var path = $"{QuestFolder}/{QuestTable[i].file}.asset";
                var def = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
                if (def == null)
                {
                    def = ScriptableObject.CreateInstance<QuestDefinition>();
                    def.EditorSetup(QuestTable[i].t);
                    AssetDatabase.CreateAsset(def, path);
                }
                defs[i] = def;
            }
            return defs;
        }

        // ---------- Meyve prefab'ı (her seferinde yeniden üretilir) ----------

        const string FruitPrefabPath = ProjectRoot + "/Prefabs/Fruit.prefab";

        static Fruit BuildFruitPrefab(Sprite circle)
        {
            var go = new GameObject("Fruit");
            // Görsel ayrı alt nesnede: squash & stretch ve görsel ölçeği collider'ı etkilemez.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.5f; // görsel çemberle birebir (transform ölçeği = çap)

            // Seviye numarası (geçici görsel). Meyveyle birlikte ölçeklenir.
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.font = UiArtInstaller.Theme.font; // tüm yazılar Baloo 2 (LiberationSans yedek atlası kirlenmesin)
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

        // Kenarlarda yoğun, ortası şeffaf yumuşak çerçeve (süper elips mesafesi).
        static float VignetteAlpha(int x, int y, int size)
        {
            float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
            float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 4f) + Mathf.Pow(Mathf.Abs(v), 4f), 0.25f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, d));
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

        internal static void EnsureFolder(string path)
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

        // [SerializeField] dizi alanına referansları bağlar.
        internal static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null || !prop.isArray) throw new ArgumentException($"{target.GetType().Name}.{field} dizi değil");
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
