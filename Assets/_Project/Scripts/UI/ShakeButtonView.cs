using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // SALLA butonu: 3 noktalı hak göstergesi; hak varken mercan rengi, nabız atar ve arkasında ışık döner,
    // yokken gri. Sallama sırasında yüzün çevresindeki sarı halka kalan süreyle boşalır.
    public class ShakeButtonView : MonoBehaviour
    {
        [SerializeField] QuestManager quests;
        [SerializeField] ShakeController shake;
        [SerializeField] Button button;
        [SerializeField] Image face;
        [SerializeField] Sprite faceOn, faceOff;
        [SerializeField] Image[] dots;
        [SerializeField] Sprite dotOn, dotOff;
        [SerializeField] Image countdownRing;
        [SerializeField] RectTransform pulseTarget;
        [SerializeField] Image glow;               // hak varken arkada dönen yumuşak ışık

        MotionHandle pulse, punch, glowSpin, glowFade;
        int charges;
        bool shaking;

        public RectTransform RewardTarget => pulseTarget;

        void Awake()
        {
            button.onClick.AddListener(() => shake.TryStart());
            countdownRing.fillAmount = 0f;
            var c = glow.color;   // renk kurucudan (sıcak sarı), yalnızca saydamlık animasyonlu
            c.a = 0f;
            glow.color = c;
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
            if (shaking) countdownRing.fillAmount = Mathf.Clamp01(shake.Remaining01);
        }

        void HandleStarted() => SetShaking(true);
        void HandleEnded() => SetShaking(false);

        void SetCharges(int count)
        {
            int old = charges;
            charges = count;
            Refresh();
            // Yeni kazanılan hak noktası zıplar
            if (count > old && count - 1 < dots.Length)
                LMotion.Create(Vector3.one * 1.6f, Vector3.one, 0.4f).WithEase(Ease.OutBack)
                    .BindToLocalScale(dots[count - 1].rectTransform).AddTo(gameObject);
        }

        void SetShaking(bool on)
        {
            shaking = on;
            countdownRing.fillAmount = on ? 1f : 0f;
            Refresh();
        }

        // Ödül yıldızı butona ulaştı (öğretici bunu bekler).
        public event System.Action OnRewardReceived;

        // Ödül yıldızı ulaşınca.
        public void PlayReceive()
        {
            OnRewardReceived?.Invoke();
            punch.TryCancel();
            punch = LMotion.Create(Vector3.one * 1.25f, Vector3.one, 0.35f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(face.rectTransform)
                .AddTo(gameObject);
        }

        void Refresh()
        {
            bool ready = charges > 0 && !shaking;
            button.interactable = ready;
            face.sprite = ready || shaking ? faceOn : faceOff;
            for (int i = 0; i < dots.Length; i++)
                dots[i].sprite = i < charges ? dotOn : dotOff;

            if (ready && !pulse.IsActive())
            {
                pulse = LMotion.Create(Vector3.one, Vector3.one * 1.07f, 0.55f)
                    .WithEase(Ease.InOutSine)
                    .WithLoops(-1, LoopType.Yoyo)
                    .BindToLocalScale(pulseTarget)
                    .AddTo(gameObject);
                glowSpin = LMotion.Create(0f, -360f, 6f).WithLoops(-1, LoopType.Restart)
                    .Bind(glow.rectTransform, (v, t) => t.localEulerAngles = new Vector3(0f, 0f, v))
                    .AddTo(gameObject);
                glowFade.TryCancel();
                glowFade = LMotion.Create(glow.color.a, 0.85f, 0.3f).BindToColorA(glow).AddTo(gameObject);
            }
            else if (!ready && pulse.IsActive())
            {
                pulse.Cancel();
                glowSpin.TryCancel();
                pulseTarget.localScale = Vector3.one;
                glowFade.TryCancel();
                glowFade = LMotion.Create(glow.color.a, 0f, 0.2f).BindToColorA(glow).AddTo(gameObject);
            }
        }
    }
}
