using System;

namespace MeyveKavanozu.Gameplay
{
    // Şimdiki ve sıradaki meyve. Seed verilirse aynı sıra üretilir (testler için).
    public sealed class FruitQueue
    {
        readonly Random rng;
        readonly int maxSpawnLevel;

        public int Current { get; private set; }
        public int Next { get; private set; }

        public FruitQueue(int maxSpawnLevel, int? seed = null)
        {
            this.maxSpawnLevel = Math.Max(0, maxSpawnLevel);
            rng = seed.HasValue ? new Random(seed.Value) : new Random();
            Current = Roll();
            Next = Roll();
        }

        // Sıradakini öne alır, yenisini çeker; yeni "Current"ı döner.
        public int Advance()
        {
            Current = Next;
            Next = Roll();
            return Current;
        }

        int Roll() => rng.Next(0, maxSpawnLevel + 1);
    }
}
