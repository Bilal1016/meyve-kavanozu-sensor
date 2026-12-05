using MeyveKavanozu.Core;
using MeyveKavanozu.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // İlk sallama öğreticisi: ilk hak kazanılıp ödül yıldızı SALLA butonuna ulaşınca (ve oyun
    // Playing durumundayken) oyun duraklar; eğilip sallanan telefon + "Telefonu eğ ve salla!" +
    // SALLA'yı gösteren zıplayan ok. "Anladım" ile kapanır. Yalnızca bir kez (SaveData).
    public class ShakeTutorial : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] QuestManager quests;
        [SerializeField] ShakeButtonView shakeButton;
        [SerializeField] UiPanel panel;
        [SerializeField] RectTransform phone;
        [SerializeField] RectTransform arrow;      // panel kökünde; ucu aşağı-sağ, butonun üstüne yerleşir
        [SerializeField] Button gotItButton;

        bool waitingReward, ready, animating;
        Vector2 arrowBase;
        float shownAt;

        void Awake() => gotItButton.onClick.AddListener(Dismiss);

        void OnEnable()
        {
            quests.OnChargesChanged += HandleCharges;
            shakeButton.OnRewardReceived += HandleReward;
        }

        void OnDisable()
        {
            quests.OnChargesChanged -= HandleCharges;
            shakeButton.OnRewardReceived -= HandleReward;
        }

        void HandleCharges(int count)
        {
            if (count > 0 && !SaveData.ShakeTutorialSeen && !ready) waitingReward = true;
        }

        void HandleReward()
        {
            if (!waitingReward) return;
            waitingReward = false;
            ready = true;
        }

        // Sallama ya da başka bir panel sürerken bekler; oyun bitti ise bir sonraki oyuna kalır.
        void Update()
        {
            if (!ready || panel.IsOpen || game.State != GameState.Playing) return;
            ready = false;
            if (!game.Pause()) return;
            Show();
        }

        void Show()
        {
            panel.Open();
            UiSignals.RaiseTutorialShown();

            // Ok, SALLA butonunun hemen üstünü gösterir
            var target = shakeButton.RewardTarget;
            var r = target.rect;
            arrow.position = target.TransformPoint(new Vector3(r.center.x, r.yMax, 0f)); // butonun üst kenarı
            arrowBase = arrow.anchoredPosition + new Vector2(0f, 16f);
            shownAt = Time.unscaledTime;
            animating = true;
        }

        // Telefon iki yana eğilir, sonra kısa sarsılır (1.8 sn eğim + 0.6 sn sarsma); ok aşağı yukarı zıplar.
        void LateUpdate()
        {
            if (!animating) return;
            float t = Time.unscaledTime - shownAt;
            float cycle = t % 2.4f;
            float z = cycle < 1.8f
                ? 22f * Mathf.Sin(cycle / 1.8f * Mathf.PI * 2f)
                : 14f * Mathf.Sin((cycle - 1.8f) * 70f) * (1f - (cycle - 1.8f) / 0.6f);
            phone.localEulerAngles = new Vector3(0f, 0f, z);
            arrow.anchoredPosition = arrowBase + new Vector2(0f, Mathf.Abs(Mathf.Sin(t * 5f)) * 34f);
        }

        void Dismiss()
        {
            if (!panel.IsOpen) return;
            SaveData.ShakeTutorialSeen = true;
            SaveData.Flush();
            panel.Close(() =>
            {
                animating = false;
                game.Resume();
            });
        }
    }
}
