using System.Collections.Generic;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.Pool;

namespace MeyveKavanozu.Gameplay
{
    // Meyve üretimi ve nesne havuzu. Aktif meyvelerin listesini tutar (oyun sonu kontrolü için).
    public class FruitFactory : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] FruitChain chain;
        [SerializeField] Fruit prefab;
        [SerializeField] MergeSystem mergeSystem;

        readonly List<Fruit> active = new List<Fruit>();
        ObjectPool<Fruit> pool;
        PhysicsMaterial2D material;

        public IReadOnlyList<Fruit> Active => active;
        public FruitChain Chain => chain;

        void Awake()
        {
            material = new PhysicsMaterial2D("Fruit")
            {
                friction = config.fruitFriction,
                bounciness = config.fruitBounciness
            };

            pool = new ObjectPool<Fruit>(
                createFunc: () =>
                {
                    var f = Instantiate(prefab, transform);
                    f.Init(mergeSystem);
                    return f;
                },
                actionOnGet: f => f.gameObject.SetActive(true),
                actionOnRelease: f => f.gameObject.SetActive(false),
                // Play mode / sahne kapanırken Unity havuzu temizler; meyve o anda zaten yok edilmiş olabilir.
                actionOnDestroy: f => { if (f != null) Destroy(f.gameObject); },
                collectionCheck: false, defaultCapacity: 64, maxSize: 128);
            PoolPrewarm.Fill(pool, 48);
        }

        public Fruit Spawn(int level, Vector2 position, bool simulated)
        {
            var f = pool.Get();
            f.transform.position = position;
            f.Setup(chain.Get(level), config, material);
            f.Body.position = position; // Interpolate açıkken transform yerine gövde konumu da ayarlanmalı
            f.SetSimulated(simulated);
            active.Add(f);
            return f;
        }

        public void Despawn(Fruit f)
        {
            f.OnDespawn();
            active.Remove(f);
            pool.Release(f);
        }

        // Oyun sonunda tüm meyveleri dondurur.
        public void FreezeAll()
        {
            foreach (var f in active) f.SetSimulated(false);
        }
    }
}
