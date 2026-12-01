using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Meyve zinciri: dizideki sıra = seviye (0 kiraz … 10 karpuz).
    [CreateAssetMenu(menuName = "Meyve Kavanozu/Fruit Chain", fileName = "FruitChain")]
    public class FruitChain : ScriptableObject
    {
        [SerializeField] FruitDefinition[] fruits = new FruitDefinition[0];

        public int Count => fruits.Length;
        public int MaxLevel => fruits.Length - 1;

        public FruitDefinition Get(int level) => fruits[Mathf.Clamp(level, 0, MaxLevel)];

#if UNITY_EDITOR
        public void EditorSetFruits(FruitDefinition[] defs) => fruits = defs;

        void OnValidate()
        {
            for (int i = 0; i < fruits.Length; i++)
                if (fruits[i] != null && fruits[i].Level != i)
                    Debug.LogWarning($"[FruitChain] {fruits[i].name} sırası ({i}) seviyesiyle ({fruits[i].Level}) uyuşmuyor.", this);
        }
#endif
    }
}
