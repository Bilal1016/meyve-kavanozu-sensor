using System;

namespace MeyveKavanozu.Quests
{
    public enum QuestType
    {
        MergeLevel,  // belirli seviyede N birleştirme ("2 kez ananas birleştir")
        CreateFruit, // belirli meyveyi oluştur ("Bir kavun oluştur")
        Combo,       // kısa sürede N birleştirme ("1,5 sn içinde 3 birleştirme yap")
        ReachScore,  // puana ulaş ("500 puana ulaş")
        DropCount    // N meyve bırak ("15 meyve bırak")
    }

    // Görev şablonu (saf veri). QuestDefinition (ScriptableObject) bunu üretir; testler doğrudan kurar.
    // Zorluk: değer = taban + artış × (tier − minTier), üst sınırla kırpılır.
    [Serializable]
    public struct QuestTemplate
    {
        public QuestType Type;
        public int MinTier;

        // MergeLevel / CreateFruit: hedef meyve seviyesi.
        public int BaseLevel;
        public float LevelPerTier;
        public int MaxLevel;

        // MergeLevel / CreateFruit / Combo / DropCount: adet. ReachScore: mevcut skora eklenecek puan.
        public int BaseCount;
        public float CountPerTier;
        public int MaxCount;

        public float ComboWindow;   // Combo: saniye
        public int ScoreRounding;   // ReachScore: hedef bu sayının katına yuvarlanır

        public int LevelFor(int tier) => Scale(BaseLevel, LevelPerTier, MaxLevel, tier);
        public int CountFor(int tier) => Scale(BaseCount, CountPerTier, MaxCount, tier);

        int Scale(int baseValue, float perTier, int max, int tier)
        {
            int steps = Math.Max(0, tier - MinTier);
            int v = baseValue + (int)Math.Floor(perTier * steps);
            return max > 0 ? Math.Min(v, max) : v;
        }
    }
}
