using System;
using System.Collections.Generic;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Birleşme istekleri çarpışma geri çağrılarında toplanır, bir sonraki FixedUpdate'te işlenir.
    // MergeGuard aynı meyvenin aynı adımda iki birleşmeye girmesini engeller.
    public class MergeSystem : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] FruitFactory factory;

        readonly MergeGuard guard = new MergeGuard();
        readonly List<(Fruit a, Fruit b)> pending = new List<(Fruit, Fruit)>();

        // Görevler (Faz 2) ve skor bu olayı dinler: sonuç + birleşme noktası.
        public event Action<MergeResult, Vector2> OnMerge;

        public void Request(Fruit a, Fruit b)
        {
            if (!enabled) return;
            if (!guard.TryClaim(a.GetInstanceID(), b.GetInstanceID())) return;
            a.IsMerging = true;
            b.IsMerging = true;
            pending.Add((a, b));
        }

        void FixedUpdate()
        {
            for (int i = 0; i < pending.Count; i++)
                Process(pending[i].a, pending[i].b);
            pending.Clear();
            guard.Clear(); // havuzdan dönen nesneler aynı ID'yi taşır
        }

        void Process(Fruit a, Fruit b)
        {
            var result = MergeRules.Resolve(a.Level, b.Level, factory.Chain.MaxLevel);
            if (result.Outcome == MergeOutcome.None)
            {
                a.IsMerging = b.IsMerging = false;
                return;
            }

            Vector2 pos = (a.Body.position + b.Body.position) * 0.5f;
            Vector2 vel = (a.Body.linearVelocity + b.Body.linearVelocity) * 0.5f;
            factory.Despawn(a);
            factory.Despawn(b);

            if (result.Outcome == MergeOutcome.Upgrade)
            {
                var f = factory.Spawn(result.ResultLevel, pos, simulated: true);
                f.Body.linearVelocity = vel;
                f.PlayGrow(config.mergeStartScale, config.mergeGrowDuration);
                f.PlaySquash(config.fx.squashFrom, config.fx.squashDuration);
            }
            // BothPop: iki karpuz da yok olur; bonus skor OnMerge ile verilir.

            OnMerge?.Invoke(result, pos);
        }

        public void ClearPending()
        {
            pending.Clear();
            guard.Clear();
        }
    }
}
