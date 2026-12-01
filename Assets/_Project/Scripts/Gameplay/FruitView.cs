using MeyveKavanozu.Data;
using TMPro;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Meyve görünümü — görselin TEK değiştirildiği yer.
    // FruitDefinition'da sprite varsa o kullanılır; yoksa geçici renkli daire + seviye numarası.
    // Faz 3'te yalnızca meyve asset'lerine sprite atanacak, kod değişmeyecek.
    public class FruitView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] TextMeshPro label;
        [SerializeField] Sprite placeholderSprite;

        public void Apply(FruitDefinition def)
        {
            Resolve(def, placeholderSprite, out var sprite, out var color, out var showLabel, out var labelColor);
            body.sprite = sprite;
            body.color = color;
            label.gameObject.SetActive(showLabel);
            if (showLabel)
            {
                label.text = def.Level.ToString();
                label.color = labelColor;
            }
        }

        // Dünya (SpriteRenderer) ve UI (Image) görünümlerinin ortak kuralı.
        public static void Resolve(FruitDefinition def, Sprite placeholder,
            out Sprite sprite, out Color color, out bool showLabel, out Color labelColor)
        {
            if (def.Sprite != null)
            {
                sprite = def.Sprite;
                color = Color.white;
                showLabel = false;
                labelColor = Color.white;
                return;
            }

            sprite = placeholder;
            color = def.Color;
            showLabel = true;
            // Açık renkli gövdede koyu, koyu gövdede beyaz yazı.
            float lum = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            labelColor = lum > 0.7f ? new Color(0.25f, 0.2f, 0.15f) : Color.white;
        }
    }
}
