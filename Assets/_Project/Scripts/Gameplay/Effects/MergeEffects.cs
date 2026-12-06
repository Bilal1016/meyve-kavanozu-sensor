using LitMotion;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

namespace MeyveKavanozu.Gameplay
{
    // Birleşme efektleri: MergeSystem.OnMerge'i dinler.
    //   Normal: meyve rengine göre meyve suyu damlaları + sıçrama lekesi + şok dalgası + parıltı + uçan "+puan"
    //   Büyük (ananas ve üstü): daha çok parçacık, çift halka, hafif kamera itkisi
    //   Karpuz patlaması: konfeti, parlama, üç halka, büyük "+puan", kamera sarsıntısı
    // Parçacıklar paylaşılan ParticleSystem'lerde (sabit tampon), sprite darbeleri ve yazılar ObjectPool'da.
    public class MergeEffects : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] MergeSystem mergeSystem;
        [SerializeField] FruitChain chain;
        [SerializeField] CameraShake cameraShake;

        [Header("Parçacık materyalleri")]
        [SerializeField] Material dropletMaterial;
        [SerializeField] Material starMaterial;
        [SerializeField] Material confettiMaterial;

        [Header("Sprite darbeleri")]
        [SerializeField] Sprite splatSprite;
        [SerializeField] Sprite ringSprite;
        [SerializeField] Sprite glowSprite;

        [Header("Uçan puan")]
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Material scoreMaterial;

        // Sıralama: meyveler 0, cam ön yüz 5, parlama 6, kırmızı çizgi 7, kapak 8.
        const int SplatOrder = -1, DropletOrder = 4, RingOrder = 9, StarOrder = 10, ConfettiOrder = 11, FlashOrder = 12, TextOrder = 20;

        ParticleSystem droplets, stars, confetti;
        ObjectPool<SpriteRenderer> pulses;
        ObjectPool<TextMeshPro> texts;

        EffectsSettings Fx => config.fx;

        void Awake()
        {
            droplets = FxEmitter.Create(transform, "Droplets", dropletMaterial, DropletOrder, Fx.dropletGravity, 400, stretch: true, shrink: true, spin: false);
            stars = FxEmitter.Create(transform, "Sparkles", starMaterial, StarOrder, 0f, 120, stretch: false, shrink: true, spin: true);
            confetti = FxEmitter.Create(transform, "Confetti", confettiMaterial, ConfettiOrder, 1.0f, 200, stretch: false, shrink: false, spin: true);

            pulses = new ObjectPool<SpriteRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("Pulse");
                    go.transform.SetParent(transform, false);
                    return go.AddComponent<SpriteRenderer>();
                },
                actionOnGet: s => s.gameObject.SetActive(true),
                actionOnRelease: s => s.gameObject.SetActive(false),
                actionOnDestroy: s => { if (s != null) Destroy(s.gameObject); },
                collectionCheck: false, defaultCapacity: 32, maxSize: 96);

            texts = new ObjectPool<TextMeshPro>(
                createFunc: CreateText,
                actionOnGet: t => t.gameObject.SetActive(true),
                actionOnRelease: t => t.gameObject.SetActive(false),
                actionOnDestroy: t => { if (t != null) Destroy(t.gameObject); },
                collectionCheck: false, defaultCapacity: 40, maxSize: 64);

            PoolPrewarm.Fill(pulses, 32);
            PoolPrewarm.Fill(texts, 40);
        }

        void OnEnable() => mergeSystem.OnMerge += HandleMerge;
        void OnDisable() => mergeSystem.OnMerge -= HandleMerge;

        void HandleMerge(MergeResult result, Vector2 pos)
        {
            var tier = MergeFxRules.Tier(result, Fx.bigMergeMinLevel);
            if (tier == MergeFxTier.None) return;
            int level = MergeFxRules.EffectLevel(result);
            var def = chain.Get(level);
            int points = ScoreRules.PointsFor(result, config.scoreMultiplier, config.watermelonBonus);
            Play(tier, level, def.Color, pos, points);
        }

        // Testler/ekran görüntüsü için de çağrılabilir.
        public void Play(MergeFxTier tier, int level, Color juice, Vector2 pos, int points)
        {
            float r = config.GetRadius(level);
            float d = r * 2f;
            bool big = tier != MergeFxTier.Normal;

            // Meyve suyu: leke + damlalar
            Pulse(splatSprite, pos, juice, d * Fx.splatScale * 0.5f, d * Fx.splatScale, Fx.splatDuration, SplatOrder, 0.9f, 0f);
            int nDrop = MergeFxRules.ParticleCount(Fx.dropletBase, Fx.dropletPerLevel, level, tier, Fx.bigMultiplier, Fx.dropletMax);
            EmitDroplets(pos, r, juice, nDrop);

            // Şok dalgası (büyükte iki halka)
            var ringColor = Color.Lerp(juice, Color.white, 0.55f);
            Pulse(ringSprite, pos, ringColor, d * Fx.ringFrom, d * Fx.ringTo, Fx.ringDuration, RingOrder, 0.85f, 0f);
            if (big) Pulse(ringSprite, pos, Color.white, d * Fx.ringFrom, d * Fx.ringTo * 1.35f, Fx.ringDuration * 1.4f, RingOrder, 0.7f, 0.08f);

            // Parıltı
            int nStar = MergeFxRules.ParticleCount(Fx.sparkleBase, Fx.sparklePerLevel, level, tier, Fx.bigMultiplier, 30);
            EmitStars(pos, r, nStar);

            if (tier == MergeFxTier.Celebration)
            {
                Pulse(glowSprite, pos, new Color(1f, 0.96f, 0.85f), 1f, Fx.flashScale, Fx.flashDuration, FlashOrder, 0.85f, 0f);
                Pulse(ringSprite, pos, Fx.confettiColors.Length > 0 ? Fx.confettiColors[0] : Color.white,
                    d * Fx.ringFrom, d * Fx.ringTo * 1.8f, Fx.ringDuration * 1.8f, RingOrder, 0.8f, 0.16f);
                EmitConfetti(pos, Fx.confettiCount);
                if (cameraShake != null) cameraShake.Kick(Vector2.up, Fx.celebrationShake);
            }
            else if (tier == MergeFxTier.Big && cameraShake != null)
            {
                cameraShake.Kick(Vector2.down, Fx.bigShake);
            }

            if (points > 0)
            {
                float size = tier == MergeFxTier.Celebration ? Fx.celebrationFontSize : Fx.scoreFontSize + Fx.scoreFontPerLevel * level;
                FloatText("+" + points, pos + Vector2.up * r * 0.3f, size);
            }
        }

        // ---------- Parçacıklar ----------

        void EmitDroplets(Vector2 pos, float r, Color juice, int count)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.35f).normalized; // biraz yukarı fışkırır
                p.position = pos + dir * r * 0.7f;
                p.velocity = dir * Random.Range(Fx.dropletSpeed.x, Fx.dropletSpeed.y) * (0.7f + r * 0.5f);
                p.startSize = Random.Range(Fx.dropletSize.x, Fx.dropletSize.y) * (0.8f + r * 0.5f);
                p.startLifetime = Random.Range(Fx.dropletLifetime.x, Fx.dropletLifetime.y);
                p.startColor = Vary(juice, 0.12f);
                droplets.Emit(p, 1);
            }
        }

        void EmitStars(Vector2 pos, float r, int count)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                var off = Random.insideUnitCircle * r * 1.1f;
                p.position = pos + off;
                p.velocity = off.normalized * Random.Range(0.4f, 1.2f);
                p.startSize = Random.Range(Fx.sparkleSize.x, Fx.sparkleSize.y) * (0.8f + r * 0.4f);
                p.startLifetime = Random.Range(0.35f, 0.6f);
                p.rotation = Random.Range(0f, 90f);
                p.startColor = Fx.sparkleColor;
                stars.Emit(p, 1);
            }
        }

        void EmitConfetti(Vector2 pos, int count)
        {
            var p = new ParticleSystem.EmitParams();
            var colors = Fx.confettiColors;
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(25f, 155f) * Mathf.Deg2Rad; // yukarı yelpaze
                p.position = pos;
                p.velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(Fx.confettiSpeed.x, Fx.confettiSpeed.y);
                p.startSize = Random.Range(0.18f, 0.32f);
                p.startLifetime = Random.Range(1.2f, 1.9f);
                p.rotation = Random.Range(0f, 360f);
                p.startColor = colors.Length > 0 ? colors[Random.Range(0, colors.Length)] : Color.white;
                confetti.Emit(p, 1);
            }
        }

        static Color Vary(Color c, float amount)
        {
            float k = 1f + Random.Range(-amount, amount);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1f);
        }

        // ---------- Havuzlu sprite darbesi (leke, halka, parlama) ----------

        void Pulse(Sprite sprite, Vector2 pos, Color color, float fromSize, float toSize, float duration, int order,
            float alpha, float delay)
        {
            if (sprite == null) return;
            var sr = pulses.Get();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * fromSize;
            var c = color;
            c.a = delay > 0f ? 0f : alpha;
            sr.color = c;
            var state = new PulseState { sr = sr, from = fromSize, to = toSize, color = color, alpha = alpha };
            LMotion.Create(0f, 1f, duration)
                .WithDelay(delay)
                .WithEase(Ease.OutCubic)
                .WithOnComplete(() => pulses.Release(sr))
                .Bind(state, (t, s) =>
                {
                    s.sr.transform.localScale = Vector3.one * Mathf.Lerp(s.from, s.to, t);
                    var col = s.color;
                    col.a = s.alpha * (1f - t);
                    s.sr.color = col;
                })
                .AddTo(sr.gameObject);
        }

        class PulseState
        {
            public SpriteRenderer sr;
            public float from, to, alpha;
            public Color color;
        }

        // ---------- Havuzlu uçan puan yazısı ----------

        TextMeshPro CreateText()
        {
            var go = new GameObject("ScorePopup");
            go.transform.SetParent(transform, false);
            var t = go.AddComponent<TextMeshPro>();
            if (font != null) t.font = font;
            if (scoreMaterial != null) t.fontSharedMaterial = scoreMaterial;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
            t.GetComponent<MeshRenderer>().sortingOrder = TextOrder;
            return t;
        }

        void FloatText(string text, Vector2 pos, float fontSize)
        {
            var t = texts.Get();
            t.text = text;
            t.fontSize = fontSize;
            t.color = Fx.scoreColor;
            t.alpha = 1f;
            t.transform.position = pos;
            t.transform.localScale = Vector3.one * 0.4f;
            var state = new TextState { t = t, start = pos, rise = Fx.scoreRise };
            LMotion.Create(0f, 1f, Fx.scoreDuration)
                .WithOnComplete(() => texts.Release(t))
                .Bind(state, (k, s) =>
                {
                    // Yükselme (yavaşlayarak), zıplayarak büyüme, son %35'te solma
                    float up = 1f - (1f - k) * (1f - k);
                    s.t.transform.position = s.start + Vector2.up * s.rise * up;
                    float pop = k < 0.25f ? Mathf.Lerp(0.4f, 1.15f, k / 0.25f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.25f) / 0.2f));
                    s.t.transform.localScale = Vector3.one * pop;
                    s.t.alpha = k < 0.65f ? 1f : 1f - (k - 0.65f) / 0.35f;
                })
                .AddTo(t.gameObject);
        }

        class TextState
        {
            public TextMeshPro t;
            public Vector2 start;
            public float rise;
        }
    }
}
