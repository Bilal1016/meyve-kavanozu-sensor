using LitMotion;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Sallama sırasında ekran kenarında şeker renkli vinyet:
    //   • renkler (pembe → turuncu → sarı) döngüyle akar, opaklık hafifçe nabız atar;
    //   • itki anında meyvelerin savrulduğu yöndeki kenar parlar (yön = itki yönü).
    // Vinyet 9-slice: kenar bandı her ekran oranında aynı kalınlıkta.
    public class ShakeVignette : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] ShakeController shake;
        [SerializeField] Image image;
        [Tooltip("Yönlü kenar parlamaları: sol, sağ, alt, üst.")]
        [SerializeField] Image[] edges = new Image[4];

        static readonly Vector2[] EdgeNormals = { Vector2.left, Vector2.right, Vector2.down, Vector2.up };

        MotionHandle fade, cycle, flash;
        float visibility;     // 0..1 (açılıp kapanma)
        float cycleT;         // 0..1 renk döngüsü
        float flashAmount;    // 0..1 itki parlaması
        Vector2 flashDir;

        EffectsSettings Fx => config.fx;

        void Awake()
        {
            image.raycastTarget = false;
            foreach (var e in edges)
                if (e != null) e.raycastTarget = false;
            Apply();
            image.enabled = false;
            SetEdgesEnabled(false);
        }

        void OnEnable()
        {
            shake.OnShakeStarted += Show;
            shake.OnShakeEnded += Hide;
            shake.OnImpulse += HandleImpulse;
        }

        void OnDisable()
        {
            shake.OnShakeStarted -= Show;
            shake.OnShakeEnded -= Hide;
            shake.OnImpulse -= HandleImpulse;
        }

        public void Show()
        {
            image.enabled = true;
            SetEdgesEnabled(true);
            Fade(1f);
            cycle.TryCancel();
            cycle = LMotion.Create(0f, 1f, Mathf.Max(0.1f, Fx.vignetteCycle))
                .WithLoops(-1, LoopType.Restart)
                .Bind(this, (v, s) => { s.cycleT = v; s.Apply(); })
                .AddTo(gameObject);
        }

        public void Hide() => Fade(0f);

        void HandleImpulse(Vector2 dir, float strength) => Flash(dir, strength);

        // İtki anında savrulma yönündeki kenarda kısa parlama.
        public void Flash(Vector2 dir, float strength01)
        {
            if (!image.enabled || dir == Vector2.zero) return;
            flashDir = dir.normalized;
            float peak = 0.5f + 0.5f * Mathf.Clamp01(strength01);
            flash.TryCancel();
            flash = LMotion.Create(peak, 0f, Fx.edgeFlashDuration)
                .WithEase(Ease.OutQuad)
                .Bind(this, (v, s) => { s.flashAmount = v; s.Apply(); })
                .AddTo(gameObject);
        }

        void Fade(float to)
        {
            fade.TryCancel();
            fade = LMotion.Create(visibility, to, 0.25f)
                .WithOnComplete(() =>
                {
                    if (to <= 0f)
                    {
                        cycle.TryCancel();
                        flash.TryCancel();
                        flashAmount = 0f;
                        image.enabled = false;
                        SetEdgesEnabled(false);
                    }
                })
                .Bind(this, (v, s) => { s.visibility = v; s.Apply(); })
                .AddTo(gameObject);
        }

        void Apply()
        {
            var c = CycleColor(cycleT);
            float pulse = 1f - Fx.vignettePulse * (0.5f + 0.5f * Mathf.Sin(cycleT * Mathf.PI * 4f));
            var vc = c;
            vc.a = Fx.vignetteAlpha * visibility * pulse * (1f + 0.3f * flashAmount);
            image.color = vc;

            // Kenar parlaması: kenar normali ile itki yönü aynı yöndeyse güçlü (doygun renk: açık zeminde seçilsin)
            var ec = c;
            for (int i = 0; i < edges.Length; i++)
            {
                if (edges[i] == null) continue;
                float k = Mathf.Max(0f, Vector2.Dot(flashDir, EdgeNormals[i]));
                ec.a = Fx.edgeFlashAlpha * flashAmount * k * visibility;
                edges[i].color = ec;
            }
        }

        Color CycleColor(float t)
        {
            var cols = Fx.vignetteColors;
            if (cols == null || cols.Length == 0) return new Color(1f, 0.6f, 0.7f);
            float f = t * cols.Length;
            int i = Mathf.FloorToInt(f) % cols.Length;
            return Color.Lerp(cols[i], cols[(i + 1) % cols.Length], f - Mathf.Floor(f));
        }

        void SetEdgesEnabled(bool on)
        {
            foreach (var e in edges)
                if (e != null) e.enabled = on;
        }
    }
}
