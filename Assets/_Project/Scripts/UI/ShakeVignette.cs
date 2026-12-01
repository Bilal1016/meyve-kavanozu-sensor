using LitMotion;
using MeyveKavanozu.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Sallama sırasında ekran kenarında renkli, nabız atan vinyet (geçici görsel).
    public class ShakeVignette : MonoBehaviour
    {
        [SerializeField] ShakeController shake;
        [SerializeField] Image image;
        [SerializeField] Color color = new Color(1f, 0.55f, 0.25f, 0.7f);

        MotionHandle fade, pulse;
        float visibility; // 0..1 (fade)
        float pulseValue = 1f;

        void Awake()
        {
            image.raycastTarget = false;
            Apply();
            image.enabled = false;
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

        void HandleImpulse(Vector2 dir, float strength) => Flash();

        public void Show()
        {
            image.enabled = true;
            Fade(1f);
            pulse.TryCancel();
            pulse = LMotion.Create(1f, 0.6f, 0.45f)
                .WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo)
                .Bind(this, (v, s) => { s.pulseValue = v; s.Apply(); })
                .AddTo(gameObject);
        }

        public void Hide() => Fade(0f);

        // İtki anında kısa parlama.
        public void Flash()
        {
            if (!image.enabled) return;
            pulseValue = 1.3f;
            Apply();
        }

        void Fade(float to)
        {
            fade.TryCancel();
            fade = LMotion.Create(visibility, to, 0.25f)
                .WithOnComplete(() =>
                {
                    if (to <= 0f)
                    {
                        pulse.TryCancel();
                        image.enabled = false;
                    }
                })
                .Bind(this, (v, s) => { s.visibility = v; s.Apply(); });
        }

        void Apply()
        {
            var c = color;
            c.a = color.a * visibility * Mathf.Clamp01(pulseValue);
            image.color = c;
        }
    }
}
