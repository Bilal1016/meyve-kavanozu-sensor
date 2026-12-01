using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Her karede meyvelerin kırmızı çizgiyi geçip geçmediğine bakar (kural OverflowTracker'da).
    // Meyvenin ÜST kenarı çizginin üstündeyse sayılır; yeni bırakılan meyve grace süresince muaf.
    public class OverflowMonitor : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] GameManager game;
        [SerializeField] FruitFactory factory;
        [SerializeField] Jar jar;

        OverflowTracker tracker;

        void Awake() => tracker = new OverflowTracker(config.gameOverDelay, config.newFruitGraceTime);

        void Update()
        {
            // Sallama sırasında ve bitişinden sonraki toleransta kontrol yok; sayaçlar sıfırdan başlar.
            if (game.State != GameState.Playing || Time.time < game.OverflowResumeTime)
            {
                tracker.Reset();
                jar.SetDanger(0f);
                return;
            }

            float now = Time.time;
            tracker.BeginFrame();
            var fruits = factory.Active;
            for (int i = 0; i < fruits.Count; i++)
            {
                var f = fruits[i];
                if (!f.IsSimulated) continue; // elde tutulan meyve
                tracker.Sample(f.GetInstanceID(), f.TopY > jar.LineY, now - f.DropTime, Time.deltaTime);
            }
            tracker.EndFrame();

            jar.SetDanger(tracker.LongestTime / config.gameOverDelay);

            if (tracker.IsGameOver)
                game.TriggerGameOver();
        }
    }
}
