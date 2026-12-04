using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using MeyveKavanozu.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static MeyveKavanozu.EditorTools.GameSceneBuilder;

namespace MeyveKavanozu.EditorTools
{
    // Game sahnesinin GEÇİCİ arayüzü (Faz 4'te gerçek tasarımla değişecek).
    // Referans çözünürlük 1080x1920, match 0.5.
    static class GameUIBuilder
    {
        static readonly Color TextDark = new Color(0.36f, 0.22f, 0.12f);
        static readonly Color ButtonGreen = new Color(0.3f, 0.75f, 0.42f);
        static readonly Color NewBestOrange = new Color(1f, 0.55f, 0.1f);

        public static void Build(GameManager game, ScoreManager score, FruitDropper dropper, QuestManager quests,
            ShakeController shake, FruitChain chain, Sprite circle, Sprite square, Sprite vignetteSprite,
            GameConfig config, Sprite edgeH, Sprite edgeV)
        {
            var roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            // ---- Canvas + EventSystem ----
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRt = (RectTransform)canvasGo.transform;

            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // ---- Sallama vinyeti (HUD'un arkasında, oyunun önünde) ----
            var vigRt = Rect("ShakeVignette", canvasRt);
            Stretch(vigRt);
            var vigImg = vigRt.gameObject.AddComponent<Image>();
            vigImg.sprite = vignetteSprite;
            vigImg.type = vignetteSprite != null && vignetteSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            vigImg.raycastTarget = false;
            var vignette = vigRt.gameObject.AddComponent<ShakeVignette>();
            Set(vignette, "config", config);
            Set(vignette, "shake", shake);
            Set(vignette, "image", vigImg);
            // Yönlü kenar parlamaları (sıra: sol, sağ, alt, üst)
            const float band = 260f;
            var edges = new Object[]
            {
                EdgeImage(canvasRt, "EdgeLeft", edgeH, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(band, 0), false, false),
                EdgeImage(canvasRt, "EdgeRight", edgeH, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-band, 0), Vector2.zero, true, false),
                EdgeImage(canvasRt, "EdgeBottom", edgeV, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, band), false, true),
                EdgeImage(canvasRt, "EdgeTop", edgeV, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -band), Vector2.zero, false, false),
            };
            SetArray(vignette, "edges", edges);

            // ---- HUD ----
            var hudRt = Rect("HUD", canvasRt);
            Stretch(hudRt);
            var hud = hudRt.gameObject.AddComponent<HudView>();

            var scoreText = Text(hudRt, "Score", "0", 110, TextDark, FontStyles.Bold);
            Place(scoreText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(600, 130));
            var bestText = Text(hudRt, "Best", "En iyi: 0", 42, TextDark, FontStyles.Normal);
            Place(bestText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(600, 60));

            // Sağ sütunun üstü: sıradaki meyve.
            var nextRt = Rect("Next", hudRt);
            Place(nextRt, new Vector2(1f, 1f), new Vector2(-20f, -250f), new Vector2(250, 250));
            var nextLabel = Text(nextRt, "Label", "Sıradaki", 44, TextDark, FontStyles.Bold);
            Place(nextLabel.rectTransform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(250, 60));

            var iconRt = Rect("Icon", nextRt);
            Place(iconRt, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(140, 140));
            var iconImage = iconRt.gameObject.AddComponent<Image>();
            iconImage.sprite = circle;
            iconImage.raycastTarget = false;
            var iconLabel = Text(iconRt, "Level", "0", 64, Color.white, FontStyles.Bold);
            Stretch(iconLabel.rectTransform);
            var icon = iconRt.gameObject.AddComponent<FruitIconView>();
            Set(icon, "image", iconImage);
            Set(icon, "label", iconLabel);
            Set(icon, "placeholderSprite", circle);

            Set(hud, "score", score);
            Set(hud, "dropper", dropper);
            Set(hud, "chain", chain);
            Set(hud, "scoreText", scoreText);
            Set(hud, "bestText", bestText);
            Set(hud, "nextIcon", icon);

            // ---- Sağ sütun: görev kartları + SALLA butonu ----
            var colRt = Rect("RightColumn", hudRt);
            colRt.anchorMin = new Vector2(0.725f, 0f);
            colRt.anchorMax = Vector2.one;
            colRt.offsetMin = new Vector2(6f, 0f);
            colRt.offsetMax = new Vector2(-14f, 0f);

            var shakeButton = BuildShakeButton(colRt, quests, shake, circle);

            var cards = new QuestCardView[3];
            for (int i = 0; i < cards.Length; i++)
                cards[i] = BuildQuestCard(colRt, i, circle, square, roundSprite);

            var questPanel = colRt.gameObject.AddComponent<QuestPanelView>();
            Set(questPanel, "quests", quests);
            Set(questPanel, "chain", chain);
            SetArray(questPanel, "cards", cards);
            Set(questPanel, "shakeButton", shakeButton);
            Set(questPanel, "rewardSprite", circle);

            // ---- Oyun sonu paneli ----
            var goRt = Rect("GameOver", canvasRt);
            Stretch(goRt);
            var goPanel = goRt.gameObject.AddComponent<GameOverPanel>();

            var rootRt = Rect("Root", goRt);
            Stretch(rootRt);
            var dim = rootRt.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.6f); // arkadaki dokunuşları da engeller
            var group = rootRt.gameObject.AddComponent<CanvasGroup>();

            var panelRt = Rect("Panel", rootRt);
            Place(panelRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 780));
            var panelImg = panelRt.gameObject.AddComponent<Image>();
            panelImg.sprite = roundSprite;
            panelImg.type = Image.Type.Sliced;
            panelImg.pixelsPerUnitMultiplier = 0.25f; // daha yuvarlak köşe

            var title = Text(panelRt, "Title", "Oyun bitti", 96, TextDark, FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(760, 120));
            var goScore = Text(panelRt, "Score", "Skor: 0", 70, TextDark, FontStyles.Bold);
            Place(goScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(760, 90));
            var goBest = Text(panelRt, "Best", "En iyi: 0", 48, TextDark, FontStyles.Normal);
            Place(goBest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 25), new Vector2(760, 70));
            var newBest = Text(panelRt, "NewBest", "Yeni rekor!", 54, NewBestOrange, FontStyles.Bold);
            Place(newBest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(760, 70));

            var btnRt = Rect("RestartButton", panelRt);
            Place(btnRt, new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(520, 150));
            var btnImg = btnRt.gameObject.AddComponent<Image>();
            btnImg.sprite = roundSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.pixelsPerUnitMultiplier = 0.25f;
            btnImg.color = ButtonGreen;
            var btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            var btnText = Text(btnRt, "Text", "Tekrar oyna", 64, Color.white, FontStyles.Bold);
            Stretch(btnText.rectTransform);

            Set(goPanel, "game", game);
            Set(goPanel, "score", score);
            Set(goPanel, "root", group);
            Set(goPanel, "panel", panelRt);
            Set(goPanel, "scoreText", goScore);
            Set(goPanel, "bestText", goBest);
            Set(goPanel, "newBestLabel", newBest.gameObject);
            Set(goPanel, "restartButton", btn);
        }

        // ---------- Görev kartı ----------

        static readonly Color CardColor = new Color(1f, 0.97f, 0.9f, 0.95f);
        static readonly Color BarBack = new Color(0.36f, 0.22f, 0.12f, 0.2f);
        static readonly Color BarFill = new Color(0.3f, 0.75f, 0.42f);

        static QuestCardView BuildQuestCard(RectTransform parent, int index, Sprite circle, Sprite square, Sprite round)
        {
            const float top = 520f, height = 215f, gap = 18f;
            var rt = Rect($"QuestCard{index}", parent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -(top + index * (height + gap)));
            rt.sizeDelta = new Vector2(0f, height);
            var view = rt.gameObject.AddComponent<QuestCardView>();

            var content = Rect("Content", rt);
            Stretch(content);
            var bg = content.gameObject.AddComponent<Image>();
            bg.sprite = round;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 0.35f;
            bg.color = CardColor;
            bg.raycastTarget = false;

            var title = Text(content, "Title", "Görev", 34, TextDark, FontStyles.Bold);
            title.rectTransform.anchorMin = Vector2.zero;
            title.rectTransform.anchorMax = Vector2.one;
            title.rectTransform.offsetMin = new Vector2(14f, 68f);
            title.rectTransform.offsetMax = new Vector2(-14f, -10f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 20f;
            title.fontSizeMax = 36f;
            title.textWrappingMode = TextWrappingModes.Normal;

            // Alt satır: meyve ikonu + ilerleme çubuğu.
            var iconRt = Rect("Icon", content);
            Place(iconRt, Vector2.zero, new Vector2(10f, 10f), new Vector2(56f, 56f));
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = circle;
            iconImg.raycastTarget = false;
            var iconLabel = Text(iconRt, "Level", "0", 30, Color.white, FontStyles.Bold);
            Stretch(iconLabel.rectTransform);
            var icon = iconRt.gameObject.AddComponent<FruitIconView>();
            Set(icon, "image", iconImg);
            Set(icon, "label", iconLabel);
            Set(icon, "placeholderSprite", circle);

            var barRt = Rect("Bar", content);
            barRt.anchorMin = Vector2.zero;
            barRt.anchorMax = new Vector2(1f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.offsetMin = new Vector2(74f, 18f);
            barRt.offsetMax = new Vector2(-12f, 58f);
            var barBg = barRt.gameObject.AddComponent<Image>();
            barBg.sprite = square;
            barBg.color = BarBack;
            barBg.raycastTarget = false;

            var fillRt = Rect("Fill", barRt);
            Stretch(fillRt);
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.sprite = square;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            fill.color = BarFill;
            fill.raycastTarget = false;

            var progress = Text(barRt, "Progress", "0/0", 26, Color.white, FontStyles.Bold);
            Stretch(progress.rectTransform);
            progress.outlineWidth = 0.2f;
            progress.outlineColor = new Color32(60, 40, 20, 255);

            Set(view, "content", content);
            Set(view, "background", bg);
            Set(view, "icon", icon);
            Set(view, "title", title);
            Set(view, "progressFill", fill);
            Set(view, "progressLabel", progress);
            return view;
        }

        // ---------- SALLA butonu ----------

        static ShakeButtonView BuildShakeButton(RectTransform parent, QuestManager quests, ShakeController shake, Sprite circle)
        {
            var rt = Rect("ShakeButton", parent);
            Place(rt, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(250f, 310f));
            var view = rt.gameObject.AddComponent<ShakeButtonView>();

            var pulse = Rect("Pulse", rt);
            Place(pulse, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(250f, 250f));

            var ringRt = Rect("CountdownRing", pulse);
            Stretch(ringRt);
            var ring = ringRt.gameObject.AddComponent<Image>();
            ring.sprite = circle;
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            ring.color = new Color(1f, 0.85f, 0.3f);
            ring.raycastTarget = false;

            var faceRt = Rect("Face", pulse);
            Place(faceRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210f, 210f));
            var face = faceRt.gameObject.AddComponent<Image>();
            face.sprite = circle;
            var btn = faceRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            var colors = btn.colors;
            colors.disabledColor = Color.white; // renk ShakeButtonView'dan gelir
            btn.colors = colors;
            var label = Text(faceRt, "Text", "SALLA", 52, Color.white, FontStyles.Bold);
            Stretch(label.rectTransform);
            label.outlineWidth = 0.15f;
            label.outlineColor = new Color32(120, 40, 30, 255);

            var dots = new Image[3];
            for (int i = 0; i < dots.Length; i++)
            {
                var d = Rect($"Dot{i}", rt);
                Place(d, new Vector2(0.5f, 0f), new Vector2((i - 1) * 52f, 8f), new Vector2(38f, 38f));
                dots[i] = d.gameObject.AddComponent<Image>();
                dots[i].sprite = circle;
                dots[i].raycastTarget = false;
            }

            Set(view, "quests", quests);
            Set(view, "shake", shake);
            Set(view, "button", btn);
            Set(view, "face", face);
            SetArray(view, "dots", dots);
            Set(view, "countdownRing", ring);
            Set(view, "pulseTarget", pulse);
            return view;
        }

        // ---------- Yardımcılar ----------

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

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // anchor = pivot; konum anchor'a göre.
        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, FontStyles style)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = TMP_Settings.defaultFontAsset;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false; // yazılar dokunuşu engellemesin
            return t;
        }
    }
}
