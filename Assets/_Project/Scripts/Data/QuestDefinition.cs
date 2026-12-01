using MeyveKavanozu.Quests;
using UnityEngine;

namespace MeyveKavanozu.Data
{
    // Bir görev şablonu (asset). Kurallar saf QuestTemplate üzerinde çalışır.
    [CreateAssetMenu(menuName = "Meyve Kavanozu/Quest Definition", fileName = "Quest")]
    public class QuestDefinition : ScriptableObject
    {
        [SerializeField] QuestTemplate template;

        public QuestTemplate Template => template;

#if UNITY_EDITOR
        public void EditorSetup(QuestTemplate t) => template = t;
#endif
    }
}
