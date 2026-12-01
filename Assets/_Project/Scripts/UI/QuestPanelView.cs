using System.Collections.Generic;
using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Data;
using MeyveKavanozu.Quests;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Sağ sütundaki görev kartları. Tamamlanınca kart parlar, bir "ödül" yıldızı
    // SALLA butonuna uçar, kısa süre sonra yerine yeni görev kayarak gelir.
    public class QuestPanelView : MonoBehaviour
    {
        [SerializeField] QuestManager quests;
        [SerializeField] FruitChain chain;
        [SerializeField] QuestCardView[] cards;
        [SerializeField] ShakeButtonView shakeButton;
        [SerializeField] Sprite rewardSprite;

        static readonly Color RewardColor = new Color(1f, 0.8f, 0.2f);
        const float FlyDuration = 0.55f;

        readonly HashSet<int> completedSlots = new HashSet<int>();

        void OnEnable()
        {
            quests.OnQuestChanged += HandleChanged;
            quests.OnQuestCompleted += HandleCompleted;
        }

        void OnDisable()
        {
            quests.OnQuestChanged -= HandleChanged;
            quests.OnQuestCompleted -= HandleCompleted;
        }

        void HandleChanged(int slot, QuestInstance q)
        {
            if (slot >= cards.Length) return;
            // Tamamlanmış slota yeni görev geldiyse kayarak girer.
            bool isNewQuest = completedSlots.Remove(slot);
            cards[slot].Show(q, chain, animateFill: !isNewQuest);
            if (isNewQuest) cards[slot].PlaySlideIn();
        }

        void HandleCompleted(int slot, QuestInstance q)
        {
            if (slot >= cards.Length) return;
            completedSlots.Add(slot);
            cards[slot].PlayComplete();
            FlyReward(cards[slot].Content);
        }

        // Karttan SALLA butonuna uçan küçük yıldız; varınca buton zıplar.
        void FlyReward(RectTransform from)
        {
            var go = new GameObject("Reward", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform.root, false); // en üstte çizilsin
            rt.sizeDelta = new Vector2(70f, 70f);
            rt.position = from.position;
            var img = go.AddComponent<Image>();
            img.sprite = rewardSprite;
            img.color = RewardColor;
            img.raycastTarget = false;

            Vector3 target = shakeButton.RewardTarget.position;
            LMotion.Create(rt.position, target, FlyDuration)
                .WithEase(Ease.InOutCubic)
                .WithOnComplete(() =>
                {
                    Destroy(go);
                    shakeButton.PlayReceive();
                })
                .BindToPosition(rt)
                .AddTo(go);
            LMotion.Create(Vector3.one * 1.4f, Vector3.one * 0.7f, FlyDuration)
                .BindToLocalScale(rt)
                .AddTo(go);
        }
    }
}
