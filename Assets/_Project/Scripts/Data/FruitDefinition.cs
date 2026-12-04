using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Tek bir meyve seviyesinin tanımı. Boyut GameConfig'te, görünüm burada.
    [CreateAssetMenu(menuName = "Meyve Kavanozu/Fruit Definition", fileName = "Fruit")]
    public class FruitDefinition : ScriptableObject
    {
        [SerializeField] int level;
        [SerializeField] string displayName = "Meyve";

        [Tooltip("Meyve suyu parçacık rengi ve geçici görselin gövde rengi.")]
        [SerializeField] Color color = Color.white;

        [Tooltip("Boşsa geçici renkli daire kullanılır.")]
        [SerializeField] Sprite sprite;

        [Tooltip("Gövde konturunun yarıçapı / sprite genişliği. Sap ve yapraklar bunun dışına taşabilir. " +
                 "Tools > Build > Fruit Art görselden ölçer.")]
        [SerializeField, Range(0.1f, 0.5f)] float bodyRadius = 0.5f;

        public int Level => level;
        public string DisplayName => displayName;
        public Color Color => color;
        public Sprite Sprite => sprite;
        public float BodyRadius => bodyRadius;

        // Sprite 1 birim genişliğinde içe aktarılır; gövde konturu collider'a (yarıçap 0.5) otursun diye ölçek.
        public float SpriteScale => 0.5f / Mathf.Max(0.05f, bodyRadius);

#if UNITY_EDITOR
        // Yalnızca Editor betikleri (sahne kurucu) kullanır.
        public void EditorSetup(int lvl, string name, Color col)
        {
            level = lvl;
            displayName = name;
            color = col;
        }

        public void EditorSetArt(Sprite spr, float radius)
        {
            sprite = spr;
            bodyRadius = radius;
        }
#endif
    }
}
