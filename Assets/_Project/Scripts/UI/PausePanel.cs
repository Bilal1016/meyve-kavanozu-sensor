using MeyveKavanozu.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Duraklatma menüsü: Devam, Yeniden Başla, Ayarlar, Ana Menü. Oyun Time.timeScale = 0 ile durur;
    // panel animasyonları unscaled zamanla çalışır. Arkada bulanık oyun görüntüsü.
    public class PausePanel : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] UiPanel panel;
        [SerializeField] PauseBackdrop backdrop;
        [SerializeField] SettingsPanel settings;
        [SerializeField] Button resumeButton, restartButton, settingsButton, menuButton;

        void Awake()
        {
            resumeButton.onClick.AddListener(Resume);
            restartButton.onClick.AddListener(game.Restart);
            settingsButton.onClick.AddListener(settings.Open);
            menuButton.onClick.AddListener(game.GoToMenu);
            panel.Closed += backdrop.Release;
        }

        void OnEnable() => game.OnPauseMenuRequested += Open;
        void OnDisable() => game.OnPauseMenuRequested -= Open;

        void Open()
        {
            backdrop.Capture();
            panel.Open();
        }

        void Resume()
        {
            if (settings.IsOpen) return;
            panel.Close(game.Resume);
        }
    }
}
