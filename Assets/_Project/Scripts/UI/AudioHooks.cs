using MeyveKavanozu.Core;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Oyun olaylarını ses kancalarına (UiSignals) aktarır; ses yöneticisi (AudioManager) yalnızca
    // UiSignals'ı dinler, oyun sistemlerini tanımaz.
    public class AudioHooks : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] QuestManager quests;
        [SerializeField] ShakeController shake;
        [SerializeField] MergeSystem merge;
        [SerializeField] FruitDropper dropper;

        int charges;

        void OnEnable()
        {
            game.OnStateChanged += HandleState;
            quests.OnQuestCompleted += HandleQuest;
            quests.OnChargesChanged += HandleCharges;
            shake.OnShakeStarted += UiSignals.RaiseShakeStarted;
            shake.OnShakeEnded += UiSignals.RaiseShakeEnded;
            shake.OnImpulse += HandleImpulse;
            merge.OnMerge += HandleMerge;
            dropper.OnDrop += HandleDrop;
        }

        void OnDisable()
        {
            game.OnStateChanged -= HandleState;
            quests.OnQuestCompleted -= HandleQuest;
            quests.OnChargesChanged -= HandleCharges;
            shake.OnShakeStarted -= UiSignals.RaiseShakeStarted;
            shake.OnShakeEnded -= UiSignals.RaiseShakeEnded;
            shake.OnImpulse -= HandleImpulse;
            merge.OnMerge -= HandleMerge;
            dropper.OnDrop -= HandleDrop;
            UiSignals.RaisePauseChanged(false); // duraklatmadan sahne değişirse müzik kısık kalmasın
        }

        void HandleState(GameState s)
        {
            UiSignals.RaisePauseChanged(s == GameState.Paused);
            if (s == GameState.GameOver) UiSignals.RaiseGameOver();
        }

        void HandleQuest(int slot, QuestInstance q) => UiSignals.RaiseQuestCompleted();

        void HandleDrop(int level) => UiSignals.RaiseDropped();

        void HandleImpulse(Vector2 direction, float strength01) => UiSignals.RaiseShakeImpulse(strength01);

        void HandleMerge(MergeResult result, Vector2 position)
        {
            if (result.Outcome == MergeOutcome.BothPop) UiSignals.RaiseWatermelonPopped();
            else UiSignals.RaiseMerged(result.ResultLevel);
        }

        // Yalnızca artışta (sallama hakkı harcanınca ses çalmasın)
        void HandleCharges(int count)
        {
            if (count > charges) UiSignals.RaiseChargeGained(count);
            charges = count;
        }
    }
}
