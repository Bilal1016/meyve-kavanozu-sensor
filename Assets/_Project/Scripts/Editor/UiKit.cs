using System;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MeyveKavanozu.EditorTools
{
    // Sahne kurucularının ortak UI yardımcıları: güvenli alanlı canvas, ArtGen kitinden butonlar,
    // paneller, kaydırıcılar ve Baloo 2 yazıları. Ölçüler 1080x1920 referans pikseli.
    static class UiKit
    {
        public enum TextStyle { Outline, Thin, Plain }

        // ArtGen buton sprite'ı 120 px yükseklik için çizildi: farklı yükseklikte kenarlar oranlı ölçeklenir.
        const float ButtonDesignHeight = 120f;

        static UiTheme theme;
        public static UiTheme Theme => theme != null ? theme : theme = UiArtInstaller.Theme;
        public static Color Ink => Theme.ink;

        public static void Reset() => theme = null;

        public static Sprite S(string name) => UiArtInstaller.Sprite(name);

        // ---------------- Canvas ----------------

        public struct CanvasParts
        {
            public RectTransform root;  // tam ekran (karartma, vinyet, paneller)
            public RectTransform safe;  // güvenli alan (HUD, butonlar)
        }

        public static CanvasParts Canvas(string name = "Canvas", int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)go.transform;
            var safe = Rect("SafeArea", root);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return new CanvasParts { root = root, safe = safe };
        }

        public static void EventSystem()
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        // ---------------- RectTransform ----------------

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        // anchor = pivot; konum anchor'a göre.
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        // ---------------- Görseller ----------------

        public static Image Img(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size,
            bool raycast = false)
        {
            var rt = Place(Rect(name, parent), anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Img(Transform parent, string name, string sprite, Vector2 anchor, Vector2 pos, Vector2 size,
            bool raycast = false) => Img(parent, name, S(sprite), anchor, pos, size, raycast);

        // Tam ekran düz renk (karartma); dokunuşları engeller.
        public static Image Fill(Transform parent, string name, Color color, bool raycast = true)
        {
            var rt = Rect(name, parent);
            Stretch(rt);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        // Meyve sprite'ı: sıkı paketli atlas'ta komşu meyve sızmasın diye sprite mesh.
        public static Image FruitImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float size)
        {
            var img = Img(parent, name, sprite, anchor, pos, new Vector2(size, size));
            img.useSpriteMesh = true;
            img.preserveAspect = true;
            return img;
        }

        // ---------------- Yazı ----------------

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, TextStyle style,
            Color? color = null)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Theme.font;
            t.fontSharedMaterial = style switch
            {
                TextStyle.Outline => Theme.outlineMaterial,
                TextStyle.Thin => Theme.thinOutlineMaterial,
                _ => Theme.plainMaterial
            };
            t.text = text;
            t.fontSize = size;
            t.color = color ?? (style == TextStyle.Plain ? Ink : Color.white);
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false; // yazılar dokunuşu engellemesin
            return t;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, TextStyle style,
            Vector2 anchor, Vector2 pos, Vector2 boxSize, Color? color = null)
        {
            var t = Text(parent, name, text, size, style, color);
            Place(t.rectTransform, anchor, pos, boxSize);
            return t;
        }

        // ---------------- Butonlar ----------------

        public struct ButtonParts
        {
            public Button button;
            public RectTransform rect;    // buton (dokunma alanı)
            public RectTransform visual;  // basınca küçülen görsel kök
            public Image image;
            public TextMeshProUGUI label;
        }

        // Yuvarlak köşeli renkli buton: kit sprite'ı (9-slice) + Baloo 2 yazı + isteğe bağlı ikon.
        public static ButtonParts Button(Transform parent, string name, string color, string label, Vector2 anchor,
            Vector2 pos, Vector2 size, string icon = null, float fontSize = 0f)
        {
            var rt = Place(Rect(name, parent), anchor, pos, size);
            var hit = rt.gameObject.AddComponent<Image>();      // görünmez dokunma alanı
            hit.color = new Color(1f, 1f, 1f, 0f);
            var visual = Rect("Visual", rt);
            Stretch(visual);
            var img = visual.gameObject.AddComponent<Image>();
            img.sprite = S("Btn_" + color);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ButtonDesignHeight / size.y;
            img.raycastTarget = false;

            if (fontSize <= 0f) fontSize = Mathf.Round(size.y * 0.46f);
            var text = Text(visual, "Label", label, fontSize, TextStyle.Outline);
            Stretch(text.rectTransform);
            if (icon != null)
            {
                float s = size.y * 0.5f;
                Img(visual, "Icon", "Icon_" + icon, new Vector2(0f, 0.5f), new Vector2(size.y * 0.42f, size.y * 0.02f),
                    new Vector2(s, s));
                text.rectTransform.offsetMin = new Vector2(size.y * 0.55f, 0f);
            }
            text.rectTransform.offsetMin += new Vector2(0f, size.y * 0.04f); // gölge payı: yazı biraz yukarıda

            var btn = Wire(rt, hit, visual);
            return new ButtonParts { button = btn, rect = rt, visual = visual, image = img, label = text };
        }

        // Daire buton: renkli daire + ortada ikon.
        public static ButtonParts IconButton(Transform parent, string name, string color, string icon, Vector2 anchor,
            Vector2 pos, float size)
        {
            var rt = Place(Rect(name, parent), anchor, pos, new Vector2(size, size));
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var visual = Rect("Visual", rt);
            Stretch(visual);
            var img = visual.gameObject.AddComponent<Image>();
            img.sprite = S("Circle_" + color);
            img.raycastTarget = false;
            float s = size * 0.56f;
            Img(visual, "Icon", "Icon_" + icon, Center, new Vector2(0f, size * 0.02f), new Vector2(s, s));
            var btn = Wire(rt, hit, visual);
            return new ButtonParts { button = btn, rect = rt, visual = visual, image = img };
        }

        static Button Wire(RectTransform rt, Image hit, RectTransform visual)
        {
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None; // his ButtonFeedback'ten
            var fb = rt.gameObject.AddComponent<ButtonFeedback>();
            Set(fb, "target", visual);
            return btn;
        }

        // ---------------- Panel ----------------

        public struct PanelParts
        {
            public UiPanel ui;
            public RectTransform root;   // tam ekran karartma + içerik
            public RectTransform box;    // panel kutusu
            public Image dim;
        }

        // Tam ekran karartma + ortada krem panel + üstte mercan kurdele başlık.
        // owner: UiPanel'in ekleneceği (hep aktif kalan) nesne.
        public static PanelParts Panel(GameObject owner, Transform canvasRoot, string title, Vector2 size,
            UiSignals.Panel signal, UiPanel.Style style = UiPanel.Style.Pop, Vector2? offset = null)
        {
            var root = Rect("Root", owner.transform);
            Stretch(root);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = Fill(root, "Dim", new Color(Ink.r, Ink.g, Ink.b, 0.45f));

            var box = Img(root, "Panel", "Panel", Center, offset ?? Vector2.zero, size).rectTransform;
            box.GetComponent<Image>().raycastTarget = true; // panel içine dokunuş arkaya geçmesin
            if (title != null)
            {
                float w = Mathf.Max(420f, size.x * 0.78f);
                var ribbon = Img(box, "Ribbon", "Ribbon", Top, new Vector2(0f, 62f), new Vector2(w, 125f));
                Text(ribbon.transform, "Title", title, 58, TextStyle.Outline, Center, new Vector2(0f, 12f),
                    new Vector2(w - 120f, 100f));
            }

            var ui = owner.AddComponent<UiPanel>();
            Set(ui, "root", group);
            Set(ui, "panel", box);
            SetInt(ui, "style", (int)style);
            SetInt(ui, "signal", (int)signal);
            return new PanelParts { ui = ui, root = root, box = box, dim = dim };
        }

        // Panelin kendi nesnesi: tam ekran, hep aktif (olaylara abone kalabilsin diye).
        public static GameObject PanelOwner(Transform canvasRoot, string name)
        {
            var rt = Rect(name, canvasRoot);
            Stretch(rt);
            return rt.gameObject;
        }

        // Panel köşesinde kapatma butonu.
        public static Button CloseButton(RectTransform box) =>
            IconButton(box, "Close", "coral", "close", TopRight, new Vector2(30f, 30f), 104f).button;

        // ---------------- Kaydırıcı ----------------

        public static Slider Slider(Transform parent, string name, float min, float max, Vector2 anchor, Vector2 pos,
            float width)
        {
            const float trackH = 34f, knob = 70f;
            var rt = Place(Rect(name, parent), anchor, pos, new Vector2(width, knob));
            var track = Img(rt, "Track", "BarTrack", Center, Vector2.zero, new Vector2(width, trackH));
            track.pixelsPerUnitMultiplier = 42f / trackH;

            var fillArea = Rect("FillArea", rt);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, trackH);
            var fill = Img(fillArea, "Fill", "BarFill_orange", Center, Vector2.zero, Vector2.zero);
            fill.pixelsPerUnitMultiplier = 42f / trackH;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = new Vector2(trackH * 0.5f, 0f); // dolgu tutamacın ortasına kadar

            var handleArea = Rect("HandleArea", rt);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(knob * 0.3f, 0f);
            handleArea.offsetMax = new Vector2(-knob * 0.3f, 0f);
            var handle = Img(handleArea, "Knob", "Knob", Center, Vector2.zero, new Vector2(knob, knob), raycast: true);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.transition = Selectable.Transition.None;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            // Slider tutamacı dikeyde satıra esner: yükseklik farkı 0 (topuz yuvarlak kalsın)
            handle.rectTransform.sizeDelta = new Vector2(knob, 0f);
            // Tüm satır dokunulabilir olsun
            track.raycastTarget = true;
            return slider;
        }

        // ---------------- Serileştirme yardımcıları ----------------

        public static void Set(Object target, string field, Object value) => GameSceneBuilder.Set(target, field, value);
        public static void SetArray(Object target, string field, Object[] values) => GameSceneBuilder.SetArray(target, field, values);

        public static void SetInt(Object target, string field, int value) =>
            Modify(target, field, p => { if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = value; else p.intValue = value; });

        public static void SetFloat(Object target, string field, float value) => Modify(target, field, p => p.floatValue = value);

        static void Modify(Object target, string field, Action<SerializedProperty> set)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new ArgumentException($"{target.GetType().Name}.{field} bulunamadı");
            set(prop);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
