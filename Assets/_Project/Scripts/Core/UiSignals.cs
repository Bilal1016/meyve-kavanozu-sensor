using System;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Ses kancaları (Faz 5): arayüz ve oyun olayları tek yerden yayılır. Ses yöneticisi yalnızca
    // buraya abone olur; ekranlar ve oyun sistemleri ses kodunu bilmez.
    // Oyun olaylarını (görev, sallama, oyun sonu) Game sahnesindeki AudioHooks buraya aktarır.
    public static class UiSignals
    {
        public enum Panel { Pause, Settings, Credits, GameOver, Tutorial }

        public static event Action ButtonClicked;
        public static event Action<Panel> PanelOpened;
        public static event Action<Panel> PanelClosed;
        public static event Action SceneTransitionStarted;
        public static event Action<int> ScoreTicked;          // oyun sonu sayacı (kısıtlı sıklıkta)
        public static event Action NewBest;
        public static event Action GameOver;
        public static event Action QuestCompleted;
        public static event Action<int> ChargeGained;         // yeni hak sayısı
        public static event Action ShakeStarted;
        public static event Action ShakeEnded;
        public static event Action TutorialShown;
        public static event Action Dropped;
        public static event Action<int> Merged;               // oluşan seviye
        public static event Action WatermelonPopped;
        public static event Action<float> ShakeImpulse;       // güç 0..1
        public static event Action<bool> PauseChanged;
        public static event Action VolumeChanged;             // ayarlardaki ses kaydırıcıları

        public static void RaiseButtonClicked() => ButtonClicked?.Invoke();
        public static void RaisePanelOpened(Panel p) => PanelOpened?.Invoke(p);
        public static void RaisePanelClosed(Panel p) => PanelClosed?.Invoke(p);
        public static void RaiseSceneTransitionStarted() => SceneTransitionStarted?.Invoke();
        public static void RaiseScoreTicked(int value) => ScoreTicked?.Invoke(value);
        public static void RaiseNewBest() => NewBest?.Invoke();
        public static void RaiseGameOver() => GameOver?.Invoke();
        public static void RaiseQuestCompleted() => QuestCompleted?.Invoke();
        public static void RaiseChargeGained(int charges) => ChargeGained?.Invoke(charges);
        public static void RaiseShakeStarted() => ShakeStarted?.Invoke();
        public static void RaiseShakeEnded() => ShakeEnded?.Invoke();
        public static void RaiseTutorialShown() => TutorialShown?.Invoke();
        public static void RaiseDropped() => Dropped?.Invoke();
        public static void RaiseMerged(int level) => Merged?.Invoke(level);
        public static void RaiseWatermelonPopped() => WatermelonPopped?.Invoke();
        public static void RaiseShakeImpulse(float strength) => ShakeImpulse?.Invoke(strength);
        public static void RaisePauseChanged(bool paused) => PauseChanged?.Invoke(paused);
        public static void RaiseVolumeChanged() => VolumeChanged?.Invoke();

        // Proje ayarlarında domain reload kapalı: statik olaylar Play mode'lar arasında taşınmasın.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            ButtonClicked = null; PanelOpened = null; PanelClosed = null; SceneTransitionStarted = null;
            ScoreTicked = null; NewBest = null; GameOver = null; QuestCompleted = null; ChargeGained = null;
            ShakeStarted = null; ShakeEnded = null; TutorialShown = null;
            Dropped = null; Merged = null; WatermelonPopped = null; ShakeImpulse = null;
            PauseChanged = null; VolumeChanged = null;
        }
    }
}
