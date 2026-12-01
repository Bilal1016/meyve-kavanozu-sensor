using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Geçici SALLA butonu: 3 noktalı hak göstergesi, hak varken nabız atar, yokken soluk.
    // Sallama sırasında geri sayım halkası dolar → boşalır.
    public class ShakeButtonView : MonoBehaviour
    {
        [SerializeField] QuestManager quests;
        [SerializeField] ShakeController shake;
        [SerializeField] Button button;
        [SerializeField] Image face;
        [SerializeField] Image[] dots;
        [SerializeField] Image countdownRing;
        [SerializeField] RectTransform pulseTarget;

        static readonly Color ActiveColor = new Color(1f, 0.45f, 0.35f);
        static readonly Color InactiveColor = new Color(0.75f, 0.72f, 0.7f);
        static readonly Color DotOn = new Color(1f, 0.8f, 0.2f);
        static readonly Color DotOff = new Color(1f, 1f, 1f, 0.35f);

        MotionHandle pulse, punch;
        int charges;
        bool shaking;

        public RectTransform RewardTarget => pulseTarget;

        void Awake()
        {
            button.onClick.AddListener(() => shake.TryStart());
            countdownRing.fillAmount = 0f;
        }

        void OnEnable()
        {
            quests.OnChargesChanged += SetCharges;
            shake.OnShakeStarted += HandleStarted;
            shake.OnShakeEnded += HandleEnded;
        }

        void OnDisable()
        {
            quests.OnChargesChanged -= SetCharges;
            shake.OnShakeStarted -= HandleStarted;
            shake.OnShakeEnded -= HandleEnded;
        }

        void Start() => SetCharges(quests.Charges.Count);

        void Update()
        {
            if (shaking) SetCountdown(shake.Remaining01);
        }

        void HandleStarted() => SetShaking(true);
        void HandleEnded() => SetShaking(false);

        void SetCharges(int count)
        {
            charges = count;
            Refresh();
        }

        void SetShaking(bool on)
        {
            shaking = on;
            if (!on) countdownRing.fillAmount = 0f;
            Refresh();
        }

        // 1 → 0: kalan süre oranı.
        void SetCountdown(float remaining01) => countdownRing.fillAmount = Mathf.Clamp01(remaining01);

        // Ödül yıldızı ulaşınca.
        public void PlayReceive()
        {
            punch.TryCancel();
            punch = LMotion.Create(Vector3.one * 1.25f, Vector3.one, 0.3f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(face.rectTransform)
                .AddTo(gameObject);
        }

        void Refresh()
        {
            bool ready = charges > 0 && !shaking;
            button.interactable = ready;
            face.color = ready || shaking ? ActiveColor : InactiveColor;
            for (int i = 0; i < dots.Length; i++)
                dots[i].color = i < charges ? DotOn : DotOff;

            if (ready && !pulse.IsActive())
            {
                pulse = LMotion.Create(Vector3.one, Vector3.one * 1.08f, 0.5f)
                    .WithEase(Ease.InOutSine)
                    .WithLoops(-1, LoopType.Yoyo)
                    .BindToLocalScale(pulseTarget);
            }
            else if (!ready && pulse.IsActive())
            {
                pulse.Cancel();
                pulseTarget.localScale = Vector3.one;
            }
        }
    }
}
