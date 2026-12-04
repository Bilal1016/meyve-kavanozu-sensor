using System;
using System.Collections.Generic;
using MeyveKavanozu.Gameplay;
using MeyveKavanozu.Quests;
using NUnit.Framework;

namespace MeyveKavanozu.Tests
{
    public class QuestInstanceTests
    {
        [Test]
        public void MergeLevel_CountsOnlyTargetSourceLevel()
        {
            var q = new QuestInstance(QuestType.MergeLevel, 8, 2);
            Assert.IsFalse(q.HandleMerge(7, 8, 0f)); // iki hindistan cevizi → ananas: sayılmaz
            Assert.IsTrue(q.HandleMerge(8, 9, 1f));  // iki ananas → kavun
            Assert.IsFalse(q.IsComplete);
            q.HandleMerge(8, 9, 2f);
            Assert.IsTrue(q.IsComplete);
            Assert.AreEqual(1f, q.Progress01);
        }

        [Test]
        public void CreateFruit_CountsResultLevel()
        {
            var q = new QuestInstance(QuestType.CreateFruit, 9, 1);
            Assert.IsFalse(q.HandleMerge(9, 10, 0f));
            Assert.IsTrue(q.HandleMerge(8, 9, 0f));
            Assert.IsTrue(q.IsComplete);
        }

        [Test]
        public void WatermelonPop_CountsAsMergeOfLevel10()
        {
            var q = new QuestInstance(QuestType.MergeLevel, 10, 1);
            q.HandleMerge(10, -1, 0f);
            Assert.IsTrue(q.IsComplete);
        }

        [Test]
        public void Combo_ThreeMergesWithinWindow_Completes()
        {
            var q = new QuestInstance(QuestType.Combo, -1, 3, 1.5f);
            q.HandleMerge(0, 1, 10f);
            q.HandleMerge(1, 2, 10.8f);
            q.HandleMerge(0, 1, 11.5f); // tam 1.5 sn sınırı → sayılır
            Assert.IsTrue(q.IsComplete);
        }

        [Test]
        public void Combo_SlowMerges_DoNotComplete()
        {
            var q = new QuestInstance(QuestType.Combo, -1, 3, 1.5f);
            q.HandleMerge(0, 1, 10f);
            q.HandleMerge(0, 1, 11f);
            q.HandleMerge(0, 1, 12f); // ilk birleşme pencereden çıktı
            Assert.IsFalse(q.IsComplete);
            Assert.AreEqual(2, q.Progress);
        }

        [Test]
        public void Combo_Tick_DecaysProgress()
        {
            var q = new QuestInstance(QuestType.Combo, -1, 3, 1.5f);
            q.HandleMerge(0, 1, 10f);
            q.HandleMerge(0, 1, 10.5f);
            Assert.IsTrue(q.Tick(11.8f));
            Assert.AreEqual(1, q.Progress);
            q.Tick(20f);
            Assert.AreEqual(0, q.Progress);
        }

        [Test]
        public void ReachScore_StartsAtCurrentScore_AndCompletesAtTarget()
        {
            var q = new QuestInstance(QuestType.ReachScore, -1, 500, 0f, 120);
            Assert.AreEqual(120, q.Progress);
            q.HandleScore(499);
            Assert.IsFalse(q.IsComplete);
            q.HandleScore(530);
            Assert.IsTrue(q.IsComplete);
            Assert.AreEqual(500, q.Progress);
        }

        [Test]
        public void DropCount_CountsDrops_IgnoresMerges()
        {
            var q = new QuestInstance(QuestType.DropCount, -1, 3);
            q.HandleMerge(0, 1, 0f);
            q.HandleDrop(0);
            q.HandleDrop(4);
            Assert.AreEqual(2, q.Progress);
            q.HandleDrop(2);
            Assert.IsTrue(q.IsComplete);
            Assert.IsFalse(q.HandleDrop(1)); // tamamlandıktan sonra ilerlemez
        }
    }

