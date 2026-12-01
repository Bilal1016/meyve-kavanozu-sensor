using System;
using System.Globalization;

namespace MeyveKavanozu.Quests
{
    // Görev kartı metinleri (Türkçe). fruitName: seviye → meyve adı ("Ananas").
    public static class QuestText
    {
        static readonly CultureInfo Tr = CreateTurkish();

        public static string Describe(QuestInstance q, Func<int, string> fruitName)
        {
            switch (q.Type)
            {
                case QuestType.MergeLevel:
                    return q.TargetCount == 1
                        ? $"{Capitalize(Lower(fruitName(q.TargetLevel)))} birleştir"
                        : $"{q.TargetCount} kez {Lower(fruitName(q.TargetLevel))} birleştir";
                case QuestType.CreateFruit:
                    return q.TargetCount == 1
                        ? $"Bir {Lower(fruitName(q.TargetLevel))} oluştur"
                        : $"{q.TargetCount} {Lower(fruitName(q.TargetLevel))} oluştur";
                case QuestType.Combo:
                    return $"{q.ComboWindow.ToString("0.#", Tr)} sn içinde {q.TargetCount} birleştirme yap";
                case QuestType.ReachScore:
                    return $"{q.TargetCount} puana ulaş";
                case QuestType.DropCount:
                    return $"{q.TargetCount} meyve bırak";
                default:
                    return q.Type.ToString();
            }
        }

        public static string ProgressLabel(QuestInstance q) => $"{q.Progress}/{q.TargetCount}";

        static string Lower(string s) => s.ToLower(Tr);

        static string Capitalize(string s) =>
            string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], Tr) + s.Substring(1);

        static CultureInfo CreateTurkish()
        {
            try { return CultureInfo.GetCultureInfo("tr-TR"); }
            catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; }
        }
    }
}
