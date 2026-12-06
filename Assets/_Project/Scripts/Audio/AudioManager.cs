using MeyveKavanozu.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MeyveKavanozu.Audio
{
    // Tüm sesleri çalar. Oyun sistemlerini tanımaz, yalnızca UiSignals'ı dinler.
    // İlk sahnede kendini kurar ve sahneler arasında yaşar (müzik kesilmesin; hangi sahne
    // doğrudan açılırsa açılsın ses olsun).
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;

        AudioLibrary library;
        AudioSource music;
        AudioSource[] sources;
        VoiceLimiter limiter;
        SoundCue[] cues;                          // Sfx sırasıyla
        float duck, duckTarget;                   // 0 = normal, 1 = tam kısık

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            var lib = Resources.Load<AudioLibrary>(AudioLibrary.ResourceName);
            if (lib == null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
            instance.Setup(lib);
        }

        void Setup(AudioLibrary lib)
        {
            library = lib;
            int count = System.Enum.GetValues(typeof(Sfx)).Length;
            cues = new SoundCue[count];
            foreach (var cue in lib.cues)
                cues[(int)cue.id] = cue;

            sources = new AudioSource[Mathf.Max(1, lib.sfxVoices)];
            for (int i = 0; i < sources.Length; i++) sources[i] = NewSource(lib.sfxGroup);
            limiter = new VoiceLimiter(sources.Length, count);

            music = NewSource(lib.musicGroup);
            music.loop = true;
            music.priority = 0;
            music.volume = lib.musicBaseVolume;
            music.clip = lib.music;
            Subscribe();
        }

        AudioSource NewSource(UnityEngine.Audio.AudioMixerGroup group)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = group;
            return s;
        }

        // Mixer parametreleri Awake'te yazılırsa Unity üzerine yazabiliyor; Start'ta uygulanır.
        void Start()
        {
            ApplyVolumes();
            if (music.clip != null) music.Play();
        }

        void Update()
        {
            if (Mathf.Approximately(duck, duckTarget)) return;
            // Duraklatmada timeScale = 0 olduğundan unscaled zaman
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime / Mathf.Max(0.01f, library.duckSeconds));
            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            if (library.mixer == null) return;
            library.mixer.SetFloat(AudioLibrary.MusicParam,
                Mathf.Max(AudioMath.SilenceDb, AudioMath.VolumeToDb(SaveData.MusicVolume) + duck * library.pauseDuckDb));
            library.mixer.SetFloat(AudioLibrary.SfxParam, AudioMath.VolumeToDb(SaveData.SfxVolume));
        }

        public void Play(Sfx id, float pitchScale = 1f)
        {
            var cue = cues[(int)id];
            if (cue == null || cue.clips == null || cue.clips.Length == 0) return;
            var clip = cue.clips[Random.Range(0, cue.clips.Length)];
            if (clip == null) return;

            float pitch = cue.pitch * pitchScale * (1f + Random.Range(-cue.pitchJitter, cue.pitchJitter));
            int slot = limiter.Acquire((int)id, cue.priority, Time.unscaledTime,
                cue.delay + clip.length / pitch, cue.cooldown, cue.maxVoices);
            if (slot < 0) return;

            var source = sources[slot];
            source.Stop();
            source.clip = clip;
            source.pitch = pitch;
            source.volume = cue.volume;
            if (cue.delay > 0f) source.PlayDelayed(cue.delay);
            else source.Play();
        }

        // ---------------- Sinyaller ----------------

        void Subscribe()
        {
            UiSignals.ButtonClicked += OnButton;
            UiSignals.PanelOpened += OnPanelOpened;
            UiSignals.PanelClosed += OnPanelClosed;
            UiSignals.SceneTransitionStarted += OnTransition;
            UiSignals.ScoreTicked += OnScoreTick;
            UiSignals.NewBest += OnNewBest;
            UiSignals.GameOver += OnGameOver;
            UiSignals.QuestCompleted += OnQuest;
            UiSignals.ChargeGained += OnCharge;
            UiSignals.ShakeStarted += OnShakeStarted;
            UiSignals.ShakeImpulse += OnShakeImpulse;
            UiSignals.ShakeEnded += OnShakeEnded;
            UiSignals.TutorialShown += OnTutorial;
            UiSignals.Dropped += OnDropped;
            UiSignals.Merged += OnMerged;
            UiSignals.WatermelonPopped += OnWatermelon;
            UiSignals.PauseChanged += OnPause;
            UiSignals.VolumeChanged += ApplyVolumes;
        }

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            UiSignals.ButtonClicked -= OnButton;
            UiSignals.PanelOpened -= OnPanelOpened;
            UiSignals.PanelClosed -= OnPanelClosed;
            UiSignals.SceneTransitionStarted -= OnTransition;
            UiSignals.ScoreTicked -= OnScoreTick;
            UiSignals.NewBest -= OnNewBest;
            UiSignals.GameOver -= OnGameOver;
            UiSignals.QuestCompleted -= OnQuest;
            UiSignals.ChargeGained -= OnCharge;
            UiSignals.ShakeStarted -= OnShakeStarted;
            UiSignals.ShakeImpulse -= OnShakeImpulse;
            UiSignals.ShakeEnded -= OnShakeEnded;
            UiSignals.TutorialShown -= OnTutorial;
            UiSignals.Dropped -= OnDropped;
            UiSignals.Merged -= OnMerged;
            UiSignals.WatermelonPopped -= OnWatermelon;
            UiSignals.PauseChanged -= OnPause;
            UiSignals.VolumeChanged -= ApplyVolumes;
        }

        void OnButton() => Play(Sfx.Button);
        // Oyun sonu panelinin kendi jingle'ı var
        void OnPanelOpened(UiSignals.Panel p) { if (p != UiSignals.Panel.GameOver) Play(Sfx.PanelOpen); }
        void OnPanelClosed(UiSignals.Panel p) => Play(Sfx.PanelClose);
        void OnTransition() => Play(Sfx.Transition);
        void OnScoreTick(int v) => Play(Sfx.ScoreTick);
        void OnNewBest() => Play(Sfx.NewBest);
        void OnGameOver() => Play(Sfx.GameOver);
        void OnQuest() => Play(Sfx.Quest);
        void OnCharge(int n) => Play(Sfx.Charge);
        void OnShakeStarted() => Play(Sfx.ShakeStart);
        void OnShakeImpulse(float strength) => Play(Sfx.ShakeImpulse, Mathf.Lerp(0.9f, 1.15f, strength));
        void OnShakeEnded() => Play(Sfx.ShakeEnd);
        void OnTutorial() => Play(Sfx.Tutorial);
        void OnDropped() => Play(Sfx.Drop);
        void OnMerged(int level) => Play(Sfx.Merge, AudioMath.LevelPitch(level - 1, library.mergeSemitonesPerLevel));
        void OnWatermelon() => Play(Sfx.WatermelonPop);
        void OnPause(bool paused) => duckTarget = paused ? 1f : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;
    }
}
