using System;
using System.Collections;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Gameplay;
using UnityEngine;

namespace MeyveKavanozu.Quests
{
    // Oyun olaylarını (bırakma, birleşme, skor) görev panosuna iletir.
    // Görev tamamlanınca +1 sallama hakkı verir ve kısa bir süre sonra yerine yeni görev koyar.
    public class QuestManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] QuestDefinition[] definitions;
        [SerializeField] GameManager game;
        [SerializeField] FruitDropper dropper;
        [SerializeField] MergeSystem mergeSystem;
        [SerializeField] ScoreManager score;

        public QuestBoard Board { get; private set; }
        public ShakeCharges Charges { get; private set; }

        public event Action<int, QuestInstance> OnQuestChanged;   // slot, görev (ilerleme ya da yeni görev)
        public event Action<int, QuestInstance> OnQuestCompleted; // slot, tamamlanan görev
        public event Action<int> OnChargesChanged;                 // yeni hak sayısı

        void Awake()
        {
            var templates = new QuestTemplate[definitions.Length];
            for (int i = 0; i < definitions.Length; i++) templates[i] = definitions[i].Template;

            Board = new QuestBoard(new QuestGenerator(templates, new System.Random()),
                config.activeQuestCount, config.questsPerTier);
            Charges = new ShakeCharges(config.maxShakeCharges, config.startShakeCharges);

            Board.Changed += slot => OnQuestChanged?.Invoke(slot, Board.Slots[slot]);
            Board.Completed += HandleCompleted;
            Charges.Changed += c => OnChargesChanged?.Invoke(c);
        }

        void OnEnable()
        {
            dropper.OnDrop += HandleDrop;
            mergeSystem.OnMerge += HandleMerge;
            score.OnScoreChanged += HandleScore;
        }

        void OnDisable()
        {
            dropper.OnDrop -= HandleDrop;
            mergeSystem.OnMerge -= HandleMerge;
            score.OnScoreChanged -= HandleScore;
        }

        void Start() => Board.Fill();

        void Update()
        {
            if (IsActive) Board.Tick(Time.time);
        }

        bool IsActive => game.State == GameState.Playing || game.State == GameState.ShakeMode;

        void HandleDrop(int level)
        {
            if (IsActive) Board.HandleDrop(level);
        }

        void HandleMerge(MergeResult r, Vector2 pos)
        {
            if (IsActive) Board.HandleMerge(r.SourceLevel, r.ResultLevel, Time.time);
        }

        void HandleScore(int value, int delta)
        {
            if (IsActive) Board.HandleScore(value);
        }

        void HandleCompleted(int slot)
        {
            Charges.TryAdd(); // en fazla maxShakeCharges; doluysa görev yine de yenilenir
            OnQuestCompleted?.Invoke(slot, Board.Slots[slot]);
            StartCoroutine(ReplaceLater(slot));
        }

        IEnumerator ReplaceLater(int slot)
        {
            yield return new WaitForSeconds(config.questReplaceDelay);
            Board.Replace(slot);
        }

        // Test / debug paneli için.
        public void DebugAddCharge() => Charges.TryAdd();
    }
}
