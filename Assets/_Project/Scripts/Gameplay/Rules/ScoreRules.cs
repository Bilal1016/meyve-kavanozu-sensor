namespace MeyveKavanozu.Gameplay
{
    // Skor: oluşan seviye n için üçgensel sayı T(n) = n(n+1)/2 → 1, 3, 6, 10, 15 ...
    public static class ScoreRules
    {
        public static int Triangular(int n) => n <= 0 ? 0 : n * (n + 1) / 2;

        public static int PointsFor(MergeResult result, int multiplier, int watermelonBonus)
        {
            switch (result.Outcome)
            {
                case MergeOutcome.Upgrade: return Triangular(result.ResultLevel) * multiplier;
                case MergeOutcome.BothPop: return watermelonBonus;
                default: return 0;
            }
        }
    }
}
