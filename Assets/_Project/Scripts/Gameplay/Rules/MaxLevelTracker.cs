namespace MeyveKavanozu.Gameplay
{
    // Oyunda ulaşılan en büyük meyve (oyun sonu ekranı): bırakılan ve birleşmeyle oluşan seviyeler.
    // Karpuz patlamasında oluşan seviye yok (-1) ama kaynak karpuzdur.
    public sealed class MaxLevelTracker
    {
        public int MaxLevel { get; private set; } = -1;

        public void Observe(int level)
        {
            if (level > MaxLevel) MaxLevel = level;
        }

        public void ObserveMerge(MergeResult r)
        {
            Observe(r.ResultLevel);
            Observe(r.SourceLevel);
        }
    }
}