    public class QuestGeneratorTests
    {
        static QuestTemplate Merge => new QuestTemplate
        { Type = QuestType.MergeLevel, BaseLevel = 2, LevelPerTier = 1f, MaxLevel = 7, BaseCount = 2, CountPerTier = 0.5f, MaxCount = 4 };
        static QuestTemplate Score => new QuestTemplate
        { Type = QuestType.ReachScore, BaseCount = 150, CountPerTier = 100f, MaxCount = 2000, ScoreRounding = 50 };
        static QuestTemplate Drop => new QuestTemplate
        { Type = QuestType.DropCount, BaseCount = 15, CountPerTier = 5f, MaxCount = 40 };
        static QuestTemplate Combo => new QuestTemplate
        { Type = QuestType.Combo, MinTier = 2, BaseCount = 3, CountPerTier = 0.5f, MaxCount = 5, ComboWindow = 1.5f };

        [Test]
        public void Difficulty_GrowsWithTier_AndIsCapped()
        {
            var t0 = QuestGenerator.Build(Merge, 0, 0);
            var t3 = QuestGenerator.Build(Merge, 3, 0);
            var t99 = QuestGenerator.Build(Merge, 99, 0);
            Assert.AreEqual(2, t0.TargetLevel);
            Assert.AreEqual(2, t0.TargetCount);
            Assert.AreEqual(5, t3.TargetLevel);
            Assert.AreEqual(3, t3.TargetCount);
            Assert.AreEqual(7, t99.TargetLevel);
            Assert.AreEqual(4, t99.TargetCount);
        }

        [Test]
        public void ReachScore_TargetIsAboveCurrentScore_AndRounded()
        {
            var q = QuestGenerator.Build(Score, 1, 433); // 433 + 250 = 683 → 700
            Assert.AreEqual(700, q.TargetCount);
            Assert.AreEqual(433, q.Progress);
            Assert.IsFalse(q.IsComplete);
        }

        [Test]
        public void MinTier_FiltersTemplates()
        {
            var gen = new QuestGenerator(new[] { Combo, Drop }, new Random(1));
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(QuestType.DropCount, gen.Create(0, 0, null).Type);
        }

        [Test]
        public void ExcludedTypes_AreAvoided_WhenPossible()
        {
            var gen = new QuestGenerator(new[] { Merge, Score, Drop }, new Random(7));
            var exclude = new List<QuestType> { QuestType.MergeLevel, QuestType.ReachScore };
            for (int i = 0; i < 50; i++)
                Assert.AreEqual(QuestType.DropCount, gen.Create(0, 0, exclude).Type);
        }

        [Test]
        public void AllExcluded_StillReturnsQuest()
        {
            var gen = new QuestGenerator(new[] { Drop }, new Random(3));
            Assert.AreEqual(QuestType.DropCount, gen.Create(0, 0, new[] { QuestType.DropCount }).Type);
        }

        [Test]
        public void SameSeed_SameSequence()
        {
            var a = new QuestGenerator(new[] { Merge, Score, Drop }, new Random(42));
            var b = new QuestGenerator(new[] { Merge, Score, Drop }, new Random(42));
            for (int i = 0; i < 20; i++)
                Assert.AreEqual(a.Create(i % 4, 0, null).Type, b.Create(i % 4, 0, null).Type);
        }
    }

    public class QuestBoardTests
    {
        static QuestBoard NewBoard(int perTier = 3)
        {
            var templates = new[]
            {
                new QuestTemplate { Type = QuestType.DropCount, BaseCount = 2, CountPerTier = 1f, MaxCount = 10 },
                new QuestTemplate { Type = QuestType.ReachScore, BaseCount = 100, ScoreRounding = 50 },
                new QuestTemplate { Type = QuestType.MergeLevel, BaseLevel = 0, BaseCount = 1 },
            };
            var board = new QuestBoard(new QuestGenerator(templates, new Random(5)), 3, perTier);
            board.Fill();
            return board;
        }

