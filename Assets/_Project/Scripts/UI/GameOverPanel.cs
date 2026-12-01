using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Core;
using MeyveKavanozu.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Geçici "Oyun bitti" paneli. Bu bileşen hep aktif kalır, yalnızca root açılıp kapanır
    // (pasif nesne olaylara abone olamaz).
    public class GameOverPanel : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] ScoreManager score;
        [SerializeField] CanvasGroup root;
        [SerializeField] RectTransform panel;
        [SerializeField] TextMeshProUGUI scoreText;
        [SerializeField] TextMeshProUGUI bestText;
        [SerializeField] GameObject newBestLabel;
        [SerializeField] Button restartButton;

        void Awake()
        {
            root.gameObject.SetActive(false);
            restartButton.onClick.AddListener(game.Restart);
        }

        void OnEnable() => game.OnStateChanged += HandleState;
        void OnDisable() => game.OnStateChanged -= HandleState;

        void HandleState(GameState s)
        {
            if (s != GameState.GameOver) return;

            scoreText.text = $"Skor: {score.Score}";
            bestText.text = $"En iyi: {score.BestScore}";
            newBestLabel.SetActive(score.IsNewBest && score.Score > 0);

            root.gameObject.SetActive(true);
            // UI animasyonları unscaled time ile (duraklatmada da çalışsın).
            LMotion.Create(0f, 1f, 0.25f)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToAlpha(root)
                .AddTo(gameObject);
            LMotion.Create(Vector3.one * 0.6f, Vector3.one, 0.35f)
                .WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(panel);
        }
    }
}
