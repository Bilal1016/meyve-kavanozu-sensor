using System;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Oyun durum makinesi: Playing ↔ ShakeMode, Playing/ShakeMode ↔ Paused, Playing → GameOver.
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] FruitFactory factory;

        readonly PauseState pause = new PauseState();

        public GameState State { get; private set; } = GameState.Menu;
        public event Action<GameState> OnStateChanged;
        // Duraklatma menüsü açılsın (HUD butonu ya da uygulama arka plana geçti). Öğretici menüsüz duraklatır.
        public event Action OnPauseMenuRequested;

        // Sallama bittikten sonra oyun sonu kontrolü bu zamana kadar bekler (tolerans).
        public float OverflowResumeTime { get; private set; } = float.NegativeInfinity;

        // Sallama modu yalnızca oynarken başlar: bırakma ve oyun sonu kontrolü durur.
        public bool TryEnterShakeMode()
        {
            if (State != GameState.Playing) return false;
            SetState(GameState.ShakeMode);
            return true;
        }

        public void ExitShakeMode(float overflowGrace)
        {
            if (State != GameState.ShakeMode) return;
            OverflowResumeTime = Time.time + overflowGrace;
            SetState(GameState.Playing);
        }

        void Awake()
        {
            if (config != null) AppBootstrap.ApplyFrameRate(config.maxFrameRate);
        }

        void Start()
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        // Fizik ve oyun zamanı durur (Time.timeScale = 0); UI animasyonları unscaled zamanla sürer.
        public bool Pause()
        {
            if (!pause.TryPause(State)) return false;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
            return true;
        }

        public void Resume()
        {
            if (!pause.TryResume(out var to)) return;
            Time.timeScale = 1f;
            SetState(to);
        }

        public void RequestPauseMenu()
        {
            if (Pause()) OnPauseMenuRequested?.Invoke();
        }

        // Mobilde arama/bildirim gelince oyun arkada akmasın. (Editor'da Play mode duraklatması bunu
        // tetiklemesin: CLI ile odaksız test edilirken menü açılmasın.)
        void OnApplicationPause(bool paused)
        {
            if (paused && !Application.isEditor) RequestPauseMenu();
        }

        public void TriggerGameOver()
        {
            if (State != GameState.Playing) return;
            factory.FreezeAll();
            SetState(GameState.GameOver);
        }

        // En sade ve hatasız sıfırlama: sahneyi yeniden yükle (geçiş animasyonuyla).
        public void Restart() => SceneLoader.Load(Scenes.Game);

        public void GoToMenu() => SceneLoader.Load(Scenes.MainMenu);

        void OnDestroy()
        {
            if (State == GameState.Paused) Time.timeScale = 1f;
        }

        void SetState(GameState s)
        {
            if (State == s) return;
            State = s;
            OnStateChanged?.Invoke(s);
        }
    }
}
