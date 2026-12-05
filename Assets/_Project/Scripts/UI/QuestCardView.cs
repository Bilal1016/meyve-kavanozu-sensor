using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Data;
using MeyveKavanozu.Quests;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Görev kartı: metin + (seviyeli görevlerde) meyve ikonu + ilerleme çubuğu.
    // Çubuk 9-slice bir hap: dolgu, genişliği (anchorMax.x) değiştirilerek ilerler; en dar hali yuvarlak kalır.
    public class QuestCardView : MonoBehaviour
    {
        [SerializeField] RectTransform content;   // kayma/zıplama animasyonu bunu hareket ettirir
        [SerializeField] Image completeOverlay;   // sarı kart: tamamlanınca parlayıp söner
        [SerializeField] FruitIconView icon;
        [SerializeField] TextMeshProUGUI title;
        [SerializeField] RectTransform progressFill;
        [SerializeField] TextMeshProUGUI progressLabel;
        [SerializeField] float barLeftWithIcon = 84f; // ikon varken çubuk ikonun sağından başlar
        [SerializeField] float barLeftNoIcon = 16f;

        MotionHandle fillMotion, glowMotion, moveMotion, scaleMotion;
        float fill;

        public RectTransform Content => content;

        void Awake()
        {
            completeOverlay.color = new Color(1f, 1f, 1f, 0f);
            SetFill(0f);
        }

        public void Show(QuestInstance q, FruitChain chain, bool animateFill)
        {
            bool hasFruit = q.Type == QuestType.MergeLevel || q.Type == QuestType.CreateFruit;
            icon.gameObject.SetActive(hasFruit);
            if (hasFruit) icon.Show(chain.Get(q.TargetLevel));
            var bar = (RectTransform)progressFill.parent;
            bar.offsetMin = new Vector2(hasFruit ? barLeftWithIcon : barLeftNoIcon, bar.offsetMin.y);

            title.text = QuestText.Describe(q, lvl => chain.Get(lvl).DisplayName);
            progressLabel.text = QuestText.ProgressLabel(q);

            fillMotion.TryCancel();
            if (animateFill)
                fillMotion = LMotion.Create(fill, q.Progress01, 0.25f)
                    .WithEase(Ease.OutQuad)
                    .Bind(this, (v, c) => c.SetFill(v))
                    .AddTo(gameObject);
            else
                SetFill(q.Progress01);
        }

        // Dolgu en az çubuğun yüksekliği kadar geniş (hap biçimi bozulmasın); 0'da gizli.
        void SetFill(float v)
        {
            fill = v;
            var bar = (RectTransform)progressFill.parent;
            float minFrac = bar.rect.width > 0f ? bar.rect.height / bar.rect.width : 0.15f;
            progressFill.gameObject.SetActive(v > 0.001f);
            progressFill.anchorMax = new Vector2(Mathf.Lerp(minFrac, 1f, Mathf.Clamp01(v)), 1f);
        }

        // Tamamlandı: kart sarı parlar ve zıplar.
        public void PlayComplete()
        {
            glowMotion.TryCancel();
            glowMotion = LMotion.Create(1f, 0f, 0.9f)
                .WithEase(Ease.InQuad)
                .WithDelay(0.15f)
                .BindToColorA(completeOverlay)
                .AddTo(gameObject);
            completeOverlay.color = Color.white;
            scaleMotion.TryCancel();
            scaleMotion = LMotion.Create(Vector3.one * 1.12f, Vector3.one, 0.4f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(content)
                .AddTo(gameObject);
        }

        // Yeni görev sağdan kayarak gelir.
        public void PlaySlideIn()
        {
            glowMotion.TryCancel();
            completeOverlay.color = new Color(1f, 1f, 1f, 0f);
            moveMotion.TryCancel();
            float w = ((RectTransform)transform).rect.width + 60f;
            moveMotion = LMotion.Create(new Vector2(w, 0f), Vector2.zero, 0.4f)
                .WithEase(Ease.OutBack)
                .BindToAnchoredPosition(content)
                .AddTo(gameObject);
        }
    }
}
