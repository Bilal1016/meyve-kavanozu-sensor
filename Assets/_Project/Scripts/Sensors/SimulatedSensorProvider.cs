using System;
using MeyveKavanozu.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeyveKavanozu.Sensors
{
    // Editor simülasyonu: telefonsuz Play mode testi.
    //   Ok tuşları / WASD = eğim (bırakınca telefon yavaşça dik konuma döner)
    //   Space = sarsma (basılı ok yönünde, yoksa yukarı doğru kısa ivme sıçraması)
    //   Q / E = jiroskop (dönme)   F = telefonu masaya düz yatır (basılı tutarken)
    public sealed class SimulatedSensorProvider : ISensorProvider
    {
        const float TiltAmount = 1.5f;     // tuşun eğim etkisi
        const float SpikeG = 2.6f;         // Space ile üretilen ivme (g)
        const float SpikeDuration = 0.08f;
        const float GyroRate = 3f;         // rad/sn

        readonly Func<ShakeSettings> settings;
        readonly LowPassFilter tilt = new LowPassFilter(0.15f);
        Vector2 spikeDir;
        float spikeTime;

        public string Name => "Simülasyon (Editor)";
        public bool IsEnabled { get; private set; }

        // Swipe yedeğini Editor'da denemek için "sensör yok" taklidi.
        public bool SimulateMissingSensors { get; set; }

        public bool HasTilt => !SimulateMissingSensors && Keyboard.current != null;
        public bool HasShake => !SimulateMissingSensors && Keyboard.current != null;
        public bool HasGyro => !SimulateMissingSensors && Keyboard.current != null;

        public Vector3 RawGravity { get; private set; }
        public Vector2 Gravity { get; private set; }
        public Vector2 LinearAcceleration { get; private set; }
        public float AngularVelocityZ { get; private set; }
        public float UnitScale => 1f;
        public string SourceInfo => SimulateMissingSensors ? "klavye (sensör yok taklidi)" : "klavye: oklar/WASD, Space, Q/E, F";

        public SimulatedSensorProvider(Func<ShakeSettings> settings) => this.settings = settings;

        public void Enable()
        {
            if (IsEnabled) return;
            tilt.Reset();
            IsEnabled = true;
            Debug.Log("[Sensors] Simülasyon açıldı.");
        }

        public void Disable()
        {
            if (!IsEnabled) return;
            IsEnabled = false;
            Gravity = LinearAcceleration = Vector2.zero;
            Debug.Log("[Sensors] Simülasyon kapatıldı.");
        }

        public void Tick(float dt)
        {
            var kb = Keyboard.current;
            if (!IsEnabled || kb == null || SimulateMissingSensors)
            {
                Gravity = LinearAcceleration = Vector2.zero;
                AngularVelocityZ = 0f;
                return;
            }

            Vector2 keys = new Vector2(
                Axis(kb.rightArrowKey, kb.dKey) - Axis(kb.leftArrowKey, kb.aKey),
                Axis(kb.upArrowKey, kb.wKey) - Axis(kb.downArrowKey, kb.sKey));

            // Eğim: dik konum (0,−1) + tuş yönü → normalize, alçak geçirenle yumuşak.
            Vector3 target;
            if (kb.fKey.isPressed)
                target = new Vector3(0f, 0f, -1f); // masada düz: x,y ≈ 0
            else
            {
                var v = (Vector2.down + keys * TiltAmount).normalized;
                target = new Vector3(v.x, v.y, 0f);
            }
            RawGravity = tilt.Update(target, dt);
            Gravity = new Vector2(RawGravity.x, RawGravity.y);

            // Sarsma: Space'e basınca kısa bir ivme sıçraması.
            if (kb.spaceKey.wasPressedThisFrame)
            {
                spikeDir = keys.sqrMagnitude > 0f ? keys.normalized : Vector2.up;
                spikeTime = SpikeDuration;
            }
            if (spikeTime > 0f)
            {
                spikeTime -= dt;
                LinearAcceleration = spikeDir * SpikeG;
            }
            else LinearAcceleration = Vector2.zero;

            AngularVelocityZ = (Axis(kb.qKey, kb.qKey) - Axis(kb.eKey, kb.eKey)) * GyroRate;
        }

        static float Axis(UnityEngine.InputSystem.Controls.KeyControl a, UnityEngine.InputSystem.Controls.KeyControl b) =>
            a.isPressed || b.isPressed ? 1f : 0f;
    }
}
