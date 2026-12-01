using System;
using System.Collections.Generic;

namespace MeyveKavanozu.Quests
{
    // Zorluk seviyesine (tier) göre yeni görev üretir. Tohumlu Random → testlerde deterministik.
    public sealed class QuestGenerator
    {
        readonly Random rng;
        readonly IReadOnlyList<QuestTemplate> templates;
        readonly List<QuestTemplate> candidates = new List<QuestTemplate>();

        public QuestGenerator(IReadOnlyList<QuestTemplate> templates, Random rng)
        {
            if (templates == null || templates.Count == 0)
                throw new ArgumentException("En az bir görev şablonu gerekli.", nameof(templates));
            this.templates = templates;
            this.rng = rng ?? new Random();
        }

        // exclude: aktif kartlardaki türler (aynı tür iki kartta olmasın).
        public QuestInstance Create(int tier, int currentScore, ICollection<QuestType> exclude)
        {
            Collect(tier, exclude);
            if (candidates.Count == 0) Collect(tier, null);      // tür tekrarı kaçınılmazsa izin ver
            if (candidates.Count == 0) Collect(int.MaxValue, null); // tier filtresi hiç şablon bırakmadıysa

            var t = candidates[rng.Next(candidates.Count)];
            return Build(t, tier, currentScore);
        }

        public static QuestInstance Build(QuestTemplate t, int tier, int currentScore)
        {
            switch (t.Type)
            {
                case QuestType.MergeLevel:
                case QuestType.CreateFruit:
                    return new QuestInstance(t.Type, t.LevelFor(tier), t.CountFor(tier));
                case QuestType.Combo:
                    return new QuestInstance(t.Type, -1, t.CountFor(tier), t.ComboWindow);
                case QuestType.ReachScore:
                    int target = RoundUp(currentScore + t.CountFor(tier), Math.Max(1, t.ScoreRounding));
                    return new QuestInstance(t.Type, -1, target, 0f, currentScore);
                default:
                    return new QuestInstance(t.Type, -1, t.CountFor(tier));
            }
        }

        public static int RoundUp(int value, int step) => (value + step - 1) / step * step;

        void Collect(int tier, ICollection<QuestType> exclude)
        {
            candidates.Clear();
            foreach (var t in templates)
            {
                if (t.MinTier > tier) continue;
                if (exclude != null && exclude.Contains(t.Type)) continue;
                candidates.Add(t);
            }
        }
    }
}
