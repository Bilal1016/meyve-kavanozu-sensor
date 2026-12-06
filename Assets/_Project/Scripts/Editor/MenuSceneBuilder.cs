using MeyveKavanozu.Data;
using MeyveKavanozu.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static MeyveKavanozu.EditorTools.UiKit;

namespace MeyveKavanozu.EditorTools
{
    // Tools > Build > Boot Scene / Main Menu Scene. Sahneler her zaman yeniden üretilebilir.
    public static class MenuSceneBuilder
    {
        const string SceneFolder = SceneBuilder.SceneFolder;

        [MenuItem("Tools/Build/Boot Scene")]
        public static void BuildBoot()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiKit.Reset();
            var config = GameSceneBuilder.EnsureConfig();
            var chain = GameSceneBuilder.EnsureChain();

            var cam = SceneBuilder.CreateCamera().GetComponent<Camera>();
            SceneBuilder.CreateGlobalLight();
            GameSceneBuilder.BuildBackground(config, cam);

            var c = Canvas();
            var logo = BuildLogo(c.safe, new Vector2(0f, 60f), chain);

            var boot = new GameObject("Boot").AddComponent<BootSequence>();
            Set(boot, "config", config);
            Set(boot, "logo", logo);

            EditorSceneManager.SaveScene(scene, $"{SceneFolder}/Boot.unity");
        }

        [MenuItem("Tools/Build/Main Menu Scene")]
        public static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiKit.Reset();
            var config = GameSceneBuilder.EnsureConfig();
            var chain = GameSceneBuilder.EnsureChain();

            var cam = SceneBuilder.CreateCamera().GetComponent<Camera>();
            SceneBuilder.CreateGlobalLight();
            GameSceneBuilder.BuildBackground(config, cam);

            var c = Canvas();
            EventSystem();

            // Süzülen meyveler: arka planın önünde, menünün arkasında (tam ekran)
            var floatRt = Rect("FloatingFruits", c.root);
            Stretch(floatRt);
            floatRt.SetAsFirstSibling();
            var floating = floatRt.gameObject.AddComponent<MenuFloatingFruits>();
            Set(floating, "chain", chain);

            var logo = BuildLogo(c.safe, new Vector2(0f, 330f), chain);
            SetArray(floating, "keepClear", new Object[]
            {
                logo.transform.Find("Jar"), logo.transform.Find("Title")
            });

            // En iyi skor rozeti
            var badge = Img(c.safe, "BestBadge", "Card", Center, new Vector2(0f, -170f), new Vector2(440f, 110f));
            var row = Rect("Row", badge.transform);
            Stretch(row);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 12f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var crown = Img(row, "Crown", "Icon_crown", Center, Vector2.zero, new Vector2(60f, 60f));
            var le = crown.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = 60f;
            Text(row, "Label", "En iyi", 46, TextStyle.Plain);
            var best = Text(row, "Value", "0", 54, TextStyle.Plain);

            // OYNA: nabız sarmalayıcıda, basma hissi butonda (iki ölçek animasyonu çakışmasın)
            var pulse = Place(Rect("PlayPulse", c.safe), Center, new Vector2(0f, -430f), new Vector2(580f, 200f));
            var play = Button(pulse, "Play", "green", "OYNA", Center, Vector2.zero, new Vector2(580f, 200f), "play", 104f);

            var settingsBtn = IconButton(c.safe, "SettingsButton", "blue", "gear", TopRight, new Vector2(-34f, -40f), 116f);
            var settings = PanelBuilders.Settings(c.root, config, null);

            var menu = new GameObject("MainMenu").AddComponent<MainMenuView>();
            Set(menu, "config", config);
            Set(menu, "logo", logo);
            Set(menu, "playButton", play.button);
            Set(menu, "settingsButton", settingsBtn.button);
            Set(menu, "playPulse", pulse);
            Set(menu, "settings", settings);
            Set(menu, "bestBadge", badge.gameObject);
            Set(menu, "bestText", best);

            EditorSceneManager.SaveScene(scene, $"{SceneFolder}/MainMenu.unity");
        }

        // Logo: kavanoz (içinde meyveler) + mercan kapak + iki satır başlık. pos: logonun merkezi.
        static LogoView BuildLogo(Transform parent, Vector2 pos, FruitChain chain)
        {
            var root = Place(Rect("Logo", parent), Center, pos, new Vector2(800f, 760f));
            var view = root.gameObject.AddComponent<LogoView>();

            const float jarSize = 390f;
            var jar = Img(root, "Jar", "LogoJar", Center, new Vector2(0f, 150f), new Vector2(jarSize, jarSize)).rectTransform;
            // Kavanozdaki meyveler (seviye, konum, boy) – gövdenin içinde, alttan dolu
            (int lvl, Vector2 p, float s)[] fruits =
            {
                (4, new Vector2(-72f, -92f), 150f),
                (3, new Vector2(78f, -96f), 140f),
                (1, new Vector2(-40f, 20f), 110f),
                (0, new Vector2(62f, 18f), 104f),
            };
            var fruitRects = new Object[fruits.Length];
            for (int i = 0; i < fruits.Length; i++)
            {
                var f = fruits[i];
                var img = FruitImage(jar, "Fruit" + i, chain.Get(f.lvl).Sprite, Center, f.p, f.s);
                img.rectTransform.pivot = Center;
                img.rectTransform.anchoredPosition = f.p;
                fruitRects[i] = img.rectTransform;
            }
            var lid = Img(root, "Lid", "LogoLid", Center, new Vector2(0f, 150f + jarSize * 0.43f), new Vector2(367f, 86f)).rectTransform;

            var title = Text(root, "Title", "Meyve\nKavanozu", 132, TextStyle.Outline, Center, new Vector2(0f, -250f),
                new Vector2(800f, 300f));
            title.lineSpacing = -28f;
            title.enableVertexGradient = true;
            title.colorGradient = new VertexGradient(new Color32(255, 226, 96, 255), new Color32(255, 226, 96, 255),
                new Color32(255, 150, 70, 255), new Color32(255, 150, 70, 255));

            Set(view, "jar", jar);
            Set(view, "lid", lid);
            SetArray(view, "fruits", fruitRects);
            Set(view, "title", title);
            return view;
        }
    }
}
