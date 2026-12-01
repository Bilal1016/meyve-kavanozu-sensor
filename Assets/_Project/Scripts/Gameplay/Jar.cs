using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Kavanoz: kalın duvarlar + taban (BoxCollider2D), yarı saydam iç alan, kırmızı oyun sonu çizgisi.
    // Ölçüler GameConfig'ten gelir; Build() sahne kurucu (Editor) tarafından çağrılır.
    public class Jar : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] SpriteRenderer dangerLine;
        [SerializeField] BoxCollider2D[] wallColliders;

        // Geçici renkler (Faz 3'te cam görseliyle değişecek).
        static readonly Color WallColor = new Color(0.55f, 0.75f, 0.85f, 1f);
        static readonly Color InteriorColor = new Color(0.85f, 0.95f, 1f, 0.55f);
        static readonly Color LineColor = new Color(0.95f, 0.2f, 0.25f, 0.9f);

        const float LineThickness = 0.06f;
        Color lineBaseColor;

        public GameConfig Config => config;
        public float InnerLeft => config.JarInnerLeft;
        public float InnerRight => config.JarInnerRight;
        public float LineY => config.GameOverLineY;

        void Awake()
        {
            if (dangerLine != null) lineBaseColor = dangerLine.color;

            // Fizik materyali çalışma anında GameConfig'ten üretilir (ayar değişince asset güncellemeye gerek yok).
            var mat = new PhysicsMaterial2D("JarWall") { friction = config.wallFriction, bounciness = 0f };
            foreach (var c in wallColliders) c.sharedMaterial = mat;
        }

        // Tehlike göstergesi: 0 = normal, 1 = oyun bitmek üzere (çizgi yanıp söner).
        public void SetDanger(float t01)
        {
            if (dangerLine == null) return;
            var s = dangerLine.transform.localScale;
            if (t01 <= 0f)
            {
                dangerLine.color = lineBaseColor;
                dangerLine.transform.localScale = new Vector3(s.x, LineThickness, 1f);
                return;
            }
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * config.dangerBlinkRate * Mathf.PI * 2f);
            dangerLine.color = Color.Lerp(lineBaseColor, Color.white, blink * t01);
            dangerLine.transform.localScale = new Vector3(s.x, LineThickness * (1f + t01), 1f);
        }

#if UNITY_EDITOR
        public void Build(GameConfig cfg, Sprite square)
        {
            config = cfg;
            for (int i = transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(transform.GetChild(i).gameObject);

            float w = cfg.jarInnerWidth, h = cfg.jarInnerHeight, t = cfg.wallThickness;
            float cx = cfg.jarCenterX, floorY = cfg.JarFloorY;
            transform.position = Vector3.zero;

            CreateRect("Interior", square, new Vector2(cx, floorY + h * 0.5f), new Vector2(w, h), InteriorColor, -10, false);

            var left = CreateRect("WallLeft", square, new Vector2(cx - w * 0.5f - t * 0.5f, floorY + h * 0.5f - t * 0.5f),
                new Vector2(t, h + t), WallColor, 5, true);
            var right = CreateRect("WallRight", square, new Vector2(cx + w * 0.5f + t * 0.5f, floorY + h * 0.5f - t * 0.5f),
                new Vector2(t, h + t), WallColor, 5, true);
            var floor = CreateRect("Floor", square, new Vector2(cx, floorY - t * 0.5f),
                new Vector2(w + 2f * t, t), WallColor, 5, true);
            wallColliders = new[] { left.GetComponent<BoxCollider2D>(), right.GetComponent<BoxCollider2D>(), floor.GetComponent<BoxCollider2D>() };

            dangerLine = CreateRect("DangerLine", square, new Vector2(cx, cfg.GameOverLineY), new Vector2(w, LineThickness), LineColor, 6, false)
                .GetComponent<SpriteRenderer>();
        }

        GameObject CreateRect(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, int order, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f); // kare sprite 1x1 birim

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;

            if (collider) go.AddComponent<BoxCollider2D>(); // 1x1, ölçekle büyür
            return go;
        }
#endif
    }
}
