#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Globalization;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using MeyveKavanozu.Sensors;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MeyveKavanozu.UI
{
    // GEÇİCİ sensör debug paneli: telefonda eşikleri canlı ayarlamak için.
    // Dosyanın tamamı DEVELOPMENT_BUILD || UNITY_EDITOR koşulunda → sürüm build'ine hiç girmez.
    // Sahneye elle eklenmez: Game sahnesi yüklenince kendini oluşturur (sahnede eksik betik kalmaz).
    // IMGUI: sahne kurulumu gerektirmez; GUI.matrix ile 540 birim genişliğe ölçeklenir.
    public class SensorDebugPanel : MonoBehaviour
    {
        const float VirtualWidth = 540f;
        const string LogTag = "[ShakeTuning]";
        static readonly string[] Tabs = { "Değerler", "Eğim", "Sarsma", "Diğer" };

        SensorHub hub;
        ShakeController shake;
        QuestManager quests;
        GameManager game;
        SwipeShakeInput swipe;
        GameConfig config;

        bool open;
        int tab;
        float fps, peakLinear, peakTime;
        GUIStyle label, button, toggle, box;
        float scale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded += (_, _) => TryCreate();
            TryCreate();
        }

        static void TryCreate()
        {
            if (!Debug.isDebugBuild) return;
            if (FindFirstObjectByType<SensorDebugPanel>() != null) return;
            if (FindFirstObjectByType<ShakeController>() == null) return; // yalnızca Game sahnesi
            new GameObject("SensorDebugPanel (dev)").AddComponent<SensorDebugPanel>();
        }

        void Start()
        {
            hub = FindFirstObjectByType<SensorHub>();
            shake = FindFirstObjectByType<ShakeController>();
            quests = FindFirstObjectByType<QuestManager>();
            game = FindFirstObjectByType<GameManager>();
            swipe = FindFirstObjectByType<SwipeShakeInput>();
            config = FindFirstObjectByType<Jar>().Config;
            LoadSaved();
        }

        void OnDestroy()
        {
            DevOverlay.ScreenRect = Rect.zero;
            if (hub != null) hub.SetDemand(SensorDemand.Debug, false);
        }

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            if (hub == null) return;
            float m = hub.Provider.LinearAcceleration.magnitude;
            if (m > peakLinear || Time.unscaledTime - peakTime > 1.5f)
            {
                peakLinear = m;
                peakTime = Time.unscaledTime;
            }
        }

        void SetOpen(bool on)
        {
            open = on;
            hub.SetDemand(SensorDemand.Debug, on); // panel açıkken sensör değerleri aksın
        }

        void OnGUI()
        {
            if (hub == null) return;
            scale = Screen.width / VirtualWidth;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            EnsureStyles();
            float vh = Screen.height / scale;

            // Aç/kapa düğmesi: sol alt köşe (üstte duraklat butonu var); panel hemen üstünde
            // (engellenen alan tek parça kalsın).
            var toggleRect = new Rect(6f, vh - 50f, 70f, 44f);
            if (GUI.Button(toggleRect, open ? "Kapat" : "DBG", button)) SetOpen(!open);

            if (!open)
            {
                SetBlockedArea(toggleRect);
                return;
            }

            float areaH = Mathf.Min(470f, vh * 0.5f);
            var area = new Rect(6f, toggleRect.y - 4f - areaH, VirtualWidth - 12f, areaH);
            SetBlockedArea(Union(area, toggleRect));
            GUI.Box(area, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(area.x + 8f, area.y + 6f, area.width - 16f, area.height - 12f));
            tab = GUILayout.Toolbar(tab, Tabs, button, GUILayout.Height(40f));
            var s = hub.Settings;
            switch (tab)
            {
                case 0: DrawValues(s); break;
                case 1: DrawTilt(s); break;
                case 2: DrawShake(s); break;
                default: DrawOther(s); break;
            }
            GUILayout.EndArea();
        }

        void DrawValues(ShakeSettings s)
        {
            var p = hub.Provider;
            var g = p.RawGravity;
            Line($"Sağlayıcı: {p.Name}  {(p.IsEnabled ? "AÇIK" : "kapalı")}  talep: {hub.Demand}");
            Line(p.SourceInfo);
            Line($"Yerçekimi (g): x={F(g.x)} y={F(g.y)} z={F(g.z)}  |g|={F(g.magnitude)}");
            Line($"Birim: {(p.UnitScale < 0.5f ? "m/s² geldi → g'ye çevrildi" : "g")}   düz mü: {(new Vector2(g.x, g.y).magnitude < s.flatThreshold ? "EVET" : "hayır")}");
            Line($"Lineer ivme: {F(p.LinearAcceleration.magnitude)} g  (tepe {F(peakLinear)})  eşik {F(s.shakeThreshold / Mathf.Max(0.1f, SaveData.ShakeSensitivity))}");
            Line($"Jiroskop z: {F(p.AngularVelocityZ)} rad/sn   swipe hızı: {F(swipe != null ? swipe.LastSpeed : 0f)}");
            var pg = Physics2D.gravity;
            Line($"Physics2D.gravity: {F(pg.x)}, {F(pg.y)}  açı {Mathf.Atan2(pg.y, pg.x) * Mathf.Rad2Deg:0}°");
            Line($"Durum: {game.State}  hak: {quests.Charges.Count}  FPS: {fps:0} / hedef {Application.targetFrameRate}");
            GUILayout.Space(4f);
            Line("Eksen kontrolü: dik tut → y≈−1. Sağ kenarı aşağı eğ → x>0 (meyveler sağa akar).");
            Line("Ters çıkarsa 'Diğer' sekmesinden Android X/Y çevir.");
        }

        void DrawTilt(ShakeSettings s)
        {
            s.flatThreshold = Slider("Düz eşiği (g)", s.flatThreshold, 0f, 1f);
            s.gravitySmoothSpeed = Slider("Yön dönme hızı (1/sn)", s.gravitySmoothSpeed, 1f, 30f);
            s.gravityLowPassTau = Slider("Yedek alçak geçiren τ (sn)", s.gravityLowPassTau, 0.02f, 0.6f);
            s.duration = Slider("Sallama süresi (sn)", s.duration, 2f, 15f);
            s.maxSpeed = Slider("Hız sınırı", s.maxSpeed, 5f, 30f);
        }

        void DrawShake(ShakeSettings s)
        {
            s.shakeThreshold = Slider("Sarsma eşiği (g)", s.shakeThreshold, 0.3f, 4f);
            SaveData.ShakeSensitivity = Slider("Oyuncu hassasiyeti", SaveData.ShakeSensitivity, 0.5f, 2f);
            s.impulseMinDeltaV = Slider("İtki min Δv", s.impulseMinDeltaV, 0f, 15f);
            s.impulseMaxDeltaV = Slider("İtki max Δv", s.impulseMaxDeltaV, 0f, 25f);
            s.fullStrengthRatio = Slider("Tam güç (eşik ×)", s.fullStrengthRatio, 1.2f, 5f);
            s.impulseCooldown = Slider("İtki arası (sn)", s.impulseCooldown, 0.05f, 0.5f);
            s.impulseRandom = Slider("Rastgele pay", s.impulseRandom, 0f, 1f);
            s.linearHighPassTau = Slider("Yedek yüksek geçiren τ (sn)", s.linearHighPassTau, 0.05f, 1f);
            s.invertImpulse = GUILayout.Toggle(s.invertImpulse, " İtki telefonla aynı yönde (kapalı = eylemsizlik)", toggle);
        }

        void DrawOther(ShakeSettings s)
        {
            var axes = s.CurrentAxes;
            string plat = Application.platform == RuntimePlatform.IPhonePlayer ? "iOS" : "Android";
            axes.invertX = GUILayout.Toggle(axes.invertX, $" {plat} X eksenini çevir", toggle);
            axes.invertY = GUILayout.Toggle(axes.invertY, $" {plat} Y eksenini çevir", toggle);
            s.useGyroTorque = GUILayout.Toggle(s.useGyroTorque, " Jiroskop torku", toggle);
            s.gyroTorque = Slider("Tork katsayısı", s.gyroTorque, 0f, 0.5f);
            s.swipeThreshold = Slider("Swipe eşiği (ekran/sn)", s.swipeThreshold, 0.5f, 6f);
            if (swipe != null) swipe.ForceEnabled = GUILayout.Toggle(swipe.ForceEnabled, " Swipe'ı zorla (sensör varken de)", toggle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 hak", button, GUILayout.Height(44f))) quests.DebugAddCharge();
            if (GUILayout.Button("SALLA", button, GUILayout.Height(44f))) shake.TryStart();
            if (GUILayout.Button("Bitir", button, GUILayout.Height(44f))) shake.DebugEndNow();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Kaydet", button, GUILayout.Height(44f))) Save();
            if (GUILayout.Button("Sıfırla", button, GUILayout.Height(44f))) ResetToConfig();
            if (GUILayout.Button("Logla", button, GUILayout.Height(44f))) LogValues();
            GUILayout.EndHorizontal();
        }

        // ---- Kayıt (yalnızca dev build; asset'e dokunmaz) ----

        void LoadSaved()
        {
            string json = SaveData.DevShakeSettings;
            if (string.IsNullOrEmpty(json)) return;
            var s = config.shake.Clone();
            JsonUtility.FromJsonOverwrite(json, s);
            hub.ReplaceSettings(s);
            Debug.Log($"{LogTag} Kayıtlı debug ayarları yüklendi.");
        }

        void Save()
        {
            SaveData.DevShakeSettings = JsonUtility.ToJson(hub.Settings);
            SaveData.Flush();
            LogValues();
        }

        void ResetToConfig()
        {
            SaveData.DeleteDevShakeSettings();
            SaveData.ShakeSensitivity = 1f;
            SaveData.Flush();
            hub.ReplaceSettings(config.shake.Clone());
            Debug.Log($"{LogTag} GameConfig varsayılanlarına dönüldü.");
        }

        void LogValues() =>
            Debug.Log($"{LogTag} sensitivity={SaveData.ShakeSensitivity.ToString(CultureInfo.InvariantCulture)} {JsonUtility.ToJson(hub.Settings, true)}");

        // ---- IMGUI yardımcıları ----

        void SetBlockedArea(Rect virtualRect)
        {
            // IMGUI: y yukarıdan aşağı; Pointer: aşağıdan yukarı.
            var r = new Rect(virtualRect.x * scale, Screen.height - virtualRect.yMax * scale,
                virtualRect.width * scale, virtualRect.height * scale);
            DevOverlay.ScreenRect = r;
        }

        static Rect Union(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

        float Slider(string name, float value, float min, float max)
        {
            // Etiket ve kaydırıcı aynı satırda (sekme alanına sığsın).
            GUILayout.BeginHorizontal(GUILayout.Height(40f));
            GUILayout.Label($"{name}: {F(value)}", label, GUILayout.Width(250f));
            GUILayout.BeginVertical();
            GUILayout.Space(10f);
            value = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            return value;
        }

        void Line(string text) => GUILayout.Label(text, label);

        static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        void EnsureStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            label.normal.textColor = Color.white;
            button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
            toggle = new GUIStyle(GUI.skin.toggle) { fontSize = 15 };
            toggle.normal.textColor = toggle.onNormal.textColor = Color.white;
            box = new GUIStyle(GUI.skin.box);
            var bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.72f));
            bg.Apply();
            box.normal.background = bg;
            GUI.skin.horizontalSlider.fixedHeight = 22f;
            GUI.skin.horizontalSliderThumb.fixedHeight = 28f;
            GUI.skin.horizontalSliderThumb.fixedWidth = 28f;
        }
    }
}
#endif
