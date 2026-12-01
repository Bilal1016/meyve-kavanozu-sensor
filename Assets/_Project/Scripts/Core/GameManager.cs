using System;
using MeyveKavanozu.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MeyveKavanozu.Core
{
    // Oyun durum makinesi. Faz 1'de Playing ↔ GameOver; Paused/ShakeMode Faz 2 ve 4'te eklenecek.
    public class GameManager : MonoBehaviour
    {
        [SerializeField] FruitFactory factory;

        public GameState State { get; private set; } = GameState.Menu;
        public event Action<GameState> OnStateChanged;

        void Start()
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }

        public void TriggerGameOver()
        {
            if (State != GameState.Playing) return;
            factory.FreezeAll();
            SetState(GameState.GameOver);
        }

        // En sade ve hatasız sıfırlama: sahneyi yeniden yükle.
        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        void SetState(GameState s)
        {
            if (State == s) return;
            State = s;
            OnStateChanged?.Invoke(s);
        }
    }
}
