using System;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MeyveKavanozu.Core
{
    // Oyun durum makinesi: Playing ↔ ShakeMode, Playing → GameOver. (Paused Faz 4'te.)
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] FruitFactory factory;

        public GameState State { get; private set; } = GameState.Menu;
        public event Action<GameState> OnStateChanged;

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

        void Awake() => ApplyFrameRate();

        // Android'de Unity varsayılan olarak 30 FPS çalışır. Android ekran yenilemesine her zaman eşitler:
        // 120 istenir, 60/90 Hz ekranda sistem kendisi sınırlar. (Açılıştaki anlık yenileme hızı okunmaz:
        // değişken yenilemeli telefonlarda o an 60 Hz modunda olabilir.)
        void ApplyFrameRate()
        {
            if (config == null) return;
            QualitySettings.vSyncCount = 0; // targetFrameRate'in geçerli olması için (masaüstü/Editor)
            Application.targetFrameRate = config.maxFrameRate;
        }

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
