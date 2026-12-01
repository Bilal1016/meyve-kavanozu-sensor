using System.Collections.Generic;

namespace MeyveKavanozu.Gameplay
{
    // Oyun sonu kuralı: bir meyve çizginin üstünde "kesintisiz" gameOverDelay kadar kalırsa oyun biter.
    // Yeni bırakılan meyve ilk graceTime saniye sayılmaz.
    // Kullanım (her kare): BeginFrame → her meyve için Sample → EndFrame.
    public sealed class OverflowTracker
    {
        readonly Dictionary<int, float> timers = new Dictionary<int, float>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<int> stale = new List<int>();

        public float GameOverDelay { get; set; }
        public float GraceTime { get; set; }

        // En uzun kesintisiz süre (uyarı görseli için).
        public float LongestTime { get; private set; }
        public bool IsGameOver => LongestTime >= GameOverDelay;

        public OverflowTracker(float gameOverDelay, float graceTime)
        {
            GameOverDelay = gameOverDelay;
            GraceTime = graceTime;
        }

        public void BeginFrame()
        {
            seen.Clear();
            LongestTime = 0f;
        }

        public void Sample(int id, bool isOverLine, float timeSinceDrop, float deltaTime)
        {
            seen.Add(id);
            if (!isOverLine || timeSinceDrop < GraceTime)
            {
                timers.Remove(id); // kesinti → sayaç sıfırlanır
                return;
            }

            timers.TryGetValue(id, out var t);
            t += deltaTime;
            timers[id] = t;
            if (t > LongestTime) LongestTime = t;
        }

        // Bu karede görülmeyen (birleşip yok olan) meyvelerin sayaçlarını siler.
        public void EndFrame()
        {
            stale.Clear();
            foreach (var id in timers.Keys)
                if (!seen.Contains(id)) stale.Add(id);
            foreach (var id in stale)
                timers.Remove(id);
        }

        public void Reset()
        {
            timers.Clear();
            seen.Clear();
            LongestTime = 0f;
        }
    }
}
