using MeyveKavanozu.Core;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Oyun olaylarını ses kancalarına (UiSignals) aktarır; Faz 5'teki ses yöneticisi yalnızca
    // UiSignals'ı dinler, oyun sistemlerini tanımaz.
    public class AudioHooks : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] QuestManager quests;
        [SerializeField] ShakeController shake;

        int charges;

        void OnEnable()
        {
            game.OnStateChanged += HandleState;
            quests.OnQuestCompleted += HandleQuest;
            quests.OnChargesChanged += HandleCharges;
            shake.OnShakeStarted += UiSignals.RaiseShakeStarted;
            shake.OnShakeEnded += UiSignals.RaiseShakeEnded;
        }

        void OnDisable()
        {
            game.OnStateChanged -= HandleState;
            quests.OnQuestCompleted -= HandleQuest;
            quests.OnChargesChanged -= HandleCharges;
            shake.OnShakeStarted -= UiSignals.RaiseShakeStarted;
            shake.OnShakeEnded -= UiSignals.RaiseShakeEnded;
        }

        void HandleState(GameState s)
        {
            if (s == GameState.GameOver) UiSignals.RaiseGameOver();
        }

        void HandleQuest(int slot, QuestInstance q) => UiSignals.RaiseQuestCompleted();

        // Yalnızca artışta (sallama hakkı harcanınca ses çalmasın)
        void HandleCharges(int count)
        {
            if (count > charges) UiSignals.RaiseChargeGained(count);
            charges = count;
        }
    }
}
