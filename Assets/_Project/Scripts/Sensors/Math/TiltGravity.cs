using UnityEngine;

namespace MeyveKavanozu.Sensors
{
    // Eğim → 2D yerçekimi yönü. Cihaz yerçekiminin ekran düzlemindeki (x, y) bileşeni normalize edilir.
    // Telefon düz yatıyorsa (|(x,y)| < flatThreshold g) önceki yön korunur.
    // Yön açısal olarak, kare hızından bağımsız yumuşatılır (zıt yöne dönüşte sıfırdan geçip sıçramaz).
    public sealed class TiltGravity
    {
        public float FlatThreshold { get; set; }
        public float SmoothSpeed { get; set; } // 1/sn; büyüdükçe daha hızlı döner

        public Vector2 Direction { get; private set; }
        public Vector2 Target { get; private set; }
        public bool IsFlat { get; private set; }

        public TiltGravity(Vector2 initialDirection, float flatThreshold = 0.3f, float smoothSpeed = 8f)
        {
            Direction = Target = initialDirection.normalized;
            FlatThreshold = flatThreshold;
            SmoothSpeed = smoothSpeed;
        }

        public void Reset(Vector2 direction)
        {
            Direction = Target = direction.normalized;
            IsFlat = false;
        }

        public Vector2 Update(Vector2 deviceGravity, float dt)
        {
            float m = deviceGravity.magnitude;
            IsFlat = m < FlatThreshold;
            if (!IsFlat) Target = deviceGravity / m;

            float a = LowPassFilter.Alpha(dt, SmoothSpeed > 0f ? 1f / SmoothSpeed : 0f);
            float cur = Mathf.Atan2(Direction.y, Direction.x) * Mathf.Rad2Deg;
            float tgt = Mathf.Atan2(Target.y, Target.x) * Mathf.Rad2Deg;
            float ang = (cur + Mathf.DeltaAngle(cur, tgt) * a) * Mathf.Deg2Rad;
            Direction = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            return Direction;
        }
    }
}
