using LitMotion;
using LitMotion.Extensions;
using UnityEngine;

namespace MeyveKavanozu.Core
{
    // Hafif kamera sarsıntısı (itki anında). Bitince kamera eski konumuna döner.
    public class CameraShake : MonoBehaviour
    {
        const float Duration = 0.25f;

        MotionHandle motion;
        Vector3 basePosition;

        public void Kick(Vector2 direction, float amount)
        {
            if (amount <= 0f) return;
            if (!motion.IsActive()) basePosition = transform.position;
            else motion.Cancel();
            transform.position = basePosition;

            motion = LMotion.Punch.Create(basePosition, (Vector3)(direction * amount), Duration)
                .WithFrequency(6)
                .WithDampingRatio(0.6f)
                .BindToPosition(transform)
                .AddTo(gameObject);
        }

        void OnDisable()
        {
            if (motion.IsActive())
            {
                motion.Cancel();
                transform.position = basePosition;
            }
        }
    }
}
