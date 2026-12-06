using System;
using UnityEngine;
using UnityEngine.Audio;

namespace MeyveKavanozu.Audio
{
    // Sıra değiştirilmez (asset'te sayı olarak saklanır); yeni ses sona eklenir.
    public enum Sfx
    {
        Button, PanelOpen, PanelClose, Transition, Drop, Merge, WatermelonPop, Quest, Charge,
        ShakeStart, ShakeImpulse, ShakeEnd, ScoreTick, NewBest, GameOver, Tutorial
    }

    [Serializable]
    public class SoundCue
    {
        public Sfx id;
        public AudioClip[] clips;                 // birden çoksa rastgele seçilir
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.5f, 2f)] public float pitch = 1f;
        [Range(0f, 0.3f)] public float pitchJitter;
        public float cooldown;                    // aynı ses en az bu aralıkla (sn)
        public int maxVoices = 2;                 // aynı anda en fazla
        public int priority = 1;                  // kanal doluyken düşük öncelikli kesilir
        public float delay;                       // sn (üst üste binen jingle'lar için)
    }

    // Tüm sesler ve ayarlanabilir ses sayıları (Resources/AudioLibrary).
    // Klipler Tools > Build > Audio ile dosya adlarından atanır.
    public class AudioLibrary : ScriptableObject
    {
        public const string ResourceName = "AudioLibrary";
        public const string MusicParam = "MusicVolume";
        public const string SfxParam = "SfxVolume";

        public AudioMixer mixer;
        public AudioMixerGroup musicGroup, sfxGroup;
        public AudioClip music;
        [Range(0f, 1f)] public float musicBaseVolume = 0.6f;
        public float pauseDuckDb = -10f;
        public float duckSeconds = 0.25f;
        public int sfxVoices = 8;
        public float mergeSemitonesPerLevel = 1f;
        public SoundCue[] cues;
    }
}
