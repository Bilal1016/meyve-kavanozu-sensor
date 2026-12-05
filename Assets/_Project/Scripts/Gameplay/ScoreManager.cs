using System;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Skor ve en iyi skor. Birleşme olaylarını dinler, puanı ScoreRules hesaplar.
    public class ScoreManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] MergeSystem mergeSystem;
        [SerializeField] GameManager game;
        [SerializeField] FruitDropper dropper;

        readonly MaxLevelTracker maxLevel = new MaxLevelTracker();

        public int Score { get; private set; }
        public int BestScore { get; private set; }
        public bool IsNewBest { get; private set; }
        // Oyunda ulaşılan en büyük meyve seviyesi (oyun sonu ekranı).
        public int MaxLevel => maxLevel.MaxLevel;

        // Görevler (Faz 2) ve HUD dinler: (yeni skor, eklenen puan).
        public event Action<int, int> OnScoreChanged;

        void Awake() => BestScore = SaveData.BestScore;

        void OnEnable()
        {
            mergeSystem.OnMerge += HandleMerge;
            game.OnStateChanged += HandleState;
            if (dropper != null) dropper.OnDrop += maxLevel.Observe;
        }

        void OnDisable()
        {
            mergeSystem.OnMerge -= HandleMerge;
            game.OnStateChanged -= HandleState;
            if (dropper != null) dropper.OnDrop -= maxLevel.Observe;
        }

        void HandleMerge(MergeResult result, Vector2 pos)
        {
            maxLevel.ObserveMerge(result);
            int delta = ScoreRules.PointsFor(result, config.scoreMultiplier, config.watermelonBonus);
            if (delta <= 0) return;
            Score += delta;
            if (Score > BestScore)
            {
                BestScore = Score;
                IsNewBest = true;
            }
            OnScoreChanged?.Invoke(Score, delta);
        }

        void HandleState(GameState s)
        {
            if (s == GameState.GameOver) Save();
        }

        // Uygulama arka plana atılınca da kaydet (mobilde oyun öldürülebilir).
        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void Save()
        {
            if (BestScore > SaveData.BestScore)
            {
                SaveData.BestScore = BestScore;
                SaveData.Flush();
            }
        }
    }
}
