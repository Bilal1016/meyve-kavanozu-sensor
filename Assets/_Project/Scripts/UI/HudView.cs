using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeyveKavanozu.UI
{
    // Oyun HUD'u: üst bar (duraklat, skor, en iyi skor) ve "Sıradaki" balonu.
    // Skor sayarak artar ve her puanda küçük bir zıplama yapar. Görev kartları ve SALLA ayrı bileşenlerde.
    public class HudView : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] ScoreManager score;
        [SerializeField] FruitDropper dropper;
        [SerializeField] FruitChain chain;
        [SerializeField] TextMeshProUGUI scoreText;
        [SerializeField] TextMeshProUGUI bestText;
        [SerializeField] FruitIconView nextIcon;
        [SerializeField] RectTransform nextBubble;
        [SerializeField] Button pauseButton;

        MotionHandle punch, count, nextPop;
        int shown;

        void Awake() => pauseButton.onClick.AddListener(game.RequestPauseMenu);

        void OnEnable()
        {
            score.OnScoreChanged += HandleScore;
            dropper.OnNextChanged += HandleNext;
            game.OnStateChanged += HandleState;
        }

        void OnDisable()
        {
            score.OnScoreChanged -= HandleScore;
            dropper.OnNextChanged -= HandleNext;
            game.OnStateChanged -= HandleState;
        }

        void Start()
        {
            SetScore(0);
            bestText.text = NumberFormat.Score(score.BestScore);
        }

        // Duraklatma ve oyun sonunda duraklat butonu kapanır.
        void HandleState(GameState s) =>
            pauseButton.interactable = s == GameState.Playing || s == GameState.ShakeMode;

        void HandleScore(int value, int delta)
        {
            bestText.text = NumberFormat.Score(score.BestScore);

            // Sayarak artış (büyük puanda biraz daha uzun)
            count.TryCancel();
            float d = Mathf.Clamp(0.25f + delta * 0.004f, 0.25f, 0.6f);
            count = LMotion.Create((float)shown, value, d)
                .WithEase(Ease.OutCubic)
                .Bind(this, (v, h) => h.SetScore(Mathf.RoundToInt(v)))
                .AddTo(gameObject);

            punch.TryCancel();
            float k = delta >= 50 ? 1.35f : delta >= 10 ? 1.22f : 1.12f;
            punch = LMotion.Create(Vector3.one * k, Vector3.one, 0.35f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(scoreText.transform)
                .AddTo(gameObject);
        }

        void SetScore(int v)
        {
            shown = v;
            scoreText.text = NumberFormat.Score(v);
        }

        void HandleNext(int level)
        {
            nextIcon.Show(chain.Get(level));
            nextPop.TryCancel();
            nextPop = LMotion.Create(Vector3.one * 0.6f, Vector3.one, 0.3f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(nextIcon.transform)
                .AddTo(gameObject);
        }
    }
}
