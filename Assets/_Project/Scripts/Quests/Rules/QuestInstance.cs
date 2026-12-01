using System;

namespace MeyveKavanozu.Quests
{
    // Aktif bir görev ve ilerlemesi. Oyun olayları Handle* metotlarıyla gelir;
    // metotlar ilerleme değiştiyse true döner (UI güncellemesi için).
    public sealed class QuestInstance
    {
        readonly ComboCounter combo;

        public QuestType Type { get; }
        public int TargetLevel { get; }   // seviye gerektirmeyen türlerde -1
        public int TargetCount { get; }   // ReachScore'da hedef puan
        public float ComboWindow { get; }
        public int Progress { get; private set; }

        public bool IsComplete => Progress >= TargetCount;
        public float Progress01 => TargetCount <= 0 ? 1f : Math.Min(1f, (float)Progress / TargetCount);

        public QuestInstance(QuestType type, int targetLevel, int targetCount, float comboWindow = 0f, int currentScore = 0)
        {
            Type = type;
            TargetLevel = targetLevel;
            TargetCount = Math.Max(1, targetCount);
            ComboWindow = comboWindow;
            if (type == QuestType.Combo) combo = new ComboCounter(comboWindow);
            if (type == QuestType.ReachScore) Progress = Math.Min(currentScore, TargetCount);
        }

        public bool HandleDrop(int level)
        {
            if (IsComplete || Type != QuestType.DropCount) return false;
            Progress++;
            return true;
        }

        // sourceLevel: birleşen meyvelerin seviyesi; resultLevel: oluşan (karpuz patlamasında -1).
        public bool HandleMerge(int sourceLevel, int resultLevel, float time)
        {
            if (IsComplete) return false;
            switch (Type)
            {
                case QuestType.MergeLevel:
                    if (sourceLevel != TargetLevel) return false;
                    Progress++;
                    return true;
                case QuestType.CreateFruit:
                    if (resultLevel != TargetLevel) return false;
                    Progress++;
                    return true;
                case QuestType.Combo:
                    return SetProgress(combo.Add(time));
                default:
                    return false;
            }
        }

        public bool HandleScore(int score)
        {
            if (IsComplete || Type != QuestType.ReachScore) return false;
            return SetProgress(Math.Min(score, TargetCount));
        }

        // Zaman geçince combo penceresi boşalır (ilerleme çubuğu geri iner).
        public bool Tick(float now)
        {
            if (IsComplete || Type != QuestType.Combo) return false;
            return SetProgress(combo.Prune(now));
        }

        bool SetProgress(int value)
        {
            if (value == Progress) return false;
            Progress = value;
            return true;
        }
    }
}
