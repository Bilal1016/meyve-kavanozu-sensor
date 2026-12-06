using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Sensors;
using MeyveKavanozu.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MeyveKavanozu.EditorTools.UiKit;

namespace MeyveKavanozu.EditorTools
{
    // MainMenu ve Game sahnelerinde ortak paneller: Ayarlar ve Lisanslar.
    static class PanelBuilders
    {
        // hub: Game sahnesinde SensorHub (kalibrasyon onun sağlayıcısını kullanır), menüde null.
        public static SettingsPanel Settings(Transform canvasRoot, GameConfig config, SensorHub hub)
        {
            var credits = Credits(canvasRoot);

            var owner = PanelOwner(canvasRoot, "Settings");
            // Lisanslar panelinin altında kalsın (lisanslar ayarların üstünde açılır)
            owner.transform.SetSiblingIndex(credits.transform.GetSiblingIndex());
            var p = Panel(owner, canvasRoot, "Ayarlar", new Vector2(880f, 1300f), UiSignals.Panel.Settings);
            var box = p.box;
            var view = owner.AddComponent<SettingsPanel>();

            const float w = 740f;
            Slider Row(string label, string icon, float top, float min, float max, out TextMeshProUGUI value)
            {
                Img(box, label + "Icon", "Icon_" + icon, TopLeft, new Vector2(64f, -top + 6f), new Vector2(64f, 64f));
                var t = Text(box, label + "Label", label, 46, TextStyle.Plain, TopLeft, new Vector2(140f, -top),
                    new Vector2(460f, 64f));
                t.alignment = TextAlignmentOptions.Left;
                value = Text(box, label + "Value", "%100", 40, TextStyle.Plain, TopRight, new Vector2(-70f, -top),
                    new Vector2(200f, 64f));
                value.alignment = TextAlignmentOptions.Right;
                return Slider(box, label + "Slider", min, max, Top, new Vector2(0f, -top - 78f), w);
            }

            var music = Row("Müzik", "music", 130f, 0f, 1f, out var musicValue);
            var sfx = Row("Efekt sesi", "sound", 300f, 0f, 1f, out var sfxValue);
            var sens = Row("Eğim hassasiyeti", "target", 470f, 0.5f, 2f, out var sensValue);

            // Kalibrasyon
            var calTitle = Text(box, "CalibrationTitle", "Kalibrasyon", 46, TextStyle.Plain, TopLeft,
                new Vector2(70f, -660f), new Vector2(600f, 64f));
            calTitle.alignment = TextAlignmentOptions.Left;
            var hint = Text(box, "CalibrationHint", "Telefonu oynarken tuttuğun gibi tut ve Kalibre et'e bas. " +
                "Bu duruş “dik” sayılır.", 32, TextStyle.Plain, Top, new Vector2(0f, -730f), new Vector2(w, 100f));
            hint.textWrappingMode = TextWrappingModes.Normal;
            hint.alignment = TextAlignmentOptions.TopLeft;
            hint.color = new Color(Ink.r, Ink.g, Ink.b, 0.8f);

            var calibrate = Button(box, "Calibrate", "blue", "Kalibre et", Top, new Vector2(-145f, -850f),
                new Vector2(450f, 116f), "target", 46f);
            var reset = Button(box, "ResetCalibration", "grey", "Sıfırla", Top, new Vector2(240f, -850f),
                new Vector2(260f, 116f), null, 44f);

            var bar = Img(box, "CalibrationBar", "BarTrack", Top, new Vector2(0f, -990f), new Vector2(w, 26f));
            bar.pixelsPerUnitMultiplier = 42f / 26f;
            var progress = Img(bar.transform, "Fill", "BarFill_green", Center, Vector2.zero, Vector2.zero);
            Stretch(progress.rectTransform);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillOrigin = (int)Image.OriginHorizontal.Left;
            progress.fillAmount = 0f;
            var status = Text(box, "CalibrationStatus", "", 34, TextStyle.Plain, Top, new Vector2(0f, -1030f),
                new Vector2(w, 60f));

            var licenses = Button(box, "Licenses", "yellow", "Lisanslar", Bottom, new Vector2(0f, 60f),
                new Vector2(520f, 120f), "doc", 50f);
            var close = CloseButton(box);

            Set(view, "panel", p.ui);
            Set(view, "config", config);
            Set(view, "hub", hub);
            Set(view, "credits", credits);
            Set(view, "music", music);
            Set(view, "sfx", sfx);
            Set(view, "sensitivity", sens);
            Set(view, "musicValue", musicValue);
            Set(view, "sfxValue", sfxValue);
            Set(view, "sensitivityValue", sensValue);
            Set(view, "calibrateButton", calibrate.button);
            Set(view, "resetCalibrationButton", reset.button);
            Set(view, "creditsButton", licenses.button);
            Set(view, "closeButton", close);
            Set(view, "calibrateStatus", status);
            Set(view, "calibrateProgress", progress);
            return view;
        }

        public static CreditsPanel Credits(Transform canvasRoot)
        {
            var owner = PanelOwner(canvasRoot, "Credits");
            var p = Panel(owner, canvasRoot, "Lisanslar", new Vector2(900f, 1560f), UiSignals.Panel.Credits);
            var view = owner.AddComponent<CreditsPanel>();

            // Kaydırılabilir metin: Viewport (maske) > Content (TMP, yüksekliği metne göre)
            var viewport = Rect("Viewport", p.box);
            Stretch(viewport);
            viewport.offsetMin = new Vector2(56f, 60f);
            viewport.offsetMax = new Vector2(-56f, -110f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();   // sürükleme alanı
            hit.color = new Color(1f, 1f, 1f, 0f);

            var text = Text(viewport, "Content", "", 36, TextStyle.Plain);
            var rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, 400f);
            text.alignment = TextAlignmentOptions.TopLeft;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            text.lineSpacing = 6f;
            var fitter = text.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = rt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;

            CreditsExporter.Export();
            Set(view, "panel", p.ui);
            Set(view, "credits", AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsExporter.OutputPath));
            Set(view, "text", text);
            Set(view, "scroll", scroll);
            Set(view, "closeButton", CloseButton(p.box));
            return view;
        }
    }
}
