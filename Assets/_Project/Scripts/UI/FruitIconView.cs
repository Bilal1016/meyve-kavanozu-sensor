using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // UI'da meyve ikonu (sıradaki meyve, ileride görev kartları). Kural FruitView.Resolve ile ortak.
    public class FruitIconView : MonoBehaviour
    {
        [SerializeField] Image image;
        [SerializeField] TextMeshProUGUI label;
        [SerializeField] Sprite placeholderSprite;

        public void Show(FruitDefinition def)
        {
            FruitView.Resolve(def, placeholderSprite, out var sprite, out var color, out var showLabel, out var labelColor);
            image.sprite = sprite;
            image.color = color;
            // Meyveler sıkı paketlenmiş atlas'ta: dikdörtgen yerine sprite'ın kendi şekli çizilir,
            // yoksa atlas'taki komşu meyveden şerit sızar.
            image.useSpriteMesh = true;
            label.gameObject.SetActive(showLabel);
            if (showLabel)
            {
                label.text = def.Level.ToString();
                label.color = labelColor;
            }
        }
    }
}
