using System;
using LitMotion;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Kavanoz görselleri (ArtGen, 9-slice). Build sırasında GameConfig ölçülerine gerilir.
    // pad*: görselin iç alandan (iç sol/sağ duvar, taban, ağız) dışarı taşan payı (birim).
    [Serializable]
    public class JarArt
    {
        public Sprite front, shine, shadow, lidCap, lidSide, dangerLine;
        public float padLeft, padRight, padBottom, padTop;
        public float lidCapHeight = 0.6f, lidOverhang = 0.12f;

        public bool IsValid => front != null;
    }

    // Kavanoz: kalın duvarlar + taban (BoxCollider2D), cam görseli, kırmızı oyun sonu çizgisi, sallama kapağı.
    // Ölçüler GameConfig'ten gelir; Build() sahne kurucu (Editor) tarafından çağrılır.
    // Collider'lar görselden bağımsızdır: görsel değişse de fizik aynı kalır.
    public class Jar : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] SpriteRenderer dangerLine;
        [SerializeField] BoxCollider2D[] wallColliders;
        [Tooltip("Sallama sırasında açılan kapak: tavan + ağzın üstüne uzanan iki yan duvar (yalnızca collider).")]
        [SerializeField] GameObject lid;
        [SerializeField] BoxCollider2D[] lidColliders;
        [Tooltip("Kapağın görseli; collider'lardan ayrı canlandırılır.")]
        [SerializeField] Transform lidVisual;
        [SerializeField] SpriteRenderer[] lidRenderers;

        // Görsel yoksa kullanılan geçici renkler.
        static readonly Color WallColor = new Color(0.55f, 0.75f, 0.85f, 1f);
        static readonly Color InteriorColor = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color LineColor = new Color(0.95f, 0.2f, 0.25f, 0.9f);
        static readonly Color LidColor = new Color(0.55f, 0.75f, 0.85f, 0.55f);

        const float LineThickness = 0.06f;
        const float LidDropHeight = 1.4f; // kapak bu yükseklikten inerek gelir

        Color lineBaseColor;
        Vector3 lineBaseScale;
        float[] lidBaseAlpha;
        MotionHandle lidMove, lidFade;

        public GameConfig Config => config;
        public float InnerLeft => config.JarInnerLeft;
        public float InnerRight => config.JarInnerRight;
        public float LineY => config.GameOverLineY;

        void Awake()
        {
            if (dangerLine != null)
            {
                lineBaseColor = dangerLine.color;
                lineBaseScale = dangerLine.transform.localScale;
            }
            lidBaseAlpha = new float[lidRenderers?.Length ?? 0];
            for (int i = 0; i < lidBaseAlpha.Length; i++) lidBaseAlpha[i] = lidRenderers[i].color.a;

            // Fizik materyali çalışma anında GameConfig'ten üretilir (ayar değişince asset güncellemeye gerek yok).
            var mat = new PhysicsMaterial2D("JarWall") { friction = config.wallFriction, bounciness = 0f };
            foreach (var c in wallColliders) c.sharedMaterial = mat;
            if (lidColliders != null)
                foreach (var c in lidColliders) c.sharedMaterial = mat;
            SetLidActive(false, instant: true);
        }

        // Kapak: collider'lar anında açılır/kapanır. Görsel yukarıdan inip zıplayarak oturur,
        // kalkarken yukarı süzülüp kaybolur.
        public void SetLidActive(bool on, bool instant = false)
        {
            if (lid == null) return;
            foreach (var c in lidColliders) c.enabled = on;
            lid.SetActive(on);
            if (lidVisual == null) return;

            lidMove.TryCancel();
            lidFade.TryCancel();
            if (instant)
            {
                lidVisual.localPosition = Vector3.zero;
                SetLidAlpha(on ? 1f : 0f);
                lidVisual.gameObject.SetActive(on);
                return;
            }

            lidVisual.gameObject.SetActive(true);
            if (on)
            {
                lidMove = LMotion.Create(LidDropHeight, 0f, 0.4f).WithEase(Ease.OutBack)
                    .Bind(lidVisual, (y, t) => t.localPosition = new Vector3(0f, y, 0f))
                    .AddTo(gameObject);
                lidFade = LMotion.Create(0f, 1f, 0.15f).Bind(this, (a, jar) => jar.SetLidAlpha(a)).AddTo(gameObject);
            }
            else
            {
                lidMove = LMotion.Create(0f, LidDropHeight * 0.6f, 0.25f).WithEase(Ease.InQuad)
                    .Bind(lidVisual, (y, t) => t.localPosition = new Vector3(0f, y, 0f))
                    .AddTo(gameObject);
                lidFade = LMotion.Create(1f, 0f, 0.25f)
                    .WithOnComplete(() => { if (lidVisual != null) lidVisual.gameObject.SetActive(false); })
                    .Bind(this, (a, jar) => jar.SetLidAlpha(a)).AddTo(gameObject);
            }
        }

        void SetLidAlpha(float a)
        {
            for (int i = 0; i < lidRenderers.Length; i++)
            {
                var c = lidRenderers[i].color;
                c.a = lidBaseAlpha[i] * a;
                lidRenderers[i].color = c;
            }
        }

        public bool IsLidActive => lid != null && lid.activeSelf && lidColliders[0].enabled;

        // Tehlike göstergesi: 0 = normal, 1 = oyun bitmek üzere (çizgi kalınlaşır ve yanıp söner).
        public void SetDanger(float t01)
        {
            if (dangerLine == null) return;
            if (t01 <= 0f)
            {
                dangerLine.color = lineBaseColor;
                dangerLine.transform.localScale = lineBaseScale;
                return;
            }
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * config.dangerBlinkRate * Mathf.PI * 2f);
            var c = lineBaseColor;
            c.a = Mathf.Lerp(lineBaseColor.a, 0.3f, blink * t01);
            dangerLine.color = c;
            dangerLine.transform.localScale = new Vector3(lineBaseScale.x, lineBaseScale.y * (1f + t01), 1f);
        }

