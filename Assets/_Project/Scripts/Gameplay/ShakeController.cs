using System;
using MeyveKavanozu.Core;
using MeyveKavanozu.Data;
using MeyveKavanozu.Quests;
using MeyveKavanozu.Sensors;
using UnityEngine;

namespace MeyveKavanozu.Gameplay
{
    // Sallama modu (projenin ana özelliği). SALLA → 1 hak harcanır → shake.duration saniye:
    //   • eğim → Physics2D.gravity yönü (büyüklük sabit, yumuşak dönüş, düz yatınca yön korunur)
    //   • sarsma → tüm meyvelere itki (varsayılan eylemsizlik yönü) + küçük rastgele bileşen
    //   • jiroskop → hafif tork; kapak açık; hız sınırı; bırakma ve oyun sonu kontrolü kapalı
    // Bitiş: yerçekimi gravityReturnDuration'da normale döner → kapak kalkar → Playing (+tolerans).
    // Elde tutulan (henüz bırakılmamış) meyve simulated=false olduğu için hiçbir etkiden etkilenmez.
    public class ShakeController : MonoBehaviour
    {
        enum Phase { Idle, Active, Returning }

        [SerializeField] GameManager game;
        [SerializeField] QuestManager quests;
        [SerializeField] SensorHub sensors;
        [SerializeField] FruitFactory factory;
        [SerializeField] Jar jar;
        [SerializeField] CameraShake cameraShake;

        Phase phase = Phase.Idle;
        Vector2 baseGravity;
        TiltGravity tilt;
        ShakeDetector detector;
        float endTime, returnStart;
        float savedSensitivity, savedTiltOffset; // PlayerPrefs her karede okunmasın
        Vector2 returnFrom;

        public event Action OnShakeStarted;
        public event Action OnShakeEnded;
        public event Action<Vector2, float> OnImpulse; // dünya yönü, güç 0..1

        public bool IsActive => phase != Phase.Idle;
        public bool IsTiltPhase => phase == Phase.Active;
        public Vector2 BaseGravity => baseGravity;
        public float Remaining01 => phase == Phase.Active
            ? Mathf.Clamp01((endTime - Time.time) / Mathf.Max(0.01f, Settings.duration))
            : 0f;

        ShakeSettings Settings => sensors.Settings;

        void Awake() => baseGravity = Physics2D.gravity;

        void OnEnable()
        {
            quests.OnChargesChanged += HandleCharges;
            game.OnStateChanged += HandleState;
        }

        void OnDisable()
        {
            quests.OnChargesChanged -= HandleCharges;
            game.OnStateChanged -= HandleState;
            // Güvenlik: sahne yeniden yüklenirken (Restart) ya da Play mode biterken yerçekimi
            // global olduğu için mutlaka eski haline dönmeli.
            Physics2D.gravity = baseGravity;
        }

        // Ayarlar duraklatmada değişebilir: moda dönüşte yeniden okunur (ilk girişte de buradan).
        void HandleState(GameState state)
        {
            if (state != GameState.ShakeMode) return;
            savedSensitivity = SaveData.ShakeSensitivity;
            savedTiltOffset = SaveData.TiltOffsetDeg;
        }

        void OnApplicationQuit() => Physics2D.gravity = baseGravity;

        void Start() => HandleCharges(quests.Charges.Count);

        // Hak varken sensörler önceden açık kalır (filtreler ısınsın); hak bitince kapanır.
        void HandleCharges(int count) => sensors.SetDemand(SensorDemand.Charges, count > 0);

        public bool TryStart()
        {
            if (phase != Phase.Idle || quests.Charges.Count <= 0) return false;

            // Önce ShakeMode talebi: son hak harcanınca sensörler kapanmasın.
            sensors.SetDemand(SensorDemand.ShakeMode, true);
            if (!game.TryEnterShakeMode())
            {
                sensors.SetDemand(SensorDemand.ShakeMode, false);
                return false;
            }
            quests.Charges.TryConsume();

            var s = Settings;
            tilt = new TiltGravity(baseGravity.normalized, s.flatThreshold, s.gravitySmoothSpeed);
            detector = new ShakeDetector(s.shakeThreshold, s.impulseCooldown);
            endTime = Time.time + s.duration;
            phase = Phase.Active;

            jar.SetLidActive(true);
            OnShakeStarted?.Invoke();
            return true;
        }

