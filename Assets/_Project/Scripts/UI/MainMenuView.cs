using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Ana menü: zıplayan logo, nabız atan OYNA, taçlı en iyi skor rozeti, ayarlar.
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] LogoView logo;
        [SerializeField] Button playButton, settingsButton;
        [SerializeField] RectTransform playPulse;
        [SerializeField] SettingsPanel settings;
        [SerializeField] GameObject bestBadge;
        [SerializeField] TextMeshProUGUI bestText;

        void Awake()
        {
            if (config != null) AppBootstrap.ApplyFrameRate(config.maxFrameRate);
            Time.timeScale = 1f;
            playButton.onClick.AddListener(() => SceneLoader.Load(Scenes.Game));
            settingsButton.onClick.AddListener(settings.Open);
        }

        void Start()
        {
            logo.ShowIdle();
            int best = SaveData.BestScore;
            bestBadge.SetActive(best > 0);
            bestText.text = NumberFormat.Score(best);

            LMotion.Create(Vector3.one, Vector3.one * 1.08f, 0.6f).WithEase(Ease.InOutSine)
                .WithLoops(-1, LoopType.Yoyo).WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(playPulse).AddTo(gameObject);
        }
    }
}
