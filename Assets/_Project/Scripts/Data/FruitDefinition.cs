using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Tek bir meyve seviyesinin tanımı. Boyut GameConfig'te, görünüm burada.
    [CreateAssetMenu(menuName = "Meyve Kavanozu/Fruit Definition", fileName = "Fruit")]
    public class FruitDefinition : ScriptableObject
    {
        [SerializeField] int level;
        [SerializeField] string displayName = "Meyve";

        [Tooltip("Geçici görselin gövde rengi; ileride meyve suyu parçacık rengi.")]
        [SerializeField] Color color = Color.white;

        [Tooltip("Boşsa geçici renkli daire kullanılır (Faz 3'te doldurulacak).")]
        [SerializeField] Sprite sprite;

        public int Level => level;
        public string DisplayName => displayName;
        public Color Color => color;
        public Sprite Sprite => sprite;

#if UNITY_EDITOR
        // Yalnızca Editor betikleri (sahne kurucu) kullanır.
        public void EditorSetup(int lvl, string name, Color col)
        {
            level = lvl;
            displayName = name;
            color = col;
        }
#endif
    }
}
