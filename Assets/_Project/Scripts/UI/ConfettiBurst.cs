using System.Collections.Generic;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Arayüz konfetisi (yeni rekor): havuzlu Image parçaları, basit fizik (yerçekimi + sürüklenme +
    // sallanma), unscaled zaman. Parçacık sistemi yerine UI içinde olduğu için panelin üstünde çizilir.
    public class ConfettiBurst : MonoBehaviour
    {
        [SerializeField] int count = 70;
        [SerializeField] float gravity = -1900f;      // referans piksel / sn²
        [SerializeField] float lifetime = 2.6f;

        struct Piece
        {
            public RectTransform rect;
            public Image image;
            public Vector2 velocity;
            public float spin, wobble, phase, age;
        }

        readonly List<Piece> live = new List<Piece>();
        readonly Stack<Image> pool = new Stack<Image>();
        UiTheme theme;

        void Awake() => theme = UiTheme.Load();

        // origin: bu nesnenin yerel koordinatında patlama noktası.
        public void Play(Vector2 origin)
        {
            for (int i = 0; i < count; i++)
            {
                var img = pool.Count > 0 ? pool.Pop() : Create();
                img.gameObject.SetActive(true);
                img.sprite = theme.confetti != null && theme.confetti.Length > 0
                    ? theme.confetti[Random.Range(0, theme.confetti.Length)]
                    : theme.circleWhite;
                img.color = theme.candy[Random.Range(0, theme.candy.Length)];
                var r = img.rectTransform;
                r.anchoredPosition = origin;
                float s = Random.Range(22f, 38f);
                r.sizeDelta = new Vector2(s, s * Random.Range(0.55f, 1f));
                r.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                // Yukarı doğru yelpaze
                float ang = Random.Range(35f, 145f) * Mathf.Deg2Rad;
                float speed = Random.Range(900f, 2100f);
                live.Add(new Piece
                {
                    rect = r, image = img,
                    velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed,
                    spin = Random.Range(-540f, 540f),
                    wobble = Random.Range(4f, 9f),
                    phase = Random.Range(0f, 6.28f),
                    age = 0f
                });
            }
        }

        Image Create()
        {
            var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.age += dt;
                if (p.age >= lifetime)
                {
                    p.image.gameObject.SetActive(false);
                    pool.Push(p.image);
                    live.RemoveAt(i);
                    continue;
                }
                p.velocity.y += gravity * dt;
                p.velocity *= 1f - 1.8f * dt;                            // hava sürtünmesi
                if (p.velocity.y < -520f) p.velocity.y = -520f;           // süzülerek düşsün
                float sway = Mathf.Sin(p.age * p.wobble + p.phase) * 160f;
                p.rect.anchoredPosition += (p.velocity + new Vector2(sway, 0f)) * dt;
                p.rect.localRotation = Quaternion.Euler(0f, 0f, p.rect.localEulerAngles.z + p.spin * dt);
                var c = p.image.color;
                c.a = Mathf.Clamp01((lifetime - p.age) / 0.4f);
                p.image.color = c;
                live[i] = p;
            }
        }
    }
}
