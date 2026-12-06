namespace MeyveKavanozu.Audio
{
    // Eşzamanlı ses sınırı: sabit sayıda kanal. Aynı ses çok sık ya da çok üst üste çalmaz;
    // kanallar doluysa en düşük öncelikli (eşitse en eski) ses kesilir.
    public class VoiceLimiter
    {
        struct Voice
        {
            public int cue, priority;
            public float start, end;
        }

        readonly Voice[] voices;
        readonly float[] lastStart;

        public VoiceLimiter(int voiceCount, int cueCount)
        {
            voices = new Voice[voiceCount];
            lastStart = new float[cueCount];
            Reset();
        }

        public void Reset()
        {
            for (int i = 0; i < voices.Length; i++) voices[i] = default;
            for (int i = 0; i < lastStart.Length; i++) lastStart[i] = float.NegativeInfinity;
        }

        // Çalınacak kanalın numarasını döner; ses reddedildiyse -1.
        public int Acquire(int cue, int priority, float now, float duration, float cooldown, int maxPerCue)
        {
            if (now - lastStart[cue] < cooldown) return -1;

            int free = -1, victim = -1, same = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                var v = voices[i];
                if (v.end <= now)
                {
                    if (free < 0) free = i;
                    continue;
                }
                if (v.cue == cue) same++;
                if (victim < 0 || v.priority < voices[victim].priority ||
                    (v.priority == voices[victim].priority && v.start < voices[victim].start))
                    victim = i;
            }
            if (same >= maxPerCue) return -1;

            int slot = free;
            if (slot < 0)
            {
                if (victim < 0 || voices[victim].priority > priority) return -1;
                slot = victim;
            }
            voices[slot] = new Voice { cue = cue, priority = priority, start = now, end = now + duration };
            lastStart[cue] = now;
            return slot;
        }
    }
}
