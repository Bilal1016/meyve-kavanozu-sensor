using TMPro;
using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Arayüzün ortak görsel kaynakları: font, yazı materyalleri, çalışma anında kurulan parçaların
    // sprite'ları ve palet. Asset'i Tools > Build > UI Art üretir (Resources/UiTheme).
    // Sahne kurucuları sprite'ları doğrudan atar; bu asset yalnızca kodla kurulan parçalar
    // (sahne geçişi, konfeti) ve ortak renkler içindir.
    [CreateAssetMenu(menuName = "Meyve Kavanozu/UI Theme")]
    public class UiTheme : ScriptableObject
    {
        public const string ResourcePath = "UiTheme";

        [Header("Font (Baloo 2 ExtraBold, OFL)")]
        public TMP_FontAsset font;
        [Tooltip("Beyaz yazı + kalın kahverengi kontur + alt gölge (başlık, buton, skor).")]
        public Material outlineMaterial;
        [Tooltip("Küçük yazılar için ince kontur (ilerleme etiketi, rozet).")]
        public Material thinOutlineMaterial;
        [Tooltip("Konturuz (renk vertex renginden; kart metni, ayar etiketleri).")]
        public Material plainMaterial;

        [Header("Sprite'lar")]
        public Sprite circleWhite;
        public Sprite[] confetti;

        [Header("Palet")]
        public Color ink = new Color32(78, 50, 38, 255);       // meyvelerle aynı kontur rengi
        public Color cream = new Color32(255, 246, 230, 255);
        public Color[] candy =                                   // geçiş ve konfeti renkleri
        {
            new Color32(255, 138, 138, 255), new Color32(255, 186, 79, 255), new Color32(255, 216, 77, 255),
            new Color32(139, 217, 91, 255), new Color32(126, 211, 242, 255)
        };

        static UiTheme cached;

        // Çalışma anında kodla kurulan parçalar için (sahneye bağlı değil).
        public static UiTheme Load()
        {
            if (cached == null) cached = Resources.Load<UiTheme>(ResourcePath);
            return cached;
        }
    }
}
