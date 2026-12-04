using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Arka plan: kamerayı her oranda (9:16, 20:9) kaplayan gradyan + yavaşça süzülen bokeh daireleri.
    // Paralaks: Physics2D.gravity yönü değişince (sallama modu) katmanlar derinlikleriyle orantılı kayar.
    // Ek sensör açmaz; yalnızca mevcut yerçekimi yönünü okur.
    public class BackgroundParallax : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Camera cam;
        [SerializeField] SpriteRenderer gradient;
        [SerializeField] Sprite bokehSprite;
        [SerializeField] int sortingOrder = -100;

        struct Bokeh
        {
            public Transform tr;
            public Vector2 uv;      // görünür alandaki konumu (0..1)
            public float depth;     // 0 = uzak (az kayar), 1 = yakın
            public float phase;
        }

        Bokeh[] bokehs;
        Vector2 parallax, parallaxVel;

        void Start()
        {
            var s = config.background;
            var rng = new System.Random(s.seed);
            bokehs = new Bokeh[s.bokehCount];
            for (int i = 0; i < bokehs.Length; i++)
            {
                var go = new GameObject("Bokeh");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bokehSprite;
                float depth = (float)rng.NextDouble();
                sr.sortingOrder = sortingOrder + 1 + Mathf.RoundToInt(depth * 3f);
                var c = s.bokehColors.Length > 0 ? s.bokehColors[rng.Next(s.bokehColors.Length)] : Color.white;
                c.a = Mathf.Lerp(s.bokehAlphaRange.x, s.bokehAlphaRange.y, (float)rng.NextDouble());
                sr.color = c;
                // Yakın katmanlar daha büyük
                float size = Mathf.Lerp(s.bokehSizeRange.x, s.bokehSizeRange.y, 0.35f * (float)rng.NextDouble() + 0.65f * depth);
                go.transform.localScale = Vector3.one * size;
                bokehs[i] = new Bokeh
                {
                    tr = go.transform,
                    uv = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()),
                    depth = depth,
                    phase = (float)rng.NextDouble() * 100f
                };
            }
        }

        void LateUpdate()
        {
            if (cam == null) return;
            var s = config.background;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            Vector3 c = cam.transform.position;
            transform.position = new Vector3(c.x, c.y, 0f);

            // Gradyan görünür alanı tamamen kaplar.
            if (gradient != null && gradient.sprite != null)
            {
                var b = gradient.sprite.bounds.size;
                gradient.transform.localScale = new Vector3(w / b.x * 1.05f, h / b.y * 1.05f, 1f);
            }

            // Eğim paralaksı: yerçekimi normalde aşağı; sapma kadar katmanlar ters yöne kayar.
            var g = Physics2D.gravity;
            Vector2 target = g.sqrMagnitude > 0.01f ? -(g.normalized - Vector2.down) * s.tiltParallax : Vector2.zero;
            parallax = Vector2.SmoothDamp(parallax, target, ref parallaxVel, s.parallaxSmoothing);

            if (bokehs == null) return;
            float t = Time.time * s.driftSpeed;
            for (int i = 0; i < bokehs.Length; i++)
            {
                ref var k = ref bokehs[i];
                var drift = new Vector2(Mathf.Sin(t + k.phase), Mathf.Cos(t * 0.8f + k.phase * 1.3f)) * s.driftAmplitude;
                var p = new Vector2((k.uv.x - 0.5f) * w, (k.uv.y - 0.5f) * h) + drift * (0.5f + k.depth) + parallax * k.depth;
                k.tr.localPosition = p;
            }
        }
    }
}
