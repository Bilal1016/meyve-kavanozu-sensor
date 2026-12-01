using LitMotion;
using LitMotion.Extensions;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using TMPro;
using UnityEngine;

namespace MeyveKavanozu.UI
{
    // Geçici HUD: skor, en iyi skor, sıradaki meyve. Faz 4'te gerçek arayüzle değişecek.
    public class HudView : MonoBehaviour
    {
        [SerializeField] ScoreManager score;
        [SerializeField] FruitDropper dropper;
        [SerializeField] FruitChain chain;
        [SerializeField] TextMeshProUGUI scoreText;
        [SerializeField] TextMeshProUGUI bestText;
        [SerializeField] FruitIconView nextIcon;

        MotionHandle punch;

        void OnEnable()
        {
            score.OnScoreChanged += HandleScore;
            dropper.OnNextChanged += HandleNext;
        }

        void OnDisable()
        {
            score.OnScoreChanged -= HandleScore;
            dropper.OnNextChanged -= HandleNext;
        }

        void Start()
        {
            scoreText.text = "0";
            bestText.text = $"En iyi: {score.BestScore}";
        }

        void HandleScore(int value, int delta)
        {
            scoreText.text = value.ToString();
            bestText.text = $"En iyi: {score.BestScore}";

            // Küçük bir "zıplama" ile skor değişimini vurgula.
            punch.TryCancel();
            punch = LMotion.Create(Vector3.one * 1.15f, Vector3.one, 0.2f)
                .WithEase(Ease.OutQuad)
                .BindToLocalScale(scoreText.transform)
                .AddTo(gameObject);
        }

        void HandleNext(int level) => nextIcon.Show(chain.Get(level));
    }
}
