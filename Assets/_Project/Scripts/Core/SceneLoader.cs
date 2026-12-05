using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MeyveKavanozu.Core
{
    // Sahne adları tek yerde (Build Settings sırası: Boot → MainMenu → Game).
    public static class Scenes
    {
        public const string Boot = "Boot";
        public const string MainMenu = "MainMenu";
        public const string Game = "Game";
    }

    // Sahne geçişi: geçiş katmanı ekranı kapatır → sahne yüklenir → katman açılır.
    // Geçiş görseli UI katmanında (SceneTransition), burada yalnızca akış var.
    public static class SceneLoader
    {
        // UI'daki geçiş bileşeni kendini burada kaydeder (Core, UI'ya bağımlı olmasın diye arayüz).
        public interface ITransition
        {
            bool IsBusy { get; }
            void Play(Action midpoint);
        }

        static ITransition transition;
        public static Func<ITransition> TransitionFactory; // UI tarafı tembel kurulum için verir

        public static void Register(ITransition t) => transition = t;

        public static bool IsBusy => transition != null && transition.IsBusy;

        public static void Load(string scene)
        {
            if (transition == null && TransitionFactory != null) transition = TransitionFactory();
            UiSignals.RaiseSceneTransitionStarted();
            if (transition == null)
            {
                LoadNow(scene);
                return;
            }
            if (transition.IsBusy) return; // çift dokunuşla iki geçiş başlamasın
            transition.Play(() => LoadNow(scene));
        }

        static void LoadNow(string scene)
        {
            Time.timeScale = 1f; // duraklatmadan çıkılırsa
            SceneManager.LoadScene(scene);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => transition = null;
    }
}
