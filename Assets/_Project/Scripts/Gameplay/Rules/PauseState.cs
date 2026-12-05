using MeyveKavanozu.Core;

namespace MeyveKavanozu.Gameplay
{
    // Duraklatma kuralı (saf C#): yalnızca oynarken ya da sallama sürerken duraklatılabilir;
    // devam edince duraklatılan duruma (Playing / ShakeMode) dönülür.
    public sealed class PauseState
    {
        public bool IsPaused { get; private set; }
        public GameState Resumed { get; private set; } = GameState.Playing;

        public static bool CanPause(GameState s) => s == GameState.Playing || s == GameState.ShakeMode;

        // Başarılıysa yeni durum Paused olur.
        public bool TryPause(GameState current)
        {
            if (IsPaused || !CanPause(current)) return false;
            Resumed = current;
            IsPaused = true;
            return true;
        }

        // Dönülecek durumu verir.
        public bool TryResume(out GameState resumeTo)
        {
            resumeTo = Resumed;
            if (!IsPaused) return false;
            IsPaused = false;
            return true;
        }
    }
}
