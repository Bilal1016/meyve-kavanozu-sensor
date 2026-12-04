using System;

namespace MeyveKavanozu.Gameplay
{
    public enum MergeFxTier
    {
        None,        // birleşme yok
        Normal,      // küçük/orta meyve
        Big,         // ananas ve üstü: daha güçlü efekt
        Celebration  // iki karpuz patladı: büyük kutlama
    }

    // Birleşme efektinin kademesi ve yoğunluğu (Unity'siz, test edilebilir).
    public static class MergeFxRules
    {
        public static MergeFxTier Tier(MergeResult result, int bigMinLevel)
        {
            switch (result.Outcome)
            {
                case MergeOutcome.BothPop: return MergeFxTier.Celebration;
                case MergeOutcome.Upgrade:
                    return result.ResultLevel >= bigMinLevel ? MergeFxTier.Big : MergeFxTier.Normal;
                default: return MergeFxTier.None;
            }
        }

        // Efektin bağlandığı seviye: oluşan meyve; karpuz patlamasında patlayan karpuz.
        public static int EffectLevel(MergeResult result) =>
            result.Outcome == MergeOutcome.BothPop ? result.SourceLevel : result.ResultLevel;

        // Parçacık sayısı: taban + seviye başına artış; büyük kademede çarpan; üst sınırla kırpılır.
        public static int ParticleCount(int baseCount, float perLevel, int level, MergeFxTier tier,
            float bigMultiplier, int maxCount)
        {
            if (tier == MergeFxTier.None || level < 0) return 0;
            float n = baseCount + perLevel * level;
            if (tier != MergeFxTier.Normal) n *= bigMultiplier;
            return Math.Min(maxCount, Math.Max(0, (int)Math.Round(n)));
        }
    }
}