        [Test]
        public void Fill_CreatesThreeDistinctTypes()
        {
            var board = NewBoard();
            var types = new HashSet<QuestType>();
            foreach (var q in board.Slots) types.Add(q.Type);
            Assert.AreEqual(3, types.Count);
        }

        [Test]
        public void Completion_IsReportedOnce_AndRaisesTier()
        {
            var board = NewBoard(perTier: 1);
            int completed = 0;
            board.Completed += _ => completed++;

            int dropSlot = IndexOf(board, QuestType.DropCount);
            board.HandleDrop(0);
            board.HandleDrop(0);
            board.HandleDrop(0); // tamamlandıktan sonra tekrar bildirilmez
            Assert.AreEqual(1, completed);
            Assert.AreEqual(1, board.Tier);

            // Yeni görev daha zor (tier 1) ve tamamlanmış görevin türü tekrar seçilebilir.
            var q = board.Replace(dropSlot);
            Assert.IsFalse(q.IsComplete);
        }

        [Test]
        public void Replace_UsesCurrentScoreForReachScore()
        {
            var board = NewBoard();
            int slot = IndexOf(board, QuestType.ReachScore);
            Assert.AreEqual(100, board.Slots[slot].TargetCount);
            board.HandleScore(260);
            Assert.IsTrue(board.Slots[slot].IsComplete);

            // Diğer iki kart farklı türde → yerine yine ReachScore gelir; hedef 260 + 100 → 400.
            var q = board.Replace(slot);
            Assert.AreEqual(QuestType.ReachScore, q.Type);
            Assert.AreEqual(400, q.TargetCount);
            Assert.AreEqual(260, q.Progress);
        }

        static int IndexOf(QuestBoard b, QuestType t)
        {
            for (int i = 0; i < b.Slots.Count; i++)
                if (b.Slots[i].Type == t) return i;
            Assert.Fail($"{t} bulunamadı");
            return -1;
        }
    }

    public class QuestTextTests
    {
        static string Name(int level) => level == 8 ? "Ananas" : level == 9 ? "Kavun" : "Üzüm";

        [Test]
        public void Texts_AreTurkish()
        {
            Assert.AreEqual("2 kez ananas birleştir", QuestText.Describe(new QuestInstance(QuestType.MergeLevel, 8, 2), Name));
            Assert.AreEqual("Üzüm birleştir", QuestText.Describe(new QuestInstance(QuestType.MergeLevel, 2, 1), Name));
            Assert.AreEqual("Bir kavun oluştur", QuestText.Describe(new QuestInstance(QuestType.CreateFruit, 9, 1), Name));
            Assert.AreEqual("1,5 sn içinde 3 birleştirme yap", QuestText.Describe(new QuestInstance(QuestType.Combo, -1, 3, 1.5f), Name));
            Assert.AreEqual("500 puana ulaş", QuestText.Describe(new QuestInstance(QuestType.ReachScore, -1, 500), Name));
            Assert.AreEqual("15 meyve bırak", QuestText.Describe(new QuestInstance(QuestType.DropCount, -1, 15), Name));
        }
    }

    public class ShakeChargesTests
    {
        [Test]
        public void Charges_AreCappedAtMax()
        {
            var c = new ShakeCharges(3);
            Assert.IsTrue(c.TryAdd());
            Assert.IsTrue(c.TryAdd());
            Assert.IsTrue(c.TryAdd());
            Assert.IsFalse(c.TryAdd());
            Assert.AreEqual(3, c.Count);
        }

        [Test]
        public void Consume_FailsWhenEmpty()
        {
            var c = new ShakeCharges(3, 1);
            Assert.IsTrue(c.TryConsume());
            Assert.IsFalse(c.TryConsume());
            Assert.AreEqual(0, c.Count);
        }

        [Test]
        public void StartValue_IsClamped()
        {
            Assert.AreEqual(3, new ShakeCharges(3, 10).Count);
        }
    }
}
