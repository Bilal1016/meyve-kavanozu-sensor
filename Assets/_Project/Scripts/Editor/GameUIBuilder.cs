using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using MeyveKavanozu.Sensors;
using MeyveKavanozu.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MeyveKavanozu.EditorTools.UiKit;

namespace MeyveKavanozu.EditorTools
{
    // Game sahnesinin arayüzü (Faz 4): HUD, görev kartları, SALLA, duraklatma, ayarlar, oyun sonu,
    // sallama öğreticisi. Yerleşim onaylanan HUD maketiyle aynı (1080x1920 referans).
    static class GameUIBuilder
    {
        public struct Refs
        {
            public GameManager game;
            public ScoreManager score;
            public FruitDropper dropper;
            public QuestManager quests;
            public ShakeController shake;
            public MergeSystem merge;
            public SensorHub sensors;
            public FruitChain chain;
            public GameConfig config;
            public Camera cam;
            public Sprite circle, vignette, edgeH, edgeV;
        }

        const float ColumnWidth = 262f, ColumnMargin = 20f;

        public static void Build(Refs r)
        {
            UiKit.Reset();
            var c = Canvas();
            EventSystem();

            BuildVignette(c.root, r);

            // ---- HUD ----
            var hudRt = Rect("HUD", c.safe);
            Stretch(hudRt);
            var hud = hudRt.gameObject.AddComponent<HudView>();
            var pause = IconButton(hudRt, "PauseButton", "orange", "pause", TopLeft, new Vector2(34f, -40f), 116f);
            var scoreText = Text(hudRt, "Score", "0", 116, TextStyle.Outline, Top, new Vector2(0f, -28f), new Vector2(600f, 140f));
            var bestText = BestRow(hudRt, new Vector2(0f, -168f));
            var (nextBubble, nextIcon) = NextBubble(hudRt, r.circle);

            Set(hud, "game", r.game);
            Set(hud, "score", r.score);
            Set(hud, "dropper", r.dropper);
            Set(hud, "chain", r.chain);
            Set(hud, "scoreText", scoreText);
            Set(hud, "bestText", bestText);
            Set(hud, "nextIcon", nextIcon);
            Set(hud, "nextBubble", nextBubble);
            Set(hud, "pauseButton", pause.button);

            // ---- Sağ sütun: görev kartları + SALLA ----
            var shakeButton = BuildShakeButton(hudRt, r);
            var cards = new QuestCardView[3];
            for (int i = 0; i < cards.Length; i++) cards[i] = BuildQuestCard(hudRt, i, r.circle);
            var questPanel = hudRt.gameObject.AddComponent<QuestPanelView>();
            Set(questPanel, "quests", r.quests);
            Set(questPanel, "chain", r.chain);
            SetArray(questPanel, "cards", cards);
            Set(questPanel, "shakeButton", shakeButton);
            Set(questPanel, "rewardSprite", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/FX/Star.png"));

            // ---- Paneller (sıra = çizim sırası) ----
            BuildTutorial(c.root, r, shakeButton);
            BuildGameOver(c.root, r);
            var settings = PanelBuilders.Settings(c.root, r.config, r.sensors);
            BuildPause(c.root, r, settings);
            // Ayarlar/lisanslar duraklatma panelinin üstünde açılır
            settings.transform.SetAsLastSibling();
            c.root.Find("Credits").SetAsLastSibling();

            var hooks = new GameObject("AudioHooks").AddComponent<AudioHooks>();
            Set(hooks, "game", r.game);
            Set(hooks, "quests", r.quests);
            Set(hooks, "shake", r.shake);
            Set(hooks, "merge", r.merge);
            Set(hooks, "dropper", r.dropper);
        }

        // ---------------- HUD parçaları ----------------

        // Taç + "En iyi" + sayı (ortalanmış yatay grup). Sayının yazısı döner.
        static TextMeshProUGUI BestRow(Transform parent, Vector2 pos)
        {
            var row = Place(Rect("Best", parent), Top, pos, new Vector2(600f, 60f));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 10f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var crown = Img(row, "Crown", "Icon_crown", Center, Vector2.zero, new Vector2(54f, 54f));
            var le = crown.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.preferredHeight = 54f;
            Text(row, "Label", "En iyi", 42, TextStyle.Plain);
            return Text(row, "Value", "0", 42, TextStyle.Plain);
        }

        static (RectTransform bubble, FruitIconView icon) NextBubble(Transform parent, Sprite circle)
        {
            var bubble = Img(parent, "Next", "Card", TopRight, new Vector2(-ColumnMargin, -248f),
                new Vector2(ColumnWidth, 222f)).rectTransform;
            Text(bubble, "Label", "Sıradaki", 44, TextStyle.Plain, Top, new Vector2(0f, -14f), new Vector2(240f, 60f));
            return (bubble, FruitIcon(bubble, Center, new Vector2(0f, -30f), 126f, circle));
        }

        static FruitIconView FruitIcon(Transform parent, Vector2 anchor, Vector2 pos, float size, Sprite circle)
        {
            var img = FruitImage(parent, "Icon", circle, anchor, pos, size);
            var label = Text(img.transform, "Level", "0", size * 0.4f, TextStyle.Outline);
            Stretch(label.rectTransform);
            var icon = img.gameObject.AddComponent<FruitIconView>();
            Set(icon, "image", img);
            Set(icon, "label", label);
            Set(icon, "placeholderSprite", circle);
            return icon;
        }

        // ---------------- Görev kartı ----------------

        static QuestCardView BuildQuestCard(Transform parent, int index, Sprite circle)
        {
            const float top = 506f, height = 214f, step = 236f;
            var rt = Place(Rect($"QuestCard{index}", parent), TopRight,
                new Vector2(-ColumnMargin, -(top + index * step)), new Vector2(ColumnWidth, height));
            var view = rt.gameObject.AddComponent<QuestCardView>();

            var content = Rect("Content", rt);
            Stretch(content);
            var bg = content.gameObject.AddComponent<Image>();
            bg.sprite = S("Card");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            var done = Img(content, "CompleteOverlay", "CardDone", Center, Vector2.zero, Vector2.zero);
            Stretch(done.rectTransform);

            var title = Text(content, "Title", "Görev", 36, TextStyle.Plain);
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(14f, 84f);
            title.rectTransform.offsetMax = new Vector2(-14f, -14f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 24f;
            title.fontSizeMax = 38f;
            title.textWrappingMode = TextWrappingModes.Normal;
            title.lineSpacing = -12f;

            var icon = FruitIcon(content, Vector2.zero, new Vector2(12f, 14f), 76f, circle);

            var bar = Img(content, "Bar", "BarTrack", Vector2.zero, Vector2.zero, Vector2.zero).rectTransform;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(96f, 32f);
            bar.offsetMax = new Vector2(-16f, 72f);
            var fill = Img(bar, "Fill", "BarFill_green", Vector2.zero, Vector2.zero, Vector2.zero).rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.5f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var progress = Text(bar, "Progress", "0/0", 32, TextStyle.Plain);
            Stretch(progress.rectTransform);
            progress.rectTransform.offsetMin = new Vector2(0f, 2f);

            Set(view, "content", content);
            Set(view, "completeOverlay", done);
            Set(view, "icon", icon);
            Set(view, "title", title);
            Set(view, "progressFill", fill);
            Set(view, "progressLabel", progress);
            SetFloat(view, "barLeftWithIcon", 96f);
            SetFloat(view, "barLeftNoIcon", 16f);
            return view;
        }

        // ---------------- SALLA butonu ----------------

        static ShakeButtonView BuildShakeButton(Transform parent, Refs r)
        {
            const float face = 236f;
            var rt = Place(Rect("ShakeButton", parent), BottomRight, new Vector2(-ColumnMargin - (ColumnWidth - face) / 2f, 100f),
                new Vector2(face, face + 80f));
            var view = rt.gameObject.AddComponent<ShakeButtonView>();

            var pulse = Place(Rect("Pulse", rt), Top, Vector2.zero, new Vector2(face, face));
            var glow = Img(pulse, "Glow", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/FX/Glow.png"),
                Center, Vector2.zero, new Vector2(face * 2.4f, face * 2.4f));
            glow.color = new Color(1f, 0.8f, 0.25f, 0f);
            var press = Rect("Press", pulse);
            Stretch(press);
            var faceImg = Img(press, "Face", "ShakeFace", Center, Vector2.zero, new Vector2(face, face), raycast: true);
            var label = Text(faceImg.transform, "Label", "SALLA", 60, TextStyle.Outline);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(0f, 8f);
            var btn = faceImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = faceImg;
            btn.transition = Selectable.Transition.None; // görünüm ShakeButtonView'dan
            var fb = faceImg.gameObject.AddComponent<ButtonFeedback>();
            Set(fb, "target", press);

            var ring = Img(pulse, "CountdownRing", "Ring", Center, Vector2.zero, new Vector2(290f, 290f));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;

            var dots = new Image[3];
            for (int i = 0; i < dots.Length; i++)
                dots[i] = Img(rt, $"Dot{i}", "Dot_grey", Bottom, new Vector2((i - 1) * 62f, 6f), new Vector2(48f, 48f));

            Set(view, "quests", r.quests);
            Set(view, "shake", r.shake);
            Set(view, "button", btn);
            Set(view, "face", faceImg);
            Set(view, "faceOn", S("ShakeFace"));
            Set(view, "faceOff", S("ShakeFaceOff"));
            SetArray(view, "dots", dots);
            Set(view, "dotOn", S("Dot_yellow"));
            Set(view, "dotOff", S("Dot_grey"));
            Set(view, "countdownRing", ring);
            Set(view, "pulseTarget", pulse);
            Set(view, "glow", glow);
            return view;
        }

        // ---------------- Paneller ----------------

        static void BuildPause(Transform root, Refs r, SettingsPanel settings)
        {
            var owner = PanelOwner(root, "Pause");
            var p = Panel(owner, root, "Duraklatıldı", new Vector2(720f, 820f), UiSignals.Panel.Pause);
            var view = owner.AddComponent<PausePanel>();

            // Bulanık oyun görüntüsü karartmanın altında
            var bdRt = Rect("Backdrop", p.root);
            Stretch(bdRt);
            bdRt.SetAsFirstSibling();
            var raw = bdRt.gameObject.AddComponent<RawImage>();
            raw.color = new Color(1f, 0.95f, 0.9f, 1f);
            raw.raycastTarget = false;
            raw.enabled = false;   // yakalanınca açılır
            var backdrop = bdRt.gameObject.AddComponent<PauseBackdrop>();
            Set(backdrop, "cam", r.cam);
            p.dim.color = new Color(Ink.r, Ink.g, Ink.b, 0.3f);

            var size = new Vector2(540f, 128f);
            var resume = Button(p.box, "Resume", "green", "Devam", Top, new Vector2(0f, -125f), size, "play");
            var restart = Button(p.box, "Restart", "orange", "Yeniden Başla", Top, new Vector2(0f, -285f), size, "restart", 52f);
            var settingsBtn = Button(p.box, "Settings", "blue", "Ayarlar", Top, new Vector2(0f, -445f), size, "gear");
            var menu = Button(p.box, "Menu", "coral", "Ana Menü", Top, new Vector2(0f, -605f), size, "home");

            Set(view, "game", r.game);
            Set(view, "panel", p.ui);
            Set(view, "backdrop", backdrop);
            Set(view, "settings", settings);
            Set(view, "resumeButton", resume.button);
            Set(view, "restartButton", restart.button);
            Set(view, "settingsButton", settingsBtn.button);
            Set(view, "menuButton", menu.button);
        }

        static void BuildGameOver(Transform root, Refs r)
        {
            var owner = PanelOwner(root, "GameOver");
            var p = Panel(owner, root, "Oyun Bitti", new Vector2(820f, 1240f), UiSignals.Panel.GameOver);
            var view = owner.AddComponent<GameOverPanel>();
            var box = p.box;

            Text(box, "ScoreLabel", "Skor", 46, TextStyle.Plain, Top, new Vector2(0f, -110f), new Vector2(400f, 60f));
            var score = Text(box, "Score", "0", 150, TextStyle.Outline, Top, new Vector2(0f, -160f), new Vector2(700f, 180f));
            var best = BestRow(box, new Vector2(0f, -360f));

            // Yeni rekor kurdelesi: skorun sağ üstüne eğik
            var ribbon = Img(box, "NewBest", "Ribbon", Top, Vector2.zero, new Vector2(340f, 96f)).rectTransform;
            ribbon.pivot = Center;
            ribbon.anchoredPosition = new Vector2(290f, -112f);
            ribbon.localEulerAngles = new Vector3(0f, 0f, -10f);
            Text(ribbon, "Label", "Yeni rekor!", 36, TextStyle.Outline, Center, new Vector2(0f, 9f), new Vector2(260f, 64f));

            Text(box, "MaxFruitLabel", "En büyük meyve", 40, TextStyle.Plain, Top, new Vector2(0f, -460f),
                new Vector2(600f, 60f), new Color(Ink.r, Ink.g, Ink.b, 0.8f));
            var fruitIcon = FruitImage(box, "MaxFruit", null, Top, new Vector2(0f, -530f), 200f);
            var fruitName = Text(box, "MaxFruitName", "Karpuz", 56, TextStyle.Outline, Top, new Vector2(0f, -735f),
                new Vector2(600f, 80f));

            var again = Button(box, "PlayAgain", "green", "Tekrar Oyna", Bottom, new Vector2(0f, 200f),
                new Vector2(600f, 140f), "restart", 60f);
            var menu = Button(box, "Menu", "blue", "Ana Menü", Bottom, new Vector2(0f, 60f),
                new Vector2(600f, 116f), "home", 50f);

            var confettiRt = Rect("Confetti", p.root);
            Stretch(confettiRt);
            var confetti = confettiRt.gameObject.AddComponent<ConfettiBurst>();

            Set(view, "game", r.game);
            Set(view, "score", r.score);
            Set(view, "chain", r.chain);
            Set(view, "panel", p.ui);
            Set(view, "scoreText", score);
            Set(view, "bestText", best);
            Set(view, "newBestRibbon", ribbon);
            Set(view, "maxFruitIcon", fruitIcon);
            Set(view, "maxFruitName", fruitName);
            Set(view, "confetti", confetti);
            Set(view, "restartButton", again.button);
            Set(view, "menuButton", menu.button);
        }

        static void BuildTutorial(Transform root, Refs r, ShakeButtonView shakeButton)
        {
            var owner = PanelOwner(root, "ShakeTutorial");
            var p = Panel(owner, root, "Sallama zamanı!", new Vector2(740f, 860f), UiSignals.Panel.Tutorial,
                offset: new Vector2(-110f, 140f));
            var view = owner.AddComponent<ShakeTutorial>();
            var box = p.box;

            var phone = Img(box, "Phone", "Phone", Top, new Vector2(0f, -110f), new Vector2(152f, 262f) * 1.05f).rectTransform;
            phone.pivot = new Vector2(0.5f, 0.15f);   // alt kısımdan dönsün (elde tutulan telefon gibi)
            phone.anchoredPosition = new Vector2(0f, -110f - 262f * 1.05f * 0.85f);
            var title = Text(box, "Title", "Telefonu eğ ve salla!", 58, TextStyle.Outline, Top, new Vector2(0f, -420f),
                new Vector2(680f, 80f));
            title.enableAutoSizing = true;
            title.fontSizeMin = 40f;
            title.fontSizeMax = 58f;
            var body = Text(box, "Body", "Meyveler eğdiğin yöne kayar, sarsınca zıplar. Kavanozun kapağı kapanır, " +
                "hiçbiri dışarı düşmez.", 34, TextStyle.Plain, Top, new Vector2(0f, -515f), new Vector2(640f, 130f));
            body.textWrappingMode = TextWrappingModes.Normal;
            var gotIt = Button(box, "GotIt", "green", "Anladım", Bottom, new Vector2(0f, 60f), new Vector2(480f, 128f), "check");

            var arrow = Img(p.root, "Arrow", "Icon_arrow", Center, Vector2.zero, new Vector2(120f, 120f)).rectTransform;
            arrow.pivot = new Vector2(0.5f, 0f);

            Set(view, "game", r.game);
            Set(view, "quests", r.quests);
            Set(view, "shakeButton", shakeButton);
            Set(view, "panel", p.ui);
            Set(view, "phone", phone);
            Set(view, "arrow", arrow);
            Set(view, "gotItButton", gotIt.button);
        }

        // ---------------- Sallama vinyeti ----------------

        static void BuildVignette(RectTransform canvasRt, Refs r)
        {
            var vigRt = Rect("ShakeVignette", canvasRt);
            Stretch(vigRt);
            vigRt.SetAsFirstSibling();   // HUD'un arkasında, oyunun önünde
            var vigImg = vigRt.gameObject.AddComponent<Image>();
            vigImg.sprite = r.vignette;
            vigImg.type = r.vignette != null && r.vignette.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            vigImg.raycastTarget = false;
            var vignette = vigRt.gameObject.AddComponent<ShakeVignette>();
            Set(vignette, "config", r.config);
            Set(vignette, "shake", r.shake);
            Set(vignette, "image", vigImg);
            // Yönlü kenar parlamaları (sıra: sol, sağ, alt, üst)
            const float band = 260f;
            var edges = new Object[]
            {
                EdgeImage(vigRt, "EdgeLeft", r.edgeH, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(band, 0), false, false),
                EdgeImage(vigRt, "EdgeRight", r.edgeH, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-band, 0), Vector2.zero, true, false),
                EdgeImage(vigRt, "EdgeBottom", r.edgeV, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, band), false, true),
                EdgeImage(vigRt, "EdgeTop", r.edgeV, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -band), Vector2.zero, false, false),
            };
            SetArray(vignette, "edges", edges);
        }

        // Ekran kenarına yapışık, renk animasyonuyla görünen gradyan şerit (yansıtma: ölçek -1, pivot ortada).
        static Image EdgeImage(RectTransform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, bool flipX, bool flipY)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            rt.localScale = new Vector3(flipX ? -1 : 1, flipY ? -1 : 1, 1);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            return img;
        }
    }
}
