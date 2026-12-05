using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeyveKavanozu.UI
{
    // Boot/Splash: uygulama ayarları bir kez uygulanır, logo girişi oynar, kısa bekleme sonra
    // geçişle ana menü açılır. Ekrana dokunmak girişi atlar.
    public class BootSequence : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] LogoView logo;
        [SerializeField] float holdAfterIntro = 0.45f;

        bool leaving;
        float leaveAt = float.PositiveInfinity;

        void Awake()
        {
            if (config != null) AppBootstrap.ApplyFrameRate(config.maxFrameRate);
        }

        void Start() => logo.PlayIntro(() => leaveAt = Time.unscaledTime + holdAfterIntro);

        void Update()
        {
            if (leaving) return;
            var pointer = Pointer.current;
            bool tapped = pointer != null && pointer.press.wasPressedThisFrame;
            if (tapped || Time.unscaledTime >= leaveAt)
            {
                leaving = true;
                SceneLoader.Load(Scenes.MainMenu);
            }
        }
    }
}
