using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Uygulama geneli ayarlar. Boot'ta bir kez uygulanır; Game/MainMenu doğrudan açılırsa
    // (Editor'da) kendi Awake'lerinde yine çağırır (tekrar çağrılması zararsız).
    public static class AppBootstrap
    {
        // Android'de Unity varsayılan olarak 30 FPS çalışır. Yüksek bir hedef verilir; 60/90 Hz ekranda
        // sistem kendisi sınırlar (değişken yenilemeli telefonlarda açılıştaki hız okunmaz).
        public static void ApplyFrameRate(int maxFrameRate)
        {
            QualitySettings.vSyncCount = 0; // targetFrameRate'in geçerli olması için (masaüstü/Editor)
            Application.targetFrameRate = maxFrameRate;
        }
    }
}
