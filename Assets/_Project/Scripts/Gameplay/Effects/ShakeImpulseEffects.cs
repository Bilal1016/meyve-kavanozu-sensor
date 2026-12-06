using LitMotion;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace MeyveKavanozu.Gameplay
{
    // Sallama itkisi görselleri (ShakeController.OnImpulse):
    //   • kavanozun içinde meyvelerin savrulduğu yöne akan hız çizgileri (havuzlu sprite'lar),
    //   • o yöndeki kavanoz duvarından parıltı püskürmesi (paylaşılan parçacık sistemi).
    public class ShakeImpulseEffects : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] ShakeController shake;
        [SerializeField] Jar jar;
        [SerializeField] Sprite swooshSprite;
        [SerializeField] Material sparkleMaterial;

        const int SwooshOrder = 6, SparkleOrder = 10;

        ObjectPool<SpriteRenderer> swooshes;
        ParticleSystem sparkles;

        EffectsSettings Fx => config.fx;

        void Awake()
        {
            sparkles = FxEmitter.Create(transform, "WallSparkles", sparkleMaterial, SparkleOrder, 0f, 120,
                stretch: false, shrink: true, spin: true);
            swooshes = new ObjectPool<SpriteRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("Swoosh");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = swooshSprite;
                    sr.sortingOrder = SwooshOrder;
                    return sr;
                },
                actionOnGet: s => s.gameObject.SetActive(true),
                actionOnRelease: s => s.gameObject.SetActive(false),
                actionOnDestroy: s => { if (s != null) Destroy(s.gameObject); },
                collectionCheck: false, defaultCapacity: 12, maxSize: 40);
            PoolPrewarm.Fill(swooshes, 20);
        }

        void OnEnable() => shake.OnImpulse += Play;
        void OnDisable() => shake.OnImpulse -= Play;

        public void Play(Vector2 dir, float strength01)
        {
            if (dir == Vector2.zero) return;
            dir.Normalize();
            float s = Mathf.Clamp01(strength01);
            var cfg = jar.Config;
            float left = cfg.JarInnerLeft, right = cfg.JarInnerRight;
            float floor = cfg.JarFloorY, top = cfg.GameOverLineY;

            // Hız çizgileri
            int n = Mathf.RoundToInt(Mathf.Lerp(Fx.swooshMin, Fx.swooshMax, s));
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                float len = Random.Range(Fx.swooshLength.x, Fx.swooshLength.y) * (0.7f + 0.3f * s);
                // Çizgi hareketini bitirdiğinde de kavanozun içinde kalsın: gidiş yönündeki kenardan pay bırak.
                var lead = dir * (Fx.swooshTravel + len * 0.5f);
                float x0 = left + 0.4f + Mathf.Max(0f, -lead.x), x1 = right - 0.4f - Mathf.Max(0f, lead.x);
                float y0 = floor + 0.4f + Mathf.Max(0f, -lead.y), y1 = top - 0.4f - Mathf.Max(0f, lead.y);
                var start = new Vector2(x0 < x1 ? Random.Range(x0, x1) : (left + right) * 0.5f,
                                        y0 < y1 ? Random.Range(y0, y1) : (floor + top) * 0.5f);
                Swoosh(start, dir, angle, len, Random.Range(0f, 0.06f));
            }

            // Duvar parıltısı: savrulma yönündeki duvar
            var p = new ParticleSystem.EmitParams();
            bool horizontal = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            int count = Mathf.RoundToInt(Fx.wallSparkles * (0.5f + 0.5f * s));
            for (int i = 0; i < count; i++)
            {
                Vector2 pos = horizontal
                    ? new Vector2(dir.x > 0 ? right : left, Random.Range(floor + 0.3f, top))
                    : new Vector2(Random.Range(left + 0.3f, right - 0.3f), dir.y > 0 ? top : floor);
                p.position = pos;
                p.velocity = (-dir + Random.insideUnitCircle * 0.8f) * Random.Range(0.6f, 1.6f);
                p.startSize = Random.Range(Fx.wallSparkleSize.x, Fx.wallSparkleSize.y);
                p.startLifetime = Random.Range(0.3f, 0.5f);
                p.rotation = Random.Range(0f, 90f);
                p.startColor = Fx.wallSparkleColor;
                sparkles.Emit(p, 1);
            }
        }

        void Swoosh(Vector2 start, Vector2 dir, float angle, float length, float delay)
        {
            var sr = swooshes.Get();
            var t = sr.transform;
            t.position = start;
            t.rotation = Quaternion.Euler(0f, 0f, angle);
            var b = swooshSprite.bounds.size;
            t.localScale = new Vector3(length / b.x, Fx.swooshWidth / b.y, 1f);
            var col = Fx.swooshColor;
            col.a = 0f;
            sr.color = col;
            var st = new SwooshState { sr = sr, start = start, end = start + dir * Fx.swooshTravel, alpha = Fx.swooshAlpha, color = Fx.swooshColor };
            LMotion.Create(0f, 1f, Fx.swooshDuration)
                .WithDelay(delay)
                .WithEase(Ease.OutQuad)
                .WithOnComplete(() => swooshes.Release(sr))
                .Bind(st, (k, s) =>
                {
                    s.sr.transform.position = Vector2.Lerp(s.start, s.end, k);
                    // Hızlı belir, yavaş sol
                    float a = k < 0.2f ? k / 0.2f : 1f - (k - 0.2f) / 0.8f;
                    var c = s.color;
                    c.a = s.alpha * a;
                    s.sr.color = c;
                })
                .AddTo(sr.gameObject);
        }

        class SwooshState
        {
            public SpriteRenderer sr;
            public Vector2 start, end;
            public float alpha;
            public Color color;
        }
    }
}
