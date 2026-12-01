using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Data;
using MeyveKavanozu.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Geçici görev kartı: ikon (seviyeli görevlerde) + metin + ilerleme çubuğu. Faz 4'te gerçek tasarım.
    public class QuestCardView : MonoBehaviour
    {
        [SerializeField] RectTransform content;   // kayma/zıplama animasyonu bunu hareket ettirir
        [SerializeField] Image background;
        [SerializeField] FruitIconView icon;
        [SerializeField] TextMeshProUGUI title;
        [SerializeField] Image progressFill;
        [SerializeField] TextMeshProUGUI progressLabel;

        static readonly Color CompleteColor = new Color(1f, 0.85f, 0.3f);

        Color baseColor;
        MotionHandle fillMotion, colorMotion, moveMotion, scaleMotion;

        public RectTransform Content => content;

        void Awake() => baseColor = background.color;

        public void Show(QuestInstance q, FruitChain chain, bool animateFill)
        {
            bool hasFruit = q.Type == QuestType.MergeLevel || q.Type == QuestType.CreateFruit;
            icon.gameObject.SetActive(hasFruit);
            if (hasFruit) icon.Show(chain.Get(q.TargetLevel));

            title.text = QuestText.Describe(q, lvl => chain.Get(lvl).DisplayName);
            progressLabel.text = QuestText.ProgressLabel(q);

            fillMotion.TryCancel();
            if (animateFill)
                fillMotion = LMotion.Create(progressFill.fillAmount, q.Progress01, 0.2f)
                    .WithEase(Ease.OutQuad)
                    .Bind(progressFill, (v, img) => img.fillAmount = v)
                .AddTo(gameObject);
            else
                progressFill.fillAmount = q.Progress01;
        }

        // Tamamlandı: kart parlar ve zıplar.
        public void PlayComplete()
        {
            colorMotion.TryCancel();
            colorMotion = LMotion.Create(CompleteColor, baseColor, 0.8f)
                .WithEase(Ease.InQuad)
                .BindToColor(background);
            scaleMotion.TryCancel();
            scaleMotion = LMotion.Create(Vector3.one * 1.12f, Vector3.one, 0.35f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(content);
        }

        // Yeni görev sağdan kayarak gelir.
        public void PlaySlideIn()
        {
            colorMotion.TryCancel();
            background.color = baseColor;
            moveMotion.TryCancel();
            float w = ((RectTransform)transform).rect.width + 60f;
            moveMotion = LMotion.Create(new Vector2(w, 0f), Vector2.zero, 0.35f)
                .WithEase(Ease.OutCubic)
                .BindToAnchoredPosition(content);
        }
    }
}
