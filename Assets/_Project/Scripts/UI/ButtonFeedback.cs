using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Buton dokunuş hissi: basınca küçülür, bırakınca yaylanarak zıplar. Tıklamada ses kancası.
    // Unscaled zaman: duraklatma menüsünde de çalışır. Ölçek ayrı bir alt nesneye (target) uygulanır
    // ki nabız gibi başka animasyonlarla çakışmasın.
    [RequireComponent(typeof(Button))]
    public class ButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] RectTransform target;
        [SerializeField] float pressedScale = 0.9f;

        Button button;
        MotionHandle motion;
        bool pressed;

        void Awake()
        {
            button = GetComponent<Button>();
            if (target == null) target = (RectTransform)transform;
            button.onClick.AddListener(UiSignals.RaiseButtonClicked);
        }

        void OnDisable()
        {
            motion.TryCancel();
            pressed = false;
            if (target != null) target.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!button.IsInteractable()) return;
            pressed = true;
            Animate(Vector3.one * pressedScale, 0.08f, Ease.OutQuad);
        }

        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();

        void Release()
        {
            if (!pressed) return;
            pressed = false;
            Animate(Vector3.one, 0.35f, Ease.OutElastic);
        }

        void Animate(Vector3 to, float duration, Ease ease)
        {
            motion.TryCancel();
            motion = LMotion.Create(target.localScale, to, duration)
                .WithEase(ease)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(target)
                .AddTo(gameObject);
        }
    }
}
