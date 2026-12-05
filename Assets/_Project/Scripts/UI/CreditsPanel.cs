using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Lisanslar / Katkıda Bulunanlar: CREDITS.md'den üretilen zengin metin (Data/Credits.txt, CreditsExporter).
    public class CreditsPanel : MonoBehaviour
    {
        [SerializeField] UiPanel panel;
        [SerializeField] TextAsset credits;
        [SerializeField] TextMeshProUGUI text;
        [SerializeField] ScrollRect scroll;
        [SerializeField] Button closeButton;

        bool filled;

        public bool IsOpen => panel.IsOpen;

        void Awake() => closeButton.onClick.AddListener(() => panel.Close());

        public void Open()
        {
            if (!filled && credits != null)
            {
                text.text = credits.text;
                filled = true;
            }
            panel.Open();
            scroll.verticalNormalizedPosition = 1f; // baştan başla
        }
    }
}
