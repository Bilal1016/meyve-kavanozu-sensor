using System.Collections.Generic;

namespace MeyveKavanozu.Gameplay
{
    // Çift birleşme engeli.
    // 1) Bir çarpışmayı iki meyve de görür; yalnızca InstanceID'si küçük olan bildirir.
    // 2) Bir meyve aynı adımda birden fazla meyveye değebilir (A-B, A-C);
    //    ilk talep iki meyveyi "rezerve eder", sonraki talepler reddedilir.
    public sealed class MergeGuard
    {
        readonly HashSet<int> claimed = new HashSet<int>();

        public static bool ShouldReport(int selfId, int otherId) => selfId < otherId;

        public bool IsClaimed(int id) => claimed.Contains(id);

        public bool TryClaim(int idA, int idB)
        {
            if (idA == idB || claimed.Contains(idA) || claimed.Contains(idB))
                return false;
            claimed.Add(idA);
            claimed.Add(idB);
            return true;
        }

        // Birleşmeler işlendikten sonra çağrılır (havuzdaki nesneler aynı ID ile geri döner).
        public void Clear() => claimed.Clear();
    }
}
