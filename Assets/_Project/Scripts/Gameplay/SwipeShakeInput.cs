using MeyveKavanozu.Sensors;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeyveKavanozu.Gameplay
{
    // Yedek sarsma: cihazda ivme sensörü yoksa (ya da debug panelinden zorlanırsa) sallama sırasında
    // ekranda hızlı kaydırma, kaydırma yönünde itki üretir (fiske hissi; eylemsizlik çevrimi yok).
    public class SwipeShakeInput : MonoBehaviour
    {
        [SerializeField] ShakeController shake;
        [SerializeField] SensorHub sensors;

        SwipeShakeDetector detector;

        // Debug paneli: sensör olsa bile swipe'ı aç.
        public bool ForceEnabled { get; set; }
        public bool IsActive => shake.IsTiltPhase && (ForceEnabled || !sensors.Provider.HasShake);
        public float LastSpeed => detector?.LastSpeed ?? 0f;

        void Update()
        {
            var s = sensors.Settings;
            detector ??= new SwipeShakeDetector(s.swipeThreshold, s.impulseCooldown);
            detector.Threshold = s.swipeThreshold;
            detector.Cooldown = s.impulseCooldown;

            var pointer = Pointer.current;
            Vector2 pos = pointer != null ? pointer.position.ReadValue() : Vector2.zero;
            bool pressed = IsActive && pointer != null && pointer.press.isPressed && !Core.DevOverlay.Contains(pos);

            if (detector.Update(pressed, pos, Screen.height, Time.time, Time.deltaTime, out var dir, out var strength))
                shake.ApplyImpulse(dir, strength);
        }
    }
}
