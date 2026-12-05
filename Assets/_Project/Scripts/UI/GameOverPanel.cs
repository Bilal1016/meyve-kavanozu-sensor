using System.Collections;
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
    // Oyun sonu: kısa bekleme (son meyve yerine otursun) → panel zıplar → skor 0'dan sayarak gelir →
    // yeni rekorsa kurdele + konfeti. Ulaşılan en büyük meyve gösterilir. Tümü unscaled zaman.
    // Bu bileşen hep aktif kalır (olaylara abone), görünümü UiPanel açıp kapatır.
    public class GameOverPanel : MonoBehaviour
    {
        const float OpenDelay = 0.6f;
        const float TickInterval = 0.06f;   // ScoreTicked ses kancası en fazla bu sıklıkta

        [SerializeField] GameManager game;
        [SerializeField] ScoreManager score;
        [SerializeField] FruitChain chain;
        [SerializeField] UiPanel panel;
        [SerializeField] TextMeshProUGUI scoreText, bestText;
        [SerializeField] RectTransform newBestRibbon;
        [SerializeField] Image maxFruitIcon;
        [SerializeField] TextMeshProUGUI maxFruitName;
        [SerializeField] ConfettiBurst confetti;
        [SerializeField] Button restartButton, menuButton;

        MotionHandle count;
        float lastTick;

        void Awake()
        {
            restartButton.onClick.AddListener(game.Restart);
            menuButton.onClick.AddListener(game.GoToMenu);
        }

        void OnEnable() => game.OnStateChanged += HandleState;
        void OnDisable() => game.OnStateChanged -= HandleState;

        void HandleState(GameState s)
        {
            if (s == GameState.GameOver) StartCoroutine(Show());
        }

        IEnumerator Show()
        {
            yield return new WaitForSecondsRealtime(OpenDelay);

            int final = score.Score;
            bool newBest = score.IsNewBest && final > 0;
            scoreText.text = "0";
            bestText.text = NumberFormat.Score(score.BestScore);
            newBestRibbon.gameObject.SetActive(false);

            int lvl = score.MaxLevel;
            bool hasFruit = lvl >= 0 && chain != null;
            maxFruitIcon.enabled = hasFruit;
            if (hasFruit)
            {
                var def = chain.Get(lvl);
                maxFruitIcon.sprite = def.Sprite;
                maxFruitName.text = def.DisplayName;
            }
            else maxFruitName.text = "—";

            panel.Open();
            yield return new WaitForSecondsRealtime(0.3f);

            // Skor sayacı: büyük skorlar biraz daha uzun sürer
            float dur = Mathf.Clamp(0.6f + final / 2500f, 0.6f, 1.8f);
            count.TryCancel();
            count = LMotion.Create(0f, final, dur).WithEase(Ease.OutCubic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(() => Finish(final, newBest))
                .Bind(this, (v, self) => self.SetCount(Mathf.RoundToInt(v)))
                .AddTo(gameObject);
        }

        void SetCount(int v)
        {
            string t = NumberFormat.Score(v);
            if (scoreText.text == t) return;
            scoreText.text = t;
            if (Time.unscaledTime - lastTick >= TickInterval)
            {
                lastTick = Time.unscaledTime;
                UiSignals.RaiseScoreTicked(v);
            }
        }

        void Finish(int final, bool newBest)
        {
            scoreText.text = NumberFormat.Score(final);
            LMotion.Create(Vector3.one * 1.25f, Vector3.one, 0.35f).WithEase(Ease.OutBack)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(scoreText.rectTransform).AddTo(gameObject);
            if (!newBest) return;

            newBestRibbon.gameObject.SetActive(true);
            LMotion.Create(Vector3.zero, Vector3.one, 0.5f).WithEase(Ease.OutElastic)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .BindToLocalScale(newBestRibbon).AddTo(gameObject);
            // Konfeti kurdelenin olduğu yerden fışkırır
            var local = confetti.transform.InverseTransformPoint(newBestRibbon.position);
            confetti.Play(local);
            UiSignals.RaiseNewBest();
        }
    }
}
