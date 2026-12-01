namespace MeyveKavanozu.Gameplay
{
    public enum MergeOutcome
    {
        None,     // birleşme yok
        Upgrade,  // ortada bir üst seviye oluşur
        BothPop   // son seviye (karpuz): ikisi de patlar, bonus
    }

    public readonly struct MergeResult
    {
        public readonly MergeOutcome Outcome;
        public readonly int ResultLevel; // Upgrade'de oluşan seviye, diğerlerinde -1

        public MergeResult(MergeOutcome outcome, int resultLevel)
        {
            Outcome = outcome;
            ResultLevel = resultLevel;
        }

        public static readonly MergeResult None = new MergeResult(MergeOutcome.None, -1);
    }

    // Birleştirme kuralı: yalnızca aynı seviyedeki iki meyve birleşir.
    public static class MergeRules
    {
        public static bool CanMerge(int levelA, int levelB, int maxLevel) =>
            levelA == levelB && levelA >= 0 && levelA <= maxLevel;

        public static MergeResult Resolve(int levelA, int levelB, int maxLevel)
        {
            if (!CanMerge(levelA, levelB, maxLevel))
                return MergeResult.None;

            return levelA == maxLevel
                ? new MergeResult(MergeOutcome.BothPop, -1)
                : new MergeResult(MergeOutcome.Upgrade, levelA + 1);
        }
    }
}
