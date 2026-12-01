using System.Collections.Generic;

namespace MeyveKavanozu.Quests
{
    // Kayan pencere: son "window" saniyedeki birleşme sayısı. Tam pencere sınırındaki olay sayılır.
    public sealed class ComboCounter
    {
        readonly Queue<float> times = new Queue<float>();

        public float Window { get; }
        public int Count => times.Count;

        public ComboCounter(float window) => Window = window;

        public int Add(float time)
        {
            Prune(time);
            times.Enqueue(time);
            return times.Count;
        }

        // Pencereden çıkan eski olayları atar.
        public int Prune(float now)
        {
            while (times.Count > 0 && now - times.Peek() > Window + 1e-4f)
                times.Dequeue();
            return times.Count;
        }

        public void Clear() => times.Clear();
    }
}
