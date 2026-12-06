using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Ana menü arka planında yavaşça yukarı süzülüp dönen meyveler (atlas sprite'ları).
    // Üstten çıkan meyve alttan rastgele bir meyve olarak yeniden girer.
    public class MenuFloatingFruits : MonoBehaviour
    {
        [SerializeField] FruitChain chain;
        [SerializeField] int count = 9;
        [SerializeField] Vector2 sizeRange = new Vector2(90f, 170f);
        [SerializeField] Vector2 speedRange = new Vector2(45f, 95f);   // referans piksel / sn
        [SerializeField] float alpha = 0.55f;
        [SerializeField] RectTransform[] keepClear;                   // logo: meyveler yaklaşınca solar
        [SerializeField] float keepClearInset = 60f;                  // yazı kutusu görünen yazıdan geniş
        [SerializeField] float fadeDistance = 70f;

        readonly Vector3[] corners = new Vector3[4];

        struct Item
        {
            public RectTransform rect;
            public Image image;
            public float speed, spin, swayAmp, swayFreq, phase, x;
        }

        Item[] items;
        RectTransform area;

        void Start()
        {
            area = (RectTransform)transform;
            items = new Item[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FloatFruit", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.useSpriteMesh = true;          // sıkı paketli atlas: komşu meyve sızmasın
                img.preserveAspect = true;
                items[i] = new Item { rect = img.rectTransform, image = img };
                // Başlangıçta ekrana yayılmış olsunlar
                Respawn(ref items[i], Random.value);
            }
        }

        void Respawn(ref Item it, float y01)
        {
            var def = chain.Get(Random.Range(0, chain.Count));
            it.image.sprite = def.Sprite;
            it.image.color = new Color(1f, 1f, 1f, alpha);
            float size = Random.Range(sizeRange.x, sizeRange.y);
            it.rect.sizeDelta = new Vector2(size, size);
            it.speed = Random.Range(speedRange.x, speedRange.y);
            it.spin = Random.Range(-25f, 25f);
            it.swayAmp = Random.Range(10f, 40f);
            it.swayFreq = Random.Range(0.3f, 0.7f);
            it.phase = Random.Range(0f, 6.28f);
            var r = area.rect;
            it.x = Random.Range(r.xMin + size * 0.3f, r.xMax - size * 0.3f);
            it.rect.anchoredPosition = new Vector2(it.x, Mathf.Lerp(r.yMin - size, r.yMax, y01));
            it.rect.localEulerAngles = new Vector3(0f, 0f, Random.Range(0f, 360f));
        }

        // 0 = korunan alanın üstünde, 1 = yeterince uzakta.
        float Visibility(RectTransform fruit)
        {
            float v = 1f;
            Vector2 c = area.InverseTransformPoint(fruit.position);
            float radius = fruit.sizeDelta.x * 0.5f;
            foreach (var zone in keepClear)
            {
                if (zone == null) continue;
                zone.GetWorldCorners(corners);
                Vector2 min = area.InverseTransformPoint(corners[0]);
                Vector2 max = area.InverseTransformPoint(corners[2]);
                float dx = Mathf.Max(0f, min.x + keepClearInset - c.x, c.x - (max.x - keepClearInset));
                float dy = Mathf.Max(0f, min.y - c.y, c.y - max.y);
                float gap = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                v = Mathf.Min(v, Mathf.Clamp01(gap / fadeDistance));
            }
            return v;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            var r = area.rect;
            for (int i = 0; i < items.Length; i++)
            {
                ref var it = ref items[i];
                var p = it.rect.anchoredPosition;
                p.y += it.speed * dt;
                p.x = it.x + Mathf.Sin(t * it.swayFreq + it.phase) * it.swayAmp;
                it.rect.anchoredPosition = p;
                it.rect.localEulerAngles += new Vector3(0f, 0f, it.spin * dt);
                if (p.y - it.rect.sizeDelta.y > r.yMax) Respawn(ref it, 0f);
                it.image.color = new Color(1f, 1f, 1f, alpha * Visibility(it.rect));
            }
        }
    }
}
