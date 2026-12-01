using System;

namespace MeyveKavanozu.Gameplay
{
    // Sallama hakkı: görev tamamlanınca +1 (en fazla Max), SALLA'ya basınca −1.
    public sealed class ShakeCharges
    {
        public int Count { get; private set; }
        public int Max { get; }

        public event Action<int> Changed;

        public ShakeCharges(int max, int start = 0)
        {
            Max = Math.Max(0, max);
            Count = Math.Max(0, Math.Min(start, Max));
        }

        public bool TryAdd()
        {
            if (Count >= Max) return false;
            Count++;
            Changed?.Invoke(Count);
            return true;
        }

        public bool TryConsume()
        {
            if (Count <= 0) return false;
            Count--;
            Changed?.Invoke(Count);
            return true;
        }
    }
}
