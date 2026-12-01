using System;
using System.Collections.Generic;

namespace MeyveKavanozu.Quests
{
    // Aynı anda N aktif görev. Olayları tüm görevlere dağıtır, tamamlananı bildirir.
    // Tamamlanan görev Replace çağrılana kadar yerinde kalır (UI animasyonu için).
    // Zorluk: tamamlanan görev sayısı / questsPerTier.
    public sealed class QuestBoard
    {
        readonly QuestGenerator generator;
        readonly int questsPerTier;
        readonly QuestInstance[] slots;
        readonly List<QuestType> activeTypes = new List<QuestType>();

        public IReadOnlyList<QuestInstance> Slots => slots;
        public int CompletedCount { get; private set; }
        public int Tier => CompletedCount / questsPerTier;
        public int Score { get; private set; }

        public event Action<int> Completed; // slot
        public event Action<int> Changed;   // slot (ilerleme ya da yeni görev)

        public QuestBoard(QuestGenerator generator, int slotCount, int questsPerTier)
        {
            this.generator = generator;
            this.questsPerTier = Math.Max(1, questsPerTier);
            slots = new QuestInstance[Math.Max(1, slotCount)];
        }

        public void Fill()
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == null) Replace(i);
        }

        public QuestInstance Replace(int slot)
        {
            slots[slot] = null;
            activeTypes.Clear();
            foreach (var q in slots)
                if (q != null && !q.IsComplete) activeTypes.Add(q.Type);

            slots[slot] = generator.Create(Tier, Score, activeTypes);
            Changed?.Invoke(slot);
            return slots[slot];
        }

        public void HandleDrop(int level)
        {
            for (int i = 0; i < slots.Length; i++)
                Report(i, slots[i]?.HandleDrop(level) ?? false);
        }

        public void HandleMerge(int sourceLevel, int resultLevel, float time)
        {
            for (int i = 0; i < slots.Length; i++)
                Report(i, slots[i]?.HandleMerge(sourceLevel, resultLevel, time) ?? false);
        }

        public void HandleScore(int score)
        {
            Score = score;
            for (int i = 0; i < slots.Length; i++)
                Report(i, slots[i]?.HandleScore(score) ?? false);
        }

        public void Tick(float now)
        {
            for (int i = 0; i < slots.Length; i++)
                Report(i, slots[i]?.Tick(now) ?? false);
        }

        void Report(int slot, bool changed)
        {
            if (!changed) return;
            Changed?.Invoke(slot);
            if (slots[slot].IsComplete)
            {
                CompletedCount++;
                Completed?.Invoke(slot);
            }
        }
    }
}
