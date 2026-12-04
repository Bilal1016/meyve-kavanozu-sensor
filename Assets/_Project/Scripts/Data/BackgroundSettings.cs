using System;
using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Arka plan: gradyan + süzülen bokeh daireleri + sallamada eğime göre hafif paralaks.
    [Serializable]
    public class BackgroundSettings
    {
        [Tooltip("Bokeh daire sayısı (tüm katmanlar toplamı).")]
        public int bokehCount = 14;
        [Tooltip("Rastgele yerleşim tohumu (her açılışta aynı düzen).")]
        public int seed = 7;
        public Vector2 bokehSizeRange = new Vector2(0.8f, 2.6f);
        public Vector2 bokehAlphaRange = new Vector2(0.35f, 0.75f);
        public Color[] bokehColors =
        {
            new Color(1f, 1f, 1f), new Color(1f, 0.79f, 0.83f), new Color(1f, 0.91f, 0.66f),
            new Color(0.81f, 0.94f, 0.86f), new Color(0.85f, 0.91f, 1f)
        };

        [Header("Hareket")]
        [Tooltip("Süzülme genliği (birim) ve hızı.")]
        public float driftAmplitude = 0.35f;
        public float driftSpeed = 0.25f;
        [Tooltip("Sallamada yerçekimi yönü değişince en derin katmanın kayması (birim).")]
        public float tiltParallax = 0.9f;
        [Tooltip("Paralaks yumuşatma süresi (sn).")]
        public float parallaxSmoothing = 0.25f;
    }
}