        void Update()
        {
            // Duraklatmada itki/eğim uygulanmaz (zaman durur, sensör yine de okunur).
            if (phase == Phase.Idle || game.State == GameState.Paused) return;
            var s = Settings;

            if (phase == Phase.Active)
            {
                var p = sensors.Provider;
                tilt.FlatThreshold = s.flatThreshold;
                tilt.SmoothSpeed = s.gravitySmoothSpeed;
                detector.Threshold = s.shakeThreshold;
                detector.Cooldown = s.impulseCooldown;
                detector.FullStrengthRatio = s.fullStrengthRatio;
                detector.Sensitivity = savedSensitivity;

                if (p.HasTilt)
                {
                    // Ayarlar > Kalibre et: oyuncunun rahat tutuşu "aşağı" sayılır.
                    var g = TiltCalibration.Apply(p.Gravity, savedTiltOffset);
                    var dir = tilt.Update(g, Time.deltaTime);
                    Physics2D.gravity = dir * baseGravity.magnitude;
                }

                if (p.HasShake && detector.TryDetect(p.LinearAcceleration, Time.time, out var accelDir, out var strength))
                    ApplyImpulse(SensorMath.ImpulseDirection(accelDir, s.invertImpulse), strength);

                if (Time.time >= endTime)
                {
                    phase = Phase.Returning;
                    returnStart = Time.time;
                    returnFrom = Physics2D.gravity;
                }
            }
            else // Returning: yerçekimi açısal olarak normale döner
            {
                float t = Mathf.Clamp01((Time.time - returnStart) / Mathf.Max(0.01f, s.gravityReturnDuration));
                float a0 = Mathf.Atan2(returnFrom.y, returnFrom.x) * Mathf.Rad2Deg;
                float a1 = Mathf.Atan2(baseGravity.y, baseGravity.x) * Mathf.Rad2Deg;
                float ang = Mathf.LerpAngle(a0, a1, Mathf.SmoothStep(0f, 1f, t)) * Mathf.Deg2Rad;
                Physics2D.gravity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * baseGravity.magnitude;
                if (t >= 1f) Finish();
            }
        }

        void FixedUpdate()
        {
            if (phase == Phase.Idle) return;
            var s = Settings;
            float maxSq = s.maxSpeed * s.maxSpeed;
            float torque = phase == Phase.Active && s.useGyroTorque && sensors.Provider.HasGyro
                ? -sensors.Provider.AngularVelocityZ * s.gyroTorque // eylemsizlik: telefonun dönüşünün tersine
                : 0f;

            var fruits = factory.Active;
            for (int i = 0; i < fruits.Count; i++)
            {
                var f = fruits[i];
                if (!f.IsSimulated) continue; // elde tutulan meyve
                var b = f.Body;
                if (b.linearVelocity.sqrMagnitude > maxSq)
                    b.linearVelocity = b.linearVelocity.normalized * s.maxSpeed;
                if (torque != 0f) b.AddTorque(torque * b.mass);
            }
        }

        // Tüm meyvelere aynı hız değişimi (kütleyle ölçeklenen impuls) + küçük rastgele bileşen.
        // Swipe yedeği de bunu çağırır.
        public void ApplyImpulse(Vector2 direction, float strength01)
        {
            if (phase != Phase.Active || direction == Vector2.zero) return;
            var s = Settings;
            float dv = Mathf.Lerp(s.impulseMinDeltaV, s.impulseMaxDeltaV, strength01);

            var fruits = factory.Active;
            for (int i = 0; i < fruits.Count; i++)
            {
                var f = fruits[i];
                if (!f.IsSimulated) continue;
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * s.impulseRandom;
                f.Body.AddForce((direction + jitter) * (dv * f.Body.mass), ForceMode2D.Impulse);
            }

            if (cameraShake != null) cameraShake.Kick(direction, s.cameraShakeAmount * (0.5f + 0.5f * strength01));
            OnImpulse?.Invoke(direction, strength01);
        }

        void Finish()
        {
            Physics2D.gravity = baseGravity;
            jar.SetLidActive(false);
            phase = Phase.Idle;
            game.ExitShakeMode(Settings.overflowGraceAfter);
            sensors.SetDemand(SensorDemand.ShakeMode, false);
            OnShakeEnded?.Invoke();
        }

        // Debug paneli / testler için: süreyi hemen bitir (dönüş evresine geç).
        public void DebugEndNow()
        {
            if (phase == Phase.Active) endTime = Time.time;
        }
    }
}
