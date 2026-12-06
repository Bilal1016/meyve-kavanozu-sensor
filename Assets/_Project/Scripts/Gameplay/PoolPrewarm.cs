using UnityEngine.Pool;

namespace MeyveKavanozu.Gameplay
{
    // Havuzu sahne açılışında doldurur: oyun sırasında Instantiate/AddComponent (ve GC) olmasın.
    public static class PoolPrewarm
    {
        public static void Fill<T>(ObjectPool<T> pool, int count) where T : class
        {
            var items = new T[count];
            for (int i = 0; i < count; i++) items[i] = pool.Get();
            for (int i = 0; i < count; i++) pool.Release(items[i]);
        }
    }
}