#if UNITY_EDITOR
        public void Build(GameConfig cfg, Sprite square, JarArt art)
        {
            config = cfg;
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            bool hasArt = art != null && art.IsValid;
            float w = cfg.jarInnerWidth, h = cfg.jarInnerHeight, t = cfg.wallThickness;
            float cx = cfg.jarCenterX, floorY = cfg.JarFloorY, rim = cfg.jarRimY;
            float left = cfg.JarInnerLeft, right = cfg.JarInnerRight;
            transform.position = Vector3.zero;

            CreateRect("Interior", square, new Vector2(cx, floorY + h * 0.5f), new Vector2(w, h), InteriorColor, -10, false);

            // Fizik duvarları (görsel varsa yalnızca collider).
            var wallLeft = CreateRect("WallLeft", square, new Vector2(cx - w * 0.5f - t * 0.5f, floorY + h * 0.5f - t * 0.5f),
                new Vector2(t, h + t), WallColor, 5, true, visible: !hasArt);
            var rightWall = CreateRect("WallRight", square, new Vector2(cx + w * 0.5f + t * 0.5f, floorY + h * 0.5f - t * 0.5f),
                new Vector2(t, h + t), WallColor, 5, true, visible: !hasArt);
            var floor = CreateRect("Floor", square, new Vector2(cx, floorY - t * 0.5f),
                new Vector2(w + 2f * t, t), WallColor, 5, true, visible: !hasArt);
            wallColliders = new[] { wallLeft.GetComponent<BoxCollider2D>(), rightWall.GetComponent<BoxCollider2D>(), floor.GetComponent<BoxCollider2D>() };

            if (hasArt)
            {
                // Cam gövde (duvarlar + taban + ağız halkası) meyvelerin önünde.
                float x0 = left - art.padLeft, x1 = right + art.padRight;
                float y0 = floorY - art.padBottom, y1 = rim + art.padTop;
                CreateSliced("JarFront", art.front, new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f),
                    new Vector2(x1 - x0, y1 - y0), Color.white, 5);
                // Cam parlaması (meyvelerin önünde, soluk)
                if (art.shine != null)
                    CreateSliced("JarShine", art.shine, new Vector2(left + 0.4f, floorY + h * 0.5f + 0.4f),
                        new Vector2(art.shine.bounds.size.x, h * 0.72f), new Color(1f, 1f, 1f, 0.35f), 6);
                // Alt gölge
                if (art.shadow != null)
                {
                    var sh = CreateSimple("JarShadow", art.shadow, new Vector2(cx, floorY - t - 0.02f), -40);
                    var b = art.shadow.bounds.size;
                    sh.transform.localScale = new Vector3((w + 2f * t + 0.8f) / b.x, 0.7f / b.y, 1f);
                }
            }

            // Kırmızı çizgi
            if (hasArt && art.dangerLine != null)
            {
                // Tam sayıda karo: uçlarda yarım kesik kalmasın, çizgi ortalansın.
                var tile = art.dangerLine.bounds.size;
                float lineW = Mathf.Max(1, Mathf.FloorToInt(w / tile.x)) * tile.x;
                var go = CreateSliced("DangerLine", art.dangerLine, new Vector2(cx, cfg.GameOverLineY),
                    new Vector2(lineW, tile.y), Color.white, 7);
                var sr = go.GetComponent<SpriteRenderer>();
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(lineW, tile.y);
                dangerLine = sr;
            }
            else
            {
                dangerLine = CreateRect("DangerLine", square, new Vector2(cx, cfg.GameOverLineY), new Vector2(w, LineThickness), LineColor, 6, false)
                    .GetComponent<SpriteRenderer>();
            }

            // Kapak collider'ları: ağzın lidExtraHeight yukarısında tavan + ağızdan tavana uzanan yan duvarlar.
            // Ağızdan hafif taşan meyvelerle çakışmaz; sallamada meyveler dışarı uçamaz.
            lid = new GameObject("Lid");
            lid.transform.SetParent(transform, false);
            float lidH = cfg.shake.lidExtraHeight;
            var lidTop = CreateRect("LidTop", square, new Vector2(cx, rim + lidH + t * 0.5f), new Vector2(w + 2f * t, t), LidColor, -5, true, visible: !hasArt);
            var lidLeft = CreateRect("LidLeft", square, new Vector2(left - t * 0.5f, rim + lidH * 0.5f), new Vector2(t, lidH), LidColor, -5, true, visible: !hasArt);
            var lidRight = CreateRect("LidRight", square, new Vector2(right + t * 0.5f, rim + lidH * 0.5f), new Vector2(t, lidH), LidColor, -5, true, visible: !hasArt);
            foreach (var go in new[] { lidTop, lidLeft, lidRight }) go.transform.SetParent(lid.transform, true);
            lidColliders = new[] { lidTop.GetComponent<BoxCollider2D>(), lidLeft.GetComponent<BoxCollider2D>(), lidRight.GetComponent<BoxCollider2D>() };

            // Kapak görseli (ayrı nesne: animasyon collider'ları oynatmaz).
            var visual = new GameObject("LidVisual");
            visual.transform.SetParent(transform, false);
            lidVisual = visual.transform;
            if (hasArt && art.lidCap != null && art.lidSide != null)
            {
                float sideW = art.lidSide.bounds.size.x;
                var sl = CreateSliced("LidSideLeft", art.lidSide, new Vector2(left - t * 0.5f, rim + lidH * 0.5f + 0.1f), new Vector2(sideW, lidH + 0.2f), Color.white, 5);
                var sr = CreateSliced("LidSideRight", art.lidSide, new Vector2(right + t * 0.5f, rim + lidH * 0.5f + 0.1f), new Vector2(sideW, lidH + 0.2f), Color.white, 5);
                sr.GetComponent<SpriteRenderer>().flipX = true;
                float capW = w + 2f * t + 2f * art.lidOverhang;
                var cap = CreateSliced("LidCap", art.lidCap, new Vector2(cx, rim + lidH + t * 0.5f), new Vector2(capW, art.lidCapHeight), Color.white, 8);
                foreach (var go in new[] { sl, sr, cap }) go.transform.SetParent(visual.transform, true);
                lidRenderers = new[] { sl.GetComponent<SpriteRenderer>(), sr.GetComponent<SpriteRenderer>(), cap.GetComponent<SpriteRenderer>() };
            }
            else
            {
                // Geçici görsel: collider'larla aynı yerde yarı saydam kareler.
                var rs = new SpriteRenderer[lidColliders.Length];
                for (int i = 0; i < lidColliders.Length; i++)
                {
                    var src = lidColliders[i].transform;
                    var go = CreateRect(src.name + "Visual", square, src.position, src.localScale, LidColor, -5, false);
                    go.transform.SetParent(visual.transform, true);
                    rs[i] = go.GetComponent<SpriteRenderer>();
                }
                lidRenderers = rs;
            }
            lid.SetActive(false);
            visual.SetActive(false);
        }

        GameObject CreateRect(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, int order, bool collider, bool visible = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f); // kare sprite 1x1 birim

            if (visible)
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = color;
                sr.sortingOrder = order;
            }

            if (collider) go.AddComponent<BoxCollider2D>(); // 1x1, ölçekle büyür
            return go;
        }

        // 9-slice sprite: ölçek yerine SpriteRenderer.size ile gerilir (köşeler bozulmaz).
        GameObject CreateSliced(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = order;
            return go;
        }

        GameObject CreateSimple(string name, Sprite sprite, Vector2 center, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return go;
        }
#endif
    }
}
